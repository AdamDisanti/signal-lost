using System;
using System.Collections;
using SignalLost.Audio;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Enemies.Desert;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// One boss's fight in the level: the boss is not there until the story arms it (Cavendish gave directions), then
    /// coming within <see cref="triggerRadius"/> of its arena plays its entrance and starts the fight (its fodder
    /// spawner joins in through the boss). Beaten, it reports back to the story. 12-05: if the player dies during the
    /// fight, the boss leaves (it resets and vanishes) and the encounter waits again, so coming back plays the entrance
    /// again.
    /// </summary>
    public sealed partial class MudBossEncounter : MonoBehaviour
    {
        public enum State { Waiting, Armed, Cutscene, Fighting, Defeated }

        [SerializeField] private MudBoss boss;
        [SerializeField, Min(5f)] private float triggerRadius = 30f;

        public State Current { get; private set; }
        public MudBoss Boss => boss;
        public event Action Started, Defeated;

        private PlayerLife player;
        private Health playerHealth;
        private bool diedInEntrance;

        public void Configure(MudBoss target, float radius)
        {
            boss = target;
            triggerRadius = radius;
        }

        private void Awake()
        {
            if (boss != null) boss.gameObject.SetActive(false);
            Signal(false);
        }

        private void OnEnable()
        {
            if (boss != null) boss.Beaten += OnBeaten;
            HookPlayer();
        }

        private void OnDisable()
        {
            if (boss != null) boss.Beaten -= OnBeaten;
            if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
            playerHealth = null;
        }

        // 12-06: PlayerLife fills its Health in its own Awake, which can run after this OnEnable (player.Health was
        // null, an NRE at Play start, so the boss never left). Take the Health component straight off the player, and
        // keep trying from Update if the player isn't there yet.
        private void HookPlayer()
        {
            if (playerHealth != null) return;
            if (player == null) player = FindAnyObjectByType<PlayerLife>();
            if (player == null) return;
            playerHealth = player.GetComponent<Health>();
            if (playerHealth != null) playerHealth.Died += OnPlayerDied;
        }

        // The player died in this fight: the boss resets itself on the same event (DesertMiniBoss); a frame later, once it
        // has, it leaves, and the encounter is armed again for the player's return.
        private void OnPlayerDied(Health _)
        {
            // 12-06: dying during the entrance left the boss fighting an empty arena (Leave only ran while Fighting):
            // the entrance plays out, then the boss leaves (Run).
            if (Current == State.Cutscene) { diedInEntrance = true; return; }
            if (Current != State.Fighting || boss == null || boss.IsDead) return;
            StartCoroutine(Leave());
        }

        private IEnumerator Leave()
        {
            yield return null;
            if (Current != State.Fighting || boss == null || boss.IsDead) yield break;
            boss.gameObject.SetActive(false);
            Current = State.Armed;
            Signal(true);
        }

        private BossEntrance entrance;

        /// <summary>Skips the boss's entrance cutscene, as Space would (the developer menu's fast-forward).</summary>
        public void SkipEntrance() => entrance?.Skip();

        /// <summary>The story has given the directions: the boss waits for the player.</summary>
        public void Arm()
        {
            if (Current != State.Waiting) return;
            Current = State.Armed;
            Signal(true);
        }

        private void Update()
        {
            HookPlayer();
            if (Current != State.Armed || playerHealth == null || player.IsRespawning || playerHealth.IsDead || UiMenus.AnyOpen) return;
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude <= triggerRadius) StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            Current = State.Cutscene;
            diedInEntrance = false;
            Signal(false);
            var cine = new BossEntrance(this);
            entrance = cine;
            cine.Begin();
            boss.enabled = false;
            var agent = boss.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            boss.gameObject.SetActive(true);
            if (!boss.ShowsOwnTitle) MudHud.Title(boss.Title, boss.Subtitle, 3.2f);
            boss.FaceCamera = cine.Camera;
            yield return boss.Entrance(cine);
            boss.FaceCamera = null;
            // The entrance leaves the boss where its fight begins; only a skipped or wandering one is put back.
            Vector3 start = boss.FightStart(transform.position);
            if (cine.Skipped || Vector3.Distance(boss.transform.position, start) > 4f) boss.transform.position = start;
            if (boss.WalksAfterEntrance) AgentUtil.Reenable(agent, 8f);
            boss.enabled = true;
            cine.End();
            entrance = null;
            if (diedInEntrance || (playerHealth != null && playerHealth.IsDead))
            {
                // The player died while it made its entrance: nobody to fight, so it leaves and waits again (unhurt:
                // nothing could hit it during the entrance).
                diedInEntrance = false;
                boss.gameObject.SetActive(false);
                Current = State.Armed;
                Signal(true);
                yield break;
            }
            Current = State.Fighting;
            Started?.Invoke();
        }

        private void OnBeaten(MudBoss _)
        {
            Current = State.Defeated;
            Defeated?.Invoke();
        }

        private void Signal(bool on)
        {
            if (TryGetComponent(out SignalLost.Scanner.QuestSignalSource signal)) signal.enabled = on;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, triggerRadius);
        }
    }
}
