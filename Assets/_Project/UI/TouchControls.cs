using ProjectX.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>
    /// On-screen controls for phones and tablets: a floating stick on the left, drag-to-look on the right
    /// and action buttons. Everything is forwarded to <see cref="InputRouter"/> as virtual input.
    /// </summary>
    public sealed class TouchControls
    {
        const float StickRadius = 110f;
        const float SprintThreshold = 0.95f;

        public readonly VisualElement Root;
        readonly InputRouter input;
        readonly VisualElement stickZone, stickBase, stickKnob, lookZone;
        int stickPointer = -1, lookPointer = -1;
        Vector2 stickOrigin;
        bool sprinting, active;

        public TouchControls(VisualElement parent, InputRouter input)
        {
            this.input = input;
            Root = Ui.Layer("px-touch", parent);

            lookZone = Ui.El("px-touch-look", Root);
            lookZone.pickingMode = PickingMode.Position;
            lookZone.RegisterCallback<PointerDownEvent>(OnLookDown);
            lookZone.RegisterCallback<PointerMoveEvent>(OnLookMove);
            lookZone.RegisterCallback<PointerUpEvent>(evt => EndLook(evt.pointerId));
            lookZone.RegisterCallback<PointerCancelEvent>(evt => EndLook(evt.pointerId));

            stickZone = Ui.El("px-touch-stick-zone", Root);
            stickZone.pickingMode = PickingMode.Position;
            stickBase = Ui.El("px-touch-stick-base", stickZone);
            stickKnob = Ui.El("px-touch-stick-knob", stickBase);
            Ui.Show(stickBase, false);
            stickZone.RegisterCallback<PointerDownEvent>(OnStickDown);
            stickZone.RegisterCallback<PointerMoveEvent>(OnStickMove);
            stickZone.RegisterCallback<PointerUpEvent>(evt => EndStick(evt.pointerId));
            stickZone.RegisterCallback<PointerCancelEvent>(evt => EndStick(evt.pointerId));

            AddButton("touch.attack", "px-touch-attack", false, GameButton.Attack);
            // Hold to aim and draw, slide to look, release to loose.
            AddButton("touch.bow", "px-touch-bow", true, GameButton.Aim, GameButton.Attack);
            AddButton("touch.jump", "px-touch-jump", false, GameButton.Jump);
            AddButton("touch.dodge", "px-touch-dodge", false, GameButton.Dodge);
            AddButton("touch.block", "px-touch-block", false, GameButton.Block);
            AddButton("touch.interact", "px-touch-interact", false, GameButton.Interact);
            AddButton("touch.special", "px-touch-special", false, GameButton.Special);

            var pause = new Button(input.RequestPause) { text = "II" };
            pause.AddToClassList("px-touch-pause");
            Root.Add(pause);
            Ui.Show(Root, false);
        }

        public void SetVisible(bool visible)
        {
            if (visible == active) return;
            active = visible;
            Ui.Show(Root, visible);
            if (!visible) Release();
        }

        /// <summary>Drops every held virtual control, so nothing stays pressed behind a menu.</summary>
        void Release()
        {
            if (stickPointer >= 0 && stickZone.HasPointerCapture(stickPointer)) stickZone.ReleasePointer(stickPointer);
            if (lookPointer >= 0 && lookZone.HasPointerCapture(lookPointer)) lookZone.ReleasePointer(lookPointer);
            stickPointer = lookPointer = -1;
            Ui.Show(stickBase, false);
            input.SetVirtualMove(Vector2.zero);
            // Only clear buttons while touch is the active device: SetVirtualButton switches the scheme to touch.
            if (input.Scheme != InputScheme.Touch) return;
            for (int i = 0; i < 8; i++) input.SetVirtualButton((GameButton)i, false);
            sprinting = false;
        }

        // ---- stick ----

        void OnStickDown(PointerDownEvent evt)
        {
            if (stickPointer >= 0) return;
            stickPointer = evt.pointerId;
            stickZone.CapturePointer(stickPointer);
            stickOrigin = evt.localPosition;
            stickBase.style.translate = new Translate(stickOrigin.x, stickOrigin.y);
            stickKnob.style.translate = new Translate(0f, 0f);
            Ui.Show(stickBase, true);
        }

        void OnStickMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != stickPointer) return;
            Vector2 offset = (Vector2)evt.localPosition - stickOrigin;
            offset = Vector2.ClampMagnitude(offset, StickRadius);
            stickKnob.style.translate = new Translate(offset.x, offset.y);
            Vector2 value = offset / StickRadius;
            // Panel y grows downward. Forward on the stick is up on screen.
            input.SetVirtualMove(new Vector2(value.x, -value.y));

            // Pushing the stick to its rim sprints, so running needs no extra finger.
            bool wantSprint = value.magnitude >= SprintThreshold;
            if (wantSprint != sprinting)
            {
                sprinting = wantSprint;
                input.SetVirtualButton(GameButton.Sprint, sprinting);
            }
        }

        void EndStick(int pointerId)
        {
            if (pointerId != stickPointer) return;
            if (stickZone.HasPointerCapture(pointerId)) stickZone.ReleasePointer(pointerId);
            stickPointer = -1;
            Ui.Show(stickBase, false);
            input.SetVirtualMove(Vector2.zero);
            if (sprinting)
            {
                sprinting = false;
                input.SetVirtualButton(GameButton.Sprint, false);
            }
        }

        // ---- look ----

        void OnLookDown(PointerDownEvent evt)
        {
            if (lookPointer >= 0) return;
            lookPointer = evt.pointerId;
            lookZone.CapturePointer(lookPointer);
        }

        void OnLookMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != lookPointer) return;
            input.AddVirtualLook(new Vector2(evt.deltaPosition.x, -evt.deltaPosition.y));
        }

        void EndLook(int pointerId)
        {
            if (pointerId != lookPointer) return;
            if (lookZone.HasPointerCapture(pointerId)) lookZone.ReleasePointer(pointerId);
            lookPointer = -1;
        }

        // ---- buttons ----

        void AddButton(string labelKey, string className, bool dragLooks, params GameButton[] buttons)
        {
            var button = Ui.El("px-touch-button " + className, Root);
            button.pickingMode = PickingMode.Position;
            Ui.Text(Loc.T(labelKey), "px-touch-label", button);
            int pointer = -1;

            void End(int pointerId)
            {
                if (pointerId != pointer) return;
                if (button.HasPointerCapture(pointerId)) button.ReleasePointer(pointerId);
                pointer = -1;
                button.RemoveFromClassList("px-touch-button-down");
                foreach (var gameButton in buttons) input.SetVirtualButton(gameButton, false);
            }

            button.RegisterCallback<PointerDownEvent>(evt =>
            {
                // A new press always takes over, in case the last release was lost while a menu was open.
                pointer = evt.pointerId;
                button.CapturePointer(pointer);
                button.AddToClassList("px-touch-button-down");
                foreach (var gameButton in buttons) input.SetVirtualButton(gameButton, true);
            });
            button.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (dragLooks && evt.pointerId == pointer)
                    input.AddVirtualLook(new Vector2(evt.deltaPosition.x, -evt.deltaPosition.y));
            });
            button.RegisterCallback<PointerUpEvent>(evt => End(evt.pointerId));
            button.RegisterCallback<PointerCancelEvent>(evt => End(evt.pointerId));
        }
    }
}
