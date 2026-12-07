using System.Collections;
using System.Linq;
using SignalLost.Audio;
using SignalLost.Effects;
using UnityEngine;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// 12-06: a quest piece that its creatures keep in one piece (docs/mudlands.md section 5, "Quest crowds"): a cursed
    /// lantern and its lamplighter. While any of them is standing, the piece can't be broken
    /// (<see cref="Destructible.HeldTogether"/>): a blast or a bolt leaves it hanging on, the car only rocks it, and the
    /// keepers shout and patch it up (a cursed lantern goes out for a moment, then they light it again). Beat the keepers,
    /// then break it.
    /// </summary>
    [RequireComponent(typeof(Destructible))]
    public sealed class Keepers : MonoBehaviour
    {
        [SerializeField] private CritterGroup crew;
        [Tooltip("What a keeper shouts when it saves the piece.")]
        [SerializeField] private string[] shouts = { "PATCH IT!" };
        [Tooltip("Seconds until it's whole again.")]
        [SerializeField, Min(0.5f)] private float fixSeconds = 4f;

        private Destructible piece;
        private CursedLantern lantern;
        private bool fixing;

        public CritterGroup Crew => crew;

        public void Configure(CritterGroup group, string[] lines, float seconds)
        {
            crew = group;
            shouts = lines;
            fixSeconds = seconds;
        }

        private void Awake()
        {
            piece = GetComponent<Destructible>();
            lantern = GetComponent<CursedLantern>();
            piece.HeldTogether = () => crew != null && crew.Shown && !crew.AllDown;
            piece.Saved += OnSaved;
        }

        private void OnDestroy()
        {
            if (piece != null) piece.Saved -= OnSaved;
        }

        private void OnSaved(Destructible _)
        {
            if (lantern != null) lantern.Douse(fixSeconds);
            if (!fixing) StartCoroutine(Fix());
        }

        private IEnumerator Fix()
        {
            fixing = true;
            MudCritter shouter = crew != null ? crew.Members.Where(m => m != null && !m.IsDead).OrderBy(m => Vector3.Distance(m.transform.position, transform.position)).FirstOrDefault() : null;
            if (shouter != null && shouts.Length > 0)
                Emote.Show(shouter.transform, shouts[Random.Range(0, shouts.Length)], new Color(1f, 0.8f, 0.4f), 1.7f, 1.6f, 4f);
            yield return new WaitForSeconds(fixSeconds);
            fixing = false;
            if (piece == null || piece.IsBroken) yield break;
            piece.Health.Restore();
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, transform.position + Vector3.up, Vector3.up, 14, 0.5f, 2.5f, 60f, new Color(0.45f, 0.36f, 0.24f, 0.8f));
            Sfx.PlayAt("wood_smash", transform.position, 0.4f, 1.5f, 30f);
        }
    }
}
