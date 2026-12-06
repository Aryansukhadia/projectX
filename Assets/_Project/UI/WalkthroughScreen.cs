using System;
using ProjectX.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>
    /// Six illustrated cards that teach the rules before the first run. Pictures are drawn in code,
    /// so the walkthrough adds nothing to the download.
    /// </summary>
    public sealed class WalkthroughScreen
    {
        const int CardCount = 6;
        const int ControlsCard = 2;

        public readonly VisualElement Root;
        readonly InputRouter input;
        readonly SaveSystem save;
        readonly Illustration picture;
        readonly VisualElement controls;
        readonly Label title, body, quote, counter;
        readonly Button back, next;
        readonly VisualElement[] dots = new VisualElement[CardCount];
        int index;
        Action onDone;

        public bool Visible { get; private set; }

        /// <summary>Raised when the walkthrough closes, so the UI root can restore the screen underneath.</summary>
        public event Action Closed;

        public WalkthroughScreen(VisualElement parent, InputRouter input, SaveSystem save)
        {
            this.input = input;
            this.save = save;
            Root = Ui.Layer("px-walk", parent);
            Root.pickingMode = PickingMode.Position;
            var card = Ui.El("px-walk-card", Root);

            var header = Ui.El("px-walk-header", card);
            counter = Ui.Text("", "px-kicker", header);
            Ui.Button(Loc.T("walk.skip"), "px-button-quiet", Finish, header);

            var stage = Ui.El("px-walk-stage", card);
            picture = new Illustration();
            stage.Add(picture);
            controls = Ui.El("px-walk-controls", stage);

            title = Ui.Text("", "px-walk-title", card);
            body = Ui.Text("", "px-body px-walk-body", card);
            quote = Ui.Text("", "px-walk-quote", card);

            var footer = Ui.El("px-walk-footer", card);
            back = Ui.Button(Loc.T("walk.back"), null, () => Go(index - 1), footer);
            var dotRow = Ui.El("px-walk-dots", footer);
            for (int i = 0; i < CardCount; i++) dots[i] = Ui.El("px-walk-dot", dotRow);
            next = Ui.Button(Loc.T("walk.next"), "px-button-primary", () => Go(index + 1), footer);
            Ui.Show(Root, false);
        }

        public void Show(Action done)
        {
            onDone = done;
            Visible = true;
            Ui.Show(Root, true);
            Go(0);
        }

        /// <summary>Redraws the controls card when the player switches device.</summary>
        public void OnSchemeChanged()
        {
            if (Visible && index == ControlsCard) ControlsList.Fill(controls, input);
        }

        void Go(int target)
        {
            if (target >= CardCount)
            {
                Finish();
                return;
            }
            index = Mathf.Max(0, target);
            string prefix = "walk." + (index + 1);
            counter.text = Loc.T("walk.counter", index + 1, CardCount);
            title.text = Loc.T(prefix + ".title");
            body.text = Loc.T(prefix + ".body");
            quote.text = Loc.T(prefix + ".quote");

            bool showControls = index == ControlsCard;
            Ui.Show(controls, showControls);
            Ui.Show(picture, !showControls);
            if (showControls) ControlsList.Fill(controls, input);
            else picture.SetCard(index);

            for (int i = 0; i < CardCount; i++) dots[i].EnableInClassList("px-walk-dot-on", i == index);
            back.SetEnabled(index > 0);
            next.text = Loc.T(index == CardCount - 1 ? "walk.begin" : "walk.next");
            Ui.FocusSoon(next);
        }

        void Finish()
        {
            Visible = false;
            Ui.Show(Root, false);
            if (!save.Data.walkthroughSeen)
            {
                save.Data.walkthroughSeen = true;
                save.Save();
            }
            var done = onDone;
            onDone = null;
            Closed?.Invoke();
            done?.Invoke();
        }

        /// <summary>The picture on a card.</summary>
        sealed class Illustration : VisualElement
        {
            int card;

            public Illustration()
            {
                AddToClassList("px-walk-picture");
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Paint;
            }

            public void SetCard(int index)
            {
                card = index;
                MarkDirtyRepaint();
            }

            void Paint(MeshGenerationContext context)
            {
                Rect r = contentRect;
                if (r.width < 10f || r.height < 10f) return;
                var p = context.painter2D;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                switch (card)
                {
                    case 0: Hero(p, r); break;
                    case 1: Formation(p, r); break;
                    case 3: Weapons(p, r); break;
                    case 4: Fate(p, r); break;
                    default: Lotus(p, r); break;
                }
            }

            // A boy with a bow against the rising sun, the formation on the horizon.
            static void Hero(Painter2D p, Rect r)
            {
                float h = r.height;
                Vector2 sun = Glyphs.P(r, 0.7f, 0.42f);
                p.fillColor = Palette.Alpha(Palette.Saffron, 0.25f);
                Glyphs.Circle(p, sun, h * 0.36f, true);
                p.fillColor = Palette.Alpha(Palette.Gold, 0.85f);
                Glyphs.Circle(p, sun, h * 0.22f, true);

                p.strokeColor = Palette.Maroon;
                p.lineWidth = 3f;
                for (int i = 0; i < 4; i++) Glyphs.Arc(p, Glyphs.P(r, 0.7f, 0.84f), h * (0.1f + i * 0.07f), 180f, 360f);

                p.strokeColor = Palette.Alpha(Palette.Parchment, 0.6f);
                p.lineWidth = 3f;
                Glyphs.Line(p, Glyphs.P(r, 0.04f, 0.84f), Glyphs.P(r, 0.96f, 0.84f));

                p.strokeColor = Palette.Parchment;
                p.fillColor = Palette.Parchment;
                p.lineWidth = Mathf.Max(5f, h * 0.028f);
                float x = 0.3f;
                Glyphs.Circle(p, Glyphs.P(r, x, 0.3f), h * 0.055f, true);
                Glyphs.Line(p, Glyphs.P(r, x, 0.38f), Glyphs.P(r, x, 0.62f));
                Glyphs.Line(p, Glyphs.P(r, x, 0.62f), Glyphs.P(r, x - 0.035f, 0.84f));
                Glyphs.Line(p, Glyphs.P(r, x, 0.62f), Glyphs.P(r, x + 0.04f, 0.84f));
                Vector2 hand = Glyphs.P(r, x + 0.09f, 0.45f);
                Glyphs.Line(p, Glyphs.P(r, x, 0.43f), hand);
                Glyphs.Line(p, Glyphs.P(r, x, 0.43f), Glyphs.P(r, x + 0.03f, 0.5f));

                p.strokeColor = Palette.Saffron;
                float bow = h * 0.24f;
                Vector2 centre = new Vector2(hand.x - bow * 0.55f, hand.y);
                Glyphs.Arc(p, centre, bow, -62f, 62f);
                p.lineWidth = 2f;
                Glyphs.Line(p, Glyphs.OnCircle(centre, bow, -62f), Glyphs.OnCircle(centre, bow, 62f));
            }

            // Seven rings seen from above, each with one gate, and the hero outside.
            static void Formation(Painter2D p, Rect r)
            {
                Vector2 centre = Glyphs.P(r, 0.5f, 0.5f);
                float outer = Mathf.Min(r.width, r.height) * 0.46f;
                for (int i = 0; i < 7; i++)
                {
                    float radius = outer * (1f - i * 0.125f);
                    float gap = 90f + i * 47f;
                    p.strokeColor = i % 2 == 0 ? Palette.Gold : Palette.Alpha(Palette.Parchment, 0.75f);
                    p.lineWidth = Mathf.Max(4f, outer * 0.035f);
                    Glyphs.Arc(p, centre, radius, gap + 11f, gap + 349f);
                }
                p.fillColor = Palette.Saffron;
                Glyphs.Circle(p, centre, outer * 0.05f, true);

                // The hero and the way in.
                Vector2 hero = new Vector2(centre.x, centre.y + outer + 14f);
                p.fillColor = Palette.Saffron;
                p.BeginPath();
                p.MoveTo(hero + new Vector2(0f, -12f));
                p.LineTo(hero + new Vector2(10f, 8f));
                p.LineTo(hero + new Vector2(-10f, 8f));
                p.ClosePath();
                p.Fill();
                p.strokeColor = Palette.Alpha(Palette.Saffron, 0.8f);
                p.lineWidth = 3f;
                Glyphs.Line(p, hero + new Vector2(0f, -16f), new Vector2(centre.x, centre.y + outer * 0.9f));
            }

            // Bow, sword and shield struck out. The wheel remains.
            static void Weapons(Painter2D p, Rect r)
            {
                Glyph[] glyphs = { Glyph.Bow, Glyph.Sword, Glyph.Shield, Glyph.Wheel };
                float size = Mathf.Min(r.height * 0.6f, r.width / 5.2f);
                float gap = (r.width - size * 4f) / 5f;
                for (int i = 0; i < glyphs.Length; i++)
                {
                    var cell = new Rect(r.x + gap + i * (size + gap), r.y + (r.height - size) * 0.5f, size, size);
                    bool last = i == glyphs.Length - 1;
                    Glyphs.Draw(p, glyphs[i], cell, last ? Palette.Saffron : Palette.Parchment);
                    if (!last) Glyphs.Strike(p, cell);
                }
            }

            // A fate banner under a troubled sky.
            static void Fate(Painter2D p, Rect r)
            {
                float size = r.height * 0.26f;
                Glyphs.Draw(p, Glyph.Vulture, new Rect(r.x + r.width * 0.14f, r.y + r.height * 0.06f, size, size),
                    Palette.Alpha(Palette.Parchment, 0.7f));
                Glyphs.Draw(p, Glyph.Dust, new Rect(r.x + r.width * 0.68f, r.y + r.height * 0.06f, size * 1.3f, size),
                    Palette.Alpha(Palette.Parchment, 0.5f));

                var banner = new Rect(r.x + r.width * 0.14f, r.y + r.height * 0.44f, r.width * 0.72f, r.height * 0.4f);
                p.fillColor = Palette.Alpha(Palette.Maroon, 0.9f);
                p.strokeColor = Palette.Gold;
                p.lineWidth = 4f;
                p.BeginPath();
                p.MoveTo(new Vector2(banner.xMin, banner.yMin));
                p.LineTo(new Vector2(banner.xMax, banner.yMin));
                p.LineTo(new Vector2(banner.xMax, banner.yMax));
                p.LineTo(new Vector2(banner.xMin, banner.yMax));
                p.ClosePath();
                p.Fill();
                p.Stroke();

                float icon = banner.height * 0.66f;
                Glyphs.Draw(p, Glyph.Conch,
                    new Rect(banner.x + banner.height * 0.2f, banner.y + (banner.height - icon) * 0.5f, icon, icon),
                    Palette.Gold);
                p.strokeColor = Palette.Parchment;
                p.lineWidth = Mathf.Max(5f, banner.height * 0.09f);
                float left = banner.x + banner.height * 1.1f;
                Glyphs.Line(p, new Vector2(left, banner.y + banner.height * 0.36f),
                    new Vector2(banner.xMax - banner.height * 0.6f, banner.y + banner.height * 0.36f));
                p.strokeColor = Palette.Alpha(Palette.Parchment, 0.55f);
                Glyphs.Line(p, new Vector2(left, banner.y + banner.height * 0.66f),
                    new Vector2(banner.xMax - banner.height * 0.25f, banner.y + banner.height * 0.66f));
            }

            // A glowing lotus.
            static void Lotus(Painter2D p, Rect r)
            {
                Vector2 centre = Glyphs.P(r, 0.5f, 0.52f);
                float size = Mathf.Min(r.width, r.height);
                for (int i = 3; i >= 1; i--)
                {
                    p.fillColor = Palette.Alpha(Palette.Gold, 0.07f * (4 - i));
                    Glyphs.Circle(p, centre, size * 0.15f * i, true);
                }
                float lotus = size * 0.56f;
                Glyphs.Draw(p, Glyph.Lotus, new Rect(centre.x - lotus * 0.5f, centre.y - lotus * 0.55f, lotus, lotus),
                    Palette.Saffron);
            }
        }
    }
}
