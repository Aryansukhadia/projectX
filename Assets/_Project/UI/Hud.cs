using System.Collections.Generic;
using ProjectX.Characters;
using ProjectX.Combat;
using ProjectX.Core;
using ProjectX.Daiva;
using ProjectX.Story;
using ProjectX.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>
    /// In-game overlay: vitals and weapon slots, the objective line with its world marker, prompts and hints,
    /// fate banners, subtitles and the damage-direction ring. It only reads game state and never changes it.
    /// </summary>
    public sealed class Hud
    {
        const float BannerSeconds = 4.5f;
        const float MarkerMargin = 70f;
        const float MarkerHeight = 2.4f;

        static readonly WeaponType[] SlotTypes = { WeaponType.Bow, WeaponType.Sword, WeaponType.Shield, WeaponType.Wheel };
        static readonly Glyph[] SlotGlyphs = { Glyph.Bow, Glyph.Sword, Glyph.Shield, Glyph.Wheel };

        static readonly (string key, GameButton button)[] HintRows =
        {
            ("hud.hint.attack", GameButton.Attack), ("hud.hint.aim", GameButton.Aim),
            ("hud.hint.dodge", GameButton.Dodge), ("hud.hint.block", GameButton.Block),
            ("hud.hint.special", GameButton.Special)
        };

        sealed class LabelSlot
        {
            public VisualElement Anchor;
            public Label Label;
            public WorldLabelStyle Style;
            public bool Shown;
        }

        public readonly VisualElement Root;

        readonly GameManager game;
        readonly InputRouter input;
        readonly SaveSystem save;
        readonly DialogueRunner dialogue;

        // chrome: hidden during cutscenes
        readonly VisualElement chrome, healthFill, staminaFill, slotRow, hints, prompt, banner, objective, honourBox;
        readonly VisualElement insightBox, ringBox, worldLayer, marker, barTop, barBottom, dialogueBox;
        readonly Label objectiveText, promptKey, promptText, toast, honourText, honourDelta, bannerTitle, bannerLine;
        readonly Label markerDistance, gateTimer, ringText, speaker, lineText, continueHint, fallen;
        readonly IconElement[] slotIcons = new IconElement[SlotTypes.Length];
        readonly VisualElement[] slots = new VisualElement[SlotTypes.Length];
        readonly IconElement bannerIcon;
        readonly Crosshair crosshair;
        readonly DamageRing damageRing;
        readonly RingIndicator ringIndicator;
        readonly CooldownBadge insightBadge;
        readonly List<LabelSlot> labelPool = new();

        PlayableCharacter player;
        Interactable shownInteractable;
        string shownPrompt;
        float healthShown = -1f, staminaShown = -1f;
        float toastTimer, bannerTimer, honourTimer;
        int shownDistance = -1, shownGateSeconds = -3;
        bool cutscene, lineBlocking, lineFromCutscene;
        GameMode mode;
        bool paused;

        public Hud(VisualElement parent, GameManager game, InputRouter input, SaveSystem save)
        {
            this.game = game;
            this.input = input;
            this.save = save;
            Root = Ui.Layer("px-hud", parent);

            worldLayer = Ui.Layer("px-world-layer", Root);
            marker = Ui.El("px-anchor", worldLayer);
            var markerBody = Ui.El("px-marker", marker);
            Ui.El("px-marker-diamond", markerBody);
            markerDistance = Ui.Text("", "px-marker-distance", markerBody);
            Ui.Show(marker, false);

            chrome = Ui.Layer("px-chrome", Root);

            // top left: vitals and weapons
            var vitals = Ui.El("px-vitals", chrome);
            var healthBar = Ui.El("px-bar px-bar-health", vitals);
            healthFill = Ui.El("px-bar-fill px-bar-fill-health", healthBar);
            var staminaBar = Ui.El("px-bar px-bar-stamina", vitals);
            staminaFill = Ui.El("px-bar-fill px-bar-fill-stamina", staminaBar);
            slotRow = Ui.El("px-slots", vitals);
            for (int i = 0; i < SlotTypes.Length; i++)
            {
                slots[i] = Ui.El("px-slot", slotRow);
                slotIcons[i] = new IconElement(SlotGlyphs[i], Palette.Parchment);
                slots[i].Add(slotIcons[i]);
            }

            // top centre: objective
            objective = Ui.El("px-objective", chrome);
            Ui.El("px-objective-diamond", objective);
            objectiveText = Ui.Text("", "px-objective-text", objective);
            Ui.Show(objective, false);

            // top right: honour, ring wheel, insight
            var corner = Ui.El("px-corner", chrome);
            honourBox = Ui.El("px-honour", corner);
            honourText = Ui.Text("", "px-honour-text", honourBox);
            honourDelta = Ui.Text("", "px-honour-delta", honourBox);
            ringBox = Ui.El("px-ring-box", corner);
            ringIndicator = new RingIndicator();
            ringBox.Add(ringIndicator);
            ringText = Ui.Text("", "px-ring-text", ringBox);
            Ui.Show(ringBox, false);
            insightBox = Ui.El("px-insight", corner);
            insightBadge = new CooldownBadge();
            insightBox.Add(insightBadge);
            gateTimer = Ui.Text("", "px-insight-text", insightBox);
            Ui.Show(insightBox, false);

            // bottom right: control hints
            hints = Ui.El("px-hints", chrome);

            // centre
            crosshair = new Crosshair();
            chrome.Add(crosshair);
            Ui.Show(crosshair, false);
            damageRing = new DamageRing();
            chrome.Add(damageRing);

            prompt = Ui.El("px-prompt", chrome);
            promptKey = Ui.Text("", "px-keycap", prompt);
            promptText = Ui.Text("", "px-prompt-text", prompt);
            Ui.Show(prompt, false);

            toast = Ui.Text("", "px-toast", chrome);
            Ui.Show(toast, false);

            banner = Ui.El("px-banner", Root);
            bannerIcon = new IconElement(Glyph.Conch, Palette.Gold, "px-banner-icon");
            banner.Add(bannerIcon);
            var bannerTextBox = Ui.El("px-banner-text", banner);
            bannerTitle = Ui.Text("", "px-banner-title", bannerTextBox);
            bannerLine = Ui.Text("", "px-banner-line", bannerTextBox);

            fallen = Ui.Text(Loc.T("hud.fallen"), "px-fallen", Root);
            Ui.Show(fallen, false);

            barTop = Ui.El("px-letterbox px-letterbox-top", Root);
            barBottom = Ui.El("px-letterbox px-letterbox-bottom", Root);

            dialogueBox = Ui.El("px-dialogue", Root);
            dialogueBox.pickingMode = PickingMode.Position;
            speaker = Ui.Text("", "px-dialogue-speaker", dialogueBox);
            lineText = Ui.Text("", "px-dialogue-line", dialogueBox);
            continueHint = Ui.Text("", "px-dialogue-continue", dialogueBox);
            Ui.Show(dialogueBox, false);

            Services.TryGet(out dialogue);
            if (dialogue != null)
            {
                dialogue.LineShown += OnDialogueLine;
                dialogue.LineHidden += OnDialogueHidden;
                dialogueBox.RegisterCallback<PointerDownEvent>(_ =>
                {
                    if (lineBlocking) dialogue.Advance();
                    else if (lineFromCutscene && input.Scheme == InputScheme.Touch)
                    {
                        // A tap on a cutscene subtitle counts as one press of the act button, which skips the line.
                        input.SetVirtualButton(GameButton.Interact, true);
                        input.SetVirtualButton(GameButton.Interact, false);
                    }
                });
            }
            if (Services.TryGet<CutsceneDirector>(out var cutscenes))
            {
                cutscenes.LineShown += OnCutsceneLine;
                cutscenes.LineHidden += OnCutsceneHidden;
            }

            EventBus.Subscribe<PlayerSpawned>(OnPlayerSpawned);
            EventBus.Subscribe<PlayerDied>(_ => Ui.Show(fallen, true));
            EventBus.Subscribe<ObjectiveChanged>(OnObjective);
            EventBus.Subscribe<ToastEvent>(OnToast);
            EventBus.Subscribe<HonourChanged>(OnHonour);
            EventBus.Subscribe<WeaponStateChanged>(OnWeaponChanged);
            EventBus.Subscribe<DaivaStarted>(OnDaiva);
            EventBus.Subscribe<RingChanged>(OnRing);
            EventBus.Subscribe<CutsceneStateChanged>(OnCutscene);

            RebuildHints();
            SetHonour(game.Stats.honour);
            Ui.Show(Root, false);
        }

        // ---- state from the UI root ----

        public void SetState(GameMode newMode, bool isPaused)
        {
            mode = newMode;
            paused = isPaused;
            bool inRun = mode == GameMode.Playing || mode == GameMode.Dialogue || mode == GameMode.Cutscene;
            Ui.Show(Root, inRun);
            if (mode == GameMode.Loading || mode == GameMode.Title) ResetScene();
        }

        public void OnSchemeChanged()
        {
            RebuildHints();
            shownInteractable = null;
            shownPrompt = null;
            RefreshContinueHint();
        }

        /// <summary>Clears everything that belongs to the scene being left.</summary>
        void ResetScene()
        {
            player = null;
            cutscene = false;
            Ui.Show(fallen, false);
            Ui.Show(ringBox, false);
            Ui.Show(objective, false);
            Ui.Show(marker, false);
            Ui.Show(toast, false);
            Ui.Show(dialogueBox, false);
            Ui.Show(prompt, false);
            Ui.Show(crosshair, false);
            banner.RemoveFromClassList("px-banner-on");
            barTop.RemoveFromClassList("px-letterbox-on");
            barBottom.RemoveFromClassList("px-letterbox-on");
            Ui.Show(chrome, true);
            toastTimer = bannerTimer = 0f;
            shownInteractable = null;
            shownPrompt = null;
            damageRing.ClearHits();
            HideLabels(0);
            SetHonour(game.Stats.honour);
        }

        // ---- events ----

        void OnPlayerSpawned(PlayerSpawned evt)
        {
            player = evt.Player;
            healthShown = staminaShown = -1f;
            Ui.Show(fallen, false);
            RefreshSlots();
            SetHonour(game.Stats.honour);
            player.Health.Damaged += OnPlayerDamaged;
        }

        void OnPlayerDamaged(DamageInfo info, float amount)
        {
            if (!Services.TryGet<CameraRig>(out var rig) || rig.Camera == null) return;
            Vector3 from = -info.Direction;
            from.y = 0f;
            Vector3 forward = rig.Camera.transform.forward;
            forward.y = 0f;
            if (from.sqrMagnitude < 0.0001f || forward.sqrMagnitude < 0.0001f) return;
            damageRing.Add(Vector3.SignedAngle(forward, from, Vector3.up));
        }

        void OnObjective(ObjectiveChanged evt)
        {
            bool has = !string.IsNullOrEmpty(evt.Text);
            Ui.Show(objective, has);
            if (has) objectiveText.text = evt.Text;
            shownDistance = -1;
        }

        void OnToast(ToastEvent evt)
        {
            toast.text = evt.Text;
            toastTimer = evt.Seconds > 0f ? evt.Seconds : 3f;
            Ui.Show(toast, true);
        }

        void OnHonour(HonourChanged evt)
        {
            SetHonour(evt.Total);
            honourDelta.text = evt.Delta > 0 ? "+" + evt.Delta : evt.Delta.ToString();
            honourDelta.AddToClassList("px-honour-delta-on");
            honourTimer = 1.6f;
        }

        void SetHonour(int total) => honourText.text = Loc.T("hud.honour", total);

        void OnWeaponChanged(WeaponStateChanged evt)
        {
            if (player == null || evt.Loadout != player.Loadout) return;
            RefreshSlots();
        }

        void RefreshSlots()
        {
            if (player == null) return;
            for (int i = 0; i < SlotTypes.Length; i++)
            {
                var state = player.Loadout.StateOf(SlotTypes[i]);
                bool broken = state == WeaponState.Broken;
                bool ready = state == WeaponState.Ready;
                slotIcons[i].Set(SlotGlyphs[i], ready ? Palette.Parchment : Palette.Dim, broken);
                slots[i].EnableInClassList("px-slot-broken", broken);
                slots[i].EnableInClassList("px-slot-ready", ready);
            }
        }

        void OnDaiva(DaivaStarted evt)
        {
            if (evt.Event == null) return;
            bannerIcon.Set(Glyphs.For(evt.Event.icon), Palette.Gold);
            bannerTitle.text = evt.Event.title;
            bannerLine.text = evt.Event.line;
            banner.AddToClassList("px-banner-on");
            bannerTimer = BannerSeconds;
        }

        void OnRing(RingChanged evt)
        {
            Ui.Show(ringBox, true);
            ringIndicator.Set(evt.Ring, evt.RingCount);
            ringText.text = Loc.T("hud.ring", evt.Ring, evt.RingCount);
        }

        void OnCutscene(CutsceneStateChanged evt)
        {
            cutscene = evt.Active;
            Ui.Show(chrome, !cutscene);
            barTop.EnableInClassList("px-letterbox-on", cutscene);
            barBottom.EnableInClassList("px-letterbox-on", cutscene);
            if (cutscene) banner.RemoveFromClassList("px-banner-on");
        }

        // ---- subtitles ----

        void OnDialogueLine(DialogueLine line, bool blocking)
        {
            if (!blocking && !save.Data.settings.subtitles) return;
            lineFromCutscene = false;
            ShowLine(line, blocking);
        }

        void OnDialogueHidden()
        {
            if (!lineFromCutscene) HideLine();
        }

        void OnCutsceneLine(DialogueLine line)
        {
            lineFromCutscene = true;
            ShowLine(line, false);
        }

        void OnCutsceneHidden()
        {
            if (lineFromCutscene) HideLine();
        }

        void ShowLine(DialogueLine line, bool blocking)
        {
            lineBlocking = blocking;
            bool hasSpeaker = !string.IsNullOrEmpty(line.speaker);
            Ui.Show(speaker, hasSpeaker);
            if (hasSpeaker) speaker.text = line.speaker;
            lineText.text = line.text;
            dialogueBox.EnableInClassList("px-dialogue-blocking", blocking);
            Ui.Show(continueHint, blocking);
            RefreshContinueHint();
            Ui.Show(dialogueBox, true);
        }

        void HideLine()
        {
            lineBlocking = false;
            Ui.Show(dialogueBox, false);
        }

        void RefreshContinueHint()
        {
            if (!lineBlocking) return;
            continueHint.text = input.Scheme == InputScheme.Touch
                ? Loc.T("hud.continue.touch")
                : Loc.T("hud.continue", input.Hint(GameButton.Interact));
        }

        void RebuildHints()
        {
            hints.Clear();
            bool touch = input.Scheme == InputScheme.Touch;
            Ui.Show(hints, !touch);
            if (touch) return;
            foreach (var (key, button) in HintRows)
            {
                var row = Ui.El("px-hint-row", hints);
                Ui.Text(Loc.T(key), "px-hint-name", row);
                Ui.Text(input.Hint(button), "px-keycap px-keycap-small", row);
            }
        }

        // ---- per frame ----

        public void Tick(float dt)
        {
            if (!Ui.IsShown(Root)) return;

            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                if (toastTimer <= 0f) Ui.Show(toast, false);
            }
            if (bannerTimer > 0f)
            {
                bannerTimer -= dt;
                if (bannerTimer <= 0f) banner.RemoveFromClassList("px-banner-on");
            }
            if (honourTimer > 0f)
            {
                honourTimer -= dt;
                if (honourTimer <= 0f) honourDelta.RemoveFromClassList("px-honour-delta-on");
            }
            damageRing.Tick(dt);

            if (player == null)
            {
                // Unity object destroyed by a scene change, or not spawned yet.
                player = null;
                Ui.Show(prompt, false);
                Ui.Show(crosshair, false);
                Ui.Show(marker, false);
                HideLabels(0);
                return;
            }

            bool playing = mode == GameMode.Playing && !paused;
            UpdateVitals();
            UpdatePrompt(playing);
            UpdateAim(playing);
            UpdateInsight();
            UpdateWorld();
        }

        void UpdateVitals()
        {
            float health = player.Health.Fraction;
            if (Mathf.Abs(health - healthShown) > 0.002f)
            {
                healthShown = health;
                healthFill.style.width = Length.Percent(Mathf.Clamp01(health) * 100f);
                healthFill.EnableInClassList("px-bar-fill-low", health < 0.3f);
            }
            float stamina = player.Stamina.Fraction;
            if (Mathf.Abs(stamina - staminaShown) > 0.002f)
            {
                staminaShown = stamina;
                staminaFill.style.width = Length.Percent(Mathf.Clamp01(stamina) * 100f);
            }
        }

        void UpdatePrompt(bool playing)
        {
            var focus = playing ? player.FocusedInteractable : null;
            if (focus == null)
            {
                if (shownInteractable != null || shownPrompt != null)
                {
                    shownInteractable = null;
                    shownPrompt = null;
                    Ui.Show(prompt, false);
                }
                return;
            }
            // The chariot swaps its prompt key between mount and dismount, so compare the key too.
            if (focus == shownInteractable && shownPrompt == focus.promptKey) return;
            shownInteractable = focus;
            shownPrompt = focus.promptKey;
            promptKey.text = input.Hint(GameButton.Interact);
            promptText.text = focus.Prompt;
            Ui.Show(prompt, true);
        }

        void UpdateAim(bool playing)
        {
            bool aiming = playing && !player.Health.IsDead && player.Loadout.Has(WeaponType.Bow) &&
                          (player.Combat.IsAiming || player.IsMounted);
            Ui.Show(crosshair, aiming);
            if (aiming) crosshair.SetDraw(player.Combat.Draw01);
        }

        void UpdateInsight()
        {
            var insight = player.Insight;
            bool unlocked = insight != null && insight.Unlocked;
            Ui.Show(insightBox, unlocked);
            if (!unlocked) return;
            insightBadge.Set(insight.Cooldown01, insight.IsActive);

            var ring = insight.IsActive ? ChakravyuhaRing.Current : null;
            if (ring == null || !ring.Unlocked)
            {
                if (shownGateSeconds != -2)
                {
                    shownGateSeconds = -2;
                    gateTimer.text = input.Hint(GameButton.Special);
                }
                return;
            }
            int seconds = ring.IsOpen ? 0 : Mathf.CeilToInt(ring.SecondsUntilOpen);
            if (seconds == shownGateSeconds) return;
            shownGateSeconds = seconds;
            gateTimer.text = seconds <= 0 ? Loc.T("hud.gate.open") : Loc.T("hud.gate.in", seconds);
        }

        void UpdateWorld()
        {
            var panel = Root.panel;
            if (panel == null || cutscene || !Services.TryGet<CameraRig>(out var rig) || rig.Camera == null)
            {
                Ui.Show(marker, false);
                HideLabels(0);
                return;
            }
            Camera camera = rig.Camera;
            Vector3 eye = camera.transform.position;

            int used = 0;
            var labels = WorldLabel.Active;
            for (int i = 0; i < labels.Count; i++)
            {
                var source = labels[i];
                Vector3 position = source.Position;
                if ((position - eye).sqrMagnitude > source.maxDistance * source.maxDistance) continue;
                if (camera.WorldToViewportPoint(position).z <= 0.1f) continue;

                var slot = GetSlot(used++);
                Vector2 point = RuntimePanelUtils.CameraTransformWorldToPanel(panel, position, camera);
                slot.Anchor.style.translate = new Translate(point.x, point.y);
                Ui.SetText(slot.Label, source.text);
                if (slot.Style != source.style)
                {
                    slot.Label.RemoveFromClassList(StyleClass(slot.Style));
                    slot.Style = source.style;
                    slot.Label.AddToClassList(StyleClass(slot.Style));
                }
                if (!slot.Shown)
                {
                    slot.Shown = true;
                    Ui.Show(slot.Anchor, true);
                }
            }
            HideLabels(used);

            UpdateMarker(panel, camera);
        }

        void UpdateMarker(IPanel panel, Camera camera)
        {
            Transform target = Services.TryGet<ObjectiveTracker>(out var tracker) ? tracker.Target : null;
            if (target == null)
            {
                Ui.Show(marker, false);
                return;
            }
            float distance = Vector3.Distance(player.transform.position, target.position);
            if (distance < 3f)
            {
                Ui.Show(marker, false);
                return;
            }

            Vector3 world = target.position + Vector3.up * MarkerHeight;
            Vector3 viewport = camera.WorldToViewportPoint(world);
            Vector2 point = RuntimePanelUtils.CameraTransformWorldToPanel(panel, world, camera);
            float width = Root.layout.width, height = Root.layout.height;
            if (float.IsNaN(width) || width < 10f || height < 10f)
            {
                Ui.Show(marker, false);
                return;
            }
            Vector2 centre = new Vector2(width * 0.5f, height * 0.5f);
            Vector2 offset = point - centre;
            bool behind = viewport.z <= 0.1f;
            if (behind) offset = -offset;
            float halfX = centre.x - MarkerMargin, halfY = centre.y - MarkerMargin;
            bool outside = behind || Mathf.Abs(offset.x) > halfX || Mathf.Abs(offset.y) > halfY;
            if (outside)
            {
                // Slide the marker along the ray from the screen centre until it meets the edge.
                if (offset.sqrMagnitude < 1f) offset = Vector2.down;
                float scale = Mathf.Min(halfX / Mathf.Max(1f, Mathf.Abs(offset.x)), halfY / Mathf.Max(1f, Mathf.Abs(offset.y)));
                offset *= scale;
            }
            point = centre + offset;
            marker.style.translate = new Translate(point.x, point.y);
            marker.EnableInClassList("px-marker-edge", outside);
            Ui.Show(marker, true);

            int metres = Mathf.RoundToInt(distance);
            if (metres != shownDistance)
            {
                shownDistance = metres;
                markerDistance.text = Loc.T("hud.metres", metres);
            }
        }

        LabelSlot GetSlot(int index)
        {
            while (labelPool.Count <= index)
            {
                var slot = new LabelSlot { Anchor = Ui.El("px-anchor", worldLayer), Style = WorldLabelStyle.Name };
                slot.Label = Ui.Text("", "px-world-label " + StyleClass(WorldLabelStyle.Name), slot.Anchor);
                Ui.Show(slot.Anchor, false);
                labelPool.Add(slot);
            }
            return labelPool[index];
        }

        void HideLabels(int from)
        {
            for (int i = from; i < labelPool.Count; i++)
            {
                if (!labelPool[i].Shown) continue;
                labelPool[i].Shown = false;
                Ui.Show(labelPool[i].Anchor, false);
            }
        }

        static string StyleClass(WorldLabelStyle style)
        {
            switch (style)
            {
                case WorldLabelStyle.Enemy: return "px-world-label-enemy";
                case WorldLabelStyle.Captain: return "px-world-label-captain";
                case WorldLabelStyle.Lore: return "px-world-label-lore";
                default: return "px-world-label-name";
            }
        }
    }
}
