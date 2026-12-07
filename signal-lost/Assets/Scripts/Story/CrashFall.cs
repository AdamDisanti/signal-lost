using System.Collections;
using System.Collections.Generic;
using SignalLost.Audio;
using SignalLost.Cutscenes;
using SignalLost.Effects;
using SignalLost.Mudlands;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.Story
{
    /// <summary>
    /// The Tutorial's first shots (12-06, after the Prologue's blackout; docs/cutscenes.md): the repaired ship falls out
    /// of the sky toward the meadow, heating up and breaking apart, and slams in where the wreck lies. A copy of the
    /// Blender ship (<see cref="ShipModels"/>, clutter hidden) flies the fall; the wreck, its fires and its pickups are
    /// hidden until the impact, then shown as the copy goes. Skipping jumps to the impact.
    /// <list type="number">
    /// <item>From the meadow: a fireball coming in over the island.</item>
    /// <item>Chasing it: the hull glowing, the wings and fin tearing off, then the pods and legs.</item>
    /// <item>From beside the trench: the impact (a flash, the blast, the shake), then black.</item>
    /// </list>
    /// </summary>
    public sealed class CrashFall
    {
        /// <summary>Which shot is on (for the smoke test): Sky, Chase, Ground, Impact, or empty.</summary>
        public static string Beat { get; private set; } = "";

        private const float Seconds = 10f, Distance = 900f, SkyUntil = 0.32f, ChaseUntil = 0.78f;
        private static readonly Color Hot = new Color(1f, 0.4f, 0.12f);

        private readonly Transform hull;
        private readonly Vector3 end, back, side;
        private readonly Quaternion endTurn;
        private Transform puppet;
        private ParticleSystem reentry, shock;
        private float progress;
        private bool landed, hidden, fogWas, fogOff;
        private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        private readonly List<Light> hiddenLights = new List<Light>();
        private readonly List<AudioSource> pausedSounds = new List<AudioSource>();
        private readonly List<(Material material, Color colour)> heated = new List<(Material, Color)>();
        private Image flash;

        /// <summary>True once the ship has hit the ground (or the fall was skipped).</summary>
        public bool Landed => landed;
        public Transform Puppet => puppet;

        private CrashFall(Transform hull)
        {
            this.hull = hull;
            end = hull.position;
            endTurn = hull.rotation;
            back = Vector3.ProjectOnPlane(-hull.forward, Vector3.up).normalized; // where it came in from (the trench)
            if (back.sqrMagnitude < 0.01f) back = Vector3.back;
            side = Vector3.Cross(Vector3.up, back);
        }

        /// <summary>
        /// The fall's steps, ending on black, for the front of the opening cutscene; <paramref name="fall"/> is the
        /// fall itself (to <see cref="Restore"/> the wreck if the cutscene is cut short). Null steps if there's no hull.
        /// </summary>
        public static Cutscene Make(Transform hull, out CrashFall fall)
        {
            fall = hull != null ? new CrashFall(hull) : null;
            if (fall == null) return Cutscene.Make("Opening: the fall (no wreck)");
            CrashFall f = fall;
            return Cutscene.Make("Opening: the fall")
                .Add(p => { f.Begin(p); return null; })
                .Add(p => { p.Background(f.Shots(p)); return null; })
                .FadeIn(1.2f)
                .Run(f.Fly)
                .Wait(1.8f)
                .FadeOut(1f)
                .Do(() => Beat = "");
        }

        // ---------- The path ----------

        // Along the trench from far out and high up, flattening out over the last stretch.
        private Vector3 At(float t)
        {
            float d = Distance * (1f - Mathf.Clamp01(t));
            return end + back * d + Vector3.up * d * 0.45f * d / (d + 30f);
        }

        private Vector3 Heading(float t)
        {
            Vector3 v = At(Mathf.Min(t + 0.002f, 1f)) - At(Mathf.Max(t - 0.002f, 0f));
            return v.sqrMagnitude > 0.0001f ? v.normalized : -back;
        }

        private Vector3 ShipAt => puppet != null ? puppet.position : At(progress);

        // ---------- Set-up and clean-up ----------

        private void Begin(CutscenePlayer p)
        {
            Beat = "Sky";
            progress = 0f;
            HideWreck();
            puppet = new GameObject("Falling Ship").transform;
            p.Own(puppet.gameObject);
            Transform model = ShipModels.LoadShip(puppet);
            if (model != null)
            {
                ShipModels.SetClutter(model, false);
                // Heat: each part gets its own copy of its materials to glow, so the ending's ship keeps its paint.
                Transform glass = ShipModels.Part(model, "Canopy Glass");
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (glass != null && r.transform.IsChildOf(glass)) continue;
                    foreach (Material m in r.materials)
                    {
                        if (!m.HasProperty("_BaseColor")) continue;
                        m.EnableKeyword("_EMISSION");
                        heated.Add((m, m.GetColor("_BaseColor")));
                    }
                }
            }
            else
            {
                // No Blender ship: a glowing lump still sells it.
                GameObject lump = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.Destroy(lump.GetComponent<Collider>());
                lump.transform.SetParent(puppet, false);
                lump.transform.localPosition = new Vector3(0f, 2.5f, 0f);
                lump.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                lump.transform.localScale = new Vector3(6f, 12f, 5f);
                lump.GetComponent<Renderer>().sharedMaterial = MudArt.Glow(Hot, 2f);
            }
            // The re-entry fire (12-06 playtest: it was a big glowing blob): voxel fire, thousands of small glowing cubes
            // shed off the nose and the hull, left behind in the air as she falls, so they stream back along her in a
            // long burning tail. A white-hot shell of short-lived cubes hugs the nose.
            reentry = ReentryFire("Re-entry Fire", new Vector3(0f, 2.4f, 4f), 8.5f, 1400f, new Vector2(0.35f, 0.75f), new Vector2(0.35f, 0.9f), 2600, false);
            shock = ReentryFire("Re-entry Shock", new Vector3(0f, 2.4f, 8.5f), 5f, 700f, new Vector2(0.08f, 0.16f), new Vector2(0.3f, 0.6f), 400, true);
            Pose(0f);

            Canvas canvas = UiTheme.CreateCanvas("Impact Flash", 81);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            p.Own(canvas.gameObject);
            flash = UiTheme.Block("Flash", canvas.transform, new Color(1f, 0.92f, 0.8f, 0f));
            flash.raycastTarget = false;
            UiTheme.Stretch(flash.rectTransform);

            var sound = new GameObject("Fall Sound");
            p.Own(sound);
            Sfx.AddLoop(sound, "amb_wind", 1f, false);
            Sfx.AddLoop(sound, "fire_crackle", 0.8f, false);
            Sfx.Play("warp_in", 0.8f, 0.45f);
        }

        private ParticleSystem ReentryFire(string name, Vector3 at, float across, float rate, Vector2 life, Vector2 size, int most, bool white)
        {
            var go = new GameObject(name);
            go.transform.SetParent(puppet, false);
            go.transform.localPosition = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World; // left behind as she falls: the tail streams back
            main.maxParticles = most;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = 0f;
            main.startColor = white ? new Color(1f, 1f, 0.9f) : Color.white;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere; // the front half: the hull ploughing into the air
            shape.radius = across * 0.5f;
            shape.radiusThickness = white ? 0.2f : 1f;
            shape.scale = white ? new Vector3(1f, 0.8f, 0.7f) : new Vector3(1f, 0.8f, 2.4f);
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, EffectMaterials.VoxelFireSize(1.2f));
            var colourOverLife = ps.colorOverLifetime;
            colourOverLife.enabled = true;
            colourOverLife.color = EffectMaterials.VoxelFireAge();
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 2.5f;
            noise.frequency = 0.4f;
            noise.scrollSpeed = 1.5f;
            EffectMaterials.MakeVoxelFire(go.GetComponent<ParticleSystemRenderer>());
            ps.Play();
            return ps;
        }

        // Everything at the crash site (the wreck, its fires and lamp, the wreckage, the pickups) out of sight.
        private void HideWreck()
        {
            if (hidden) return;
            hidden = true;
            Transform site = hull;
            for (Transform t = hull; t != null; t = t.parent)
                if (t.name == "Crash Site") { site = t; break; }
            if (site == hull && hull.parent != null) site = hull.parent;
            foreach (Renderer r in site.GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
            foreach (Light l in site.GetComponentsInChildren<Light>())
                if (l.enabled) { l.enabled = false; hiddenLights.Add(l); }
            foreach (AudioSource a in site.GetComponentsInChildren<AudioSource>())
                if (a.isPlaying) { a.Pause(); pausedSounds.Add(a); }
        }

        private void ClearAir(bool clear)
        {
            if (clear && !fogOff) { fogWas = RenderSettings.fog; fogOff = true; RenderSettings.fog = false; }
            else if (!clear && fogOff) { fogOff = false; RenderSettings.fog = fogWas; }
        }

        /// <summary>Shows the wreck again and drops the falling copy (safe to call more than once).</summary>
        public void Restore()
        {
            ClearAir(false);
            foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
            foreach (Light l in hiddenLights) if (l != null) l.enabled = true;
            foreach (AudioSource a in pausedSounds) if (a != null) a.UnPause();
            hiddenRenderers.Clear();
            hiddenLights.Clear();
            pausedSounds.Clear();
            foreach (var entry in heated) if (entry.material != null) Object.Destroy(entry.material);
            heated.Clear();
            if (puppet != null) Object.Destroy(puppet.gameObject);
            puppet = null;
            hidden = false;
        }

        // ---------- The fall ----------

        private void Pose(float t)
        {
            if (puppet == null) return;
            Vector3 heading = Heading(t);
            float wobble = Mathf.Lerp(3f, 14f, t);
            Quaternion flying = Quaternion.LookRotation(heading, Vector3.up) *
                Quaternion.Euler(Mathf.Sin(Time.time * 7f) * wobble * 0.3f, 0f, Mathf.Sin(Time.time * 3.1f) * wobble + Mathf.Sin(Time.time * 11f) * 2f);
            // The last stretch: ploughing in, it settles into the wreck's own nose-down, rolled pose.
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.9f, 1f, t));
            puppet.SetPositionAndRotation(At(t), Quaternion.Slerp(flying, endTurn, settle));
            float heat = Mathf.Lerp(0.35f, 1f, Mathf.SmoothStep(0f, 1f, t / 0.7f));
            foreach (var entry in heated)
            {
                if (entry.material == null) continue;
                entry.material.SetColor("_BaseColor", Color.Lerp(entry.colour, Hot, heat * 0.35f));
                entry.material.SetColor("_EmissionColor", Hot * heat * heat * 0.9f);
            }
            // Far off (the long lens) the cubes are bigger, so the streak still reads; hotter, the fire grows thicker.
            float far = Mathf.Lerp(2.2f, 1f, Mathf.InverseLerp(0.2f, 0.4f, t));
            foreach (ParticleSystem fire in new[] { reentry, shock })
            {
                if (fire == null) continue;
                var main = fire.main;
                float k = far * Mathf.Lerp(0.7f, 1.1f, heat);
                main.startSize = fire == shock ? new ParticleSystem.MinMaxCurve(0.3f * k, 0.6f * k) : new ParticleSystem.MinMaxCurve(0.35f * k, 0.9f * k);
                var emission = fire.emission;
                emission.rateOverTimeMultiplier = (fire == shock ? 700f : 1400f) * Mathf.Lerp(0.5f, 1f, heat);
            }
        }

        private IEnumerator Fly(CutscenePlayer p)
        {
            bool wings = false, dressing = false;
            float trail = 0f;
            for (float s = 0f; s < Seconds && !p.Skipping; s += Time.deltaTime)
            {
                progress = s / Seconds;
                Pose(progress);
                Vector3 heading = Heading(progress);
                // The trail: fire off the hull, smoke behind it.
                trail += Time.deltaTime * 40f;
                for (; trail >= 1f; trail -= 1f)
                {
                    Vector3 at = puppet.position + Vector3.up * 2.4f + heading * Random.Range(-6f, 10f);
                    // Bigger while it's far off, so the long lens still sees a streak of fire.
                    ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, at, -heading, 1, Random.Range(2.5f, 4.5f) * Mathf.Lerp(2.4f, 1f, progress), 12f, 25f);
                    // Dark smoke, which reads against the sky where the fire washes out.
                    if (Random.value < Mathf.Lerp(0.9f, 0.4f, progress))
                        ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, puppet.position - heading * 14f + Vector3.up * 2f, -heading, 1,
                            Random.Range(3f, 5f) * Mathf.Lerp(1.8f, 1f, progress), 4f, 30f, new Color(0.2f, 0.18f, 0.17f));
                }
                // Both away from the chase camera, which flies on the starboard side.
                if (!wings && progress > 0.45f) { wings = true; BreakOff(p, "Wings And Fin", -1f); }
                if (!dressing && progress > 0.62f) { dressing = true; BreakOff(p, "Dressing", -1f); }
                yield return null;
            }
            progress = 1f;
            Impact(p);
        }

        // A part tears away and tumbles off behind, burning.
        private void BreakOff(CutscenePlayer p, string part, float toSide)
        {
            Transform piece = ShipModels.Part(ShipModels.Find(puppet), part);
            if (piece == null) return;
            piece.SetParent(null, true);
            p.Own(piece.gameObject);
            Vector3 velocity = Heading(progress) * Distance / Seconds * 0.7f + Vector3.up * 6f + side * toSide * 14f;
            Vector3 spin = Random.onUnitSphere * 160f;
            ParticleBurst.Explosion(piece.position + Vector3.up * 2f, 3f);
            Sfx.Play("car_explode", 0.7f, 1.2f);
            Sfx.Play("wood_smash", 0.6f, 0.7f);
            CameraShake.Add(0.25f);
            p.Background(Tumble(piece, velocity, spin));
            if (part == "Wings And Fin")
            {
                p.Background(p.Say("Mechanic", "...huh? Why is it so... warm...?", 2.8f, false));
            }
        }

        private static IEnumerator Tumble(Transform piece, Vector3 velocity, Vector3 spin)
        {
            for (float s = 0f; s < 4f && piece != null; s += Time.deltaTime)
            {
                velocity += Vector3.down * 9.8f * Time.deltaTime;
                velocity *= 1f - 0.35f * Time.deltaTime; // the air slows it, so it drops behind
                piece.position += velocity * Time.deltaTime;
                piece.Rotate(spin * Time.deltaTime, Space.World);
                if (Random.value < 0.5f) ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, piece.position, -velocity, 1, 2f, 4f, 30f);
                yield return null;
            }
            if (piece != null) Object.Destroy(piece.gameObject);
        }

        private void Impact(CutscenePlayer p)
        {
            Beat = "Impact";
            landed = true;
            bool quiet = p.Skipping;
            Restore();
            if (quiet) return;
            Vector3 at = end + Vector3.up * 2f;
            ParticleBurst.Explosion(at, 7f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Fireball, at, Vector3.up, 40, 5f, 14f, 70f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, end, Vector3.up, 60, 1.6f, 16f, 80f, new Color(0.42f, 0.33f, 0.2f));
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, at + Vector3.up * 3f, Vector3.up, 24, 6f, 4f, 50f, new Color(0.18f, 0.16f, 0.15f));
            CameraShake.Add(1f);
            Sfx.Play("car_explode", 1f, 0.6f);
            Sfx.Play("car_crash", 1f, 0.75f);
            Sfx.Play("wood_smash", 0.8f, 0.5f);
            p.Background(Flash(p));
        }

        private IEnumerator Flash(CutscenePlayer p)
        {
            for (float s = 0f; s < 0.7f && flash != null; s += Time.deltaTime)
            {
                flash.color = new Color(1f, 0.92f, 0.8f, Mathf.Lerp(0.9f, 0f, s / 0.7f));
                yield return null;
            }
            if (flash != null) flash.color = Color.clear;
        }

        // ---------- The shots ----------

        private static Vector3 Ground(Vector3 at, float height) => CutsceneActor.Ground(at) + Vector3.up * height;

        private IEnumerator Shots(CutscenePlayer p)
        {
            // 1. From the beach it comes in over, on a long lens: a fireball coming in from the sea.
            // The island's haze would fade it into the sky half a kilometre out: clear air for this shot only.
            Vector3 beach = Ground(end + back * 135f + side * 75f, 3f); // off to one side, out of the low sun's glare
            Camera(p, () => beach, () => ShipAt + Vector3.up * 2f, 24f);
            ClearAir(true);
            while (progress < SkyUntil && !landed) yield return null;
            ClearAir(false);
            // 2. Flying down beside it (not behind: that's through its own fire), the parts falling away on the far side.
            Beat = "Chase";
            Camera(p, () => ShipAt + side * 30f + Heading(progress) * 6f + Vector3.up * 5f, () => ShipAt + Vector3.up * 2f, 50f);
            yield return new WaitForSeconds(0.4f);
            if (!landed) yield return p.Say("Ship", "Warning: hull temperature is... yes.", 2.2f, false);
            while (progress < ChaseUntil && !landed) yield return null;
            // 3. Beside the trench as it comes in: the impact.
            Beat = landed ? "Impact" : "Ground";
            Vector3 trench = Ground(end - back * 22f + side * 30f, 1.8f);
            Camera(p, () => trench, () => landed ? end + Vector3.up * 2.5f : ShipAt + Vector3.up * 2.5f, 52f);
        }

        // A locked camera (the shots place it above the ground themselves), no player figure.
        private static void Camera(CutscenePlayer p, System.Func<Vector3> from, System.Func<Vector3> at, float fov)
        {
            p.Camera(new DroneCam.Shot
            {
                Position = from, Focus = at, FieldOfView = fov, Cut = true, Follow = 0f,
                ShowFigure = false, KeepAboveGround = false, Unscaled = false, Orbit = 0f,
            });
            // It starts the best part of a kilometre out.
            if (p.Drone != null && p.Drone.Camera != null) p.Drone.Camera.farClipPlane = Mathf.Max(p.Drone.Camera.farClipPlane, 2500f);
        }
    }
}
