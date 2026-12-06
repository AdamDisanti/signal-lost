using System;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Melee;
using SignalLost.Mudlands;
using SignalLost.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Finale
{
    /// <summary>
    /// A horde robot that carries something for the shield tasks (Adam, 12-06): a <b>Charged</b> robot (gold) drops
    /// motes when it dies (<see cref="MoteTask"/>); a <b>Prism-Bot</b> (violet, a crystal over its head) makes the player a
    /// Lightbearer (<see cref="Lightbearer"/>) for the light-beam task (<see cref="BeamTask"/>).
    /// </summary>
    public sealed class TaskCarrier : MonoBehaviour
    {
        public enum Kind { Charged, Prism }

        public static readonly Color ChargedGold = new Color(1f, 0.78f, 0.25f);
        public static readonly Color PrismViolet = new Color(0.8f, 0.45f, 1f);

        /// <summary>Raised when one dies, with where.</summary>
        public static event Action<TaskCarrier, Vector3> Killed;

        public Kind What { get; private set; }

        private Health health;
        private Transform marker;
        private float height = 2f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Killed = null;

        /// <summary>Marks a freshly spawned horde robot (before its first frame, so its robot paint takes the colour).</summary>
        public static TaskCarrier Make(GameObject robot, Kind kind)
        {
            var carrier = robot.AddComponent<TaskCarrier>();
            carrier.What = kind;
            var paint = robot.GetComponent<Robotify>();
            if (paint != null) paint.accent = kind == Kind.Charged ? ChargedGold : PrismViolet;
            robot.name = (kind == Kind.Charged ? "Charged " : "Prism-Bot ") + robot.name;
            return carrier;
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            if (health != null) health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDied;
        }

        private void Start()
        {
            Bounds b = BossClimbs.Measure(transform);
            height = Mathf.Max(1f, b.max.y - transform.position.y);
            Color colour = What == Kind.Charged ? ChargedGold : PrismViolet;
            marker = What == Kind.Charged
                ? MudArt.Part(transform, "Charge", Vector3.zero, Quaternion.identity, "task_charge", k =>
                {
                    k.Ball(Vector3.zero, 0.22f, ChargedGold, 1, 3f);
                    k.Prism(new Vector3(0f, -0.03f, 0f), Quaternion.identity, 0.42f, 0.42f, 0.06f, 12, ChargedGold, 2f);
                }, false)
                : MudArt.Part(transform, "Prism", Vector3.zero, Quaternion.identity, "task_prism", k =>
                {
                    k.Prism(Vector3.zero, Quaternion.identity, 0.28f, 0f, 0.55f, 4, PrismViolet, 2.5f);
                    k.Prism(Vector3.zero, Quaternion.Euler(180f, 0f, 0f), 0.28f, 0f, 0.4f, 4, Color.Lerp(PrismViolet, Color.white, 0.4f), 2.5f);
                }, false);
            marker.gameObject.AddComponent<RobotPart>(); // left out of the robot paint, removed with the parts on death
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(marker, false);
            glow.color = colour;
            glow.range = 5f;
            glow.intensity = 2f;
            glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (marker == null) return;
            marker.position = transform.position + Vector3.up * (height + 0.6f + Mathf.Sin(Time.time * 3f) * 0.12f);
            marker.rotation = Quaternion.Euler(0f, Time.time * 120f, 0f);
        }

        private void OnDied(Health _)
        {
            Killed?.Invoke(this, transform.position);
            if (marker != null) Destroy(marker.gameObject);
        }
    }

    /// <summary>
    /// The Lightbearer buff (Adam, 12-06): killing a Prism-Bot lets the player turn the mirror pylons for
    /// <see cref="Seconds"/> seconds.
    /// </summary>
    public static class Lightbearer
    {
        public const float Seconds = 30f;
        private static float until = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => until = float.NegativeInfinity;

        public static bool Active => Time.time < until;
        public static float Left => Mathf.Max(0f, until - Time.time);
        public static void Grant() => until = Time.time + Seconds;
        public static void Clear() => until = float.NegativeInfinity;
    }

    /// <summary>
    /// The first shield's task (Adam, 12-06, after Destiny's motes): Charged robots drop motes of light; the player picks
    /// them up by walking over them and dunks them by stepping onto the bank at the mech's feet. <see cref="Needed"/>
    /// banked breaks the shield's power. Motes carried tick away one at a time (<see cref="DecaySeconds"/> each), so
    /// they must be banked often; motes left on the ground fade after a while.
    /// </summary>
    public sealed class MoteTask : MonoBehaviour
    {
        public const int Needed = 15;
        public const int PerKill = 3;
        public const int CarryMax = 15;
        public const float DecaySeconds = 10f;
        private const float GroundLife = 25f, PickupRadius = 2.2f, BankRadius = 3.6f;

        private Transform player, bank;
        private readonly List<Transform> lamps = new List<Transform>();
        private readonly List<(Transform mote, float born)> motes = new List<(Transform, float)>();
        private float decayAt;

        public int Banked { get; private set; }
        public int Carried { get; private set; }
        public bool Done => Banked >= Needed;
        /// <summary>0-1: how long until the next carried mote fades.</summary>
        public float DecayLeft => Carried > 0 ? Mathf.Clamp01((decayAt - Time.time) / DecaySeconds) : 0f;
        public Vector3 BankPosition => bank != null ? bank.position : transform.position;
        public int OnGround => motes.Count;

        public static MoteTask Begin(Transform player, Vector3 bankAt)
        {
            var task = new GameObject("Mote Task").AddComponent<MoteTask>();
            task.player = player;
            task.transform.position = bankAt;
            task.BuildBank();
            TaskCarrier.Killed += task.OnCarrierKilled;
            return task;
        }

        private void OnDestroy() => TaskCarrier.Killed -= OnCarrierKilled;

        private void OnCarrierKilled(TaskCarrier carrier, Vector3 at)
        {
            if (carrier.What == TaskCarrier.Kind.Charged) Drop(at, PerKill);
        }

        /// <summary>Scatters <paramref name="count"/> motes round a point.</summary>
        public void Drop(Vector3 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 spot = at + Quaternion.Euler(0f, i * 360f / count + UnityEngine.Random.Range(-20f, 20f), 0f) * Vector3.forward * UnityEngine.Random.Range(0.8f, 1.8f);
                spot = Floor(spot);
                Transform mote = MudArt.Part(transform, "Mote", Vector3.zero, Quaternion.identity, "task_mote", k =>
                {
                    k.Ball(Vector3.zero, 0.2f, TaskCarrier.ChargedGold, 1, 1.8f);
                    k.Ball(Vector3.zero, new Vector3(0.34f, 0.05f, 0.34f), Quaternion.identity, Color.Lerp(TaskCarrier.ChargedGold, Color.white, 0.5f), 1, 2f);
                }, false);
                mote.position = spot + Vector3.up * 0.6f;
                motes.Add((mote, Time.time));
            }
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at + Vector3.up, Vector3.up, 30, 0.12f, 6f, 40f, TaskCarrier.ChargedGold);
            Sfx.PlayAt("item_pickup", at + Vector3.up, 0.6f, 1.5f, 30f);
        }

        // The ground under a point: not the player, the robots or the mech.
        private static Vector3 Floor(Vector3 at)
        {
            float best = float.MaxValue;
            Vector3 found = at;
            foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 4f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= best || hit.collider is CharacterController || hit.collider.GetComponentInParent<Health>() != null) continue;
                best = hit.distance;
                found = hit.point;
            }
            return found;
        }

        private void Update()
        {
            // Motes on the ground bob, glint, fade after a while, and are picked up by walking over them.
            for (int i = motes.Count - 1; i >= 0; i--)
            {
                (Transform mote, float born) = motes[i];
                float age = Time.time - born;
                if (mote == null || age > GroundLife)
                {
                    if (mote != null) Destroy(mote.gameObject);
                    motes.RemoveAt(i);
                    continue;
                }
                mote.localScale = Vector3.one * (age > GroundLife - 4f ? Mathf.Lerp(1f, 0.3f, (age - GroundLife + 4f) / 4f) : 1f);
                mote.Rotate(0f, 180f * Time.deltaTime, 0f);
                if (player == null || Carried >= CarryMax) continue;
                Vector3 gap = mote.position - (player.position + Vector3.up * 0.6f);
                if (gap.magnitude > PickupRadius) continue;
                if (Carried == 0) decayAt = Time.time + DecaySeconds;
                Carried++;
                Sfx.PlayAt("item_pickup", mote.position, 0.5f, 1.3f + Carried * 0.03f, 20f);
                Destroy(mote.gameObject);
                motes.RemoveAt(i);
            }

            // Carried motes fade one at a time.
            if (Carried > 0 && Time.time >= decayAt)
            {
                Carried--;
                decayAt = Time.time + DecaySeconds;
                if (player != null) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, player.position + Vector3.up, Vector3.up, 8, 0.08f, 2f, 30f, TaskCarrier.ChargedGold);
            }

            // Dunking: step onto the bank.
            if (player != null && Carried > 0 && !Done)
            {
                Vector3 gap = player.position - bank.position;
                gap.y = 0f;
                if (gap.magnitude <= BankRadius && Mathf.Abs(player.position.y - bank.position.y) < 3f)
                {
                    int banked = Mathf.Min(Carried, Needed - Banked);
                    Banked += banked;
                    Carried = 0;
                    GaussFx.Ring(bank.position + Vector3.up * 0.1f, BankRadius * 1.4f, 0.5f, 0.4f);
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, bank.position + Vector3.up * 0.4f, Vector3.up, 20 + banked * 6, 0.12f, 9f, 25f, TaskCarrier.ChargedGold);
                    Sfx.PlayAt("laser_charge_full", bank.position, 0.8f, 1.2f, 40f);
                    if (Done) Sfx.PlayAt("shield_shatter", bank.position, 0.8f, 1.4f, 60f);
                }
            }
            for (int i = 0; i < lamps.Count; i++)
                lamps[i].localScale = Vector3.one * (i < Banked ? 1f + 0.15f * Mathf.Sin(Time.time * 6f + i) : 0.45f);
        }

        // A round bank of fifteen lamps that light as motes go in, its middle a well of gold light.
        private void BuildBank()
        {
            bank = new GameObject("Mote Bank").transform;
            bank.SetParent(transform, false);
            MudArt.Part(bank, "Plate", Vector3.zero, Quaternion.identity, "task_bank", k =>
            {
                k.Prism(Vector3.zero, Quaternion.identity, BankRadius, BankRadius * 0.92f, 0.3f, 16, FinalePalette.Gunmetal);
                k.Prism(new Vector3(0f, 0.3f, 0f), Quaternion.identity, BankRadius * 0.62f, BankRadius * 0.62f, 0.04f, 16, TaskCarrier.ChargedGold, 2.5f);
                k.Prism(new Vector3(0f, 0.3f, 0f), Quaternion.identity, BankRadius * 0.82f, BankRadius * 0.78f, 0.06f, 16, FinalePalette.Steel);
            });
            for (int i = 0; i < Needed; i++)
            {
                float a = i * Mathf.PI * 2f / Needed;
                lamps.Add(MudArt.Part(bank, "Lamp " + (i + 1), new Vector3(Mathf.Cos(a) * BankRadius * 0.9f, 0.38f, Mathf.Sin(a) * BankRadius * 0.9f), Quaternion.identity,
                    "task_lamp", k => k.Ball(Vector3.zero, 0.16f, TaskCarrier.ChargedGold, 1, 1.4f), false));
            }
            var light = new GameObject("Bank Light").AddComponent<Light>();
            light.transform.SetParent(bank, false);
            light.transform.localPosition = Vector3.up * 1.5f;
            light.color = TaskCarrier.ChargedGold;
            light.range = 9f;
            light.intensity = 2.5f;
            light.shadows = LightShadows.None;
        }
    }

    /// <summary>
    /// A mirror pylon for the light-beam task: only a <see cref="Lightbearer"/> can turn it (E), a quarter turn at a time.
    /// Once it is turned to the right facing it locks there (Adam, 12-06: easier for a first playthrough).
    /// </summary>
    public sealed class MirrorPylon : MonoBehaviour, IInteractable
    {
        public const float HeadHeight = 4.2f;

        /// <summary>Which of its four facings it points now (0 is the one that carries the beam on).</summary>
        public int Facing { get; private set; }
        /// <summary>Turned onto the right facing by the player: it can't be turned again.</summary>
        public bool Locked { get; private set; }
        public Transform Head { get; private set; }
        public Vector3 Point => transform.position + Vector3.up * HeadHeight;
        /// <summary>The flat direction it points at facing 0 (set by the task).</summary>
        public Vector3 Correct { get; set; } = Vector3.forward;
        public Vector3 Direction => Quaternion.Euler(0f, Facing * 90f, 0f) * Correct;
        public event Action<MirrorPylon> Turned;

        private Quaternion headTarget = Quaternion.identity;

        public static MirrorPylon Build(Transform parent, Vector3 at, int number)
        {
            var go = new GameObject("Mirror Pylon " + number);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var pylon = go.AddComponent<MirrorPylon>();
            MudArt.Part(go.transform, "Base", Vector3.zero, Quaternion.identity, "task_pylon_base", k =>
            {
                k.Prism(Vector3.zero, Quaternion.identity, 1.3f, 1.1f, 0.4f, 8, FinalePalette.Gunmetal);
                k.Rod(new Vector3(0f, 0.4f, 0f), new Vector3(0f, HeadHeight - 0.5f, 0f), 0.22f, 8, FinalePalette.Frame);
                k.Prism(new Vector3(0f, HeadHeight - 0.6f, 0f), Quaternion.identity, 0.45f, 0.35f, 0.25f, 8, FinalePalette.Steel);
                for (int i = 0; i < 4; i++)
                    k.Box(Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 0.55f, 1.05f), new Vector3(0.35f, 0.08f, 0.2f), Quaternion.Euler(0f, i * 90f, 0f), TaskCarrier.PrismViolet, 1.5f);
            });
            pylon.Head = MudArt.Part(go.transform, "Mirror", new Vector3(0f, HeadHeight, 0f), Quaternion.identity, "task_mirror", k =>
            {
                k.Box(Vector3.zero, new Vector3(1.9f, 1.5f, 0.12f), FinalePalette.Frame);
                k.Box(new Vector3(0f, 0f, 0.07f), new Vector3(1.7f, 1.3f, 0.02f), new Color(0.85f, 0.92f, 1f), 0.6f);
            });
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, HeadHeight * 0.5f, 0f);
            box.size = new Vector3(1.6f, HeadHeight + 1f, 1.6f);
            return pylon;
        }

        public void SetFacing(int facing)
        {
            Facing = ((facing % 4) + 4) % 4;
            Turned?.Invoke(this);
        }

        /// <summary>Turns the mirror to bisect the beam coming in from <paramref name="from"/> and going out along <paramref name="outDir"/>.</summary>
        public void Aim(Vector3 from, Vector3 outDir)
        {
            Vector3 inDir = (Point - from).normalized;
            Vector3 normal = (outDir.normalized - inDir).normalized;
            if (normal.sqrMagnitude < 0.01f) normal = -inDir;
            headTarget = Quaternion.LookRotation(normal, Vector3.up);
        }

        private void Update()
        {
            if (Head != null) Head.rotation = Quaternion.Slerp(Head.rotation, headTarget, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        public string Prompt => Locked ? "Mirror locked on target" : Lightbearer.Active ? "Turn the mirror" : "Turn the mirror (needs Lightbearer: destroy a Prism-Bot)";

        public bool CanInteract(PlayerInteractor player) => !Locked;

        public bool Interact(PlayerInteractor player)
        {
            if (Locked) return false;
            if (!Lightbearer.Active)
            {
                SignalLost.Enemies.Desert.MiniBossHud.Message("Only a Lightbearer can turn the mirrors. Destroy a Prism-Bot!", TaskCarrier.PrismViolet, 2.5f);
                Sfx.PlayAt("ui_close", Point, 0.6f, 0.7f, 15f);
                return false;
            }
            SetFacing(Facing + 1);
            Sfx.PlayAt("crab_block", Point, 0.7f, 1.4f, 30f);
            if (Facing == 0)
            {
                Locked = true;
                Sfx.PlayAt("magic_charge", Point, 0.8f, 1.6f, 40f);
                ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, Point, Vector3.up, 30, 0.1f, 6f, 40f, new Color(1f, 0.92f, 0.6f));
                SignalLost.Enemies.Desert.MiniBossHud.Message("MIRROR LOCKED ON TARGET", new Color(1f, 0.9f, 0.6f), 2f);
                // A steady gold lamp on top: this one's done.
                var lamp = new GameObject("Locked Lamp").AddComponent<Light>();
                lamp.transform.SetParent(transform, false);
                lamp.transform.localPosition = Vector3.up * (HeadHeight + 1.2f);
                lamp.color = new Color(1f, 0.85f, 0.4f);
                lamp.range = 6f;
                lamp.intensity = 2.5f;
                lamp.shadows = LightShadows.None;
            }
            return true;
        }
    }

    /// <summary>
    /// The second shield's task (Adam, 12-06, "direct light beam"): a sun lens at the arena's edge throws a beam of light
    /// at the first of three mirror pylons; each pylon, turned the right way, sends it on to the next, and the last into
    /// the mech's shield. Only a Lightbearer (a Prism-Bot's kill) can turn them. With the beam on the shield for
    /// <see cref="HoldSeconds"/>, the shield's power is broken.
    /// </summary>
    public sealed class BeamTask : MonoBehaviour
    {
        public const float HoldSeconds = 1.5f;
        private const float StrayLength = 30f;

        private Transform lens;
        private Func<Vector3> target;
        private readonly List<MirrorPylon> mirrors = new List<MirrorPylon>();
        private readonly List<LineRenderer> cores = new List<LineRenderer>(), glows = new List<LineRenderer>();
        private float onShieldSince = -1f;
        private Transform splash;

        /// <summary>How many mirrors the beam reaches now (3 and on the shield: done soon).</summary>
        public int Reached { get; private set; }
        public bool OnShield { get; private set; }
        public bool Done { get; private set; }
        public IReadOnlyList<MirrorPylon> Mirrors => mirrors;
        public Vector3 LensPoint => lens.position + Vector3.up * MirrorPylon.HeadHeight;

        /// <param name="centre">The arena's middle.</param>
        /// <param name="radius">How far out the lens stands.</param>
        /// <param name="shieldPoint">Where the beam must strike (the mech's shield, at its chest).</param>
        public static BeamTask Begin(Vector3 centre, float radius, Vector3 awayFrom, Func<Vector3> shieldPoint)
        {
            var task = new GameObject("Beam Task").AddComponent<BeamTask>();
            task.target = shieldPoint;
            Vector3 away = awayFrom - centre;
            away.y = 0f;
            float a0 = away.sqrMagnitude > 0.01f ? Mathf.Atan2(away.z, away.x) : 0f;
            // The lens across the arena from the mech; the mirrors spread round the rest of the ring.
            task.lens = task.BuildLens(Ground(centre + Round(a0 + Mathf.PI) * radius * 0.95f));
            float[] angles = { a0 + Mathf.PI * 0.45f, a0 - Mathf.PI * 0.35f, a0 + Mathf.PI * 0.15f };
            float[] reach = { 0.8f, 0.75f, 0.5f };
            for (int i = 0; i < 3; i++)
            {
                Vector3 want = centre + Round(angles[i]) * radius * reach[i];
                Vector3 at = SignalLost.Enemies.SpawnSafety.TryPlace(want, 6f, out Vector3 safe) ? safe : Ground(want);
                task.mirrors.Add(MirrorPylon.Build(task.transform, at, i + 1));
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 next = i < 2 ? task.mirrors[i + 1].Point : shieldPoint();
                Vector3 dir = next - task.mirrors[i].Point;
                dir.y = 0f;
                task.mirrors[i].Correct = dir.normalized;
                task.mirrors[i].SetFacing(UnityEngine.Random.Range(1, 4)); // never already right
            }
            for (int i = 0; i < 4; i++)
            {
                task.cores.Add(Line("Beam " + i, MudArt.Glow(new Color(1f, 0.95f, 0.75f), 4f), 0.22f, task.transform));
                LineRenderer glow = Line("Beam Glow " + i, GaussFx.SoftMaterial, 1.1f, task.transform);
                glow.startColor = glow.endColor = new Color(1f, 0.85f, 0.5f, 0.6f);
                task.glows.Add(glow);
            }
            TaskCarrier.Killed += task.OnCarrierKilled;
            task.splash = MudArt.Part(task.transform, "Beam Splash", Vector3.zero, Quaternion.identity, "task_splash", k => k.Ball(Vector3.zero, 0.9f, new Color(1f, 0.95f, 0.8f), 1, 4f), false);
            return task;
        }

        private void OnDestroy() => TaskCarrier.Killed -= OnCarrierKilled;

        // A Prism-Bot's kill: the player becomes a Lightbearer.
        private void OnCarrierKilled(TaskCarrier carrier, Vector3 at)
        {
            if (carrier.What != TaskCarrier.Kind.Prism) return;
            Lightbearer.Grant();
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at + Vector3.up, Vector3.up, 50, 0.15f, 8f, 40f, TaskCarrier.PrismViolet);
            Sfx.PlayAt("magic_charge", at + Vector3.up, 0.8f, 1.3f, 40f);
            SignalLost.Enemies.Desert.MiniBossHud.Message($"LIGHTBEARER: turn the mirrors ({Lightbearer.Seconds:0} s)", TaskCarrier.PrismViolet, 2.5f);
        }

        private static Vector3 Round(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

        private static Vector3 Ground(Vector3 at)
        {
            foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 40f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Health>() == null && !(hit.collider is CharacterController)) return hit.point;
            return at;
        }

        private static LineRenderer Line(string name, Material material, float width, Transform parent)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        private Transform BuildLens(Vector3 at)
        {
            var root = new GameObject("Sun Lens").transform;
            root.SetParent(transform, false);
            root.position = at;
            MudArt.Part(root, "Tower", Vector3.zero, Quaternion.identity, "task_lens", k =>
            {
                k.Prism(Vector3.zero, Quaternion.identity, 1.6f, 1.2f, 0.5f, 8, FinalePalette.Gunmetal);
                k.Rod(new Vector3(0f, 0.5f, 0f), new Vector3(0f, MirrorPylon.HeadHeight - 0.6f, 0f), 0.35f, 8, FinalePalette.Frame);
                k.Ball(new Vector3(0f, MirrorPylon.HeadHeight, 0f), 0.9f, new Color(1f, 0.92f, 0.65f), 1, 4f);
                k.Prism(new Vector3(0f, MirrorPylon.HeadHeight - 0.9f, 0f), Quaternion.identity, 1.2f, 1.1f, 0.2f, 12, FinalePalette.Steel);
            });
            var light = new GameObject("Lens Light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = Vector3.up * MirrorPylon.HeadHeight;
            light.color = new Color(1f, 0.9f, 0.65f);
            light.range = 14f;
            light.intensity = 3f;
            light.shadows = LightShadows.None;
            return root;
        }

        private void Update()
        {
            // Trace the beam: the lens always shines at the first mirror; each mirror sends it where it faces.
            Vector3 from = LensPoint;
            Vector3 shield = target != null ? target() : transform.position;
            int segment = 0;
            Reached = 0;
            OnShield = false;
            Set(segment++, from, mirrors[0].Point);
            Reached = 1;
            Vector3 previous = from;
            for (int i = 0; i < mirrors.Count; i++)
            {
                MirrorPylon mirror = mirrors[i];
                Vector3 next = i < mirrors.Count - 1 ? mirrors[i + 1].Point : shield;
                bool right = mirror.Facing == 0;
                Vector3 outDir = right ? (next - mirror.Point).normalized : mirror.Direction;
                mirror.Aim(previous, outDir);
                if (!right)
                {
                    Set(segment++, mirror.Point, mirror.Point + outDir * StrayLength);
                    break;
                }
                Set(segment++, mirror.Point, next);
                previous = mirror.Point;
                if (i < mirrors.Count - 1) Reached = i + 2;
                else OnShield = true;
            }
            for (int i = segment; i < cores.Count; i++) cores[i].enabled = glows[i].enabled = false;
            splash.gameObject.SetActive(OnShield);
            if (OnShield)
            {
                splash.position = shield;
                splash.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(Time.time * 20f));
                if (onShieldSince < 0f)
                {
                    onShieldSince = Time.time;
                    Sfx.PlayAt("laser_charge_full", shield, 1f, 0.7f, 120f);
                }
                if (!Done && Time.time - onShieldSince >= HoldSeconds)
                {
                    Done = true;
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, shield, Vector3.up, 80, 0.2f, 12f, 60f, new Color(1f, 0.9f, 0.6f));
                }
            }
            else onShieldSince = -1f;
        }

        private void Set(int i, Vector3 a, Vector3 b)
        {
            if (i >= cores.Count) return;
            float flicker = 1f + 0.12f * Mathf.Sin(Time.time * 30f + i);
            cores[i].enabled = glows[i].enabled = true;
            cores[i].SetPosition(0, a);
            cores[i].SetPosition(1, b);
            glows[i].SetPosition(0, a);
            glows[i].SetPosition(1, b);
            glows[i].widthMultiplier = 1.1f * flicker;
        }
    }
}
