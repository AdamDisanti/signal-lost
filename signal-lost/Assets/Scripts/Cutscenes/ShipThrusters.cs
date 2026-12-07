using System.Collections.Generic;
using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Cutscenes
{
    /// <summary>
    /// The repaired ship's engines (12-06, Adam: "replace the fire contrail with glowy blue sparking effects like the
    /// mining laser"): a Blender plume (<see cref="ShipModels.LoadPlume"/>) on each thruster socket, in the laser's cyan.
    /// <see cref="Main"/> drives the two main engines and the two pods (out of the back), <see cref="Lift"/> the four belly
    /// ports (down). Each plume grows with its throttle and flickers; its shock diamonds pulse, its arcs crackle round it
    /// like the laser's coils, and it throws cyan sparks. A light at the tail and one under the belly glow with them.
    /// </summary>
    public sealed class ShipThrusters : MonoBehaviour
    {
        /// <summary>The mining laser's charge-coil cyan (LaserChargeVisual).</summary>
        public static readonly Color Energy = new Color(0.3f, 0.95f, 1f);

        [Range(0f, 1f)] public float Main;
        [Range(0f, 1f)] public float Lift;
        /// <summary>Sparks on (off for far-away shots where they'd be lost, or many ships).</summary>
        public bool Sparks = true;

        private sealed class Plume
        {
            public Transform Root, Diamonds, Arcs, Flare;
            public bool IsLift;
            public float Size, Shown, Seed, SparkDebt;
            public Vector3 DiamondScale = Vector3.one, FlareScale = Vector3.one;
        }

        private readonly List<Plume> plumes = new List<Plume>();
        private Light tailLight, bellyLight;

        /// <summary>Puts thrusters on a repaired ship (the root from <see cref="ShipModels.LoadShip"/>), or returns its own.</summary>
        public static ShipThrusters Attach(Transform ship)
        {
            if (ship == null) return null;
            if (ship.TryGetComponent(out ShipThrusters existing)) return existing;
            var thrusters = ship.gameObject.AddComponent<ShipThrusters>();
            thrusters.Build();
            return thrusters;
        }

        private void Build()
        {
            var sockets = new List<Transform>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Thruster ")) sockets.Add(t);
            Vector3 tail = Vector3.zero, belly = Vector3.zero;
            int tails = 0, bellies = 0;
            foreach (Transform socket in sockets)
            {
                bool lift = socket.name.StartsWith("Thruster Lift");
                bool pod = socket.name.StartsWith("Thruster Pod");
                Transform plume = ShipModels.LoadPlume(transform);
                if (plume == null) return;
                plume.name = "Plume (" + socket.name + ")";
                plume.localPosition = transform.InverseTransformPoint(socket.position);
                plume.localRotation = lift ? Quaternion.LookRotation(Vector3.down, Vector3.forward) : Quaternion.LookRotation(Vector3.back);
                var p = new Plume
                {
                    Root = plume,
                    IsLift = lift,
                    Size = lift ? 0.85f : pod ? 1.15f : 1.9f,
                    Seed = Random.value * 100f,
                    Diamonds = ShipModels.Socket(plume, "Plume Diamonds"),
                    Arcs = ShipModels.Socket(plume, "Plume Arcs"),
                    Flare = ShipModels.Socket(plume, "Plume Flare"),
                };
                if (p.Diamonds != null) p.DiamondScale = p.Diamonds.localScale;
                if (p.Flare != null) p.FlareScale = p.Flare.localScale;
                plume.gameObject.SetActive(false);
                plumes.Add(p);
                if (lift) { belly += plume.localPosition; bellies++; }
                else { tail += plume.localPosition; tails++; }
            }
            if (tails > 0) tailLight = MakeLight("Thruster Glow (tail)", tail / tails + Vector3.back * 2.5f, 26f);
            if (bellies > 0) bellyLight = MakeLight("Thruster Glow (belly)", belly / bellies + Vector3.down * 1.5f, 16f);
        }

        private Light MakeLight(string name, Vector3 at, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Energy;
            light.range = range;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }

        /// <summary>Everything off at once (no fade).</summary>
        public void Off()
        {
            Main = Lift = 0f;
            foreach (Plume p in plumes) { p.Shown = 0f; p.Root.gameObject.SetActive(false); }
            if (tailLight != null) tailLight.enabled = false;
            if (bellyLight != null) bellyLight.enabled = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime, time = Time.time;
            foreach (Plume p in plumes)
            {
                if (p.Root == null) continue;
                float target = Mathf.Clamp01(p.IsLift ? Lift : Main);
                p.Shown = Mathf.MoveTowards(p.Shown, target, dt * (target > p.Shown ? 2.5f : 1.6f));
                bool on = p.Shown > 0.01f;
                if (p.Root.gameObject.activeSelf != on) p.Root.gameObject.SetActive(on);
                if (!on) continue;
                // The plume: longer with throttle, never quite steady.
                float flicker = 1f + (Mathf.PerlinNoise(p.Seed, time * 14f) - 0.5f) * 0.3f;
                float length = p.Size * (0.3f + 0.9f * p.Shown) * flicker;
                float width = p.Size * (0.75f + 0.25f * p.Shown) * (1f + (Mathf.PerlinNoise(time * 11f, p.Seed) - 0.5f) * 0.1f);
                p.Root.localScale = new Vector3(width, width, length);
                if (p.Diamonds != null)
                {
                    p.Diamonds.localScale = p.DiamondScale * (1f + Mathf.Sin(time * 38f + p.Seed) * 0.1f);
                }
                if (p.Flare != null) p.Flare.localScale = p.FlareScale * (0.9f + Mathf.PerlinNoise(p.Seed * 2f, time * 20f) * 0.25f);
                if (p.Arcs != null)
                {
                    // The crackle: spinning, and only there some of the time, jumping to a new angle each flash.
                    bool flash = Mathf.PerlinNoise(p.Seed * 3f, time * 9f) > 0.42f - p.Shown * 0.12f;
                    if (p.Arcs.gameObject.activeSelf != flash)
                    {
                        p.Arcs.gameObject.SetActive(flash);
                        if (flash) p.Arcs.rotation = Quaternion.AngleAxis(Random.Range(0f, 360f), p.Root.forward) * p.Arcs.rotation;
                    }
                    if (flash) p.Arcs.rotation = Quaternion.AngleAxis(720f * dt, p.Root.forward) * p.Arcs.rotation;
                }
                if (Sparks)
                {
                    p.SparkDebt += dt * 30f * p.Shown * p.Size;
                    if (p.SparkDebt >= 1f)
                    {
                        int n = Mathf.FloorToInt(p.SparkDebt);
                        p.SparkDebt -= n;
                        Vector3 dir = p.Root.forward;
                        ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, p.Root.position + dir * 0.3f * p.Size, dir, n, 0.09f * p.Size,
                            (6f + 10f * p.Shown) * p.Size, 22f, Color.Lerp(Energy, Color.white, Random.value * 0.5f));
                    }
                }
            }
            Glow(tailLight, Main, 9f, time);
            Glow(bellyLight, Lift, 7f, time + 3f);
        }

        private static void Glow(Light light, float throttle, float peak, float time)
        {
            if (light == null) return;
            light.enabled = throttle > 0.01f;
            light.intensity = peak * throttle * (0.85f + Mathf.PerlinNoise(time * 12f, 0.3f) * 0.3f);
        }
    }
}
