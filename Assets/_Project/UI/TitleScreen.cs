using System;
using ProjectX.Core;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>Title screen: the story so far in three lines and one button to start.</summary>
    public sealed class TitleScreen
    {
        public readonly VisualElement Root;
        readonly GameManager game;
        readonly Button playButton, continueButton;
        readonly Label lamps;

        /// <summary>Asks the UI root to show the walkthrough. The callback runs when it closes.</summary>
        public Action<Action> WalkthroughRequested;

        public TitleScreen(VisualElement parent, GameManager game)
        {
            this.game = game;
            Root = Ui.Layer("px-title", parent);
            var panel = Ui.El("px-title-panel", Root);
            Ui.Text(Loc.T("title.kicker"), "px-kicker", panel);
            Ui.Text(Loc.T("title.name"), "px-title-name", panel);
            Ui.Text(Loc.T("title.subtitle"), "px-title-subtitle", panel);
            var story = Ui.El("px-title-story", panel);
            Ui.Text(Loc.T("title.story1"), "px-body", story);
            Ui.Text(Loc.T("title.story2"), "px-body", story);
            Ui.Text(Loc.T("title.story3"), "px-body", story);

            var buttons = Ui.El("px-title-buttons", panel);
            continueButton = Ui.Button(Loc.T("title.continue"), "px-button-primary", game.Continue, buttons);
            playButton = Ui.Button(Loc.T("title.play"), "px-button-primary", OnPlay, buttons);
            Ui.Button(Loc.T("title.how"), null, () => WalkthroughRequested?.Invoke(null), buttons);
            lamps = Ui.Text("", "px-small", panel);
            Ui.Text(Loc.T("title.footer"), "px-small px-title-footer", Root);
            Ui.Show(Root, false);
        }

        public void SetVisible(bool visible)
        {
            if (visible && !Ui.IsShown(Root)) Refresh();
            Ui.Show(Root, visible);
        }

        void Refresh()
        {
            bool canContinue = game.CanContinue;
            Ui.Show(continueButton, canContinue);
            playButton.text = Loc.T(canContinue ? "title.newgame" : "title.play");
            playButton.EnableInClassList("px-button-primary", !canContinue);
            int lit = game.Save.Data.lampsLit;
            Ui.Show(lamps, lit > 0);
            if (lit > 0) lamps.text = Loc.T("title.lamps", lit);
            Ui.FocusSoon(canContinue ? continueButton : playButton);
        }

        void OnPlay()
        {
            if (game.Save.Data.walkthroughSeen || WalkthroughRequested == null) game.NewGame();
            else WalkthroughRequested(game.NewGame);
        }
    }
}
