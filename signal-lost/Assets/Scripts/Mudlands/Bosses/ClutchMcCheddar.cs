using System;
using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Enemies;
using SignalLost.Enemies.Desert;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// The Mudlands' stage boss (Christian's design, docs/mudlands.md): Clutch McCheddar, president of the Swamp Rats
    /// MC, an alien swamp rat (12-05 b3, a creature: moss-green fur, a bone ridge down his back, big clawed paws and hind
    /// feet, antennae with glowing bulbs, big ears, a long tail with a bony tip) in his red bandana and aviators, on a long
    /// makeshift hovercycle (<see cref="Hoverbikes.Clutch"/>:
    /// a swamp-log keel, bone prongs, leaf fins, purple hull plate) whose rear lift ring is the ship's landing gear.
    /// <list type="bullet">
    /// <item><b>Entrance:</b> the true Akira slide: he blasts past a camera low on the road, throws the chopper sideways
    /// and slides <i>away</i> from it in slow motion, bike laid over toward the lens, left boot braking in a fan of
    /// sparks, three smoke trails and the tail light streaking; then the look over the aviators, the gang and his name.</item>
    /// <item><b>Phase 1, Easy Rider:</b> ride-by ram (feet down, burnout and headlight flash, then a charge), donuts (inside boot
    /// planted, chain twirling, flinging mud), mud rooster (waves bye-bye over his shoulder, then a cone of mud: mud in
    /// your eyes), gang call (a two-finger whistle: biker mice).</item>
    /// <item><b>Phase 2, Chain Gang (65%):</b> he wraps his chain round his fist; adds a ramp jump (a no-footer in the air onto a
    /// marked shadow) and a chain whip; bigger gangs; quicker rams.</item>
    /// <item><b>Phase 3, Nitro (30%):</b> he slaps the nitro button: purple exhaust and underglow, double rams, donuts leave a
    /// ring of fire.</item>
    /// <item><b>Wipe-outs:</b> a ram into the gas pumps or the ramp's side, a full-charge bolt during a ram, or the car:
    /// the bike slides out from under him, he tumbles, sits dazed, dusts himself off and gets back on (3 s at 1.5x
    /// damage).</item>
    /// <item><b>The getaway:</b> at 15% he stops taking damage and pulls a wheelie up the Gator Causeway. Drunk Driving
    /// is free for the chase; ram him before the jump ramp short of the County Line and he goes over the handlebars.
    /// If he reaches it he lines up, hits the nitro and jumps out of bounds (slow motion off the lip, a whip and a
    /// wave at the top, gone over the ridge's treeline with a twinkle), heals back to 30% and roars back
    /// into the lot.</item>
    /// </list>
    /// 1100 HP. Drops the Landing Gear (the stage's main part) and Clutch's Aviators (a camp trophy).
    /// </summary>
    public sealed class ClutchMcCheddar : MudBoss
    {
        /// <summary>The island's main boss: the knuckles' boss combo takes 8% of its health, not a mini-boss's 12%.</summary>
        public override bool IsStageBoss => true;

        private enum State { Circle, Line, Ram, Donuts, Rooster, Gang, ToRamp, Jump, Whip, WipeOut, Rally, Nitro, Getaway, Escaped, Returning, Caught }
        private enum Gesture { None, Point, Beckon, Wave, FistPump, Whistle, Toss }

        public const string TrophyId = "clutch_aviators";
        private const float EscapeAt = 0.15f, PhaseThree = 0.30f, WipeOutTime = 3f;

        [Header("Clutch")]
        [SerializeField] private GameObject gangPrefab;
        [Tooltip("Where his gang rides out from (the roadhouse doors).")]
        [SerializeField] private Transform[] gangDoors = Array.Empty<Transform>();
        [Tooltip("The dirt jump ramp's lip (its forward is the jump direction).")]
        [SerializeField] private Transform ramp;
        [Tooltip("The getaway road, from the lot out to the county line (where his escape ramp goes).")]
        [SerializeField] private Transform[] escapeRoute = Array.Empty<Transform>();
        [Tooltip("Solid things a ram can wipe out on (the gas pumps).")]
        [SerializeField] private Transform[] wipeOutProps = Array.Empty<Transform>();

        // An alien mouse: moss-green fur, pale lime cheeks, magenta skin (ears, nose, tail, fingers), mint glowing bits.
        // Swamp palette (11-19): moss-green fur, muted mauve skin, mud-slate denim, oxblood bandana and shirt, so he sits
        // in the Mudlands the way the desert bosses sit in the sand; the mint glows are the accents.
        private static readonly Color Fur = new Color(0.38f, 0.5f, 0.42f), FurLight = new Color(0.6f, 0.7f, 0.58f),
            FurDark = new Color(0.22f, 0.32f, 0.27f), Pink = new Color(0.66f, 0.42f, 0.58f), PinkDark = new Color(0.46f, 0.26f, 0.44f),
            Glow = new Color(0.55f, 1f, 0.78f),
            Leather = Hoverbikes.Clutch.Leather, LeatherHi = Hoverbikes.Clutch.LeatherHi, Denim = new Color(0.26f, 0.3f, 0.36f),
            Boot = new Color(0.3f, 0.19f, 0.11f), Sole = new Color(0.08f, 0.07f, 0.07f),
            Shirt = new Color(0.58f, 0.2f, 0.16f), Bandana = new Color(0.62f, 0.2f, 0.15f), Gold = new Color(0.75f, 0.6f, 0.3f),
            Cheese = Hoverbikes.Clutch.Cheese, CheeseHole = Hoverbikes.Clutch.CheeseHole, Chrome = Hoverbikes.Clutch.Chrome,
            Nitro = new Color(0.7f, 0.35f, 1f), Lamp = Hoverbikes.Clutch.Lamp, TailRed = Hoverbikes.Clutch.TailRed, Line = new Color(1f, 0.85f, 0.4f);

        // ---------- The hovercycle (its own frame: +Z forward, ground at y = 0; Hoverbikes.Clutch builds it) ----------
        private static readonly Vector3 RearAxle = Hoverbikes.Clutch.RearAxle, FrontAxle = Hoverbikes.Clutch.FrontAxle,
            SteerHead = Hoverbikes.Clutch.SteerHead, Seat = Hoverbikes.Clutch.Seat, HipOnSeat = new Vector3(0f, 0.99f, -0.22f), PegAt = Hoverbikes.Clutch.PegAt,
            PipeEndLow = Hoverbikes.Clutch.PipeEndLow, PipeEndHigh = Hoverbikes.Clutch.PipeEndHigh, TailLightAt = Hoverbikes.Clutch.TailLightAt;
        private static readonly Vector3 GlassesUp = new Vector3(0f, 0.25f, 0.3f), GlassesDown = new Vector3(0f, 0.19f, 0.37f);
        // The lift fans' idle spin (degrees a second) and how much faster they spin per m/s of speed or throttle.
        private const float FanIdle = 540f, FanPerSpeed = 45f;
        private static Vector3 ForkAxis => Hoverbikes.Clutch.ForkAxis;

        // ---------- The rider (his own frame: +Z forward, feet at y = 0) ----------
        // 12-06 rat pass: longer arms (0.46 + 0.48, were 0.42 + 0.42) and a heels-up rat foot (ankle 0.16 up, was 0.1).
        private const float UpperArm = 0.46f, Forearm = 0.48f, Thigh = 0.44f, Shin = 0.43f, Ankle = 0.16f, StandHeight = 0.93f;
        // 12-05 b3: the neck up and forward (was (0, 0.6, 0.03)), so his head turns clear of his heavy shoulders.
        private static readonly Vector3 SpineAt = new Vector3(0f, 0.1f, -0.02f), NeckAt = new Vector3(0f, 0.64f, 0.06f),
            ShoulderAt = new Vector3(0.27f, 0.5f, 0f), HipJointAt = new Vector3(0.14f, -0.02f, 0.02f);
        private static readonly Quaternion BoneFix = Quaternion.Euler(-90f, 0f, 0f);

        private State state = State.Circle;
        private float stateTime, orbit, nextAttack, nextGang, escapeTimer, nextDrop, nextTick, nextGesture;
        private int ramsLeft, getawayStop;
        private Vector3 ramDirection, jumpFrom, jumpTo, savedHome, spinCentre;
        private bool ramHit, escaped, awayFromLot, chaseRunning, taunted, nitroDone, titleShown, slowMo;
        private GroundRing ring;
        private readonly List<GameObject> gang = new List<GameObject>();
        private SfxLoop engine;
        private CombatZone gangZone;
        private FireEffect flameL, flameR;
        private bool flamesNitro;

        // The rig.
        private Transform bike, frontEnd, frontSpin, rearSpin, rearFan, gripL, gripR, headlightPivot, chainHeld, chainSpin;
        private Transform body, spine, head, armL, armR, elbowL, elbowR, handL, handR, legL, legR, kneeL, kneeR, footL, footR;
        private Transform glasses, toothpick, nitroCap;
        private Light headlight, tailLight, underglow;
        private TrailRenderer tailTrail;
        private readonly List<Jiggle> jiggles = new List<Jiggle>();

        // The bike's pose (in his Visual's space): lean (+ = top to his right), pitch (+ = front up, about the rear
        // lift ring), yaw and an offset (wipe-outs), and the steering. frontRoll and rearRoll are the lift fans' angles.
        private float bikeLean, bikePitch, bikeYaw, bikeLift, steer, frontRoll, rearRoll, bikeShake;
        private Vector3 bikeOffset;
        private bool bikeDetached;

        // Posing.
        private Pose pose;
        private bool posed;
        private float lastDt, lookWeight = 1f, lookYawLimit = 60f, speedNow, yawRate, lastYaw, gestureStart, gestureUntil;
        private Vector3 lastPosition;
        private Vector2 lookAngles;
        private Gesture gesture;
        private Vector3 flightFrom, flightTo;
        private float flightTime = -1f;

        public override string Subtitle => "President, Swamp Rats MC";
        public override float PhaseThreeAt => PhaseThree;
        public override int DisplayPhase => Stage;
        // Phase names on the boss bar (12-04, like the desert bosses).
        public override string PhaseTitle => DisplayPhase >= 3 ? "Nitro" : DisplayPhase == 2 ? "Chain Gang" : "Easy Rider";
        public override bool ShowsOwnTitle => true;
        private int Stage => Health.Normalized <= PhaseThree ? 3 : Phase;
        public bool Escaping => state == State.Getaway;

        public void Configure(GameObject gangPrefabAsset, Transform[] doors, Transform rampLip, Transform[] route, Transform[] pumps)
        {
            gangPrefab = gangPrefabAsset;
            gangDoors = doors;
            ramp = rampLip;
            escapeRoute = route;
            wipeOutProps = pumps;
        }

        protected override void Awake()
        {
            base.Awake();
            corpseTime = Mathf.Max(corpseTime, 6f); // face down in the mud, one hand up, then still
        }

        // =====================================================================================================
        // Model
        // =====================================================================================================

        /// <summary>The whole boss is this much bigger (12-05 b3, Silt's way: model, bike, hitbox by the root's scale; his
        /// ram and whip reach, the crash checks and the intro camera times this).</summary>
        private const float Size = 1.4f;

        protected override void BuildModel(Transform visual)
        {
            transform.localScale = Vector3.one * Size; // 12-05 b3: the whole boss 1.4x, bike and all, like Silt
            BuildBike(visual);
            body = MudArt.Pivot(visual, "Rider", HipOnSeat);
            MudArt.Part(body, "Hips", Vector3.zero, Quaternion.identity, "clutch2_hips", HipsMesh);
            spine = MudArt.Pivot(body, "Spine", SpineAt);
            MudArt.Part(spine, "Jacket", Vector3.zero, Quaternion.identity, "clutch2_torso", TorsoMesh);
            head = MudArt.Pivot(spine, "Head", NeckAt);
            BuildHead();
            armL = BuildArm(-1f, out elbowL, out handL);
            armR = BuildArm(1f, out elbowR, out handR);
            legL = BuildLeg(-1f, out kneeL, out footL);
            legR = BuildLeg(1f, out kneeR, out footR);
            BuildTail();

            // The chain he whips with, in his right fist (hidden until he draws it).
            chainHeld = MudArt.Pivot(handR, "Chain", new Vector3(0f, -0.12f, 0.03f));
            chainSpin = MudArt.Part(chainHeld, "Links", Vector3.zero, Quaternion.identity, "clutch2_chain", k => ChainMesh(k, 9, 0.14f));
            chainHeld.gameObject.SetActive(false);
        }

        // ---------- The chopper ----------

        private void BuildBike(Transform visual)
        {
            bike = MudArt.Pivot(visual, "Hovercycle", Vector3.zero);
            MudArt.Part(bike, "Body", Vector3.zero, Quaternion.identity, "clutch3_body", Hoverbikes.Clutch.Body);
            MudArt.Part(bike, "Tank", Vector3.zero, Quaternion.identity, "clutch3_tank", Hoverbikes.Clutch.Tank);
            MudArt.Part(bike, "Back End", Vector3.zero, Quaternion.identity, "clutch3_back", Hoverbikes.Clutch.BackEnd);
            nitroCap = MudArt.Part(bike, "Nitro Cap", new Vector3(0f, 1.17f, 0.12f), Quaternion.identity, "clutch2_nitro_cap", k =>
            {
                k.Box(new Vector3(0f, 0.025f, 0.05f), new Vector3(0.1f, 0.012f, 0.1f), MudPalette.Metal);
                k.Box(new Vector3(0f, 0.012f, 0.1f), new Vector3(0.1f, 0.02f, 0.012f), MudPalette.Metal);
            });

            // The landing gear: the fat aircraft tyre laid flat under the tail as the rear lift ring, round a fan of
            // leaf blades on its glowing hub, hanging from its oleo struts (the stage's main part).
            rearSpin = MudArt.Pivot(bike, "Landing Gear", Hoverbikes.Clutch.RearPod);
            MudArt.Part(rearSpin, "Ring", Vector3.zero, Quaternion.identity, "clutch3_landing_gear", Hoverbikes.Clutch.LandingGear);
            rearFan = MudArt.Part(rearSpin, "Fan", Vector3.zero, Quaternion.identity, "clutch3_rear_fan", Hoverbikes.Clutch.RearFan);
            ShipPart = rearSpin;

            frontEnd = MudArt.Pivot(bike, "Front End", SteerHead);
            MudArt.Part(frontEnd, "Steering", Vector3.zero, Quaternion.identity, "clutch3_front", Hoverbikes.Clutch.FrontEnd);
            frontSpin = MudArt.Part(frontEnd, "Front Fan", Hoverbikes.Clutch.FrontPod - SteerHead, Quaternion.identity, "clutch3_front_fan", Hoverbikes.Clutch.FrontFan);
            gripL = MudArt.Pivot(frontEnd, "Grip L", new Vector3(-0.5f, 0.59f, -0.41f));
            gripR = MudArt.Pivot(frontEnd, "Grip R", new Vector3(0.5f, 0.59f, -0.41f));
            headlightPivot = MudArt.Pivot(frontEnd, "Headlight", new Vector3(0f, -0.1f, 0.2f));
            headlight = new GameObject("Beam").AddComponent<Light>();
            headlight.transform.SetParent(headlightPivot, false);
            headlight.transform.localPosition = new Vector3(0f, 0f, 0.2f);
            headlight.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            headlight.type = LightType.Spot;
            headlight.spotAngle = 55f;
            headlight.range = 24f;
            headlight.intensity = 3f;
            headlight.color = Lamp;
            headlight.shadows = LightShadows.None;

            tailLight = new GameObject("Tail Light").AddComponent<Light>();
            tailLight.transform.SetParent(bike, false);
            tailLight.transform.localPosition = TailLightAt + new Vector3(0f, 0f, -0.15f);
            tailLight.type = LightType.Point;
            tailLight.range = 2.5f;
            tailLight.intensity = 1.2f;
            tailLight.color = TailRed;
            tailLight.shadows = LightShadows.None;
            tailTrail = TailStreak(bike, TailLightAt + new Vector3(0f, 0f, -0.06f));

            underglow = new GameObject("Underglow").AddComponent<Light>();
            underglow.transform.SetParent(bike, false);
            underglow.transform.localPosition = new Vector3(0f, 0.25f, 0.1f);
            underglow.type = LightType.Point;
            underglow.range = 4.5f;
            underglow.intensity = 0f;
            underglow.color = Hoverbikes.Lift; // the lift glow under him (purple on nitro)
            underglow.shadows = LightShadows.None;
        }

        // The tail light's red streak (the Akira shot's light trail), drawn only while he's really moving.
        private static TrailRenderer TailStreak(Transform parent, Vector3 at)
        {
            var holder = new GameObject("Tail Streak");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = at;
            var trail = holder.AddComponent<TrailRenderer>();
            trail.sharedMaterial = EffectMaterials.Additive(EffectMaterials.Look.Glow);
            trail.time = 0.3f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f));
            trail.widthMultiplier = 0.06f;
            trail.minVertexDistance = 0.08f;
            trail.numCapVertices = 2;
            trail.alignment = LineAlignment.View;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(TailRed, 0f), new GradientColorKey(new Color(1f, 0.3f, 0.2f), 1f) },
                new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0.25f, 0.5f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
            return trail;
        }

        // ---------- The rider ----------

        private static void HipsMesh(MeshKit k)
        {
            k.Loft(new[] { new Vector3(0f, -0.15f, 0f), new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.15f, 0f) },
                new[] { new Vector2(0.4f, 0.36f), new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f) }, Vector3.forward, 8, Denim, 2.2f);
            k.Prism(new Vector3(0f, 0.07f, 0f), Quaternion.identity, 0.26f, 0.25f, 0.07f, 6, Leather); // belt
            // The buckle: a gold cheese wedge with holes.
            Wedge(k, new Vector3(0f, 0.1f, 0.225f), Quaternion.identity, 0.09f, 0.03f);
        }


        private static void TorsoMesh(MeshKit k)
        {
            // A black leather biker jacket over a red shirt: one lofted barrel chest, the shirt showing down the front.
            k.Loft(new[] { new Vector3(0f, -0.04f, 0.02f), new Vector3(0f, 0.15f, 0.02f), new Vector3(0f, 0.35f, 0f), new Vector3(0f, 0.52f, -0.01f), new Vector3(0f, 0.64f, -0.02f) },
                new[] { new Vector2(0.5f, 0.42f), new Vector2(0.56f, 0.46f), new Vector2(0.62f, 0.48f), new Vector2(0.66f, 0.44f), new Vector2(0.34f, 0.28f) },
                Vector3.forward, 10, (band, at) => band >= 1 && band <= 2 && at.y > 0.55f && Mathf.Abs(at.x) < 0.35f ? Shirt : Leather, 2.2f);
            foreach (float s in new[] { -1f, 1f })
            {
                k.Ball(new Vector3(0.28f * s, 0.52f, 0f), new Vector3(0.14f, 0.09f, 0.15f), Quaternion.identity, LeatherHi, 0); // epaulets
                k.Box(new Vector3(0.13f * s, 0.5f, 0.2f), new Vector3(0.12f, 0.2f, 0.03f), Quaternion.Euler(0f, -22f * s, -24f * s), LeatherHi); // lapels
                k.Cone(new Vector3(0.27f * s, 0.6f, 0f), Quaternion.identity, 0.03f, 0.05f, 4, Chrome); // a shoulder stud
            }
            // The upturned collar round the back of the neck.
            k.Ball(new Vector3(0f, 0.62f, -0.06f), new Vector3(0.21f, 0.09f, 0.15f), Quaternion.Euler(-20f, 0f, 0f), LeatherHi, 0);
            // The diagonal zip.
            k.Plank(new Vector3(-0.13f, 0.08f, 0.235f), new Vector3(-0.15f, 0.45f, 0.2f), 0.02f, 0.012f, Chrome);
            // The club patch on his back: a dark disc with a winged cheese wedge.
            k.Prism(new Vector3(0f, 0.34f, -0.22f), Quaternion.Euler(-90f, 0f, 0f), 0.16f, 0.16f, 0.04f, 6, MudPalette.Black);
            Wedge(k, new Vector3(0f, 0.33f, -0.266f), Quaternion.Euler(0f, 180f, 0f), 0.1f, 0.02f);
        }

        private void BuildHead()
        {
            MudArt.Part(head, "Skull", Vector3.zero, Quaternion.identity, "clutch3_head", HeadMesh);
            glasses = MudArt.Part(head, "Aviators", GlassesUp, Quaternion.Euler(4f, 0f, 0f), "clutch_aviators", AviatorsMesh);
            toothpick = MudArt.Part(head, "Toothpick", new Vector3(0.07f, 0.02f, 0.37f), Quaternion.Euler(10f, 40f, 0f), "clutch2_toothpick",
                k => k.Rod(Vector3.zero, new Vector3(0f, 0.01f, 0.16f), 0.008f, 5, new Color(0.9f, 0.8f, 0.55f)));
            foreach (float s in new[] { -1f, 1f })
            {
                Transform ear = MudArt.Pivot(head, s < 0f ? "Ear L" : "Ear R", new Vector3(0.21f * s, 0.43f, -0.04f), Quaternion.Euler(-8f, 0f, 28f * -s));
                MudArt.Part(ear, "Ear", Vector3.zero, Quaternion.identity, s < 0f ? "clutch3_ear_l" : "clutch3_ear_r", k =>
                {
                    // A big alien ear: fur outside, glowing magenta skin inside.
                    k.Ball(new Vector3(0f, 0.18f, 0f), new Vector3(0.21f, 0.22f, 0.05f), Quaternion.identity, Fur, 1);
                    k.Ball(new Vector3(0f, 0.18f, 0.028f), new Vector3(0.15f, 0.16f, 0.03f), Quaternion.identity, Pink, 0, 0.35f);
                    if (s < 0f) // a gold hoop in the left ear
                        Torus(k, new Vector3(-0.1f, 0.05f, 0.02f), Quaternion.Euler(90f, 0f, 0f), 0.04f, 0.012f, Gold);
                });
                jiggles.Add(new Jiggle(ear, new Vector3(0f, 0.3f, 0f), 60f, 6f, 0.5f));
                // An antenna up through the bandana, curling back, with a glowing bulb (it bobs and sways).
                Transform antenna = MudArt.Pivot(head, s < 0f ? "Antenna L" : "Antenna R", new Vector3(0.09f * s, 0.45f, 0.02f), Quaternion.Euler(-12f, 0f, -14f * s));
                MudArt.Part(antenna, "Stalk", Vector3.zero, Quaternion.identity, s < 0f ? "clutch3_antenna_l" : "clutch3_antenna_r", k =>
                {
                    k.Rod(Vector3.zero, new Vector3(0.02f * s, 0.17f, 0f), 0.022f, 4, FurDark, 0f, 0.017f);
                    k.Rod(new Vector3(0.02f * s, 0.17f, 0f), new Vector3(0.06f * s, 0.3f, -0.09f), 0.017f, 4, FurDark, 0f, 0.013f);
                    k.Ball(new Vector3(0.065f * s, 0.32f, -0.1f), 0.048f, Glow, 0, 2.5f);
                });
                jiggles.Add(new Jiggle(antenna, new Vector3(0.065f * s, 0.32f, -0.1f), 35f, 3.5f, 0.6f));
                // The bandana's knot tails at the back of his head.
                Transform tail = MudArt.Pivot(head, "Bandana Tail", new Vector3(0.07f * s, 0.34f, -0.24f), Quaternion.Euler(30f, 15f * s, 10f * s));
                MudArt.Part(tail, "Cloth", Vector3.zero, Quaternion.identity, "clutch2_bandana_tail", k =>
                    k.Box(new Vector3(0f, -0.1f, 0f), new Vector3(0.08f, 0.22f, 0.025f), Bandana));
                jiggles.Add(new Jiggle(tail, new Vector3(0f, -0.2f, 0f), 25f, 3f, 3f));
            }
            // 12-05 b3: small dark bead eyes set into his face (were white eyeballs with pupils)
            (Transform eyeL, Transform eyeR) = MudArt.BeadEyes(head, new Vector3(0f, 0.25f, 0.205f), 0.1f, new Vector3(0.034f, 0.03f, 0.026f), MudPalette.Black, "clutch4_eye");
            Transform browL = BossFace.Brow(head, "clutch2_brow", new Vector3(-0.1f, 0.345f, 0.25f), -1f, new Vector3(0.14f, 0.04f, 0.05f), FurDark, 6f);
            Transform browR = BossFace.Brow(head, "clutch2_brow", new Vector3(0.1f, 0.345f, 0.25f), 1f, new Vector3(0.14f, 0.04f, 0.05f), FurDark, 6f);
            // Under the snout, angled to be seen from the front: a smirk with two buck teeth.
            Transform mouth = BossFace.Mouth(head, "clutch2_mouth", new Vector3(0.02f, 0.015f, 0.39f), 0.13f, 0.05f, FurDark, true, Quaternion.Euler(-35f, 0f, 0f));
            FaceParts = new BossFace.Rig
            {
                BrowL = browL, BrowR = browR, EyeL = eyeL, EyeR = eyeR, Mouth = mouth, Body = spine,
                BrowTravel = 0.025f, Idle = Mood.Smug, Fight = Mood.Smug,
            };
        }

        private static void HeadMesh(MeshKit k)
        {
            // Lofted like the desert bosses' heads (11-19): a round cranium to a front the eyes sit on, a snout tapering
            // forward to the pink nose, whisker pads across the face, feelers; the red bandana a thin shell over the
            // crown down to the brow, with a knot at the back and white dots.
            k.Loft(new[] { new Vector3(0f, 0.24f, -0.28f), new Vector3(0f, 0.25f, -0.18f), new Vector3(0f, 0.25f, -0.02f), new Vector3(0f, 0.24f, 0.12f), new Vector3(0f, 0.25f, 0.2f) },
                new[] { new Vector2(0.3f, 0.28f), new Vector2(0.5f, 0.46f), new Vector2(0.56f, 0.5f), new Vector2(0.5f, 0.44f), new Vector2(0.34f, 0.3f) },
                Vector3.up, 8, Fur);
            // A brow ridge over the eyes, for the brows to sit on.
            k.Loft(new[] { new Vector3(-0.2f, 0.33f, 0.14f), new Vector3(-0.1f, 0.345f, 0.205f), new Vector3(0f, 0.34f, 0.215f), new Vector3(0.1f, 0.345f, 0.205f), new Vector3(0.2f, 0.33f, 0.14f) },
                new[] { new Vector2(0.06f, 0.05f), new Vector2(0.07f, 0.06f), new Vector2(0.07f, 0.055f), new Vector2(0.07f, 0.06f), new Vector2(0.06f, 0.05f) },
                Vector3.up, 6, Fur, 2.2f);
            k.Loft(new[] { new Vector3(0f, 0.13f, 0.04f), new Vector3(0f, 0.12f, 0.2f), new Vector3(0f, 0.11f, 0.32f), new Vector3(0f, 0.1f, 0.42f), new Vector3(0f, 0.1f, 0.47f) },
                new[] { new Vector2(0.4f, 0.26f), new Vector2(0.32f, 0.2f), new Vector2(0.22f, 0.15f), new Vector2(0.12f, 0.09f), new Vector2(0.06f, 0.05f) },
                Vector3.up, 8, (band, at) => at.y < -0.3f ? FurLight : Fur, 2.2f);
            k.Loft(new[] { new Vector3(-0.25f, 0.12f, 0.06f), new Vector3(-0.13f, 0.11f, 0.17f), new Vector3(0f, 0.1f, 0.2f), new Vector3(0.13f, 0.11f, 0.17f), new Vector3(0.25f, 0.12f, 0.06f) },
                new[] { new Vector2(0.14f, 0.14f), new Vector2(0.2f, 0.17f), new Vector2(0.18f, 0.13f), new Vector2(0.2f, 0.17f), new Vector2(0.14f, 0.14f) },
                Vector3.up, 6, FurLight, 2.2f);
            // A chin under the snout: the mouth sits in the gap between them and opens into them (without it the
            // mouth hung in the air when he talked).
            k.Loft(new[] { new Vector3(0f, 0.04f, 0.04f), new Vector3(0f, 0.03f, 0.2f), new Vector3(0f, 0.008f, 0.32f), new Vector3(0f, -0.002f, 0.378f) },
                new[] { new Vector2(0.32f, 0.16f), new Vector2(0.24f, 0.13f), new Vector2(0.16f, 0.1f), new Vector2(0.08f, 0.065f) },
                Vector3.up, 8, FurLight, 2.2f);
            k.Ball(new Vector3(0f, 0.1f, 0.48f), new Vector3(0.07f, 0.055f, 0.055f), Quaternion.identity, Pink, 0); // nose
            // Feelers instead of whiskers.
            foreach (float s in new[] { -1f, 1f })
                for (int i = 0; i < 2; i++)
                    k.Plank(new Vector3(0.07f * s, 0.08f + i * 0.03f, 0.42f), new Vector3(0.32f * s, 0.06f + i * 0.1f, 0.39f), 0.012f, 0.012f, PinkDark);
            k.Loft(new[] { new Vector3(0f, 0.33f, -0.3f), new Vector3(0f, 0.36f, -0.2f), new Vector3(0f, 0.38f, -0.02f), new Vector3(0f, 0.39f, 0.13f), new Vector3(0f, 0.405f, 0.225f) },
                new[] { new Vector2(0.28f, 0.16f), new Vector2(0.52f, 0.3f), new Vector2(0.58f, 0.3f), new Vector2(0.53f, 0.26f), new Vector2(0.34f, 0.13f) },
                Vector3.up, 8, Bandana);
            k.Ball(new Vector3(0f, 0.35f, -0.31f), new Vector3(0.08f, 0.07f, 0.06f), Quaternion.identity, Bandana, 0); // knot
            foreach (Vector3 dot in BandanaDots) k.Ball(dot, 0.026f, MudPalette.White, 0);
        }

        // On the bandana's surface.
        private static readonly Vector3[] BandanaDots =
        {
            new Vector3(0.154f, 0.501f, -0.133f), new Vector3(-0.154f, 0.501f, -0.133f), new Vector3(0f, 0.526f, 0.012f),
            new Vector3(0.244f, 0.463f, 0.063f), new Vector3(-0.244f, 0.463f, 0.063f), new Vector3(0.093f, 0.494f, 0.158f),
        };

        /// <summary>Gold-rimmed teardrop aviators (also the trophy).</summary>
        public static void AviatorsMesh(MeshKit k)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Quaternion tilt = Quaternion.Euler(0f, 0f, 12f * s);
                k.Ball(new Vector3(0.1f * s, -0.01f, 0f), new Vector3(0.09f, 0.075f, 0.018f), tilt, new Color(0.08f, 0.1f, 0.16f), 1);
                Torus(k, new Vector3(0.1f * s, -0.01f, -0.002f), Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 12f * s, 0f), 0.085f, 0.01f, Gold, 0.82f);
                k.Rod(new Vector3(0.18f * s, 0.02f, -0.01f), new Vector3(0.26f * s, 0.03f, -0.2f), 0.009f, 4, Gold); // temple arm
            }
            k.Rod(new Vector3(-0.03f, 0.045f, 0f), new Vector3(0.03f, 0.045f, 0f), 0.01f, 4, Gold); // bridge
        }

        private Transform BuildArm(float side, out Transform elbow, out Transform hand)
        {
            Transform shoulder = MudArt.Pivot(spine, side < 0f ? "Arm L" : "Arm R", new Vector3(ShoulderAt.x * side, ShoulderAt.y, ShoulderAt.z));
            MudArt.Part(shoulder, "Sleeve", Vector3.zero, Quaternion.identity, "clutch2_upper", k =>
            {
                k.Loft(new[] { new Vector3(0f, 0.1f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, -0.25f, 0f), new Vector3(0f, -UpperArm - 0.03f, 0f) },
                    new[] { new Vector2(0.18f, 0.18f), new Vector2(0.26f, 0.25f), new Vector2(0.22f, 0.21f), new Vector2(0.19f, 0.18f) }, Vector3.forward, 8, Leather, 2.2f);
            });
            elbow = MudArt.Pivot(shoulder, "Elbow", new Vector3(0f, -UpperArm, 0f));
            MudArt.Part(elbow, "Forearm", Vector3.zero, Quaternion.identity, "clutch2_fore", k =>
            {
                k.Loft(new[] { new Vector3(0f, 0.06f, 0f), new Vector3(0f, -0.18f, 0f), new Vector3(0f, -Forearm + 0.06f, 0f) },
                    new[] { new Vector2(0.17f, 0.17f), new Vector2(0.2f, 0.19f), new Vector2(0.18f, 0.17f) }, Vector3.forward, 8, Leather, 2.2f);
                k.Prism(new Vector3(0f, -Forearm + 0.06f, 0f), Quaternion.identity, 0.095f, 0.095f, 0.035f, 12, Chrome); // zip cuff
                k.Ball(new Vector3(0f, -Forearm + 0.02f, 0f), new Vector3(0.07f, 0.05f, 0.07f), Quaternion.identity, Fur, 0); // wrist
            });
            hand = MudArt.Pivot(elbow, "Hand", new Vector3(0f, -Forearm, 0f));
            MudArt.Part(hand, "Glove", Vector3.zero, Quaternion.identity, side < 0f ? "clutch3_hand_l" : "clutch3_hand_r", k => HandMesh(k, side));
            return shoulder;
        }

        // A fist in a fingerless black glove (three furry fingers and a thumb). Fingers curl down the hand's -Y; the palm faces +Z.
        private static void HandMesh(MeshKit k, float side)
        {
            k.Ball(new Vector3(0f, -0.07f, 0f), new Vector3(0.09f, 0.09f, 0.065f), Quaternion.identity, Leather, 0);
            for (int i = 0; i < 3; i++) // three fat alien fingers
                k.Ball(new Vector3((i - 1f) * 0.05f, -0.14f, 0.03f), new Vector3(0.03f, 0.036f, 0.036f), Quaternion.identity, Fur, 0);
            k.Ball(new Vector3(-0.07f * side, -0.08f, 0.045f), new Vector3(0.028f, 0.042f, 0.028f), Quaternion.Euler(0f, 0f, 30f * side), Fur, 0); // thumb
        }

        private Transform BuildLeg(float side, out Transform knee, out Transform foot)
        {
            Transform hip = MudArt.Pivot(body, side < 0f ? "Leg L" : "Leg R", new Vector3(HipJointAt.x * side, HipJointAt.y, HipJointAt.z));
            MudArt.Part(hip, "Thigh", Vector3.zero, Quaternion.identity, "clutch2_thigh", k =>
            {
                k.Loft(new[] { new Vector3(0f, 0.1f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, -0.25f, 0f), new Vector3(0f, -Thigh - 0.03f, 0f) },
                    new[] { new Vector2(0.22f, 0.22f), new Vector2(0.26f, 0.26f), new Vector2(0.23f, 0.22f), new Vector2(0.19f, 0.19f) }, Vector3.forward, 8, Denim, 2.2f);
            });
            knee = MudArt.Pivot(hip, "Knee", new Vector3(0f, -Thigh, 0f));
            MudArt.Part(knee, "Shin", Vector3.zero, Quaternion.identity, "clutch2_shin", k =>
            {
                // The jeans tucked into an engineer boot: a tall shaft with a strap.
                k.Loft(new[] { new Vector3(0f, 0.06f, 0f), new Vector3(0f, -Shin * 0.42f, 0f), new Vector3(0f, -Shin * 0.46f, 0f), new Vector3(0f, -Shin, 0f) },
                    new[] { new Vector2(0.18f, 0.18f), new Vector2(0.2f, 0.2f), new Vector2(0.21f, 0.21f), new Vector2(0.18f, 0.18f) }, Vector3.forward, 8,
                    (band, at) => band == 0 ? Denim : Boot, 2.2f);
                k.Prism(new Vector3(0f, -Shin * 0.5f, 0f), Quaternion.identity, 0.106f, 0.106f, 0.035f, 12, Leather);
            });
            foot = MudArt.Pivot(knee, "Foot", new Vector3(0f, -Shin, 0f));
            MudArt.Part(foot, "Boot", Vector3.zero, Quaternion.identity, "clutch2_boot", BootMesh);
            return hip;
        }

        // A chunky boot, toe along +Z, sole at y = -Ankle.
        private static void BootMesh(MeshKit k)
        {
            k.Ball(new Vector3(0f, -0.04f, 0.08f), new Vector3(0.1f, 0.08f, 0.19f), Quaternion.identity, Boot, 1);
            k.Box(new Vector3(0f, -Ankle + 0.015f, 0.07f), new Vector3(0.19f, 0.03f, 0.36f), Sole);
            k.Box(new Vector3(0f, -Ankle + 0.035f, -0.07f), new Vector3(0.16f, 0.04f, 0.09f), Sole); // heel
        }

        private void BuildTail()
        {
            Transform parent = body;
            Vector3 at = new Vector3(0f, -0.02f, -0.2f);
            float radius = 0.045f;
            for (int i = 0; i < 4; i++)
            {
                Transform segment = MudArt.Pivot(parent, "Tail " + (i + 1), at, i == 0 ? Quaternion.Euler(10f, 0f, 0f) : Quaternion.Euler(-10f, 0f, 0f));
                float r0 = radius, r1 = radius * 0.78f;
                bool last = i == 3;
                MudArt.Part(segment, "Piece", Vector3.zero, Quaternion.identity, "clutch3_tail_" + i, k =>
                {
                    k.Rod(Vector3.zero, new Vector3(0f, 0f, -0.27f), r0, 4, Pink, 0f, r1);
                    if (last) k.Ball(new Vector3(0f, 0f, -0.32f), new Vector3(0.07f, 0.025f, 0.08f), Quaternion.identity, Glow, 0, 2f); // a glowing spade on the tip
                });
                jiggles.Add(new Jiggle(segment, new Vector3(0f, 0f, -0.27f), 45f - i * 6f, 4f, 0.4f));
                parent = segment;
                at = new Vector3(0f, 0f, -0.27f);
                radius = r1;
            }
        }

        // ---------- Mesh helpers ----------

        // A quad wound to face a direction.
        private static void Side(MeshKit k, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color color)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) k.Quad(a, b, c, d, color);
            else k.Quad(d, c, b, a, color);
        }

        // A ring (tyre, rim, hoop) round local +Y of the rotation.
        private static void Torus(MeshKit k, Vector3 centre, Quaternion rotation, float radius, float tube, Color color, float glow = 0f) =>
            Hoverbikes.Torus(k, centre, rotation, radius, tube, color, glow);

        // A gold cheese wedge with holes, facing +Z (belt buckle, back patch).
        private static void Wedge(MeshKit k, Vector3 at, Quaternion rotation, float size, float depth) =>
            Hoverbikes.CheeseWedge(k, at, rotation, size, depth, Cheese, CheeseHole);

        // Chain links along -Y from the hand, alternating flat and edge-on.
        private static void ChainMesh(MeshKit k, int links, float spacing)
        {
            for (int i = 0; i < links; i++)
                Torus(k, new Vector3(0f, -i * spacing, 0f), Quaternion.Euler(0f, i % 2 == 0 ? 0f : 90f, 90f), 0.05f, 0.016f, Chrome);
            k.Ball(new Vector3(0f, -links * spacing, 0f), 0.05f, Chrome, 0);
        }

        protected override Action<MeshKit> KeyItemModel() => null;

        // =====================================================================================================
        // Entrance: the Akira slide
        // =====================================================================================================

        // What the rig is doing in the entrance (Fight = the fight's own states drive it).
        private enum Act { Fight, Ride, Slide, Parked, Glasses, Fist }
        private Act act = Act.Fight;
        private float slideProgress, actTime;

        private const float SlideSpeed = 24f, SlideLength = 11f, SlowMotion = 0.28f;

        private Vector3 RoutePoint(int i, Vector3 home) =>
            i < escapeRoute.Length && escapeRoute[i] != null ? escapeRoute[i].position : home + new Vector3(-22f - i * 30f, 0f, 6f + i * 8f);

        /// <summary>
        /// The neon comes on; an engine echoes down the causeway and a headlight comes out of the fog; he blasts past
        /// the camera, a tracking shot alongside; then the Akira slide, shot from behind on the road: he throws the
        /// chopper sideways and slides away from the lens in slow motion, the bike laid over toward it, his left boot
        /// braking in a fan of sparks, smoke trailing from both tyres and the boot, his tail light streaking; he looks
        /// back over his shoulder at us. He kicks the bike up, lowers his aviators for a look over them, throws a
        /// fist up, revs into a sheet of flame, and the neon flares as his gang rides out: his name.
        /// </summary>
        public override IEnumerator Entrance(BossEntrance cine)
        {
            Vector3 home = transform.parent != null ? transform.parent.position : transform.position;
            Transform neon = transform.parent != null ? transform.parent.Find("Neon") : null;
            Light[] signs = neon != null ? neon.GetComponentsInChildren<Light>(true) : new Light[0];
            var signLevels = new float[signs.Length];
            for (int i = 0; i < signs.Length; i++) { signLevels[i] = signs[i].intensity; signs[i].enabled = false; }
            Camera cam = cine.Camera;
            float fov = cam != null ? cam.fieldOfView : 50f;
            titleShown = false;
            bool ganged = false;
            lookWeight = 1f;

            // The road in: the causeway's last straight, the bend, then straight into the lot to where he stops.
            Vector3 r0 = RoutePoint(0, home), r1 = RoutePoint(1, home), r2 = RoutePoint(2, home);
            Vector3 u = (r1 - r2).Flatten().normalized;
            Vector3 d = (home - r0).Flatten().normalized;
            if (d.sqrMagnitude < 0.5f) d = Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, d); // the slide camera's right
            var path = new List<Vector3> { r1 - u * 40f, r1, r0, home };
            float total = PathLength(path);
            float kickAt = total - SlideLength;
            Vector3 kick = home - d * SlideLength;

            // He starts out of sight, up the causeway.
            act = Act.Ride;
            slideProgress = 0f;
            PlaceOnPath(path, 0f);
            SnapRig();

            // ---- 1. The roadhouse sign flickers on.
            if (!cine.Skipped)
            {
                Vector3 look = neon != null ? neon.position : home + Vector3.forward * 20f + Vector3.up * 6f;
                Vector3 toSign = (look - home).Flatten().normalized;
                Vector3 from = home - toSign * 4f + Vector3.Cross(Vector3.up, toSign) * 3f + Vector3.up * 1.6f;
                cine.Cut(from, look);
                StartCoroutineSafe(cine.Move(from + (look - from).normalized * 3f, look, 1.25f));
                for (int i = 0; i < 7 && !cine.Skipped; i++)
                {
                    for (int s = 0; s < signs.Length; s++) signs[s].enabled = (i + s) % 2 == 1 || i >= 5;
                    Sfx.Play("electric_sizzle", 0.4f, 1.2f + i * 0.05f);
                    yield return cine.Wait(i < 5 ? 0.16f : 0.25f);
                }
                foreach (Light sign in signs) sign.enabled = true;
            }

            // ---- 2. An engine echoes; a headlight in the fog, coming fast; he blasts past the lens.
            float dist = 0f;
            headlight.intensity = 6f;
            tailTrail.Clear();
            if (!cine.Skipped)
            {
                Sfx.Play("rev", 1f, 0.75f);
                // On the outside of the bend he takes. (12-06 play-test: 3.4 x Size off the line, was 3.4: at 1.4x he passed
                // so close his head went out of the top of the frame.)
                Vector3 camAt = r1 - Vector3.Cross(Vector3.up, u) * 3.4f * Size + Vector3.up * 0.7f + u;
                cine.Cut(camAt, r1 - u * 30f + Vector3.up * 1.2f);
                if (cam != null) cam.fieldOfView = 40f;
                bool passed = false;
                float passDist = PathDistanceOf(path, r1) + 9f;
                for (float t = 0f; dist < passDist && t < 5f && !cine.Tick(); t += Time.deltaTime)
                {
                    dist += SlideSpeed * Time.deltaTime;
                    PlaceOnPath(path, dist);
                    Animate(Time.deltaTime);
                    Backfire(0.06f);
                    // The camera holds until he is close, then whips round after him as he goes by.
                    Vector3 to = transform.position + Vector3.up * 1.6f * Size - cam.transform.position; // 12-06: his chest (was 1.2, the tank)
                    float rate = to.magnitude < 9f ? 14f : 4f;
                    cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-rate * Time.deltaTime));
                    if (!passed && Vector3.Dot(transform.position - camAt, u) > -1f)
                    {
                        passed = true;
                        CameraShake.Add(0.3f);
                        Sfx.Play("blackout_whoosh", 0.7f, 1.4f);
                    }
                    yield return null;
                }
            }

            // ---- 3. Alongside him at wheel height, flat out down the causeway.
            if (!cine.Skipped)
            {
                if (cam != null) cam.fieldOfView = 46f;
                engineBlast = 1f;
                for (float t = 0f; dist < kickAt - 1.8f && t < 4f && !cine.Tick(); t += Time.deltaTime)
                {
                    dist += SlideSpeed * Time.deltaTime;
                    PlaceOnPath(path, dist);
                    Animate(Time.deltaTime);
                    Backfire(0.05f);
                    Vector3 right = transform.right, ahead = transform.forward;
                    Vector3 eye = transform.position + (right * 3.1f + ahead * 1.5f + Vector3.up * 0.75f) * Size;
                    cine.Cut(eye, transform.position + (Vector3.up * 1.05f + ahead * 0.2f) * Size);
                    yield return null;
                }
            }

            // ---- 4. The Akira slide: from behind, down on the road.
            if (!cine.Skipped)
            {
                // He's just ahead of the lens, tearing away up the lot...
                Vector3 camStart = kick + (-d * 4.4f + side * 0.35f + Vector3.up * 1.25f) * Size; // 12-06 play-test: 4.4 back (was 3.8)
                cine.Cut(camStart, kick + d * 8f + Vector3.up * 0.7f);
                if (cam != null) cam.fieldOfView = 31f;
                while (dist < kickAt && !cine.Tick())
                {
                    dist += SlideSpeed * Time.deltaTime;
                    PlaceOnPath(path, dist);
                    act = Act.Ride;
                    slideProgress = Mathf.Clamp01(1f - (kickAt - dist) / 1.8f); // the flick into the lean
                    Animate(Time.deltaTime);
                    yield return null;
                }
                // ...and throws it sideways.
                Sfx.Play("car_skid", 1f, 0.62f);
                Sfx.Play("electric_sizzle", 0.6f, 0.5f);
                Face?.Show(Mood.Smug, 8f);
                act = Act.Slide;
                actTime = 0f;
                float speed = SlideSpeed, slid = 0f, nextMark = 0f, nextPuff = 0f, slow = 1f;
                float decel = SlideSpeed * SlideSpeed / (2f * SlideLength);
                Vector3 start = Ground(kick);
                tailTrail.emitting = true;
                for (float t = 0f; !cine.Tick(); t += Time.deltaTime)
                {
                    // Slow motion for everything (sparks, smoke, dust), slowest through the middle of the slide.
                    float aim = slideProgress < 0.9f ? SlowMotion : 1f;
                    slow = Mathf.MoveTowards(slow, aim, Time.unscaledDeltaTime * (aim < slow ? 3.5f : 1.6f));
                    SetSlowMotion(slow);

                    float dt = Time.deltaTime;
                    actTime += dt;
                    speed = Mathf.Max(0f, speed - decel * dt);
                    slid += speed * dt;
                    slideProgress = Mathf.Clamp01(slid / SlideLength);
                    float s = slideProgress;
                    // The rear steps out to his right and the bike swings nose-left, past broadside a touch (the nose a
                    // little back toward the camera), while he keeps sliding straight on, away from it.
                    float swing = -100f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(s / 0.2f)) - 7f * Mathf.Sin(Mathf.Clamp01((s - 0.12f) / 0.4f) * Mathf.PI);
                    transform.SetPositionAndRotation(Ground(start + d * slid), Quaternion.LookRotation(d) * Quaternion.Euler(0f, swing, 0f));
                    Animate(dt);

                    // The three trails: both tyres and the boot. Sparks from the boot and the bike's low front.
                    float fade = speed / SlideSpeed;
                    Vector3 rearContact = Ground(bike.TransformPoint(new Vector3(0f, 0f, RearAxle.z)));
                    Vector3 frontContact = Ground(bike.TransformPoint(new Vector3(0f, 0f, FrontAxle.z)));
                    Vector3 boot = footL.position;
                    Vector3 bootContact = new Vector3(boot.x, Ground(boot).y + 0.04f, boot.z);
                    Vector3 peg = bike.TransformPoint(new Vector3(-PegAt.x - 0.1f, PegAt.y, PegAt.z));
                    if (Random.value < 0.55f * fade + 0.1f)
                    {
                        ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, bootContact, Vector3.up * 0.9f - d * 0.25f - side * 0.5f, Mathf.CeilToInt(3f * fade), 0.04f, 6f, 30f, new Color(1f, 0.85f, 0.45f));
                        ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, peg, Vector3.up * 0.8f + side * 0.6f, Mathf.CeilToInt(2f * fade), 0.035f, 5f, 30f, new Color(1f, 0.7f, 0.3f));
                    }
                    if (actTime >= nextPuff)
                    {
                        nextPuff = actTime + 0.04f;
                        foreach (Vector3 contact in new[] { rearContact, frontContact, bootContact })
                            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, contact + Vector3.up * 0.1f, Vector3.up, 1, 0.35f + 0.45f * fade, 0.5f, 40f,
                                new Color(0.82f, 0.8f, 0.78f, 0.28f * fade + 0.05f));
                        // Mud ploughed up ahead of the tyres (it's sliding sideways into it).
                        ParticleBurst.Spawn(ParticleBurst.Kind.Sand, rearContact, d + Vector3.up * 0.8f, 3, 0.45f, 5f * fade + 1f, 30f, new Color(0.3f, 0.22f, 0.15f, 0.9f));
                        ParticleBurst.Spawn(ParticleBurst.Kind.Sand, frontContact, d + Vector3.up * 0.7f, 2, 0.35f, 4f * fade + 1f, 30f, new Color(0.3f, 0.22f, 0.15f, 0.9f));
                    }
                    if (actTime >= nextMark && fade > 0.03f)
                    {
                        nextMark = actTime + 0.03f;
                        SkidMark(rearContact, d, 0.3f, false);
                        SkidMark(frontContact, d, 0.16f, false);
                        SkidMark(bootContact, d, 0.08f, true);
                    }
                    if (Mathf.Repeat(t, 0.2f) < dt) CameraShake.Add(0.05f * fade);

                    // The camera creeps after him (staying low), a slow push on a long lens.
                    if (cam != null)
                    {
                        Vector3 eye = camStart + d * (slid * 0.42f);
                        cam.transform.position = eye;
                        // 12-06 play-test: aimed higher (1.1, was 0.7) and a wider end (28, was 25): his head was cut off the top
                        Vector3 aimAt = transform.position + (Vector3.up * 1.1f + d * 0.4f) * Size;
                        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(aimAt - eye), 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
                        cam.fieldOfView = Mathf.Lerp(31f, 28f, s);
                    }
                    if (speed <= 0.01f && slow >= 0.99f) break;
                    yield return null;
                }
                SetSlowMotion(1f);
                tailTrail.emitting = false;
                Dust(transform.position + d * 0.6f, 45, 1.3f);
                CameraShake.Add(0.3f);
            }
            SetSlowMotion(1f);

            // ---- 5. A beat, then he kicks the bike up off his boot.
            if (!cine.Skipped)
            {
                for (float t = 0f; t < 0.55f && !cine.Tick(); t += Time.deltaTime)
                {
                    Animate(Time.deltaTime);
                    yield return null;
                }
                act = Act.Parked;
                actTime = 0f;
                Sfx.Play("rev", 0.5f, 0.7f);
                Vector3 eye = cam.transform.position;
                StartCoroutineSafe(cine.Move(eye + d * 2.5f + Vector3.up * 0.35f, transform.position + Vector3.up * 1.2f * Size, 1.1f));
                for (float t = 0f; t < 1.1f && !cine.Tick(); t += Time.deltaTime)
                {
                    actTime = t;
                    Animate(Time.deltaTime);
                    yield return null;
                }
            }

            // ---- 6. Up close: the aviators come down, a look over them, back up. (12-05 b3: no line here any more:
            // Christian, "he talks but says nothing"; the toothpick flick and the look carry it.)
            if (!cine.Skipped)
            {
                act = Act.Glasses;
                actTime = 0f;
                Vector3 f = transform.forward;
                if (cam != null) cam.fieldOfView = 36f;
                cine.Cut(transform.position + (f * 1.7f - d * 1.9f + Vector3.up * 2.25f) * Size, head.position + Vector3.up * 0.05f * Size);
                cine.LookAt(head, Vector3.up * 0.1f * Size);
                for (float t = 0f; t < 2.9f && !cine.Tick(); t += Time.deltaTime)
                {
                    actTime = t;
                    Animate(Time.deltaTime);
                    yield return null;
                }
            }

            // ---- 7. A fist in the air, a roar and a sheet of flame; the neon flares; the gang rides out. His name.
            if (!cine.Skipped)
            {
                act = Act.Fist;
                actTime = 0f;
                Vector3 f = transform.forward;
                if (cam != null) cam.fieldOfView = 44f;
                Vector3 sign = neon != null ? neon.position : home + Vector3.forward * 20f;
                Vector3 toRoadhouse = (sign - home).Flatten().normalized;
                Vector3 low = transform.position + (-toRoadhouse * 2.6f + Vector3.Cross(Vector3.up, toRoadhouse) * 0.8f + Vector3.up * 0.9f) * Size;
                cine.Cut(low, transform.position + toRoadhouse * 6f + Vector3.up * 2.2f * Size);
                Sfx.Play("rev", 1f, 1.15f);
                Say("YEEEHAW!", Line, 1.4f, 3f, 3.1f);
                ExhaustFlames(true, false);
                engineBlast = 1f;
                CameraShake.Add(0.4f);
                CallGang(3, true);
                ganged = true;
                ShowTitle();
                Vector3 wide = home - toRoadhouse * 11f + Vector3.Cross(Vector3.up, toRoadhouse) * 3f + Vector3.up * 6.5f;
                StartCoroutineSafe(cine.Move(wide, home + toRoadhouse * 7f + Vector3.up * 1f, 2.6f));
                for (float t = 0f; t < 2.9f && !cine.Tick(); t += Time.deltaTime)
                {
                    actTime = t;
                    for (int i = 0; i < signs.Length; i++)
                        signs[i].intensity = signLevels[i] * (t < 1.2f ? 1.6f + Mathf.PerlinNoise(t * 9f, i) * 1.4f : Mathf.Lerp(2.2f, 1f, (t - 1.2f) / 1.7f));
                    Animate(Time.deltaTime);
                    yield return null;
                }
            }

            // ---- Wrap up (also after a skip): parked in the middle of the lot, everything back to normal.
            SetSlowMotion(1f);
            for (int i = 0; i < signs.Length; i++) { signs[i].enabled = true; signs[i].intensity = signLevels[i]; }
            ExhaustFlames(false, false);
            tailTrail.emitting = false;
            if (cam != null) cam.fieldOfView = fov;
            if (cine.Skipped)
            {
                transform.SetPositionAndRotation(Ground(home), Quaternion.LookRotation(-side - d * 0.15f));
                glasses.localPosition = GlassesUp;
            }
            if (!ganged) CallGang(3, false);
            ShowTitle();
            act = Act.Fight;
            headlight.intensity = 3f;
            bikeLean = bikePitch = bikeYaw = bikeLift = steer = 0f;
            bikeOffset = Vector3.zero;
            gesture = Gesture.None;
            SnapRig();
        }

        private void ShowTitle()
        {
            if (titleShown) return;
            titleShown = true;
            MudHud.Title(Title, Subtitle, 3.6f);
        }

        // A camera glide that runs alongside the entrance's own frame loop (it stops itself on a skip).
        private void StartCoroutineSafe(IEnumerator routine)
        {
            if (transform.parent != null && transform.parent.TryGetComponent(out MudBossEncounter host) && host.isActiveAndEnabled) host.StartCoroutine(routine);
        }

        // Slow motion for the slide. Never touches a paused game (the pause menu owns time scale 0).
        private void SetSlowMotion(float scale)
        {
            if (Time.timeScale <= 0f) return;
            slowMo = scale < 0.999f;
            Time.timeScale = slowMo ? scale : 1f;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (slowMo && Time.timeScale > 0f) Time.timeScale = 1f;
            slowMo = false;
        }

        // Pops of flame from the pipes at full throttle.
        private void Backfire(float chance)
        {
            if (Random.value > chance) return;
            foreach (Vector3 end in new[] { PipeEndLow, PipeEndHigh })
            {
                Vector3 at = bike.TransformPoint(end + Vector3.back * 0.12f);
                ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, at, -bike.forward, 3, 0.22f, 2.5f, 15f, new Color(1f, 0.6f, 0.25f));
            }
            Sfx.PlayAt("car_crash", transform.position, 0.15f, 2.4f, 30f);
        }

        // ---------- The entrance road ----------

        private static float PathLength(List<Vector3> path)
        {
            float total = 0f;
            for (int i = 1; i < path.Count; i++) total += Flat(path[i] - path[i - 1]);
            return total;
        }

        private static Vector3 PathPoint(List<Vector3> path, float distance)
        {
            if (distance <= 0f) return path[0] + (path[1] - path[0]).Flatten().normalized * distance;
            for (int i = 1; i < path.Count; i++)
            {
                float leg = Flat(path[i] - path[i - 1]);
                if (distance <= leg || i == path.Count - 1)
                    return path[i - 1] + (path[i] - path[i - 1]).Flatten().normalized * distance;
                distance -= leg;
            }
            return path[path.Count - 1];
        }

        private static float PathDistanceOf(List<Vector3> path, Vector3 point)
        {
            float total = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                if ((path[i - 1] - point).sqrMagnitude < 0.01f) return total;
                total += Flat(path[i] - path[i - 1]);
            }
            return total;
        }

        // On the road at a distance along it, facing a little ahead (so the bends are ridden, not snapped).
        private void PlaceOnPath(List<Vector3> path, float distance)
        {
            Vector3 at = PathPoint(path, distance);
            Vector3 ahead = (PathPoint(path, distance + 4f) - PathPoint(path, distance - 2f)).Flatten();
            transform.SetPositionAndRotation(Ground(at), ahead.sqrMagnitude > 0.01f ? Quaternion.LookRotation(ahead) : transform.rotation);
        }

        // A streak on the ground: tyres leave dark rubber, the boot a pale scrape. Fades after a while.
        private static void SkidMark(Vector3 at, Vector3 along, float width, bool scrape)
        {
            Color color = scrape ? new Color(0.55f, 0.5f, 0.42f) : new Color(0.08f, 0.065f, 0.055f);
            string key = scrape ? "clutch2_scrape" : "clutch2_skid_" + Mathf.RoundToInt(width * 100f);
            Transform mark = MudArt.Part(null, "Skid Mark", at + Vector3.up * 0.03f, Quaternion.LookRotation(along), key,
                k => k.Box(Vector3.zero, new Vector3(width, 0.012f, 0.8f), color), false);
            Destroy(mark.gameObject, 30f);
        }

        // =====================================================================================================
        // Fight
        // =====================================================================================================

        private float engineBlast; // a burst of revs (sound and shake), decays
        private bool chainOut; // from phase 2 the chain hangs from his right fist

        protected override void OnBossStarted()
        {
            if (AgentReady)
            {
                Agent.updateRotation = false;
                Agent.acceleration = 40f;
            }
            savedHome = Home;
            gangZone = gameObject.AddComponent<CombatZone>();
            gangZone.Radius = ArenaRadius;
            engine = Sfx.AddLoop(gameObject, "bike_engine", 0.5f, true, 4f, 60f);
            nextAttack = Time.time + 2f;
            nextGang = Time.time + 12f;
            nextGesture = Time.time + 3f;
            Enter(State.Circle);
        }

        private void Enter(State next)
        {
            if (ring != null && next != State.Jump) { ring.Finish(); ring = null; }
            state = next;
            stateTime = 0f;
            if (next != State.Getaway && next != State.Circle) gesture = Gesture.None;
        }

        protected override void UpdatePatrol(float dt) => Circle(dt, 9f);

        protected override void TickCombat(float dt)
        {
            stateTime += dt;
            UpdateShove(dt);
            gang.RemoveAll(g => g == null);
            // The leash follows the chase, and stays on you while he goes over the handlebars: you rammed him out at the
            // County Line, far from the lot, and a leash back at the lot read as you running off (12-07: "gave up and went
            // home" popped up on the final hit).
            if (chaseRunning || state == State.Caught) Home = Target != null ? Target.position : Home;
            else if (awayFromLot && Target != null)
            {
                // After he got away the leash stays on you until you're back at the lot (it used to reset the whole
                // fight the moment he vanished, with you 150 m off at the County Line); till then round two comes to you.
                if (Flat(Target.position - savedHome) <= ArenaRadius) { awayFromLot = false; Home = savedHome; }
                else Home = Target.position;
            }
            bool nitro = Stage == 3 && nitroDone;
            switch (state)
            {
                case State.Circle:
                    Circle(dt, nitro ? 16f : 13f);
                    if (Stage == 3 && !nitroDone) { Enter(State.Nitro); break; }
                    Decide();
                    break;
                case State.Line: UpdateLine(dt, nitro); break;
                case State.Ram: UpdateRam(dt, nitro); break;
                case State.Donuts: UpdateDonuts(dt, nitro); break;
                case State.Rooster: UpdateRooster(dt); break;
                case State.Gang:
                    Halt();
                    if (stateTime > 1.3f) Enter(State.Circle);
                    break;
                case State.ToRamp: UpdateToRamp(dt); break;
                case State.Jump: UpdateJump(); break;
                case State.Whip: UpdateWhip(dt); break;
                case State.WipeOut: UpdateWipeOut(); break;
                case State.Rally:
                    Halt();
                    if (stateTime - dt < 0.15f && stateTime >= 0.15f) { Sfx.PlayAt("rev", transform.position, 1f, 1.1f, 80f); ExhaustFlames(true, false); engineBlast = 1f; CameraShake.Add(0.25f); }
                    if (stateTime > 1.1f) { ExhaustFlames(false, false); Enter(State.Circle); nextAttack = Time.time + 1f; }
                    break;
                case State.Nitro: UpdateNitro(); break;
                case State.Getaway: UpdateGetaway(dt); break;
                case State.Escaped:
                    if (stateTime > 3f) ReturnToLot();
                    break;
                case State.Returning:
                    Chase(savedHome, 15f);
                    FaceVelocity(dt);
                    if (Flat(savedHome - transform.position) < 6f || stateTime > 6f) { Enter(State.Circle); nextAttack = Time.time + 1.5f; }
                    break;
            }
            if (state == State.Circle) MaybeGesture();
            bool flaming = state == State.Rally || state == State.Nitro && stateTime > 0.6f;
            bool ramping = state == State.Getaway && committed && run != Run.Road; // he hits the nitro for the jump
            if (!flaming) ExhaustFlames(ramping || nitro && (state == State.Ram || state == State.Circle || state == State.Getaway), true);
            if (engine != null && engine.Source != null)
            {
                float revving = state == State.Line || state == State.Rooster || state == State.Rally ? 0.5f : 0f;
                engine.Source.pitch = 0.9f + Mathf.Clamp01(speedNow / 20f) * 0.8f + revving + engineBlast * 0.6f;
            }
        }

        private void Circle(float dt, float speed)
        {
            orbit += dt * speed / 18f;
            Vector3 centre = Target != null && Engaged ? Vector3.Lerp(Home, PlayerPosition, 0.6f) : Home;
            Vector3 goal = centre + new Vector3(Mathf.Cos(orbit), 0f, Mathf.Sin(orbit)) * 16f;
            Chase(goal, speed);
            FaceVelocity(dt);
        }

        private void FaceVelocity(float dt)
        {
            if (!AgentReady) return;
            Vector3 v = Agent.velocity.Flatten();
            if (v.sqrMagnitude > 1f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(v), 300f * dt);
        }

        // Showing off while he circles: a point, a "come on" wave of the fingers, a fist pump.
        private void MaybeGesture()
        {
            if (gesture != Gesture.None || Time.time < nextGesture || !Engaged) return;
            nextGesture = Time.time + Random.Range(4f, 7f);
            float roll = Random.value;
            Gesture pick = roll < 0.4f ? Gesture.Point : roll < 0.75f ? Gesture.Beckon : Gesture.FistPump;
            StartGesture(pick, 1.3f);
            if (pick == Gesture.Beckon && Random.value < 0.5f) Say("C'mon!", Line, 1f, 4f);
        }

        private void StartGesture(Gesture g, float seconds)
        {
            gesture = g;
            gestureStart = Time.time;
            gestureUntil = Time.time + seconds;
        }

        private void Decide()
        {
            if (Time.time < nextAttack || !TargetAlive) return;
            float distance = PlayerDistance;
            int stage = Stage;
            if (Time.time >= nextGang && gang.Count < 3)
            {
                Enter(State.Gang);
                StartGesture(Gesture.Whistle, 1.2f);
                Say("BOYS!", Line, 1.2f, 5f);
                Sfx.PlayAt("turtle_whistle", transform.position, 1f, 0.8f, 60f);
                CallGang(stage == 1 ? 4 : 6, false);
                nextGang = Time.time + (stage == 1 ? 22f : 18f);
                return;
            }
            float roll = Random.value;
            if (stage >= 2 && distance < 5.5f * Size && roll < 0.5f) { Enter(State.Whip); Say("!", new Color(1f, 0.6f, 0.3f), 0.6f, 5f); return; }
            if (stage >= 2 && ramp != null && roll < 0.25f) { Enter(State.ToRamp); return; }
            if (roll < 0.45f) { ramsLeft = stage == 3 ? 2 : 1; StartLine(); return; }
            if (roll < 0.72f) { StartDonuts(); return; }
            Enter(State.Rooster);
        }

        // ---------- Ride-by ram ----------

        private void StartLine()
        {
            Enter(State.Line);
            Sfx.PlayAt("rev", transform.position, 1f, 1f, 60f);
        }

        private void UpdateLine(float dt, bool nitro)
        {
            Halt();
            float windup = Stage == 1 ? 1f : 0.8f;
            if (nitro) windup = ramsLeft == 1 && ramDirection != Vector3.zero ? 0.5f : 0.7f;
            if (stateTime < windup * 0.8f) TurnToward(PlayerPosition, 360f * dt);
            ramDirection = transform.forward;
            // A burnout on the spot: smoke off the back tyre.
            if (Random.value < 0.6f) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, transform.position - transform.forward * 1.1f + Vector3.up * 0.2f, Vector3.up - transform.forward, 1, 0.7f, 1.2f, 30f, new Color(0.85f, 0.85f, 0.85f, 0.5f));
            if (stateTime < windup) return;
            Enter(State.Ram);
            ramHit = false;
            Sfx.PlayAt("car_skid", transform.position, 0.6f, 1.3f, 40f);
        }

        private void UpdateRam(float dt, bool nitro)
        {
            float speed = nitro ? 26f : Stage == 2 ? 24f : 22f;
            if (AgentReady) Agent.Move(ramDirection * speed * dt);
            transform.rotation = Quaternion.LookRotation(ramDirection);
            if (Random.value < 0.5f) ParticleBurst.Spawn(ParticleBurst.Kind.Sand, transform.position - transform.forward * 1.2f, -ramDirection + Vector3.up, 4, 0.5f, 4f, 30f, new Color(0.35f, 0.27f, 0.2f, 0.8f));
            // 12-06 play-test: the chopper's own footprint (a 2.8 m circle hit 1.4 m off its sides, and late at its long nose)
            if (!ramHit && PlayerTouches(0.75f, -1.59f, 2.42f, 0.5f))
            {
                ramHit = true;
                if (HurtPlayer(25f)) ShovePlayer(ramDirection + Vector3.Cross(Vector3.up, ramDirection) * 0.5f, 6f);
            }
            foreach (Transform prop in wipeOutProps)
                if (prop != null && Flat(prop.position - transform.position) < 2.4f * Size) { WipeOut("CRASH!"); return; }
            if (ramp != null && Flat(ramp.position - transform.position) < 2.5f * Size && Vector3.Angle(ramp.forward, ramDirection) > 60f) { WipeOut("OOF!"); return; }
            if (stateTime < 1.5f) return;
            ramsLeft--;
            if (ramsLeft > 0) StartLine();
            else { Enter(State.Circle); nextAttack = Time.time + Random.Range(1.5f, 2.5f); }
        }

        // ---------- Donuts ----------

        private float spinAngle, spinRadius;

        // The donuts are ridden round a point between him and the player, starting from where he already is: the
        // circle begins on his wheels, so nothing jumps.
        private void StartDonuts()
        {
            Enter(State.Donuts);
            Say("WATCH THIS!", Line, 1f, 4.5f);
            Vector3 toPlayer = (PlayerPosition - transform.position).Flatten();
            float reach = Mathf.Clamp(toPlayer.magnitude * 0.6f, 2.5f, 6f);
            spinCentre = transform.position + (toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : transform.forward) * reach;
            Vector3 from = transform.position - spinCentre;
            spinAngle = Mathf.Atan2(from.z, from.x);
            spinRadius = from.Flatten().magnitude;
        }

        private Quaternion SpinFacing => Quaternion.LookRotation(new Vector3(-Mathf.Sin(spinAngle), 0f, Mathf.Cos(spinAngle))) * Quaternion.Euler(0f, -50f, 0f);

        private void UpdateDonuts(float dt, bool nitro)
        {
            Halt();
            if (stateTime < 0.6f)
            {
                // The rear wheel smokes: the warning. He swings his back end round to start.
                ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, rearSpin.position, Vector3.up, 2, 0.6f, 1f, 30f, new Color(0.8f, 0.8f, 0.8f, 0.6f));
                transform.rotation = Quaternion.RotateTowards(transform.rotation, SpinFacing, 360f * dt);
                return;
            }
            float t = stateTime - 0.6f;
            // Round and round, tightening onto the 2.5 m ring in the first second.
            spinAngle += dt * Mathf.Lerp(3.5f, 6.5f, Mathf.Clamp01(t / 0.6f));
            spinRadius = Mathf.MoveTowards(spinRadius, 2.5f, dt * 4f);
            Vector3 at = spinCentre + new Vector3(Mathf.Cos(spinAngle), 0f, Mathf.Sin(spinAngle)) * spinRadius;
            Vector3 step = (at - transform.position).Flatten();
            if (AgentReady) Agent.Move(Vector3.ClampMagnitude(step, 22f * dt));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, SpinFacing, 720f * dt);
            if (Random.value < 0.6f) ParticleBurst.Spawn(ParticleBurst.Kind.Sand, rearSpin.position, transform.right + Vector3.up * 0.5f, 6, 0.6f, 7f, 25f, new Color(0.3f, 0.22f, 0.15f, 0.9f));
            if (Random.value < 0.4f) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, rearSpin.position, Vector3.up, 1, 0.8f, 1f, 30f, new Color(0.8f, 0.8f, 0.8f, 0.5f));
            if (Time.time >= nextTick)
            {
                nextTick = Time.time + 0.5f;
                Sfx.PlayAt("chain_swish", transform.position, 0.7f, 0.8f, 30f);
                HurtInCircle(spinCentre, 4.5f, 8f, 3f);
                Vector3 fling = spinCentre + Random.insideUnitSphere.Flatten().normalized * Random.Range(5f, 8f);
                MudZone.Spawn(Ground(fling), 1.8f, 6f);
            }
            if (t < 3f) return;
            if (nitro)
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 2f;
                    FireZone.Spawn(new FireStyle { damage = 6f, duration = 4f, tint = Nitro }, Ground(spinCentre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 4.5f), 1.3f, gameObject, transform);
                }
            Enter(State.Circle);
            nextAttack = Time.time + 1.5f;
        }

        // ---------- Mud rooster ----------

        private void UpdateRooster(float dt)
        {
            Halt();
            // Turns his back on you, waves bye-bye over his shoulder, revs, and the rear tyre throws a fan of mud.
            Vector3 away = (transform.position - PlayerPosition).Flatten();
            if (stateTime < 0.6f && away.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(away), 360f * dt);
            if (stateTime - dt < 0.3f && stateTime >= 0.3f) { StartGesture(Gesture.Wave, 0.85f); Say("Bye-bye!", Line, 0.9f, 4f); }
            if (stateTime < 1.2f)
            {
                if (Random.value < 0.5f) ParticleBurst.Spawn(ParticleBurst.Kind.Sand, rearSpin.position, -transform.forward + Vector3.up * 0.3f, 3, 0.4f, 3f, 20f, new Color(0.3f, 0.22f, 0.15f, 0.9f));
                if (Mathf.Repeat(stateTime, 0.3f) < dt) Sfx.PlayAt("rev", transform.position, 0.6f, 1.4f, 40f);
                return;
            }
            if (stateTime - dt < 1.2f)
            {
                Vector3 back = -transform.forward;
                engineBlast = 1f;
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, rearSpin.position, back + Vector3.up * 0.25f, 120, 0.8f, 14f, 30f, new Color(0.28f, 0.2f, 0.13f, 0.95f));
                Sfx.PlayAt("mud_splat", transform.position, 1f, 0.6f, 50f);
                Vector3 to = (PlayerPosition - transform.position).Flatten();
                if (TargetAlive && to.magnitude < 9f && Vector3.Angle(back, to) < 50f && HurtPlayer(10f))
                {
                    MiniBossHud.SandBlind(2f);
                    MudHud.Toast("Mud in your eyes!", new Color(0.8f, 0.6f, 0.4f));
                    if (Target != null) MudlandsPlayerSlow.Ensure(Target.gameObject).SlowFor(0.5f, 2f);
                }
                for (int i = 0; i < 3; i++) MudZone.Spawn(Ground(transform.position + back * (3f + i * 2.5f)), 1.8f, 6f);
            }
            if (stateTime > 1.8f) { Enter(State.Circle); nextAttack = Time.time + 1.5f; }
        }

        // ---------- Ramp jump ----------

        private void UpdateToRamp(float dt)
        {
            Vector3 runUp = ramp.position - ramp.forward * 14f;
            if (stateTime < 0.05f) Say("HOLD MY CHEESE!", Line, 1.4f, 4f);
            if (Flat(runUp - transform.position) > 2f && stateTime < 5f)
            {
                Chase(runUp, 16f);
                FaceVelocity(dt);
                return;
            }
            // Full throttle up the ramp, then airborne toward the player's marked spot.
            if (AgentReady)
            {
                Agent.Move((ramp.position - transform.position).Flatten().normalized * 22f * dt);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ramp.forward), 360f * dt);
            }
            if (Flat(ramp.position - transform.position) > 1.5f && stateTime < 7f) return;
            jumpFrom = transform.position;
            jumpTo = Ground(PlayerPosition);
            ring = GroundRing.Spawn(jumpTo, 4f, new Color(1f, 0.35f, 0.2f, 0.55f), this);
            if (Agent != null) Agent.enabled = false;
            Sfx.PlayAt("rev", transform.position, 1f, 1.3f, 60f);
            engineBlast = 1f;
            Enter(State.Jump);
        }

        private void UpdateJump()
        {
            float k = Mathf.Clamp01(stateTime / 1.2f);
            transform.position = Vector3.Lerp(jumpFrom, jumpTo, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 9f;
            Vector3 flat = (jumpTo - jumpFrom).Flatten();
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 360f * Time.deltaTime);
            if (ring != null) ring.Progress = k;
            if (stateTime > 0.45f && stateTime - Time.deltaTime <= 0.45f) Say("WOOO!", Line, 0.8f, 4.5f);
            if (k < 1f) return;
            if (ring != null) { ring.Finish(); ring = null; }
            AgentUtil.Reenable(Agent, 6f);
            CameraShake.Add(0.6f);
            Dust(transform.position, 50, 1.2f);
            Sfx.PlayAt("laser_slam", transform.position, 1f, 0.4f, 60f);
            HurtInCircle(transform.position, 4f, 30f, 6f);
            landedAt = Time.time;
            Enter(State.Circle);
            nextAttack = Time.time + 1.2f;
        }

        private float landedAt = -10f;

        // ---------- Chain whip ----------

        private void UpdateWhip(float dt)
        {
            Chase(PlayerPosition, 3f);
            FaceVelocity(dt);
            if (Mathf.Repeat(stateTime, 0.25f) < dt && stateTime < 0.8f) Sfx.PlayAt("chain_swish", transform.position, 0.5f, 1.3f, 30f);
            if (stateTime < 0.8f) return;
            if (stateTime - dt < 0.8f)
            {
                Sfx.PlayAt("chain_swish", transform.position, 1f, 0.6f, 40f);
                ExpandingRing.Spawn(EffectMaterials.Additive(EffectMaterials.Look.Glow), transform.position + Vector3.up * 1.2f * Size, 5f * Size, 0.3f, 0.3f);
                HurtInCircle(transform.position, 5f * Size, 16f, 4f);
            }
            if (stateTime > 1.3f) { Enter(State.Circle); nextAttack = Time.time + 1.5f; }
        }

        // ---------- Gang ----------

        private void CallGang(int count, bool wheelies)
        {
            if (gangPrefab == null) return;
            for (int i = 0; i < count; i++)
            {
                Transform door = gangDoors.Length > 0 ? gangDoors[i % gangDoors.Length] : transform;
                Vector3 at = door.position + Random.insideUnitSphere.Flatten() * 1.5f;
                if (NavMesh.SamplePosition(at, out NavMeshHit hit, 4f, NavMesh.AllAreas)) at = hit.position;
                GameObject mouse = Instantiate(gangPrefab, at, door.rotation);
                foreach (ITerritorial member in mouse.GetComponentsInChildren<ITerritorial>()) member.Territory.Zone = gangZone != null ? gangZone : null;
                gang.Add(mouse);
                if (wheelies) Emote.Show(mouse.transform, "WOO!", new Color(1f, 0.8f, 0.4f), 1.6f, 1.5f, 3f);
            }
        }

        // ---------- Flames ----------

        // Flames from both fishtails: orange for a show-off rev, purple for nitro.
        private void ExhaustFlames(bool on, bool nitro)
        {
            if (on && flameL != null && flamesNitro != nitro) ExhaustFlames(false, nitro);
            if (on && flameL == null)
            {
                flameL = FireEffect.SpawnJet(bike, PipeEndLow + Vector3.back * 0.14f, Quaternion.Euler(-90f, 0f, 0f), 0.11f, nitro ? 0.9f : 0.7f);
                flameR = FireEffect.SpawnJet(bike, PipeEndHigh + Vector3.back * 0.14f, Quaternion.Euler(-90f, 0f, 0f), 0.11f, nitro ? 0.9f : 0.7f);
                if (nitro) { flameL.SetTint(Nitro); flameR.SetTint(Nitro); }
                flamesNitro = nitro;
            }
            else if (!on && flameL != null)
            {
                Destroy(flameL.gameObject);
                Destroy(flameR.gameObject);
                flameL = flameR = null;
            }
        }

        // ---------- Wipe-outs ----------

        private Vector3 wipeBikeSlide, wipeThrow;

        private void WipeOut(string line)
        {
            Enter(State.WipeOut);
            DamageTakenMultiplier = 1.5f;
            Say(line, new Color(1f, 0.7f, 0.4f), 1.4f, 5f);
            Face?.Show(Mood.Shock, 0.8f);
            CameraShake.Add(0.4f);
            Sfx.PlayAt("car_crash", transform.position, 1f, 0.8f, 60f);
            Dust(transform.position, 40, 1f);
            ExhaustFlames(false, false);
            // The bike skids on a little and goes down on its left side; he's thrown off to the right.
            wipeBikeSlide = new Vector3(-0.3f, 0f, 1.3f);
            wipeThrow = new Vector3(1.35f, 0f, 0.6f);
        }

        private void UpdateWipeOut()
        {
            Halt();
            if (stateTime > 0.6f && stateTime - Time.deltaTime <= 0.6f)
            {
                Emote.Show(transform, "@ @", new Color(1f, 0.9f, 0.5f), 2.6f, 1.2f, 4f);
                Face?.Show(Mood.Hurt, 1.2f);
            }
            if (stateTime > 1.85f && stateTime - Time.deltaTime <= 1.85f) Face?.Show(Mood.Angry, 1.5f);
            if (stateTime < WipeOutTime) return;
            // Back on: the root moves to where the bike lies so the fight carries on from there.
            Remount();
            DamageTakenMultiplier = 1f;
            Enter(State.Circle);
            nextAttack = Time.time + 1f;
        }

        // Moves the boss to the bike (which slid off during the wipe-out) and zeroes the bike's offset, keeping the
        // rider's pose where it is in the world.
        private void Remount()
        {
            Vector3 world = Visual.TransformPoint(bikeOffset);
            Quaternion turn = Quaternion.Euler(0f, bikeYaw, 0f);
            Matrix4x4 before = Visual.localToWorldMatrix;
            transform.SetPositionAndRotation(Ground(world), transform.rotation * turn);
            if (AgentReady) Agent.Warp(transform.position);
            Matrix4x4 change = Visual.worldToLocalMatrix * before;
            Quaternion spin = Quaternion.Inverse(turn);
            pose.Hip = change.MultiplyPoint3x4(pose.Hip);
            pose.HandL = change.MultiplyPoint3x4(pose.HandL);
            pose.HandR = change.MultiplyPoint3x4(pose.HandR);
            pose.FootL = change.MultiplyPoint3x4(pose.FootL);
            pose.FootR = change.MultiplyPoint3x4(pose.FootR);
            pose.HipRot = spin * pose.HipRot;
            pose.HandLRot = spin * pose.HandLRot;
            pose.HandRRot = spin * pose.HandRRot;
            pose.FootLRot = spin * pose.FootLRot;
            pose.FootRRot = spin * pose.FootRRot;
            bikeOffset = Vector3.zero;
            bikeYaw = 0f;
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;
        }

        // ---------- Phase changes ----------

        protected override void OnPhaseTwo()
        {
            Say("Alright, no more Mr. Nice Mouse.", Line, 2f, 3.5f);
            Sfx.PlayAt("rev", transform.position, 1f, 0.9f, 80f);
            gesture = Gesture.None;
        }

        protected override void UpdatePhaseShift(float dt)
        {
            Halt();
            float t = PhaseShiftElapsed;
            if (t > 0.55f && !chainOut)
            {
                chainOut = true;
                Sfx.PlayAt("chain_swish", transform.position, 1f, 0.9f, 40f);
            }
        }

        protected override void OnPhaseShiftEnded()
        {
            chainOut = true;
            Enter(State.Rally);
        }

        // Phase 3: he flips the cap off the red button on his tank and slaps it.
        private void UpdateNitro()
        {
            Halt();
            if (stateTime > 0.25f && stateTime - Time.deltaTime <= 0.25f) Sfx.PlayAt("ui_click", transform.position, 1f, 0.6f, 30f);
            if (stateTime > 0.6f && stateTime - Time.deltaTime <= 0.6f)
            {
                nitroDone = true;
                Say("NITRO!", Nitro, 1.4f, 6f);
                ExhaustFlames(true, true);
                engineBlast = 1f;
                Sfx.PlayAt("rev", transform.position, 1f, 1.5f, 90f);
                Sfx.PlayAt("magic_charge", transform.position, 0.8f, 1.4f, 40f);
                CameraShake.Add(0.45f);
                ExpandingRing.Spawn(EffectMaterials.Additive(EffectMaterials.Look.Glow), transform.position + Vector3.up * 0.3f, 6f, 0.5f, 0.4f);
            }
            if (stateTime > 1.5f) { Enter(State.Circle); nextAttack = Time.time + 0.8f; }
        }

        // ---------- The getaway ----------

        private void StartGetaway()
        {
            Health.Invulnerable = true;
            Enter(State.Getaway);
            getawayStop = 0;
            escapeTimer = 0f;
            taunted = false;
            run = Run.Road;
            runTime = 0f;
            committed = false;
            chaseRunning = true;
            foreach (GameObject member in gang) if (member != null) Emote.Show(member.transform, "GO BOSS GO!", new Color(1f, 0.8f, 0.4f), 1.6f, 2f, 2.5f);
            const string line = "Catch me if you can, cheese-for-brains!";
            DialogueUi.Instance.Subtitle("Clutch McCheddar", line, 3.5f);
            Say(line, Line, 2.5f, 3f);
            MudHud.Shout("HE'S GETTING AWAY!", new Color(1f, 0.45f, 0.3f), 2f);
            Sfx.PlayAt("rev", transform.position, 1f, 1.3f, 80f);
            engineBlast = 1f;
            var driving = DrunkDriving.Instance;
            if (driving != null) driving.FreeRides = true;
            if (Agent != null) Agent.enabled = false;
            BuildEscapeRamp();
        }

        // ---------- The escape ramp: his way out, over the County Line and off the map ----------

        // His way out is a plank ramp at the end of the causeway (the county line; its gate was removed 11-20), angled a
        // little off the road toward the edge of the map. On the last stretch he stops weaving, lines up on it and hits
        // the nitro; he rides up the planks (placed on the ramp's own slope, no ground probes, so nothing to stutter on),
        // launches in slow motion, whips the bike at the top of the arc while he twists round and waves you goodbye,
        // then tucks in and sails over the ridge's treeline: out of bounds, gone with a twinkle.
        private enum Run { Road, LineUp, Climb, Air }

        // The lip sits on the road this far short of the causeway's end; the jump bends at most this far off the road
        // (so the ramp still sits on the road); he commits to the ramp this far out.
        private const float LipBeforeLine = 9f, JumpBend = 15f, LineUpFrom = 35f, CommitAt = 12f, RampSpeed = 22f;
        // MudModels.Kind.Ramp: 8 m long, 2.6 m high at the lip (+Z), so an 18 degree slope.
        private const float RampLength = 8f, RampHeight = 2.6f;
        // The flight (m/s, m/s, m/s^2, s): about 9 m up 9 m out, peaks about 24 m up at 2 s.
        private const float FlightForward = 28f, FlightUp = 24f, FlightGravity = 12f, FlightMax = 3.2f;
        // Gone once the ground under him is this close (the ridge rising under its trees, up to 20 m tall), checked from
        // 1.3 s on (by then he's about 24 m up over the flat).
        private const float TreelineClearance = 19f, TreelineCheckFrom = 1.3f;

        private static readonly RaycastHit[] FlightHits = new RaycastHit[16];

        private Transform escapeRamp;
        private Run run;
        private float runTime, rampZ, rampSide;
        private bool committed, slowJump, waved;
        private Vector3 escapeFrom, lastFlight;

        private bool Airborne => state == State.Getaway && run == Run.Air;
        private Vector3 JumpDir => escapeRamp.forward.Flatten().normalized;
        // A point on the planks: z along the ramp (-4 at the foot, +4 at the lip), side across it.
        private Vector3 OnRamp(float z, float side) =>
            escapeRamp.TransformPoint(new Vector3(side, (z + RampLength * 0.5f) / RampLength * RampHeight, z));
        private Vector3 RampFoot => OnRamp(-RampLength * 0.5f, 0f);
        private Vector3 FlightAt(float t) =>
            escapeFrom + JumpDir * (FlightForward * t) + Vector3.up * (FlightUp * t - 0.5f * FlightGravity * t * t);

        // Built once, on his first getaway (it stays for round two).
        private void BuildEscapeRamp()
        {
            if (escapeRamp != null || escapeRoute.Length < 2) return;
            Vector3 end = escapeRoute[escapeRoute.Length - 1].position, before = escapeRoute[escapeRoute.Length - 2].position;
            Vector3 road = (end - before).Flatten().normalized;
            // Bent toward the map's edge (the Mudlands are centred on the world origin), only as far as keeps the ramp on
            // the road (its foot is about 2 m off the road's centre line at 15 degrees).
            Vector3 outward = end.Flatten();
            float bend = outward.sqrMagnitude > 1f ? Mathf.Clamp(Vector3.SignedAngle(road, outward, Vector3.up), -JumpBend, JumpBend) : 0f;
            Vector3 dir = Quaternion.Euler(0f, bend, 0f) * road;
            Vector3 lip = end - road * LipBeforeLine;
            var root = new GameObject("Clutch's Escape Ramp").transform;
            root.SetPositionAndRotation(Ground(lip - dir * (RampLength * 0.5f)), Quaternion.LookRotation(dir));
            MudArt.Part(root, "Model", Vector3.zero, Quaternion.identity, "clutch2_escape_ramp", k => MudModels.Build(k, MudModels.Kind.Ramp, 0, 1f));
            var surface = new GameObject("Ramp Surface");
            surface.transform.SetParent(root, false);
            surface.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            surface.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            surface.AddComponent<BoxCollider>().size = new Vector3(4f, 0.2f, 8.4f);
            escapeRamp = root;
        }

        private void UpdateGetaway(float dt)
        {
            if (escapeRoute.Length == 0) { Escape(); return; }
            escapeTimer += dt;
            runTime += dt;
            switch (run)
            {
                case Run.Climb: UpdateClimb(dt); return;
                case Run.Air: UpdateAir(dt); return;
            }
            // The last stretch: from 35 m out (the ramp is angled off the road, so he needs the room to curve onto it).
            if (run == Run.Road && escapeRamp != null && (getawayStop >= escapeRoute.Length - 1 || Flat(RampFoot - transform.position) < LineUpFrom))
            {
                run = Run.LineUp;
                runTime = 0f;
                committed = false;
            }
            if (run == Run.LineUp) { UpdateLineUp(dt); return; }

            // A wheelie off the line, then flat out along the causeway, weaving, dropping barrels.
            Vector3 target = escapeRoute[Mathf.Min(getawayStop, escapeRoute.Length - 1)].position;
            Vector3 to = (target - transform.position).Flatten();
            if (to.magnitude < 3f)
            {
                getawayStop++;
                if (getawayStop >= escapeRoute.Length) { Escape(); return; } // no ramp (no route to build it on)
            }
            float speed = ChaseSpeed();
            Vector3 weave = Vector3.Cross(Vector3.up, to.normalized) * Mathf.Sin(escapeTimer * 1.6f) * 0.35f;
            Vector3 heading = (to.normalized + weave).normalized;
            transform.position = Ground(transform.position + heading * speed * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading), dt * 5f);
            if (escapeTimer > 2f && Time.time >= nextDrop)
            {
                nextDrop = Time.time + 3.5f;
                StartGesture(Gesture.Toss, 0.6f);
                DropBarrel(transform.position - transform.forward * 2.5f);
            }
            ChaseBar("RAM HIM before the ramp!");
        }

        // Off the line in a wheelie; then he dawdles (taunting) until you are in a car, and from there he rubber-bands:
        // flat out when you are close, easing off when you fall far behind, so the chase stays winnable but you have to
        // drive well (and dodge his barrels) to get alongside. The chase car tops out at 26 m/s (less in mud). Close up
        // he does 13, far behind 7, and if you've fallen way back he all but waits for you: always catchable, it just
        // takes a clean run (11-09: at 11-18 he always got away).
        private float ChaseSpeed()
        {
            if (escapeTimer < 1.2f) return 8f;
            DrunkCar chaser = DrunkDriving.Instance != null ? DrunkDriving.Instance.Car : null;
            if (chaser == null)
            {
                if (!taunted && escapeTimer > 2.5f)
                {
                    taunted = true;
                    Say("C'mon, slowpoke!", Line, 1.4f, 2.5f);
                    StartGesture(Gesture.Wave, 1.2f);
                }
                return 6f; // slow enough that the chug and the car's drop don't lose you the race
            }
            float behind = Flat(chaser.transform.position - transform.position);
            return behind > 60f ? 4f : Mathf.Lerp(13f, 7f, Mathf.InverseLerp(8f, 45f, behind));
        }

        private void ChaseBar(string inCar) => ChaseBar(inCar, RouteLeft());

        private void ChaseBar(string inCar, float left)
        {
            bool driving = DrunkDriving.Instance != null && DrunkDriving.Instance.InCar;
            MudHud.Chase(driving ? inCar : "HE'S GETTING AWAY!  Hold F and RAM HIM!", left);
        }

        // The last stretch: no more weaving or barrels; he curves onto the ramp's centre line and, from 12 m out, guns it.
        private void UpdateLineUp(float dt)
        {
            Vector3 dir = JumpDir, side = Vector3.Cross(Vector3.up, dir);
            Vector3 offset = (transform.position - RampFoot).Flatten();
            float along = Vector3.Dot(offset, dir), lateral = Vector3.Dot(offset, side);
            if (along >= -0.25f) { BeginClimb(along, lateral); return; }
            if (!committed && along > -CommitAt)
            {
                committed = true;
                gesture = Gesture.None;
                Sfx.PlayAt("rev", transform.position, 1f, 1.35f, 120f);
                engineBlast = 1f;
                Face?.Show(Mood.Smug, 2f);
            }
            // Pursue a point on the centre line a little ahead of him (never past the foot): a smooth curve onto it.
            float ahead = Mathf.Min(along + Mathf.Max(6f, -along * 0.5f), 0f);
            Vector3 heading = (RampFoot + dir * ahead - transform.position).Flatten();
            heading = heading.sqrMagnitude > 0.01f ? heading.normalized : dir;
            float speed = committed ? Mathf.Lerp(Mathf.Max(ChaseSpeed(), 12f), RampSpeed, Mathf.InverseLerp(-CommitAt, -3f, along)) : ChaseSpeed();
            transform.position = Ground(transform.position + heading * speed * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading), dt * 8f);
            // The bar runs out at the lip.
            ChaseBar(committed ? "HE'S GOING FOR THE RAMP!" : "RAM HIM before the ramp!", Mathf.Min(RouteLeft(), Mathf.Clamp01((RampLength - along) / Mathf.Max(1f, RouteLength()))));
        }

        private void BeginClimb(float along, float lateral)
        {
            run = Run.Climb;
            runTime = 0f;
            rampZ = Mathf.Clamp(along - RampLength * 0.5f, -RampLength * 0.5f, RampLength * 0.5f);
            rampSide = Mathf.Clamp(lateral, -1.5f, 1.5f);
            if (!committed) { committed = true; engineBlast = 1f; }
        }

        // Up the planks at 22 m/s: on the slope itself, drifting onto the centre line, square to the ramp.
        private void UpdateClimb(float dt)
        {
            rampZ += RampSpeed * 0.95f * dt; // cos 18 degrees: the slope is a little longer than its run
            rampSide = Mathf.MoveTowards(rampSide, 0f, dt * 5f);
            transform.position = OnRamp(Mathf.Min(rampZ, RampLength * 0.5f), rampSide);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(JumpDir), 1f - Mathf.Exp(-14f * dt));
            ChaseBar("HE'S GOING FOR THE RAMP!", Mathf.Clamp01((RampLength * 0.5f - rampZ) / Mathf.Max(1f, RouteLength())));
            if (rampZ >= RampLength * 0.5f) Launch();
        }

        // Off the lip: over the County Line and away (unless you rammed him first).
        private void Launch()
        {
            run = Run.Air;
            runTime = 0f;
            waved = false;
            escapeFrom = lastFlight = transform.position;
            transform.rotation = Quaternion.LookRotation(JumpDir);
            Say("WAHOOO!", Line, 1.2f, 5f);
            Face?.Show(Mood.Laugh, 2.5f);
            Sfx.PlayAt("rev", transform.position, 1f, 1.5f, 150f);
            Sfx.PlayAt("car_drop", transform.position, 0.7f, 0.8f, 60f);
            engineBlast = 1f;
            CameraShake.Add(0.3f);
            Dust(transform.position - JumpDir * 1.5f, 35, 1.1f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, transform.position, -JumpDir + Vector3.up * 0.4f, 12, 0.08f, 6f, 30f, Nitro);
            MudHud.Shout("HE'S JUMPING THE COUNTY LINE!", new Color(1f, 0.5f, 0.3f), 2.2f);
            // Slow motion off the lip, if you're close enough to see it.
            slowJump = Target != null && Flat(Target.position - transform.position) < 90f;
        }

        private void UpdateAir(float dt)
        {
            float t = runTime;
            if (slowJump)
            {
                SetSlowMotion(t < 0.4f ? 0.35f : Mathf.Lerp(0.35f, 1f, (t - 0.4f) / 0.4f));
                if (t >= 0.8f) { SetSlowMotion(1f); slowJump = false; }
            }
            if (!waved && t >= 1f)
            {
                waved = true;
                const string bye = "SO LONG, SUCKER!";
                DialogueUi.Instance.Subtitle("Clutch McCheddar", bye, 2.5f);
                Say(bye, Line, 1.8f, 6f);
                Sfx.PlayAt("rev", transform.position, 1f, 1.6f, 200f);
                engineBlast = 1f;
            }
            Vector3 next = FlightAt(t);
            // Gone over the edge of the world: into the ridge's treeline (or anything else in the way), off the end of
            // the terrain, or simply far enough.
            if (t >= FlightMax || t > 0.15f && FlightBlocked(lastFlight, next) || t > TreelineCheckFrom && Clearance(next) < TreelineClearance)
            {
                Vanish(lastFlight);
                return;
            }
            transform.position = lastFlight = next;
            transform.rotation = Quaternion.LookRotation(JumpDir);
        }

        // Anything solid between here and there (not creatures, the car or himself).
        private static bool FlightBlocked(Vector3 from, Vector3 to)
        {
            Vector3 move = to - from;
            float length = move.magnitude;
            if (length < 1e-4f) return false;
            int count = Physics.SphereCastNonAlloc(from + Vector3.up * 1.2f * Size, 1.1f * Size, move / length, FlightHits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = FlightHits[i].collider;
                if (hit.attachedRigidbody != null || hit is CharacterController || hit.GetComponentInParent<Health>() != null) continue;
                return true;
            }
            return false;
        }

        // How high he is over the land under him (the terrain itself, not trees or props); off the end of the map, where
        // there is no land, counts as no height at all.
        private static float Clearance(Vector3 at)
        {
            int count = Physics.RaycastNonAlloc(at, Vector3.down, FlightHits, 300f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
                if ((FlightHits[i].collider is MeshCollider || FlightHits[i].collider is TerrainCollider) && FlightHits[i].collider.attachedRigidbody == null)
                    best = Mathf.Min(best, FlightHits[i].distance);
            return best < float.MaxValue ? best : float.MinValue;
        }

        // The twinkle where he vanished, a ding, and he's out of the county.
        private void Vanish(Vector3 at)
        {
            SpawnTwinkle(at + Vector3.up * 1.2f);
            Sfx.Play("item_pickup", 0.8f, 1.9f);
            Escape();
        }

        // ---------- The twinkle ----------

        private Transform twinkle;
        private LineRenderer[] twinkleRays;
        private float twinkleAge;
        private const float TwinkleLife = 0.8f;

        // A four-point star (and four shorter diagonals) that pops, spins and shrinks away.
        private void SpawnTwinkle(Vector3 at)
        {
            ClearTwinkle();
            twinkle = new GameObject("Getaway Twinkle").transform;
            twinkle.position = at;
            twinkle.localScale = Vector3.zero;
            twinkleAge = 0f;
            Material glow = EffectMaterials.Additive(EffectMaterials.Look.Glow);
            var widths = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));
            twinkleRays = new LineRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                var ray = new GameObject("Ray").AddComponent<LineRenderer>();
                ray.transform.SetParent(twinkle, false);
                ray.useWorldSpace = false;
                ray.sharedMaterial = glow;
                ray.shadowCastingMode = ShadowCastingMode.Off;
                ray.receiveShadows = false;
                float length = i < 2 ? 1f : 0.45f;
                Vector3 along = Quaternion.Euler(0f, 0f, i < 2 ? i * 90f : 45f + (i - 2) * 90f) * Vector3.up * length;
                ray.positionCount = 3;
                ray.SetPositions(new[] { -along, Vector3.zero, along });
                ray.widthCurve = widths;
                ray.startColor = ray.endColor = i < 2 ? new Color(1f, 0.95f, 0.75f) : new Color(1f, 0.8f, 0.4f);
                twinkleRays[i] = ray;
            }
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at, Vector3.zero, 16, 0.3f, 7f, 89f, Gold);
        }

        private void UpdateTwinkle(float dt)
        {
            if (twinkle == null) return;
            twinkleAge += dt;
            if (twinkleAge >= TwinkleLife) { ClearTwinkle(); return; }
            float k = twinkleAge / TwinkleLife;
            float pop = k < 0.2f ? Mathf.SmoothStep(0f, 1.2f, k / 0.2f) : Mathf.Lerp(1.2f, 0f, Mathf.SmoothStep(0f, 1f, (k - 0.2f) / 0.8f));
            // Sized by distance, so it reads from wherever you watched him go.
            Camera cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : PlayerPosition;
            float size = pop * Mathf.Max(2.5f, Vector3.Distance(eye, twinkle.position) * 0.05f);
            twinkle.localScale = Vector3.one * size;
            twinkle.rotation = Quaternion.LookRotation(twinkle.position - eye) * Quaternion.Euler(0f, 0f, twinkleAge * 220f);
            for (int i = 0; i < twinkleRays.Length; i++) twinkleRays[i].widthMultiplier = size * (i < 2 ? 0.16f : 0.1f);
        }

        private void ClearTwinkle()
        {
            if (twinkle != null) Destroy(twinkle.gameObject);
            twinkle = null;
        }

        private float RouteLength()
        {
            float total = 0f;
            for (int i = 1; i < escapeRoute.Length; i++) total += Flat(escapeRoute[i].position - escapeRoute[i - 1].position);
            return total;
        }

        private float RouteLeft()
        {
            if (escapeRoute.Length == 0) return 0f;
            float total = RouteLength(), remaining = Flat(escapeRoute[Mathf.Min(getawayStop, escapeRoute.Length - 1)].position - transform.position);
            for (int i = getawayStop + 1; i < escapeRoute.Length; i++) remaining += Flat(escapeRoute[i].position - escapeRoute[i - 1].position);
            return total > 0f ? Mathf.Clamp01(remaining / total) : 0f;
        }

        private static void DropBarrel(Vector3 at)
        {
            var go = new GameObject("Oil Barrel");
            go.transform.position = Ground(at);
            MudArt.Part(go.transform, "Model", Vector3.up * 0.45f, Quaternion.identity, "kong_barrel_red", RollingBarrel.Mesh(true));
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.45f, 0f);
            box.size = new Vector3(0.8f, 0.9f, 0.8f);
            go.AddComponent<Destructible>().Configure(Destructible.Substance.Metal, 15f, true, 3.5f, 20f);
            Destroy(go, 30f);
        }

        private void Escape()
        {
            chaseRunning = false;
            // The leash stays on you this frame too (the next frame's leash check runs before TickCombat moves it).
            Home = Target != null && Flat(Target.position - savedHome) > ArenaRadius ? Target.position : savedHome;
            Enter(State.Escaped);
            escaped = true;
            awayFromLot = true;
            run = Run.Road;
            if (slowJump || slowMo) SetSlowMotion(1f);
            slowJump = false;
            ExhaustFlames(false, false);
            transform.position = Ground(savedHome + (savedHome - (escapeRoute.Length > 0 ? escapeRoute[0].position : savedHome)).Flatten().normalized * 70f);
            transform.rotation = Quaternion.LookRotation((savedHome - transform.position).Flatten().sqrMagnitude > 0.01f ? (savedHome - transform.position).Flatten() : Vector3.forward);
            // Out of sight behind the roadhouse: no tail-light streak across the map, no blend from the air.
            if (tailTrail != null) tailTrail.Clear();
            SnapRig();
            // He got away: phase 3's health comes back.
            Health.Invulnerable = false;
            float target = Health.Max * PhaseThree;
            if (Health.Current < target) Health.Heal(target - Health.Current);
            MudHud.Toast("He got away... and healed up. Here he comes again!", new Color(1f, 0.6f, 0.4f), 3.5f);
            var driving = DrunkDriving.Instance;
            if (driving != null) driving.FreeRides = false;
        }

        private void ReturnToLot()
        {
            AgentUtil.Reenable(Agent, 30f);
            Sfx.PlayAt("rev", transform.position, 1f, 1f, 100f);
            Say("ROUND TWO!", Line, 1.6f, 5f);
            Enter(State.Returning);
        }

        private void Caught()
        {
            if (state == State.Caught || IsDead) return;
            chaseRunning = false;
            Home = Target != null ? Target.position : savedHome; // not the lot: see TickCombat
            Enter(State.Caught);
            MudHud.Shout("GOTCHA!", new Color(1f, 0.85f, 0.35f), 2f);
            Face?.Show(Mood.Shock, 3f);
            var driving = DrunkDriving.Instance;
            if (driving != null) driving.FreeRides = false;
            StartCoroutine(OverTheHandlebars());
        }

        // Rammed: the chopper stands on its nose and he sails over the handlebars, arms and legs everywhere; the bike
        // cartwheels off on its own; he lands face down in the mud and slides to a stop. That's that.
        private IEnumerator OverTheHandlebars()
        {
            ExhaustFlames(false, false);
            Vector3 heading = transform.forward;
            // The stoppie.
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                transform.position = Ground(transform.position + heading * Mathf.Lerp(10f, 2f, t / 0.25f) * Time.deltaTime);
                yield return null;
            }
            // The bike goes its own way.
            DetachBike();
            Transform wreck = bike;
            Vector3 bikeFrom = wreck.position;
            Quaternion bikeTurn = wreck.rotation;
            Vector3 bikeTo = Ground(bikeFrom + heading * 4.5f + Vector3.Cross(Vector3.up, heading) * 1.2f);
            flightFrom = transform.position;
            flightTo = Ground(flightFrom + heading * 9f);
            flightTime = 0f;
            Sfx.PlayAt("car_crash", transform.position, 1f, 0.7f, 70f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                flightTime = t;
                float k = Mathf.Clamp01(t / 1.2f);
                if (t < 1.2f) transform.position = Vector3.Lerp(flightFrom, flightTo, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 5f;
                else transform.position = Ground(flightTo + heading * (t - 1.2f) * 4f); // face down, sliding through the mud
                if (t >= 1.2f && t - Time.deltaTime < 1.2f)
                {
                    Dust(flightTo, 50, 1.2f);
                    Sfx.PlayAt("mud_splat", flightTo, 1f, 0.5f, 60f);
                    CameraShake.Add(0.5f);
                    MudZone.Spawn(flightTo, 2f, 8f);
                }
                if (wreck != null)
                {
                    float b = Mathf.Clamp01(t / 1.1f);
                    wreck.position = Vector3.Lerp(bikeFrom, bikeTo, b) + Vector3.up * (Mathf.Sin(b * Mathf.PI) * 1.4f + 0.42f * b);
                    wreck.rotation = Quaternion.AngleAxis(b * 360f, Vector3.Cross(Vector3.up, heading)) * Quaternion.AngleAxis(Mathf.SmoothStep(0f, 80f, b), heading) * bikeTurn;
                    if (b >= 1f && Random.value < 0.3f) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, wreck.position + Vector3.up * 0.4f, Vector3.up, 1, 0.8f, 0.8f, 30f, new Color(0.4f, 0.4f, 0.4f, 0.5f));
                }
                yield return null;
            }
            flightTime = 1.5f;
            Health.Invulnerable = false;
            Health.TakeDamage(Health.Current + 1f, Target != null ? Target.gameObject : null);
        }

        // The chopper leaves him (over the handlebars): it becomes a wreck in the world, the landing gear still on it.
        private void DetachBike()
        {
            if (bikeDetached) return;
            bikeDetached = true;
            bike.SetParent(null, true);
            if (headlight != null) headlight.intensity = 1f;
            tailTrail.emitting = false;
            Destroy(bike.gameObject, 120f);
        }

        // ---------- Damage and the car ----------

        protected override void OnBossHit(float amount, GameObject source, Vector3 away)
        {
            // At 15% he makes a run for it (again, if he got away last time and came back).
            if (state != State.Getaway && state != State.Caught && Health.Normalized <= EscapeAt) { StartGetaway(); return; }
            if (state == State.Ram && IsFullCharge(amount, source)) WipeOut("WHOA!");
        }

        public override void OnCarApproaching(DrunkCar car, float secondsAway) { }

        public override VehicleResponse OnVehicleHit(VehicleHit hit)
        {
            if (Airborne) return VehicleResponse.Bounce; // over the County Line: too late
            if (state == State.Getaway) Caught();
            return VehicleResponse.Explode;
        }

        public override float OnCarBlast(CarBlastInfo blast)
        {
            if (Airborne) return 0f;
            if (state == State.Getaway) { Caught(); return 0f; }
            if (state != State.Caught && state != State.Jump && state != State.WipeOut) WipeOut("MY PAINT JOB!");
            return blast.Damage;
        }

        protected override void OnReset()
        {
            foreach (GameObject member in gang) if (member != null) Destroy(member);
            gang.Clear();
            chaseRunning = false;
            escaped = false;
            awayFromLot = false;
            run = Run.Road;
            if (slowJump || slowMo) SetSlowMotion(1f);
            slowJump = false;
            Home = savedHome;
            Health.Invulnerable = false;
            DamageTakenMultiplier = 1f;
            ExhaustFlames(false, false);
            if (bikeOffset != Vector3.zero || bikeYaw != 0f) Remount();
            AgentUtil.Reenable(Agent, 12f);
            var driving = DrunkDriving.Instance;
            if (driving != null) driving.FreeRides = false;
            chainOut = false;
            nitroDone = false;
            Enter(State.Circle);
        }

        protected override void OnMudBossDeath()
        {
            if (engine != null) engine.Level = 0f;
            ExhaustFlames(false, false);
            SetSlowMotion(1f);
            // His aviators fly off (they're the trophy).
            if (!CampSave.IsPlaced(TrophyId)) TrophyPickup.Create(TrophyId, DropSpot(transform.position + transform.right * 2.5f));
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, glasses.position, Vector3.up, 6, 0.06f, 3f, 60f, Gold);
            glasses.gameObject.SetActive(false);
            toothpick.gameObject.SetActive(false);
            foreach (GameObject member in gang)
                if (member != null) Emote.Show(member.transform, "SCATTER!", new Color(1f, 0.6f, 0.4f), 1.6f, 2f, 3f);
            foreach (GameObject member in gang)
                if (member != null) Destroy(member, 2.5f);
            var driving = DrunkDriving.Instance;
            if (driving != null) driving.FreeRides = false;
            deathFromBike = !bikeDetached;
        }

        private bool deathFromBike;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            ClearTwinkle();
            if (slowMo && Time.timeScale > 0f) Time.timeScale = 1f;
        }

        // =====================================================================================================
        // Animation
        // =====================================================================================================

        protected override void AnimateBoss(float dt) => Animate(dt);

        // Puts the rig straight into its pose (after a jump in position: the entrance's cuts, a skip).
        private void SnapRig()
        {
            posed = false;
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;
            speedNow = yawRate = 0f;
            Animate(0f);
        }

        private void Animate(float dt)
        {
            lastDt = dt;
            UpdateTwinkle(dt);
            // How he's moving: measured from the root, so it works for the agent, the entrance and the getaway alike.
            Vector3 moved = (transform.position - lastPosition).Flatten();
            float yaw = transform.eulerAngles.y;
            if (dt > 1e-5f)
            {
                bool jumped = moved.magnitude > 6f;
                float k = 1f - Mathf.Exp(-10f * dt);
                speedNow = Mathf.Lerp(speedNow, jumped ? speedNow : moved.magnitude / dt, k);
                yawRate = Mathf.Lerp(yawRate, jumped ? 0f : Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -400f, 400f), k);
            }
            lastPosition = transform.position;
            lastYaw = yaw;
            engineBlast = Mathf.MoveTowards(engineBlast, 0f, dt * 1.2f);

            if (!bikeDetached)
            {
                PoseBike(dt);
                ApplyBike();
            }
            lookYawLimit = state == State.Rooster || state == State.Getaway || act == Act.Slide ? 85f : 60f;
            PoseNow(RiderPose(), RiderRate(), dt, !posed);
            AnimateChain();
            StepJiggles(dt);
            Lights();
        }

        // ---------- The bike ----------

        private void PoseBike(float dt)
        {
            // Riding: it leans into turns as a bike must (lean = atan(v * turn rate / g)), steers a touch, rolls.
            float lean = Mathf.Clamp(Mathf.Atan2(speedNow * yawRate * Mathf.Deg2Rad, 9.81f) * Mathf.Rad2Deg, -40f, 40f);
            float pitch = 0f, yawOff = 0f, lift = 0f, steerTo = Mathf.Clamp(yawRate * 0.05f, -18f, 18f), rate = 8f;
            float frontSpeed = speedNow, rearSpeed = speedNow;
            Vector3 offset = Vector3.zero;
            bool direct = false; // follow the targets exactly (scripted curves)
            float t = stateTime;
            if (act != Act.Fight)
            {
                switch (act)
                {
                    case Act.Ride:
                        lean += -16f * slideProgress; // the flick into the slide
                        break;
                    case Act.Slide:
                    {
                        // Laid over toward the camera (his left), most of the way through, coming up as he stops;
                        // opposite lock on the bars; the back wheel locked, the front still turning.
                        float s = slideProgress;
                        lean = s < 0.7f ? -(18f + 37f * Mathf.SmoothStep(0f, 1f, s / 0.25f)) : Mathf.Lerp(-55f, -38f, (s - 0.7f) / 0.3f);
                        steerTo = 28f * Mathf.SmoothStep(0f, 1f, s / 0.2f);
                        rearSpeed = 0f;
                        frontSpeed *= 0.4f;
                        rate = 14f;
                        break;
                    }
                    case Act.Parked:
                        lean = Mathf.Lerp(-38f, -5f, Mathf.SmoothStep(0f, 1f, (actTime - 0.15f) / 0.6f));
                        steerTo = Mathf.Lerp(28f, 6f, actTime / 1.1f);
                        rate = 12f;
                        break;
                    case Act.Glasses:
                        lean = -5f;
                        steerTo = 6f;
                        break;
                    case Act.Fist:
                        lean = -4f;
                        steerTo = 6f;
                        rearSpeed = actTime < 1.4f ? 28f : 0f; // the big rev spins the back wheel
                        break;
                }
            }
            else if (InPhaseShift) { lean = -3f; rearSpeed = 6f; }
            else switch (state)
            {
                case State.Line:
                    lean = 0f;
                    pitch = Mathf.Sin(t * 22f) * 0.6f;
                    rearSpeed = 25f; // a burnout on the spot
                    break;
                case State.Ram:
                    pitch = t < 0.4f ? 14f * Mathf.Sin(t / 0.4f * Mathf.PI) : 0f; // launches with the front up
                    steerTo = 0f;
                    break;
                case State.Donuts:
                    lean = -26f;
                    steerTo = 24f; // opposite lock
                    rearSpeed = 18f;
                    break;
                case State.Rooster:
                    lean = 0f;
                    pitch = -2f;
                    rearSpeed = t < 1.3f ? 30f : 0f;
                    break;
                case State.Gang:
                case State.Rally:
                    lean = -3f;
                    rearSpeed = state == State.Rally ? 20f : 0f;
                    break;
                case State.Jump:
                {
                    float k = Mathf.Clamp01(t / 1.2f);
                    pitch = Mathf.Lerp(18f, -12f, k);
                    lean = Mathf.Sin(k * Mathf.PI * 2f) * 10f;
                    rearSpeed = 20f;
                    break;
                }
                case State.WipeOut:
                {
                    // Down on its left side and skidding on (on its bars and bags), then heaved back up.
                    float fall = Mathf.SmoothStep(0f, 1f, t / 0.45f), rise = Mathf.SmoothStep(0f, 1f, (t - 2.3f) / 0.45f);
                    float slideOut = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.6f), 2f);
                    lean = -85f * fall * (1f - rise);
                    lift = 0.25f * fall * (1f - rise);
                    offset = wipeBikeSlide * slideOut;
                    yawOff = 50f * slideOut;
                    frontSpeed = 0f;
                    rearSpeed = Mathf.Max(0f, 14f - t * 8f);
                    steerTo = -30f * fall * (1f - rise);
                    direct = true;
                    break;
                }
                case State.Nitro:
                    lean = -2f;
                    pitch = t > 0.6f ? 22f * Mathf.Sin(Mathf.Clamp01((t - 0.6f) / 0.9f) * Mathf.PI) : 0f;
                    rearSpeed = t > 0.6f ? 30f : 0f;
                    break;
                case State.Getaway when run == Run.Climb:
                    pitch = 18f; // square on the planks
                    lean = 0f;
                    steerTo = 0f;
                    rearSpeed = 30f;
                    rate = 18f;
                    break;
                case State.Getaway when run == Run.Air:
                {
                    // The nose follows the arc; at the top a whip: laid over and kicked sideways, then straightened.
                    float rise = FlightUp - FlightGravity * runTime;
                    pitch = Mathf.Clamp(Mathf.Atan2(rise, FlightForward) * Mathf.Rad2Deg * 0.75f, -22f, 26f);
                    float whip = Mathf.Sin(Mathf.Clamp01((runTime - 0.9f) / 1.1f) * Mathf.PI);
                    lean = -38f * whip;
                    yawOff = 28f * whip;
                    steerTo = -14f * whip;
                    frontSpeed = 6f;
                    rearSpeed = 32f;
                    rate = 12f;
                    break;
                }
                case State.Getaway when run == Run.LineUp:
                    pitch = committed ? 4f : 0f; // weight back, the front light as he guns it
                    rearSpeed = committed ? 30f : speedNow;
                    break;
                case State.Getaway:
                    pitch = escapeTimer < 1f ? 30f * Mathf.SmoothStep(0f, 1f, escapeTimer / 0.25f) : Mathf.Lerp(30f, 0f, (escapeTimer - 1f) / 0.4f);
                    break;
                case State.Caught:
                    pitch = -30f * Mathf.SmoothStep(0f, 1f, t / 0.22f); // a stoppie
                    rate = 20f;
                    break;
            }
            if (landedAt > 0f && Time.time - landedAt < 0.4f) lift -= 0.12f * Mathf.Sin((Time.time - landedAt) / 0.4f * Mathf.PI); // the landing squash
            float blend = direct ? 1f : 1f - Mathf.Exp(-rate * dt);
            if (!posed) blend = 1f;
            bikeLean = Mathf.Lerp(bikeLean, lean, blend);
            bikePitch = Mathf.Lerp(bikePitch, pitch, blend);
            bikeYaw = Mathf.Lerp(bikeYaw, yawOff, blend);
            bikeLift = Mathf.Lerp(bikeLift, lift, blend);
            bikeOffset = Vector3.Lerp(bikeOffset, offset, blend);
            steer = Mathf.Lerp(steer, steerTo, 1f - Mathf.Exp(-10f * dt));
            // The lift fans: always turning over, faster with speed; the back one howls on a burnout or a rev.
            frontRoll = Mathf.Repeat(frontRoll + (FanIdle + frontSpeed * FanPerSpeed) * dt, 360f);
            rearRoll = Mathf.Repeat(rearRoll + (FanIdle + rearSpeed * FanPerSpeed) * dt, 360f);
            // The engine shakes the whole bike when it's standing still (and hard when he guns it).
            bool idling = speedNow < 2f && state != State.WipeOut;
            bikeShake = Mathf.MoveTowards(bikeShake, (idling ? 0.6f : 0.15f) + engineBlast * 2.2f, dt * 6f);
        }

        private void ApplyBike()
        {
            Quaternion turn = Quaternion.Euler(0f, bikeYaw, 0f), lean = Quaternion.Euler(0f, 0f, -bikeLean), pitch = Quaternion.Euler(-bikePitch, 0f, 0f);
            // Wheelies pivot on the back lift ring, stoppies on the front.
            Vector3 pivot = new Vector3(0f, 0f, bikePitch >= 0f ? RearAxle.z : FrontAxle.z);
            Vector3 pitched = pivot - pitch * pivot;
            // Laid over, the landing-gear ring's edge would dig in: it rises just enough to keep that edge on the
            // ground (and on its side it lies on the ring and the bags). Upright, it bobs gently on its lift.
            float leanRad = Mathf.Abs(bikeLean) * Mathf.Deg2Rad;
            float tyre = Mathf.Max(0f, Hoverbikes.Clutch.SideReach * Mathf.Sin(leanRad) - Hoverbikes.Clutch.SideClearance * Mathf.Cos(leanRad));
            float bob = IsDead || state == State.WipeOut ? 0f : (Mathf.Sin(Time.time * 2.6f) * 0.5f + 0.5f) * 0.04f * Mathf.Clamp01(1f - leanRad);
            float n = Time.time * 23f;
            Quaternion shake = Quaternion.Euler((Mathf.PerlinNoise(n, 0.3f) - 0.5f) * bikeShake, 0f, (Mathf.PerlinNoise(0.7f, n) - 0.5f) * bikeShake);
            bike.localRotation = turn * lean * pitch * shake;
            bike.localPosition = bikeOffset + turn * (lean * pitched + Vector3.up * (tyre + bikeLift + bob));
            frontEnd.localRotation = Quaternion.AngleAxis(steer, ForkAxis);
            frontSpin.localRotation = Quaternion.Euler(0f, frontRoll, 0f);
            if (rearFan != null) rearFan.localRotation = Quaternion.Euler(0f, rearRoll, 0f); // gone if the landing gear was picked up during his fall
        }

        // A point on the bike, in his Visual's space (wherever the bike is).
        private Vector3 B(Vector3 local) => Visual.InverseTransformPoint(bike.TransformPoint(local));
        private Quaternion BikeTurn => Quaternion.Inverse(Visual.rotation) * bike.rotation;
        private Vector3 InVisualPoint(Transform t) => Visual.InverseTransformPoint(t.position);

        private void Lights()
        {
            if (headlight != null && !bikeDetached)
            {
                float beam = 3f;
                if (act == Act.Ride || act == Act.Slide) beam = 6f;
                else if (state == State.Line && act == Act.Fight) beam = Mathf.Repeat(stateTime, 0.2f) < 0.1f ? 8f : 2f; // flashing his high beam
                else if (state == State.Ram || state == State.Getaway) beam = 6f;
                headlight.intensity = Mathf.Lerp(headlight.intensity, beam, 0.5f);
            }
            bool streaking = !bikeDetached && (act == Act.Slide || speedNow > 15f && (act == Act.Ride || act == Act.Fight));
            if (tailTrail != null && tailTrail.emitting != streaking) tailTrail.emitting = streaking;
            bool nitro = nitroDone && Stage == 3 && act == Act.Fight;
            if (underglow != null)
            {
                underglow.color = nitro ? Nitro : Hoverbikes.Lift;
                underglow.intensity = bikeDetached || IsDead ? 0f : nitro ? 2.4f + Mathf.Sin(Time.time * 13f) * 0.6f : 0.9f;
            }
            if (nitroCap != null)
            {
                bool open = nitroDone || state == State.Nitro && stateTime > 0.25f;
                nitroCap.localRotation = Quaternion.Slerp(nitroCap.localRotation, Quaternion.Euler(open ? -115f : 0f, 0f, 0f), 0.35f);
            }
        }

        // ---------- The chain ----------

        private void AnimateChain()
        {
            bool shift = InPhaseShift && PhaseShiftElapsed > 0.55f;
            bool twirl = act == Act.Fight && (state == State.Whip && stateTime < 0.8f || state == State.Donuts && stateTime > 0.6f || shift && PhaseShiftElapsed < 1.1f);
            bool crack = act == Act.Fight && state == State.Whip && stateTime >= 0.8f && stateTime < 1.15f;
            bool show = act == Act.Fight && (chainOut || twirl || crack || state == State.Whip || state == State.Donuts) && state != State.Caught;
            if (chainHeld.gameObject.activeSelf != show) chainHeld.gameObject.SetActive(show);
            if (!show) return;
            Vector3 dir;
            if (twirl)
            {
                float a = Time.time * 14f;
                dir = Visual.rotation * new Vector3(Mathf.Cos(a), -0.2f, Mathf.Sin(a));
            }
            else if (crack)
            {
                Vector3 to = (PlayerPosition - transform.position).Flatten();
                dir = (to.sqrMagnitude > 0.01f ? to.normalized : transform.forward) + Vector3.down * 0.15f;
            }
            else dir = Vector3.down - transform.forward * Mathf.Clamp(speedNow * 0.04f, 0f, 1.2f) + transform.right * Mathf.Sin(Time.time * 3f) * 0.1f;
            chainHeld.rotation = Quaternion.FromToRotation(Vector3.down, dir.normalized);
            // Swinging, it's at full length; just hanging from his fist it's mostly wrapped round it.
            chainHeld.localScale = Vector3.Lerp(chainHeld.localScale, twirl || crack ? Vector3.one : new Vector3(1f, 0.4f, 1f), 0.3f);
        }

        // ---------- The rider ----------

        private float RiderRate()
        {
            if (act == Act.Slide) return 14f;
            if (state == State.WipeOut || state == State.Caught || state == State.Jump) return 20f;
            if (state == State.Getaway && run == Run.Air) return 14f;
            return 10f;
        }

        private Pose RiderPose()
        {
            switch (act)
            {
                case Act.Ride: return Ride(0.45f + 0.4f * slideProgress);
                case Act.Slide: return SlidePose();
                case Act.Parked: return ParkedPose(actTime);
                case Act.Glasses: return GlassesPose(actTime);
                case Act.Fist: return FistPose(actTime);
            }
            if (state == State.Caught) return flightTime >= 0f ? Flight(flightTime) : Lunge(stateTime);
            if (state == State.WipeOut) return WipeOutPose(stateTime);
            if (InPhaseShift) return ChainDraw(PhaseShiftElapsed);
            float t = stateTime;
            Pose p;
            switch (state)
            {
                case State.Line:
                    p = FeetDown(Ride(0.85f), 1f, 1f);
                    p.Hip += Vector3.up * Mathf.Sin(t * 30f) * 0.01f;
                    return p;
                case State.Ram: return Ride(1f);
                case State.Donuts:
                {
                    p = Ride(0.5f);
                    p.FootL = new Vector3(-0.78f, Ankle, 0.5f); // the inside boot planted, pivoting
                    p.FootLRot = Quaternion.LookRotation(new Vector3(-0.4f, 0f, 1f));
                    if (t > 0.6f) p = Overhead(p, 1f);
                    return p;
                }
                case State.Rooster:
                    p = Ride(0.2f);
                    p.Spine = Quaternion.Euler(0f, 35f, 0f) * p.Spine; // twisting round to look back
                    return WithGesture(p);
                case State.Gang:
                    p = WithGesture(FeetDown(Ride(0.2f), 1f, 1f));
                    p = PumpRight(p, Mathf.Abs(Mathf.Sin(t * 9f)));
                    return p;
                case State.Rally:
                    p = FeetDown(Ride(0.25f), 1f, 1f);
                    return PumpRight(p, Mathf.Abs(Mathf.Sin(t * 8f)));
                case State.Nitro: return NitroPose(t);
                case State.Jump: return JumpPose(t);
                case State.Whip:
                    p = Ride(0.3f, 0.5f);
                    if (t < 0.8f) return Overhead(p, Mathf.Clamp01(t / 0.2f));
                    if (t < 1.15f) return Crack(p, (t - 0.8f) / 0.35f);
                    return p;
                case State.Getaway:
                    if (run == Run.Air) return FlightPose(runTime); // over the County Line
                    if (run == Run.Climb) return Ride(0.5f, Mathf.SmoothStep(0f, 1f, runTime / 0.3f) * 0.6f); // up on the pegs
                    if (run == Run.LineUp && committed) return Ride(0.9f); // tucked over the tank
                    return WithGesture(Ride(escapeTimer < 1f ? 0.1f : 0.7f));
                default:
                {
                    float land = landedAt > 0f ? Mathf.Clamp01(1f - (Time.time - landedAt) / 0.35f) : 0f;
                    p = WithGesture(Ride(0.3f + land * 0.6f));
                    p.Hip -= Vector3.up * land * 0.1f;
                    return p;
                }
            }
        }

        // In the saddle: hips on the seat, boots on the pegs, fists round the grips. crouch 0 = sitting back
        // chopper-style, 1 = tucked over the tank; standUp lifts him onto the pegs.
        private Pose Ride(float crouch, float standUp = 0f)
        {
            Quaternion br = BikeTurn;
            var p = new Pose
            {
                Hip = B(HipOnSeat + new Vector3(0f, standUp * 0.3f, crouch * 0.06f + standUp * 0.12f)),
                HipRot = br * Quaternion.Euler(-6f + crouch * 22f + standUp * 14f, 0f, 0f),
                Spine = Quaternion.Euler(-4f + crouch * 20f, 0f, 0f),
                Head = Quaternion.Euler(-crouch * 32f - standUp * 10f, 0f, 0f),
            };
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Vector3 grip = InVisualPoint(i == 0 ? gripL : gripR);
                // Fingers wrap forward and down round the grip; the wrist sits just behind and above it.
                Vector3 fingers = br * new Vector3(0.1f * s, -0.6f, 0.75f);
                Vector3 wrist = grip - fingers.normalized * 0.085f + br * Vector3.up * 0.01f;
                Quaternion hand = Bone(fingers, br * Vector3.down);
                Vector3 ankle = B(new Vector3(PegAt.x * s, PegAt.y + Ankle, PegAt.z - 0.05f));
                Quaternion foot = br * Quaternion.Euler(8f, -4f * s, 0f);
                if (i == 0) { p.HandL = wrist; p.HandLRot = hand; p.FootL = ankle; p.FootLRot = foot; }
                else { p.HandR = wrist; p.HandRRot = hand; p.FootR = ankle; p.FootRRot = foot; }
            }
            return p;
        }

        // Both (or one) boots down on the ground beside the bike.
        private Pose FeetDown(Pose p, float left, float right)
        {
            Quaternion flat = Quaternion.Euler(0f, BikeTurn.eulerAngles.y, 0f);
            if (left > 0f)
            {
                p.FootL = Vector3.Lerp(p.FootL, flat * new Vector3(-0.52f, Ankle, 0.22f) + new Vector3(bikeOffset.x, 0f, bikeOffset.z), left);
                p.FootLRot = Quaternion.Slerp(p.FootLRot, flat * Quaternion.Euler(0f, -12f, 0f), left);
            }
            if (right > 0f)
            {
                p.FootR = Vector3.Lerp(p.FootR, flat * new Vector3(0.52f, Ankle, 0.22f) + new Vector3(bikeOffset.x, 0f, bikeOffset.z), right);
                p.FootRRot = Quaternion.Slerp(p.FootRRot, flat * Quaternion.Euler(0f, 12f, 0f), right);
            }
            return p;
        }

        private static Vector3 Chest(in Pose p) => p.Hip + p.HipRot * (SpineAt + p.Spine * new Vector3(0f, 0.42f, 0.04f));
        private static Vector3 Shoulder(in Pose p, float side) => p.Hip + p.HipRot * (SpineAt + p.Spine * new Vector3(ShoulderAt.x * side, ShoulderAt.y, ShoulderAt.z));
        private static Vector3 HeadPoint(in Pose p) => p.Hip + p.HipRot * (SpineAt + p.Spine * (NeckAt + p.Head * new Vector3(0f, 0.2f, 0.05f)));

        // The right fist up over his head, the chain whirling round (amount 0..1 from the grip).
        private Pose Overhead(Pose p, float amount)
        {
            Quaternion chest = p.HipRot * p.Spine;
            float a = Time.time * 14f;
            // 12-05 b3: 16 cm further out (chest x 0.04, was -0.12), his forearm clear of his ear
            // 12-06 rat pass: (0.2, 0.8), was (0.04, 0.72): his longer arm reaches up and out past his ear
            Vector3 up = Shoulder(p, 1f) + chest * new Vector3(0.2f, 0.8f, 0.05f) + Visual.InverseTransformDirection(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))) * 0.08f;
            p.HandR = Vector3.Lerp(p.HandR, up, amount);
            p.HandRRot = Quaternion.Slerp(p.HandRRot, Bone(Vector3.up, chest * Vector3.forward), amount);
            return p;
        }

        // The chain cracks out: the arm swings down and across toward the player.
        private Pose Crack(Pose p, float k)
        {
            Vector3 to = Visual.InverseTransformDirection((PlayerPosition - transform.position).Flatten());
            if (to.sqrMagnitude < 0.01f) to = Vector3.forward;
            to.Normalize();
            Vector3 shoulder = Shoulder(p, 1f);
            Vector3 from = shoulder + new Vector3(0.14f, 0.8f, 0f); // 12-06 rat pass: was up 0.7 and 0.78 (longer arms)
            Vector3 strike = shoulder + to * 0.88f + Vector3.down * 0.1f;
            float swing = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 2.5f));
            p.HandR = Vector3.Lerp(from, strike, swing);
            p.HandRRot = Bone(to + Vector3.down * 0.2f, Vector3.up);
            p.Spine = Quaternion.Euler(10f * swing, -20f * swing, 0f) * p.Spine;
            return p;
        }

        // A fist pumped at the sky (0..1 how high this beat).
        private Pose PumpRight(Pose p, float beat)
        {
            Quaternion chest = p.HipRot * p.Spine;
            p.HandR = Shoulder(p, 1f) + chest * new Vector3(0.24f, 0.62f + beat * 0.18f, 0.08f); // 12-06: (0.24, 0.62), was (0.1, 0.55)
            p.HandRRot = Bone(chest * Vector3.up, chest * Vector3.back);
            return p;
        }

        private Pose WithGesture(Pose p)
        {
            if (gesture == Gesture.None) return p;
            if (Time.time > gestureUntil) { gesture = Gesture.None; return p; }
            float age = Time.time - gestureStart;
            float w = Mathf.SmoothStep(0f, 1f, age / 0.2f) * Mathf.SmoothStep(0f, 1f, (gestureUntil - Time.time) / 0.25f);
            Quaternion chest = p.HipRot * p.Spine;
            switch (gesture)
            {
                case Gesture.Point:
                {
                    Vector3 shoulder = Shoulder(p, 1f);
                    Vector3 to = Visual.InverseTransformPoint(PlayerPosition + Vector3.up * 1.2f) - shoulder;
                    if (to.sqrMagnitude < 0.01f) to = Vector3.forward;
                    p.HandR = Vector3.Lerp(p.HandR, shoulder + to.normalized * 0.8f, w);
                    p.HandRRot = Quaternion.Slerp(p.HandRRot, Bone(to, Vector3.up), w);
                    break;
                }
                case Gesture.Beckon:
                {
                    // Palm up, fingers curling him toward you: "come on".
                    float curl = Mathf.Sin(age * 14f) * 0.5f + 0.5f;
                    Vector3 at = Shoulder(p, -1f) + chest * new Vector3(0.05f, -0.12f, 0.55f);
                    p.HandL = Vector3.Lerp(p.HandL, at, w);
                    p.HandLRot = Quaternion.Slerp(p.HandLRot, Bone(chest * new Vector3(0f, 0.3f + curl * 0.9f, 1f), chest * Vector3.up), w);
                    break;
                }
                case Gesture.Wave:
                {
                    Vector3 at = Shoulder(p, -1f) + chest * new Vector3(-0.15f + Mathf.Sin(age * 15f) * 0.1f, 0.55f, 0.05f);
                    p.HandL = Vector3.Lerp(p.HandL, at, w);
                    p.HandLRot = Quaternion.Slerp(p.HandLRot, Bone(chest * new Vector3(Mathf.Sin(age * 15f) * 0.4f, 1f, 0f), chest * Vector3.forward), w);
                    break;
                }
                case Gesture.FistPump:
                {
                    Pose pumped = PumpRight(p, Mathf.Abs(Mathf.Sin(age * 9f)));
                    p.HandR = Vector3.Lerp(p.HandR, pumped.HandR, w);
                    p.HandRRot = Quaternion.Slerp(p.HandRRot, pumped.HandRRot, w);
                    break;
                }
                case Gesture.Whistle:
                {
                    // Two fingers to his snout.
                    Vector3 at = HeadPoint(p) + chest * new Vector3(-0.04f, -0.12f, 0.42f);
                    p.HandL = Vector3.Lerp(p.HandL, at - chest * new Vector3(0f, 0.08f, 0.05f), w);
                    p.HandLRot = Quaternion.Slerp(p.HandLRot, Bone(chest * new Vector3(0f, 1f, 0.6f), chest * Vector3.back), w);
                    break;
                }
                case Gesture.Toss:
                {
                    // Swings a barrel off the back.
                    float k = Mathf.Clamp01(age / 0.6f);
                    Vector3 at = Shoulder(p, 1f) + chest * new Vector3(0.2f, Mathf.Lerp(-0.3f, 0.2f, k), Mathf.Lerp(0.1f, -0.65f, k));
                    p.HandR = Vector3.Lerp(p.HandR, at, w);
                    p.HandRRot = Quaternion.Slerp(p.HandRRot, Bone(chest * Vector3.back, chest * Vector3.down), w);
                    break;
                }
            }
            return p;
        }

        // ---------- The entrance's poses ----------

        // The Akira slide: down with the bike, his left boot out braking on the road, his head turning back to us.
        private Pose SlidePose()
        {
            float s = slideProgress;
            Pose p = Ride(0.55f);
            Quaternion flat = Quaternion.identity;
            Vector3 boot = flat * new Vector3(-0.9f, Ankle, 0.42f);
            float down = Mathf.SmoothStep(0f, 1f, s / 0.15f);
            p.FootL = Vector3.Lerp(p.FootL, boot, down);
            p.FootLRot = Quaternion.Slerp(p.FootLRot, Quaternion.LookRotation(new Vector3(-0.35f, 0.25f, 1f)), down);
            // His upper body stays a little more upright than the bike.
            p.Spine = Quaternion.Euler(0f, 0f, -12f * down) * p.Spine;
            lookWeight = Mathf.SmoothStep(0f, 1f, (s - 0.2f) / 0.3f);
            return p;
        }

        // Stopped: he shoves the bike up off his boot and plants the other foot.
        private Pose ParkedPose(float t)
        {
            lookWeight = 1f;
            Pose p = Ride(0.2f);
            float push = Mathf.SmoothStep(0f, 1f, (t - 0.1f) / 0.6f);
            p.FootL = Vector3.Lerp(new Vector3(-0.9f, Ankle, 0.42f), new Vector3(-0.52f, Ankle, 0.25f), push);
            p.FootLRot = Quaternion.LookRotation(new Vector3(-0.2f, 0f, 1f));
            return FeetDown(p, 0f, Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f));
        }

        // Up close: a finger hooks the aviators down his snout, a look over them, the line, the toothpick flicks
        // across, and the glasses go back up.
        private Pose GlassesPose(float t)
        {
            lookWeight = 1f;
            Pose p = FeetDown(Ride(0.15f), 1f, 1f);
            float reach = Mathf.SmoothStep(0f, 1f, t / 0.3f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 2.2f) / 0.35f));
            float lowered = Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 0.3f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 1.95f) / 0.25f));
            glasses.localPosition = Vector3.Lerp(GlassesUp, GlassesDown, lowered);
            // A finger hooked on the left temple of the frames: the hand comes up beside his head, not across his face.
            Vector3 temple = Visual.InverseTransformPoint(glasses.TransformPoint(new Vector3(-0.22f, 0.02f, -0.06f)));
            Quaternion chest = p.HipRot * p.Spine;
            p.HandL = Vector3.Lerp(p.HandL, temple + chest * new Vector3(-0.07f, -0.1f, -0.02f), reach);
            p.HandLRot = Quaternion.Slerp(p.HandLRot, Bone(chest * new Vector3(0.35f, 0.9f, 0.3f), chest * Vector3.right), reach);
            // The toothpick rolls from one corner of his mouth to the other.
            float flick = Mathf.SmoothStep(0f, 1f, (t - 1.5f) / 0.15f);
            toothpick.localPosition = Vector3.Lerp(new Vector3(0.07f, 0.02f, 0.37f), new Vector3(-0.06f, 0.02f, 0.37f), flick);
            toothpick.localRotation = Quaternion.Euler(10f, Mathf.Lerp(40f, -40f, flick), 0f);
            return p;
        }

        // The fist goes up and the engine roars.
        private Pose FistPose(float t)
        {
            lookWeight = 0.4f;
            Pose p = FeetDown(Ride(0.1f), 1f, 1f);
            float up = Mathf.SmoothStep(0f, 1f, t / 0.25f);
            Pose pumped = PumpRight(p, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 6f)));
            p.HandR = Vector3.Lerp(p.HandR, pumped.HandR, up);
            p.HandRRot = Quaternion.Slerp(p.HandRRot, pumped.HandRRot, up);
            p.Spine = Quaternion.Euler(-10f * up, 0f, 0f) * p.Spine;
            p.Head = Quaternion.Euler(-25f * up, 0f, 0f);
            return p;
        }

        // ---------- The fight's set pieces ----------

        // Phase 2: he unhooks the chain from his belt, whirls it up, and slaps it into his palm.
        private Pose ChainDraw(float t)
        {
            Pose p = FeetDown(Ride(0.2f), 1f, 1f);
            Quaternion chest = p.HipRot * p.Spine;
            if (t < 0.55f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.35f);
                p.HandR = Vector3.Lerp(p.HandR, p.Hip + p.HipRot * new Vector3(0.26f, 0.06f, 0.05f), k);
                p.HandRRot = Quaternion.Slerp(p.HandRRot, Bone(p.HipRot * Vector3.down, p.HipRot * Vector3.left), k);
            }
            else if (t < 1.1f) p = Overhead(p, Mathf.SmoothStep(0f, 1f, (t - 0.55f) / 0.2f));
            else
            {
                // Smack: the chain fist into the open left palm in front of his chest.
                float k = Mathf.SmoothStep(0f, 1f, (t - 1.1f) / 0.15f);
                Vector3 palm = Chest(p) + chest * new Vector3(0f, 0f, 0.42f);
                p.HandL = Vector3.Lerp(p.HandL, palm + chest * new Vector3(-0.06f, -0.03f, 0f), k);
                p.HandLRot = Quaternion.Slerp(p.HandLRot, Bone(chest * new Vector3(0.6f, 0.3f, 0.5f), chest * Vector3.right), k);
                p.HandR = Vector3.Lerp(Shoulder(p, 1f) + chest * new Vector3(0f, 0.3f, 0.3f), palm + chest * new Vector3(0.05f, 0.03f, 0.02f), k);
                p.HandRRot = Bone(chest * Vector3.left, chest * Vector3.up);
                p.Head = Quaternion.Euler(15f, 0f, 0f);
            }
            return p;
        }

        // Phase 3: the cap flips up, a wind-up, and a slap on the red button.
        private Pose NitroPose(float t)
        {
            Pose p = t < 0.6f ? FeetDown(Ride(0.3f), 1f, 1f) : Ride(0.75f);
            Quaternion br = BikeTurn;
            Vector3 button = B(new Vector3(0f, 1.22f, 0.17f));
            float to = Mathf.SmoothStep(0f, 1f, t / 0.25f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.75f) / 0.2f));
            float raise = t < 0.35f ? 0f : t < 0.55f ? Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.15f) : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.55f) / 0.06f);
            p.HandL = Vector3.Lerp(p.HandL, button + br * new Vector3(0f, 0.06f + raise * 0.35f, -0.04f), to);
            p.HandLRot = Quaternion.Slerp(p.HandLRot, Bone(br * Vector3.down, br * Vector3.forward), to);
            return p;
        }

        // The ramp: up on the pegs, a no-footer in the air (boots kicked off the pegs and out), back down to land.
        private Pose JumpPose(float t)
        {
            float k = Mathf.Clamp01(t / 1.2f);
            Pose p = Ride(0.35f, Mathf.SmoothStep(0f, 1f, k / 0.2f) * (1f - Mathf.SmoothStep(0f, 1f, (k - 0.75f) / 0.25f)));
            float trick = Mathf.Sin(Mathf.Clamp01((k - 0.28f) / 0.42f) * Mathf.PI);
            if (trick > 0f)
            {
                p.FootL = Vector3.Lerp(p.FootL, B(new Vector3(-0.8f, 0.85f, -0.55f)), trick);
                p.FootR = Vector3.Lerp(p.FootR, B(new Vector3(0.8f, 0.85f, -0.55f)), trick);
                p.Hip = Vector3.Lerp(p.Hip, B(HipOnSeat + new Vector3(0f, 0.05f, 0.15f)), trick);
                p.Head = Quaternion.Euler(-20f * trick, 0f, 0f);
            }
            return p;
        }

        // Over the County Line: up on the pegs off the lip, a no-footer, back on; then (as the bike whips at the top) a
        // twist round in the saddle and a wave goodbye back at you; then tucked in for the drop over the treeline.
        private Pose FlightPose(float t)
        {
            lookWeight = 1f;
            float stand = Mathf.SmoothStep(0f, 1f, t / 0.15f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.8f) / 0.25f));
            float tuck = Mathf.SmoothStep(0f, 1f, (t - 1.9f) / 0.35f);
            Pose p = Ride(Mathf.Lerp(0.35f, 0.9f, tuck), stand);
            float trick = Mathf.Sin(Mathf.Clamp01((t - 0.1f) / 0.6f) * Mathf.PI);
            if (trick > 0f)
            {
                p.FootL = Vector3.Lerp(p.FootL, B(new Vector3(-0.8f, 0.85f, -0.55f)), trick);
                p.FootR = Vector3.Lerp(p.FootR, B(new Vector3(0.8f, 0.85f, -0.55f)), trick);
                p.Hip = Vector3.Lerp(p.Hip, B(HipOnSeat + new Vector3(0f, 0.05f, 0.15f)), trick);
                p.Head = Quaternion.Euler(-20f * trick, 0f, 0f);
            }
            float bye = Mathf.SmoothStep(0f, 1f, (t - 0.95f) / 0.25f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 1.8f) / 0.25f));
            if (bye > 0f)
            {
                p.Spine = Quaternion.Euler(0f, -35f * bye, 0f) * p.Spine; // left shoulder round toward you
                Quaternion chest = p.HipRot * p.Spine;
                float age = t - 0.95f;
                Vector3 at = Shoulder(p, -1f) + chest * new Vector3(-0.15f + Mathf.Sin(age * 15f) * 0.1f, 0.55f, -0.05f);
                p.HandL = Vector3.Lerp(p.HandL, at, bye);
                p.HandLRot = Quaternion.Slerp(p.HandLRot, Bone(chest * new Vector3(Mathf.Sin(age * 15f) * 0.4f, 1f, 0f), chest * Vector3.forward), bye);
            }
            return p;
        }

        // The wipe-out: thrown, a tumble, sat dazed, up, dusted off, the bike heaved up, back on.
        private Pose WipeOutPose(float t)
        {
            lookWeight = t > 0.6f && t < 1.85f ? 0f : 1f;
            Vector3 sat = wipeThrow;
            Quaternion facing = Quaternion.Euler(0f, 35f, 0f);
            if (t < 0.6f)
            {
                // Thrown up and off to the right, rolling over once.
                float k = t / 0.6f;
                Pose start = Ride(0.6f);
                Vector3 hip = Vector3.Lerp(start.Hip, sat + Vector3.up * 0.24f, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.9f;
                Quaternion roll = Quaternion.Slerp(Quaternion.identity, facing, k) * Quaternion.Euler(0f, 0f, -360f * (1f - Mathf.Pow(1f - k, 2f)));
                var p = new Pose
                {
                    Hip = hip, HipRot = roll, Spine = Quaternion.Euler(20f, 0f, 0f), Head = Quaternion.Euler(-10f, 0f, 0f),
                    HandL = hip + roll * new Vector3(-0.75f, 0.6f, 0.1f), HandR = hip + roll * new Vector3(0.75f, 0.6f, 0.1f),
                    FootL = hip + roll * new Vector3(-0.35f, -0.6f, 0.4f), FootR = hip + roll * new Vector3(0.4f, -0.5f, -0.3f),
                    HandLRot = roll * Bone(Vector3.left, Vector3.forward), HandRRot = roll * Bone(Vector3.right, Vector3.forward),
                    FootLRot = roll, FootRRot = roll,
                };
                return p;
            }
            if (t < 1.85f)
            {
                // Sat in the mud, legs out, leaning back on his hands, head lolling.
                Pose p = SitPose(sat, facing);
                float bump = Mathf.Clamp01(1f - (t - 0.6f) / 0.25f);
                p.Hip += Vector3.up * Mathf.Sin(bump * Mathf.PI) * 0.06f;
                p.Head = Quaternion.Euler(Mathf.Sin(t * 6f) * 12f + 8f, Mathf.Cos(t * 4.5f) * 20f, Mathf.Sin(t * 7f) * 10f);
                return p;
            }
            Vector3 bikeSide = bikeOffset + Quaternion.Euler(0f, bikeYaw, 0f) * new Vector3(0.62f, 0f, -0.15f);
            if (t < 2.3f)
            {
                // Up onto his feet, a swipe of the dust off his jacket, two steps to the bike.
                float up = Mathf.SmoothStep(0f, 1f, (t - 1.85f) / 0.25f);
                float walk = Mathf.SmoothStep(0f, 1f, (t - 2.05f) / 0.25f);
                Vector3 at = Vector3.Lerp(sat, bikeSide, walk);
                Quaternion face = Quaternion.Slerp(facing, Quaternion.LookRotation((bikeSide - sat).Flatten().sqrMagnitude > 0.01f ? (bikeSide - sat).Flatten() : Vector3.forward), Mathf.Clamp01(walk * 2f));
                Pose stand = StandPose(at, face, walk > 0f && walk < 1f ? (t - 2.05f) * 14f : 0f);
                Pose p = Pose.Lerp(SitPose(sat, facing), stand, up);
                if (walk <= 0f && up >= 1f) // dusting off
                {
                    Quaternion chest = p.HipRot * p.Spine;
                    p.HandR = Chest(p) + chest * new Vector3(-0.12f + Mathf.Sin(t * 30f) * 0.08f, -0.05f, 0.3f);
                }
                return p;
            }
            {
                // Hands on the bars and the seat; heave; swing a leg over.
                Quaternion face = Quaternion.Euler(0f, bikeYaw - 70f, 0f);
                Pose p = StandPose(bikeSide, face, 0f);
                float heave = Mathf.SmoothStep(0f, 1f, (t - 2.3f) / 0.45f);
                p.Hip -= Vector3.up * 0.18f * (1f - heave);
                p.HandL = Vector3.Lerp(p.HandL, InVisualPoint(gripR) + Vector3.up * 0.06f, 0.9f);
                p.HandR = Vector3.Lerp(p.HandR, B(Seat + new Vector3(0.1f, 0.12f, -0.2f)), 0.9f);
                float on = Mathf.SmoothStep(0f, 1f, (t - 2.75f) / 0.25f);
                return Pose.Lerp(p, Ride(0.3f), on);
            }
        }

        // The ram knocks him forward over the bars before the bike throws him.
        private Pose Lunge(float t)
        {
            Pose p = Ride(1f);
            float k = Mathf.SmoothStep(0f, 1f, t / 0.25f);
            p.Hip += Vector3.forward * 0.3f * k + Vector3.up * 0.15f * k;
            return p;
        }

        // Over the handlebars: arms and legs everywhere, flipping, then face down sliding through the mud.
        private Pose Flight(float t)
        {
            lookWeight = 0f;
            float k = Mathf.Clamp01(t / 1.2f);
            if (k < 1f)
            {
                Quaternion spin = Quaternion.Euler(450f * k, 0f, Mathf.Sin(k * Mathf.PI) * 30f);
                Vector3 hip = new Vector3(0f, 0.9f, 0f);
                float flail = Mathf.Sin(t * 22f) * 0.15f;
                return new Pose
                {
                    Hip = hip, HipRot = spin, Spine = Quaternion.Euler(-15f, 0f, 0f), Head = Quaternion.Euler(-20f, 0f, 0f),
                    HandL = hip + spin * new Vector3(-0.8f, 0.55f + flail, 0.15f), HandR = hip + spin * new Vector3(0.8f, 0.55f - flail, 0.15f),
                    FootL = hip + spin * new Vector3(-0.45f, -0.75f, -0.1f + flail), FootR = hip + spin * new Vector3(0.45f, -0.75f, -0.1f - flail),
                    HandLRot = spin * Bone(Vector3.left, Vector3.forward), HandRRot = spin * Bone(Vector3.right, Vector3.forward),
                    FootLRot = spin, FootRRot = spin,
                };
            }
            return FaceDown(Vector3.zero, Quaternion.identity, 0f);
        }

        private Pose SitPose(Vector3 at, Quaternion facing)
        {
            Vector3 hip = at + Vector3.up * 0.22f;
            return new Pose
            {
                Hip = hip, HipRot = facing * Quaternion.Euler(-18f, 0f, 0f), Spine = Quaternion.Euler(-8f, 0f, 0f), Head = Quaternion.identity,
                FootL = at + facing * new Vector3(-0.3f, Ankle, 0.82f), FootR = at + facing * new Vector3(0.32f, Ankle, 0.7f),
                FootLRot = facing * Quaternion.Euler(-50f, -15f, 0f), FootRRot = facing * Quaternion.Euler(-50f, 15f, 0f),
                HandL = at + facing * new Vector3(-0.42f, 0.27f, -0.32f), HandR = at + facing * new Vector3(0.42f, 0.27f, -0.32f), // 12-06: y 0.27 (claws), was 0.16
                HandLRot = facing * Bone(Vector3.down, Vector3.back), HandRRot = facing * Bone(Vector3.down, Vector3.back),
            };
        }

        // Standing on his own two feet; phase > 0 walks (a step cycle).
        private Pose StandPose(Vector3 at, Quaternion facing, float phase)
        {
            float sway = Mathf.Sin(Time.time * 2f) * 0.01f;
            float stepL = phase > 0f ? Mathf.Sin(phase) : 0f;
            return new Pose
            {
                // 12-06 rat pass: crouched and hunched (hip 16 cm down, hips 16, spine 26, head -36; b3 had 4, 8, 18, -14)
                Hip = at + Vector3.up * (StandHeight - 0.16f + sway - Mathf.Abs(stepL) * 0.03f), HipRot = facing * Quaternion.Euler(16f, 0f, 0f),
                Spine = Quaternion.Euler(26f, 0f, 0f), Head = Quaternion.Euler(-36f, 0f, 0f),
                FootL = at + facing * new Vector3(-0.17f, Ankle + Mathf.Max(0f, stepL) * 0.12f, stepL * 0.22f),
                FootR = at + facing * new Vector3(0.17f, Ankle + Mathf.Max(0f, -stepL) * 0.12f, -stepL * 0.22f),
                FootLRot = facing, FootRRot = facing,
                // 12-06 rat pass: the long arms hang low in front (y 0.4, z 0.14; was 0.55, 0)
                HandL = at + facing * new Vector3(-0.46f, 0.4f, 0.14f - stepL * 0.15f), HandR = at + facing * new Vector3(0.46f, 0.4f, 0.14f + stepL * 0.15f),
                HandLRot = facing * Bone(Vector3.down, Vector3.right), HandRRot = facing * Bone(Vector3.down, Vector3.left),
            };
        }

        // Flat on his front: body along +Z from the hips, arms out ahead, cheek on the ground; one hand can come up.
        private Pose FaceDown(Vector3 at, Quaternion facing, float handUp)
        {
            Quaternion prone = facing * Quaternion.Euler(90f, 0f, 0f);
            Vector3 hip = at + Vector3.up * 0.38f; // 12-06: 0.38 (his longer snout); b3 0.34 and the head (-50, 0, 30); were 0.24 and (-35, 0, 70)
            float tremble = Mathf.Sin(Time.time * 26f) * 0.03f * handUp;
            return new Pose
            {
                Hip = hip, HipRot = prone, Spine = Quaternion.Euler(-4f, 0f, 0f), Head = Quaternion.Euler(-50f, 0f, 30f),
                FootL = at + facing * new Vector3(-0.22f, 0.14f, -0.85f), FootR = at + facing * new Vector3(0.24f, 0.14f, -0.82f),
                FootLRot = facing * Quaternion.Euler(-80f, 0f, 0f), FootRRot = facing * Quaternion.Euler(-80f, 0f, 0f),
                HandL = at + facing * new Vector3(-0.5f, 0.12f, 0.95f),
                HandR = at + facing * Vector3.Lerp(new Vector3(0.5f, 0.12f, 0.9f), new Vector3(0.35f + tremble, 1.05f, 0.75f), handUp),
                HandLRot = facing * Bone(Vector3.forward, Vector3.down),
                HandRRot = facing * Quaternion.Slerp(Bone(Vector3.forward, Vector3.down), Bone(Vector3.up, Vector3.forward), handUp),
            };
        }

        // ---------- Death ----------

        protected override void UpdateDeath(float t)
        {
            float dt = Time.deltaTime;
            lookWeight = 0f;
            // One hand comes up out of the mud, trembles... and flops down.
            float hand = Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 0.4f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 2.4f) / 0.3f));
            if (deathFromBike && !bikeDetached)
            {
                // Killed in the saddle: the chopper topples onto its left side and he spills off the other way.
                float fall = Mathf.SmoothStep(0f, 1f, t / 0.5f);
                bikeLean = -85f * fall;
                bikeLift = 0.25f * fall;
                bikePitch = bikeYaw = 0f;
                frontRoll += dt * 60f; // the fans wind down
                rearRoll += dt * 90f;
                ApplyBike();
                Pose down = FaceDown(new Vector3(1.1f, 0f, 0.1f), Quaternion.Euler(0f, 60f, 0f), hand);
                PoseNow(t < 0.25f ? Ride(0.6f) : down, 9f, dt);
            }
            else PoseNow(FaceDown(Vector3.zero, Quaternion.identity, hand), 12f, dt);
            if (t > 0.5f && t - dt <= 0.5f) Face?.Show(Mood.Hurt, 4f);
            StepJiggles(dt);
        }

        // The springy bits (ears, antennae, bandana tails, tail); 12-05 b3: the tail lies on the ground, not through it.
        private void StepJiggles(float dt)
        {
            float floor = Ground(transform.position).y + 0.05f;
            foreach (Jiggle jiggle in jiggles) { jiggle.Floor = floor; jiggle.Step(dt); }
        }

        // =====================================================================================================
        // Pose maths (the same rig approach as Kart Kong and the witch)
        // =====================================================================================================

        /// <summary>A whole-body pose in his Visual's space: where the hips, hands (wrists) and feet (ankles) go (the
        /// limbs reach them by IK), and how the hips, spine and head turn.</summary>
        private struct Pose
        {
            public Vector3 Hip, HandL, HandR, FootL, FootR;
            public Quaternion HipRot, Spine, Head, HandLRot, HandRRot, FootLRot, FootRRot;

            public static Pose Lerp(in Pose a, in Pose b, float t) => new Pose
            {
                Hip = Vector3.Lerp(a.Hip, b.Hip, t),
                HandL = Vector3.Lerp(a.HandL, b.HandL, t),
                HandR = Vector3.Lerp(a.HandR, b.HandR, t),
                FootL = Vector3.Lerp(a.FootL, b.FootL, t),
                FootR = Vector3.Lerp(a.FootR, b.FootR, t),
                HipRot = Quaternion.Slerp(a.HipRot, b.HipRot, t),
                Spine = Quaternion.Slerp(a.Spine, b.Spine, t),
                Head = Quaternion.Slerp(a.Head, b.Head, t),
                HandLRot = Quaternion.Slerp(a.HandLRot, b.HandLRot, t),
                HandRRot = Quaternion.Slerp(a.HandRRot, b.HandRRot, t),
                FootLRot = Quaternion.Slerp(a.FootLRot, b.FootLRot, t),
                FootRRot = Quaternion.Slerp(a.FootRRot, b.FootRRot, t),
            };
        }

        // A bone pointing along a direction (its local -Y), with its local +Z toward a hint.
        private static Quaternion Bone(Vector3 along, Vector3 hint)
        {
            if (along.sqrMagnitude < 1e-8f) along = Vector3.down;
            if (Vector3.Cross(along, hint).sqrMagnitude < 1e-6f * along.sqrMagnitude * Mathf.Max(hint.sqrMagnitude, 1e-6f))
                hint = Mathf.Abs(along.normalized.y) < 0.9f ? Vector3.up : Vector3.forward;
            return Quaternion.LookRotation(along, hint) * BoneFix;
        }

        private (Vector3 position, Quaternion rotation) InVisual(Transform t)
        {
            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.identity;
            for (Transform x = t; x != null && x != Visual; x = x.parent)
            {
                position = x.localPosition + x.localRotation * position;
                rotation = x.localRotation * rotation;
            }
            return (position, rotation);
        }

        private void PoseNow(Pose target, float rate, float dt, bool snap = false)
        {
            if (!posed || snap)
            {
                pose = target;
                posed = true;
            }
            else pose = Pose.Lerp(pose, target, 1f - Mathf.Exp(-rate * Mathf.Max(0f, dt)));
            Apply(pose);
        }

        private void Apply(in Pose p)
        {
            body.localPosition = p.Hip;
            body.localRotation = p.HipRot;
            spine.localRotation = p.Spine;
            head.localRotation = Quaternion.Slerp(p.Head, LookTurn(p.Head, p.HipRot * p.Spine), lookWeight);
            Vector3 knees = p.HipRot * (Vector3.forward + Vector3.up * 0.25f);
            Limb(legL, kneeL, footL, Thigh, Shin, p.FootL, p.FootLRot, knees + p.HipRot * Vector3.left * 0.55f);
            Limb(legR, kneeR, footR, Thigh, Shin, p.FootR, p.FootRRot, knees + p.HipRot * Vector3.right * 0.55f);
            Quaternion chest = p.HipRot * p.Spine;
            Limb(armL, elbowL, handL, UpperArm, Forearm, p.HandL, p.HandLRot, chest * new Vector3(-0.85f, -0.45f, -0.5f));
            Limb(armR, elbowR, handR, UpperArm, Forearm, p.HandR, p.HandRRot, chest * new Vector3(0.85f, -0.45f, -0.5f));
        }

        // His head turning toward whoever he's looking at (in the spine's frame), clamped to what a neck can do.
        private Quaternion LookTurn(Quaternion fallback, Quaternion chest)
        {
            Vector3? point = FaceLookPoint;
            if (point == null || lookWeight <= 0.001f) return fallback;
            (Vector3 neck, Quaternion spineTurn) = InVisual(spine);
            neck += spineTurn * NeckAt;
            Vector3 local = Quaternion.Inverse(spineTurn) * (Visual.InverseTransformPoint(point.Value) - neck);
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -lookYawLimit, lookYawLimit);
            float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg,
                LookUpLimit(yaw, chest), 15f); // 12-05 b3: was -45..35: his snout and skull stay out of his shoulders
            lookAngles = Vector2.Lerp(lookAngles, new Vector2(pitch, yaw), 1f - Mathf.Exp(-8f * lastDt));
            return Quaternion.Euler(lookAngles.x, lookAngles.y, 0f);
        }

        // How far up his head can turn, in the spine's frame (12-06, mud_clutch.py look_up). Riding it stays -30: with
        // his arms up at the bars his skull and snout clear his shoulders and sleeves only that far. Hunched on foot
        // (stand and walk: hips 16 + spine 26, so -30 left him looking 12 degrees below level at best) it opens to -48
        // straight ahead (6 above level), narrowing to -32 by 36 degrees of yaw: as far as his skull clears his shoulders.
        private static float LookUpLimit(float yaw, Quaternion chest)
        {
            float hunch = Mathf.Asin(Mathf.Clamp(-(chest * Vector3.forward).y, -1f, 1f)) * Mathf.Rad2Deg;
            float onFoot = Mathf.Clamp01((hunch - 32f) / 10f);
            float hunched = -48f + 16f * Mathf.Min(Mathf.Abs(yaw) / 36f, 1f);
            return Mathf.Lerp(-30f, hunched, onFoot);
        }

        // Two-bone IK: places a limb so its end reaches the target (as near as it can), bending toward the pole.
        private void Limb(Transform root, Transform mid, Transform end, float a, float b, Vector3 target, Quaternion endRotation, Vector3 pole)
        {
            (Vector3 parentPosition, Quaternion parentRotation) = InVisual(root.parent);
            Vector3 start = parentPosition + parentRotation * root.localPosition;
            Vector3 d = target - start;
            float length = d.magnitude;
            Vector3 dir = length > 1e-4f ? d / length : parentRotation * Vector3.down;
            length = Mathf.Clamp(length, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f);
            float along = (a * a - b * b + length * length) / (2f * length);
            float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 bend = Vector3.ProjectOnPlane(pole, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(parentRotation * Vector3.forward, dir);
            bend.Normalize();
            Vector3 joint = start + dir * along + bend * height;
            Vector3 tip = start + dir * length;
            Quaternion upper = Bone(joint - start, bend), lower = Bone(tip - joint, bend);
            root.localRotation = Quaternion.Inverse(parentRotation) * upper;
            mid.localRotation = Quaternion.Inverse(upper) * lower;
            end.localRotation = Quaternion.Inverse(lower) * endRotation;
        }

        /// <summary>A springy joint (ears, bandana tails, tail): it lags behind and swings back to its rest pose.</summary>
        private sealed class Jiggle
        {
            private readonly Transform joint;
            private readonly Quaternion rest;
            private readonly Vector3 tip;
            private readonly float stiffness, damping, gravity;
            private Vector3 point, velocity;
            private bool ready;
            /// <summary>The ground's height (world y): the tip never goes below it.</summary>
            public float Floor = float.NegativeInfinity;

            public Jiggle(Transform joint, Vector3 tip, float stiffness, float damping, float gravity)
            {
                this.joint = joint;
                rest = joint.localRotation;
                this.tip = tip;
                this.stiffness = stiffness;
                this.damping = damping;
                this.gravity = gravity;
            }

            public void Step(float dt)
            {
                if (joint == null || dt <= 0f || !joint.gameObject.activeInHierarchy) return;
                joint.localRotation = rest;
                Vector3 pivot = joint.position, want = joint.TransformPoint(tip);
                float length = (want - pivot).magnitude;
                if (!ready || (point - want).sqrMagnitude > 4f)
                {
                    point = want;
                    velocity = Vector3.zero;
                    ready = true;
                }
                velocity += ((want - point) * stiffness + Vector3.down * gravity) * dt;
                velocity *= Mathf.Exp(-damping * dt);
                point += velocity * dt;
                Vector3 to = point - pivot;
                if (to.sqrMagnitude < 1e-8f || length < 1e-5f) return;
                point = pivot + to.normalized * length;
                if (point.y < Floor) // 12-05 b3: the tip slides along the ground instead of through it
                {
                    point.y = Floor;
                    if (velocity.y < 0f) velocity.y = 0f;
                    Vector3 lifted = point - pivot;
                    if (lifted.sqrMagnitude > 1e-8f) point = pivot + lifted.normalized * length;
                }
                joint.rotation = Quaternion.FromToRotation(want - pivot, point - pivot) * joint.rotation;
            }
        }
    }
}
