using System.Collections.Generic;
using SignalLost.Mudlands;
using UnityEngine;

namespace SignalLost.Melee
{
    /// <summary>
    /// Code-built models for the melee gear (docs/melee-rage.md), in the mining laser's style: dark machined housings,
    /// copper coils and glowing gauss-blue cores.
    /// - Gaussian Brass Knuckles: a brass duster (four finger rings, a studded striking plate) with a gauss coil housing,
    ///   fitted onto the mechanic's glove bones so the fingers stay in their rings as the hand closes (first person), and
    ///   as a standalone duster for a shop icon.
    /// - Moon Shoes: puffy silver moon boots with glowing bands, on a copper spring between the outsole and the midsole,
    ///   sized round the pockets figure's leg.
    /// The gloves' knuckles are worn in first person. Since 12-07 the Moon Shoes are sold at Eugene's: the editor's
    /// MeleeGearIcons saves one shoe as the pockets figure's part and renders the pair as the shop icon. The duster is
    /// still unused, ready for a knuckles icon.
    /// </summary>
    public static class MeleeGearModels
    {
        public static readonly Color Brass = new Color(0.86f, 0.68f, 0.3f);
        public static readonly Color BrassDark = new Color(0.62f, 0.46f, 0.18f);
        public static readonly Color Gunmetal = new Color(0.12f, 0.14f, 0.16f);
        public static readonly Color Copper = new Color(0.8f, 0.46f, 0.24f);
        public static readonly Color Silver = new Color(0.74f, 0.76f, 0.8f);
        public static readonly Color SoleWhite = new Color(0.95f, 0.94f, 0.9f);
        public static readonly Color Strap = new Color(0.24f, 0.25f, 0.29f);
        private const float GlowStrength = 2.4f;

        // Finger knuckle joints on MechanicModel's hand, index to pinky: x = -(1.5 - i) * 0.0205 * side.
        private static float FingerX(int i, float side) => -(1.5f - i) * 0.0205f * side;

        // ---------- Gaussian Brass Knuckles ----------

        /// <summary>
        /// Fits the knuckles onto a MechanicModel hand (its root, with the "Finger 1".."Finger 4" bones): a ring round each
        /// finger's first segment, the striking plate across them and the coil housing on the back of the hand. Returns
        /// every part (to show and hide them) and the glowing ones (to pulse them).
        /// </summary>
        public static (List<GameObject> parts, List<Renderer> glowing) FitKnuckles(Transform hand, float side, bool shadows = false)
        {
            var parts = new List<GameObject>();
            var glowing = new List<Renderer>();
            for (int i = 0; i < 4; i++)
            {
                Transform finger = hand.Find("Finger " + (i + 1));
                if (finger == null) continue;
                parts.Add(MudArt.Part(finger, "Knuckle Ring", Vector3.zero, Quaternion.identity, "MeleeKnuckleRing", FingerRing, shadows).gameObject);
                if (i != 1) continue;
                // The plate rides on the second finger, reaching across all four (they close together in a fist).
                Transform plate = MudArt.Part(finger, "Striking Plate", new Vector3(-FingerX(1, side), 0f, 0f), Quaternion.identity,
                    side > 0f ? "MeleeKnucklePlateR" : "MeleeKnucklePlateL", kit => StrikingPlate(kit, side), shadows);
                parts.Add(plate.gameObject);
                glowing.Add(plate.GetComponent<Renderer>());
            }
            Transform coil = MudArt.Part(hand, "Gauss Coil", new Vector3(0.002f * side, 0f, 0f), Quaternion.identity, "MeleeKnuckleCoil", CoilHousing, shadows);
            parts.Add(coil.gameObject);
            glowing.Add(coil.GetComponent<Renderer>());
            return (parts, glowing);
        }

        // A brass ring round a finger's first segment (bone space: the finger runs along +Z, its back faces +Y).
        private static void FingerRing(MeshKit kit)
        {
            const float radius = 0.0175f, z = 0.012f;
            var path = new Vector3[13];
            for (int k = 0; k < path.Length; k++)
            {
                float a = k / (float)(path.Length - 1) * Mathf.PI * 2f;
                path[k] = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, z);
            }
            kit.Tube(path, 0.005f, 6, Brass);
        }

        // The striking plate over the backs of the four rings, studded at each finger, with a glowing seam (bone space of
        // the second finger, shifted so x = 0 is the middle of the hand). It reaches back past the knuckles so its top
        // edge shows over a closed fist.
        private static void StrikingPlate(MeshKit kit, float side)
        {
            kit.Box(new Vector3(0f, 0.0225f, 0.006f), new Vector3(0.1f, 0.008f, 0.038f), BrassDark);
            kit.Box(new Vector3(0f, 0.0272f, 0.006f), new Vector3(0.092f, 0.002f, 0.007f), GaussFx.Energy, GlowStrength);
            for (int i = 0; i < 4; i++)
            {
                float x = FingerX(i, side);
                kit.Prism(new Vector3(x, 0.026f, 0.016f), Quaternion.identity, 0.0075f, 0.004f, 0.009f, 6, Brass);
            }
        }

        // The gauss coil housing on the back of the hand (hand space: back of the hand +Y, fingers +Z): a low dark cradle
        // with a glowing cyan core across it between copper windings.
        private static void CoilHousing(MeshKit kit)
        {
            kit.Box(new Vector3(0f, 0.03f, -0.014f), new Vector3(0.062f, 0.007f, 0.04f), Gunmetal);
            kit.Rod(new Vector3(-0.033f, 0.04f, -0.014f), new Vector3(0.033f, 0.04f, -0.014f), 0.0095f, 8, GaussFx.Energy, GlowStrength);
            for (int k = 0; k < 4; k++)
            {
                float x = -0.021f + k * 0.014f;
                kit.Rod(new Vector3(x - 0.0022f, 0.04f, -0.014f), new Vector3(x + 0.0022f, 0.04f, -0.014f), 0.0115f, 8, Copper);
            }
            kit.Box(new Vector3(-0.036f, 0.037f, -0.014f), new Vector3(0.006f, 0.016f, 0.026f), Gunmetal);
            kit.Box(new Vector3(0.036f, 0.037f, -0.014f), new Vector3(0.006f, 0.016f, 0.026f), Gunmetal);
            // Leads down to the plate.
            kit.Rod(new Vector3(-0.02f, 0.032f, 0.006f), new Vector3(-0.02f, 0.026f, 0.028f), 0.002f, 4, Copper);
            kit.Rod(new Vector3(0.02f, 0.032f, 0.006f), new Vector3(0.02f, 0.026f, 0.028f), 0.002f, 4, Copper);
        }

        /// <summary>The knuckles on their own (shop and pockets icon): four rings, the studded plate, a grip bar and the coil.</summary>
        public static void KnuckleDuster(MeshKit kit)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = -0.042f + i * 0.028f;
                var path = new Vector3[13];
                for (int k = 0; k < path.Length; k++)
                {
                    float a = k / (float)(path.Length - 1) * Mathf.PI * 2f;
                    path[k] = new Vector3(x + Mathf.Cos(a) * 0.0125f, Mathf.Sin(a) * 0.0125f, 0f);
                }
                kit.Tube(path, 0.0045f, 6, Brass);
                kit.Prism(new Vector3(x, 0.021f, 0f), Quaternion.identity, 0.0065f, 0.0035f, 0.008f, 6, Brass);
            }
            kit.Box(new Vector3(0f, 0.017f, 0f), new Vector3(0.118f, 0.007f, 0.022f), BrassDark);
            kit.Box(new Vector3(0f, 0.0215f, 0.0112f), new Vector3(0.11f, 0.003f, 0.002f), GaussFx.Energy, GlowStrength);
            // The palm grip underneath, bowed toward the palm.
            kit.Tube(new[] { new Vector3(-0.054f, -0.006f, 0f), new Vector3(-0.03f, -0.026f, 0f), new Vector3(0.03f, -0.026f, 0f), new Vector3(0.054f, -0.006f, 0f) },
                0.006f, 6, BrassDark);
            // The coil housing riding on top of the plate.
            kit.Box(new Vector3(0f, 0.029f, -0.004f), new Vector3(0.08f, 0.012f, 0.02f), Gunmetal);
            kit.Rod(new Vector3(-0.036f, 0.04f, -0.004f), new Vector3(0.036f, 0.04f, -0.004f), 0.0068f, 8, GaussFx.Energy, GlowStrength);
            for (int k = 0; k < 5; k++)
            {
                float x = -0.026f + k * 0.013f;
                kit.Rod(new Vector3(x - 0.002f, 0.04f, -0.004f), new Vector3(x + 0.002f, 0.04f, -0.004f), 0.009f, 8, Copper);
            }
        }

        // ---------- Moon Shoes ----------

        // The silver upper's knots, bottom to top (y, half width, back, front), in the shoe's space. Sized round the
        // pockets figure's leg (MechanicModel's suit: a rounded cone about 0.12 m in radius whose end dips to 0.018 m),
        // so the leg goes down into the opening without poking out anywhere, and narrow enough (0.134 m at the widest
        // band) that two shoes 0.27 m apart never touch.
        private static readonly (float y, float w, float b, float f)[] Upper =
        {
            (0.100f, 0.124f, -0.190f, 0.255f),
            (0.135f, 0.126f, -0.172f, 0.215f),
            (0.165f, 0.128f, -0.155f, 0.160f),
            (0.225f, 0.128f, -0.145f, 0.145f)
        };

        /// <summary>
        /// One Moon Shoe (<paramref name="side"/> 1 right, -1 left), its origin under the middle of the sole, toe +Z: a
        /// puffy moon boot about 0.46 m long, 0.27 m wide and 0.245 m tall. From the ground up: a dark rubber outsole; a
        /// gunmetal piston wrapped in one big copper spring (the moon bounce); the white midsole with a glowing band round
        /// it; the silver upper sloping up from the toe, with a white rand at its foot, an ankle strap and a glowing seam;
        /// and a padded rim round a dark opening. Every part is a closed shell that only meets its neighbours, so nothing
        /// passes through anything else. Only the spring is handed; the rest is symmetric.
        /// </summary>
        public static void MoonShoe(MeshKit kit, float side, Vector3 offset = default, float yaw = 0f, float tilt = 0f)
        {
            Quaternion turn = Quaternion.Euler(tilt, yaw, 0f);
            Vector3 At(Vector3 local) => offset + turn * local;

            // The outsole, the piston and the spring (the spring's ends sink 2 mm into the soles it joins).
            Shell(kit, At, Strap, 0f, true, true, (Outline(0.126f, -0.19f, 0.26f), 0f), (Outline(0.126f, -0.19f, 0.26f), 0.024f));
            Shell(kit, At, Gunmetal, 0f, false, false, (Outline(0.106f, -0.106f, 0.106f, 20, 2f), 0.024f), (Outline(0.106f, -0.106f, 0.106f, 20, 2f), 0.056f));
            const int turns = 2, perTurn = 20;
            var coil = new Vector3[turns * perTurn + 1];
            for (int k = 0; k < coil.Length; k++)
            {
                float t = k / (float)(coil.Length - 1), a = t * turns * Mathf.PI * 2f;
                coil[k] = At(new Vector3(Mathf.Cos(a) * 0.114f * side, 0.027f + t * 0.026f, Mathf.Sin(a) * 0.114f));
            }
            kit.Tube(coil, 0.005f, 6, Copper);

            // The midsole and its glowing band.
            Vector2[] midsole = Outline(0.128f, -0.195f, 0.265f);
            Shell(kit, At, SoleWhite, 0f, true, true, (midsole, 0.056f), (midsole, 0.1f));
            Vector2[] band = Outline(0.132f, -0.199f, 0.269f);
            Shell(kit, At, GaussFx.Energy, GlowStrength, true, true, (band, 0.072f), (band, 0.082f));

            // The upper (no bottom: it stands on the midsole; no top: the rim caps it).
            var layers = new (Vector2[], float)[Upper.Length];
            for (int i = 0; i < Upper.Length; i++) layers[i] = (Outline(Upper[i].w, Upper[i].b, Upper[i].f), Upper[i].y);
            Shell(kit, At, Silver, 0f, false, false, layers);
            // Bands round it, each following the upper's slope a few millimetres out.
            Ring(kit, At, 0.100f, 0.118f, 0.004f, SoleWhite, 0f);            // the rand
            Ring(kit, At, 0.165f, 0.190f, 0.005f, Strap, 0f);                // the ankle strap
            Ring(kit, At, 0.197f, 0.203f, 0.003f, GaussFx.Energy, GlowStrength); // the glowing seam

            // The padded rim and the dark opening the leg goes into.
            Vector2[] rim = Outline(0.133f, -0.15f, 0.15f);
            Shell(kit, At, Strap, 0f, true, true, (rim, 0.225f), (rim, 0.241f));
            Vector2[] opening = Outline(0.112f, -0.128f, 0.128f);
            Shell(kit, At, Gunmetal, 0f, false, true, (opening, 0.241f), (opening, 0.244f));
        }

        /// <summary>A pair, side by side and slightly splayed, tipped toward the viewer.</summary>
        public static void MoonShoePair(MeshKit kit)
        {
            MoonShoe(kit, -1f, new Vector3(-0.15f, 0f, -0.03f), -10f, 30f);
            MoonShoe(kit, 1f, new Vector3(0.15f, 0f, 0.03f), 10f, 30f);
        }

        // A rounded-rectangle outline in the XZ plane (a superellipse): half width, back and front.
        private static Vector2[] Outline(float halfWidth, float back, float front, int points = 28, float power = 2.6f)
        {
            var outline = new Vector2[points];
            float centre = (back + front) * 0.5f, halfLength = (front - back) * 0.5f;
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                outline[i] = new Vector2(halfWidth * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / power),
                    centre + halfLength * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2f / power));
            }
            return outline;
        }

        // The upper's outline at height y (its knots interpolated), pushed out by inflate on every side.
        private static Vector2[] UpperAt(float y, float inflate)
        {
            int k = 0;
            while (k < Upper.Length - 2 && y > Upper[k + 1].y) k++;
            float t = Mathf.InverseLerp(Upper[k].y, Upper[k + 1].y, y);
            return Outline(Mathf.Lerp(Upper[k].w, Upper[k + 1].w, t) + inflate, Mathf.Lerp(Upper[k].b, Upper[k + 1].b, t) - inflate,
                Mathf.Lerp(Upper[k].f, Upper[k + 1].f, t) + inflate);
        }

        // A band round the upper from y0 to y1 (both within one stretch between knots, so it follows the slope exactly).
        private static void Ring(MeshKit kit, System.Func<Vector3, Vector3> at, float y0, float y1, float inflate, Color color, float glow) =>
            Shell(kit, at, color, glow, true, true, (UpperAt(y0, inflate), y0), (UpperAt(y1, inflate), y1));

        // A solid through stacked outlines of the same point count: sides between each pair, and optional flat caps.
        private static void Shell(MeshKit kit, System.Func<Vector3, Vector3> at, Color color, float glow, bool bottom, bool top,
            params (Vector2[] outline, float y)[] layers)
        {
            Vector3 P(int layer, int i)
            {
                Vector2 p = layers[layer].outline[i % layers[layer].outline.Length];
                return at(new Vector3(p.x, layers[layer].y, p.y));
            }
            int n = layers[0].outline.Length;
            for (int l = 0; l + 1 < layers.Length; l++)
                for (int i = 0; i < n; i++)
                    kit.Quad(P(l, i), P(l + 1, i), P(l + 1, i + 1), P(l, i + 1), color, glow);
            if (bottom) Cap(0, false);
            if (top) Cap(layers.Length - 1, true);

            void Cap(int layer, bool up)
            {
                Vector2 sum = Vector2.zero;
                foreach (Vector2 p in layers[layer].outline) sum += p;
                Vector2 mid = sum / n;
                Vector3 centre = at(new Vector3(mid.x, layers[layer].y, mid.y));
                for (int i = 0; i < n; i++)
                    if (up) kit.Tri(centre, P(layer, i + 1), P(layer, i), color, glow);
                    else kit.Tri(centre, P(layer, i), P(layer, i + 1), color, glow);
            }
        }
    }
}
