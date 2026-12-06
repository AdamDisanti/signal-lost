using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// The Roost as Briarwing changes it (the bloom wyvern, docs/desert-boss-rework.md, 12-06). Hedges of briar grow at
    /// the marked spots once the wyvern lands: cover from its thorns that can be shot or burnt down, and walls its gust
    /// throws you into. Phase 2, the Briar Bloom: every hedge grows back and the bloom spots grow too, closing the
    /// Roost into a maze. Phase 3, the thornstorm: the sky turns, and the hedges wither into fields of thorns, opening
    /// the ground again but stinging underfoot (the wrecked skiff's deck stays clear).
    ///
    /// 12-06 evening (docs/design.md): the Roost also overgrows. Where the wyvern lands a carpet of neon bramble rolls out
    /// over the whole arena (<see cref="BriarField"/>): it blooms into spore flowers in phase 2 and throws up thorn spires
    /// under the player in phase 3; on its death it withers.
    ///
    /// Each spot is a transform on the ground, its local X along the hedge, its X scale the hedge's length in metres.
    /// </summary>
    public sealed class BriarwingArena : MonoBehaviour
    {
        private static readonly List<BriarwingArena> Active = new List<BriarwingArena>();

        [SerializeField] private Transform centre;
        [SerializeField] private Transform[] hedges = System.Array.Empty<Transform>();
        [SerializeField] private Transform[] bloom = System.Array.Empty<Transform>();
        [SerializeField] private Mesh spikeMesh;
        [SerializeField] private Material thornMaterial;
        [SerializeField] private Material neonMaterial;
        [SerializeField] private Color neon = new Color(0.35f, 1f, 0.45f);
        [SerializeField] private Color bloomNeon = new Color(1f, 0.3f, 0.85f);
        [SerializeField, Min(0f)] private float stingDamage = 8f;
        [SerializeField, Min(1f)] private float toughness = 90f;
        [SerializeField] private ArenaSky sky;
        [Header("Overgrowth (12-06 evening)")]
        [SerializeField, Min(0)] private int bramblePatches = 60;
        [SerializeField, Min(5f)] private float brambleRadius = 24f;
        [SerializeField, Min(0f)] private float spireDamage = 22f;

        private BriarField field;
        private bool landed;

        private readonly List<BriarHedge> grown = new List<BriarHedge>();
        private int phaseShown;
        private bool woken;

        public static BriarwingArena Near(Vector3 point)
        {
            foreach (BriarwingArena a in Active)
                if (a != null && (a.Centre - point).sqrMagnitude < 60f * 60f) return a;
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        public Vector3 Centre => centre != null ? centre.position : transform.position;
        public Mesh Spike => spikeMesh;
        public Material Thorn => thornMaterial;
        public Material NeonMaterial => neonMaterial;

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        /// <summary>The wyvern has landed at its Roost: the hedges grow.</summary>
        public void Wake(GameObject boss)
        {
            if (woken) return;
            woken = true;
            phaseShown = 1;
            Grow(hedges, neon, boss);
        }

        /// <summary>The overgrowth (laid the first time it's asked for).</summary>
        public BriarField Field
        {
            get
            {
                if (field != null) return field;
                var go = new GameObject("Overgrowth");
                go.transform.SetParent(transform, false);
                field = go.AddComponent<BriarField>();
                field.Lay(spikeMesh, thornMaterial, neonMaterial, neon, bloomNeon, Centre, brambleRadius, bramblePatches, stingDamage, spireDamage,
                    Mathf.RoundToInt(Centre.x * 11f + Centre.z * 5f));
                return field;
            }
        }

        /// <summary>The wyvern has come down onto the sand: the bramble rolls out from where it landed.</summary>
        public void Land(Vector3 at, GameObject boss)
        {
            if (landed) return;
            landed = true;
            if (!woken) Wake(boss);
            MiniBossHud.Message("Bramble overruns the Roost!", neon, 2.5f);
            Sfx.PlayAt("stone_rise", at, 1f, 0.6f, 80f);
            Field.Overgrow(at, 6f, boss);
            if (sky != null) sky.Set(0.45f);
        }

        public void OnPhase(int phase, GameObject boss)
        {
            if (!woken) Wake(boss);
            if (!landed) Land(Centre, boss);
            for (int p = phaseShown + 1; p <= phase; p++)
            {
                if (p == 2)
                {
                    MiniBossHud.Message("The briars bloom! The Roost closes in.", bloomNeon, 2.5f);
                    Sfx.PlayAt("kong_roar", Centre, 0.6f, 1.5f, 80f);
                    // Regrow what was cut, then the maze.
                    Prune();
                    Grow(hedges, bloomNeon, boss, true);
                    Grow(bloom, bloomNeon, boss);
                    Field.Blossom(boss != null ? boss.transform.position : Centre);
                    if (sky != null) sky.Set(0.75f);
                }
                else if (p == 3)
                {
                    MiniBossHud.Message("The thornstorm breaks! The hedges wither into thorns.", bloomNeon, 2.5f);
                    if (sky != null) sky.Set(1f);
                    foreach (BriarHedge h in grown)
                        if (h != null) h.Wither();
                    Field.Thornstorm();
                }
            }
            phaseShown = Mathf.Max(phaseShown, phase);
        }

        /// <summary>The fight reset: back to the Roost's first hedges.</summary>
        public void ResetArena(GameObject boss)
        {
            foreach (BriarHedge h in grown)
                if (h != null) Destroy(h.gameObject);
            grown.Clear();
            if (sky != null) sky.Set(0f);
            if (field != null) field.Clear();
            landed = false;
            woken = false;
            Wake(boss);
        }

        public void Calm()
        {
            if (sky != null) sky.Set(0f);
            if (field != null) field.Wither();
        }

        private void Prune() => grown.RemoveAll(h => h == null);

        private void Grow(Transform[] spots, Color colour, GameObject boss, bool onlyMissing = false)
        {
            foreach (Transform spot in spots)
            {
                if (spot == null) continue;
                if (onlyMissing && HasHedge(spot.position)) continue;
                float length = Mathf.Max(2f, spot.lossyScale.x);
                BriarHedge h = BriarHedge.Spawn(spikeMesh, thornMaterial, neonMaterial, colour, BossFx.Ground(spot.position), spot.right, length, 0f,
                    stingDamage, toughness, boss, transform);
                grown.Add(h);
                ParticleBurst.Spawn(ParticleBurst.Kind.Sand, spot.position + Vector3.up * 0.4f, Vector3.up, 10, length * 0.4f, 3f, 70f);
            }
        }

        private bool HasHedge(Vector3 at)
        {
            foreach (BriarHedge h in grown)
            {
                if (h == null || h.Withered) continue;
                Vector3 d = h.transform.position - at;
                d.y = 0f;
                if (d.sqrMagnitude < 1f) return true;
            }
            return false;
        }
    }
}
