using ProjectX.Characters;
using ProjectX.Core;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>
    /// End of the run. The ending is fixed, so this screen shows what the player achieved before the fall,
    /// and offers to light a lamp in Abhimanyu's memory.
    /// </summary>
    public sealed class ResultsScreen
    {
        public readonly VisualElement Root;
        readonly GameManager game;
        readonly SaveSystem save;
        readonly VisualElement rows;
        readonly Button lampButton, titleButton;
        readonly Label lampCount;
        readonly IconElement lampIcon;
        bool lampLit;

        public ResultsScreen(VisualElement parent, GameManager game, SaveSystem save)
        {
            this.game = game;
            this.save = save;
            Root = Ui.Layer("px-results", parent);
            Root.pickingMode = PickingMode.Position;
            var panel = Ui.El("px-panel px-results-panel", Root);
            Ui.Text(Loc.T("results.kicker"), "px-kicker", panel);
            Ui.Text(Loc.T("results.title"), "px-panel-title", panel);
            Ui.Text(Loc.T("results.epitaph"), "px-body px-results-epitaph", panel);
            rows = Ui.El("px-results-rows", panel);

            var lamp = Ui.El("px-lamp", panel);
            lampIcon = new IconElement(Glyph.Lamp, Palette.Dim, "px-lamp-icon");
            lamp.Add(lampIcon);
            lampCount = Ui.Text("", "px-small", lamp);

            var buttons = Ui.El("px-results-buttons", panel);
            lampButton = Ui.Button(Loc.T("results.lamp"), "px-button-primary", LightLamp, buttons);
            titleButton = Ui.Button(Loc.T("results.totitle"), null, game.ReturnToTitle, buttons);
            Ui.Show(Root, false);
        }

        public void SetVisible(bool visible)
        {
            if (visible == Ui.IsShown(Root)) return;
            Ui.Show(Root, visible);
            if (visible) Refresh();
        }

        void Refresh()
        {
            var stats = game.Stats;
            rows.Clear();
            Row("results.held", Ui.Clock(stats.secondsHeldAtCentre));
            Row("results.warriors", stats.warriorsDefeated.ToString());
            Row("results.named", stats.namedWarriorsDefeated.ToString());
            Row("results.maharathis", stats.maharathisDrivenBack.ToString());
            Row("results.echoes", Loc.T("results.outof", save.CountFlags(InsightAbility.EchoFlagPrefix), 3));
            Row("results.fate", stats.fateEventsSurvived.ToString());
            Row("results.time", Ui.Clock(stats.secondsPlayed));
            Row("results.deaths", stats.deaths.ToString());
            Row("results.honour", stats.honour.ToString(), true);

            lampLit = false;
            lampButton.SetEnabled(true);
            lampIcon.Set(Glyph.Lamp, Palette.Dim);
            RefreshLampCount();
            Ui.FocusSoon(lampButton);
        }

        void Row(string key, string value, bool strong = false)
        {
            var row = Ui.El(strong ? "px-results-row px-results-row-strong" : "px-results-row", rows);
            Ui.Text(Loc.T(key), "px-results-name", row);
            Ui.Text(value, "px-results-value", row);
        }

        // The lamp is counted on this device only. A shared counter needs a backend, which is out of scope.
        void LightLamp()
        {
            if (lampLit) return;
            lampLit = true;
            save.Data.lampsLit++;
            save.Save();
            lampButton.SetEnabled(false);
            lampIcon.Set(Glyph.Lamp, Palette.Saffron);
            if (Services.TryGet<AudioService>(out var audio)) audio.Play(Sfx.Bell, 0.8f);
            RefreshLampCount();
            Ui.FocusSoon(titleButton);
        }

        void RefreshLampCount()
        {
            int lit = save.Data.lampsLit;
            lampCount.text = lit > 0 ? Loc.T("results.lamps", lit) : Loc.T("results.nolamp");
        }
    }
}
