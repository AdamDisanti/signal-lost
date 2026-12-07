using System.Collections.Generic;
using SignalLost.NPC;
using SignalLost.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.World
{
    /// <summary>What the mechanic wears on an island: colours for the suit and kit, and the hat.</summary>
    public struct MechanicLook
    {
        public Color Suit, Trim, Glove, Skin, Boot, Belt, Patch;
        public Color Hat, HatBand, Lens, Scarf;
        /// <summary>A wide-brimmed bush hat with goggles on the band; otherwise the orange work cap.</summary>
        public bool BushHat;
        /// <summary>A spotted toadstool hat (the Mudlands, 12-06); only on the code-built figure, see <see cref="Outfits"/>.</summary>
        public bool ToadstoolHat;
        public bool Neckerchief;
    }

    /// <summary>
    /// Island outfits (Lawson, 11-08): the mechanic, Cavendish and Eugene dress for the island they are on
    /// (<see cref="StageTheme"/>).
    /// <list type="bullet">
    /// <item><b>Crash Meadow</b> is how everyone starts: the orange jumpsuit and cap, Cavendish's ivory-and-teal
    /// space suit, Eugene's plain trading bucket. Nothing is added.</item>
    /// <item><b>Desert Dunes:</b> the mechanic wears a khaki jumpsuit with rust trim, suede gloves, a bush hat with
    /// goggles on the band and a neckerchief. Cavendish's suit turns sand and terracotta; he leaves off the helmet frame
    /// and lamp for a straw sun hat (ears through the brim), sunglasses and a neckerchief. Eugene plants a striped beach
    /// parasol in his bucket, and wears goggles on his eye stalks and a bandana.</item>
    /// <item><b>The Mudlands</b> (12-05, Christian: "a full swamp themed outfit ... a mushroom inspiration", only there):
    /// Cavendish's suit turns moss green with toadstool-red trim; his helmet comes off for a big spotted toadstool cap,
    /// and he wears a shawl of violet bog moss with little mushrooms sprouting from his back. Eugene trades his bucket
    /// for a hollow mossy log with toadstools growing on it. The Mudlands has no <see cref="StageTheme"/> (the mechanic
    /// keeps the meadow look there); <see cref="IslandOutfit"/> on the two of them asks for this look.
    /// 12-06 (Christian: a costume for the player in the Mudlands): the Mudlands now has a Swamp <see cref="StageTheme"/>
    /// (MudlandsBuilder), and the mechanic wears a moss-olive suit with toadstool-red trim, dark rubber gloves, muddy
    /// boots, a hide belt and a bog-moss neckerchief. On the pockets figure, the boat and the drone/combo views he also
    /// wears a red toadstool hat with cream spots and a gill rim; the world body has no hat mesh for it, so without the
    /// propeller hat it shows the work cap in the hat colour.</item>
    /// </list>
    /// The extra pieces are low-poly shapes built at runtime and ride on the models' own parts, so they follow the
    /// seat drop, the crab's eye stalks and so on. Only the looks change; nobody's collisions, size or behaviour does.
    /// </summary>
    public static class Outfits
    {
        private const string Marker = "Island Outfit";

        private static readonly Color Khaki = new Color(0.8f, 0.68f, 0.47f);
        private static readonly Color Sand = new Color(0.86f, 0.76f, 0.56f);
        private static readonly Color Rust = new Color(0.72f, 0.3f, 0.2f);
        private static readonly Color Terracotta = new Color(0.7f, 0.37f, 0.23f);
        private static readonly Color Straw = new Color(0.88f, 0.75f, 0.45f);
        private static readonly Color Cream = new Color(0.95f, 0.91f, 0.82f);
        private static readonly Color Shade = new Color(0.07f, 0.08f, 0.1f);
        private static readonly Color Brass = new Color(0.82f, 0.63f, 0.28f);
        private static readonly Color Pole = new Color(0.45f, 0.3f, 0.18f);

        private static readonly Dictionary<Color, Material> Paints = new Dictionary<Color, Material>();
        private static readonly Dictionary<(Material, Color), Material> Recoloured = new Dictionary<(Material, Color), Material>();

        // ---------- The mechanic ----------

        public static MechanicLook Mechanic(IslandLook look)
        {
            // The usual look is the mechanic model's own colours.
            var meadow = new MechanicLook
            {
                Suit = MechanicModel.Suit, Trim = MechanicModel.Cream, Glove = MechanicModel.Glove, Skin = MechanicModel.Skin,
                Boot = MechanicModel.Boot, Belt = MechanicModel.Belt, Patch = MechanicModel.Teal, Hat = MechanicModel.Suit
            };
            if (look == IslandLook.Swamp)
            {
                MechanicLook swamp = meadow;
                swamp.Suit = new Color(0.4f, 0.45f, 0.27f);
                swamp.Trim = new Color(0.62f, 0.2f, 0.28f);  // Cavendish's toadstool red
                swamp.Glove = new Color(0.22f, 0.27f, 0.2f); // rubber
                swamp.Boot = new Color(0.33f, 0.24f, 0.16f); // caked in mud
                swamp.Belt = new Color(0.34f, 0.26f, 0.2f);  // hide
                swamp.Hat = new Color(0.62f, 0.2f, 0.28f);
                swamp.HatBand = new Color(0.86f, 0.8f, 0.7f); // the toadstool's spots and gills
                swamp.Scarf = new Color(0.42f, 0.33f, 0.52f); // bog moss, as Cavendish's ruff
                swamp.ToadstoolHat = true;
                swamp.Neckerchief = true;
                return swamp;
            }
            if (look != IslandLook.Desert) return meadow;
            MechanicLook desert = meadow;
            desert.Suit = Khaki;
            desert.Trim = Rust;
            desert.Glove = new Color(0.78f, 0.62f, 0.42f);
            desert.Boot = new Color(0.52f, 0.36f, 0.22f);
            desert.Hat = new Color(0.64f, 0.56f, 0.36f);
            desert.HatBand = Rust;
            desert.Lens = Shade;
            desert.Scarf = Rust;
            desert.BushHat = true;
            desert.Neckerchief = true;
            return desert;
        }

        // ---------- Cavendish and Eugene ----------

        /// <summary>Dresses an NPC for <paramref name="look"/> (once). The meadow look is the models as they are.</summary>
        public static void Dress(NpcActor actor, IslandLook look)
        {
            if (actor == null || look == IslandLook.Meadow || actor.Kind == NpcActor.Role.Local || actor.transform.Find(Marker) != null) return;
            new GameObject(Marker).transform.SetParent(actor.transform, false);
            if (look == IslandLook.Swamp)
            {
                if (actor.Kind == NpcActor.Role.Cavendish) DressCavendishSwamp(actor.transform);
                else DressMerchantSwamp(actor.transform);
                return;
            }
            if (actor.Kind == NpcActor.Role.Cavendish) DressCavendish(actor.transform);
            else DressMerchant(actor.transform);
        }

        // ---------- The Mudlands (12-05): moss and mushrooms ----------

        private static readonly Color Moss = new Color(0.29f, 0.4f, 0.33f);
        private static readonly Color CapRed = new Color(0.62f, 0.2f, 0.28f);
        private static readonly Color Gill = new Color(0.86f, 0.8f, 0.7f);
        private static readonly Color Stem = new Color(0.82f, 0.78f, 0.68f);
        private static readonly Color BogMoss = new Color(0.42f, 0.33f, 0.52f);
        private static readonly Color BogMossDark = new Color(0.3f, 0.23f, 0.38f);
        private static readonly Color LogBark = new Color(0.34f, 0.26f, 0.2f);
        private static readonly Color CutWood = new Color(0.5f, 0.4f, 0.3f);
        private static readonly Color SpotGlow = new Color(0.75f, 1f, 0.88f);

        private static void DressCavendishSwamp(Transform root)
        {
            Transform visual = Find(root, "Visual") ?? root;
            Transform head = Find(visual, "CavendishHead");
            Transform body = Find(visual, "CavendishBody");
            if (head == null || body == null) return; // only the capybara model
            Recolour(visual, "CavSuit", Moss);
            Recolour(visual, "CavAccent", CapRed);
            Recolour(visual, "CavMetal", LogBark); // the pack frame and the neck ring: bent wood, not steel, with the helmet off
            foreach (string part in new[] { "CavendishHelmet", "CavendishAntennaLight" })
            {
                Transform hidden = Find(visual, part);
                if (hidden != null) hidden.gameObject.SetActive(false);
            }
            Renderer headPart = head.GetComponent<Renderer>(), bodyPart = body.GetComponent<Renderer>();
            Renderer earL = Part(visual, "CavendishEarL"), earR = Part(visual, "CavendishEarR");
            if (headPart == null || bodyPart == null || earL == null || earR == null) return;
            Bounds skull = LocalBounds(visual, headPart), torso = LocalBounds(visual, bodyPart);
            Bounds l = LocalBounds(visual, earL), r = LocalBounds(visual, earR);
            float earZ = (l.center.z + r.center.z) * 0.5f, earGap = Mathf.Abs(l.center.x - r.center.x);

            // A toadstool cap worn as a hat, just in front of his ears. 12-05: sat down onto his head, not floated over it:
            // its rim rests where the head's surface is under the rim, its dome reaches over the crown, and only a ring of
            // gills shows under the rim (his ears poke up through it).
            float capX = skull.center.x, capZ = earZ + 0.1f, radius = earGap * 0.5f + 0.05f;
            float crown = TopNear(visual, headPart, capX, capZ, 0.06f);
            if (float.IsNaN(crown)) crown = HighestNear(visual, headPart, capZ, 0.06f);
            float rim = 0f;
            int rims = 0;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                float y = TopNear(visual, headPart, capX + Mathf.Cos(a) * radius * 0.8f, capZ + Mathf.Sin(a) * radius * 0.8f, 0.05f);
                if (float.IsNaN(y)) continue;
                rim += y;
                rims++;
            }
            rim = rims > 0 ? rim / rims : crown - 0.1f;
            float baseY = Mathf.Lerp(rim, crown, 0.3f);
            Transform cap = Empty(visual, "Toadstool Cap", new Vector3(capX, baseY, capZ), Quaternion.Euler(-3f, 0f, 0f));
            Toadstool(cap, radius, crown - baseY + 0.12f, 7);
            cap.SetParent(head, true);

            // The helmet's neck ring stays on the suit with the helmet off and stood clear of his neck: fill it with a ruff of
            // bog moss from the ring in to the neck, so it reads as a mossy collar.
            MossCollar(visual, bodyPart, torso, body);

            // Bog moss in clumps and three little mushrooms growing out of his back (the pack included), each one set into
            // the surface right under it.
            var spots = new (float x, float z, bool shroom, float size)[]
            {
                (-0.1f, 0.05f, false, 0.11f), (0.11f, 0.12f, false, 0.09f), (0f, -0.12f, false, 0.12f), (-0.13f, -0.32f, false, 0.08f),
                (0.12f, -0.4f, false, 0.1f), (-0.06f, -0.22f, true, 0.09f), (0.08f, -0.3f, true, 0.07f), (-0.02f, -0.5f, true, 0.06f)
            };
            foreach ((float x, float z, bool shroom, float size) in spots)
            {
                float px = torso.center.x + x, pz = torso.center.z + torso.extents.z * z;
                float top = TopNear(visual, bodyPart, px, pz, 0.06f);
                if (float.IsNaN(top)) continue;
                if (!shroom)
                {
                    Transform clump = Empty(visual, "Moss Clump", new Vector3(px, top - size * 0.25f, pz), Quaternion.Euler(0f, x * 300f, 0f));
                    AddMesh(clump, "Moss", Lathe(new[] { new Vector2(size, 0f), new Vector2(size * 0.85f, size * 0.32f), new Vector2(size * 0.45f, size * 0.52f), new Vector2(0f, size * 0.58f) }, 7, false),
                        z < -0.2f ? BogMossDark : BogMoss);
                    clump.localScale = new Vector3(1f, 1f, 1.3f);
                    clump.SetParent(body, true);
                    continue;
                }
                Transform mushroom = Empty(visual, "Back Mushroom", new Vector3(px, top - 0.03f, pz), Quaternion.Euler(z * 20f, 0f, -x * 60f));
                AddMesh(mushroom, "Stem", Lathe(new[] { new Vector2(size * 0.35f, 0f), new Vector2(size * 0.3f, size * 1.4f), new Vector2(0f, size * 1.45f) }, 6, false), Stem);
                Transform capPart = Empty(mushroom, "Cap", new Vector3(0f, size * 1.3f, 0f), Quaternion.identity);
                Toadstool(capPart, size, size * 0.7f, 3);
                mushroom.SetParent(body, true);
            }
        }

        // The body mesh's CavMetal ring at the neck (the pack frame is the other CavMetal part, further back): a flat moss
        // ruff in its plane, from just inside the neck out to the ring.
        private static void MossCollar(Transform visual, Renderer bodyPart, Bounds torso, Transform body)
        {
            var filter = bodyPart.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return;
            Material[] materials = bodyPart.sharedMaterials;
            Mesh mesh = filter.sharedMesh;
            Matrix4x4 toVisual = visual.worldToLocalMatrix * bodyPart.transform.localToWorldMatrix;
            Vector3[] verts = mesh.vertices;
            var ring = new List<Vector3>();
            for (int sub = 0; sub < mesh.subMeshCount && sub < materials.Length; sub++)
            {
                if (materials[sub] == null || !materials[sub].name.StartsWith("CavMetal")) continue;
                foreach (int index in mesh.GetTriangles(sub))
                {
                    Vector3 p = toVisual.MultiplyPoint3x4(verts[index]);
                    if (p.z > torso.center.z + torso.extents.z * 0.45f) ring.Add(p);
                }
            }
            if (ring.Count < 6) return;
            Vector3 centre = Vector3.zero;
            foreach (Vector3 p in ring) centre += p;
            centre /= ring.Count;
            float radius = 0f;
            foreach (Vector3 p in ring) radius += Vector3.Distance(p, centre);
            radius /= ring.Count;
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < ring.Count; i++)
            {
                Vector3 n = Vector3.Cross(ring[i] - centre, ring[(i + ring.Count / 3) % ring.Count] - centre);
                if (Vector3.Dot(n, Vector3.forward) < 0f) n = -n;
                normal += n;
            }
            if (normal.sqrMagnitude < 1e-8f) normal = Vector3.forward;
            Transform collar = Empty(visual, "Moss Collar", centre, Quaternion.FromToRotation(Vector3.up, normal.normalized));
            AddMesh(collar, "Ruff", Lathe(new[]
            {
                new Vector2(radius * 1.02f, -0.025f), new Vector2(radius * 1.02f, 0.02f), new Vector2(radius * 0.75f, 0.045f),
                new Vector2(radius * 0.42f, 0.03f), new Vector2(radius * 0.42f, -0.03f), new Vector2(radius * 0.75f, -0.045f)
            }, 10, true), BogMoss);
            for (int i = 0; i < 10; i++)
            {
                float a = (i + 0.5f) / 10f * Mathf.PI * 2f;
                Box(collar, "Tuft", i % 2 == 0 ? BogMossDark : BogMoss, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 1.04f,
                    new Vector3(0.05f, 0.06f, 0.035f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }
            collar.SetParent(body, true);
        }

        private static void DressMerchantSwamp(Transform root)
        {
            Transform socket = Find(root, "Shell Socket");
            if (socket == null) return;
            // The shell model is the socket's child (HermitCrabRig mounts it there and flips it to hide): build on it.
            Transform shellRoot = socket.childCount > 0 ? socket.GetChild(0) : socket;
            var shell = new List<Renderer>(shellRoot.GetComponentsInChildren<Renderer>(true));
            shell.RemoveAll(r => r is ParticleSystemRenderer || !r.gameObject.activeInHierarchy);
            if (shell.Count == 0) return;
            Bounds bucket = LocalBounds(shellRoot, shell[0]);
            foreach (Renderer part in shell) bucket.Encapsulate(LocalBounds(shellRoot, part));
            foreach (Renderer part in shell) part.enabled = false; // the bucket stays (and flips), just unseen

            // A hollow log on his back, its open end where the bucket's mouth was (+Z), bark outside, the cut end pale. Sized
            // to his body, not the bucket (a log as wide as the bucket swallowed him whole).
            Transform bodyPart = Find(root, "Body");
            Renderer bodyRenderer = bodyPart != null ? bodyPart.GetComponent<Renderer>() : null;
            Bounds torso = bodyRenderer != null ? LocalBounds(shellRoot, bodyRenderer) : new Bounds(bucket.center, bucket.size * 0.6f);
            float outer = Mathf.Min(Mathf.Max(bucket.extents.x, bucket.extents.y), Mathf.Max(torso.extents.x, torso.extents.y) * 1.35f);
            float inner = outer * 0.72f, half = Mathf.Min(bucket.extents.z, outer * 1.15f);
            Vector3 axis = new Vector3(bucket.center.x, bucket.min.y + outer, bucket.max.z - half); // its mouth where the bucket's was
            Transform log = Empty(shellRoot, "Hollow Log", axis, Quaternion.Euler(90f, 0f, 0f)); // its lathe axis (Y) along +Z
            AddMesh(log, "Bark", Lathe(new[]
            {
                new Vector2(outer, -half), new Vector2(outer, half), new Vector2(inner, half),
                new Vector2(inner, -half + 0.06f), new Vector2(0f, -half + 0.06f), new Vector2(0f, -half)
            }, 9, true), LogBark);
            AddMesh(log, "Cut End", Lathe(new[] { new Vector2(outer * 1.01f, half), new Vector2(outer * 1.01f, half + 0.012f), new Vector2(inner * 0.98f, half + 0.012f), new Vector2(inner * 0.98f, half) }, 9, true), CutWood);
            // 12-05: the moss is a curved blanket lying on the log's top (it was a dome that stood off the curve), and every
            // toadstool's stem starts inside the bark, along the log's surface normal where it grows.
            AddMesh(log, "Moss", ArcShell(outer * 0.99f, outer * 0.07f, 55f, half * 0.85f, 9), BogMoss);
            var shrooms = new (float angle, float z, float size)[]
            {
                (-8f, -half * 0.25f, outer * 0.62f), (24f, half * 0.35f, outer * 0.36f), (68f, -half * 0.3f, outer * 0.2f), (80f, half * 0.02f, outer * 0.15f),
            };
            foreach ((float angle, float z, float size) in shrooms)
            {
                float a = angle * Mathf.Deg2Rad, sink = outer - size * 0.18f;
                var at = new Vector3(axis.x + Mathf.Sin(a) * sink, axis.y + Mathf.Cos(a) * sink, axis.z + z);
                Transform shroom = Empty(shellRoot, "Toadstool", at, Quaternion.Euler(0f, 0f, -angle));
                AddMesh(shroom, "Stem", Lathe(new[] { new Vector2(size * 0.28f, 0f), new Vector2(size * 0.22f, size * 0.95f), new Vector2(0f, size)}, 7, false), Stem);
                Transform head = Empty(shroom, "Cap", new Vector3(0f, size * 0.88f, 0f), Quaternion.identity);
                Toadstool(head, size, size * 0.62f, size > outer * 0.3f ? 6 : 3);
            }

            // Its speech bubbles float above the tallest toadstool.
            NpcDialogue voice = root.GetComponentInChildren<NpcDialogue>(true);
            if (voice != null) voice.transform.position += Vector3.up * (outer * 1.4f * root.lossyScale.y);
        }

        // A toadstool cap's dome, as (radius fraction, height fraction) from the rim in to the top.
        private static readonly Vector2[] CapProfile = { new Vector2(1f, 0f), new Vector2(0.96f, 0.35f), new Vector2(0.78f, 0.72f), new Vector2(0.42f, 0.95f), new Vector2(0f, 1f) };

        /// <summary>
        /// A toadstool cap at <paramref name="parent"/>'s origin: a red dome, a ring of pale gills under its rim, glowing
        /// spots set into its surface.
        /// </summary>
        private static void Toadstool(Transform parent, float radius, float height, int spots)
        {
            var profile = new Vector2[CapProfile.Length];
            for (int i = 0; i < profile.Length; i++) profile[i] = new Vector2(CapProfile[i].x * radius, CapProfile[i].y * height);
            AddMesh(parent, "Cap", Lathe(profile, 10, false), CapRed);
            AddMesh(parent, "Gills", Lathe(new[] { new Vector2(radius * 0.6f, height * 0.18f), new Vector2(radius * 0.99f, -0.004f), new Vector2(radius * 0.99f, 0.004f), new Vector2(radius * 0.6f, height * 0.2f) }, 10, true), Gill);
            for (int i = 0; i < spots; i++)
            {
                float a = i * 2.4f, ring = i == 0 ? 0f : 0.45f + 0.25f * (i % 2);
                float h = CapSurface(ring) * height;
                var at = new Vector3(Mathf.Cos(a) * radius * ring, h - height * 0.02f, Mathf.Sin(a) * radius * ring);
                Vector3 normal = new Vector3(at.x / Mathf.Max(radius * radius, 1e-4f) * height, 1f, at.z / Mathf.Max(radius * radius, 1e-4f) * height);
                Transform spot = Box(parent, "Spot", SpotGlow, at, new Vector3(radius * 0.2f, height * 0.08f, radius * 0.2f), Quaternion.FromToRotation(Vector3.up, normal));
                // 12-05: plain pale spots; an emissive material bloomed into a blinding glare under the game's post-processing.
            }
        }

        // The cap's height fraction at a radius fraction (along CapProfile).
        private static float CapSurface(float ring)
        {
            for (int i = 0; i < CapProfile.Length - 1; i++)
            {
                Vector2 a = CapProfile[i], b = CapProfile[i + 1];
                if (ring <= a.x && ring >= b.x) return Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(a.x, b.x, ring));
            }
            return 1f;
        }

        /// <summary>A curved blanket (both faces drawn) over the top of a cylinder whose axis is Y, its top toward -Z.</summary>
        private static Mesh ArcShell(float radius, float thickness, float halfAngle, float halfLength, int segments)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                // Each side gets its own vertices: two windings sharing vertices average to a zero normal, which lit as NaN
                // and bloomed into a blinding white glare (12-05).
                int i = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d, a, b, c, d });
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3, i + 4, i + 6, i + 5, i + 4, i + 7, i + 6 });
            }
            Vector3 At(float deg, float y, float r) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, -Mathf.Cos(deg * Mathf.Deg2Rad) * r);
            for (int s = 0; s < segments; s++)
            {
                float a0 = Mathf.Lerp(-halfAngle, halfAngle, s / (float)segments), a1 = Mathf.Lerp(-halfAngle, halfAngle, (s + 1) / (float)segments);
                Quad(At(a0, -halfLength, radius + thickness), At(a1, -halfLength, radius + thickness), At(a1, halfLength, radius + thickness), At(a0, halfLength, radius + thickness));
                Quad(At(a0, -halfLength, radius), At(a0, -halfLength, radius + thickness), At(a1, -halfLength, radius + thickness), At(a1, -halfLength, radius));
                Quad(At(a0, halfLength, radius), At(a1, halfLength, radius), At(a1, halfLength, radius + thickness), At(a0, halfLength, radius + thickness));
            }
            foreach (float edge in new[] { -halfAngle, halfAngle })
                Quad(At(edge, -halfLength, radius), At(edge, halfLength, radius), At(edge, halfLength, radius + thickness), At(edge, -halfLength, radius + thickness));
            var mesh = new Mesh { name = "Outfit Moss Blanket" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// The top of a part's surface over (x, z) in <paramref name="space"/>: the highest point of its triangles there,
        /// sampled over a small disc of <paramref name="radius"/> (NaN where the part isn't under it).
        /// </summary>
        private static float TopNear(Transform space, Renderer part, float x, float z, float radius)
        {
            var filter = part.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return float.NaN;
            Matrix4x4 toSpace = space.worldToLocalMatrix * part.transform.localToWorldMatrix;
            Vector3[] verts = filter.sharedMesh.vertices;
            int[] tris = filter.sharedMesh.triangles;
            for (int i = 0; i < verts.Length; i++) verts[i] = toSpace.MultiplyPoint3x4(verts[i]);
            float best = float.NaN;
            for (int k = 0; k < 5; k++)
            {
                Vector2 p = k == 0 ? new Vector2(x, z) : new Vector2(x + (k == 1 ? radius : k == 2 ? -radius : 0f), z + (k == 3 ? radius : k == 4 ? -radius : 0f));
                for (int t = 0; t < tris.Length; t += 3)
                {
                    Vector3 a = verts[tris[t]], b = verts[tris[t + 1]], c = verts[tris[t + 2]];
                    // Barycentric test in the XZ plane, then the height of the triangle's plane there.
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-9f) continue;
                    float u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.y - c.z)) / d;
                    float v = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.y - c.z)) / d;
                    if (u < 0f || v < 0f || u + v > 1f) continue;
                    float y = u * a.y + v * b.y + (1f - u - v) * c.y;
                    if (float.IsNaN(best) || y > best) best = y;
                }
                if (k == 0 && !float.IsNaN(best)) break; // the centre hit: that's the surface
            }
            return best;
        }

        private static readonly Dictionary<Color, Material> Glows = new Dictionary<Color, Material>();

        private static Material Glow(Color color, float strength)
        {
            if (Glows.TryGetValue(color, out Material material) && material != null) return material;
            material = new Material(Paint(color)) { name = "Outfit Glow " + ColorUtility.ToHtmlStringRGB(color) };
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * strength);
            Glows[color] = material;
            return material;
        }

        private static void DressCavendish(Transform root)
        {
            Transform visual = Find(root, "Visual") ?? root;
            if (Find(visual, "CavendishHead") != null)
            {
                DressCapybara(visual);
                return;
            }
            Recolour(visual, "SuitIvory", Sand);
            Recolour(visual, "SuitTeal", Terracotta);
            foreach (string part in new[] { "Helmet lamp", "Lamp lens", "Raised helmet frame" })
            {
                Transform hidden = Find(visual, part);
                if (hidden != null) hidden.gameObject.SetActive(false);
            }
            Renderer headPart = Part(visual, "Capybara head");
            if (headPart == null) return;
            Bounds head = LocalBounds(visual, headPart);

            // A wide straw sun hat, tipped back; his round ears poke up through the brim.
            Transform hat = Empty(visual, "Sun Hat", new Vector3(head.center.x, head.max.y - 0.08f, head.center.z - 0.05f), Quaternion.Euler(-8f, 0f, 0f));
            float crown = head.extents.x * 0.8f, brim = head.extents.x * 1.6f;
            AddMesh(hat, "Brim", Lathe(new[] { new Vector2(crown, -0.01f), new Vector2(brim, -0.035f), new Vector2(brim + 0.01f, 0f), new Vector2(crown, 0.025f) }, 10, true), Straw);
            AddMesh(hat, "Crown", Lathe(new[] { new Vector2(crown, 0f), new Vector2(crown * 0.97f, 0.17f), new Vector2(crown * 0.8f, 0.25f), new Vector2(crown * 0.38f, 0.27f), new Vector2(0f, 0.255f) }, 10, false), Straw);
            AddMesh(hat, "Band", Lathe(new[] { new Vector2(crown * 1.02f, 0.015f), new Vector2(crown * 1.02f, 0.075f) }, 10, false), Rust);

            // Sunglasses over the eyes, with a bridge over the top of the muzzle and arms back toward the ears.
            Renderer right = Part(visual, "Eye"), left = Part(visual, "Eye.001");
            if (right != null && left != null)
            {
                Bounds r = LocalBounds(visual, right), l = LocalBounds(visual, left);
                float front = Mathf.Max(r.max.z, l.max.z) + 0.015f;
                foreach (Bounds eye in new[] { r, l })
                {
                    float side = Mathf.Sign(eye.center.x - head.center.x);
                    Box(visual, "Sunglass Lens", Shade, new Vector3(eye.center.x, eye.center.y, front), new Vector3(0.16f, 0.1f, 0.025f), Quaternion.identity);
                    Box(visual, "Sunglass Arm", Shade, new Vector3(eye.center.x + side * 0.08f, eye.center.y + 0.015f, (front + head.center.z) * 0.5f),
                        new Vector3(0.018f, 0.018f, Mathf.Max(0.05f, front - head.center.z)), Quaternion.identity);
                }
                float gap = Mathf.Abs(r.center.x - l.center.x);
                Box(visual, "Sunglass Bridge", Shade, new Vector3((r.center.x + l.center.x) * 0.5f, (r.center.y + l.center.y) * 0.5f + 0.025f, front),
                    new Vector3(Mathf.Max(0.05f, gap - 0.14f), 0.022f, 0.022f), Quaternion.identity);
            }

            // A neckerchief tied over the suit's collar, its point hanging down the front.
            Renderer collarPart = Part(visual, "Collar rim");
            if (collarPart != null)
            {
                Bounds collar = LocalBounds(visual, collarPart);
                float radius = collar.extents.x + 0.02f;
                Transform scarf = Empty(visual, "Neckerchief", new Vector3(collar.center.x, collar.min.y - 0.02f, collar.center.z), Quaternion.identity);
                AddMesh(scarf, "Knot", Lathe(new[] { new Vector2(radius, -0.05f), new Vector2(radius + 0.02f, 0f), new Vector2(radius, 0.05f) }, 10, false), Rust);
                AddMesh(scarf, "Point", Triangle(new Vector3(-0.18f, 0.02f, radius - 0.02f), new Vector3(0.18f, 0.02f, radius - 0.02f), new Vector3(0f, -0.22f, radius + 0.03f)), Rust);
            }
        }

        /// <summary>
        /// The four-legged capybara Cavendish (11-13): a sand suit with terracotta trim, his helmet off, a straw sun hat
        /// on the back of his head (his ears poke up behind the crown) and wraparound sunglasses on the sides of his
        /// head, over his eyes. The hat and glasses ride on his head, so they follow it as he looks around.
        /// </summary>
        private static void DressCapybara(Transform visual)
        {
            Recolour(visual, "CavSuit", Sand);
            Recolour(visual, "CavAccent", Terracotta);
            Transform helmet = Find(visual, "CavendishHelmet");
            if (helmet != null) helmet.gameObject.SetActive(false);
            Transform head = Find(visual, "CavendishHead");
            Renderer headPart = head.GetComponent<Renderer>();
            Renderer earL = Part(visual, "CavendishEarL"), earR = Part(visual, "CavendishEarR");
            if (headPart == null || earL == null || earR == null) return;
            Bounds skull = LocalBounds(visual, headPart);
            Bounds l = LocalBounds(visual, earL), r = LocalBounds(visual, earR);
            float earZ = (l.center.z + r.center.z) * 0.5f, earGap = Mathf.Abs(l.center.x - r.center.x);

            // The hat sits just in front of his ears, on top of his head.
            float crownZ = earZ + 0.14f;
            float topY = HighestNear(visual, headPart, crownZ, 0.06f);
            Transform hat = Empty(visual, "Sun Hat", new Vector3(skull.center.x, topY - 0.015f, crownZ), Quaternion.Euler(-8f, 0f, 0f));
            float crown = Mathf.Max(0.08f, earGap * 0.5f - 0.06f), brim = earGap * 0.5f + 0.16f;
            AddMesh(hat, "Brim", Lathe(new[] { new Vector2(crown, -0.01f), new Vector2(brim, -0.035f), new Vector2(brim + 0.01f, 0f), new Vector2(crown, 0.025f) }, 10, true), Straw);
            AddMesh(hat, "Crown", Lathe(new[] { new Vector2(crown, 0f), new Vector2(crown * 0.97f, 0.15f), new Vector2(crown * 0.8f, 0.22f), new Vector2(crown * 0.38f, 0.24f), new Vector2(0f, 0.23f) }, 10, false), Straw);
            AddMesh(hat, "Band", Lathe(new[] { new Vector2(crown * 1.04f, 0.015f), new Vector2(crown * 1.04f, 0.07f) }, 10, false), Rust);
            hat.SetParent(head, true);

            // Sunglasses: a dark lens over each eye on the side of his head, an arm running back toward each ear.
            foreach (string name in new[] { "CavendishEyeL", "CavendishEyeR" })
            {
                Renderer eye = Part(visual, name);
                if (eye == null) continue;
                Bounds e = LocalBounds(visual, eye);
                float side = Mathf.Sign(e.center.x - skull.center.x);
                float outside = e.center.x + side * (e.extents.x + 0.012f);
                Transform lens = Box(visual, "Sunglass Lens", Shade, new Vector3(outside, e.center.y + 0.005f, e.center.z), new Vector3(0.018f, 0.085f, 0.14f), Quaternion.identity);
                Transform arm = Box(visual, "Sunglass Arm", Shade, new Vector3(outside + side * 0.004f, e.center.y + 0.03f, (e.center.z + earZ) * 0.5f),
                    new Vector3(0.014f, 0.016f, Mathf.Max(0.05f, Mathf.Abs(e.center.z - earZ))), Quaternion.identity);
                lens.SetParent(head, true);
                arm.SetParent(head, true);
            }
        }

        /// <summary>The top of a part's mesh near <paramref name="z"/> (within <paramref name="band"/>), in <paramref name="space"/>.</summary>
        private static float HighestNear(Transform space, Renderer part, float z, float band)
        {
            var filter = part.GetComponent<MeshFilter>();
            float best = float.NegativeInfinity;
            if (filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable)
            {
                Matrix4x4 toSpace = space.worldToLocalMatrix * part.transform.localToWorldMatrix;
                foreach (Vector3 v in filter.sharedMesh.vertices)
                {
                    Vector3 p = toSpace.MultiplyPoint3x4(v);
                    if (Mathf.Abs(p.z - z) <= band && p.y > best) best = p.y;
                }
            }
            return float.IsNegativeInfinity(best) ? LocalBounds(space, part).max.y : best;
        }

        private static void DressMerchant(Transform root)
        {
            // A striped beach parasol planted in the bucket, leaning back over the shell.
            Transform socket = Find(root, "Shell Socket");
            if (socket != null)
            {
                var shell = new List<Renderer>(socket.GetComponentsInChildren<Renderer>(true));
                shell.RemoveAll(r => r is ParticleSystemRenderer || !r.gameObject.activeInHierarchy);
                if (shell.Count > 0)
                {
                    Bounds bucket = LocalBounds(root, shell[0]);
                    foreach (Renderer part in shell) bucket.Encapsulate(LocalBounds(root, part));
                    float height = bucket.size.y * 0.8f, spread = Mathf.Max(bucket.size.x, bucket.size.z) * 0.55f;
                    Transform parasol = Empty(root, "Beach Parasol", new Vector3(bucket.center.x, bucket.max.y - bucket.size.y * 0.25f, bucket.center.z),
                        Quaternion.Euler(-14f, 0f, 9f));
                    Box(parasol, "Pole", Pole, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.035f, height, 0.035f), Quaternion.identity);
                    Transform canopy = Empty(parasol, "Canopy", new Vector3(0f, height, 0f), Quaternion.identity);
                    for (int stripe = 0; stripe < 2; stripe++)
                    {
                        Vector2[] top = { new Vector2(spread, -0.02f), new Vector2(0f, spread * 0.36f) };
                        Vector2[] under = { new Vector2(0f, spread * 0.34f), new Vector2(spread, -0.03f) };
                        AddMesh(canopy, "Canopy " + stripe, Lathe(top, 10, false, stripe), stripe == 0 ? Terracotta : Cream);
                        AddMesh(canopy, "Canopy Under " + stripe, Lathe(under, 10, false, stripe), stripe == 0 ? Terracotta * 0.85f : Cream * 0.85f);
                    }
                    Box(canopy, "Finial", Pole, new Vector3(0f, spread * 0.38f, 0f), Vector3.one * 0.06f, Quaternion.identity);
                    parasol.SetParent(socket, true);

                    // Its speech bubbles float above the parasol rather than in it.
                    NpcDialogue voice = root.GetComponentInChildren<NpcDialogue>(true);
                    if (voice != null) voice.transform.position += Vector3.up * (height * root.lossyScale.y * 0.6f);
                }
            }

            // Goggles on the eye stalks: a dark lens in a brass rim in front of each eye.
            foreach (Transform eye in All(root, "Eye"))
            {
                var renderer = eye.GetComponent<Renderer>();
                if (renderer == null) continue;
                Bounds bounds = LocalBounds(root, renderer);
                float size = Mathf.Max(bounds.size.x, bounds.size.y);
                Transform goggle = Empty(root, "Goggle", new Vector3(bounds.center.x, bounds.center.y, bounds.max.z + size * 0.05f), Quaternion.identity);
                Box(goggle, "Rim", Brass, Vector3.zero, new Vector3(size * 1.12f, size * 1.12f, size * 0.12f), Quaternion.identity);
                Box(goggle, "Lens", Shade, new Vector3(0f, 0f, size * 0.05f), new Vector3(size * 0.86f, size * 0.86f, size * 0.1f), Quaternion.identity);
                goggle.SetParent(eye, true);
            }

            // A bandana knotted round the front of its body.
            Transform body = Find(root, "Body");
            var bodyRenderer = body != null ? body.GetComponent<Renderer>() : null;
            if (bodyRenderer != null)
            {
                Bounds b = LocalBounds(root, bodyRenderer);
                float y = b.max.y - b.size.y * 0.2f, z = b.max.z + 0.01f, half = b.extents.x * 0.85f;
                Transform bandana = Empty(root, "Bandana", Vector3.zero, Quaternion.identity);
                AddMesh(bandana, "Cloth", Triangle(new Vector3(b.center.x - half, y, z - 0.04f), new Vector3(b.center.x + half, y, z - 0.04f),
                    new Vector3(b.center.x, y - b.size.y * 0.45f, z + 0.02f)), Rust);
                bandana.SetParent(body, true);
            }
        }

        // ---------- Building blocks ----------

        /// <summary>A copy of each <paramref name="materialName"/> material under <paramref name="root"/> in a new colour.</summary>
        private static void Recolour(Transform root, string materialName, Color color)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || !materials[i].name.StartsWith(materialName)) continue;
                    if (!Recoloured.TryGetValue((materials[i], color), out Material copy) || copy == null)
                    {
                        copy = new Material(materials[i]) { name = materials[i].name + " (island)" };
                        if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", color);
                        if (copy.HasProperty("_Color")) copy.SetColor("_Color", color);
                        Recoloured[(materials[i], color)] = copy;
                    }
                    materials[i] = copy;
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = materials;
            }
        }

        public static Material Paint(Color color)
        {
            if (Paints.TryGetValue(color, out Material material) && material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Outfit " + ColorUtility.ToHtmlStringRGB(color) };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.2f);
            Paints[color] = material;
            return material;
        }

        private static Transform Empty(Transform parent, string name, Vector3 localPosition, Quaternion localRotation)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(parent, false);
            piece.SetLocalPositionAndRotation(localPosition, localRotation);
            return piece;
        }

        private static Transform Box(Transform parent, string name, Color color, Vector3 localPosition, Vector3 size, Quaternion localRotation)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.SetLocalPositionAndRotation(localPosition, localRotation);
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = Paint(color);
            return box.transform;
        }

        private static void AddMesh(Transform parent, string name, Mesh mesh, Color color)
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Paint(color);
            renderer.shadowCastingMode = ShadowCastingMode.On;
        }

        /// <summary>
        /// A faceted solid of revolution: <paramref name="profile"/> is (radius, height) points, listed so the solid's
        /// inside is on their left (up the outside, then in across the top), which makes the faces point outward.
        /// With <paramref name="onlyParity"/> 0 or 1, only every other segment is built (for stripes).
        /// </summary>
        public static Mesh Lathe(Vector2[] profile, int sides, bool closed, int onlyParity = -1)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            int edges = closed ? profile.Length : profile.Length - 1;
            for (int k = 0; k < edges; k++)
            {
                Vector2 a = profile[k], b = profile[(k + 1) % profile.Length];
                for (int s = 0; s < sides; s++)
                {
                    if (onlyParity >= 0 && s % 2 != onlyParity) continue;
                    float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
                    Vector3 p00 = new Vector3(Mathf.Cos(a0) * a.x, a.y, Mathf.Sin(a0) * a.x), p01 = new Vector3(Mathf.Cos(a1) * a.x, a.y, Mathf.Sin(a1) * a.x);
                    Vector3 p10 = new Vector3(Mathf.Cos(a0) * b.x, b.y, Mathf.Sin(a0) * b.x), p11 = new Vector3(Mathf.Cos(a1) * b.x, b.y, Mathf.Sin(a1) * b.x);
                    int i = vertices.Count;
                    vertices.AddRange(new[] { p00, p10, p11, p00, p11, p01 });
                    for (int t = 0; t < 6; t++) triangles.Add(i + t);
                }
            }
            var mesh = new Mesh { name = "Outfit Lathe" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A two-sided triangle (a hanging scarf or bandana point).</summary>
        private static Mesh Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            var mesh = new Mesh { name = "Outfit Cloth" };
            mesh.SetVertices(new[] { a, b, c, a, c, b });
            mesh.SetTriangles(new[] { 0, 1, 2, 3, 4, 5 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
                if (part.name == name) return part;
            return null;
        }

        private static IEnumerable<Transform> All(Transform root, string name)
        {
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
                if (part.name == name) yield return part;
        }

        private static Renderer Part(Transform root, string name)
        {
            Transform part = Find(root, name);
            return part != null ? part.GetComponent<Renderer>() : null;
        }

        /// <summary>A part's mesh bounds in <paramref name="space"/>'s own coordinates, whichever way it is turned.</summary>
        private static Bounds LocalBounds(Transform space, Renderer part)
        {
            var filter = part.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
                return new Bounds(space.InverseTransformPoint(part.bounds.center), space.InverseTransformVector(part.bounds.size));
            Matrix4x4 toSpace = space.worldToLocalMatrix * part.transform.localToWorldMatrix;
            Bounds mesh = filter.sharedMesh.bounds;
            Bounds result = new Bounds(toSpace.MultiplyPoint3x4(mesh.min), Vector3.zero);
            for (int corner = 0; corner < 8; corner++)
                result.Encapsulate(toSpace.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents,
                    new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1))));
            return result;
        }
    }
}
