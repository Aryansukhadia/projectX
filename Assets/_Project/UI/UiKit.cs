using System;
using ProjectX.Core;
using ProjectX.Daiva;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>Colours shared by code-drawn UI. The same values are in ProjectX.uss.</summary>
    public static class Palette
    {
        public static readonly Color Saffron = new Color32(0xF4, 0xA0, 0x24, 0xFF);
        public static readonly Color Gold = new Color32(0xE8, 0xC1, 0x5A, 0xFF);
        public static readonly Color Maroon = new Color32(0x5A, 0x12, 0x20, 0xFF);
        public static readonly Color Ink = new Color32(0x1B, 0x14, 0x16, 0xFF);
        public static readonly Color Parchment = new Color32(0xF3, 0xE6, 0xCF, 0xFF);
        public static readonly Color Blood = new Color32(0xD8, 0x3A, 0x2E, 0xFF);
        public static readonly Color Dim = new Color(0.95f, 0.9f, 0.81f, 0.28f);

        public static Color Alpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }

    /// <summary>Short builders so the screens read as layout, not boilerplate.</summary>
    public static class Ui
    {
        public static VisualElement El(string className, VisualElement parent = null)
        {
            var element = new VisualElement();
            if (!string.IsNullOrEmpty(className)) AddClasses(element, className);
            element.pickingMode = PickingMode.Ignore;
            parent?.Add(element);
            return element;
        }

        public static Label Text(string text, string className, VisualElement parent = null)
        {
            var label = new Label(text);
            if (!string.IsNullOrEmpty(className)) AddClasses(label, className);
            label.pickingMode = PickingMode.Ignore;
            parent?.Add(label);
            return label;
        }

        public static Button Button(string text, string className, Action onClick, VisualElement parent = null)
        {
            var button = new Button(() =>
            {
                if (Services.TryGet<AudioService>(out var audio)) audio.Play(Sfx.UiClick, 0.6f);
                onClick?.Invoke();
            }) { text = text };
            AddClasses(button, "px-button");
            if (!string.IsNullOrEmpty(className)) AddClasses(button, className);
            parent?.Add(button);
            return button;
        }

        /// <summary>Full-screen layer. Layers ignore the pointer unless a screen opts in.</summary>
        public static VisualElement Layer(string className, VisualElement parent)
        {
            var layer = El("px-layer", parent);
            if (!string.IsNullOrEmpty(className)) AddClasses(layer, className);
            return layer;
        }

        public static void Show(VisualElement element, bool visible)
        {
            var wanted = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != wanted) element.style.display = wanted;
        }

        public static bool IsShown(VisualElement element) => element.style.display != DisplayStyle.None;

        public static void SetText(Label label, string text)
        {
            if (!ReferenceEquals(label.text, text) && label.text != text) label.text = text;
        }

        /// <summary>Gives keyboard and gamepad navigation a starting point once the element is laid out.</summary>
        public static void FocusSoon(VisualElement element) => element.schedule.Execute(element.Focus).StartingIn(50);

        public static string Clock(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60}:{total % 60:00}";
        }

        static void AddClasses(VisualElement element, string classNames)
        {
            if (classNames.IndexOf(' ') < 0)
            {
                element.AddToClassList(classNames);
                return;
            }
            foreach (var name in classNames.Split(' '))
                if (name.Length > 0) element.AddToClassList(name);
        }
    }

    public enum Glyph { Bow, Sword, Shield, Wheel, Fist, Lotus, Conch, Dust, Elephant, Eye, Axle, Banner, Vulture, Lamp }

    /// <summary>
    /// Small vector icons drawn with Painter2D, so the prototype ships no sprite files.
    /// Swap for real art by replacing <see cref="IconElement"/> with an Image.
    /// </summary>
    public static class Glyphs
    {
        public static Glyph For(DaivaIcon icon)
        {
            switch (icon)
            {
                case DaivaIcon.Conch: return Glyph.Conch;
                case DaivaIcon.Bow: return Glyph.Bow;
                case DaivaIcon.Dust: return Glyph.Dust;
                case DaivaIcon.Elephant: return Glyph.Elephant;
                case DaivaIcon.Wheel: return Glyph.Wheel;
                case DaivaIcon.Eye: return Glyph.Eye;
                case DaivaIcon.Axle: return Glyph.Axle;
                case DaivaIcon.Banner: return Glyph.Banner;
                case DaivaIcon.Vulture: return Glyph.Vulture;
                default: return Glyph.Lotus;
            }
        }

        public static Vector2 P(Rect r, float x, float y) => new Vector2(r.x + r.width * x, r.y + r.height * y);

        public static void Circle(Painter2D p, Vector2 centre, float radius, bool fill)
        {
            p.BeginPath();
            p.Arc(centre, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            p.ClosePath();
            if (fill) p.Fill();
            else p.Stroke();
        }

        public static void Line(Painter2D p, Vector2 a, Vector2 b)
        {
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.Stroke();
        }

        public static void Arc(Painter2D p, Vector2 centre, float radius, float fromDegrees, float toDegrees)
        {
            p.BeginPath();
            p.Arc(centre, radius, Angle.Degrees(fromDegrees), Angle.Degrees(toDegrees));
            p.Stroke();
        }

        public static Vector2 OnCircle(Vector2 centre, float radius, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            return new Vector2(centre.x + Mathf.Cos(rad) * radius, centre.y + Mathf.Sin(rad) * radius);
        }

        public static void Draw(Painter2D p, Glyph glyph, Rect r, Color color)
        {
            float size = Mathf.Min(r.width, r.height);
            p.strokeColor = color;
            p.fillColor = color;
            p.lineWidth = Mathf.Max(2f, size * 0.07f);
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            switch (glyph)
            {
                case Glyph.Bow:
                {
                    Vector2 c = P(r, 0.3f, 0.5f);
                    float radius = size * 0.45f;
                    Arc(p, c, radius, -65f, 65f);
                    Line(p, OnCircle(c, radius, -65f), OnCircle(c, radius, 65f));
                    Line(p, P(r, 0.22f, 0.5f), P(r, 0.94f, 0.5f));
                    Line(p, P(r, 0.94f, 0.5f), P(r, 0.82f, 0.4f));
                    Line(p, P(r, 0.94f, 0.5f), P(r, 0.82f, 0.6f));
                    break;
                }
                case Glyph.Sword:
                    Line(p, P(r, 0.2f, 0.84f), P(r, 0.84f, 0.14f));
                    Line(p, P(r, 0.22f, 0.6f), P(r, 0.44f, 0.82f));
                    break;
                case Glyph.Shield:
                    p.BeginPath();
                    p.MoveTo(P(r, 0.5f, 0.1f));
                    p.LineTo(P(r, 0.86f, 0.24f));
                    p.QuadraticCurveTo(P(r, 0.86f, 0.72f), P(r, 0.5f, 0.93f));
                    p.QuadraticCurveTo(P(r, 0.14f, 0.72f), P(r, 0.14f, 0.24f));
                    p.ClosePath();
                    p.Stroke();
                    Circle(p, P(r, 0.5f, 0.48f), size * 0.09f, true);
                    break;
                case Glyph.Wheel:
                {
                    Vector2 c = P(r, 0.5f, 0.5f);
                    float radius = size * 0.42f;
                    Circle(p, c, radius, false);
                    Circle(p, c, size * 0.08f, true);
                    for (int i = 0; i < 8; i++) Line(p, c, OnCircle(c, radius, i * 45f));
                    break;
                }
                case Glyph.Fist:
                    Circle(p, P(r, 0.5f, 0.5f), size * 0.28f, false);
                    Line(p, P(r, 0.36f, 0.44f), P(r, 0.64f, 0.44f));
                    break;
                case Glyph.Lotus:
                {
                    Vector2 root = P(r, 0.5f, 0.84f);
                    float length = size * 0.66f;
                    float[] angles = { -90f, -52f, -128f, -18f, -162f };
                    for (int i = 0; i < angles.Length; i++)
                    {
                        float reach = length * (i == 0 ? 1f : i < 3 ? 0.88f : 0.7f);
                        Vector2 tip = OnCircle(root, reach, angles[i]);
                        Vector2 mid = (root + tip) * 0.5f;
                        Vector2 along = (tip - root).normalized;
                        Vector2 side = new Vector2(-along.y, along.x) * (reach * 0.3f);
                        p.BeginPath();
                        p.MoveTo(root);
                        p.QuadraticCurveTo(mid + side, tip);
                        p.QuadraticCurveTo(mid - side, root);
                        p.ClosePath();
                        p.Stroke();
                    }
                    break;
                }
                case Glyph.Conch:
                    Arc(p, P(r, 0.44f, 0.5f), size * 0.34f, 35f, 325f);
                    Arc(p, P(r, 0.48f, 0.5f), size * 0.18f, 70f, 290f);
                    Line(p, P(r, 0.72f, 0.3f), P(r, 0.96f, 0.5f));
                    Line(p, P(r, 0.72f, 0.7f), P(r, 0.96f, 0.5f));
                    break;
                case Glyph.Dust:
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 0.28f + i * 0.22f;
                        p.BeginPath();
                        p.MoveTo(P(r, 0.08f, y));
                        p.QuadraticCurveTo(P(r, 0.29f, y - 0.14f), P(r, 0.5f, y));
                        p.QuadraticCurveTo(P(r, 0.71f, y + 0.14f), P(r, 0.92f, y));
                        p.Stroke();
                    }
                    break;
                case Glyph.Elephant:
                    Circle(p, P(r, 0.44f, 0.4f), size * 0.26f, false);
                    Arc(p, P(r, 0.72f, 0.4f), size * 0.17f, -90f, 90f);
                    p.BeginPath();
                    p.MoveTo(P(r, 0.44f, 0.64f));
                    p.QuadraticCurveTo(P(r, 0.4f, 0.94f), P(r, 0.68f, 0.88f));
                    p.Stroke();
                    Line(p, P(r, 0.3f, 0.6f), P(r, 0.16f, 0.74f));
                    break;
                case Glyph.Eye:
                    p.BeginPath();
                    p.MoveTo(P(r, 0.06f, 0.5f));
                    p.QuadraticCurveTo(P(r, 0.5f, 0.06f), P(r, 0.94f, 0.5f));
                    p.QuadraticCurveTo(P(r, 0.5f, 0.94f), P(r, 0.06f, 0.5f));
                    p.ClosePath();
                    p.Stroke();
                    Circle(p, P(r, 0.5f, 0.5f), size * 0.12f, true);
                    break;
                case Glyph.Axle:
                    Circle(p, P(r, 0.2f, 0.5f), size * 0.15f, false);
                    Circle(p, P(r, 0.8f, 0.5f), size * 0.15f, false);
                    p.BeginPath();
                    p.MoveTo(P(r, 0.35f, 0.5f));
                    p.LineTo(P(r, 0.44f, 0.5f));
                    p.LineTo(P(r, 0.48f, 0.3f));
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(P(r, 0.52f, 0.7f));
                    p.LineTo(P(r, 0.56f, 0.5f));
                    p.LineTo(P(r, 0.65f, 0.5f));
                    p.Stroke();
                    break;
                case Glyph.Banner:
                    Line(p, P(r, 0.26f, 0.08f), P(r, 0.26f, 0.94f));
                    p.BeginPath();
                    p.MoveTo(P(r, 0.26f, 0.12f));
                    p.LineTo(P(r, 0.9f, 0.3f));
                    p.LineTo(P(r, 0.26f, 0.52f));
                    p.ClosePath();
                    p.Fill();
                    break;
                case Glyph.Vulture:
                    p.BeginPath();
                    p.MoveTo(P(r, 0.05f, 0.36f));
                    p.QuadraticCurveTo(P(r, 0.3f, 0.16f), P(r, 0.5f, 0.48f));
                    p.QuadraticCurveTo(P(r, 0.7f, 0.16f), P(r, 0.95f, 0.36f));
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(P(r, 0.3f, 0.72f));
                    p.QuadraticCurveTo(P(r, 0.42f, 0.6f), P(r, 0.52f, 0.78f));
                    p.QuadraticCurveTo(P(r, 0.62f, 0.6f), P(r, 0.74f, 0.72f));
                    p.Stroke();
                    break;
                case Glyph.Lamp:
                    p.BeginPath();
                    p.MoveTo(P(r, 0.12f, 0.64f));
                    p.QuadraticCurveTo(P(r, 0.5f, 1.02f), P(r, 0.88f, 0.64f));
                    p.ClosePath();
                    p.Fill();
                    p.BeginPath();
                    p.MoveTo(P(r, 0.5f, 0.1f));
                    p.QuadraticCurveTo(P(r, 0.7f, 0.42f), P(r, 0.5f, 0.58f));
                    p.QuadraticCurveTo(P(r, 0.3f, 0.42f), P(r, 0.5f, 0.1f));
                    p.ClosePath();
                    p.Fill();
                    break;
            }
        }

        /// <summary>Diagonal red stroke that marks a broken weapon.</summary>
        public static void Strike(Painter2D p, Rect r)
        {
            p.strokeColor = Palette.Blood;
            p.lineWidth = Mathf.Max(3f, Mathf.Min(r.width, r.height) * 0.1f);
            p.lineCap = LineCap.Round;
            Line(p, P(r, 0.12f, 0.12f), P(r, 0.88f, 0.88f));
        }
    }

    /// <summary>One vector icon. Repaints only when its glyph, colour or broken state changes.</summary>
    public sealed class IconElement : VisualElement
    {
        Glyph glyph;
        Color color;
        bool struck;

        public IconElement(Glyph glyph, Color color, string className = "px-icon")
        {
            this.glyph = glyph;
            this.color = color;
            pickingMode = PickingMode.Ignore;
            AddToClassList(className);
            generateVisualContent += Paint;
        }

        public void Set(Glyph newGlyph, Color newColor, bool isStruck = false)
        {
            if (glyph == newGlyph && color == newColor && struck == isStruck) return;
            glyph = newGlyph;
            color = newColor;
            struck = isStruck;
            MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext context)
        {
            Rect r = contentRect;
            if (r.width < 2f || r.height < 2f) return;
            var painter = context.painter2D;
            Glyphs.Draw(painter, glyph, r, color);
            if (struck) Glyphs.Strike(painter, r);
        }
    }

    /// <summary>The control list for the active device. Shared by the walkthrough and the pause menu.</summary>
    public static class ControlsList
    {
        static readonly (string key, GameButton button)[] Rows =
        {
            ("ctrl.sprint", GameButton.Sprint), ("ctrl.jump", GameButton.Jump), ("ctrl.dodge", GameButton.Dodge),
            ("ctrl.attack", GameButton.Attack), ("ctrl.aim", GameButton.Aim), ("ctrl.block", GameButton.Block),
            ("ctrl.interact", GameButton.Interact), ("ctrl.special", GameButton.Special)
        };

        public static void Fill(VisualElement container, InputRouter input)
        {
            container.Clear();
            string scheme = input.Scheme == InputScheme.Gamepad ? "pad" : input.Scheme == InputScheme.Touch ? "touch" : "kbm";
            Row(container, Loc.T("ctrl.move"), Loc.T($"ctrl.{scheme}.move"));
            Row(container, Loc.T("ctrl.look"), Loc.T($"ctrl.{scheme}.look"));
            foreach (var (key, button) in Rows) Row(container, Loc.T(key), input.Hint(button));
            Row(container, Loc.T("ctrl.heavy"), Loc.T("ctrl.hold", input.Hint(GameButton.Attack)));
            Row(container, Loc.T("ctrl.pause"), Loc.T($"ctrl.{scheme}.pause"));
        }

        static void Row(VisualElement container, string action, string control)
        {
            var row = Ui.El("px-control-row", container);
            Ui.Text(control, "px-keycap", row);
            Ui.Text(action, "px-control-name", row);
        }
    }
}
