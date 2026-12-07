using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SignalLost.Combat;
using SignalLost.Cutscenes;
using SignalLost.Enemies.Desert;
using SignalLost.Mudlands;
using SignalLost.Player;
using SignalLost.Progression;
using SignalLost.UI;
using UnityEngine;

namespace SignalLost.DevTools
{
    /// <summary>
    /// TESTING TOOL (the developer menu, docs/dev-menu.md): plays parts of a quest for the player, through the same paths
    /// the game uses, so everything a quest changes (loot, trophies, ship parts, map changes, the next quest-giver's
    /// lines) changes the way playing it would have. The quest lines (<see cref="DevQuestLine"/>) call these.
    /// </summary>
    public sealed class DevAutoplay
    {
        public PlayerLife Life { get; private set; }
        public PlayerInteractor Interactor { get; private set; }
        public FirstPersonController Movement { get; private set; }
        public GameObject Player => Life != null ? Life.gameObject : null;

        /// <summary>The player in the open scene, or null (the menu).</summary>
        public static DevAutoplay Find()
        {
            var life = Object.FindAnyObjectByType<PlayerLife>();
            if (life == null) return null;
            return new DevAutoplay
            {
                Life = life,
                Interactor = life.GetComponent<PlayerInteractor>(),
                Movement = life.GetComponent<FirstPersonController>()
            };
        }

        /// <summary>Closes any conversation without running what it would have started (the quest line does that itself).</summary>
        public void CloseTalk()
        {
            if (DialogueUi.Instance != null) DialogueUi.Instance.CloseAll();
        }

        /// <summary>Skips a playing cutscene (to its next choice, or its end).</summary>
        public void SkipCutscene()
        {
            if (CutscenePlayer.Playing) CutscenePlayer.SkipCurrent();
        }

        /// <summary>The player's health, topped up (they can't die while a quest is fast-forwarded).</summary>
        public void TopUp()
        {
            if (Life != null && !Life.IsDead) Life.Health.Heal(Life.Health.Max);
        }

        /// <summary>Puts the player at <paramref name="at"/> (on the ground), facing <paramref name="look"/> if given.</summary>
        public void Teleport(Vector3 at, Vector3? look = null)
        {
            if (Life == null) return;
            var body = Life.GetComponent<CharacterController>();
            Vector3 ground = Ground(at) + Vector3.up * 0.1f;
            Vector3 facing = look.HasValue ? look.Value - ground : Life.transform.forward;
            facing.y = 0f;
            if (body != null) body.enabled = false;
            Life.transform.SetPositionAndRotation(ground, facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(facing) : Life.transform.rotation);
            if (body != null) body.enabled = true;
            Physics.SyncTransforms();
            if (Movement != null) Movement.ResetMotion();
        }

        /// <summary>Stood a few metres in front of <paramref name="npc"/>, facing them: where a quest starts.</summary>
        public void StandBefore(Transform npc, float distance = 3f)
        {
            if (npc == null) return;
            Vector3 forward = npc.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            Vector3 spot = npc.position + forward.normalized * distance;
            // Not inside something solid: try round the NPC until the spot is clear.
            for (int i = 0; i < 8 && Physics.CheckCapsule(Ground(spot) + Vector3.up * 0.5f, Ground(spot) + Vector3.up * 1.6f, 0.35f, ~0, QueryTriggerInteraction.Ignore); i++)
                spot = npc.position + Quaternion.Euler(0f, 45f * (i + 1), 0f) * forward.normalized * distance;
            Teleport(spot, npc.position);
        }

        /// <summary>The ground under a point (ignoring characters), or the point itself.</summary>
        public static Vector3 Ground(Vector3 point)
        {
            RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 4f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 ground = point;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider is CharacterController || hit.collider.GetComponentInParent<Health>() != null) continue;
                if (hit.distance >= best) continue;
                best = hit.distance;
                ground = hit.point;
            }
            return ground;
        }

        /// <summary>
        /// Brings <paramref name="target"/> down for real, a slice at a time, so its phases, deaths and drops run the
        /// usual way. A boss that refuses hits for a while (a shield, a phase change) gets unblockable ones.
        /// </summary>
        public IEnumerator Kill(Health target, float giveUp = 90f)
        {
            if (target == null) yield break;
            float until = Time.time + giveUp, refusedSince = -1f;
            while (target != null && !target.IsDead && Time.time < until)
            {
                TopUp();
                SkipCutscene();
                if (!target.gameObject.activeInHierarchy) { yield return null; continue; }
                bool hit = target.TakeDamage(target.Max * 0.12f, Player);
                if (hit) refusedSince = -1f;
                else if (refusedSince < 0f) refusedSince = Time.time;
                else if (Time.time - refusedSince > 3f) target.TakeUnblockableDamage(target.Max * 0.12f, Player);
                yield return new WaitForSeconds(0.15f);
            }
        }

        /// <summary>Kills every one of <paramref name="targets"/> (a band of bosses).</summary>
        public IEnumerator KillAll(IEnumerable<Health> targets, float giveUp = 120f)
        {
            foreach (Health target in targets.Where(t => t != null).ToList()) yield return Kill(target, giveUp);
        }

        /// <summary>
        /// Picks up whatever loot is lying about: walks onto ship parts and main parts (they're collected by walking up to
        /// them), and takes trophies and key items with E. Scrap is left to the magnet.
        /// </summary>
        public IEnumerator CollectLoot(float giveUp = 15f)
        {
            float until = Time.time + giveUp;
            while (Time.time < until)
            {
                ShipPartDrop part = Object.FindObjectsByType<ShipPartDrop>(FindObjectsSortMode.None).FirstOrDefault(d => d.Display != null);
                EngineCorePickup core = Object.FindObjectsByType<EngineCorePickup>(FindObjectsSortMode.None).FirstOrDefault(d => d.Display != null);
                Transform walkTo = part != null ? part.Display : core != null ? core.Display : null;
                foreach (TrophyPickup trophy in Object.FindObjectsByType<TrophyPickup>(FindObjectsSortMode.None))
                    if (trophy.isActiveAndEnabled && Interactor != null) trophy.Interact(Interactor);
                foreach (KeyItemPickup key in Object.FindObjectsByType<KeyItemPickup>(FindObjectsSortMode.None))
                    if (key.isActiveAndEnabled && Interactor != null) key.Interact(Interactor);
                if (walkTo == null) yield break;
                Teleport(walkTo.position);
                yield return new WaitForSeconds(0.3f); // a pickup's drop animation must finish before it can be taken
            }
        }

        /// <summary>Sets every carried trophy on a free stand of its level (as E on the stand would).</summary>
        public void PlaceTrophies()
        {
            if (Interactor == null) return;
            foreach (TrophyStand stand in Object.FindObjectsByType<TrophyStand>(FindObjectsSortMode.None))
                if (stand.isActiveAndEnabled && stand.CanInteract(Interactor)) stand.Interact(Interactor);
        }
    }
}
