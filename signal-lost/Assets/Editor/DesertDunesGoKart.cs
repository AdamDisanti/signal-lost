using System.Collections.Generic;
using SignalLost.Scanner;
using SignalLost.Story;
using UnityEditor;
using UnityEngine;

namespace SignalLost.Editor
{
    /// <summary>
    /// Vrenn's wrecked Skimmer (docs/desert-revamp.md, 12-05 space rework; it replaces the Pit Crew Tryout's go-kart).
    /// Lawson: "a replacement space theme character has previously fought the boss and failed and now his vehicle is
    /// destroyed and that's what we are repairing. and its scattered slightly with the player collecting them then puting
    /// them together". The bare hull lies on two slabs of ruin stone in a scorched crater beside the south straight; its
    /// eight parts are thrown round the crash site among bits of debris. Collected, each goes to its spot on the tarp by
    /// the hull, ready for the timed build and the bolt stage (the tryout's two stages, unchanged in how they play).
    /// The models come from tools/blender/desert_skimmer.py; the sockets below are that script's SOCKETS, in Unity's axes
    /// (x, z, y of Blender's). Four bolt-on parts take the wheels' places: two small lift pods under the bow and, since the
    /// 12-07 restyle (Lawson: "styled more in line with the destiny 2 sparrow ... the side thrusters currently look like
    /// pencils"), two side thrusters on the ends of the manifold at the stern (they were big lift pods, and the long prongs
    /// that looked like pencils are gone). The thrusters shove it along and hold the stern up, so they are still bolted
    /// down in the bolt stage and still float their corners in <see cref="KartVehicle"/>.
    /// </summary>
    public static partial class DesertDunesBuilder
    {
        private const float FrontPodWidth = 0.3f, RearPodWidth = 0.34f;
        private const float FrontPcd = 0.075f, RearPcd = 0.085f;
        /// <summary>The cannon's pivot on the Skimmer (desert_skimmer.py's TURRET_PIVOT, Blender (0, 0.98, 0.7)).</summary>
        private static readonly Vector3 TurretPivot = new Vector3(0f, 0.7f, 0.98f);
        /// <summary>
        /// The Skimmer's scale over its modelled size (Lawson, 12-05: "the hover car scale looks small"). Its "Body" child
        /// (the models, the sockets, the cannon) is scaled, never its root: the rider sits under the root. The loose parts are
        /// scaled to match; KartVehicle.Size scales the hull box, balance and hover height.
        /// </summary>
        public const float SkimmerScale = 1.4f;
        private static readonly Vector3 RiderSeat = new Vector3(0f, 0.7f, -0.3f) * SkimmerScale;

        private struct KartSlot
        {
            public KartPart.Kind kind;
            public string name;
            public Vector3 at;
            public float yaw;
            /// <summary>Degrees about the forward axis: the left side thruster is the right one rolled over (its intake must face forward).</summary>
            public float roll;
        }

        // Bolted parts first: the bolt stage goes round them in this order (bow right, stern right, stern left, bow left).
        // (The part kinds keep the go-kart's names in code: FrontWheel is a bow pod, RearWheel a side thruster, RearAxle the
        // thrust manifold, Engine the ion drive, Seat the saddle, Steering the control yoke.)
        private static readonly KartSlot[] KartSlots =
        {
            new KartSlot { kind = KartPart.Kind.FrontWheel, name = "Bow Right Pod Mount", at = new Vector3(0.26f, 0.2f, 0.78f), yaw = 0f },
            new KartSlot { kind = KartPart.Kind.RearWheel, name = "Right Thruster Mount", at = new Vector3(0.62f, 0.26f, -0.75f), yaw = 0f },
            new KartSlot { kind = KartPart.Kind.RearWheel, name = "Left Thruster Mount", at = new Vector3(-0.62f, 0.26f, -0.75f), roll = 180f },
            new KartSlot { kind = KartPart.Kind.FrontWheel, name = "Bow Left Pod Mount", at = new Vector3(-0.26f, 0.2f, 0.78f), yaw = 180f },
            new KartSlot { kind = KartPart.Kind.RearAxle, name = "Manifold Clamps", at = new Vector3(0f, 0.36f, -0.75f), yaw = 0f },
            new KartSlot { kind = KartPart.Kind.Engine, name = "Drive Ring", at = new Vector3(0f, 0.46f, -1.02f), yaw = 0f },
            new KartSlot { kind = KartPart.Kind.Seat, name = "Saddle Rail", at = new Vector3(0f, 0.62f, -0.32f), yaw = 0f },
            new KartSlot { kind = KartPart.Kind.Steering, name = "Yoke Bushing", at = new Vector3(0f, 0.62f, 0.28f), yaw = 0f },
        };

        private static string PartModel(KartPart.Kind kind) => kind switch
        {
            KartPart.Kind.FrontWheel => "DesertSkimmerFrontPod",
            KartPart.Kind.RearWheel => "DesertSkimmerRearPod",
            KartPart.Kind.RearAxle => "DesertSkimmerManifold",
            KartPart.Kind.Engine => "DesertSkimmerThruster",
            KartPart.Kind.Seat => "DesertSkimmerSaddle",
            _ => "DesertSkimmerYoke"
        };

        /// <summary>Builds the wreck, its scattered parts and its repair at <paramref name="at"/>, facing along <paramref name="along"/>.</summary>
        private static PitCrewTryout InstallSkimmer(Transform act, Vector2 at, Vector2 along, Vector2 outward, System.Random rng)
        {
            Quaternion rot = Quaternion.LookRotation(Flat(along)) * Quaternion.Euler(0f, -24f, 0f); // came down at an angle to the road
            var hull = new GameObject("Vrenn's Skimmer (wrecked)").transform;
            hull.SetParent(act, false);
            hull.SetPositionAndRotation(OnGround(at.x, at.y), rot);
            // Everything on it moves with it once it flies, so nothing here is static.
            Transform body = SkimmerBody(hull);
            Prop("DesertSkimmerHull", "Hull", body, hull.position, rot, Collision.None, moves: true);
            Transform cradle = Prop("DesertSkimmerCradle", "Ruin Slabs (cradle)", body, hull.position, rot, Collision.None, moves: true);
            var box = hull.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.45f, 0.25f) * SkimmerScale;
            box.size = new Vector3(1.3f, 0.36f, 3.0f) * SkimmerScale;
            hull.gameObject.AddComponent<QuestSignalSource>().enabled = false;
            var tryout = hull.gameObject.AddComponent<PitCrewTryout>();

            // The crash (12-05, second pass; Lawson: "the oil under the car and the broken elements looks bad replace it
            // with a proper fluid looking puddle"): no char discs or debris, only the Skimmer's coolant, a glossy pool spread
            // under the hull and a trail of smaller ones back along its skid.
            Transform crash = Group("Crash Site", act);
            Vector3 back3 = rot * Vector3.back;
            Material coolant = CoolantMaterial();
            int shape = 0;
            void Spill(string name, Vector3 p, float size)
            {
                Vector2 at2 = new Vector2(p.x, p.z);
                Quaternion turn = rot * Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);
                Transform pool = Prop("DesertLavaPuddle" + "ABC"[shape++ % 3], name, crash, OnTop(at2, turn, size, size), turn, Collision.None);
                pool.localScale = new Vector3(size * Range(rng, 0.9f, 1.2f), 0.25f, size * Range(rng, 0.9f, 1.2f));
                var renderer = pool.GetComponentInChildren<Renderer>();
                var mats = new Material[renderer.sharedMaterials.Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = coolant;
                renderer.sharedMaterials = mats;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Spill("Coolant Pool", hull.position + back3 * 0.6f * SkimmerScale, 1.3f * SkimmerScale);
            for (int i = 0; i < 3; i++)
                Spill("Coolant Trail", hull.position + back3 * (3.4f + i * 2.3f) * SkimmerScale + rot * Vector3.right * Range(rng, -0.4f, 0.4f), Range(rng, 0.45f, 0.75f) - i * 0.08f);

            // A socket for every part.
            var sockets = new Transform[KartSlots.Length];
            for (int i = 0; i < KartSlots.Length; i++)
            {
                var socket = new GameObject(KartSlots[i].name).transform;
                socket.SetParent(body, false);
                socket.localPosition = KartSlots[i].at;
                socket.localRotation = Quaternion.Euler(0f, KartSlots[i].yaw, KartSlots[i].roll);
                sockets[i] = socket;
            }

            // The power conduits, shown once the thruster and the manifold are in.
            Transform conduits = Prop("DesertSkimmerConduits", "Power Conduits", body, hull.position, rot, Collision.None, moves: true);
            conduits.gameObject.SetActive(false);

            // The salvage tarp beside the hull (further from the road): where each part goes once found, for the build.
            Vector3 side3 = rot * Vector3.right;
            Vector2 side = new Vector2(side3.x, side3.z), fwd = new Vector2((rot * Vector3.forward).x, (rot * Vector3.forward).z);
            if (Vector2.Dot(side, outward) < 0f) side = -side;
            Vector2 tarpAt = at + side * 2.6f * SkimmerScale;
            Transform tarp = Prop("DesertPartsTarp", "Salvage Tarp", act, OnGround(tarpAt.x, tarpAt.y), Quaternion.LookRotation(new Vector3(side.x, 0f, side.y)), Collision.None);
            tarp.localScale = new Vector3(1.4f, 1f, 1.3f) * SkimmerScale;
            Transform loose = Group("Skimmer Parts", act);
            var parts = new List<KartPart>();
            Vector3 Spot(float a, float o)
            {
                Vector2 p = tarpAt + (fwd * a + side * o) * SkimmerScale;
                return OnGround(p.x, p.y);
            }
            // Where each lies after the crash: thrown round the site, mostly ahead of the hull along its line of flight,
            // 5 to 15 m out, clear of the road and of each other.
            var taken = new List<Vector2>();
            Vector3 Thrown(int i)
            {
                for (int tries = 0; tries < 60; tries++)
                {
                    float angle = -70f + 140f * (i + (float)rng.NextDouble()) / 8f + (tries > 20 ? Range(rng, -180f, 180f) : 0f);
                    Vector3 dir = Quaternion.Euler(0f, angle, 0f) * (rot * Vector3.forward);
                    Vector2 p = at + new Vector2(dir.x, dir.z) * Range(rng, 5f, 15f);
                    bool clear = CircuitDistance(p, out _) > CircuitHalfWidth + 3f && Vector2.Distance(p, tarpAt) > 3f;
                    foreach (Vector2 q in taken) if (Vector2.Distance(p, q) < 3f) clear = false;
                    if (!clear) continue;
                    taken.Add(p);
                    return OnGround(p.x, p.y);
                }
                Vector2 fallback = at - side * (4f + i);
                return OnGround(fallback.x, fallback.y);
            }
            Quaternion lay = rot;
            (KartPart.Kind kind, string label, Vector3 rest, Quaternion restRot)[] layout =
            {
                (KartPart.Kind.Engine, "ion drive", Spot(-1.05f, 0.45f), lay),
                (KartPart.Kind.Seat, "saddle", Spot(-0.3f, 0.45f), lay),
                (KartPart.Kind.FrontWheel, "bow lift pod", Spot(0.4f, 0.45f), lay),
                (KartPart.Kind.FrontWheel, "bow lift pod", Spot(1.1f, 0.45f), lay),
                (KartPart.Kind.RearWheel, "side thruster", Spot(-1.05f, -0.3f), lay),
                (KartPart.Kind.RearWheel, "side thruster", Spot(-0.3f, -0.3f), lay),
                (KartPart.Kind.Steering, "control yoke", Spot(0.75f, -0.3f), lay),
                (KartPart.Kind.RearAxle, "thrust manifold", Spot(0.1f, -0.8f), lay * Quaternion.Euler(0f, 90f, 0f)),
            };
            for (int i = 0; i < layout.Length; i++)
            {
                (KartPart.Kind kind, string label, Vector3 rest, Quaternion restRot) = layout[i];
                KartPart part = Part(loose, tryout, kind, label, PartModel(kind), rest, restRot);
                // Where it was thrown: tumbled, half on its side.
                Vector3 thrown = Thrown(i);
                Quaternion tumble = Quaternion.Euler(Range(rng, -25f, 25f), Range(rng, 0f, 360f), Range(rng, -35f, 35f));
                float lift = part.transform.position.y - rest.y;
                var data = new SerializedObject(part);
                data.FindProperty("scattered").boolValue = true;
                data.FindProperty("scatterPosition").vector3Value = thrown + Vector3.up * (lift + 0.05f);
                data.FindProperty("scatterRotation").quaternionValue = tumble;
                data.ApplyModifiedPropertiesWithoutUndo();
                var signal = part.gameObject.AddComponent<QuestSignalSource>();
                signal.enabled = false;
                parts.Add(part);
            }

            // The nose cannon on its post (Blender's TURRET_PIVOT), its muzzles at the barrel tips and the coil.
            Transform turret = Prop("DesertSkimmerCannon", "Nose Cannon", body, body.TransformPoint(TurretPivot), rot, Collision.None, moves: true);
            Transform Muzzle(string name, Vector3 local)
            {
                var m = new GameObject(name).transform;
                m.SetParent(turret, false);
                m.localPosition = local;
                return m;
            }
            Transform[] barrels = { Muzzle("Muzzle L", new Vector3(-0.06f, -0.025f, 0.4f)), Muzzle("Muzzle R", new Vector3(0.06f, -0.025f, 0.4f)) };
            Transform coil = Muzzle("Charge Muzzle", new Vector3(0f, 0.01f, 0.4f));
            var seatPoint = new GameObject("Rider Seat").transform;
            seatPoint.SetParent(hull, false);
            seatPoint.localPosition = RiderSeat;
            var vehicle = hull.gameObject.AddComponent<KartVehicle>();
            vehicle.Size = SkimmerScale;
            vehicle.Configure(seatPoint, turret, barrels, coil, cradle.gameObject, new[] { sockets[3], sockets[0], sockets[2], sockets[1] }); // BL, BR, SL, SR

            // The bolt driver: its socket tip at the holder's origin, the drive along the holder's +Z.
            Transform driver = Prop("DesertBoltDriver", "Bolt Driver", hull, hull.position + Vector3.up, rot, Collision.None, moves: true);
            driver.gameObject.SetActive(false);

            var tryoutData = new SerializedObject(tryout);
            SetObjects(tryoutData.FindProperty("parts"), parts.ToArray());
            SerializedProperty list = tryoutData.FindProperty("sockets");
            list.arraySize = KartSlots.Length;
            for (int i = 0; i < KartSlots.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("at").objectReferenceValue = sockets[i];
                list.GetArrayElementAtIndex(i).FindPropertyRelative("kind").enumValueIndex = (int)KartSlots[i].kind;
            }
            tryoutData.FindProperty("chain").objectReferenceValue = conduits.gameObject;
            tryoutData.FindProperty("wrench").objectReferenceValue = driver;
            tryoutData.FindProperty("ghostMaterial").objectReferenceValue = GhostMaterial();
            tryoutData.FindProperty("focus").objectReferenceValue = hull;
            tryoutData.FindProperty("vehicle").objectReferenceValue = vehicle;
            tryoutData.ApplyModifiedPropertiesWithoutUndo();
            BuildKartPrefab();
            return tryout;
        }

        public const string KartPrefabPath = "Assets/Resources/" + KartGarage.PrefabPath + ".prefab";

        // The player's own Skimmer once bought (KartGarage): the same craft, assembled, armed and flyable, saved as a prefab
        // in Resources so any island can park one outside its camp.
        private static void BuildKartPrefab()
        {
            var craft = new GameObject("Vrenn's Skimmer").transform;
            Quaternion none = Quaternion.identity;
            Transform body = SkimmerBody(craft);
            Prop("DesertSkimmerHull", "Hull", body, Vector3.zero, none, Collision.None, moves: true);
            Prop("DesertSkimmerConduits", "Power Conduits", body, Vector3.zero, none, Collision.None, moves: true);
            craft.gameObject.AddComponent<BoxCollider>();
            var sockets = new Transform[KartSlots.Length];
            for (int i = 0; i < KartSlots.Length; i++)
            {
                KartSlot slot = KartSlots[i];
                var socket = new GameObject(slot.name).transform;
                socket.SetParent(body, false);
                socket.localPosition = slot.at;
                socket.localRotation = Quaternion.Euler(0f, slot.yaw, slot.roll);
                sockets[i] = socket;
                Transform part = Prop(PartModel(slot.kind), slot.kind.ToString(), socket, socket.position, socket.rotation, Collision.None, moves: true);
                if (slot.kind == KartPart.Kind.FrontWheel || slot.kind == KartPart.Kind.RearWheel) AddBolts(part, slot.kind == KartPart.Kind.FrontWheel);
            }
            Transform turret = Prop("DesertSkimmerCannon", "Nose Cannon", body, body.TransformPoint(TurretPivot), none, Collision.None, moves: true);
            Transform Muzzle(string name, Vector3 local)
            {
                var m = new GameObject(name).transform;
                m.SetParent(turret, false);
                m.localPosition = local;
                return m;
            }
            Transform[] barrels = { Muzzle("Muzzle L", new Vector3(-0.06f, -0.025f, 0.4f)), Muzzle("Muzzle R", new Vector3(0.06f, -0.025f, 0.4f)) };
            Transform coil = Muzzle("Charge Muzzle", new Vector3(0f, 0.01f, 0.4f));
            var seatPoint = new GameObject("Rider Seat").transform;
            seatPoint.SetParent(craft, false);
            seatPoint.localPosition = RiderSeat;
            var vehicle = craft.gameObject.AddComponent<KartVehicle>();
            vehicle.Size = SkimmerScale;
            vehicle.Configure(seatPoint, turret, barrels, coil, null, new[] { sockets[3], sockets[0], sockets[2], sockets[1] });
            craft.gameObject.AddComponent<KartBoarding>();
            EnsureFolder("Assets/Resources/SignalLost");
            PrefabUtility.SaveAsPrefabAsset(craft.gameObject, KartPrefabPath);
            Object.DestroyImmediate(craft.gameObject);
        }

        // The scaled child that carries the Skimmer's models, sockets and cannon (see SkimmerScale).
        private static Transform SkimmerBody(Transform root)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            body.localScale = Vector3.one * SkimmerScale;
            return body;
        }

        // A pod's or side thruster's five bolts, standing on its outer side plate (+X), named "Nut" (the bolt stage finds them by name).
        private static void AddBolts(Transform pod, bool bow)
        {
            float face = (bow ? FrontPodWidth : RearPodWidth) / 2f + 0.0075f, pcd = bow ? FrontPcd : RearPcd;
            for (int n = 0; n < PitCrewTryout.NutsPerWheel; n++)
            {
                float a = 2f * Mathf.PI * n / PitCrewTryout.NutsPerWheel + Mathf.PI / 2f;
                GameObject bolt = Scenery("DesertSkimmerBolt", "Nut", pod, pod.TransformPoint(new Vector3(face, Mathf.Sin(a) * pcd, Mathf.Cos(a) * pcd)),
                    pod.rotation * BlenderTurn, Vector3.one, Collision.None);
                GameObjectUtility.SetStaticEditorFlags(bolt, 0);
            }
        }

        // A loose part: a holder (its origin is the part's socket point) with the model, a box collider round it, and, for
        // a pod, its five bolts. Lifted so nothing sinks into the ground.
        private static KartPart Part(Transform parent, PitCrewTryout tryout, KartPart.Kind kind, string label, string model, Vector3 at, Quaternion rotation)
        {
            Transform holder = Prop(model, "Skimmer Part - " + label, parent, at, rotation, Collision.None, moves: true);
            holder.localScale = Vector3.one * SkimmerScale; // as big as it will be on the craft
            if (kind == KartPart.Kind.FrontWheel || kind == KartPart.Kind.RearWheel) AddBolts(holder, kind == KartPart.Kind.FrontWheel);
            // A collider round the model, in the holder's own axes.
            Bounds local3 = new Bounds();
            bool first = true;
            foreach (MeshFilter mf in holder.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    Vector3 p = holder.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (first) { local3 = new Bounds(p, Vector3.zero); first = false; }
                    else local3.Encapsulate(p);
                }
            }
            var box = holder.gameObject.AddComponent<BoxCollider>();
            box.center = local3.center;
            box.size = Vector3.Max(local3.size, Vector3.one * 0.08f);
            // Sit it on the ground.
            float lowest = float.MaxValue;
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = local3.center + Vector3.Scale(local3.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                lowest = Mathf.Min(lowest, holder.TransformPoint(corner).y);
            }
            holder.position += Vector3.up * (at.y + 0.03f - lowest);
            var part = holder.gameObject.AddComponent<KartPart>();
            var data = new SerializedObject(part);
            data.FindProperty("kind").enumValueIndex = (int)kind;
            data.FindProperty("label").stringValue = label;
            data.FindProperty("tryout").objectReferenceValue = tryout;
            data.ApplyModifiedPropertiesWithoutUndo();
            return part;
        }

        // The Skimmer's spilt coolant (Assets/Shaders/FluidPuddle.shader).
        private static Material CoolantMaterial()
        {
            string path = MaterialFolder + "/DesertSkimmerCoolant.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Signal Lost/Fluid Puddle");
            if (shader == null) throw new System.Exception("The Fluid Puddle shader is missing (Assets/Shaders/FluidPuddle.shader).");
            if (material == null)
            {
                material = new Material(shader) { name = "DesertSkimmerCoolant" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        // See-through green for the ghost of a part that would fit.
        private static Material GhostMaterial()
        {
            string path = MaterialFolder + "/DesertKartGhost.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "DesertKartGhost" };
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetColor("_BaseColor", new Color(0.4f, 1f, 0.5f, 0.35f));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>The Skimmer's checks, for <see cref="ValidateSpeedway"/>.</summary>
        private static void ValidateGoKart(PitCrewTryout tryout)
        {
            var data = new SerializedObject(tryout);
            SerializedProperty parts = data.FindProperty("parts"), sockets = data.FindProperty("sockets");
            EnemyTestBuilder.Require(parts.arraySize == 8, "The Skimmer needs eight loose parts.");
            EnemyTestBuilder.Require(sockets.arraySize == 8, "The Skimmer needs eight sockets.");
            int[] kinds = new int[6], slots = new int[6];
            for (int i = 0; i < parts.arraySize; i++)
            {
                var part = parts.GetArrayElementAtIndex(i).objectReferenceValue as KartPart;
                EnemyTestBuilder.Require(part != null && part.GetComponent<Collider>() != null, $"Skimmer part {i + 1} is missing or has no collider.");
                EnemyTestBuilder.Require(part.Scattered && part.GetComponent<QuestSignalSource>() != null, $"The {part.Label} isn't thrown round the crash site with a scanner signal.");
                kinds[(int)part.PartKind]++;
                if (part.IsWheel)
                {
                    int nuts = 0;
                    foreach (Transform piece in part.transform) if (piece.name == "Nut") nuts++;
                    EnemyTestBuilder.Require(nuts == PitCrewTryout.NutsPerWheel, $"The {part.Label} needs {PitCrewTryout.NutsPerWheel} bolts.");
                }
            }
            for (int i = 0; i < sockets.arraySize; i++)
            {
                SerializedProperty s = sockets.GetArrayElementAtIndex(i);
                EnemyTestBuilder.Require(s.FindPropertyRelative("at").objectReferenceValue != null, $"Skimmer socket {i + 1} has no transform.");
                slots[s.FindPropertyRelative("kind").enumValueIndex]++;
            }
            for (int k = 0; k < 6; k++)
                EnemyTestBuilder.Require(kinds[k] == slots[k], $"The Skimmer has {kinds[k]} {(KartPart.Kind)k} part(s) for {slots[k]} socket(s).");
            foreach (string field in new[] { "chain", "wrench", "ghostMaterial", "vehicle" })
                EnemyTestBuilder.Require(data.FindProperty(field).objectReferenceValue != null, "The Skimmer repair has no " + field + ".");
            EnemyTestBuilder.Require(tryout.GetComponent<Collider>() != null && tryout.GetComponent<QuestSignalSource>() != null, "The Skimmer needs a collider and a quest signal.");
        }
    }
}
