using System.Collections.Generic;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// Makes the fried egg soft (12-06, Lawson: "have the egg not be fully solid ... a level of elasticity"). The egg's
    /// physics stays one thin rigid slab (stable in a pan that tilts and tosses), and its meshes flex on springs driven by
    /// how the egg's speed changes: the white sloshes behind when the pan moves under it, the yolk lags and sways, a
    /// landing squashes it flat and sends a ripple out across the white, and it flops as it turns over in a toss. Raw it is loose and slow to settle; as <see cref="Firmness"/> rises (it cooks) it stiffens and settles fast.
    /// </summary>
    public sealed class EggJelly : MonoBehaviour
    {
        /// <summary>0 raw (loose) to 1 set (firm). Set by the egg as it cooks.</summary>
        public float Firmness { get; set; }

        private sealed class Part
        {
            public Mesh mesh;
            public Renderer renderer;
            public float radius;  // of the white, in mesh units
            public Vector3[] rest, work;
            public float[] rim;   // 0 at the middle, 1 at the edge of the white
            public float[] lift;  // 0 at the base, 1 at the top of the yolk
        }

        private readonly List<Part> parts = new List<Part>();
        private Rigidbody body;
        private Vector3 lastVelocity;
        private Vector2 shear, shearVelocity;  // the white's slosh, in local XZ, as a fraction of the egg's radius
        private float squash, squashVelocity;  // + taller, - flatter
        private float ripple, ripplePhase;
        private bool started;

        private void Start()
        {
            body = GetComponent<Rigidbody>();
            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh source = filter.sharedMesh;
                if (source == null || !source.isReadable) continue;
                Mesh mesh = Instantiate(source);
                mesh.name = source.name + " (soft)";
                mesh.MarkDynamic();
                filter.sharedMesh = mesh;
                Vector3[] rest = mesh.vertices;
                float radius = 0.001f, top = 0.001f;
                foreach (Vector3 v in rest)
                {
                    radius = Mathf.Max(radius, new Vector2(v.x, v.z).magnitude);
                    top = Mathf.Max(top, v.y);
                }
                var part = new Part { mesh = mesh, renderer = filter.GetComponent<Renderer>(), radius = radius, rest = rest, work = new Vector3[rest.Length],
                    rim = new float[rest.Length], lift = new float[rest.Length] };
                for (int i = 0; i < rest.Length; i++)
                {
                    part.rim[i] = new Vector2(rest[i].x, rest[i].z).magnitude / radius;
                    part.lift[i] = Mathf.Clamp01(rest[i].y / top);
                }
                parts.Add(part);
            }
            if (body != null) lastVelocity = body.linearVelocity;
            started = true;
        }

        private void FixedUpdate()
        {
            if (!started || body == null) return;
            float dt = Time.fixedDeltaTime;
            Vector3 change = body.isKinematic ? Vector3.zero : body.linearVelocity - lastVelocity;
            lastVelocity = body.linearVelocity;
            // Lying still it feels nothing; the pan moving under it, a toss (it flops as it turns in the air) and a landing do.
            Vector3 local = transform.InverseTransformDirection(change);

            float firm = Mathf.Clamp01(Firmness);
            float k = Mathf.Lerp(45f, 260f, firm);
            float damping = 2f * Mathf.Sqrt(k) * Mathf.Lerp(0.1f, 0.35f, firm);
            float give = Mathf.Lerp(1.8f, 0.6f, firm);

            // The slosh: the white lags behind any shove (pushed the other way), then springs back and overshoots.
            shearVelocity -= new Vector2(local.x, local.z) * give;
            shearVelocity += (-k * shear - damping * shearVelocity) * dt;
            shear += shearVelocity * dt;
            if (shear.magnitude > 0.35f) shear = shear.normalized * 0.35f;

            // A landing (a sharp upward change) squashes it; it springs back up and a ripple runs out.
            float up = Mathf.Max(0f, local.y);
            squashVelocity -= up * give * 1.4f;
            if (up > 0.4f) ripple = Mathf.Min(1f, ripple + up * 0.25f * (1f - firm * 0.6f));
            squashVelocity += (-k * squash - damping * squashVelocity) * dt;
            squash = Mathf.Clamp(squash + squashVelocity * dt, -0.45f, 0.35f);

            ripple *= Mathf.Exp(-Mathf.Lerp(2.2f, 6f, firm) * dt);
            ripplePhase += dt * Mathf.Lerp(14f, 24f, firm);
        }

        private void LateUpdate()
        {
            if (!started) return;
            foreach (Part part in parts)
            {
                if (part.renderer != null && !part.renderer.gameObject.activeInHierarchy) continue;
                Deform(part);
            }
        }

        private void Deform(Part part)
        {
            Vector3[] rest = part.rest, work = part.work;
            float spread = 1f - squash * 0.5f; // flatter is wider (about the same volume)
            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 v = rest[i];
                float rim = part.rim[i], lift = part.lift[i];
                // The edge of the white moves most; the yolk (the high middle) sways from its base like a jelly.
                float sway = 0.25f + 0.75f * rim * rim + lift * 1.2f;
                float radius = part.radius;
                v.x = v.x * spread + shear.x * radius * sway;
                v.z = v.z * spread + shear.y * radius * sway;
                v.y = v.y * (1f + squash) + ripple * Mathf.Sin(rim * 9f - ripplePhase) * 0.05f * radius * rim;
                work[i] = v;
            }
            part.mesh.vertices = work;
            part.mesh.RecalculateNormals();
            part.mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            foreach (Part part in parts)
                if (part.mesh != null) Destroy(part.mesh);
        }
    }
}
