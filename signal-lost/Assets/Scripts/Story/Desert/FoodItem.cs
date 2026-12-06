using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// One piece of Cavendish's fry-up in the physics pan (docs/desert-revamp.md, reworked 11-28): a fried egg or a rasher
    /// of cactus bacon. Whichever side lies on the pan cooks. Its stage shows on the food itself, with no meters
    /// (Lawson: "color/shape variants of the food that clearly indicate the stage of cooking ... per side and in all"):
    /// <list type="bullet">
    /// <item><b>Each side</b> is coloured by its own stage: raw (glassy grey for an egg, green for bacon), done (white for an
    /// egg's top, golden for its underside; crisp bronze for bacon) or burnt (black). An egg's rim is its underside's colour,
    /// so how the bottom is doing shows without flipping it.</item>
    /// <item><b>The whole piece</b> changes shape: Raw (neither side done), Half (one side), Done (both), Burnt (either side
    /// burnt). Its holder has a child model for each, named by stage (tools/blender/desert_fryup.py).</item>
    /// </list>
    /// </summary>
    public sealed class FoodItem : MonoBehaviour
    {
        public enum Kind { Egg, Bacon }
        public enum Stage { Raw, Half, Done, Burnt }
        public enum SideStage { Raw, Done, Burnt }

        // A side's heat: done from 1, burnt from 2.2.
        public const float DoneAt = 1f, BurntAt = 2.2f;

        public Kind FoodKind { get; private set; }
        public float[] Sides { get; } = new float[2];
        public bool OnPan { get; private set; }
        public bool Dropped { get; set; }
        public Rigidbody Body { get; private set; }
        public Stage Current { get; private set; } = Stage.Raw;

        private Transform pan;
        private Collider panFloor;
        private float rate;
        private bool touching;
        private Material[] topMats = new Material[0], bottomMats = new Material[0];
        private readonly SideStage[] shown = { SideStage.Raw, SideStage.Raw };
        private Color[] raw = new Color[2], done = new Color[2], burnt = new Color[2]; // [0] underside, [1] top

        public void Init(Kind kind, Transform panRoot, Collider floor)
        {
            FoodKind = kind;
            pan = panRoot;
            panFloor = floor;
            Body = GetComponent<Rigidbody>();
            Color black = new Color(0.1f, 0.08f, 0.07f);
            if (kind == Kind.Egg)
            {
                rate = 0.14f; // done in about 7 s on a side, burnt about 9 s after that
                raw[0] = raw[1] = new Color(0.55f, 0.62f, 0.66f);
                done[1] = new Color(0.98f, 0.97f, 0.93f);
                done[0] = new Color(0.9f, 0.66f, 0.32f);
            }
            else
            {
                rate = 0.16f;
                raw[0] = raw[1] = new Color(0.4f, 0.78f, 0.48f);
                done[0] = done[1] = new Color(0.72f, 0.28f, 0.13f);
            }
            burnt[0] = burnt[1] = black;
            var tops = new System.Collections.Generic.List<Material>();
            var bottoms = new System.Collections.Generic.List<Material>();
            string top = kind == Kind.Egg ? "EggTop" : "BaconTop", bottom = kind == Kind.Egg ? "EggBottom" : "BaconBottom";
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.materials)
                {
                    if (m.name.Contains(top)) tops.Add(m);
                    else if (m.name.Contains(bottom)) bottoms.Add(m);
                }
            topMats = tops.ToArray();
            bottomMats = bottoms.ToArray();
            Tint(0, SideStage.Raw);
            Tint(1, SideStage.Raw);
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
            int down = DownSide();
            Sides[down] += rate * dt;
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

        /// <summary>1 for a piece done on both sides, 0.5 for one side, 0 raw, burnt or dropped.</summary>
        public float Points => Dropped ? 0f : Current == Stage.Done ? 1f : Current == Stage.Half ? 0.5f : 0f;

        private void Refresh()
        {
            for (int i = 0; i < 2; i++)
            {
                SideStage now = StageOf(i);
                if (now == shown[i]) continue;
                shown[i] = now;
                Tint(i, now);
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

        private void Tint(int side, SideStage stage)
        {
            Color c = stage == SideStage.Raw ? raw[side] : stage == SideStage.Done ? done[side] : burnt[side];
            foreach (Material m in side == 1 ? topMats : bottomMats)
            {
                m.color = c;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            }
        }
    }
}
