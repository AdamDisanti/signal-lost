using System.Collections.Generic;
using UnityEngine;

namespace SignalLost.Inventory
{
    /// <summary>
    /// One chunk of scrap dropped by a defeated enemy (meeting notes 2026-10-20). It pops out, lands, then floats, bobs
    /// and spins at the size and height every collectable shares (<see cref="GroundItem"/>), and once the player walks
    /// within <see cref="MagnetRadius"/> it is sucked into their pockets and
    /// sorted into the inventory. Built at runtime from primitives, so no prefab is needed; shape and colour
    /// tell the four types apart.
    /// </summary>
    public sealed class ScrapPickup : MonoBehaviour
    {
        public const float MagnetRadius = 3.5f;
        private const float Gravity = 18f, Lifetime = 120f;
        private static readonly Dictionary<ScrapType, Material> Materials = new Dictionary<ScrapType, Material>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private ScrapType type;
        private Vector3 velocity;
        private float born, restY, spin;
        private bool landed, pulled;

        public ScrapType Type => type;

        private static readonly HashSet<object> blockers = new HashSet<object>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBlockers() => blockers.Clear();

        /// <summary>
        /// Stops all scrap from dropping while <paramref name="owner"/> holds the block (12-06: the final fight drops
        /// only its mechanic's items, never scrap). One claim per owner, like <see cref="SignalLost.Combat.Health.Guard"/>.
        /// </summary>
        public static void Block(object owner) { if (owner != null) blockers.Add(owner); }
        public static void Unblock(object owner) => blockers.Remove(owner);
        /// <summary>True while anything blocks scrap drops.</summary>
        public static bool Blocked
        {
            get
            {
                blockers.RemoveWhere(o => o is Object u && u == null); // a destroyed owner lets go
                return blockers.Count > 0;
            }
        }

        /// <summary>Spawns one chunk at <paramref name="position"/>, thrown with <paramref name="launch"/> (null while <see cref="Blocked"/>).</summary>
        public static ScrapPickup Spawn(ScrapType type, Vector3 position, Vector3 launch)
        {
            if (Blocked) return null;
            GameObject chunk;
            GameObject model = ScrapCatalog.Model(type);
            if (model != null)
            {
                // The scrap model (ScrapCatalog), centred on the pickup so it tumbles and spins about its middle.
                chunk = new GameObject(ScrapInfo.Name(type) + " Scrap");
                GameObject visual = Instantiate(model, chunk.transform);
                visual.transform.localPosition = -VisualCentre(visual);
                foreach (Collider part in visual.GetComponentsInChildren<Collider>()) Destroy(part);
            }
            else
            {
                PrimitiveType shape = type == ScrapType.Wiring ? PrimitiveType.Cylinder :
                    type == ScrapType.FuelCells ? PrimitiveType.Capsule : PrimitiveType.Cube;
                chunk = GameObject.CreatePrimitive(shape);
                chunk.name = ScrapInfo.Name(type) + " Scrap";
                Destroy(chunk.GetComponent<Collider>()); // walked through, never blocks or catches bolts
                chunk.transform.localScale = 1.4f * (type == ScrapType.Wiring ? new Vector3(0.08f, 0.22f, 0.08f) :
                    type == ScrapType.FuelCells ? new Vector3(0.16f, 0.14f, 0.16f) :
                    type == ScrapType.CircuitBoards ? new Vector3(0.3f, 0.04f, 0.22f) : new Vector3(0.3f, 0.07f, 0.26f));
                var renderer = chunk.GetComponent<Renderer>();
                renderer.sharedMaterial = MaterialFor(type);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // The shared collectable size (GroundItem), measured upright before it is thrown.
            Bounds bounds = GroundItem.VisibleBounds(chunk.transform);
            float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (longest > 0.0001f) chunk.transform.localScale *= GroundItem.Size / longest;
            chunk.transform.position = position;
            chunk.transform.rotation = Random.rotation;
            var pickup = chunk.AddComponent<ScrapPickup>();
            pickup.type = type;
            pickup.velocity = launch;
            pickup.born = Time.time;
            pickup.spin = Random.Range(90f, 200f) * (Random.value < 0.5f ? -1f : 1f);
            return pickup;
        }

        private static Vector3 VisualCentre(GameObject visual)
        {
            var bounds = new Bounds(visual.transform.position, Vector3.zero);
            foreach (Renderer part in visual.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(part.bounds);
            return bounds.center - visual.transform.position;
        }

        private static Material MaterialFor(ScrapType type)
        {
            if (Materials.TryGetValue(type, out Material material) && material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader) { name = ScrapInfo.Name(type) + " (runtime)" };
            Color color = ScrapInfo.Color(type);
            material.SetColor(BaseColorId, color);
            material.EnableKeyword("_EMISSION");
            material.SetColor(EmissionId, color * 0.6f); // a faint glow so scrap reads against grey regolith
            Materials[type] = material;
            return material;
        }

        private void Update()
        {
            PlayerInventory inventory = PlayerInventory.Current;
            float age = Time.time - born;
            if (age > Lifetime) { Destroy(gameObject); return; }

            Vector3 chest = inventory != null ? inventory.transform.position + Vector3.up * 1f : transform.position;
            float distance = Vector3.Distance(transform.position, chest);
            if (!pulled && inventory != null && age > 0.6f && distance <= MagnetRadius) pulled = true;

            if (pulled)
            {
                // Sucked in: accelerates toward the player and shrinks as it arrives.
                float speed = Mathf.Lerp(6f, 22f, Mathf.Clamp01(age));
                transform.position = Vector3.MoveTowards(transform.position, chest, speed * Time.deltaTime);
                transform.localScale *= 1f - 2f * Time.deltaTime;
                if (Vector3.Distance(transform.position, chest) < 0.35f)
                {
                    inventory.AddScrap(type, 1);
                    Destroy(gameObject);
                }
                return;
            }

            if (!landed)
            {
                velocity.y -= Gravity * Time.deltaTime;
                Vector3 step = velocity * Time.deltaTime;
                if (velocity.y < 0f && Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out RaycastHit ground,
                        0.25f - step.y, ~0, QueryTriggerInteraction.Ignore) && !ground.collider.GetComponentInParent<PlayerInventory>())
                {
                    landed = true;
                    restY = ground.point.y + GroundItem.Hover;
                }
                else transform.position += step;
                transform.Rotate(velocity.magnitude * 40f * Time.deltaTime, spin * Time.deltaTime, 0f, Space.World);
                return;
            }

            // Resting: rises to the shared hover height, then bobs and spins like every collectable (GroundItem).
            Vector3 position = transform.position;
            float t = Time.time + born;
            position.y = Mathf.Lerp(position.y, restY + Mathf.Sin(t * GroundItem.BobSpeed) * GroundItem.BobHeight, 6f * Time.deltaTime);
            transform.position = position;
            // Settle upright, then turn so the model reads.
            Quaternion upright = Quaternion.Euler(0f, transform.eulerAngles.y + Mathf.Sign(spin) * GroundItem.SpinSpeed * Time.deltaTime, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, upright, 6f * Time.deltaTime);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Materials.Clear();
    }
}
