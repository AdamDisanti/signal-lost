using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Cutscenes;
using SignalLost.Effects;
using SignalLost.Inventory;
using SignalLost.Melee;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.UI;
using SignalLost.World;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.Finale
{
    /// <summary>
    /// The final level's cutscenes (Adam, 12-06; docs/cutscenes.md), written with the <see cref="Cutscene"/> system:
    /// <list type="bullet">
    /// <item><b>The boss intro</b> (<see cref="Intro"/>): drone footage of the player and Eugene facing Cavendish in his
    /// mech, then back to the player's eyes as it stands up. Eugene sends his cousins in at the start of the fight
    /// (the usual call-in, so they leave after it and can be called again).</item>
    /// <item><b>The ending</b> (<see cref="FinaleEnding"/>): the mech falls and blows apart, Cavendish crawls out and
    /// surrenders, the player spares or executes him, the ship is rebuilt over a few days and nights, goodbyes, and the
    /// flight to the space casino, ending on "[insert credits]".</item>
    /// </list>
    /// </summary>
    public static class FinaleCutscenes
    {
        public static Cutscene Intro(FinaleEncounter encounter, System.Action wake)
        {
            CavendishMech mech = encounter.Mech;
            Transform eugene = null;
            CutscenePlayer p = null;
            Vector3 Mech() => mech.transform.position;
            Vector3 Cockpit() => mech.Rig != null && mech.Rig.Cockpit != null ? mech.Rig.Cockpit.position : Mech() + Vector3.up * 17f;
            Vector3 PlayerAt() => p != null && p.Player != null ? p.Player.transform.position : encounter.transform.position;
            Vector3 Toward() { Vector3 d = Mech() - PlayerAt(); d.y = 0f; return d.sqrMagnitude > 0.1f ? d.normalized : Vector3.forward; }
            Vector3 Side() => Vector3.Cross(Vector3.up, Toward());

            return Cutscene.Make("Boss intro")
                .Add(player =>
                {
                    p = player;
                    // The player stops where they are, facing the mech; Eugene scuttles up beside them.
                    CutsceneActor.Face(p.Player.transform, Mech());
                    GameObject[] crew = encounter.CrewPrefabs;
                    if (crew.Length > 0 && crew[0] != null)
                    {
                        GameObject e = CutsceneActor.Puppet(p, crew[0], PlayerAt() - Side() * 2.2f - Toward() * 3f, Quaternion.LookRotation(Toward()), "Eugene (cutscene)");
                        eugene = e != null ? e.transform : null;
                    }
                    return null;
                })
                // A wide, slow establishing shot: the two of them small in front of the kneeling mech by the wreck.
                .Shot(() => PlayerAt() - Toward() * 16f - Side() * 10f + Vector3.up * 9f, () => Vector3.Lerp(PlayerAt(), Mech(), 0.6f) + Vector3.up * 6f, 55f)
                .Move(() => eugene, () => PlayerAt() + Side() * -1.8f, 1.4f, hop: true, wait: false)
                .Say("Cavendish", "Ah, mechanic. Right on time. You always were dependable.")
                // Up at the cockpit, past the mechanic's shoulder.
                .Shot(() => PlayerAt() - Toward() * 3.2f + Side() * 1.4f + Vector3.up * 2.4f, Cockpit, 42f)
                .Say("Eugene", "Cavendish? Buddy? What... what IS that thing?")
                // Down from the cockpit at the two of them.
                .Shot(() => Cockpit() + Vector3.up * 1.5f - Toward() * 4f, () => PlayerAt() + Vector3.up * 1f, 38f)
                .Say("Cavendish", "Every part you fetched. Kept SAFE, just as I promised. Now they keep ME safe.")
                .Say("Cavendish", "Did you really think I'd let you fly off and leave me on this rock? Again?")
                // The two of them, side on.
                .Shot(() => PlayerAt() + Side() * 7f + Vector3.up * 1.8f, () => PlayerAt() - Side() * 0.9f + Vector3.up * 1.1f, 45f)
                .Say("Eugene", "I can't believe this. We shared a log, Cav!")
                .Say("Mechanic", "Climb out of that thing, Cavendish. Nobody has to get hurt.")
                .Shot(() => PlayerAt() - Toward() * 14f + Vector3.up * 3f, () => Cockpit() - Vector3.up * 4f, 50f, glide: true)
                .Do(() => wake?.Invoke())
                .Say("Cavendish", "Oh, somebody is going to get hurt, mechanic. It just won't be me.", 3.2f)
                .Do(() => CameraShake.Add(0.5f))
                .Wait(1.4f)
                .FirstPerson();
        }

        /// <summary>Eugene's battle cry as he sends the cousins in at the start of the fight.</summary>
        public static readonly string EugeneCharge = "Bucket Brothers! Get in there, boys!";
    }

    /// <summary>
    /// The ending after the mech goes down (Adam, 12-06). Runs as one long chain of cutscenes with two stretches of
    /// play between them (thanking Eugene and the cousins, then boarding the ship):
    /// <list type="number">
    /// <item>Fade in on the mech toppling all the way to the ground and blowing apart, its parts flying everywhere.</item>
    /// <item>Cavendish crawls out of the wreckage, hurt, waving a white flag. The player chooses: spare him (he takes the
    /// raft out to sea, where a huge flying sea creature bursts out and swallows him whole: "karma is a beach") or
    /// execute him (the laser vaporises him).</item>
    /// <item>The rebuild: drone footage over the wreck while the sun rises and sets on three days, the player, Eugene
    /// and the cousins hopping about the hull with welding sparks, the burnt wreck turning back into a ship.</item>
    /// <item>Play: thank Eugene and the cousins (E on Eugene), they say goodbye; then E on the ship.</item>
    /// <item>Into the cockpit, three swigs of scotch, take-off, out into space, the course plotted to the space casino,
    /// into orbit round it, fade to black: "[insert credits]".</item>
    /// </list>
    /// </summary>
    public sealed class FinaleEnding : MonoBehaviour
    {
        public enum Stage { None, Fall, Choice, Rebuild, Goodbyes, Board, Flight, Credits }

        private FinaleEncounter encounter;
        private CavendishMech mech;
        private readonly List<GameObject> debris = new List<GameObject>();
        private readonly List<Transform> crew = new List<Transform>();
        private Transform cavendish, ship, eugene;
        private Transform burnt, clean;
        // The Blender ship (12-06, ShipModels): what the wreck is repaired into, and the wreck's own insides (its bay,
        // cockpit, glass and markings), hidden once the new hull is on so the new cockpit and canopy show.
        private Transform repaired;
        private readonly List<Renderer> wreckInsides = new List<Renderer>();
        private ShipThrusters flyerThrusters;
        private DockBoat boat;
        private Light sun;
        private Quaternion sunRest;
        private float sunIntensity, ambientRest;
        private Color ambientSky, fogColor;
        private bool fogWas;
        private Transform whale;
        // The talk after the fall (12-06, Adam: the mech was in the way): away from the wreck, between it and the dock.
        private Vector3 parley, toSea = Vector3.forward;
        private float parleySide = 1f;
        private GameObject droppedFlag;
        private bool aboard;
        // The rebuild (12-06): the mech's scrap heap, the island's wreckage, the crabs' camp and the flag's stand, and the
        // ship's three parts swapped burnt for clean one a day.
        private Transform heap;
        private readonly List<GameObject> heapPieces = new List<GameObject>();
        private readonly List<GameObject> islandDebris = new List<GameObject>();
        private GameObject ruinedCamp;
        private IslandCamp camp;
        private readonly List<Transform> campStands = new List<Transform>();
        private TrophyStand flagStand;
        private readonly List<Renderer>[] burntParts = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        private readonly List<Renderer>[] cleanParts = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };

        /// <summary>Cavendish's trophy, which Eugene hands over after the rebuild.</summary>
        public const string FlagTrophy = "cavendish_white_flag";

        public Stage Current { get; private set; }
        /// <summary>0 spared, 1 executed, -1 not yet.</summary>
        public int Verdict { get; private set; } = -1;
        public bool CavendishGone { get; private set; }
        public bool Rebuilt { get; private set; }
        public bool Thanked { get; private set; }
        public Transform Whale => whale;
        public Transform Ship => ship;
        public Transform Eugene => eugene;
        /// <summary>Where the player and Cavendish talk after the fall.</summary>
        public Vector3 ParleySpot => parley;
        /// <summary>Cavendish is on the raft (the execute branch: he got away from the laser).</summary>
        public bool Aboard => aboard;
        /// <summary>How many of the ship's three parts are repaired (one a day).</summary>
        public int RepairStage { get; private set; }
        public Transform ScrapHeap => heap;
        public IslandCamp Camp => camp;
        public TrophyStand FlagStand => flagStand;
        /// <summary>The island's scattered wreckage, cleared away over the rebuild.</summary>
        public IReadOnlyList<GameObject> IslandDebris => islandDebris;
        public static FinaleEnding Running { get; private set; }

        public static FinaleEnding Begin(FinaleEncounter encounter)
        {
            var ending = encounter.gameObject.AddComponent<FinaleEnding>();
            ending.encounter = encounter;
            ending.mech = encounter.Mech;
            Running = ending;
            ending.StartCoroutine(ending.Opening());
            return ending;
        }

        private void OnDestroy()
        {
            if (Running == this) Running = null;
            TrophyStand.Placed -= OnFlagPlaced;
            RestoreSky();
        }

        private PlayerLife Player => FindFirstObjectByType<PlayerLife>();

        // ---------- 1-2. The fall, the surrender and the verdict ----------

        private IEnumerator Opening()
        {
            Current = Stage.Fall;
            yield return new WaitForSeconds(2.2f); // the "THE SAFEKEEPER IS DOWN!" moment, in play
            yield return ScreenFade.Instance.FadeTo(1f, 0.9f);
            FindShip();
            Vector3 mechAt = mech.transform.position;
            Vector3 toArena = encounter.transform.position - mechAt;
            toArena.y = 0f;
            toArena = toArena.sqrMagnitude > 1f ? toArena.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, toArena);
            Vector3 watch = mechAt + toArena * 30f;

            Cutscene fall = Cutscene.Make("Ending: the fall")
                .Add(p =>
                {
                    foreach (FinaleEncounter.Add add in FinaleEncounter.Adds) if (add.Go != null) Destroy(add.Go);
                    CutsceneActor.PlacePlayer(p, watch, mechAt);
                    return null;
                })
                .Shot(() => mechAt + side * 44f + toArena * 18f + Vector3.up * 10f, () => mechAt + Vector3.up * 8f, 50f)
                .FadeIn(0.7f)
                .Run(MechFalls)
                .Shot(() => mechAt + side * 58f + toArena * 30f + Vector3.up * 22f, () => mechAt + toArena * 10f + Vector3.up * 3f, 55f)
                .Run(MechBlowsUp)
                .Wait(2.4f)
                .Add(p => { SpawnCavendish(p, mechAt + toArena * 14f); return null; })
                .Shot(() => mechAt + toArena * 22f + side * 6f + Vector3.up * 3f, () => cavendish != null ? cavendish.position + Vector3.up * 0.8f : mechAt, 45f)
                .Run(CavendishCrawlsOut)
                .Say("Cavendish", "*cough* Alright! Alright... I yield! Mercy, mechanic. Please.")
                // Away from the burning wreck (12-06, Adam: the mech was in the way): down toward the dock, where they talk.
                .Say("Mechanic", "Not here. Walk. Down to the water. Slowly.")
                .FadeOut(0.6f)
                .Add(p => { MeetAtParley(p, mechAt); return null; })
                .Shot(ParleyCamera, () => parley + Vector3.up * 1.1f, 48f)
                .FadeIn(0.6f)
                .Say("Cavendish", "I only wanted off this rock. Same as you. Same as anyone!")
                .Say("Mechanic", "You stole my ship, Cav. Then you tried to kill me with it.")
                .Do(() => Current = Stage.Choice)
                .Choice("What do you do with Cavendish?", new[] { "Spare him: let him take the raft", "Execute him with the laser" }, i => Verdict = i)
                .Branch(() => Verdict == 1, Execute(), Spare());
            fall.Play(() => StartCoroutine(Rebuild()));
        }

        private IEnumerator MechFalls(CutscenePlayer p)
        {
            mech.enabled = false;
            var agent = mech.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            Transform root = mech.transform;
            Vector3 pivot = root.position;
            Vector3 axis = root.right;
            float fallen = 0f;
            Sfx.PlayAt("car_crash", pivot + Vector3.up * 8f, 1f, 0.5f, 200f);
            for (float t = 0f; t < 1.7f && !p.Skipping; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 1.7f);
                float want = 84f * k * k; // tipping, faster and faster
                root.RotateAround(pivot, axis, want - fallen);
                fallen = want;
                if (Random.value < 0.25f) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, root.position + Vector3.up * Random.Range(4f, 16f), Random.onUnitSphere, 20, 0.12f, 12f);
                yield return null;
            }
            root.RotateAround(pivot, axis, 84f - fallen);
            CameraShake.Add(1f);
            Sfx.PlayAt("stone_rise", pivot, 1f, 0.6f, 200f);
            Vector3 fwd = Vector3.Cross(axis, Vector3.up);
            for (int i = 0; i < 6; i++)
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, pivot + fwd * (i * 3.2f) + Vector3.up * 0.5f, Vector3.up, 60, 1.6f, 6f, 70f);
            yield return p.WaitStep(0.9f);
        }

        private IEnumerator MechBlowsUp(CutscenePlayer p)
        {
            Transform root = mech.transform;
            Vector3 middle = root.position;
            var parts = new List<Renderer>();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                if (r.enabled && r.gameObject.activeInHierarchy && (r is MeshRenderer) && !r.gameObject.name.Contains("Shield") &&
                    !(mech.Rig != null && mech.Rig.Pilot != null && r.transform.IsChildOf(mech.Rig.Pilot)))
                {
                    parts.Add(r);
                    middle = Vector3.Lerp(middle, r.bounds.center, 1f / parts.Count);
                }
            // A chain of blasts along the fallen body first.
            for (int i = 0; i < 5 && !p.Skipping; i++)
            {
                Vector3 at = parts.Count > 0 ? parts[Random.Range(0, parts.Count)].bounds.center : middle;
                ParticleBurst.Explosion(at, 5f);
                Sfx.PlayAt("car_explode", at, 0.9f, Random.Range(0.8f, 1.1f), 250f);
                CameraShake.Add(0.4f);
                yield return p.WaitStep(0.22f);
            }
            // Then it goes up: every part flies.
            ParticleBurst.Explosion(middle, 14f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, middle, Vector3.up, 120, 3f, 22f, 80f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, middle, Vector3.up, 300, 0.2f, 40f, 90f);
            Sfx.PlayAt("car_explode", middle, 1f, 0.6f, 400f);
            CameraShake.Add(1f);
            foreach (Renderer r in parts)
            {
                Transform t = r.transform;
                Vector3 size = r.bounds.size;
                if (size.magnitude < 0.3f) { r.enabled = false; continue; }
                t.SetParent(null, true);
                var box = t.gameObject.AddComponent<BoxCollider>();
                var filter = t.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null)
                {
                    box.center = filter.sharedMesh.bounds.center;
                    box.size = Vector3.Max(filter.sharedMesh.bounds.size, Vector3.one * 0.2f);
                }
                var body = t.gameObject.AddComponent<Rigidbody>();
                body.mass = Mathf.Clamp(size.magnitude * 20f, 10f, 400f);
                body.AddExplosionForce(body.mass * Random.Range(22f, 40f), middle - Vector3.up * 4f, 60f, 1.5f, ForceMode.Impulse);
                body.AddTorque(Random.onUnitSphere * body.mass * 8f, ForceMode.Impulse);
                debris.Add(t.gameObject);
            }
            if (mech.Rig != null && mech.Rig.Pilot != null) mech.Rig.Pilot.gameObject.SetActive(false);
            mech.gameObject.SetActive(false);
            yield return p.WaitStep(3.2f);
            foreach (GameObject piece in debris)
                if (piece != null && piece.TryGetComponent(out Rigidbody body)) body.isKinematic = true; // settled: the wreckage stays where it fell
        }

        private void SpawnCavendish(CutscenePlayer p, Vector3 at)
        {
            GameObject prefab = mech.PilotPrefab;
            GameObject cav = prefab != null ? CutsceneActor.Puppet(p, prefab, at - Vector3.up * 1.2f, Quaternion.identity, "Cavendish (cutscene)") : null;
            if (cav == null)
            {
                cav = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(cav.GetComponent<Collider>());
                cav.transform.position = at;
            }
            p.Keep(cav);
            cavendish = cav.transform;
            CutsceneActor.Face(cavendish, p.Player.transform.position);
            // A white flag on a stick, tied to his back.
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pole.GetComponent<Collider>());
            pole.name = "Flag Pole";
            pole.transform.SetParent(cavendish, false);
            pole.transform.localPosition = new Vector3(0.15f, 1.6f, -0.6f);
            pole.transform.localScale = new Vector3(0.05f, 0.8f, 0.05f);
            pole.GetComponent<Renderer>().sharedMaterial = SignalLost.Mudlands.MudArt.Paint(new Color(0.45f, 0.32f, 0.2f));
            var flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(flag.GetComponent<Collider>());
            flag.transform.SetParent(cavendish, false);
            flag.transform.localPosition = new Vector3(0.15f, 2.15f, -0.95f);
            flag.transform.localScale = new Vector3(0.03f, 0.45f, 0.65f);
            flag.GetComponent<Renderer>().sharedMaterial = SignalLost.Mudlands.MudArt.Paint(new Color(0.96f, 0.95f, 0.92f));
            flag.name = "White Flag";
        }

        private IEnumerator CavendishCrawlsOut(CutscenePlayer p)
        {
            if (cavendish == null) yield break;
            Vector3 down = cavendish.position, up = CutsceneActor.Ground(down + Vector3.up * 1.2f);
            Sfx.PlayAt("scrap_clink_1", up, 1f, 0.8f, 40f);
            for (float t = 0f; t < 1.2f && !p.Skipping; t += Time.deltaTime)
            {
                cavendish.position = Vector3.Lerp(down, up, Mathf.SmoothStep(0f, 1f, t / 1.2f)) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 10f)) * 0.08f;
                ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, cavendish.position + Vector3.up * 0.4f, Vector3.up, 1, 0.6f, 1f);
                yield return null;
            }
            cavendish.position = up;
            // A few limping steps toward the player, stopping a good few paces short (room for the shots between them).
            float gap = Vector3.Distance(Flat3(up), Flat3(p.Player.transform.position));
            Vector3 to = Vector3.MoveTowards(up, p.Player.transform.position, Mathf.Clamp(gap - 5f, 0f, 6f));
            yield return CutsceneActor.Walk(p, cavendish, to, 2.2f, true);
            CutsceneActor.Face(cavendish, p.Player.transform.position);
        }

        // ---------- The talk, away from the wreck ----------

        // They meet between the wreck and the dock, on open ground: Cavendish on the dock side, the mechanic inland.
        private void MeetAtParley(CutscenePlayer p, Vector3 mechAt)
        {
            boat = FindFirstObjectByType<DockBoat>();
            Vector3 dockAt = boat != null && boat.Dock != null ? boat.Dock.transform.position : boat != null ? boat.transform.position : p.Player.transform.position;
            toSea = boat != null ? Flat(boat.transform.position) : Flat(dockAt); // the island's middle is the world's origin
            parley = FindParley(dockAt, mechAt);
            if (cavendish != null)
            {
                cavendish.position = CutsceneActor.Ground(parley + toSea * 3f);
                CutsceneActor.Face(cavendish, parley - toSea * 3f);
            }
            CutsceneActor.PlacePlayer(p, parley - toSea * 3f, parley + toSea * 3f);
            // The drone takes whichever side is clear.
            Vector3 mid = parley + Vector3.up * 1.1f, across = Vector3.Cross(Vector3.up, toSea);
            parleySide = Blocked(mid, mid + across * 8f) && !Blocked(mid, mid - across * 8f) ? -1f : 1f;
        }

        private Vector3 ParleyCamera() => parley + Vector3.Cross(Vector3.up, toSea) * 8f * parleySide + Vector3.up * 1.8f;

        // Open ground a little inland of the dock, well clear of the mech's wreckage.
        private Vector3 FindParley(Vector3 dockAt, Vector3 mechAt)
        {
            Vector3 across = Vector3.Cross(Vector3.up, toSea);
            Vector3 first = CutsceneActor.Ground(dockAt - toSea * 16f);
            foreach (float back in new[] { 16f, 20f, 13f, 24f, 28f })
                foreach (float aside in new[] { 0f, 6f, -6f, 12f, -12f })
                {
                    Vector3 at = CutsceneActor.Ground(dockAt - toSea * back + across * aside);
                    if (Vector3.Distance(Flat3(at), Flat3(mechAt)) >= 30f && Open(at)) return at;
                }
            return first;
        }

        // Nothing solid (rocks, wreckage, the mech's pieces) where the two of them stand.
        private bool Open(Vector3 at)
        {
            foreach (Collider c in Physics.OverlapBox(at + Vector3.up * 1.5f, new Vector3(3f, 1f, 5f), Quaternion.LookRotation(toSea), ~0, QueryTriggerInteraction.Ignore))
            {
                if (c is CharacterController || c is TerrainCollider) continue;
                string n = c.gameObject.name;
                if (n == "Terrain" || n == "Shore" || n == "Seabed" || n == "Ocean") continue;
                return false;
            }
            return true;
        }

        // The flag comes off his back and lies where he left it.
        private void DropFlag(Vector3 at)
        {
            if (cavendish == null) return;
            Transform cloth = cavendish.Find("White Flag"), pole = cavendish.Find("Flag Pole");
            if (cloth == null && pole == null) return;
            var holder = new GameObject("Dropped White Flag").transform;
            holder.position = CutsceneActor.Ground(at);
            holder.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            if (pole != null)
            {
                pole.SetParent(holder, false);
                pole.localPosition = new Vector3(0f, 0.06f, 0f);
                pole.localRotation = Quaternion.Euler(0f, 0f, 88f);
            }
            if (cloth != null)
            {
                cloth.SetParent(holder, false);
                cloth.localPosition = new Vector3(-0.5f, 0.04f, 0.33f);
                cloth.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            droppedFlag = holder.gameObject;
        }

        // ---------- Execute: he dodges, runs for the raft, and the laser overheats (12-06) ----------

        private Cutscene Execute()
        {
            Vector3 Cav() => cavendish != null ? cavendish.position + Vector3.up * 0.8f : parley;
            Vector3 Me() => p0().Player.transform.position;
            Vector3 Toward() => Flat(BoatAt() - Me());
            return Cutscene.Make("Ending: execute")
                .Add(p => { CutsceneActor.Face(p.Player.transform, Cav()); return null; })
                .Shot(ParleyCamera, () => parley + Vector3.up * 1.1f, 48f)
                .Say("Mechanic", "Safe keeping's over, Cav.")
                .Say("Cavendish", "Wait, wait! Let's not be hasty, old friend--")
                .Run(Dodge)
                .Say("Cavendish", "Ha! Missed me! Toodle-oo, mechanic!", 1.8f)
                .Together(Flee)
                // Over the mechanic's shoulder, down at the dock and the raft.
                .Shot(() => Me() - Toward() * 3.2f + Vector3.up * 2.1f + Vector3.Cross(Vector3.up, Toward()) * 1.3f, () => BoatAt() + Vector3.up * 1f, 42f)
                .Run(ShootAfter)
                .Say("Mechanic", "Come on... come ON! Overheated?! NOW?!")
                .Say("Cavendish", "So long, mechanic! Cavendish sails again!")
                .Then(WhaleEnding(false));
        }

        private static CutscenePlayer p0() => CutscenePlayer.Current;

        private static bool Blocked(Vector3 from, Vector3 to)
        {
            foreach (RaycastHit hit in Physics.SphereCastAll(from, 0.4f, (to - from).normalized, Vector3.Distance(from, to), ~0, QueryTriggerInteraction.Ignore))
                if (!(hit.collider is CharacterController) && hit.collider.GetComponentInParent<SignalLost.Combat.Health>() == null) return true;
            return false;
        }

        private static Vector3 Flat3(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        private static Vector3 HandOf(CutscenePlayer p) =>
            p.Player.transform.position + Vector3.up * 1.35f + p.Player.transform.forward * 0.6f + p.Player.transform.right * 0.25f;

        private static LineRenderer MakeBeam(CutscenePlayer p, string name)
        {
            var beam = new GameObject(name).AddComponent<LineRenderer>();
            p.Own(beam.gameObject);
            beam.sharedMaterial = EffectMaterials.Additive(EffectMaterials.Look.Beam);
            beam.positionCount = 2;
            beam.startColor = beam.endColor = new Color(1f, 0.45f, 0.2f);
            beam.widthMultiplier = 0f;
            return beam;
        }

        // The laser comes up and fires... and he dives out of the way a split second before it lands. The flag stays in the dirt.
        private IEnumerator Dodge(CutscenePlayer p)
        {
            if (cavendish == null) yield break;
            DroneCam drone = p.Drone;
            if (drone != null) drone.FigureArmRaise = 85f;
            LineRenderer beam = MakeBeam(p, "Execution Beam");
            Vector3 stood = cavendish.position;
            Vector3 aside = Vector3.Cross(Vector3.up, Flat(stood - p.Player.transform.position)) * (Random.value < 0.5f ? 1f : -1f);
            Sfx.PlayAt("laser_charge", HandOf(p), 1f, 1f, 30f);
            for (float t = 0f; t < 0.9f && !p.Skipping; t += Time.deltaTime)
            {
                beam.widthMultiplier = 0.03f + 0.03f * Mathf.Sin(t * 60f);
                beam.SetPosition(0, HandOf(p));
                beam.SetPosition(1, Vector3.Lerp(HandOf(p), stood + Vector3.up * 0.8f, t / 0.9f));
                yield return null;
            }
            DropFlag(stood);
            Sfx.PlayAt("laser_shot_strong", HandOf(p), 1f, 0.8f, 60f);
            Vector3 landing = CutsceneActor.Ground(stood + aside * 2.6f), hit = stood + Vector3.up * 0.3f;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 0.3f);
                if (cavendish != null) cavendish.position = Vector3.Lerp(stood, landing, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.9f;
                beam.widthMultiplier = 0.5f * (1f - t / 0.5f) + 0.05f;
                beam.SetPosition(0, HandOf(p));
                beam.SetPosition(1, hit);
                if (p.Skipping) break;
                yield return null;
            }
            ParticleBurst.Explosion(hit, 2f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, hit, Vector3.up, 60, 1f, 7f, 50f);
            Sfx.PlayAt("laser_blast", hit, 1f, 0.9f, 60f);
            CameraShake.Add(0.5f);
            // A scorch where he stood a moment ago.
            var scorch = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(scorch.GetComponent<Collider>());
            scorch.name = "Scorch";
            scorch.transform.position = CutsceneActor.Ground(stood) + Vector3.up * 0.02f;
            scorch.transform.localScale = new Vector3(1.4f, 0.06f, 1.4f);
            scorch.GetComponent<Renderer>().sharedMaterial = SignalLost.Mudlands.MudArt.Paint(new Color(0.1f, 0.09f, 0.08f));
            debris.Add(scorch);
            Destroy(beam.gameObject);
            if (cavendish != null)
            {
                cavendish.position = landing;
                CutsceneActor.Face(cavendish, p.Player.transform.position);
            }
            if (drone != null) drone.FigureArmRaise = 0f;
        }

        // He legs it down to the dock, hops onto the raft and casts off.
        private IEnumerator Flee(CutscenePlayer p)
        {
            if (cavendish == null) yield break;
            Vector3 landing = boat != null && boat.Dock != null ? boat.Dock.Landing.position : BoatAt() - toSea * 4f;
            float run = Vector3.Distance(Flat3(cavendish.position), Flat3(landing));
            yield return CutsceneActor.Walk(p, cavendish, landing, Mathf.Clamp(run / 8f, 0.8f, 4f), true);
            if (boat != null && cavendish != null)
            {
                Vector3 from = cavendish.position, seat = boat.CavendishSeat.position;
                for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                {
                    float k = t / 0.45f;
                    cavendish.position = Vector3.Lerp(from, seat, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
                    yield return null;
                }
                boat.Sailing = true;
                cavendish.SetParent(boat.transform, true);
                cavendish.position = boat.CavendishSeat.position;
                cavendish.rotation = Quaternion.LookRotation(toSea);
                Sfx.PlayAt("boat_creak_1", seat, 1f, 1f, 60f);
            }
            aboard = true;
            yield return SailAway(p);
        }

        // Shot after shot after the raft, all wide (he's weaving, the raft's rocking, the mechanic's had a few), until the
        // laser overheats.
        private IEnumerator ShootAfter(CutscenePlayer p)
        {
            for (float t = 0f; t < 6f && !aboard && !p.Skipping; t += Time.deltaTime) yield return null;
            DroneCam drone = p.Drone;
            if (drone != null) drone.FigureArmRaise = 85f;
            LineRenderer bolt = MakeBeam(p, "Missed Shot");
            Vector3 across = Vector3.Cross(Vector3.up, toSea);
            for (int i = 0; i < 7 && !p.Skipping; i++)
            {
                CutsceneActor.Face(p.Player.transform, BoatAt());
                Vector3 boatAt = BoatAt();
                Vector3 miss = boatAt + across * Random.Range(2.5f, 5f) * (i % 2 == 0 ? 1f : -1f) + toSea * Random.Range(-2f, 3f);
                miss.y = boatAt.y - 0.2f;
                Sfx.PlayAt("laser_shot_weak", HandOf(p), 0.9f, Random.Range(0.95f, 1.15f), 40f);
                for (float t = 0f; t < 0.12f; t += Time.deltaTime)
                {
                    bolt.widthMultiplier = 0.12f;
                    bolt.SetPosition(0, HandOf(p));
                    bolt.SetPosition(1, miss);
                    yield return null;
                }
                bolt.widthMultiplier = 0f;
                ParticleBurst.Spawn(ParticleBurst.Kind.Water, miss, Vector3.up, 40, 0.6f, 6f, 30f);
                Sfx.PlayAt("water_lap", miss, 0.6f, 1.4f, 80f);
                // Hotter with every shot: the barrel starts to smoke.
                if (i >= 3) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, HandOf(p), Vector3.up, 2 + i, 0.25f, 1.2f, 30f, new Color(0.9f, 0.9f, 0.9f, 0.7f));
                yield return p.WaitStep(Mathf.Lerp(0.45f, 0.25f, i / 6f));
            }
            // Click. Fizz. Steam.
            Sfx.PlayAt("laser_fizzle", HandOf(p), 1f, 0.8f, 30f);
            Sfx.PlayAt("electric_sizzle", HandOf(p), 0.8f, 0.7f, 30f);
            for (float t = 0f; t < 1.6f && !p.Skipping; t += Time.deltaTime)
            {
                if (Random.value < 0.5f) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, HandOf(p), Vector3.up, 2, 0.3f, 1.6f, 40f, new Color(0.95f, 0.95f, 0.95f, 0.8f));
                if (Random.value < 0.15f) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, HandOf(p), Random.onUnitSphere, 6, 0.06f, 3f, 120f);
                yield return null;
            }
            Destroy(bolt.gameObject);
            if (drone != null) drone.FigureArmRaise = 25f; // lowered, still hissing
        }

        private Vector3 BoatAt() => boat != null ? boat.transform.position : parley + toSea * 40f;

        // ---------- Spare ----------

        // Spared: he takes the raft out to sea, safe at last, until something enormous bursts out of the water.
        private Cutscene Spare()
        {
            Vector3 dock = Vector3.zero;
            return Cutscene.Make("Ending: spare")
                .Say("Mechanic", "Go. Take the raft. And don't ever come back.")
                .Say("Cavendish", "Bless you, mechanic! You won't regret this! Truly!")
                .Do(() => DropFlag(cavendish != null ? cavendish.position + cavendish.right * 0.9f : parley))
                .Say("Cavendish", "Here. Keep the flag, as a memento. I shan't be needing it where I'm going!")
                .FadeOut(0.8f)
                .Add(p =>
                {
                    if (boat == null) boat = FindFirstObjectByType<DockBoat>();
                    dock = boat != null && boat.Dock != null ? boat.Dock.transform.position : (boat != null ? boat.transform.position : p.Player.transform.position);
                    if (boat != null) toSea = Flat(boat.transform.position);
                    // The player on the dock, Cavendish aboard.
                    CutsceneActor.PlacePlayer(p, dock - toSea * 2f, BoatAt());
                    if (boat != null && cavendish != null)
                    {
                        boat.Sailing = true;
                        cavendish.SetParent(boat.transform, true);
                        cavendish.position = boat.CavendishSeat.position;
                        cavendish.rotation = Quaternion.LookRotation(toSea);
                    }
                    aboard = true;
                    return null;
                })
                .Shot(() => dock - toSea * 6f + Vector3.Cross(Vector3.up, toSea) * 5f + Vector3.up * 4f, BoatAt, 45f)
                .FadeIn(0.8f)
                .Together(SailAway)
                .Say("Cavendish", "Ha! Free! FREE! So long, mechanic! Cavendish sails again!")
                .Then(WhaleEnding(true));
        }

        // Out at sea on the raft, then the whale: both verdicts end here (12-06).
        private Cutscene WhaleEnding(bool spared)
        {
            Vector3 Dock() => boat != null && boat.Dock != null ? boat.Dock.transform.position : parley + toSea * 16f;
            Vector3 Me() => p0().Player.transform.position;
            Vector3 Toward() => Flat(BoatAt() - Me());
            return Cutscene.Make("Ending: the whale")
                .Shot(() => Dock() + Vector3.up * 5f - toSea * 6f, () => BoatAt() + Vector3.up * 14f, 62f, glide: true)
                .Wait(spared ? 2.5f : 1.2f)
                .Run(WhaleStrikes)
                // Behind the mechanic, looking out at the empty sea.
                .Shot(() => Me() - Toward() * 4f + Vector3.up * 2.2f + Vector3.Cross(Vector3.up, Toward()) * 1.5f, () => Me() + Vector3.up * 1.3f, 40f)
                .Do(() => CutsceneActor.Face(p0().Player.transform, BoatAt()))
                .Wait(1f)
                .Say("Mechanic", spared ? "Well... karma is a beach." : "...Huh. The whale's a better shot than me.")
                .Say("Mechanic", spared ? "He had it coming anyway, I guess." : "Well. Karma is a beach.");
        }

        private IEnumerator SailAway(CutscenePlayer p)
        {
            if (boat == null) yield break;
            Vector3 sea = Flat(boat.transform.position);
            if (boat.Wake != null) boat.Wake.emitting = true;
            Transform t = boat.transform;
            Quaternion facing = Quaternion.LookRotation(sea);
            while (boat != null && !CavendishGone)
            {
                t.position += sea * 5f * Time.deltaTime;
                t.rotation = Quaternion.Slerp(t.rotation, facing * boat.Rock(Time.time), 1f - Mathf.Exp(-2f * Time.deltaTime));
                yield return null;
            }
        }

        private IEnumerator WhaleStrikes(CutscenePlayer p)
        {
            Vector3 boatAt = boat != null ? boat.transform.position : p.Player.transform.position + Vector3.forward * 60f;
            Vector3 sea = Flat(boatAt);
            float waterY = boatAt.y;
            whale = EndingProps.Load("SkyWhale");
            if (whale == null)
            {
                // No model: the raft just goes under in a great splash.
                ParticleBurst.Spawn(ParticleBurst.Kind.Water, boatAt, Vector3.up, 300, 1.4f, 18f, 30f);
                if (boat != null) boat.gameObject.SetActive(false);
                CavendishGone = true;
                yield return p.WaitStep(1.5f);
                yield break;
            }
            p.Own(whale.gameObject);
            whale.localScale = Vector3.one * 1.1f;
            Transform wingL = EndingProps.Find(whale, "WingL"), wingR = EndingProps.Find(whale, "WingR"), tail = EndingProps.Find(whale, "Tail");
            Quaternion wingLRest = wingL != null ? wingL.localRotation : Quaternion.identity, wingRRest = wingR != null ? wingR.localRotation : Quaternion.identity;
            Quaternion tailRest = tail != null ? tail.localRotation : Quaternion.identity;
            // It comes up from deep below, mouth first, through the raft, and on up into the sky: across the dock's
            // view (side-on, so it reads as a whale with wings rather than a bulge in the water).
            Vector3 across = Vector3.Cross(Vector3.up, sea);
            Vector3 start = boatAt - across * 30f + Vector3.down * 36f;
            Vector3 through = boatAt + Vector3.up * 6f;
            Vector3 sky = boatAt + across * 70f + sea * 25f + Vector3.up * 75f;
            Sfx.PlayAt("worm_rumble", boatAt, 1f, 0.5f, 300f);
            CameraShake.Add(0.3f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Water, boatAt, Vector3.up, 60, 0.8f, 4f, 80f);
            yield return p.WaitStep(0.8f);
            bool swallowed = false, splashed = false;
            float seconds = 5.5f;
            Vector3 last = start;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                // A quadratic curve through the raft at about a third of the way.
                Vector3 a = Vector3.Lerp(start, through, Mathf.Clamp01(k / 0.33f));
                Vector3 at = k < 0.33f ? a : Vector3.Lerp(through, sky, (k - 0.33f) / 0.67f);
                at.y += k > 0.33f ? Mathf.Sin((k - 0.33f) / 0.67f * Mathf.PI) * 10f : 0f;
                Vector3 dir = at - last;
                if (dir.sqrMagnitude > 0.0001f) whale.rotation = Quaternion.Slerp(whale.rotation, Quaternion.LookRotation(dir.normalized), 1f - Mathf.Exp(-8f * Time.deltaTime));
                whale.position = at - whale.forward * 21f; // its mouth leads
                last = at;
                float flap = Mathf.Sin(t * 3.2f) * 28f;
                if (wingL != null) wingL.localRotation = wingLRest * Quaternion.AngleAxis(flap, Vector3.forward);
                if (wingR != null) wingR.localRotation = wingRRest * Quaternion.AngleAxis(-flap, Vector3.forward);
                if (tail != null) tail.localRotation = tailRest * Quaternion.AngleAxis(Mathf.Sin(t * 2.4f) * 16f, Vector3.right);
                if (!splashed && whale.position.y + 18f > waterY)
                {
                    splashed = true;
                    ParticleBurst.Spawn(ParticleBurst.Kind.Water, boatAt, Vector3.up, 500, 1.8f, 26f, 40f);
                    Sfx.PlayAt("water_lap", boatAt, 1f, 0.4f, 300f);
                    Sfx.PlayAt("kong_roar", boatAt, 1f, 0.45f, 400f);
                    CameraShake.Add(0.7f);
                }
                if (!swallowed && k >= 0.33f)
                {
                    swallowed = true;
                    Sfx.PlayAt("crab_snip", boatAt, 1f, 0.3f, 300f);
                    if (boat != null) { boat.Sailing = true; boat.gameObject.SetActive(false); }
                    if (cavendish != null) cavendish.gameObject.SetActive(false);
                    CavendishGone = true;
                    ParticleBurst.Spawn(ParticleBurst.Kind.Water, boatAt + Vector3.up * 4f, Vector3.up, 200, 1.2f, 14f, 60f);
                }
                if (p.Skipping) break;
                yield return null;
            }
            if (!swallowed)
            {
                if (boat != null) boat.gameObject.SetActive(false);
                if (cavendish != null) cavendish.gameObject.SetActive(false);
                CavendishGone = true;
            }
            whale.gameObject.SetActive(false);
        }

        // ---------- 3. The rebuild ----------

        private IEnumerator Rebuild()
        {
            Current = Stage.Rebuild;
            Vector3 shipAt = ship != null ? ship.position : encounter.transform.position;
            Vector3 front = ship != null ? Flat(ship.forward) : Vector3.forward;
            Vector3 CampAt() => camp != null ? camp.transform.position : shipAt;
            Vector3 FromShip() => Flat(CampAt() - shipAt);
            Cutscene campShot = Cutscene.Make("Ending: the camp")
                .Shot(() => CampAt() + FromShip() * 11f + Vector3.up * 4.5f, () => CampAt() + Vector3.up * 0.8f, 50f)
                .Say("Eugene", "And the boys put the camp back up. Every trophy on the rack, pal. We even saved you a spot.");
            Cutscene timelapse = Cutscene.Make("Ending: the rebuild")
                .FadeOut(0.8f)
                .Add(p =>
                {
                    CutsceneActor.PlacePlayer(p, shipAt + Vector3.Cross(Vector3.up, front) * 9f, shipAt);
                    SpawnCrew(p, shipAt, front);
                    PrepareRebuild(shipAt, front);
                    return null;
                })
                // Above the hull (a focus inside it pulls the drone in through the plating), wide enough for the scrap heap.
                .Orbit(() => ShipBounds().center + Vector3.up * (ShipBounds().extents.y + 1f), ShipBounds().extents.magnitude + 30f, 18f, 14f, null, 55f)
                .FadeIn(0.8f)
                .Line("", "Over the next few days...", 3f)
                .Run(Timelapse)
                .Branch(() => camp != null, campShot)
                .Shot(() => ShipBounds().center + (front * 0.8f + Vector3.Cross(Vector3.up, front) * 0.6f) * (ShipBounds().extents.magnitude + 12f) + Vector3.up * 4f,
                    () => ShipBounds().center + Vector3.up * ShipBounds().extents.y * 0.6f, 50f)
                .Say("Eugene", "There she is! Good as new... ish. Mostly the ish.")
                .Say("Mechanic", "She's beautiful. I couldn't have done it without you lot.")
                .FirstPerson();
            bool done = false;
            timelapse.Play(() => done = true);
            yield return new WaitUntil(() => done);
            Goodbyes();
        }

        private void SpawnCrew(CutscenePlayer p, Vector3 shipAt, Vector3 front)
        {
            GameObject[] prefabs = encounter.CrewPrefabs;
            Vector3 side = Vector3.Cross(Vector3.up, front);
            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] == null) continue;
                Vector3 at = shipAt + front * 10f + side * ((i - (prefabs.Length - 1) * 0.5f) * 2.2f);
                GameObject crab = CutsceneActor.Puppet(p, prefabs[i], at, Quaternion.LookRotation(-front), i == 0 ? "Eugene (ending)" : prefabs[i].name + " (ending)");
                if (crab == null) continue;
                p.Keep(crab); // they stay for the goodbyes
                crew.Add(crab.transform);
                if (i == 0) eugene = crab.transform;
            }
        }

        // ---------- The rebuild's pieces (12-06) ----------

        // The wreckage the crash scattered round the Wasteland (the same pieces as CrashSiteWreckBuilder.DebrisNames).
        private static readonly HashSet<string> DebrisNames = new HashSet<string>
        {
            "HullChunk", "HullPanel", "HullPanelSmall", "Crate", "Barrel", "Pipe", "Rib", "Seat", "Gear", "CableBundle", "Strut", "BrokenWing", "ScorchMark"
        };

        // The ship's parts, repaired one a day in this order (tools/blender/crashed_ship.py names them).
        private static readonly string[] ShipParts = { "Wings And Fin", "Dressing", "Hull Shell" };

        private Vector3 ringCentre, ringRight, ringFront, heapAt;
        private float ringX = 4f, ringZ = 8f, ringTop = 2f;

        private void PrepareRebuild(Vector3 shipAt, Vector3 front)
        {
            Bounds hull = ShipBounds();
            ringRight = Vector3.Cross(Vector3.up, front);
            ringFront = front;
            ringCentre = new Vector3(hull.center.x, shipAt.y, hull.center.z);
            ringX = Mathf.Max(2f, Mathf.Abs(ringRight.x) * hull.extents.x + Mathf.Abs(ringRight.z) * hull.extents.z);
            ringZ = Mathf.Max(2f, Mathf.Abs(front.x) * hull.extents.x + Mathf.Abs(front.z) * hull.extents.z);
            ringTop = hull.extents.y;

            // The mech's scattered parts are hauled into one heap beside the ship, to be taken apart.
            heapAt = CutsceneActor.Ground(ringCentre - ringRight * (ringX + 11f));
            heap = new GameObject("Mech Scrap Heap").transform;
            heap.position = heapAt;
            int stacked = 0;
            foreach (GameObject piece in debris)
            {
                if (piece == null) continue;
                if (piece.name == "Scorch" || piece.GetComponent<MeshFilter>() == null) { islandDebris.Add(piece); continue; }
                if (piece.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
                piece.transform.SetParent(heap, true);
                Vector2 r = Random.insideUnitCircle * 3.6f;
                piece.transform.position = heapAt + new Vector3(r.x, 0.2f + (stacked % 9) * 0.22f * (1f - r.magnitude / 4f), r.y);
                piece.transform.rotation = Random.rotation;
                heapPieces.Add(piece);
                stacked++;
            }
            // The nearest pieces go first, so the heap is eaten from the outside in.
            heapPieces.Sort((a, b) => Vector3.Distance(b.transform.position, heapAt).CompareTo(Vector3.Distance(a.transform.position, heapAt)));

            // The island's wreckage: round the arena, the old camp and the open ground, nearest the ship first.
            foreach (Transform root in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (root.name != "Scenery" && root.name != "Arena" && root.name != "Ruined Camp") continue;
                if (root.name == "Ruined Camp") ruinedCamp = root.gameObject;
                foreach (Transform child in root)
                    if (child.gameObject.activeSelf && DebrisNames.Contains(child.name.Split(' ')[0])) islandDebris.Add(child.gameObject);
            }
            islandDebris.Sort((a, b) => Vector3.Distance(a.transform.position, shipAt).CompareTo(Vector3.Distance(b.transform.position, shipAt)));

            PrepareCamp(shipAt, front);
            PrepareRepair();
        }

        // The crabs' camp (the desert's, with every level's trophy stands) goes up where the old one was knocked flat, with
        // one more stand for Cavendish's flag. Hidden until the timelapse puts it up.
        private void PrepareCamp(Vector3 shipAt, Vector3 front)
        {
            GameObject prefab = encounter.CampPrefab;
            if (prefab == null) return;
            Vector3 at = shipAt + front * 22f;
            if (ruinedCamp != null)
            {
                Transform fire = ruinedCamp.transform.Find("FirePit");
                at = fire != null ? fire.position : ruinedCamp.transform.position;
            }
            GameObject made = Instantiate(prefab, CutsceneActor.Ground(at), Quaternion.identity);
            made.name = "Crew Camp (ending)";
            camp = made.GetComponent<IslandCamp>();
            made.SetActive(false);
            TrophyStand source = null;
            foreach (TrophyStand stand in made.GetComponentsInChildren<TrophyStand>(true))
            {
                if (stand.Index == 0) source = stand;
                if (!campStands.Contains(stand.transform.parent)) campStands.Add(stand.transform.parent);
            }
            if (source == null) return;
            // Cavendish's stand: a copy of the tutorial's, between it and the tent (100 degrees round the ring, 7 m out).
            var group = new GameObject("Finale Stand").transform;
            group.SetParent(made.transform, false);
            GameObject copy = Instantiate(source.gameObject, group);
            copy.name = "Trophy Stand " + (CampSave.FinaleStand + 1) + " (Cavendish)";
            float angle = 100f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 7f;
            copy.transform.localPosition = offset;
            copy.transform.localRotation = Quaternion.LookRotation(-offset);
            copy.transform.position = CutsceneActor.Ground(copy.transform.position);
            flagStand = copy.GetComponent<TrophyStand>();
            flagStand.Configure(CampSave.FinaleStand);
            foreach (Transform model in flagStand.Mount) Destroy(model.gameObject); // the copied stand's trophy, if it had one
            campStands.Add(group);
        }

        // The burnt ship and the clean one, split into their three parts: each day one part swaps from burnt to clean.
        private void PrepareRepair()
        {
            if (burnt == null) return;
            repaired = ShipModels.Find(burnt.parent) ?? ShipModels.LoadShip(burnt.parent);
            if (repaired != null)
            {
                // The crabs cleared the bottles out with everything else.
                ShipModels.SetClutter(repaired, false);
                Transform old = clean;
                clean = repaired;
                wreckInsides.Clear();
                foreach (Renderer r in burnt.parent.GetComponentsInChildren<Renderer>(true))
                    if (!(r is ParticleSystemRenderer) && !r.transform.IsChildOf(burnt) && !r.transform.IsChildOf(repaired) && (old == null || !r.transform.IsChildOf(old)))
                        wreckInsides.Add(r);
            }
            if (clean == null) return;
            clean.gameObject.SetActive(true);
            void Sort(Transform model, List<Renderer>[] into, bool on)
            {
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    int part = ShipParts.Length - 1;
                    for (Transform t = r.transform; t != null && t != model.parent; t = t.parent)
                    {
                        int found = System.Array.FindIndex(ShipParts, n => t.name.EndsWith(n));
                        if (found >= 0) { part = found; break; }
                    }
                    into[part].Add(r);
                    r.enabled = on;
                }
            }
            Sort(burnt, burntParts, true);
            Sort(clean, cleanParts, false);
        }

        /// <summary>
        /// Whole again, she stands level on her landing legs instead of lying nose-down and rolled where she crashed:
        /// the wreck's Hull (the new model, and the old colliders with it) is turned upright on the ground under it.
        /// </summary>
        private void LevelShip()
        {
            if (repaired == null || repaired.parent == null || ship == null) return;
            Transform hull = repaired.parent;
            Vector3 at = hull.position;
            // The ship was set 0.4 m into the ground (FinaleBuilder.PlaceShip); the legs' pads sit on the hull's y 0.
            hull.SetPositionAndRotation(new Vector3(at.x, ship.position.y + 0.4f, at.z), Quaternion.LookRotation(Flat(hull.forward), Vector3.up));
            Physics.SyncTransforms();
        }

        /// <summary>True once the repaired ship stands level (tests).</summary>
        public bool ShipLevel => repaired != null && repaired.gameObject.activeInHierarchy && Vector3.Angle(repaired.up, Vector3.up) < 1f;

        /// <summary>The Blender ship the wreck was repaired into, or null (tests).</summary>
        public Transform RepairedShip => repaired;

        private void ApplyRepair(int stage)
        {
            RepairStage = stage;
            int part = stage - 1;
            if (part < 0 || part >= ShipParts.Length) return;
            Bounds where = new Bounds(ringCentre + Vector3.up * ringTop, Vector3.one);
            bool first = true;
            foreach (Renderer r in burntParts[part]) if (r != null) { r.enabled = false; if (first) { where = r.bounds; first = false; } else where.Encapsulate(r.bounds); }
            foreach (Renderer r in cleanParts[part]) if (r != null) r.enabled = true;
            if (stage == ShipParts.Length)
            {
                foreach (Renderer r in wreckInsides) if (r != null) r.enabled = false;
                LevelShip();
            }
            // A puff of white smoke and a shower of welding sparks as the new part goes on.
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, where.center, Vector3.up, 60, 2f, 3f, 90f, new Color(0.92f, 0.92f, 0.92f));
            for (int i = 0; i < 6; i++)
            {
                Vector3 spot = where.center + Vector3.Scale(Random.insideUnitSphere, where.extents) * 0.8f;
                GaussFx.Pop(spot, (spot - where.center).normalized, 0.5f, 12);
            }
            Sfx.PlayAt("part_fanfare", where.center, 0.6f, 1f + part * 0.08f, 200f);
            if (stage == 2)
            {
                // The wreck's smoke and fires (on the ship or set around it) go out.
                float reach = Mathf.Max(ringX, ringZ) + 15f;
                foreach (ParticleSystem smoke in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                    if (smoke.main.loop && Vector3.Distance(Flat3(smoke.transform.position), Flat3(ringCentre)) < reach) smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        // The heap is taken apart night by night: share 0 = all there, 1 = gone.
        private void EatHeap(float share)
        {
            if (heap == null) return;
            int gone = Mathf.FloorToInt(Mathf.Clamp01(share) * heapPieces.Count);
            for (int i = 0; i < gone; i++)
                if (heapPieces[i] != null && heapPieces[i].activeSelf)
                {
                    heapPieces[i].SetActive(false);
                    if (Random.value < 0.5f) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, heapPieces[i].transform.position, Vector3.up, 12, 0.1f, 4f, 70f);
                }
            heap.localScale = Vector3.one * Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(share));
            if (share >= 1f) heap.gameObject.SetActive(false);
        }

        // The island's wreckage is cleared away a little at a time: share 0 = all there, 1 = all gone.
        private void ClearIsland(float share)
        {
            int gone = Mathf.FloorToInt(Mathf.Clamp01(share) * islandDebris.Count);
            for (int i = 0; i < gone; i++)
                if (islandDebris[i] != null && islandDebris[i].activeSelf)
                {
                    islandDebris[i].SetActive(false);
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sand, islandDebris[i].transform.position + Vector3.up * 0.3f, Vector3.up, 10, 0.8f, 2f, 70f);
                }
        }

        private void RaiseCamp()
        {
            if (ruinedCamp != null)
            {
                foreach (Transform piece in ruinedCamp.transform) ParticleBurst.Spawn(ParticleBurst.Kind.Sand, piece.position + Vector3.up * 0.3f, Vector3.up, 8, 0.8f, 2f, 70f);
                ruinedCamp.SetActive(false);
            }
            if (camp == null) return;
            foreach (Transform group in campStands) if (group != null) group.gameObject.SetActive(false);
            camp.gameObject.SetActive(true);
            camp.Pack();
            camp.StartCoroutine(camp.SetUp(2f));
        }

        // The trophy racks go up one by one, each out of a puff of sand.
        private IEnumerator RaiseStands(float gap)
        {
            foreach (Transform group in campStands)
            {
                if (group == null) continue;
                Vector3 full = group.localScale;
                group.localScale = full * 0.05f;
                group.gameObject.SetActive(true);
                foreach (Transform stand in group) ParticleBurst.Spawn(ParticleBurst.Kind.Sand, stand.position + Vector3.up * 0.2f, Vector3.up, 14, 0.45f, 2.2f, 70f);
                for (float t = 0f; t < 0.35f; t += Time.deltaTime)
                {
                    group.localScale = full * Mathf.SmoothStep(0.05f, 1f, t / 0.35f);
                    yield return null;
                }
                group.localScale = full;
                yield return new WaitForSeconds(gap);
            }
        }

        // ---------- The crew at work ----------

        private enum Job { Ship, Heap, Camp, Free }

        // An ellipse round the hull (long along the ship) where the crew stand to work on her.
        private Vector3 HullRing(float angle, float pad) =>
            CutsceneActor.Ground(ringCentre + ringRight * Mathf.Cos(angle) * (ringX + pad) + ringFront * Mathf.Sin(angle) * (ringZ + pad) + Vector3.up * 4f);

        private float RingAngle(Vector3 at)
        {
            Vector3 d = at - ringCentre;
            return Mathf.Atan2(Vector3.Dot(d, ringFront) / ringZ, Vector3.Dot(d, ringRight) / ringX);
        }

        private Vector3 JobSpot(Job job, float angle) => job switch
        {
            Job.Ship => HullRing(angle, 1.4f),
            Job.Heap => CutsceneActor.Ground(heapAt + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 3.4f + Vector3.up * 4f),
            _ => camp != null ? CutsceneActor.Ground(camp.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 3.5f + Vector3.up * 4f) : ringCentre
        };

        private Vector3 JobLook(Job job, float angle) => job switch
        {
            Job.Ship => ringCentre + ringRight * Mathf.Cos(angle) * ringX * 0.8f + ringFront * Mathf.Sin(angle) * ringZ * 0.8f + Vector3.up * ringTop * 0.9f,
            Job.Heap => heapAt + Vector3.up * 0.8f,
            _ => camp != null ? camp.transform.position + Vector3.up * 0.5f : ringCentre
        };

        // Who works where, a shift (half a day) at a time: Eugene runs the ship; two cousins put the camp up on the first
        // day; the rest take turns at the ship and the mech's heap; the mechanic starts on the heap.
        private Job JobFor(int i, int shift, bool mechanic)
        {
            if (mechanic) return heap != null && shift % 2 == 0 ? Job.Heap : Job.Ship;
            if (i == 0) return Job.Ship;
            if (camp != null && shift < 2 && (i == 1 || i == 2)) return Job.Camp;
            return heap != null && (i + shift) % 3 == 0 ? Job.Heap : Job.Ship;
        }

        // Where a worker is, k of the way from one job to the next. Round the hull, never through it: from the ship they
        // walk round the ring to the side nearest where they're going, then out; to the ship, in and then round.
        private Vector3 Travel(Job fromJob, float fromAngle, Vector3 fromSpot, Job toJob, float toAngle, Vector3 toSpot, float k)
        {
            if (fromJob == Job.Ship && toJob == Job.Ship)
                return HullRing(Mathf.LerpAngle(fromAngle * Mathf.Rad2Deg, toAngle * Mathf.Rad2Deg, k) * Mathf.Deg2Rad, 1.4f);
            if (fromJob == Job.Ship)
            {
                float exit = RingAngle(toSpot);
                if (k < 0.6f) return HullRing(Mathf.LerpAngle(fromAngle * Mathf.Rad2Deg, exit * Mathf.Rad2Deg, k / 0.6f) * Mathf.Deg2Rad, 1.4f);
                return CutsceneActor.Ground(Vector3.Lerp(HullRing(exit, 1.4f), toSpot, (k - 0.6f) / 0.4f) + Vector3.up * 4f);
            }
            if (toJob == Job.Ship)
            {
                float entry = RingAngle(fromSpot);
                if (k < 0.4f) return CutsceneActor.Ground(Vector3.Lerp(fromSpot, HullRing(entry, 1.4f), k / 0.4f) + Vector3.up * 4f);
                return HullRing(Mathf.LerpAngle(entry * Mathf.Rad2Deg, toAngle * Mathf.Rad2Deg, (k - 0.4f) / 0.6f) * Mathf.Deg2Rad, 1.4f);
            }
            return CutsceneActor.Ground(Vector3.Lerp(fromSpot, toSpot, k) + Vector3.up * 4f);
        }

        // ---------- The timelapse ----------

        private IEnumerator Timelapse(CutscenePlayer p)
        {
            FindSky();
            const float seconds = 18f, days = 3f, walk = 1.1f;
            var workers = new List<Transform>(crew) { p.Player.transform };
            int n = workers.Count;
            var job = new Job[n];
            var fromJob = new Job[n];
            var angle = new float[n];
            var fromAngle = new float[n];
            var fromSpot = new Vector3[n];
            for (int i = 0; i < n; i++) job[i] = Job.Free; // lined up in front of the ship to start
            int shift = -1;
            float shiftStart = 0f;
            bool campUp = false, standsUp = false;
            int sizzles = 0;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float day = t / seconds * days;
                SetTimeOfDay(day);
                int now = Mathf.FloorToInt(day * 2f);
                if (now != shift)
                {
                    shift = now;
                    shiftStart = t;
                    for (int i = 0; i < n; i++)
                    {
                        if (workers[i] == null) continue;
                        fromJob[i] = job[i];
                        fromAngle[i] = angle[i];
                        fromSpot[i] = workers[i].position;
                        job[i] = JobFor(i, shift, i == n - 1);
                        // Spread round the hull (the golden angle), moving on a little each shift.
                        angle[i] = job[i] == Job.Ship ? i * 2.39996f + shift * 0.9f : i * 1.7f + shift * 0.6f;
                    }
                }
                float k = Mathf.Clamp01((t - shiftStart) / walk);
                bool moving = k < 1f;
                for (int i = 0; i < n; i++)
                {
                    Transform who = workers[i];
                    if (who == null) continue;
                    Vector3 spot = JobSpot(job[i], angle[i]), look = JobLook(job[i], angle[i]);
                    Vector3 at = Travel(fromJob[i], fromAngle[i], fromSpot[i], job[i], angle[i], spot, Mathf.SmoothStep(0f, 1f, k));
                    if (moving)
                    {
                        CutsceneActor.Face(who, at + (at - who.position));
                        at.y += Mathf.Abs(Mathf.Sin(t * 14f + i)) * 0.14f; // scuttling
                    }
                    else
                    {
                        CutsceneActor.Face(who, look);
                        at.y += Mathf.Abs(Mathf.Sin(t * 9f + i * 1.3f)) * 0.05f; // hammering away
                        if (Random.value < Time.deltaTime * 2.2f)
                        {
                            if (job[i] == Job.Ship)
                            {
                                GaussFx.Pop(look, (look - ringCentre).normalized, 0.35f, 9);
                                if (sizzles++ % 4 == 0) Sfx.PlayAt("electric_sizzle", look, 0.45f, Random.Range(0.9f, 1.3f), 60f);
                            }
                            else if (job[i] == Job.Heap)
                            {
                                ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, look, Vector3.up, 10, 0.1f, 4f, 80f);
                                if (sizzles++ % 3 == 0) Sfx.PlayAt("scrap_clink_" + Random.Range(1, 4), look, 0.6f, Random.Range(0.9f, 1.2f), 60f);
                            }
                            else ParticleBurst.Spawn(ParticleBurst.Kind.Sand, look, Vector3.up, 6, 0.4f, 1.5f, 70f);
                        }
                    }
                    who.position = at;
                }
                if (p.Drone != null) p.Drone.FigureWalking = moving;
                // The ship: a part a day, done at dawn.
                while (RepairStage < Mathf.Min(ShipParts.Length, Mathf.FloorToInt(day))) ApplyRepair(RepairStage + 1);
                // The mech: taken apart through each night.
                EatHeap((Mathf.Floor(day) + Mathf.Clamp01((day - Mathf.Floor(day) - 0.5f) * 2f)) / days);
                // The island: the wreckage cleared, a bit at a time.
                ClearIsland(day / (days - 0.3f));
                // The camp goes up the first morning, its trophy racks after.
                if (!campUp && day > 0.12f) { campUp = true; RaiseCamp(); }
                if (!standsUp && day > 0.5f && camp != null) { standsUp = true; StartCoroutine(RaiseStands(0.3f)); }
                if (p.Skipping) break;
                yield return null;
            }
            if (p.Drone != null) p.Drone.FigureWalking = false;
            // Everything finished, whether watched or skipped.
            if (!campUp) RaiseCamp();
            if (camp != null)
            {
                camp.SetUpNow();
                foreach (Transform group in campStands) if (group != null) { group.gameObject.SetActive(true); group.localScale = Vector3.one; }
            }
            while (RepairStage < ShipParts.Length) ApplyRepair(RepairStage + 1);
            if (burnt != null && clean != null && burntParts[0].Count + burntParts[1].Count + burntParts[2].Count == 0)
            {
                burnt.gameObject.SetActive(false);
                clean.gameObject.SetActive(true);
            }
            EatHeap(1f);
            ClearIsland(1f);
            foreach (GameObject piece in debris) if (piece != null) piece.SetActive(false);
            SetTimeOfDay(days + 0.08f); // a fresh morning
            Rebuilt = true;
            Sfx.Play("part_fanfare", 0.9f);
            // Everyone back in a row in front of her.
            Vector3 shipAt = ship != null ? ship.position : encounter.transform.position;
            Vector3 front = ship != null ? Flat(ship.forward) : Vector3.forward, side = Vector3.Cross(Vector3.up, front);
            for (int i = 0; i < crew.Count; i++)
                if (crew[i] != null)
                {
                    crew[i].position = CutsceneActor.Ground(shipAt + front * 12f + side * ((i - (crew.Count - 1) * 0.5f) * 2.2f));
                    CutsceneActor.Face(crew[i], shipAt + front * 20f);
                }
            CutsceneActor.PlacePlayer(p, shipAt + front * 17f, shipAt + front * 12f);
        }

        private void FindShip()
        {
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == "Model (Burnt)" && t.parent != null && t.parent.name == "Hull")
                {
                    burnt = t;
                    clean = t.parent.Find("Model");
                    ship = t.parent.parent != null ? t.parent.parent : t.parent;
                    return;
                }
        }

        private Bounds ShipBounds()
        {
            var b = new Bounds(ship != null ? ship.position : encounter.transform.position, Vector3.one * 8f);
            if (ship == null) return b;
            bool first = true;
            foreach (Renderer r in ship.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        // ---------- The sky (the timelapse's days and nights) ----------

        private void FindSky()
        {
            if (sun != null) return;
            sun = RenderSettings.sun;
            if (sun == null)
                foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) return;
            sunRest = sun.transform.rotation;
            sunIntensity = sun.intensity;
            ambientRest = RenderSettings.ambientIntensity;
            ambientSky = RenderSettings.ambientSkyColor;
            fogColor = RenderSettings.fogColor;
            fogWas = RenderSettings.fog;
        }

        /// <summary>Time of day in days from now (0 = the scene's own light; whole numbers come round to it again).</summary>
        private void SetTimeOfDay(float days)
        {
            if (sun == null) return;
            float turn = days * 360f;
            sun.transform.rotation = Quaternion.AngleAxis(turn, Vector3.right) * sunRest;
            float elevation = Vector3.Dot(-sun.transform.forward, Vector3.up);
            float day = Mathf.Clamp01(elevation * 3f + 0.2f);
            sun.intensity = Mathf.Lerp(0.05f, sunIntensity, day);
            sun.color = Color.Lerp(new Color(0.55f, 0.62f, 1f), Color.white, day);
            RenderSettings.ambientIntensity = Mathf.Lerp(0.25f, ambientRest, day);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.08f, 0.1f, 0.2f), ambientSky, day);
            RenderSettings.fogColor = Color.Lerp(new Color(0.05f, 0.06f, 0.12f), fogColor, day);
        }

        private void RestoreSky()
        {
            if (sun == null) return;
            sun.transform.rotation = sunRest;
            sun.intensity = sunIntensity;
            sun.color = Color.white;
            RenderSettings.ambientIntensity = ambientRest;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fog = fogWas;
        }

        // ---------- 4. Goodbyes (play) ----------

        private void Goodbyes()
        {
            Current = Stage.Goodbyes;
            // Eugene found Cavendish's flag down by the water: the last trophy, for the stand the crabs added (12-06).
            PlayerInventory pockets = PlayerInventory.Current;
            if (flagStand != null && pockets != null && !CampSave.IsPlaced(FlagTrophy))
            {
                if (!pockets.HasKeyItem(FlagTrophy)) pockets.AddKeyItem(FlagTrophy);
                if (droppedFlag != null) droppedFlag.SetActive(false);
                GameplayOverlay.Instance.ShowItemCard("Cavendish's White Flag",
                    "Eugene found it down by the water. Set it on the new stand at camp: the last trophy.", new Color(1f, 0.85f, 0.35f), "BOSS TROPHY");
                GameplayOverlay.Instance.SetQuest("Homeward Bound", "Set Cavendish's White Flag on the new trophy stand at camp.");
                if (flagStand.TryGetComponent(out SignalLost.Scanner.QuestSignalSource signal)) signal.enabled = true;
                TrophyStand.Placed += OnFlagPlaced;
                return;
            }
            OfferThanks();
        }

        private void OnFlagPlaced(string id)
        {
            if (id != FlagTrophy) return;
            TrophyStand.Placed -= OnFlagPlaced;
            if (flagStand != null && flagStand.TryGetComponent(out SignalLost.Scanner.QuestSignalSource signal)) signal.enabled = false;
            Sfx.Play("quest_chime", 0.8f);
            OfferThanks();
        }

        // Then the goodbyes: E on Eugene.
        private void OfferThanks()
        {
            if (Current != Stage.Goodbyes || Thanked) return;
            GameplayOverlay.Instance.SetQuest("Homeward Bound", "The ship is fixed! Thank Eugene and the cousins before you go.");
            if (eugene != null)
            {
                var talk = eugene.gameObject.AddComponent<EndingInteraction>();
                talk.Setup("Thank Eugene and the cousins", () =>
                {
                    Destroy(talk);
                    Thank();
                });
                var collider = eugene.gameObject.AddComponent<CapsuleCollider>();
                collider.center = Vector3.up * 0.8f;
                collider.radius = 1.1f;
                collider.height = 2.2f;
            }
            else Thank();
        }

        /// <summary>Thanks the crew (as if E was pressed on Eugene; for tests too).</summary>
        public void Thank()
        {
            if (Thanked) return;
            Thanked = true;
            if (eugene != null && eugene.TryGetComponent(out EndingInteraction talk)) Destroy(talk);
            Vector3 shipAt = ship != null ? ship.position : transform.position;
            Vector3 front = ship != null ? Flat(ship.forward) : Vector3.forward;
            Vector3 E() => eugene != null ? eugene.position + Vector3.up * 0.6f : shipAt;
            Cutscene.Make("Ending: goodbyes")
                .Add(p => { CutsceneActor.Face(p.Player.transform, E()); return null; })
                .Shot(() => p0().Player.transform.position - Flat(E() - p0().Player.transform.position) * 3f + Vector3.up * 1.9f + Vector3.Cross(Vector3.up, front) * 1.2f, E, 45f)
                .Say("Mechanic", "Eugene. Boys. Thank you. For everything. I mean it.")
                .Say("Eugene", "Aw, shucks. Go on, get outta here before I start leaking from the eyestalks.")
                .Do(() => Sfx.Play("crab_cheer", 0.9f))
                .Shot(() => E() + front * 7f + Vector3.up * 2.5f, () => E() - front * 1f, 50f)
                .Say("Eugene", "The Bucket Brothers will never forget you, pal. Drop us a postcard from the stars!")
                .Say("Mechanic", "Look after yourselves. And stay away from capybaras.")
                .FirstPerson()
                .Play(ReadyToBoard);
        }

        private void ReadyToBoard()
        {
            Current = Stage.Board;
            GameplayOverlay.Instance.SetQuest("Homeward Bound", $"Board your ship ({SignalLost.Core.KeyBindings.Hint("interact")}).");
            if (ship == null) { Board(); return; }
            var board = ship.gameObject.AddComponent<EndingInteraction>();
            board.Setup("Board the ship", () =>
            {
                Destroy(board);
                Board();
            });
        }

        // ---------- 5. The flight ----------

        /// <summary>Boards the ship (as if E was pressed on it; for tests too).</summary>
        public void Board()
        {
            if (Current == Stage.Flight || Current == Stage.Credits) return;
            Current = Stage.Flight;
            if (ship != null && ship.TryGetComponent(out EndingInteraction board)) Destroy(board);
            StartCoroutine(Flight());
        }

        private IEnumerator Flight()
        {
            if (repaired == null && burnt != null) repaired = ShipModels.Find(burnt.parent);
            Vector3 shipAt = ship != null ? ship.position : transform.position;
            Vector3 front = ship != null ? Flat(ship.forward) : Vector3.forward, side = Vector3.Cross(Vector3.up, front);
            Bounds hull = ShipBounds();
            Transform flyer = null;
            Vector3 cockpit = hull.center + front * hull.extents.magnitude * 0.42f + Vector3.up * hull.extents.y * 0.35f;
            // In the Blender ship: on the cockpit floor in front of the seat, seen from the dashcam (as in the opening).
            Transform eye = ShipModels.Socket(repaired, "Pilot Eye"), dashcam = ShipModels.Socket(repaired, "Dashcam");
            if (eye != null) cockpit = eye.position - repaired.up * 1.44f + repaired.forward * 0.4f;
            Vector3 CockpitCam() => dashcam != null ? dashcam.position : p0().Player.transform.position + p0().Player.transform.forward * 2.6f + Vector3.up * 1.4f;
            Vector3 CockpitLook() => p0().Player.transform.position + Vector3.up * (dashcam != null ? 1.35f : 1.2f);
            Vector3 space = shipAt + Vector3.up * 2600f;
            Transform casino = null;
            GameObject flask = null;
            Vector3 Flyer() => flyer != null ? flyer.position : shipAt;

            Cutscene flight = Cutscene.Make("Ending: the flight")
                .Shot(() => shipAt + side * 16f + front * 6f + Vector3.up * 4f, () => hull.center, 50f)
                .Move(() => p0().Player.transform, () => shipAt + side * 3.5f + front * 2f, 2.2f)
                .FadeOut(0.5f)
                .Add(p =>
                {
                    // A flying copy of the ship (the real one is static scenery); the real one hides.
                    if (ship != null)
                    {
                        flyer = CutsceneActor.Puppet(p, ship.gameObject, ship.position, ship.rotation, "Ship (flight)").transform;
                        flyer.position = ship.position;
                        foreach (ParticleSystem ps in flyer.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
                        foreach (Renderer r in ship.GetComponentsInChildren<Renderer>()) r.enabled = false;
                        flyerThrusters = ShipThrusters.Attach(ShipModels.Find(flyer));
                    }
                    // Into the cockpit.
                    CutsceneActor.PlacePlayer(p, cockpit, cockpit + front * 3f);
                    p.Player.transform.position = cockpit;
                    return null;
                })
                .Inside(CockpitCam, CockpitLook, dashcam != null ? 62f : 50f)
                .FadeIn(0.5f)
                .Say("Mechanic", "Right then. One for the road.", 2.2f)
                .Run(p => Swigs(p, f => flask = f))
                .Say("Mechanic", "Ahh. Okay. Two for the road. Let's go home.", 2.6f)
                // Looking at her middle: her root is under the ground, and the camera's wall check from there hit the hull
                // and pulled the camera in against it.
                .Shot(() => shipAt + side * 40f - front * 10f + Vector3.up * 6f, () => Flyer() + (flyer != null ? flyer.up : Vector3.up) * 3f, 50f, showPlayer: false)
                .Run(p => TakeOff(p, flyer, front))
                .FadeOut(0.6f)
                .Add(p =>
                {
                    // Space: a starfield, the planet below, and the ship flying on.
                    if (flask != null) Destroy(flask);
                    RenderSettings.fog = false;
                    FindSky();
                    p.Own(EndingProps.Stars(space, 900f, 1500).gameObject);
                    p.Own(EndingProps.Planet(space + Vector3.down * 1300f + front * 300f, 1150f, new Color(0.16f, 0.42f, 0.62f), new Color(0.55f, 0.47f, 0.3f)).gameObject);
                    if (flyer != null)
                    {
                        flyer.SetPositionAndRotation(space, Quaternion.LookRotation(front));
                    }
                    if (p.Drone != null && p.Drone.Camera != null)
                    {
                        p.Drone.Camera.clearFlags = CameraClearFlags.SolidColor;
                        p.Drone.Camera.backgroundColor = Color.black;
                        p.Drone.Camera.farClipPlane = Mathf.Max(p.Drone.Camera.farClipPlane, 4000f);
                    }
                    return null;
                })
                .Shot(() => Flyer() - front * 28f + side * 10f + Vector3.up * 8f, () => Flyer() + front * 10f, 55f, showPlayer: false)
                .Together(p => Cruise(p, () => flyer, front, 25f))
                .FadeIn(1f)
                .Say("Mechanic", "Space. Sweet, empty, capybara-free space.")
                .Run(p => NavScreen(p))
                .Say("Mechanic", "Course set: the Lucky Comet. Let's see if my luck's better than my landings.")
                .FadeOut(0.6f)
                .Add(p =>
                {
                    casino = EndingProps.Load("SpaceCasino");
                    if (casino != null)
                    {
                        p.Own(casino.gameObject);
                        casino.position = space + front * 900f + Vector3.up * 40f;
                        casino.rotation = Quaternion.Euler(18f, 0f, 8f);
                    }
                    if (flyer != null) flyer.position = space + front * 600f;
                    return null;
                })
                .Shot(() => Flyer() - front * 30f + Vector3.up * 14f + side * 20f, () => casino != null ? casino.position : Flyer() + front * 200f, 55f, showPlayer: false)
                .FadeIn(0.8f)
                .Run(p => Orbit(p, flyer, () => casino != null ? casino.position : space + front * 900f))
                .Do(() => Current = Stage.Credits)
                .Card("[insert credits]", "", 4f)
                .Add(p => { p.KeepBlackAtEnd(); return null; });
            bool done = false;
            flight.Play(() => done = true);
            yield return new WaitUntil(() => done);
            // Stay on the card (credits to come). Any key goes back to the title screen.
            ScreenFade.Instance.Set(1f);
            ScreenFade.Instance.SetCaption("[insert credits]", "Thanks for playing  -  press any key");
            yield return new WaitForSecondsRealtime(1.5f);
            while (UnityEngine.InputSystem.Keyboard.current == null || !UnityEngine.InputSystem.Keyboard.current.anyKey.wasPressedThisFrame) yield return null;
            ScreenFade.Instance.SetCaption("");
            if (Application.CanStreamedLevelBeLoaded("MainMenu")) UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        private IEnumerator Swigs(CutscenePlayer p, System.Action<GameObject> made)
        {
            DroneCam drone = p.Drone;
            GameObject flask = null;
            if (drone != null && drone.FigureArm != null)
            {
                flask = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(flask.GetComponent<Collider>());
                flask.name = "Scotch";
                flask.transform.SetParent(drone.FigureArm, false);
                flask.transform.localPosition = new Vector3(0f, -0.55f, 0.08f);
                flask.transform.localScale = new Vector3(0.09f, 0.12f, 0.09f);
                flask.GetComponent<Renderer>().sharedMaterial = SignalLost.Mudlands.MudArt.Paint(new Color(0.62f, 0.38f, 0.12f), 0.6f);
            }
            made?.Invoke(flask);
            Sfx.Play("flask_uncork", 0.8f);
            for (int i = 0; i < 3 && !p.Skipping; i++)
            {
                for (float t = 0f; t < 0.5f && !p.Skipping; t += Time.deltaTime) { if (drone != null) drone.FigureArmRaise = Mathf.Lerp(0f, 150f, t / 0.5f); yield return null; }
                Sfx.Play("flask_glug", 0.9f, 1f - i * 0.05f);
                yield return p.WaitStep(0.7f);
                for (float t = 0f; t < 0.4f && !p.Skipping; t += Time.deltaTime) { if (drone != null) drone.FigureArmRaise = Mathf.Lerp(150f, 20f, t / 0.4f); yield return null; }
                yield return p.WaitStep(0.35f);
            }
            if (drone != null) drone.FigureArmRaise = 0f;
            Sfx.Play("flask_ahh", 0.9f);
            yield return p.WaitStep(0.6f);
            Sfx.Play("flask_burp", 0.8f);
        }

        private IEnumerator TakeOff(CutscenePlayer p, Transform flyer, Vector3 front)
        {
            if (flyer == null) yield break;
            Vector3 from = flyer.position;
            Quaternion rest = flyer.rotation;
            Sfx.PlayAt("rev", from, 1f, 0.6f, 300f);
            for (float t = 0f; t < 3.2f && !p.Skipping; t += Time.deltaTime)
            {
                float k = t / 3.2f;
                flyer.position = from + Vector3.up * (16f * k * k) + Random.insideUnitSphere * 0.05f * (1f - k);
                CameraShake.Add(Time.deltaTime * 0.6f);
                // Up on the belly's lift ports, the mains just ticking over (blue: the laser's cyan, not fire).
                if (flyerThrusters != null) { flyerThrusters.Lift = Mathf.Clamp01(k * 4f); flyerThrusters.Main = 0.15f; }
                else ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, flyer.position - front * 6f + Vector3.down * 1f, -front + Vector3.down, 3, 1f, 8f, 20f);
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, from + Random.insideUnitSphere * 6f, Vector3.up, 2, 1.5f, 3f, 80f);
                yield return null;
            }
            Sfx.PlayAt("laser_slam", flyer.position, 1f, 0.5f, 400f);
            Vector3 lift = flyer.position;
            for (float t = 0f; t < 3.4f && !p.Skipping; t += Time.deltaTime)
            {
                float k = t / 3.4f;
                flyer.rotation = rest * Quaternion.Euler(-35f * Mathf.SmoothStep(0f, 1f, k * 2f), 0f, 0f);
                flyer.position = lift + (flyer.forward) * (220f * k * k) + Vector3.up * 60f * k;
                if (flyerThrusters != null) { flyerThrusters.Lift = 1f - k; flyerThrusters.Main = 1f; }
                else ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, flyer.position - flyer.forward * 6f, -flyer.forward, 4, 1.4f, 14f, 15f);
                yield return null;
            }
        }

        private IEnumerator Cruise(CutscenePlayer p, System.Func<Transform> flyer, Vector3 front, float speed)
        {
            while (true)
            {
                Transform f = flyer();
                if (f != null)
                {
                    f.position += front * speed * Time.deltaTime;
                    f.rotation = Quaternion.Slerp(f.rotation, Quaternion.LookRotation(front), 1f - Mathf.Exp(-1.5f * Time.deltaTime));
                    if (flyerThrusters != null) { flyerThrusters.Main = 0.7f; flyerThrusters.Lift = 0f; }
                    else if (Random.value < 0.6f) ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, f.position - f.forward * 6f, -f.forward, 2, 0.8f, 10f, 10f);
                }
                yield return null;
            }
        }

        private IEnumerator NavScreen(CutscenePlayer p)
        {
            Canvas canvas = UiTheme.CreateCanvas("Nav Computer", 49);
            p.Own(canvas.gameObject);
            var root = (RectTransform)canvas.transform;
            RectTransform panel = UiTheme.Place(UiTheme.Rect("Panel", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1100f, 560f));
            UiTheme.Stretch(UiTheme.Panel("Back", panel, new Color(0.02f, 0.06f, 0.1f, 0.92f), new Color(0.3f, 0.9f, 1f, 0.9f), 1f).rectTransform);
            TMPro.TextMeshProUGUI title = UiTheme.Label("Title", panel, 34f, new Color(0.4f, 0.95f, 1f), TMPro.TextAlignmentOptions.Left, TMPro.FontStyles.Bold);
            title.text = "NAV COMPUTER  //  PLOT COURSE";
            UiTheme.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(1000f, 44f));
            TMPro.TextMeshProUGUI status = UiTheme.Label("Status", panel, 26f, UiTheme.Text, TMPro.TextAlignmentOptions.Left);
            UiTheme.Place(status.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 24f), new Vector2(1040f, 80f));
            Vector2 a = new Vector2(-380f, -40f), b = new Vector2(380f, 60f);
            Image Dot(string name, Vector2 at, Color c, float size)
            {
                Image dot = UiTheme.Circle(name, panel, c, true);
                UiTheme.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
                return dot;
            }
            Dot("Here", a, new Color(0.4f, 0.95f, 1f), 34f);
            Dot("Casino", b, new Color(1f, 0.3f, 0.7f), 46f);
            TMPro.TextMeshProUGUI here = UiTheme.Label("Here Label", panel, 22f, UiTheme.Muted, TMPro.TextAlignmentOptions.Center);
            here.text = "YOU ARE HERE";
            UiTheme.Place(here.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), a + new Vector2(0f, -40f), new Vector2(300f, 30f));
            TMPro.TextMeshProUGUI there = UiTheme.Label("Casino Label", panel, 24f, new Color(1f, 0.5f, 0.8f), TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            there.text = "THE LUCKY COMET\n<size=18>space casino  -  open all cycles</size>";
            UiTheme.Place(there.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), b + new Vector2(0f, 62f), new Vector2(420f, 60f));
            var dots = new List<Image>();
            for (int i = 1; i < 24; i++) { Image d = Dot("Route " + i, Vector2.Lerp(a, b, i / 24f) + Vector2.up * Mathf.Sin(i / 24f * Mathf.PI) * 70f, new Color(1f, 0.85f, 0.4f), 10f); d.enabled = false; dots.Add(d); }
            Sfx.Play("scanner_raise", 0.8f);
            status.text = "Plotting course...";
            for (int i = 0; i < dots.Count; i++)
            {
                dots[i].enabled = true;
                if (i % 4 == 0) Sfx.Play("scanner_ping", 0.4f, 1f + i * 0.02f);
                yield return p.WaitStep(0.09f);
            }
            foreach (Image d in dots) d.enabled = true;
            Sfx.Play("quest_chime", 0.8f);
            status.text = "<color=#7CF29C>ROUTE LOCKED.</color>  Destination: THE LUCKY COMET (space casino).  ETA: 3 jumps.\nOn arrival: drinks, cards, and absolutely no capybaras.";
            yield return p.WaitStep(3.2f);
            Destroy(canvas.gameObject);
        }

        private IEnumerator Orbit(CutscenePlayer p, Transform flyer, System.Func<Vector3> centre)
        {
            if (flyer == null) { yield return p.WaitStep(3f); yield break; }
            if (flyerThrusters != null) flyerThrusters.Main = 0.55f;
            Vector3 c = centre();
            Vector3 from = flyer.position;
            float radius = 140f;
            Vector3 start = c + (from - c).normalized * radius;
            for (float t = 0f; t < 2.5f && !p.Skipping; t += Time.deltaTime)
            {
                Vector3 to = Vector3.Lerp(from, start, Mathf.SmoothStep(0f, 1f, t / 2.5f));
                Vector3 dir = to - flyer.position;
                if (dir.sqrMagnitude > 0.0001f) flyer.rotation = Quaternion.Slerp(flyer.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-4f * Time.deltaTime));
                flyer.position = to;
                yield return null;
            }
            float angle = Mathf.Atan2(start.z - c.z, start.x - c.x);
            for (float t = 0f; t < 5f && !p.Skipping; t += Time.deltaTime)
            {
                angle += Time.deltaTime * 0.35f;
                Vector3 to = c + new Vector3(Mathf.Cos(angle), 0.05f, Mathf.Sin(angle)) * radius;
                Vector3 dir = to - flyer.position;
                if (dir.sqrMagnitude > 0.0001f) flyer.rotation = Quaternion.Slerp(flyer.rotation, Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, 18f), 1f - Mathf.Exp(-4f * Time.deltaTime));
                flyer.position = to;
                yield return null;
            }
        }
    }

    /// <summary>A one-off "press E" target for the ending's play stretches (thank the crew, board the ship).</summary>
    public sealed class EndingInteraction : MonoBehaviour, IInteractable
    {
        private string prompt;
        private System.Action use;

        public void Setup(string label, System.Action action)
        {
            prompt = label;
            use = action;
        }

        public string Prompt => prompt;
        public bool CanInteract(PlayerInteractor player) => use != null && !CutscenePlayer.Playing;

        public bool Interact(PlayerInteractor player)
        {
            if (use == null || CutscenePlayer.Playing) return false;
            System.Action action = use;
            use = null;
            action();
            return true;
        }
    }
}
