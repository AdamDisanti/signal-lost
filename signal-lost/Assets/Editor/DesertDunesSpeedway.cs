using System.Collections.Generic;
using SignalLost.Combat;
using SignalLost.Enemies;
using SignalLost.Enemies.Desert;
using SignalLost.NPC;
using SignalLost.Scanner;
using SignalLost.Story;
using SignalLost.World;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace SignalLost.Editor
{
    /// <summary>
    /// Act 2 of the desert revamp, the Causeway Ruins (docs/desert-revamp.md; the Dustbowl Speedway until the 12-05 space
    /// rework): a ruined gate across the south straight with three glyph crystals hung under its lintel (the count-in),
    /// Vrenn's crash site outside it (his wrecked Skimmer, its parts thrown round, Vrenn himself), a ruined colonnade further
    /// along (where Vrenn takes cover when Cindermaw comes), the kill count round the loop, Cindermaw's tunnel in its hill
    /// on the north side, his inferno and the shield pickups. Models from tools/blender/desert_ruins.py,
    /// desert_skimmer.py and desert_speedway.py (the tunnel, its hill and the shield pickups).
    /// </summary>
    public static partial class DesertDunesBuilder
    {
        // The Blender props import turned half round (their +Y front lands on Unity's -Z): each sits in a holder, turned so
        // the holder's axes are the model's own (x right, z front).
        private static readonly Quaternion BlenderTurn = Quaternion.Euler(0f, 180f, 0f);

        private static Transform Prop(string model, string name, Transform parent, Vector3 position, Quaternion rotation, Collision collision, bool moves = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.SetPositionAndRotation(position, rotation);
            GameObject mesh = Scenery(model, "Model", holder, position, rotation * BlenderTurn, Vector3.one, collision);
            if (moves) GameObjectUtility.SetStaticEditorFlags(mesh, 0);
            return holder;
        }

        private static Vector3 Flat(Vector2 v) => new Vector3(v.x, 0f, v.y);

        /// <summary>Installs Act 2's pieces and points the story at them. Returns Vrenn.</summary>
        private static NpcActor InstallSpeedway(SerializedObject data, Transform story)
        {
            Transform act = Group("Act 2 - The Causeway Ruins", story);
            Physics.SyncTransforms();
            var rng = new Random(1205);
            Vector2 gate = CircuitAt(StartAlong, out Vector2 t); // t: the direction of travel
            Vector2 o = CircuitOutward(t);                         // out of the infield, across the road
            float w = CircuitHalfWidth;
            Quaternion facingTrack = Quaternion.LookRotation(-Flat(o));

            // The ruined gate across the straight, its three count-in crystals hung under the lintel.
            Transform gateRoot = Prop("DesertRuinGate", "Ruined Gate", act, OnGround(gate.x, gate.y, 0.3f), Quaternion.LookRotation(Flat(t)), Collision.Mesh);
            var lamps = new Renderer[3];
            float[] lampX = { -1.5f, 0f, 1.5f };
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = gateRoot.TransformPoint(new Vector3(lampX[i], 7.2f, 0f));
                GameObject lamp = Scenery("DesertGlyphLamp", $"Glyph Crystal {i + 1}", gateRoot, at, gateRoot.rotation * BlenderTurn, Vector3.one, Collision.None);
                GameObjectUtility.SetStaticEditorFlags(lamp, 0);
                lamps[i] = lamp.GetComponent<Renderer>();
            }

            // Vrenn's crash site outside the straight: the wrecked Skimmer and its thrown parts, Vrenn by it.
            Vector2 crash = CrashSiteCentre;
            PitCrewTryout tryout = InstallSkimmer(act, crash, t, o, rng);
            Transform locals = Group("Locals", act);
            Vector2 vrennAt = crash - o * 4.5f - t * 3f;
            NpcActor vrenn = PlaceLocal(DesertNpcBuilder.Vrenn, locals, vrennAt, crash - t * 8f);

            // The ruined colonnade further along (the grandstand's place), facing the road; Vrenn hides behind it.
            Vector2 colonnadeAt = gate + o * (w + 13f) + t * 46f;
            Transform colonnade = Prop("DesertRuinColonnade", "Ruined Colonnade", act, OnGround(colonnadeAt.x, colonnadeAt.y, 0.1f), facingTrack, Collision.Mesh);
            var hideout = new GameObject("Vrenn's Cover (behind the colonnade)").transform;
            hideout.SetParent(act, false);
            Vector2 coverAt = colonnadeAt + o * 4.5f;
            hideout.SetPositionAndRotation(OnGround(coverAt.x, coverAt.y), facingTrack);

            // Cindermaw's tunnel on the north side, dug into its hill, its mouth opening onto the road.
            Vector2 far = CircuitAt(TunnelAlong, out Vector2 farT);
            Vector2 farOut = CircuitOutward(farT);
            Vector2 tunnelAt = far + farOut * (w + 6f);
            Prop("DesertRuinPortal", "Tunnel", act, OnGround(tunnelAt.x, tunnelAt.y, 0.3f), Quaternion.LookRotation(-Flat(farOut)), Collision.Mesh);
            Prop("DesertLairHill", "Tunnel Hill (Cindermaw's lair)", act, OnGround(tunnelAt.x, tunnelAt.y, 0.3f), Quaternion.LookRotation(-Flat(farOut)), Collision.Mesh);
            var mouth = new GameObject("Tunnel Mouth (Cindermaw comes out here)").transform;
            mouth.SetParent(act, false);
            Vector2 mouthAt = far + farOut * (w + 1f);
            mouth.position = OnGround(mouthAt.x, mouthAt.y);

            // The kill count round the loop ("Smoke Him Out").
            var wavesRoot = new GameObject("Smoke Him Out (kill count)");
            wavesRoot.transform.SetParent(act, false);
            wavesRoot.transform.position = OnGround(CircuitCentre.x, CircuitCentre.y);
            var zone = wavesRoot.AddComponent<CombatZone>();
            zone.Radius = 100f;
            wavesRoot.AddComponent<QuestSignalSource>().enabled = false;
            var waves = wavesRoot.AddComponent<TrackWaves>();
            var wavesData = new SerializedObject(waves);
            SetObjects(wavesData.FindProperty("lamps"), lamps);
            wavesData.FindProperty("announcer").stringValue = "Vrenn";
            SerializedProperty linePoints = wavesData.FindProperty("line");
            Vector3[] world = CircuitWorldLine();
            linePoints.arraySize = world.Length;
            for (int i = 0; i < world.Length; i++) linePoints.GetArrayElementAtIndex(i).vector3Value = world[i];
            wavesData.FindProperty("halfWidth").floatValue = w;
            // The infield paths count as road.
            Vector3[][] pathsWorld = InfieldPathsWorld();
            SerializedProperty pathList = wavesData.FindProperty("paths");
            pathList.arraySize = pathsWorld.Length;
            for (int p = 0; p < pathsWorld.Length; p++)
            {
                SerializedProperty points = pathList.GetArrayElementAtIndex(p).FindPropertyRelative("points");
                points.arraySize = pathsWorld[p].Length;
                for (int i = 0; i < pathsWorld[p].Length; i++) points.GetArrayElementAtIndex(i).vector3Value = pathsWorld[p][i];
            }
            wavesData.FindProperty("pathHalfWidth").floatValue = PathHalfWidth;
            // A kill count, not waves. More kinds join in, and more at once, as the count climbs.
            GameObject tick = DesertFodderBuilder.Load(DesertFodderBuilder.TickPath);
            GameObject armadillo = DesertFodderBuilder.Load(DesertFodderBuilder.ArmadilloPath);
            GameObject beetle = DesertFodderBuilder.Load(DesertFodderBuilder.BeetlePath);
            GameObject meerkat = DesertFodderBuilder.Load(DesertFodderBuilder.MeerkatPath);
            GameObject eel = DesertFodderBuilder.Load(DesertFodderBuilder.EelPath);
            wavesData.FindProperty("killTarget").intValue = 80;
            SerializedProperty list = wavesData.FindProperty("tiers");
            list.arraySize = 4;
            Tier(list.GetArrayElementAtIndex(0), "Spark Ticks all over the causeway! Light 'em up, rookie!", 0, 12, new Vector2Int(3, 5), 1.2f, (tick, 1f));
            Tier(list.GetArrayElementAtIndex(1), "Hubcap Armadillos rolling in! Don't let 'em flip you!", 20, 16, new Vector2Int(4, 6), 1.1f, (tick, 3f), (armadillo, 2f));
            Tier(list.GetArrayElementAtIndex(2), "Jerry Can Beetles, and meerkats spotting for 'em! Pop the beetles in a crowd!", 40, 20, new Vector2Int(4, 7), 1f,
                (tick, 3f), (armadillo, 2f), (beetle, 1.5f), (meerkat, 0.5f));
            Tier(list.GetArrayElementAtIndex(3), "Everything's out now! Eels in the salt! Twenty more and he'll smell it!", 60, 24, new Vector2Int(5, 8), 0.9f,
                (tick, 3f), (armadillo, 2f), (beetle, 1.5f), (meerkat, 0.6f), (eel, 1.5f));
            wavesData.ApplyModifiedPropertiesWithoutUndo();

            // Cindermaw lives in the infield and fights round the whole loop: its leash covers the lap.
            foreach (var cindermaw in Object.FindObjectsByType<SignalLost.Enemies.Desert.Cindermaw>(FindObjectsSortMode.None))
            {
                var boss = new SerializedObject(cindermaw);
                boss.FindProperty("arenaRadius").floatValue = 95f;
                boss.ApplyModifiedPropertiesWithoutUndo();
            }

            data.FindProperty("vrenn").objectReferenceValue = vrenn;
            data.FindProperty("tryout").objectReferenceValue = tryout;
            data.FindProperty("waves").objectReferenceValue = waves;
            data.FindProperty("tunnel").objectReferenceValue = mouth;
            data.FindProperty("vrennHideout").objectReferenceValue = hideout;
            data.FindProperty("inferno").objectReferenceValue = InstallInferno(act, new Random(1205));
            InstallShieldPickups(act);
            return vrenn;
        }

        private static void Tier(SerializedProperty tier, string announcement, int fromKills, int maxAlive, Vector2Int pack, float packEvery,
            params (GameObject prefab, float weight)[] groups)
        {
            tier.FindPropertyRelative("announcement").stringValue = announcement;
            tier.FindPropertyRelative("fromKills").intValue = fromKills;
            tier.FindPropertyRelative("maxAlive").intValue = maxAlive;
            tier.FindPropertyRelative("packSize").vector2IntValue = pack;
            tier.FindPropertyRelative("packEvery").floatValue = packEvery;
            SerializedProperty list = tier.FindPropertyRelative("groups");
            list.arraySize = groups.Length;
            for (int i = 0; i < groups.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue = groups[i].prefab;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("weight").floatValue = groups[i].weight;
            }
        }

        // Shield pickups (12-05): three round the circuit, in a side lane, and one where the infield paths cross.
        private static void InstallShieldPickups(Transform act)
        {
            Transform group = Group("Shield Pickups", act);
            var spots = new System.Collections.Generic.List<(Vector2 at, Quaternion facing)>();
            float[] sides = { 4f, -4f, 4f };
            for (int i = 0; i < ShieldAlong.Length; i++)
            {
                Vector2 at = CircuitSpot(ShieldAlong[i], sides[i], out Quaternion facing);
                spots.Add((at, facing));
            }
            spots.Add((PathCrossing, Quaternion.identity));
            int n = 0;
            foreach ((Vector2 at, Quaternion facing) in spots)
            {
                Transform pad = Prop("DesertShieldPad", $"Shield Pickup {++n}", group, OnTop(at, facing, 1.5f, 1.5f), facing, Collision.None, true);
                var cell = new GameObject("Cell").transform;
                cell.SetParent(pad, false);
                cell.localPosition = new Vector3(0f, 1.3f, 0f);
                GameObject model = Scenery("DesertShieldCell", "Model", cell, cell.position, cell.rotation * BlenderTurn, Vector3.one, Collision.None);
                GameObjectUtility.SetStaticEditorFlags(model, 0);
                var pickup = pad.gameObject.AddComponent<KartShieldPickup>();
                var data = new SerializedObject(pickup);
                data.FindProperty("cell").objectReferenceValue = cell;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Cindermaw's inferno (12-05): the loop floods with lava, all hidden until his entrance, and fire points along the
        // features and the edges. Lawson (third pass): "more covered in lava ... more dangerous places than safe places".
        // Every few metres a band of lava lies across the track and its shoulders from both edges in to a safe line about
        // 7 m wide that weaves from side to side round the loop, so three quarters of the ground burns and the Skimmer
        // has to slalom down the line. The features (the jump, the ripples, the kicker, the boosters, the chicane) and the
        // shield pickups stay dry as islands, and two runs of lava cross the whole track by the tunnel.
        private const float SafeLineHalf = 3.5f, LavaOverEdge = 6f;

        /// <summary>The middle of the safe line through the lava, in metres out of the infield from the track's middle.</summary>
        private static float LavaSafeLine(float along)
        {
            float swing = CircuitHalfWidth - SafeLineHalf - 0.5f;
            float a = along * Mathf.PI * 2f;
            return swing * Mathf.Clamp(0.8f * Mathf.Sin(a * 6f + 0.7f) + 0.25f * Mathf.Sin(a * 13f + 2.1f), -1f, 1f);
        }

        private static SignalLost.Story.CindermawInferno InstallInferno(Transform act, Random rng)
        {
            var root = new GameObject("Cindermaw's Inferno (hidden till he turns up)");
            root.transform.SetParent(act, false);
            Transform lava = Group("Lava", root.transform), fire = Group("Fire Points", root.transform);
            var pools = new List<Renderer>();
            float w = CircuitHalfWidth;
            Material molten = MoltenLavaMaterial();
            int shape = 0;
            // A puddle of molten lava, tilted to the ground under it and a touch above it.
            Renderer Pool(string name, Vector2 at, Quaternion facing, Vector3 scale) =>
                Puddle("DesertLavaPuddle" + "ABC"[shape++ % 3], name, lava, at, facing, scale, molten, 0.04f);
            // A band from one distance across to another, split into pieces no wider than 9 m so each lies on its own
            // stretch of ground (the flat and the banks tilt differently). The blob burns out to about 0.9 of its radius.
            void Band(float along, float from, float to)
            {
                float width = to - from;
                if (width < 1.5f) return;
                int pieces = Mathf.CeilToInt(width / 9f);
                float piece = width / pieces;
                for (int k = 0; k < pieces; k++)
                {
                    float across = from + piece * (k + 0.5f);
                    Vector2 at = CircuitSpot(along + Range(rng, -0.0015f, 0.0015f), across, out Quaternion facing);
                    float radiusAcross = piece * 0.5f / 0.9f, radiusAlong = Range(rng, 4f, 4.8f);
                    pools.Add(Pool("Lava Pool", at, facing * Quaternion.Euler(0f, Range(rng, -12f, 12f), 0f), new Vector3(radiusAcross, 1f, radiusAlong)));
                }
            }
            // A band every ~4.6 m (each about 8–9 m long, so they run together). On the features and by the tunnel the
            // track itself stays dry, but the banks either side still burn.
            for (float along = 0.004f; along < 1f; along += 0.01f)
            {
                float near = Mathf.Abs(Mathf.DeltaAngle(along * 360f, TunnelAlong * 360f)) / 360f;
                if (OnFeature(along, 0.002f) || near < 0.03f)
                {
                    Band(along, -(w + LavaOverEdge), -(w + 0.5f));
                    Band(along, w + 0.5f, w + LavaOverEdge);
                    continue;
                }
                float line = LavaSafeLine(along);
                Band(along, -(w + LavaOverEdge), line - SafeLineHalf);
                Band(along, line + SafeLineHalf, w + LavaOverEdge);
            }
            foreach (float off in new[] { -0.022f, 0.024f })
            {
                Vector2 at = CircuitSpot(TunnelAlong + off, 0f, out Quaternion facing);
                pools.Add(Pool("Lava Run (across the track)", at, facing, new Vector3(w * 1.05f, 1f, 2.4f)));
            }
            // Fire: the fallen columns, the table's shoulders, the two arches' legs, and the road's edges here and there.
            var points = new List<Transform>();
            void Fire(Vector2 at, float lift = 0f)
            {
                var point = new GameObject("Fire Point").transform;
                point.SetParent(fire, false);
                point.position = OnGround(at.x, at.y, -lift);
                points.Add(point);
            }
            for (int i = 0; i < ChicaneAlong.Length; i++) Fire(CircuitSpot(ChicaneAlong[i], (i % 2 == 0 ? -1f : 1f) * (w - 3.1f), out _), 0.6f);
            foreach (float s in new[] { -1f, 1f })
            {
                Fire(CircuitSpot(JumpAlong, s * (w + 0.6f), out _), 0.8f);
                Fire(CircuitSpot(ArchAlong, s * 11f, out _), 1f);
                Fire(CircuitSpot(GantryAlong, s * 11f, out _));
            }
            for (int i = 0; i < 18; i++) Fire(CircuitSpot(i / 18f + Range(rng, -0.01f, 0.01f), (i % 2 == 0 ? -1f : 1f) * (w + Range(rng, 1.5f, 4f)), out _));
            var inferno = root.AddComponent<SignalLost.Story.CindermawInferno>();
            var data = new SerializedObject(inferno);
            data.FindProperty("lavaMaterial").objectReferenceValue = molten;
            SetObjects(data.FindProperty("pools"), pools.ToArray());
            SetObjects(data.FindProperty("firePoints"), points.ToArray());
            data.ApplyModifiedPropertiesWithoutUndo();
            return inferno;
        }

        // The Molten Lava material (Assets/Shaders/MoltenLava.shader) the puddles share.
        private static Material MoltenLavaMaterial()
        {
            string path = MaterialFolder + "/DesertMoltenLava.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Signal Lost/Molten Lava");
            if (shader == null) throw new System.Exception("The Molten Lava shader is missing (Assets/Shaders/MoltenLava.shader).");
            if (material == null)
            {
                material = new Material(shader) { name = "DesertMoltenLava" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            // 12-05 second pass: the first look was mostly black plates; fewer, so the molten flow shows.
            material.SetFloat("_CrustAmount", 0.28f);
            material.SetFloat("_Glow", 2.1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Act 2's checks for <see cref="ValidateStory"/>.</summary>
        private static void ValidateSpeedway(SerializedObject data)
        {
            foreach (string field in new[] { "vrenn", "tryout", "waves", "tunnel", "vrennHideout", "inferno" })
                EnemyTestBuilder.Require(data.FindProperty(field).objectReferenceValue != null, "The desert story has no " + field + " (Act 2).");
            ValidateGoKart((PitCrewTryout)data.FindProperty("tryout").objectReferenceValue);
            var waves = (TrackWaves)data.FindProperty("waves").objectReferenceValue;
            var wavesData = new SerializedObject(waves);
            EnemyTestBuilder.Require(wavesData.FindProperty("lamps").arraySize == 3, "The ruined gate needs its three glyph crystals.");
            SerializedProperty list = wavesData.FindProperty("tiers");
            EnemyTestBuilder.Require(list.arraySize >= 3, "The Main Event needs its kill-count tiers.");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty groups = list.GetArrayElementAtIndex(i).FindPropertyRelative("groups");
                EnemyTestBuilder.Require(groups.arraySize > 0, $"Tier {i + 1} is empty.");
                for (int g = 0; g < groups.arraySize; g++)
                    EnemyTestBuilder.Require(groups.GetArrayElementAtIndex(g).FindPropertyRelative("prefab").objectReferenceValue != null, $"Tier {i + 1}: an enemy prefab is missing.");
            }
            var inferno = (SignalLost.Story.CindermawInferno)data.FindProperty("inferno").objectReferenceValue;
            EnemyTestBuilder.Require(inferno != null && inferno.PoolCount >= 10, "Cindermaw's inferno has no lava.");
            EnemyTestBuilder.Require(new SerializedObject(inferno).FindProperty("lavaMaterial").objectReferenceValue is Material m && m.shader != null && m.shader.name == "Signal Lost/Molten Lava",
                "The lava puddles need the Molten Lava material.");
            EnemyTestBuilder.Require(Object.FindObjectsByType<KartShieldPickup>(FindObjectsSortMode.None).Length >= 4, "The Speedway needs its shield pickups.");
            EnemyTestBuilder.Require(wavesData.FindProperty("paths").arraySize == 2, "The Main Event doesn't know the infield paths.");
            EnemyTestBuilder.Require(waves.GetComponent<QuestSignalSource>() != null, "The track waves need a quest signal.");
        }
    }
}
