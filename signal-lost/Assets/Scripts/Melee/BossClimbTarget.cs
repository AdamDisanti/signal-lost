using System;
using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Melee
{
    /// <summary>
    /// Makes any boss or mini-boss climbable by the knuckles' boss combo (Adam, 12-06: "make it so the boss combo works
    /// throughout the game"). The boss adds it to itself (<see cref="Attach"/>) and says, through delegates, when it can be
    /// climbed and where its current phase ends. The climb runs round and up the boss's visible body, measured every
    /// frame, so it follows bosses that walk, fly or burrow (while one is underground the climb stays where its body was
    /// last seen, moved along with it). The boss keeps fighting meanwhile; only the Wasteland mech stops to struggle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossClimbTarget : MonoBehaviour, IBossClimb
    {
        private Health body;
        private string climbName;
        private Func<bool> canClimb, miniBoss;
        private Func<float> floor;
        private Transform focus;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private Bounds lastGood;
        private Vector3 lastGoodRoot;
        private bool haveGood;
        private float nextRescan;

        /// <summary>
        /// Adds (or updates) the climb on <paramref name="owner"/>'s object.
        /// </summary>
        /// <param name="body">The health the combo damages.</param>
        /// <param name="canClimb">Whether a combo can start or go on now (in the fight, alive, not mid phase change).</param>
        /// <param name="miniBoss">True for a mini-boss (12% of its health per combo), false for a stage boss (8%).</param>
        /// <param name="phaseFloor">The health where the current phase ends; null for <see cref="BossClimbs.FloorFromMarks"/> without marks (0).</param>
        /// <param name="focus">The part to climb, if not the whole object (the Core Worm's head).</param>
        public static BossClimbTarget Attach(Component owner, Health body, string name, Func<bool> canClimb, Func<bool> miniBoss,
            Func<float> phaseFloor = null, Transform focus = null)
        {
            var target = owner.GetComponent<BossClimbTarget>();
            if (target == null) target = owner.gameObject.AddComponent<BossClimbTarget>();
            target.body = body;
            target.climbName = name;
            target.canClimb = canClimb;
            target.miniBoss = miniBoss;
            target.floor = phaseFloor;
            target.focus = focus;
            target.renderers.Clear();
            return target;
        }

        private void OnEnable() => BossClimbs.Add(this);
        private void OnDisable() => BossClimbs.Remove(this);

        private Transform Focus => focus != null ? focus : transform;

        // ---------- IBossClimb ----------

        public Health Body => body;
        public string ClimbName => string.IsNullOrEmpty(climbName) ? name : climbName;
        public bool CanBeClimbed => body != null && !body.IsDead && !body.Invulnerable && isActiveAndEnabled && (canClimb == null || canClimb());
        public Vector3 ClimbCentre => Shape().center;
        public bool IsMiniBoss => miniBoss == null || miniBoss();
        public float PhaseFloor => floor != null ? Mathf.Clamp(floor(), 0f, body != null ? body.Current : 0f) : 0f;

        public void ClimbPoint(float t, Vector3 side, out Vector3 feet, out Vector3 outward) =>
            BossClimbs.Surface(transform, Shape(), t, side, out feet, out outward);

        public void ComboStarted() { }

        public void ComboHit(int hit, int of)
        {
            if (hit % 2 == 0) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, ClimbCentre + UnityEngine.Random.insideUnitSphere, Vector3.up, 8, 0.1f, 5f);
        }

        public void ComboSlammed() => CameraShake.Add(0.3f);

        public void ComboEnded() { }

        // The body as it stands now; while it's hidden (burrowed), where it was last seen, carried along with it.
        private Bounds Shape()
        {
            if (Time.time >= nextRescan || renderers.Count == 0)
            {
                // Bosses build or swap parts as they go (a kart breaking, a wing torn off): look again now and then.
                nextRescan = Time.time + 2f;
                renderers.Clear();
                foreach (Renderer r in Focus.GetComponentsInChildren<Renderer>())
                    if ((r is MeshRenderer || r is SkinnedMeshRenderer) && r.GetComponentInParent<SignalLost.Finale.RobotPart>() == null) renderers.Add(r);
            }
            Bounds bounds = BossClimbs.Measure(Focus, renderers);
            if (bounds.size.y > 0.3f)
            {
                lastGood = bounds;
                lastGoodRoot = Focus.position;
                haveGood = true;
                return bounds;
            }
            if (!haveGood) return new Bounds(Focus.position + Vector3.up * 1.5f, new Vector3(2f, 3f, 2f));
            Vector3 moved = Focus.position - lastGoodRoot;
            moved.y = 0f;
            return new Bounds(lastGood.center + moved, lastGood.size);
        }
    }
}
