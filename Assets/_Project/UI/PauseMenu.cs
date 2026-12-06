using System;
using ProjectX.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectX.UI
{
    /// <summary>Pause menu with three pages: main, controls and settings.</summary>
    public sealed class PauseMenu
    {
        public readonly VisualElement Root;
        readonly GameManager game;
        readonly InputRouter input;
        readonly SaveSystem save;
        readonly VisualElement mainPage, controlsPage, settingsPage, controlsList;
        readonly Button resumeButton, qualityButton;
        readonly Label seed;
        readonly Slider master, music, sensitivity;
        readonly Toggle invertY, subtitles;
        bool settingsDirty;

        /// <summary>Asks the UI root to show the walkthrough. The callback runs when it closes.</summary>
        public Action<Action> WalkthroughRequested;

        public PauseMenu(VisualElement parent, GameManager game, InputRouter input, SaveSystem save)
        {
            this.game = game;
            this.input = input;
            this.save = save;
            Root = Ui.Layer("px-pause", parent);
            Root.pickingMode = PickingMode.Position;
            var panel = Ui.El("px-panel", Root);

            // main
            mainPage = Ui.El("px-page", panel);
            Ui.Text(Loc.T("pause.title"), "px-panel-title", mainPage);
            resumeButton = Ui.Button(Loc.T("pause.resume"), "px-button-primary", () => game.SetPaused(false), mainPage);
            Ui.Button(Loc.T("pause.controls"), null, () => ShowPage(controlsPage), mainPage);
            Ui.Button(Loc.T("pause.walkthrough"), null, () => WalkthroughRequested?.Invoke(null), mainPage);
            Ui.Button(Loc.T("pause.restart"), null, game.RestartFromCheckpoint, mainPage);
            Ui.Button(Loc.T("pause.settings"), null, () => ShowPage(settingsPage), mainPage);
            Ui.Button(Loc.T("pause.quit"), null, game.ReturnToTitle, mainPage);
            seed = Ui.Text("", "px-small", mainPage);

            // controls
            controlsPage = Ui.El("px-page", panel);
            Ui.Text(Loc.T("pause.controls"), "px-panel-title", controlsPage);
            controlsList = Ui.El("px-controls", controlsPage);
            Ui.Text(Loc.T("ctrl.chariot"), "px-small", controlsPage);
            Ui.Button(Loc.T("pause.back"), null, () => ShowPage(mainPage), controlsPage);

            // settings
            settingsPage = Ui.El("px-page px-settings", panel);
            Ui.Text(Loc.T("pause.settings"), "px-panel-title", settingsPage);
            master = AddSlider("settings.master", 0f, 1f, value => save.Data.settings.masterVolume = value);
            music = AddSlider("settings.music", 0f, 1f, value => save.Data.settings.musicVolume = value);
            sensitivity = AddSlider("settings.sensitivity", 0.3f, 2.5f, value => save.Data.settings.lookSensitivity = value);
            invertY = AddToggle("settings.invert", value => save.Data.settings.invertY = value);
            subtitles = AddToggle("settings.subtitles", value => save.Data.settings.subtitles = value);
            qualityButton = Ui.Button("", null, CycleQuality, settingsPage);
            Ui.Button(Loc.T("pause.back"), null, () => ShowPage(mainPage), settingsPage);

            Ui.Show(Root, false);
        }

        public void SetVisible(bool visible)
        {
            if (visible == Ui.IsShown(Root)) return;
            Ui.Show(Root, visible);
            if (visible)
            {
                seed.text = Loc.T("pause.seed", save.Data.runSeed);
                ShowPage(mainPage);
            }
            else
            {
                FlushSettings();
            }
        }

        public void OnSchemeChanged()
        {
            if (Ui.IsShown(Root) && Ui.IsShown(controlsPage)) ControlsList.Fill(controlsList, input);
        }

        void ShowPage(VisualElement page)
        {
            if (page != settingsPage) FlushSettings();
            Ui.Show(mainPage, page == mainPage);
            Ui.Show(controlsPage, page == controlsPage);
            Ui.Show(settingsPage, page == settingsPage);
            if (page == controlsPage) ControlsList.Fill(controlsList, input);
            if (page == settingsPage) LoadSettings();
            if (page == mainPage) Ui.FocusSoon(resumeButton);
        }

        void LoadSettings()
        {
            var settings = save.Data.settings;
            master.SetValueWithoutNotify(settings.masterVolume);
            music.SetValueWithoutNotify(settings.musicVolume);
            sensitivity.SetValueWithoutNotify(settings.lookSensitivity);
            invertY.SetValueWithoutNotify(settings.invertY);
            subtitles.SetValueWithoutNotify(settings.subtitles);
            RefreshQuality();
        }

        /// <summary>Writes settings to storage once, when the page closes, not on every slider tick.</summary>
        void FlushSettings()
        {
            if (!settingsDirty) return;
            settingsDirty = false;
            save.Save();
        }

        void Changed()
        {
            settingsDirty = true;
            game.ApplySettings();
        }

        Slider AddSlider(string key, float min, float max, Action<float> apply)
        {
            var slider = new Slider(Loc.T(key), min, max);
            slider.AddToClassList("px-field");
            slider.RegisterValueChangedCallback(evt =>
            {
                apply(evt.newValue);
                Changed();
            });
            settingsPage.Add(slider);
            return slider;
        }

        Toggle AddToggle(string key, Action<bool> apply)
        {
            var toggle = new Toggle(Loc.T(key));
            toggle.AddToClassList("px-field");
            toggle.RegisterValueChangedCallback(evt =>
            {
                apply(evt.newValue);
                Changed();
            });
            settingsPage.Add(toggle);
            return toggle;
        }

        void CycleQuality()
        {
            int count = QualitySettings.names.Length;
            if (count == 0) return;
            int current = save.Data.settings.quality < 0 ? QualitySettings.GetQualityLevel() : save.Data.settings.quality;
            save.Data.settings.quality = (current + 1) % count;
            Changed();
            RefreshQuality();
        }

        void RefreshQuality()
        {
            string[] names = QualitySettings.names;
            int level = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, Mathf.Max(0, names.Length - 1));
            qualityButton.text = Loc.T("settings.quality", names.Length > 0 ? names[level] : "-");
        }
    }
}
