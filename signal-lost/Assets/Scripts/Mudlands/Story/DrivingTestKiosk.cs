using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Effects;
using SignalLost.Inventory;
using SignalLost.NPC;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// Quest "The Written Test", at the Bayou DMV (12-06; it was a kiosk on its own). Speedy, the chimpanzee clerk, stands
    /// at the old test terminal outside the driving school, and the locals queue in front of him (<see cref="DmvLine"/>).
    /// The line never moves: you get to the front by beating it. Then Speedy hands you the Bayou Driver's Handbook (twelve
    /// swamp road rules, which double as Drunk Driving's rules), and next time you talk to him he gives the test: five
    /// questions drawn from the handbook, answers shuffled, four right to pass. A pass stamps the Learner's Permit into the
    /// pockets. A fail and he throws you to the back of the line, which comes running back to form up again, so it's
    /// another fight, the handbook again, and a retake with new questions.
    /// </summary>
    public sealed class DrivingTestKiosk : MonoBehaviour
    {
        private struct Question
        {
            public string Text, Rule;
            public string[] Answers;
            public int Right;
            public string Cheer;
        }

        // Each question is one handbook rule; a wrong answer shows the rule.
        private static readonly Question[] Pool =
        {
            new Question { Text = "A mudpuppy is crossing the road. You:", Answers = new[] { "Honk twice.", "Brake and wait for it.", "Get out and carry it across." }, Right = 0,
                Rule = "Mudpuppies have right of way. Honk twice and they give it back.", Cheer = "Correct! They love that." },
            new Question { Text = "A Hog Brute is standing in the road. You:", Answers = new[] { "Go round him.", "Ram him. Momentum!", "Flash your headlights." }, Right = 0,
                Rule = "Hog Brutes are not speed bumps. Hit anything that big and the car blows.", Cheer = "Correct. You'll live longer." },
            new Question { Text = "A wooden fence is across the road. You:", Answers = new[] { "Drive straight through it.", "Stop and climb over.", "Knock and ask the owner." }, Right = 0,
                Rule = "Wood is not an obstacle, it is a suggestion. Drive through it.", Cheer = "Correct! Wood is a suggestion." },
            new Question { Text = "The road dips into bog water. You:", Answers = new[] { "Go round it.", "Floor it. The car can swim.", "Honk at the water." }, Right = 0,
                Rule = "The car does not swim. Bog water stalls it.", Cheer = "Correct. The car does not swim." },
            new Question { Text = "How do you start the car?", Answers = new[] { "Chug your flask.", "Turn the key.", "Hot-wire it." }, Right = 0,
                Rule = "Your flask is the ignition. Hold {drink}, chug, and the car arrives.", Cheer = "Correct. Bottoms up." },
            new Question { Text = "How do you get out of a moving car?", Answers = new[] { "Press {drink}.", "Wait until it stops.", "Open the door politely." }, Right = 0,
                Rule = "To leave a moving car, press {drink}. The car won't survive. You will.", Cheer = "Correct. Tuck and roll." },
            new Question { Text = "Where may you park at camp?", Answers = new[] { "Nowhere. Everyone's sleeping.", "By the fire.", "On Cavendish." }, Right = 0,
                Rule = "No parking at camp. Everyone's sleeping.", Cheer = "Correct. Shh." },
            new Question { Text = "A red light means:", Answers = new[] { "Finish your drink first.", "Stop.", "The light is broken." }, Right = 0,
                Rule = "A red light means: finish your drink first.", Cheer = "Correct, locally." },
            // 12-06: four more, so a retake of five questions isn't the same test again.
            new Question { Text = "A Roadblock Turtle is parked in the road. You hit it:", Answers = new[] { "From the side.", "Head-on. Harder.", "With a strongly worded letter." }, Right = 0,
                Rule = "Hit a Roadblock Turtle from the side and it flips. Head-on, the turtle wins.", Cheer = "Correct. Flip, don't fight." },
            new Question { Text = "Your flask runs dry while you're driving. The car:", Answers = new[] { "Blows up.", "Coasts to a stop.", "Refills itself." }, Right = 0,
                Rule = "When the flask runs dry, the car blows up. Every ride ends with a bang.", Cheer = "Correct. Every ride ends with a bang." },
            new Question { Text = "Two more drinks would black you out. You:", Answers = new[] { "Wait it off. No car.", "Chug anyway.", "Drive faster." }, Right = 0,
                Rule = "Too drunk to chug? Then you're too drunk to drive. Wait it off.", Cheer = "Correct. Responsible. Ish." },
            new Question { Text = "Your car just blew up. When can you call another?", Answers = new[] { "In 30 seconds.", "Right away.", "Next Tuesday." }, Right = 0,
                Rule = "After a car blows, wait 30 seconds for the next one.", Cheer = "Correct. Patience." }
        };

        private const int Asked = 5, PassMark = 4;

        private static readonly string[] HandbookLines =
        {
            "...Next.",
            "Name? Doesn't matter. Here. The Bayou Driver's Handbook. Read it. All of it.",
            $"Five questions. Get four right. Talk to me when you're ready. I'll be here. I'm always here."
        };
        private static readonly string[] CutLines = { "HEY! Back of the line!", "No cutting! Take a number!", "Line starts back there, pal." };
        private static readonly string[] Typing = { "Hold on. Computer's thinking.", "*clack*  ...  *clack*", "...Question one." };

        [Tooltip("Speedy, the clerk who gives the test.")]
        [SerializeField] private NpcActor speedy;
        [SerializeField] private DmvLine line;

        private readonly List<int> picked = new List<int>();
        private int[] order = Array.Empty<int>();
        private int question = -1, right;
        private bool passed, handbookRead, starting, failing;
        private FirstPersonController lockedPlayer;

        /// <summary>The quest is on (the story sets it).</summary>
        public bool Ready { get; set; }
        public bool Passed => passed;
        public int Attempts { get; private set; }
        public int Failures { get; private set; }
        public NpcActor Speedy => speedy;
        public DmvLine Line => line;
        /// <summary>Nobody's in line: the player can get to the window.</summary>
        public bool AtFront => line == null || line.Clear;
        public event Action PassedTest;

        public void Configure(NpcActor clerk, DmvLine queue)
        {
            speedy = clerk;
            line = queue;
        }

        private void OnEnable()
        {
            if (line != null) { line.Cut += OnCut; line.Cleared += OnCleared; }
        }

        private void OnDisable()
        {
            if (line != null) { line.Cut -= OnCut; line.Cleared -= OnCleared; }
        }

        // 12-06 (Christian): the player is held in place while talking to Speedy and taking the test, so the throw to the
        // back of the line starts from where they stood at the window. Looking around still works.
        private bool Talking
        {
            get
            {
                var ui = DialogueUi.Current;
                return starting || question >= 0 || failing ||
                       (ui != null && ui.PopupOpen && speedy != null && ui.Owner == speedy.transform);
            }
        }

        private void Update()
        {
            if (!Talking) return;
            if (lockedPlayer == null) lockedPlayer = FindAnyObjectByType<FirstPersonController>();
            if (lockedPlayer != null && lockedPlayer.enabled) lockedPlayer.Stun(0.15f);
        }

        private void Say(params string[] lines)
        {
            NpcDialogue bubble = speedy != null ? speedy.Dialogue : null;
            if (bubble != null) bubble.Speak(lines);
        }

        private void OnCut()
        {
            if (Ready && !passed) Say(CutLines[Random.Range(0, CutLines.Length)]);
        }

        private void OnCleared()
        {
            if (!Ready || passed) return;
            Say("...Next!");
            Sfx.Play("shop_bell", 0.7f);
        }

        /// <summary>The player talked to Speedy. False: not the test's business (he makes small talk).</summary>
        public bool Talk(PlayerInteractor player)
        {
            if (!Ready || passed) return false;
            if (question >= 0 || starting || MudHud.Asking) return true;
            if (!AtFront)
            {
                // Talking to him with the line still standing is cutting.
                if (line != null) line.TurnOnPlayer();
                return true;
            }
            if (!handbookRead)
            {
                DialogueUi.Instance.BeginConversation(speedy.transform, "Speedy", "The Bayou DMV", HandbookLines, () =>
                {
                    handbookRead = true;
                    ShowHandbook();
                });
                return true;
            }
            StartCoroutine(Begin());
            return true;
        }

        private IEnumerator Begin()
        {
            starting = true;
            Attempts++;
            right = 0;
            // Five different rules, not the ones from last time if there are enough left.
            var choices = new List<int>();
            for (int i = 0; i < Pool.Length; i++) if (!picked.Contains(i)) choices.Add(i);
            if (choices.Count < Asked) { picked.Clear(); choices.Clear(); for (int i = 0; i < Pool.Length; i++) choices.Add(i); }
            order = new int[Asked];
            for (int i = 0; i < Asked; i++)
            {
                int at = Random.Range(0, choices.Count);
                order[i] = choices[at];
                picked.Add(choices[at]);
                choices.RemoveAt(at);
            }
            // He's called Speedy. He types with one finger.
            Say(Typing);
            Sfx.PlayAt("ui_click", transform.position + Vector3.up, 0.6f, 0.7f, 15f);
            yield return new WaitForSeconds(2.2f);
            starting = false;
            question = 0;
            Ask();
        }

        private static void ShowHandbook()
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < Pool.Length; i++) text.Append(i + 1).Append(". ").AppendLine(Keys(Pool[i].Rule));
            text.Append($"Test: {Asked} questions, {PassMark} right to pass. Ask Speedy when you're ready.");
            GameplayOverlay.Instance.ShowItemCard("Driver's Handbook", text.ToString(), new Color(1f, 0.78f, 0.34f), "READ BEFORE THE TEST");
        }

        // "{drink}" in the handbook text becomes the player's drink key (it also bails out of the car).
        private static string Keys(string text) => text.Replace("{drink}", SignalLost.Core.KeyBindings.Display("drink"));

        // The answers in a random order (the right one isn't always first).
        private int[] shuffle = Array.Empty<int>();

        private void Ask()
        {
            Question q = Pool[order[question]];
            shuffle = new[] { 0, 1, 2 };
            for (int i = 2; i > 0; i--) { int j = Random.Range(0, i + 1); (shuffle[i], shuffle[j]) = (shuffle[j], shuffle[i]); }
            var answers = new string[3];
            for (int i = 0; i < 3; i++) answers[i] = Keys(q.Answers[shuffle[i]]);
            MudHud.Ask($"BAYOU DMV  -  SPEEDY  -  QUESTION {question + 1} OF {Asked}", q.Text, answers, Answered);
        }

        private void Answered(int choice)
        {
            Question q = Pool[order[question]];
            bool correct = shuffle[choice] == q.Right;
            if (correct)
            {
                right++;
                MudHud.Toast(q.Cheer, new Color(0.6f, 1f, 0.6f), 1.8f);
                Sfx.Play("ui_click", 0.8f);
            }
            else
            {
                MudHud.Toast("Wrong! Rule: " + Keys(q.Rule), new Color(1f, 0.55f, 0.45f), 3.2f);
                Sfx.PlayAt("electric_sizzle", transform.position + Vector3.up * 1.5f, 0.5f, 1.4f, 20f);
            }
            question++;
            // A beat to read the feedback (the next question's panel would cover it).
            StartCoroutine(Next(correct ? 1.1f : 2.6f));
        }

        private IEnumerator Next(float pause)
        {
            yield return new WaitForSeconds(pause);
            if (question < Asked) { Ask(); yield break; }
            question = -1;
            if (right >= PassMark) Pass();
            else StartCoroutine(Fail());
        }

        private void Pass()
        {
            passed = true;
            Sfx.Play("quest_chime", 1f);
            MudHud.Toast($"Passed, {right} / {Asked}!", new Color(0.6f, 1f, 0.6f), 3f);
            Say($"{right} out of {Asked}. Fine. Hold still. *click*", "...That's your thumb again.");
            var pockets = PlayerInventory.Current;
            if (pockets != null) pockets.AddKeyItem(KeyItems.LearnersPermit);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, transform.position + Vector3.up * 1.5f, Vector3.up, 30, 0.08f, 3f, 70f, new Color(1f, 0.85f, 0.4f));
            string drink = Keys("{drink}");
            GameplayOverlay.Instance.ShowItemCard("Learner's Permit",
                "\"Everyone passes. Eventually.\" The photo is a thumb.\n" +
                $"<b>Hold {drink}</b>  chug from your scotch flask, and a car drops out of the sky. Drive it until it blows up.\n" +
                $"<b>WASD</b> drive, <b>Space</b> handbrake, <b>click</b> horn, <b>{drink}</b> bail out.\n" +
                "Run over small critters and smash through wood. Hit anything big or solid head-on and it explodes, stunning everything nearby.\n" +
                "Costs 2 drinks (no healing), then 30 s before the next car.",
                new Color(1f, 0.78f, 0.34f), "NEW ABILITY: DRUNK DRIVING");
            PassedTest?.Invoke();
        }

        private IEnumerator Fail()
        {
            failing = true;
            Failures++;
            handbookRead = false; // he hands the handbook over again before the retake
            Sfx.PlayAt("electric_sizzle", transform.position + Vector3.up * 1.5f, 1f, 0.9f, 30f);
            MudHud.Shout($"FAILED  {right} / {Asked}", new Color(1f, 0.45f, 0.35f), 2.4f);
            Say("FAILED. BACK OF THE LINE!");
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, transform.position + Vector3.up * 1.6f, Vector3.up, 40, 0.08f, 5f, 80f, new Color(1f, 0.85f, 0.4f));
            yield return new WaitForSeconds(1.2f);
            var player = FindAnyObjectByType<FirstPersonController>();
            if (line != null)
            {
                failing = false; // the throw takes over from here
                if (player != null) line.ThrowToBack(player.transform);
                yield return new WaitForSeconds(0.9f);
                line.Form(true);
            }
            failing = false;
        }
    }
}
