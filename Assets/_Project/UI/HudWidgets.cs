using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>Aim dot with a ring that fills as the bow is drawn.</summary>
    public sealed class Crosshair : VisualElement
    {
        float draw;

        public Crosshair()
        {
            AddToClassList("px-crosshair");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Paint;
        }

        public void SetDraw(float draw01)
        {
            if (Mathf.Abs(draw01 - draw) < 0.01f) return;
            draw = draw01;
            MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext context)
        {
            Rect r = contentRect;
            if (r.width < 4f) return;
            var p = context.painter2D;
            Vector2 centre = r.center;
            p.fillColor = Palette.Parchment;
            Glyphs.Circle(p, centre, 3f, true);
            p.lineWidth = 2f;
            p.strokeColor = Palette.Alpha(Palette.Parchment, 0.45f);
            Glyphs.Circle(p, centre, r.width * 0.42f, false);
            if (draw <= 0.01f) return;
            p.lineWidth = 4f;
            p.lineCap = LineCap.Round;
            p.strokeColor = draw >= 0.99f ? Palette.Saffron : Palette.Gold;
            Glyphs.Arc(p, centre, r.width * 0.42f, -90f, -90f + 359.9f * draw);
        }
    }

    /// <summary>Arcs around the hero that point toward recent hits.</summary>
    public sealed class DamageRing : VisualElement
    {
        const int Slots = 4;
        const float Life = 1.2f;

        readonly float[] angles = new float[Slots];
        readonly float[] timers = new float[Slots];
        int nextSlot;
        bool anyActive;

        public DamageRing()
        {
            AddToClassList("px-damage-ring");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Paint;
        }

        /// <summary>Angle in degrees clockwise from straight ahead on screen.</summary>
        public void Add(float screenAngle)
        {
            angles[nextSlot] = screenAngle;
            timers[nextSlot] = Life;
            nextSlot = (nextSlot + 1) % Slots;
            anyActive = true;
            MarkDirtyRepaint();
        }

        public void Tick(float dt)
        {
            if (!anyActive) return;
            anyActive = false;
            for (int i = 0; i < Slots; i++)
            {
                if (timers[i] <= 0f) continue;
                timers[i] -= dt;
                anyActive |= timers[i] > 0f;
            }
            MarkDirtyRepaint();
        }

        public void ClearHits()
        {
            for (int i = 0; i < Slots; i++) timers[i] = 0f;
            anyActive = false;
            MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext context)
        {
            Rect r = contentRect;
            if (r.width < 4f) return;
            var p = context.painter2D;
            p.lineCap = LineCap.Round;
            p.lineWidth = 9f;
            float radius = r.width * 0.46f;
            for (int i = 0; i < Slots; i++)
            {
                if (timers[i] <= 0f) continue;
                p.strokeColor = Palette.Alpha(Palette.Saffron, Mathf.Clamp01(timers[i] / Life) * 0.9f);
                float centre = angles[i] - 90f;
                Glyphs.Arc(p, r.center, radius, centre - 22f, centre + 22f);
            }
        }
    }

    /// <summary>Seven-segment wheel that shows which ring of the formation the hero is in.</summary>
    public sealed class RingIndicator : VisualElement
    {
        int ring = 1, count = 7;

        public RingIndicator()
        {
            AddToClassList("px-ring-indicator");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Paint;
        }

        public void Set(int currentRing, int ringCount)
        {
            ring = currentRing;
            count = Mathf.Max(1, ringCount);
            MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext context)
        {
            Rect r = contentRect;
            if (r.width < 4f) return;
            var p = context.painter2D;
            p.lineCap = LineCap.Butt;
            float radius = r.width * 0.42f;
            float step = 360f / count;
            for (int i = 0; i < count; i++)
            {
                int number = i + 1;
                p.lineWidth = number == ring ? 9f : 6f;
                p.strokeColor = number < ring ? Palette.Gold : number == ring ? Palette.Saffron : Palette.Dim;
                float start = -90f + i * step + 4f;
                Glyphs.Arc(p, r.center, radius, start, start + step - 8f);
            }
        }
    }

    /// <summary>Round cooldown badge for the Insight ability.</summary>
    public sealed class CooldownBadge : VisualElement
    {
        float cooldown;
        bool active;

        public CooldownBadge()
        {
            AddToClassList("px-insight-badge");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Paint;
        }

        public void Set(float cooldown01, bool isActive)
        {
            if (Mathf.Abs(cooldown01 - cooldown) < 0.01f && active == isActive) return;
            cooldown = cooldown01;
            active = isActive;
            MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext context)
        {
            Rect r = contentRect;
            if (r.width < 4f) return;
            var p = context.painter2D;
            bool ready = cooldown <= 0.01f;
            Color color = active ? Palette.Saffron : ready ? Palette.Gold : Palette.Dim;
            float inset = r.width * 0.2f;
            Glyphs.Draw(p, Glyph.Lotus, new Rect(r.x + inset, r.y + inset, r.width - inset * 2f, r.height - inset * 2f), color);
            p.lineWidth = 4f;
            p.lineCap = LineCap.Round;
            p.strokeColor = Palette.Dim;
            Glyphs.Circle(p, r.center, r.width * 0.46f, false);
            if (ready) return;
            p.strokeColor = Palette.Gold;
            Glyphs.Arc(p, r.center, r.width * 0.46f, -90f, -90f + 359.9f * (1f - cooldown));
        }
    }
}
