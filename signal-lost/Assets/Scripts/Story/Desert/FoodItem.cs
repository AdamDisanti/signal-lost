using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// The egg in Cavendish's physics pan (docs/desert-revamp.md; reworked 11-28, and 12-06 to the egg alone: Lawson
    /// wanted no bacon, a longer cook, a doneness the player can read at a glance, and an egg that isn't "fully solid").
    /// Whichever side lies on the pan cooks: about 10 s to set a side (20 s until 12-07, when Lawson asked for quicker), a few seconds of perfect, then it browns and burns.
    /// <list type="bullet">
    /// <item><b>Each side</b> shades smoothly with its heat: glassy grey while raw, clouding white (the top) or golden (the
    /// underside) as it sets, browning past perfect, black once burnt. The rim takes the underside's colour, so the bottom
    /// shows without flipping it; the cook's HUD bars give the exact numbers (<see cref="CookingStation"/>).</item>
    /// <item><b>The whole egg</b> changes shape: Raw (neither side set), Half (one), Done (both), Burnt (either burnt). Its
    /// holder has a child model for each, named by stage (tools/blender/desert_fryup.py).</item>
    /// <item><b>It wobbles</b> (<see cref="EggJelly"/>): raw it is a loose, jiggling puddle; it firms up as it cooks.</item>
    /// </list>
    /// </summary>
    public sealed class FoodItem : MonoBehaviour
    {
        public enum Kind { Egg }
        public enum Stage { Raw, Half, Done, Burnt }
        public enum SideStage { Raw, Done, Burnt }

        // A side's heat: set from 1, perfect until 1.35, browning to 1.7, burnt from 1.7.
        public const float DoneAt = 1f, PerfectUntil = 1.35f, BurntAt = 1.7f;
        /// <summary>Heat a second on the side facing the pan: 10 s to set a side (12-07; it was 20 s).</summary>
        public const float Rate = 0.1f;

        public Kind FoodKind { get; private set; }
        public float[] Sides { get; } = new float[2];
        public bool OnPan { get; private set; }
        public bool Dropped { get; set; }
        public Rigidbody Body { get; private set; }
        public Stage Current { get; private set; } = Stage.Raw;
        /// <summary>0 for a raw egg, 1 once both sides are set: how stiff its wobble is.</summary>
        public float Firmness => Mathf.Clamp01(Mathf.Min(Sides[0], Sides[1]) / DoneAt) * 0.6f + Mathf.Clamp01(Mathf.Max(Sides[0], Sides[1]) / DoneAt) * 0.4f;

        private Transform pan;
        private Collider panFloor;
        private bool touching;
        private Material[] topMats = new Material[0], bottomMats = new Material[0];
        private readonly SideStage[] shown = { SideStage.Raw, SideStage.Raw };
        // [0] underside, [1] top
        private static readonly Color RawColour = new Color(0.55f, 0.62f, 0.66f), Black = new Color(0.1f, 0.08f, 0.07f);
        private static readonly Color[] DoneColour = { new Color(0.92f, 0.7f, 0.36f), new Color(0.98f, 0.97f, 0.93f) };
        private static readonly Color[] BrownColour = { new Color(0.5f, 0.27f, 0.1f), new Color(0.8f, 0.62f, 0.38f) };
        private EggJelly jelly;

        public void Init(Kind kind, Transform panRoot, Collider floor)
        {
            FoodKind = kind;
            pan = panRoot;
            panFloor = floor;
            Body = GetComponent<Rigidbody>();
            var tops = new System.Collections.Generic.List<Material>();
            var bottoms = new System.Collections.Generic.List<Material>();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.materials)
                {
                    if (m.name.Contains("EggTop")) tops.Add(m);
                    else if (m.name.Contains("EggBottom")) bottoms.Add(m);
                }
            topMats = tops.ToArray();
            bottomMats = bottoms.ToArray();
            jelly = gameObject.AddComponent<EggJelly>();
            Tint(0);
            Tint(1);
            ShowShape(Stage.Raw);
        }

        private void OnCollisionStay(Collision c)
        {
            if (panFloor != null && c.collider == panFloor) touching = true;
            else if (pan != null && c.transform.IsChildOf(pan)) touching = true;
        }

        private void FixedUpdate()
        {
            OnPan = touching;
            touching = false;
        }

        /// <summary>Cooks the side facing the pan for dt.</summary>
        public void Cook(float dt)
        {
            if (!OnPan || Dropped) return;
            Sides[DownSide()] += Rate * dt;
            Refresh();
        }

        /// <summary>Tests: sets a side's heat directly.</summary>
        public void SetSideForTests(int side, float heat)
        {
            Sides[side] = heat;
            Refresh();
        }

        /// <summary>0 for the underside (as it came out of the shell), 1 for the top: whichever faces the pan.</summary>
        public int DownSide()
        {
            Vector3 down = pan != null ? -pan.up : Vector3.down;
            return Vector3.Dot(transform.up, down) > 0f ? 1 : 0;
        }

        public SideStage StageOf(int side) => Sides[side] >= BurntAt ? SideStage.Burnt : Sides[side] >= DoneAt ? SideStage.Done : SideStage.Raw;

        /// <summary>
        /// How good one side is, 0 to 1: rising to 0.5 as it nears set, 1 from set to perfect, falling to 0.4 as it browns,
        /// 0.1 burnt.
        /// </summary>
        public float Quality(int side)
        {
            float h = Sides[side];
            if (h < DoneAt) return 0.5f * h / DoneAt;
            if (h <= PerfectUntil) return 1f;
            if (h < BurntAt) return Mathf.Lerp(1f, 0.4f, (h - PerfectUntil) / (BurntAt - PerfectUntil));
            return 0.1f;
        }

        /// <summary>A word for a side's state, for the HUD.</summary>
        public string Describe(int side)
        {
            float h = Sides[side];
            return h < 0.6f * DoneAt ? "Raw" : h < DoneAt ? "Setting" : h <= PerfectUntil ? "PERFECT" : h < BurntAt ? "Browning" : "BURNT";
        }

        /// <summary>
        /// 1 for an egg perfect on both sides, down to 0 for a raw one. A dropped egg (12-07) stops cooking where it was and
        /// Cavendish still eats it, sand and all, so it keeps a third of its worth.
        /// </summary>
        public float Points => (Quality(0) + Quality(1)) * 0.5f * (Dropped ? 0.35f : 1f);

        private void Update()
        {
            if (jelly != null) jelly.Firmness = Firmness;
        }

        private void Refresh()
        {
            for (int i = 0; i < 2; i++)
            {
                Tint(i);
                SideStage now = StageOf(i);
                if (now == shown[i]) continue;
                shown[i] = now;
                if (now == SideStage.Burnt) ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, transform.position + Vector3.up * 0.03f, Vector3.up, 10, 0.05f, 0.6f, 25f);
            }
            SideStage a = shown[0], b = shown[1];
            Stage whole = a == SideStage.Burnt || b == SideStage.Burnt ? Stage.Burnt
                : a == SideStage.Done && b == SideStage.Done ? Stage.Done
                : a == SideStage.Done || b == SideStage.Done ? Stage.Half : Stage.Raw;
            if (whole == Current) return;
            ShowShape(whole);
            if (whole == Stage.Done) ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, transform.position + Vector3.up * 0.04f, Vector3.up, 8, 0.04f, 0.8f, 20f, new Color(1f, 0.95f, 0.7f));
        }

        private void ShowShape(Stage stage)
        {
            Current = stage;
            foreach (Transform child in transform)
                if (System.Enum.TryParse(child.name, out Stage s)) child.gameObject.SetActive(s == stage);
        }

        /// <summary>The colour a side shows at its heat: raw, clouding to set, browning, black.</summary>
        public static Color ColourAt(int side, float heat)
        {
            if (heat < DoneAt) return Color.Lerp(RawColour, DoneColour[side], Mathf.SmoothStep(0f, 1f, heat / DoneAt));
            if (heat <= PerfectUntil) return DoneColour[side];
            if (heat < BurntAt) return Color.Lerp(DoneColour[side], BrownColour[side], (heat - PerfectUntil) / (BurntAt - PerfectUntil));
            return Black;
        }

        private void Tint(int side)
        {
            Color c = ColourAt(side, Sides[side]);
            foreach (Material m in side == 1 ? topMats : bottomMats)
            {
                m.color = c;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            }
        }
    }
}
