namespace ProjectX.EditorTools.Content
{
    /// <summary>English source text for the four acts: objectives, lesson prompts and every conversation.</summary>
    public static class StoryContent
    {
        const string Narrator = "";
        const string Abhimanyu = "Abhimanyu";
        const string Yudhishthira = "Yudhishthira";
        const string Bhima = "Bhima";
        const string Sumitra = "Sumitra";
        const string Uttara = "Uttara";
        const string Arjuna = "Arjuna, remembered";
        const string Drona = "Dronacharya";

        public static void Fill(ContentBuilder b)
        {
            Names(b);
            Act1(b);
            Echoes(b);
            Act2(b);
            Act3(b);
            Act4(b);
        }

        static void Names(ContentBuilder b)
        {
            b.Text("name.yudhishthira", "Yudhishthira");
            b.Text("name.bhima", "Bhima");
            b.Text("name.sumitra", "Sumitra");
            b.Text("name.uttara", "Uttara");
            b.Text("name.wounded", "the wounded soldier");
            b.Text("prompt.rescue", "Help {0}");
            b.Text("prompt.wheel", "Lift the chariot wheel");
        }

        static void Act1(ContentBuilder b)
        {
            b.Text("lesson.move", "Move with the stick or WASD. Hold {0} to run. {1} to jump.");
            b.Text("lesson.melee", "{0} to strike. Keep holding for a heavy blow.");
            b.Text("lesson.block", "Hold {0} to raise your shield. Blows from the front lose their force.");
            b.Text("lesson.dodge", "{0} to roll. Nothing can touch you mid-roll.");
            b.Text("lesson.bow", "Hold {0} to aim. Hold {1} to draw, release to loose. A full draw hits hardest.");
            b.Text("lesson.mount", "{0} to mount the chariot.");
            b.Text("lesson.chariot", "Forward and back to drive, left and right to steer. Hold {0} to draw the bow as you ride.");
            b.Text("lesson.rideout", "Mount the chariot with {0} and ride out through the north gate.");

            b.Text("obj.act1.yudhishthira", "Speak with Yudhishthira at the command tent");
            b.Text("obj.act1.bhima", "Train with Bhima at the practice ground");
            b.Text("obj.act1.dummies", "Break the training dummies ({0}/{1})");
            b.Text("obj.act1.block", "Raise your shield and hold it");
            b.Text("obj.act1.dodge", "Roll clear");
            b.Text("obj.act1.targets", "Shoot the archery targets ({0}/{1})");
            b.Text("obj.act1.sumitra", "Meet Sumitra at the chariot");
            b.Text("obj.act1.mount", "Mount the chariot");
            b.Text("obj.act1.flags", "Drive through the flags ({0}/{1})");
            b.Text("obj.act1.return", "Return to Yudhishthira");
            b.Text("obj.act1.rideout", "Ride out through the north gate");
            b.Text("toast.keepsake", "Uttara's keepsake: your health is raised.");

            b.Dialogue("act1.intro",
                (Narrator, "Kurukshetra. The thirteenth day of the war."),
                (Narrator, "Arjuna has been drawn far to the south by warriors sworn to die fighting him. Without him, the Pandava camp wakes to bad news."),
                (Abhimanyu, "The elders are gathered at the command tent. Uncle Yudhishthira has sent for me."));

            b.Dialogue("act1.mission",
                (Yudhishthira, "Abhimanyu. Come closer, child."),
                (Yudhishthira, "Drona has drawn up his army as the Chakravyuha. Seven turning rings of men. It grinds our soldiers down and nothing we send comes back."),
                (Yudhishthira, "Only four of us know how to break it. Your father and Krishna are far away. Pradyumna is not here. That leaves you."),
                (Abhimanyu, "I know the way in. I heard my father teach it to my mother before I was born."),
                (Abhimanyu, "But she fell asleep before he told her the way out. I never learned it."),
                (Yudhishthira, "Then open the way, and we will be one step behind you. Bhima and all our host will hold the breach. You will not need a way out."),
                (Abhimanyu, "Then today I break the unbreakable."),
                (Yudhishthira, "Go to Bhima first. He will see that your arm is ready. Then to Sumitra, who drives your chariot."));

            b.Dialogue("act1.bhima.intro",
                (Bhima, "Nephew! So they are sending the cub into the wheel."),
                (Bhima, "Good. Show me the sword first. Break those dummies. Do not tickle them."));

            b.Dialogue("act1.bhima.done",
                (Bhima, "Ha! You hit like your father and you move like your mother's brother."),
                (Bhima, "Remember: a shield for what you can see, a roll for what you cannot."),
                (Bhima, "Now the bow. Three targets, by the fence. Hold your draw until it is full."));

            b.Dialogue("act1.bow.done",
                (Bhima, "Three for three. Drona himself will know whose son you are."),
                (Bhima, "Sumitra is waiting with your chariot. Go. And nephew, I will be right behind you today. I swear it."));

            b.Dialogue("act1.sumitra.intro",
                (Sumitra, "Prince. The horses are fed and the axle is sound."),
                (Sumitra, "I will say this once, because it is my duty. This is a heavy task, and Drona is no ordinary enemy. Think before you ride."),
                (Abhimanyu, "I have thought, Sumitra. Take the reins with me. Let us see how she turns."),
                (Sumitra, "As you say. Climb up and take her through the flags."));

            b.Dialogue("act1.sumitra.done",
                (Sumitra, "She answers you well. When the press is thick, speed is your armour. Do not stop moving."),
                (Sumitra, "Yudhishthira waits to bless you. I will have her ready at the gate."));

            b.Dialogue("act1.blessing",
                (Yudhishthira, "You are ready. I can see it."),
                (Yudhishthira, "Break the first ring and do not look back. We follow through the gap you make."),
                (Abhimanyu, "Give me your blessing, uncle."),
                (Yudhishthira, "May your strength grow with every step, son of Subhadra. Ride."));

            b.Dialogue("act1.uttara",
                (Uttara, "They told me before you did. You are going into the wheel."),
                (Abhimanyu, "Only to open it. The others follow me in."),
                (Uttara, "Then take this. It is the thread from our wedding. I have tied a knot in it for each of us. Three knots."),
                (Abhimanyu, "Three?"),
                (Uttara, "Come back and I will tell you."),
                (Narrator, "You tie the thread around your wrist."));

            b.Dialogue("idle.yudhishthira",
                (Yudhishthira, "Finish your preparations, child. The sun is climbing."));
            b.Dialogue("idle.bhima",
                (Bhima, "Still here? Go on. My mace is getting bored."));
            b.Dialogue("idle.sumitra",
                (Sumitra, "The horses are restless, prince. They know what day it is."));
            b.Dialogue("idle.uttara",
                (Uttara, "Go. I will be at the gate when you ride home."));
            b.Dialogue("idle.wounded",
                ("Wounded soldier", "Water... and then on with you, prince. Do not stop for me."));
        }

        static void Echoes(ContentBuilder b)
        {
            // Garbha Smriti: what Abhimanyu heard in the womb. The fourth fragment, the way out, does not exist.
            b.Dialogue("echo.1",
                (Narrator, "A memory older than your first breath."),
                (Arjuna, "Listen, Subhadra. The wheel has seven rings, and every ring turns. Do not strike the wall. Wait for the gates to stand in line."));
            b.Dialogue("echo.2",
                (Arjuna, "Each ring answers to one captain. His men look to him before every step. Break him, and the gate he guards will open."),
                (Narrator, "Your mother's breathing is slow and even. She is still listening."));
            b.Dialogue("echo.3",
                (Arjuna, "At the centre they will come at you from every side at once. And to come out again, you must..."),
                (Narrator, "The voice goes on, but the listener has fallen asleep. Whatever came next, you never heard it."));

            b.Dialogue("lore.1",
                (Narrator, "A whisper in the dust: 'Drona drew this wheel to capture Yudhishthira alive. It was never meant for a boy.'"));
            b.Dialogue("lore.2",
                (Narrator, "A whisper in the dust: 'Jayadratha once begged Shiva for the strength to hold back the Pandavas. He was granted one day. Not Arjuna. Only one day.'"));
            b.Dialogue("lore.3",
                (Narrator, "A whisper in the dust: 'Far to the south a conch answers a conch. Krishna and Arjuna are winning. They do not know yet.'"));
        }

        static void Act2(ContentBuilder b)
        {
            b.Text("obj.act2.drive", "Drive to the Chakravyuha");
            b.Text("obj.act2.breakgate", "Break the outer gate");
            b.Text("obj.act2.enter", "Enter the breach");
            b.Text("lesson.gate", "Arrows weaken the gate. Hold {0} to draw as you ride, or ram it at full speed.");
            b.Text("toast.rescued", "A soldier lives because you stopped. Honour gained.");

            b.Dialogue("act2.intro",
                (Narrator, "The field of Kurukshetra. On the horizon the Chakravyuha turns like a millstone."),
                (Sumitra, "There it is, prince. Their outer gate faces us. I will give you speed. You give them arrows."));

            b.Dialogue("act2.arjuna",
                (Narrator, "Far to the south, dust rises in a great column. Gandiva sounds inside it like thunder."),
                (Abhimanyu, "Father. The Samshaptakas have him ringed, and still they cannot hold him."),
                (Narrator, "He is too far to hear you. Today the wheel is yours alone."));

            b.Dialogue("act2.wounded.thanks",
                ("Wounded soldier", "The prince himself... I will tell them. I will tell them all that you stopped."));

            b.Dialogue("act2.gate",
                (Sumitra, "The outer gate! Shields locked, archers above. Break it before it turns away from us."));

            b.Dialogue("act2.gate.broken",
                (Narrator, "The outer ring splits. Behind you, the Pandava conches roar."));

            b.Dialogue("act2.breach",
                (Bhima, "It is open! Go, nephew, go! We are at your wheels!"),
                (Sumitra, "The lanes inside are too tight for the horses. I will bring the chariot round behind you. Go on foot, and go fast."),
                (Abhimanyu, "Follow close. All of you."));
        }

        static void Act3(ContentBuilder b)
        {
            b.Text("obj.act3.captain", "Ring {0}: bring down the ring captain");
            b.Text("obj.act3.named", "Face {0}");
            b.Text("obj.act3.gate", "Pass the gate when it aligns");
            b.Text("lesson.gate.align", "The gate is unlocked. Wait for the turning wall to line up with it, then run through. The conch sounds when it opens.");
            b.Text("toast.ring.cleared", "Ring {0} of {1} broken. Progress saved.");

            b.Dialogue("act3.intro",
                (Narrator, "Inside the wheel. Walls of shields turn on every side, and the way you came is already sliding out of sight."),
                (Abhimanyu, "Seven rings. Find the captain, break him, and pass when the gates stand in line. Just as father said."));

            b.Dialogue("act3.jayadratha",
                (Narrator, "Behind you, the breach."),
                ("Jayadratha", "Close the gap! By the boon of Shiva, not one Pandava passes me today!"),
                (Bhima, "ABHIMANYU! Hold on! We are coming through!"),
                (Narrator, "Bhima's mace falls again and again. Jayadratha does not give one step."));

            b.Dialogue("act3.alone",
                (Narrator, "The gap closes. The voices of your uncles fade behind the shields."),
                (Abhimanyu, "Then I go on alone. The only way left is in."));

            b.Dialogue("act3.lakshmana",
                ("Lakshmana", "Cousin. I am Lakshmana, son of Duryodhana. My father says you are only a boy."),
                (Abhimanyu, "So are you. Stand aside, and both our mothers keep their sons."),
                ("Lakshmana", "You know I cannot."),
                (Abhimanyu, "I know."));

            b.Dialogue("act3.lakshmana.fallen",
                (Narrator, "Lakshmana falls. Somewhere in the wheel, Duryodhana cries out. It is not the cry of a king."));

            b.Dialogue("act3.centre",
                (Narrator, "The sixth gate lies behind you. No one has ever come this far."),
                (Sumitra, "Prince! I found a lane. Climb up. The centre is open ground."),
                (Narrator, "Ahead, six chariots are waiting. Their banners are the greatest in the Kaurava army."));
        }

        static void Act4(ContentBuilder b)
        {
            b.Text("obj.act4.p1", "Hold the centre from your chariot");
            b.Text("obj.act4.p2", "Fight on foot with your bow");
            b.Text("obj.act4.p3", "Hold them with sword and shield");
            b.Text("obj.act4.wheel", "Take up the chariot wheel");
            b.Text("obj.act4.p4", "Fight on with the wheel");
            b.Text("obj.act4.p5", "Stand");
            b.Text("toast.act4.strike", "{0} takes aim.");
            b.Text("toast.act4.chariot", "Your charioteer and horses are gone. You fight on foot.");
            b.Text("toast.act4.bow", "Your bow is broken.");
            b.Text("toast.act4.shield", "Your shield is shattered.");
            b.Text("toast.act4.sword", "Your sword is broken.");
            b.Text("toast.act4.wheel", "The wheel is slow and heavy, and it sweeps all around you. {0} to swing.");
            b.Text("toast.act4.unarmed", "The wheel is shattered. You have your hands.");

            b.Dialogue("act4.intro",
                (Narrator, "The centre of the Chakravyuha."),
                ("Duryodhana", "One boy has broken six rings of my army! Acharya, is there no one who can stop him?"),
                (Drona, "Not one of us. Not in fair combat. Look at him: there is no gap between his arrows."),
                (Drona, "If he is to be stopped, we must do it together. May we be forgiven for it."),
                (Abhimanyu, "Six against one, and none of you will come alone? Then come together. I am the son of Arjuna."));

            b.Dialogue("act4.kripa",
                (Narrator, "Kripacharya's arrow does not seek you. It finds Sumitra, and the reins fall slack."));

            b.Dialogue("act4.ashwatthama",
                (Narrator, "Ashwatthama looses at the horses. The chariot pitches over and throws you to the ground."));

            b.Dialogue("act4.drona",
                (Drona, "While that bow is in his hand, the gods themselves could not bring him down."),
                (Drona, "Karna. Not from the front. Cut it from behind him."));

            b.Dialogue("act4.karna",
                (Narrator, "Karna hesitates. Then his arrow flies from behind you, and your bow breaks in your hands."),
                (Abhimanyu, "From behind? Is this how the great ones fight? Then come: I still have a sword."));

            b.Dialogue("act4.kritavarma",
                (Narrator, "Kritavarma's shafts strike the same place again and again. Your shield splits and falls from your arm."));

            b.Dialogue("act4.brihadbala",
                (Narrator, "Brihadbala, king of Kosala, drives his arrow into the blade. Your sword snaps at the hilt."));

            b.Dialogue("act4.wheel",
                (Narrator, "By the wreck of your chariot lies a wheel. It is the only weapon left on the field that is yours."));

            b.Dialogue("act4.wheel.broken",
                (Narrator, "You raise the wheel like the discus of your uncle Krishna, and for a moment all six fall back."),
                (Narrator, "Then they loose together. The wheel breaks apart in your hands."));

            b.Dialogue("act4.dushasana",
                (Narrator, "A seventh warrior steps into the ring, mace in hand. He is not one of the six. He is the son of Dushasana."),
                ("Dushasana's son", "You have no chariot, no bow, no sword. Yield, son of Arjuna."),
                (Abhimanyu, "I have my hands. And I have not finished."));

            b.Dialogue("act4.end.fall",
                (Narrator, "They strike each other at the same moment. Both fall."),
                (Narrator, "For a breath the whole wheel is silent."));

            b.Dialogue("act4.end.rise",
                (Narrator, "Dushasana's son rises first."));

            b.Dialogue("act4.end.epilogue",
                (Narrator, "So fell Abhimanyu on the thirteenth day. He was sixteen years old."),
                (Narrator, "He knew the way in and not the way out, and he went in all the same."),
                (Narrator, "It took six of the greatest warriors of the age, fighting together and against their own law, to bring him down."),
                (Narrator, "That evening Arjuna returned to a silent camp. He swore that Jayadratha would not see another sunset."),
                (Narrator, "In time Uttara bore a son, Parikshit. Through him the line of the Pandavas lived on."));
        }
    }
}
