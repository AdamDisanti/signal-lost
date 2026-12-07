using SignalLost.Audio;
using SignalLost.Effects;
using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// A stepping stone in the bog that sinks into the mud if you stand on it too long, then floats back up. Part of the
    /// Three Gongs route (and anywhere else stones are placed). 12-05: the route between the gongs is a parkour line, so
    /// stones differ: some crumble fast (<see cref="holdSeconds"/>), the tall ones bob up and down (<see cref="bob"/>), and
    /// a stone that's up counts as dry land (<see cref="MudZone.Dry"/>): you run and jump at full speed on it.
    /// </summary>
    public sealed class SinkingStone : MonoBehaviour
    {
        [SerializeField, Min(0.2f)] private float holdSeconds = 1.5f;
        [Tooltip("Bobs up and down by this much (m), slowly; 0 stays put.")]
        [SerializeField, Min(0f)] private float bob;
        private Vector3 rest;
        private float stoodFor, sunkUntil, phase;
        private Transform player;
        private Collider box;
        private Bounds dryBox;
        private bool dry;

        public void Configure(float hold, float bobHeight)
        {
            holdSeconds = hold;
            bob = bobHeight;
        }

        private void Start()
        {
            rest = transform.position;
            phase = (rest.x * 0.37f + rest.z * 0.21f) % (Mathf.PI * 2f);
            box = GetComponent<Collider>();
            var controller = FindAnyObjectByType<FirstPersonController>();
            player = controller != null ? controller.transform : null;
        }

        private void OnDisable() => SetDry(false);

        private void SetDry(bool on)
        {
            if (dry) MudZone.Dry.Remove(dryBox);
            dry = false;
            if (!on || box == null) return;
            dryBox = box.bounds;
            dryBox.Expand(new Vector3(1.4f, 0f, 1.4f)); // 12-06: the player's middle can hang past the stone's edge
            MudZone.Dry.Add(dryBox);
            dry = true;
        }

        private void Update()
        {
            Vector3 home = rest + Vector3.up * (bob > 0f ? Mathf.Sin(Time.time * 1.9f + phase) * bob : 0f);
            if (Time.time < sunkUntil)
            {
                SetDry(false);
                transform.position = Vector3.MoveTowards(transform.position, rest + Vector3.down * 1.4f, Time.deltaTime * 2.5f);
                return;
            }
            bool up = transform.position.y > home.y - 0.35f;
            if (up && (!dry || bob > 0f)) SetDry(true);
            else if (!up && dry) SetDry(false);
            if (player == null) return;
            Vector3 offset = player.position - transform.position;
            bool on = offset.Flatten().magnitude < 1.1f && offset.y > -0.2f && offset.y < 1.2f;
            stoodFor = on ? stoodFor + Time.deltaTime : Mathf.Max(0f, stoodFor - Time.deltaTime);
            float wobble = stoodFor / holdSeconds;
            transform.position = Vector3.MoveTowards(transform.position, home + Vector3.down * 0.25f * wobble, Time.deltaTime * 2f);
            transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 25f) * 4f * wobble, 0f, Mathf.Cos(Time.time * 21f) * 4f * wobble);
            if (stoodFor < holdSeconds) return;
            stoodFor = 0f;
            sunkUntil = Time.time + 2.5f;
            Sfx.PlayAt("mud_splat", transform.position, 0.8f, 0.7f, 30f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Water, transform.position, Vector3.up, 20, 0.3f, 3f, 60f, new Color(0.35f, 0.28f, 0.2f, 0.8f));
        }
    }
}
