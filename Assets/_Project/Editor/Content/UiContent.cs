namespace ProjectX.EditorTools.Content
{
    /// <summary>Text used by the UI screens: title, walkthrough, HUD, pause, results and touch controls.</summary>
    public static class UiContent
    {
        public static void Fill(ContentBuilder b)
        {
            // Loading
            b.Text("loading.tip1", "\"Today, you break the unbreakable.\"");
            b.Text("loading.tip2", "The gates of the Chakravyuha open only when the rings align. Listen for the conch.");
            b.Text("loading.tip3", "A roll passes through a blow that a shield cannot stop.");
            b.Text("loading.tip4", "Abhimanyu learned the way in before he was born. No one taught him the way out.");
            b.Text("loading.tip5", "A full draw of the bow flies faster and strikes harder. A quick tap is a weak shot.");
            b.Text("loading.tip6", "Find the lotus echoes in the camp. They wake a memory that marks the ring captains.");

            // Title
            b.Text("title.kicker", "KURUKSHETRA · DAY 13");
            b.Text("title.name", "Chakravyuha");
            b.Text("title.subtitle", "The Thirteenth Day");
            b.Text("title.story1", "Drona has raised the Chakravyuha: seven turning rings that no army can break.");
            b.Text("title.story2", "Arjuna, who knows its secret, has been lured to the far side of the field.");
            b.Text("title.story3", "You are Abhimanyu, his son, sixteen years old. You know the way in. You were never told the way out.");
            b.Text("title.play", "Play");
            b.Text("title.newgame", "New game");
            b.Text("title.continue", "Continue");
            b.Text("title.how", "How to play");
            b.Text("title.footer", "Prototype build. Progress is saved in this browser.");
            b.Text("title.lamps", "Lamps lit for Abhimanyu on this device: {0}");

            // Walkthrough
            b.Text("walk.skip", "Skip");
            b.Text("walk.back", "Back");
            b.Text("walk.next", "Next");
            b.Text("walk.begin", "Begin");
            b.Text("walk.counter", "{0} OF {1}");
            b.Text("walk.1.title", "Who you are");
            b.Text("walk.1.body", "Abhimanyu, 16, son of Arjuna. Only you can open the Chakravyuha for the Pandava army.");
            b.Text("walk.1.quote", "\"Today, you break the unbreakable.\"");
            b.Text("walk.2.title", "The Chakravyuha");
            b.Text("walk.2.body", "Seven rings turn around the centre. Defeat each ring's captain to unlock its gate.");
            b.Text("walk.2.quote", "\"Push inward when the gates align.\"");
            b.Text("walk.3.title", "Move and look");
            b.Text("walk.3.body", "These are the controls for the device you are using. They are also in the pause menu.");
            b.Text("walk.3.quote", "\"The camera stays behind you. Turn it to turn the fight.\"");
            b.Text("walk.4.title", "Fight");
            b.Text("walk.4.body", "Bow at range, sword up close, shield to block, roll to escape. Hold the strike for a heavy blow.");
            b.Text("walk.4.quote", "\"You will lose weapons. Adapt.\"");
            b.Text("walk.5.title", "Fate");
            b.Text("walk.5.body", "A banner announces each turn of fate: a conch, a dust storm, a maddened elephant. No two runs are the same.");
            b.Text("walk.5.quote", "\"The battlefield changes. Read the signs.\"");
            b.Text("walk.6.title", "Curiosity");
            b.Text("walk.6.body", "Glowing lotuses hide in the camp. Each one wakes a memory and strengthens your Insight.");
            b.Text("walk.6.quote", "\"Listen for your mother's memory.\"");

            // Controls list
            b.Text("ctrl.move", "Move");
            b.Text("ctrl.look", "Look");
            b.Text("ctrl.sprint", "Run");
            b.Text("ctrl.jump", "Jump");
            b.Text("ctrl.dodge", "Dodge roll");
            b.Text("ctrl.attack", "Strike, or draw the bow while aiming");
            b.Text("ctrl.aim", "Aim the bow (hold)");
            b.Text("ctrl.block", "Raise the shield (hold)");
            b.Text("ctrl.interact", "Talk, mount, pick up");
            b.Text("ctrl.special", "Insight");
            b.Text("ctrl.heavy", "Heavy strike");
            b.Text("ctrl.hold", "Hold {0}");
            b.Text("ctrl.pause", "Pause");
            b.Text("ctrl.chariot", "Chariot: forward and back drive, left and right steer. The bow works while you ride.");
            b.Text("ctrl.kbm.move", "W A S D");
            b.Text("ctrl.kbm.look", "Mouse");
            b.Text("ctrl.kbm.pause", "Esc / P");
            b.Text("ctrl.pad.move", "Left stick");
            b.Text("ctrl.pad.look", "Right stick");
            b.Text("ctrl.pad.pause", "Start");
            b.Text("ctrl.touch.move", "Left thumb");
            b.Text("ctrl.touch.look", "Drag right side");
            b.Text("ctrl.touch.pause", "Pause button");

            // HUD
            b.Text("hud.hint.attack", "Strike");
            b.Text("hud.hint.aim", "Aim bow");
            b.Text("hud.hint.dodge", "Roll");
            b.Text("hud.hint.block", "Shield");
            b.Text("hud.hint.special", "Insight");
            b.Text("hud.fallen", "You have fallen");
            b.Text("hud.honour", "Honour {0}");
            b.Text("hud.ring", "Ring {0} of {1}");
            b.Text("hud.continue", "{0} to continue");
            b.Text("hud.continue.touch", "Tap to continue");
            b.Text("hud.gate.open", "Gate open");
            b.Text("hud.gate.in", "Gate aligns in {0}s");
            b.Text("hud.metres", "{0} m");

            // Pause
            b.Text("pause.title", "Paused");
            b.Text("pause.resume", "Resume");
            b.Text("pause.controls", "Controls");
            b.Text("pause.walkthrough", "How to play");
            b.Text("pause.restart", "Restart from last checkpoint");
            b.Text("pause.settings", "Settings");
            b.Text("pause.quit", "Quit to title");
            b.Text("pause.back", "Back");
            b.Text("pause.seed", "Fate seed of this run: {0}");
            b.Text("settings.master", "Volume");
            b.Text("settings.music", "Music");
            b.Text("settings.sensitivity", "Look sensitivity");
            b.Text("settings.invert", "Invert vertical look");
            b.Text("settings.subtitles", "Subtitles for narration");
            b.Text("settings.quality", "Graphics quality: {0}");

            // Results
            b.Text("results.kicker", "THE THIRTEENTH DAY ENDS");
            b.Text("results.title", "Abhimanyu has fallen");
            b.Text("results.epitaph", "He could not be beaten in a fair fight, so six great warriors broke the rules of war. This is what he did before the end.");
            b.Text("results.held", "Time held at the centre");
            b.Text("results.warriors", "Warriors defeated");
            b.Text("results.named", "Named warriors defeated");
            b.Text("results.maharathis", "Maharathis driven back");
            b.Text("results.echoes", "Womb memories found");
            b.Text("results.outof", "{0} of {1}");
            b.Text("results.fate", "Fate events survived");
            b.Text("results.time", "Time played");
            b.Text("results.deaths", "Times fallen before the centre");
            b.Text("results.honour", "Honour");
            b.Text("results.lamp", "Light a lamp for Abhimanyu");
            b.Text("results.totitle", "Return to title");
            b.Text("results.lamps", "Lamps lit on this device: {0}");
            b.Text("results.nolamp", "No lamp has been lit yet.");

            // Touch buttons
            b.Text("touch.attack", "Strike");
            b.Text("touch.bow", "Bow");
            b.Text("touch.jump", "Jump");
            b.Text("touch.dodge", "Roll");
            b.Text("touch.block", "Shield");
            b.Text("touch.interact", "Act");
            b.Text("touch.special", "Insight");
        }
    }
}
