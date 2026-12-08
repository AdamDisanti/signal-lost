using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace SignalLost.Story
{
    /// <summary>
    /// Rebuilding Vrenn's wrecked Skimmer (docs/desert-revamp.md, Act 2; Marshal Mo's go-kart Pit Crew Tryout until the
    /// 12-05 space rework, which kept its two timed stages and added the salvage before them).
    /// <list type="number">
    /// <item><b>Salvage</b> (untimed, <see cref="BeginSalvage"/>). The crash threw the eight parts round the site; each has a
    /// scanner signal. Picking one up (E) sends it to its spot on the tarp by the hull.</item>
    /// <item><b>Build</b> (timed). The hull lies bare on two ruin slabs; the parts are on the tarp. The player picks a part
    /// up (E), carries it to the hull and fits it (E, aiming at the hull; a ghost shows where it goes when it fits now).
    /// Order matters: the thrust manifold before the ion drive and the side thrusters (they hang off its ends), the drive
    /// before the saddle, the control yoke before the bow pods; and a bow pod only fits a bow mount, a side thruster only
    /// the manifold's ends (12-07 restyle). A refused part costs time and a heckle.</item>
    /// <item><b>Bolts</b> (timed). The player is frozen and the view goes round the two bow pods and the two side thrusters. The mouse aims the bolt
    /// driver at a bolt; each shows a key (W, A, S or D). Hold it and the torque gauge climbs: release in the green.
    /// Under is loose (do it again), over strips the bolt (a penalty). Any order.</item>
    /// </list>
    /// Over either timed stage's limit, the repair is failed and can be retried. Vrenn grades a pass out of ten by the
    /// total time. The story arms it (<see cref="Ready"/>) and listens for <see cref="Finished"/> and <see cref="Heckle"/>.
    /// (The code keeps the go-kart's names: wheels are the bow pods and side thrusters, nuts their bolts, the wrench the bolt driver.)
    /// </summary>
    public sealed partial class PitCrewTryout : MonoBehaviour, IInteractable
    {
        public enum Phase { Idle, Countdown, Build, Torque, Done }

        [Serializable]
        public sealed class Socket
        {
            public Transform at;
            public KartPart.Kind kind;
            [NonSerialized] public KartPart part;
        }

        [SerializeField] private KartPart[] parts = Array.Empty<KartPart>();
        [Tooltip("Where each part goes, its +X outward for the wheels. Wheels are torqued in this order.")]
        [SerializeField] private Socket[] sockets = Array.Empty<Socket>();
        [Tooltip("The drive chain, shown once the engine and the rear axle are both in.")]
        [SerializeField] private GameObject chain;
        [Tooltip("The impact wrench shown during the torque stage: its socket tip at the origin, pointing along +Z.")]
        [SerializeField] private Transform wrench;
        [Tooltip("A see-through material for the ghost of a part that fits.")]
        [SerializeField] private Material ghostMaterial;
        [SerializeField] private Transform focus;
        [Tooltip("The Skimmer as a vehicle, once it's rebuilt: getting on goes through here.")]
        [SerializeField] private KartVehicle vehicle;
        [SerializeField, Min(10f)] private float buildLimit = 110f; // 90 until 12-07 (Lawson: 20 s more to assemble the speeder)
        [SerializeField, Min(5f)] private float torqueLimit = 40f;
        [Tooltip("A total this fast or faster scores ten; the two limits together score one.")]
        [SerializeField, Min(1f)] private float perfectTime = 60f;
        [SerializeField, Min(0f)] private float refusePenalty = 3f, slipPenalty = 1f, stripPenalty = 2f;
        [SerializeField, Min(2f)] private float leaveDistance = 18f;
        [Tooltip("The green band on the torque gauge (0-1).")]
        [SerializeField] private Vector2 torqueGreen = new Vector2(0.7f, 0.88f);

        public const int NutsPerWheel = 5;

        public bool Ready { get; set; }
        public Phase Current => phase;
        public bool Working => phase != Phase.Idle;
        public bool Assembling => phase == Phase.Build;
        public KartPart Carried { get; private set; }
        public int Attempts { get; private set; }
        public float BuildTime => buildClock;
        public float TorqueTime => torqueClock;
        public int FittedCount { get { int n = 0; foreach (KartPart p in parts) if (p != null && p.Fitted) n++; return n; } }
        public int PartCount => parts.Length;
        public IReadOnlyList<KartPart> Parts => parts;
        public IReadOnlyList<Socket> Sockets => sockets;
        public Transform Wrench => wrench;
        public KartVehicle Vehicle => vehicle;
        /// <summary>Passed?, the total time in seconds (penalties included), and Vrenn's score out of ten (0 on a fail).</summary>
        public event Action<bool, float, int> Finished;
        /// <summary>A line for Vrenn to shout (a refused part, a stripped bolt...).</summary>
        public event Action<string> Heckle;
        /// <summary>A part was salvaged: how many are found, out of how many.</summary>
        public event Action<int, int> Salvaged;

        /// <summary>The salvage stage is on: the thrown parts can be picked up (no clock).</summary>
        public bool Salvaging { get; private set; }
        public int CollectedCount { get { int n = 0; foreach (KartPart p in parts) if (p != null && p.Collected) n++; return n; } }
        public bool AllCollected => CollectedCount >= parts.Length;

        private static readonly string[] KeyNames = { "W", "A", "S", "D" };
        private Phase phase;
        private float buildClock, torqueClock, countdown;
        private bool failed;
        private string failReason = "";
        private GameObject player;
        private Transform eyes;
        private string feedback = "";
        private float feedbackUntil;
        private Color feedbackColour = Color.white;
        private Behaviour[] frozen = Array.Empty<Behaviour>();
        private Behaviour laser;
        private Vector3 eyesLocalPos;
        private Quaternion eyesLocalRot, bodyRot;
        private GameObject ghost;
        private Socket ghostAt;

        // Torque stage state.
        private int wheelNumber, wheelIndex = -1, hovered = -1, torquing = -1, torqueKey = -1;
        private float gauge, gaugeRate;
        private readonly int[] keys = new int[NutsPerWheel];
        private readonly bool[] tight = new bool[NutsPerWheel];
        private SfxLoop buzz;

        public string Prompt
        {
            get
            {
                if (Ready && !Working) return "Start the repair (timed)";
                if (Assembling && Carried != null) return "Fit the " + Carried.Label;
                if (!Working && vehicle != null && vehicle.CanBoard) return "Get on the Skimmer";
                return "";
            }
        }

        public bool CanInteract(PlayerInteractor p) => isActiveAndEnabled && ((Ready && !Working) || (Assembling && Carried != null) ||
            (!Ready && !Working && vehicle != null && vehicle.CanBoard));

        public bool Interact(PlayerInteractor p)
        {
            if (!CanInteract(p)) return false;
            if (Ready && !Working)
            {
                StartCoroutine(Run(p.gameObject));
                return true;
            }
            if (!Working && vehicle != null && vehicle.CanBoard) return vehicle.Board(p.gameObject);
            Camera cam = p.GetComponentInChildren<Camera>();
            Vector3 aim = transform.position;
            if (cam != null && Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore))
                aim = hit.point;
            TryFit(Carried, aim, out _);
            return true;
        }

        /// <summary>A pass is graded 10 at or under the perfect time, down to 1 at the two limits added together.</summary>
        public int Grade(float seconds) =>
            seconds > buildLimit + torqueLimit ? 0 : Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(10f, 1f, Mathf.InverseLerp(perfectTime, buildLimit + torqueLimit, seconds))), 1, 10);

        public float BuildLimit => buildLimit;
        public float TorqueLimit => torqueLimit;

        // ---------------------------------------------------------------- the run

        private IEnumerator Run(GameObject who)
        {
            Begin(who);
            phase = Phase.Countdown;
            for (countdown = 3f; countdown > 0f; countdown -= Time.deltaTime) yield return null;
            Sfx.Play("scanner_ping", 0.9f, 1.3f);
            phase = Phase.Build;
            Say("Go! Manifold, drive, saddle... you know the drill.", Good);

            while (phase == Phase.Build && !failed)
            {
                buildClock += Time.deltaTime;
                if (buildClock > buildLimit) Fail("Out of time on the build!");
                else if (player == null || Vector3.Distance(player.transform.position, transform.position) > leaveDistance) Fail("You walked off the job!");
                else if (Dead()) Fail("Down you go!");
                else if (AllFitted()) break;
                UpdateGhost();
                yield return null;
            }
            HideGhost();
            if (!failed)
            {
                Heckle?.Invoke("It's together. Now bolt the pods and the thrusters down. Every bolt in the green, or it shakes apart at speed.");
                yield return Torque();
            }
            yield return End();
        }

        /// <summary>Resets the kart to its parts on the tarp and starts the clock (also used by tests).</summary>
        public void Begin(GameObject who)
        {
            Ready = false;
            Attempts++;
            failed = false;
            failReason = "";
            buildClock = torqueClock = 0f;
            wheelIndex = -1;
            wheelNumber = 0;
            player = who;
            ResetKart();
            Camera cam = who != null ? who.GetComponentInChildren<Camera>() : null;
            eyes = cam != null ? cam.transform : null;
            laser = who != null ? who.GetComponent<MiningLaser>() : null;
            if (laser != null) laser.enabled = false;
            Sfx.Play("ui_open", 0.8f);
        }

        private IEnumerator End()
        {
            phase = Phase.Done;
            HideGhost();
            DropCarried();
            StopBuzz();
            if (wrench != null) wrench.gameObject.SetActive(false);
            float total = buildClock + torqueClock;
            bool passed = !failed;
            int score = passed ? Grade(total) : 0;
            Sfx.Play(passed ? "quest_chime" : "death_sting", 0.7f);
            Say(passed ? $"{total:0.0} s" : failReason, passed ? Good : Bad);
            yield return new WaitForSeconds(1.6f);
            Unfreeze();
            if (laser != null) laser.enabled = true;
            phase = Phase.Idle;
            if (!passed)
            {
                ResetKart();
                Ready = true; // try again
            }
            Finished?.Invoke(passed, total, score);
        }

        private bool Dead()
        {
            var health = player != null ? player.GetComponentInParent<Health>() : null;
            return health != null && health.IsDead;
        }

        private void Fail(string reason)
        {
            if (failed) return;
            failed = true;
            failReason = reason;
            if (phase == Phase.Build) phase = Phase.Done;
        }

        // ---------------------------------------------------------------- stage 0: salvage (12-05)

        /// <summary>The parts are out there to be found (the story starts this once Vrenn has explained).</summary>
        public void BeginSalvage()
        {
            Salvaging = !AllCollected;
            foreach (KartPart p in parts) SignalOn(p, p != null && !p.Collected);
        }

        public bool CanCollect(KartPart part) => Salvaging && part != null && !part.Collected;

        /// <summary>Picks a thrown part up: it goes to its spot on the tarp.</summary>
        public bool Collect(KartPart part)
        {
            if (!CanCollect(part)) return false;
            Vector3 was = part.transform.position;
            part.MarkCollected();
            SignalOn(part, false);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, was + Vector3.up * 0.3f, Vector3.up, 12, 0.1f, 3f, 60f, new Color(0.4f, 0.95f, 0.85f));
            Sfx.Play("item_pickup", 0.7f);
            int found = CollectedCount;
            if (found >= parts.Length) Salvaging = false;
            Salvaged?.Invoke(found, parts.Length);
            return true;
        }

        /// <summary>Tests: salvages every part still out there.</summary>
        public void CollectAllForTests()
        {
            if (!Salvaging) BeginSalvage();
            foreach (KartPart p in parts) if (p != null && !p.Collected) Collect(p);
        }

        private static void SignalOn(KartPart part, bool on)
        {
            if (part == null) return;
            var signal = part.GetComponent<SignalLost.Scanner.QuestSignalSource>();
            if (signal != null) signal.enabled = on;
        }

        // ---------------------------------------------------------------- stage 1: build

        public bool CanPickUp(KartPart part) => Assembling && part != null && part.Collected && !part.Fitted && Carried != part;

        public bool PickUp(KartPart part, PlayerInteractor by)
        {
            if (!CanPickUp(part)) return false;
            DropCarried();
            Carried = part;
            part.SetCollidable(false);
            Transform hold = eyes != null ? eyes : by != null ? by.transform : null;
            if (hold != null)
            {
                part.transform.SetParent(hold, true);
                Vector3 offset = part.IsWheel ? new Vector3(0.35f, -0.4f, 0.9f) : part.PartKind == KartPart.Kind.RearAxle ? new Vector3(0f, -0.45f, 1.1f) : new Vector3(0.2f, -0.45f, 1.0f);
                part.transform.localPosition = offset;
                part.transform.localRotation = part.IsWheel ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            }
            BuildGhost(part);
            Sfx.Play("item_pickup", 0.6f);
            return true;
        }

        /// <summary>Puts the carried part back where it lay.</summary>
        public void DropCarried()
        {
            if (Carried == null) return;
            KartPart part = Carried;
            Carried = null;
            part.transform.SetParent(transform.parent, true);
            part.transform.SetPositionAndRotation(part.RestPosition, part.RestRotation);
            part.SetCollidable(true);
            HideGhost();
        }

        /// <summary>Whether a part could go in right now, and why not if not.</summary>
        // What the bolt stage is on now, for its panel ("BOW POD", "SIDE THRUSTER").
        private string BoltingLabel()
        {
            KartPart part = wheelIndex >= 0 && wheelIndex < sockets.Length ? sockets[wheelIndex]?.part : null;
            return part == null ? "PARTS" : part.PartKind == KartPart.Kind.RearWheel ? "SIDE THRUSTER" : "BOW POD";
        }

        public bool Allowed(KartPart part, Socket socket, out string why)
        {
            why = "";
            if (socket == null) { why = "Where's that going?"; return false; }
            if (socket.part != null) { why = "Something's already there, genius."; return false; }
            if (socket.kind != part.PartKind)
            {
                why = part.PartKind == KartPart.Kind.FrontWheel && socket.kind == KartPart.Kind.RearWheel ? "That's a BOW pod, rookie. Little one. Under the nose."
                    : part.PartKind == KartPart.Kind.RearWheel && socket.kind == KartPart.Kind.FrontWheel ? "A thruster on the nose? It'd fly backwards. Ends of the manifold. Two out of ten."
                    : "That doesn't go there.";
                return false;
            }
            switch (part.PartKind)
            {
                case KartPart.Kind.Engine when !Has(KartPart.Kind.RearAxle):
                    why = "No manifold, no thrust. The manifold goes in first!"; return false;
                case KartPart.Kind.Seat when !Has(KartPart.Kind.Engine):
                    why = "The saddle goes on after the drive. It covers the coupling."; return false;
                case KartPart.Kind.RearWheel when !Has(KartPart.Kind.RearAxle):
                    why = "The side thrusters hang off the manifold. Manifold first."; return false;
                case KartPart.Kind.FrontWheel when !Has(KartPart.Kind.Steering):
                    why = "Yoke first, or the bow pods won't trim. I've seen what happens."; return false;
            }
            return true;
        }

        /// <summary>Fits a part at the free socket of its kind nearest where the player aims; refuses it with a penalty otherwise.</summary>
        public bool TryFit(KartPart part, Vector3 aim, out string why)
        {
            why = "";
            if (part == null || !Assembling && phase != Phase.Countdown) return false;
            Socket socket = NearestSocket(aim, part);
            if (!Allowed(part, socket, out why))
            {
                buildClock += refusePenalty;
                Say("Refused! +" + refusePenalty.ToString("0") + " s", Bad);
                Sfx.Play("crab_block", 0.6f, 1.2f);
                Heckle?.Invoke(why);
                return false;
            }
            Fit(part, socket);
            return true;
        }

        private void Fit(KartPart part, Socket socket)
        {
            if (Carried == part) Carried = null;
            HideGhost();
            socket.part = part;
            part.Fitted = true;
            part.SetCollidable(false);
            part.transform.SetParent(socket.at, false);
            part.transform.localPosition = Vector3.zero;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = Vector3.one; // the socket's own body is scaled to the craft's size (12-05)
            if (part.IsWheel) LoosenNuts(part);
            if (chain != null) chain.SetActive(Has(KartPart.Kind.Engine) && Has(KartPart.Kind.RearAxle));
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, socket.at.position, Vector3.up, 8, 0.1f, 2f, 40f, new Color(1f, 0.85f, 0.5f));
            Sfx.Play("scrap_clink_" + Random.Range(1, 4), 0.8f, Random.Range(0.8f, 1f));
            Say($"{part.Label} in! ({FittedCount} / {PartCount})", Good);
        }

        // A front wheel aimed nearest a rear hub goes to that rear hub (and is refused): where you aim is what you meant.
        private Socket NearestSocket(Vector3 aim, KartPart part)
        {
            Socket best = null;
            float bestD = float.MaxValue;
            foreach (Socket s in sockets)
            {
                if (s == null || s.at == null) continue;
                bool candidate = part.IsWheel ? (s.kind == KartPart.Kind.FrontWheel || s.kind == KartPart.Kind.RearWheel) : s.kind == part.PartKind;
                if (!candidate) continue;
                float d = (s.at.position - aim).sqrMagnitude + (s.part != null ? 100f : 0f);
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        private bool Has(KartPart.Kind kind)
        {
            foreach (Socket s in sockets) if (s != null && s.kind == kind && s.part != null) return true;
            return false;
        }

        private bool AllFitted()
        {
            foreach (Socket s in sockets) if (s != null && s.part == null) return false;
            return true;
        }

        private void ResetKart()
        {
            DropCarried();
            foreach (Socket s in sockets) if (s != null) s.part = null;
            foreach (KartPart p in parts)
            {
                if (p == null) continue;
                p.Fitted = false;
                p.transform.SetParent(transform.parent, true);
                p.transform.SetPositionAndRotation(p.RestPosition, p.RestRotation);
                p.SetCollidable(true);
                if (p.IsWheel) LoosenNuts(p);
            }
            if (chain != null) chain.SetActive(false);
            if (wrench != null) wrench.gameObject.SetActive(false);
        }

        // The ghost: the carried part's meshes, see-through, at the socket it would fit now.
        private void BuildGhost(KartPart part)
        {
            HideGhost();
            if (ghostMaterial == null) return;
            ghost = new GameObject("Ghost of " + part.Label);
            ghost.transform.SetParent(transform, false);
            ghost.transform.localScale = part.transform.lossyScale; // the part as big as it lies (the craft is scaled, 12-05)
            foreach (MeshFilter mf in part.GetComponentsInChildren<MeshFilter>())
            {
                var piece = new GameObject(mf.name);
                piece.transform.SetParent(ghost.transform, false);
                piece.transform.localPosition = part.transform.InverseTransformPoint(mf.transform.position);
                piece.transform.localRotation = Quaternion.Inverse(part.transform.rotation) * mf.transform.rotation;
                piece.transform.localScale = Vector3.Scale(mf.transform.lossyScale, new Vector3(1f / part.transform.lossyScale.x, 1f / part.transform.lossyScale.y, 1f / part.transform.lossyScale.z));
                piece.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mats = new Material[mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1];
                for (int i = 0; i < mats.Length; i++) mats[i] = ghostMaterial;
                piece.AddComponent<MeshRenderer>().sharedMaterials = mats;
            }
            ghost.SetActive(false);
        }

        private void UpdateGhost()
        {
            if (ghost == null || Carried == null || eyes == null) { if (ghost != null) ghost.SetActive(false); return; }
            Socket at = null;
            if (Physics.Raycast(eyes.position, eyes.forward, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<PitCrewTryout>() == this)
            {
                Socket s = NearestSocket(hit.point, Carried);
                if (Allowed(Carried, s, out _)) at = s;
            }
            ghostAt = at;
            ghost.SetActive(at != null);
            if (at != null) ghost.transform.SetPositionAndRotation(at.at.position, at.at.rotation);
        }

        private void HideGhost()
        {
            if (ghost != null) Destroy(ghost);
            ghost = null;
            ghostAt = null;
        }

        // ---------------------------------------------------------------- stage 2: torque

        private IEnumerator Torque()
        {
            phase = Phase.Torque;
            Freeze();
            if (wrench != null) wrench.gameObject.SetActive(true);
            int wheels = 0;
            foreach (Socket w in sockets) if (w?.part != null && w.part.IsWheel) wheels++;
            wheelNumber = 0;
            for (wheelIndex = 0; wheelIndex < sockets.Length && !failed; wheelIndex++)
            {
                Socket s = sockets[wheelIndex];
                if (s == null || s.part == null || !s.part.IsWheel) continue;
                wheelNumber++;
                BeginWheel(s.part);
                yield return MoveEyesTo(s.at);
                while (!failed && !WheelDone())
                {
                    torqueClock += Time.deltaTime;
                    if (torqueClock > torqueLimit) { Fail("Out of time on the wheels!"); break; }
                    TorqueInput(s.part);
                    yield return null;
                }
                if (!failed)
                {
                    Say(wheelNumber < wheels ? (s.part.PartKind == KartPart.Kind.RearWheel ? "Thruster's down! Next!" : "Pod down! Next!") : "All four! She's whole!", Good);
                    Sfx.Play("quest_chime", 0.4f, 1.4f);
                }
            }
            StopBuzz();
        }

        private void BeginWheel(KartPart wheel)
        {
            hovered = -1;
            torquing = -1;
            for (int i = 0; i < NutsPerWheel; i++)
            {
                keys[i] = Random.Range(0, 4);
                tight[i] = false;
            }
            LoosenNuts(wheel);
        }

        private bool WheelDone()
        {
            for (int i = 0; i < NutsPerWheel; i++) if (!tight[i]) return false;
            return true;
        }

        public int NutKey(int nut) => keys[nut];
        public bool NutTight(int nut) => tight[nut];
        public float Gauge => gauge;

        private void TorqueInput(KartPart wheel)
        {
            Transform[] nuts = Nuts(wheel);
            Camera cam = eyes != null ? eyes.GetComponent<Camera>() : null;
            // Aim: the nut nearest the mouse on screen (unless one is being torqued).
            if (torquing < 0 && cam != null && Mouse.current != null)
            {
                Vector2 mouse = Mouse.current.position.ReadValue();
                hovered = -1;
                float best = 90f * Screen.height / 1080f;
                for (int i = 0; i < nuts.Length; i++)
                {
                    if (nuts[i] == null || tight[i]) continue;
                    Vector3 sp = cam.WorldToScreenPoint(nuts[i].position);
                    float d = Vector2.Distance(mouse, sp);
                    if (sp.z > 0f && d < best) { best = d; hovered = i; }
                }
            }
            PlaceWrench(wheel, nuts, torquing >= 0 ? torquing : hovered);

            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (torquing >= 0)
            {
                bool held = torqueKey switch { 0 => k.wKey.isPressed, 1 => k.aKey.isPressed, 2 => k.sKey.isPressed, _ => k.dKey.isPressed };
                if (held) HoldTorque(wheel, Time.deltaTime);
                else ReleaseTorque(wheel);
                return;
            }
            int pressed = k.wKey.wasPressedThisFrame ? 0 : k.aKey.wasPressedThisFrame ? 1 : k.sKey.wasPressedThisFrame ? 2 : k.dKey.wasPressedThisFrame ? 3 : -1;
            if (pressed >= 0 && hovered >= 0) PressNut(wheel, hovered, pressed);
        }

        /// <summary>Presses a key at a nut: the start of a torque, or a slip for the wrong key. Nuts go in any order.</summary>
        public void PressNut(KartPart wheel, int nut, int key)
        {
            if (tight[nut]) return;
            if (key != keys[nut])
            {
                torqueClock += slipPenalty;
                Say("Slipped! +" + slipPenalty.ToString("0") + " s", Bad);
                Sfx.Play("crab_block", 0.5f, 1.3f);
                return;
            }
            torquing = nut;
            torqueKey = key;
            gauge = 0f;
            gaugeRate = Random.Range(0.9f, 1.35f);
            if (buzz == null)
            {
                buzz = Sfx.AddLoop(gameObject, "laser_charge_hold", 0.45f, false, childName: "Bolt Driver Buzz");
                if (buzz != null && buzz.Source != null) buzz.Source.pitch = 1.8f;
            }
            if (buzz != null) buzz.Level = 1f;
        }

        /// <summary>Keeps the key held: the gauge climbs; past the top, the nut strips.</summary>
        public void HoldTorque(KartPart wheel, float dt)
        {
            if (torquing < 0) return;
            gauge += gaugeRate * dt;
            Transform nut = Nuts(wheel)[torquing];
            if (nut != null) nut.Rotate(Vector3.right, 1440f * dt, Space.Self);
            if (wrench != null) wrench.localPosition += Random.insideUnitSphere * 0.002f;
            if (gauge > 1f)
            {
                torqueClock += stripPenalty * 0.75f;
                Say("Over-torqued! Stripped the bolt!", Bad);
                Sfx.Play("electric_sizzle", 0.6f, 1.6f);
                torquing = -1;
                gauge = 0f;
                StopBuzz();
            }
        }

        /// <summary>Lets go: in the green the nut is tight; under is loose and goes again.</summary>
        public void ReleaseTorque(KartPart wheel)
        {
            if (torquing < 0) return;
            int nut = torquing;
            torquing = -1;
            StopBuzz();
            if (gauge >= torqueGreen.x && gauge <= torqueGreen.y)
            {
                tight[nut] = true;
                SetNut(wheel, nut, true);
                Sfx.Play("scrap_clink_" + Random.Range(1, 4), 0.8f, 1.3f);
                Say("Tight!", Good);
            }
            else Say("Too loose! Again.", Bad);
            gauge = 0f;
        }

        /// <summary>Tests: torques one nut to a set gauge reading (the keys still apply).</summary>
        public void TorqueForTests(int nut, float reading)
        {
            KartPart wheel = CurrentWheel;
            if (wheel == null) return;
            PressNut(wheel, nut, keys[nut]);
            if (torquing != nut) return;
            gauge = reading;
            if (gauge > 1f) HoldTorque(wheel, 0f);
            else ReleaseTorque(wheel);
        }

        public KartPart CurrentWheel => phase == Phase.Torque && wheelIndex >= 0 && wheelIndex < sockets.Length ? sockets[wheelIndex].part : null;
        public int WheelIndex => wheelIndex;
        public int WheelNumber => wheelNumber;

        private static Transform[] Nuts(KartPart wheel)
        {
            var list = new List<Transform>();
            foreach (Transform child in wheel.transform) if (child.name == "Nut") list.Add(child);
            return list.ToArray();
        }

        // Loose nuts stand out from the rim; tight ones sit on it.
        private const float LooseBy = 0.035f;

        private void LoosenNuts(KartPart wheel)
        {
            Transform[] nuts = Nuts(wheel);
            for (int i = 0; i < nuts.Length; i++) SetNut(wheel, i, false);
        }

        private static void SetNut(KartPart wheel, int i, bool isTight)
        {
            Transform[] nuts = Nuts(wheel);
            if (i >= nuts.Length || nuts[i] == null) return;
            if (!nuts[i].TryGetComponent(out NutSeat seat)) seat = nuts[i].gameObject.AddComponent<NutSeat>();
            if (!seat.Set) { seat.Tight = nuts[i].localPosition; seat.Set = true; }
            nuts[i].localPosition = seat.Tight + (isTight ? Vector3.zero : Vector3.right * LooseBy);
        }

        private sealed class NutSeat : MonoBehaviour
        {
            public Vector3 Tight;
            public bool Set;
        }

        private void PlaceWrench(KartPart wheel, Transform[] nuts, int nut)
        {
            if (wrench == null) return;
            if (nut < 0 || nut >= nuts.Length || nuts[nut] == null)
            {
                // Rest low and to the side of the hub, out of the view's middle, ready to swing in.
                Vector3 side = Vector3.Cross(Vector3.up, wheel.transform.right).normalized;
                Vector3 hub = wheel.transform.position + wheel.transform.right * 0.45f + side * 0.3f + Vector3.down * 0.1f;
                wrench.SetPositionAndRotation(Vector3.Lerp(wrench.position, hub, 12f * Time.deltaTime), Quaternion.LookRotation(-wheel.transform.right, Vector3.up));
                return;
            }
            Vector3 tip = nuts[nut].position + wheel.transform.right * 0.03f;
            wrench.SetPositionAndRotation(Vector3.Lerp(wrench.position, tip, 18f * Time.deltaTime), Quaternion.LookRotation(-wheel.transform.right, Vector3.up));
        }

        private void StopBuzz()
        {
            if (buzz != null) buzz.Level = 0f;
        }

        // ---------------------------------------------------------------- camera and controls

        private void Freeze()
        {
            if (player == null) return;
            frozen = new Behaviour[] { player.GetComponent<FirstPersonController>(), player.GetComponent<PlayerInteractor>() };
            foreach (Behaviour b in frozen) if (b != null) b.enabled = false;
            if (eyes != null)
            {
                eyesLocalPos = eyes.localPosition;
                eyesLocalRot = eyes.localRotation;
            }
            bodyRot = player.transform.rotation;
            // Disabling the controller frees the cursor for aiming the wrench (FirstPersonController.OnDisable).
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Unfreeze()
        {
            if (frozen.Length == 0) return;
            foreach (Behaviour b in frozen) if (b != null) b.enabled = true;
            frozen = Array.Empty<Behaviour>();
            if (eyes != null)
            {
                eyes.localPosition = eyesLocalPos;
                eyes.localRotation = eyesLocalRot;
            }
            if (player != null) player.transform.rotation = bodyRot;
            // The cursor is left to the controller: enabling it captures the cursor again. (11-28 bug: this put back the
            // cursor as it was after the controller had already freed it, so after a failed tryout, with no popup to
            // close and re-capture it, the player could neither look nor use anything.)
        }

        // The view swings to look square at a wheel from just outside it.
        private IEnumerator MoveEyesTo(Transform socket)
        {
            if (eyes == null) yield break;
            Vector3 to = socket.position + socket.right * 0.85f + Vector3.up * 0.2f;
            Quaternion look = Quaternion.LookRotation(socket.position - to, Vector3.up);
            Vector3 from = eyes.position;
            Quaternion fromRot = eyes.rotation;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.4f);
                eyes.SetPositionAndRotation(Vector3.Lerp(from, to, k), Quaternion.Slerp(fromRot, look, k));
                yield return null;
            }
            eyes.SetPositionAndRotation(to, look);
        }

        /// <summary>Tests: runs the current stage's clock out, so the tryout fails as it would for a player.</summary>
        public void RunOutClockForTests()
        {
            if (phase == Phase.Build) buildClock = buildLimit + 1f;
            else if (phase == Phase.Torque) torqueClock = torqueLimit + 1f;
        }

        /// <summary>Tests: finishes without anyone at the controls, taking <paramref name="seconds"/> in all.</summary>
        public void FinishForTests(float seconds)
        {
            Attempts++;
            bool passed = seconds <= buildLimit + torqueLimit;
            if (passed)
            {
                Ready = false;
                Salvaging = false;
                foreach (KartPart p in parts) if (p != null && !p.Collected) { p.MarkCollected(); SignalOn(p, false); }
                foreach (Socket s in sockets)
                {
                    if (s == null || s.part != null) continue;
                    foreach (KartPart p in parts)
                        if (p != null && !p.Fitted && p.PartKind == s.kind) { Fit(p, s); break; }
                }
                foreach (Socket s in sockets)
                    if (s?.part != null && s.part.IsWheel)
                        for (int i = 0; i < NutsPerWheel; i++) SetNut(s.part, i, true);
            }
            Finished?.Invoke(passed, seconds, passed ? Grade(seconds) : 0);
        }

        /// <summary>Tests: runs the tryout from the start with its real stages (no countdown); returns when it ends.</summary>
        public void BeginForTests(GameObject who)
        {
            Begin(who);
            phase = Phase.Build;
            StartCoroutine(RunFromBuildForTests());
        }

        private IEnumerator RunFromBuildForTests()
        {
            while (phase == Phase.Build && !failed)
            {
                buildClock += Time.deltaTime;
                if (buildClock > buildLimit) Fail("Out of time on the build!");
                else if (AllFitted()) break;
                yield return null;
            }
            if (!failed) yield return Torque();
            yield return End();
        }

        // ---------------------------------------------------------------- the panel

        private static readonly Color Good = new Color(0.6f, 1f, 0.6f), Bad = new Color(1f, 0.5f, 0.45f);

        private void Say(string text, Color colour)
        {
            feedback = text;
            feedbackColour = colour;
            feedbackUntil = Time.time + 1.2f;
        }

        private GUIStyle title, body, big, small;

        private void OnGUI()
        {
            if (phase == Phase.Idle) return;
            float s = Screen.height / 1080f;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
                body = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = true };
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            title.fontSize = Mathf.RoundToInt(30 * s);
            body.fontSize = Mathf.RoundToInt(22 * s);
            big.fontSize = Mathf.RoundToInt(72 * s);
            small.fontSize = Mathf.RoundToInt(30 * s);

            if (phase == Phase.Countdown || phase == Phase.Build || (phase == Phase.Done && wheelIndex < 0))
            {
                // A strip at the top, so the world stays in view while building.
                var strip = new Rect(Screen.width * 0.5f - 460f * s, 20f * s, 920f * s, 120f * s);
                Fill(strip, new Color(0.08f, 0.08f, 0.1f, 0.85f));
                Stripe(strip, s);
                GUI.Label(new Rect(strip.x, strip.y + 10f * s, strip.width, 40f * s),
                    phase == Phase.Countdown ? "SKIMMER REPAIR  -  GET READY" : $"SKIMMER REPAIR  -  REBUILD IT  ({FittedCount} / {PartCount})", title);
                string help = phase == Phase.Countdown
                    ? "Carry each part from the tarp to the hull (E). Order matters: a wrong part costs " + refusePenalty.ToString("0") + " s."
                    : $"Time {buildClock:0.0} s  (limit {buildLimit:0} s)   " + (Carried != null ? $"Carrying: <b>{Carried.Label}</b>" : "Pick up a part");
                GUI.Label(new Rect(strip.x + 20f * s, strip.y + 56f * s, strip.width - 40f * s, 50f * s), help, body);
                if (phase == Phase.Countdown)
                {
                    GUI.color = new Color(1f, 0.85f, 0.4f);
                    GUI.Label(new Rect(0f, Screen.height * 0.35f, Screen.width, 100f * s), Mathf.CeilToInt(countdown).ToString(), big);
                    GUI.color = Color.white;
                }
                Feedback(new Rect(strip.x, strip.y + strip.height + 6f * s, strip.width, 40f * s));
                return;
            }

            // Torque stage: the nuts' keys on screen, the gauge and the clock below.
            KartPart wheel = CurrentWheel;
            Camera cam = eyes != null ? eyes.GetComponent<Camera>() : null;
            if (wheel != null && cam != null && phase == Phase.Torque)
            {
                Transform[] nuts = Nuts(wheel);
                for (int i = 0; i < nuts.Length; i++)
                {
                    if (nuts[i] == null) continue;
                    Vector3 sp = cam.WorldToScreenPoint(nuts[i].position + wheel.transform.right * 0.05f);
                    if (sp.z <= 0f) continue;
                    var r = new Rect(sp.x - 24f * s, Screen.height - sp.y - 24f * s, 48f * s, 48f * s);
                    Fill(r, tight[i] ? new Color(0.3f, 0.8f, 0.35f, 0.9f) : i == hovered ? new Color(1f, 0.85f, 0.3f, 0.95f) : new Color(0.15f, 0.15f, 0.17f, 0.85f));
                    GUI.color = tight[i] ? Color.white : i == hovered ? Color.black : new Color(1f, 0.85f, 0.3f);
                    GUI.Label(r, tight[i] ? "OK" : KeyNames[keys[i]], small);
                    GUI.color = Color.white;
                }
            }
            var panel = new Rect(Screen.width * 0.5f - 420f * s, Screen.height - 250f * s, 840f * s, 220f * s);
            Fill(panel, new Color(0.08f, 0.08f, 0.1f, 0.88f));
            Stripe(panel, s);
            GUI.Label(new Rect(panel.x, panel.y + 12f * s, panel.width, 40f * s), $"SKIMMER REPAIR  -  BOLT DOWN THE {BoltingLabel()}  ({Mathf.Clamp(wheelNumber, 1, 4)} / 4)", title);
            GUI.Label(new Rect(panel.x + 20f * s, panel.y + 52f * s, panel.width - 40f * s, 40f * s),
                $"Aim at a bolt, hold its key, let go in the <color=#7f7>green</color>. Any order.   {torqueClock:0.0} s (limit {torqueLimit:0} s)", body);
            var gaugeRect = new Rect(panel.x + 60f * s, panel.y + 108f * s, panel.width - 120f * s, 36f * s);
            Fill(gaugeRect, new Color(0.22f, 0.22f, 0.24f));
            Fill(new Rect(gaugeRect.x + gaugeRect.width * torqueGreen.x, gaugeRect.y, gaugeRect.width * (torqueGreen.y - torqueGreen.x), gaugeRect.height), new Color(0.25f, 0.7f, 0.3f));
            Fill(new Rect(gaugeRect.x + gaugeRect.width * torqueGreen.y, gaugeRect.y, gaugeRect.width * (1f - torqueGreen.y), gaugeRect.height), new Color(0.6f, 0.18f, 0.15f));
            if (torquing >= 0) Fill(new Rect(gaugeRect.x, gaugeRect.y + 8f * s, gaugeRect.width * Mathf.Clamp01(gauge), gaugeRect.height - 16f * s), new Color(1f, 0.85f, 0.3f));
            GUI.Label(new Rect(gaugeRect.x, gaugeRect.y + gaugeRect.height, gaugeRect.width, 30f * s), "TORQUE", body);
            Feedback(new Rect(panel.x, panel.y - 50f * s, panel.width, 44f * s));
        }

        private void Feedback(Rect where)
        {
            if (Time.time >= feedbackUntil) return;
            GUI.color = feedbackColour;
            GUI.Label(where, feedback, title);
            GUI.color = Color.white;
        }

        // A glowing teal edge along the top of a panel, like the Skimmer's trim.
        private static void Stripe(Rect r, float s)
        {
            Fill(new Rect(r.x, r.y, r.width, 4f * s), new Color(0.3f, 0.92f, 0.84f));
            Fill(new Rect(r.x, r.y + 4f * s, r.width, 2f * s), new Color(0.3f, 0.92f, 0.84f, 0.35f));
        }

        private static void Fill(Rect rect, Color colour)
        {
            Color before = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = before;
        }
    }
}
