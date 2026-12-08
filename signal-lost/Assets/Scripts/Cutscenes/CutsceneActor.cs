using System.Collections;
using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Cutscenes
{
    /// <summary>
    /// Actors for cutscenes: <see cref="Puppet"/> makes a stand-in from any prefab (Eugene, the cousins, Cavendish)
    /// with its AI, physics and colliders stripped, so it only stands where it's put and moves when told;
    /// <see cref="Walk"/> moves an actor (or the player, whose figure walks in the drone view) over the ground.
    /// </summary>
    public static class CutsceneActor
    {
        /// <summary>
        /// A lifeless copy of <paramref name="prefab"/>: every script, agent, collider and body removed before it wakes,
        /// so no AI, health bar or quest registers. Owned by the cutscene (gone when it ends) unless kept.
        /// </summary>
        public static GameObject Puppet(CutscenePlayer owner, GameObject prefab, Vector3 at, Quaternion rotation, string name = null)
        {
            if (prefab == null) return null;
            var holder = new GameObject("(puppet holder)");
            holder.SetActive(false);
            GameObject go = Object.Instantiate(prefab, holder.transform);
            go.name = name ?? prefab.name + " (cutscene)";
            // 12-07 (Lawson: Eugene had no shell and still had the flask on his back after the final boss): what the
            // stripped scripts would have set up in Awake/Start, done before they go.
            foreach (SignalLost.Enemies.HermitCrabRig crab in go.GetComponentsInChildren<SignalLost.Enemies.HermitCrabRig>(true)) crab.MountShellForPuppet();
            foreach (SignalLost.NPC.MerchantCrab merchant in go.GetComponentsInChildren<SignalLost.NPC.MerchantCrab>(true)) merchant.DropCarriedFlaskForPuppet();
            Strip(go);
            go.transform.SetParent(null, false);
            go.transform.SetPositionAndRotation(Ground(at), rotation);
            Object.Destroy(holder);
            if (owner != null) owner.Own(go);
            return go;
        }

        /// <summary>Strips scripts, agents, colliders and bodies (call while the object is inactive).</summary>
        public static void Strip(GameObject go)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                foreach (AudioSource source in t.GetComponents<AudioSource>()) source.enabled = false;
                // Newest first, and never one that another remaining component requires (Unity refuses, with an error).
                for (int pass = 0; pass < 6; pass++)
                {
                    Component[] all = t.GetComponents<Component>();
                    bool removed = false;
                    for (int i = all.Length - 1; i >= 0; i--)
                    {
                        Component c = all[i];
                        if (c == null || !Strippable(c) || RequiredByOther(c, all)) continue;
                        Object.DestroyImmediate(c);
                        all[i] = null;
                        removed = true;
                    }
                    if (!removed) break;
                }
            }
        }

        private static bool Strippable(Component c) =>
            (c is MonoBehaviour && !(c is UnityEngine.EventSystems.UIBehaviour)) || c is UnityEngine.AI.NavMeshAgent || c is Collider || c is Rigidbody || c is Joint;

        private static readonly System.Collections.Generic.Dictionary<System.Type, System.Type[]> requires = new System.Collections.Generic.Dictionary<System.Type, System.Type[]>();

        private static bool RequiredByOther(Component c, Component[] all)
        {
            System.Type type = c.GetType();
            foreach (Component other in all)
            {
                if (other == null || other == c) continue;
                foreach (System.Type needed in Requires(other.GetType()))
                    if (needed != null && needed.IsAssignableFrom(type)) return true;
            }
            return false;
        }

        private static System.Type[] Requires(System.Type type)
        {
            if (requires.TryGetValue(type, out System.Type[] cached)) return cached;
            var list = new System.Collections.Generic.List<System.Type>();
            foreach (RequireComponent r in (RequireComponent[])type.GetCustomAttributes(typeof(RequireComponent), true))
            {
                list.Add(r.m_Type0);
                list.Add(r.m_Type1);
                list.Add(r.m_Type2);
            }
            return requires[type] = list.ToArray();
        }

        /// <summary>The ground under a point (scenery only, not creatures or the player).</summary>
        public static Vector3 Ground(Vector3 at)
        {
            float y = DroneCam.GroundUnder(at);
            if (!float.IsNegativeInfinity(y) && Mathf.Abs(y - at.y) < 30f) at.y = y;
            return at;
        }

        public static void Face(Transform actor, Vector3 target)
        {
            if (actor == null) return;
            Vector3 d = target - actor.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) actor.rotation = Quaternion.LookRotation(d);
        }

        /// <summary>
        /// Moves <paramref name="actor"/> to <paramref name="to"/> over the ground in <paramref name="seconds"/>, facing
        /// the way it goes, with a little hop for crabs and capybaras. Moving the player makes their figure walk.
        /// </summary>
        public static IEnumerator Walk(CutscenePlayer p, Transform actor, Vector3 to, float seconds, bool hop)
        {
            if (actor == null) yield break;
            Vector3 from = actor.position;
            to = Ground(to);
            bool isPlayer = p != null && p.Player != null && actor == p.Player.transform;
            if (isPlayer && p.Drone != null) p.Drone.FigureWalking = true;
            Face(actor, to);
            for (float t = 0f; t < seconds && (p == null || !p.Skipping) && actor != null; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                Vector3 at = Ground(Vector3.Lerp(from, to, k));
                if (hop) at.y += Mathf.Abs(Mathf.Sin(t * 9f)) * 0.18f;
                actor.position = at;
                yield return null;
            }
            if (actor != null) actor.position = to;
            if (isPlayer && p.Drone != null) p.Drone.FigureWalking = false;
        }

        /// <summary>Puts the player at a spot facing a point (their figure stands there in the drone view).</summary>
        public static void PlacePlayer(CutscenePlayer p, Vector3 at, Vector3 lookAt)
        {
            if (p == null || p.Player == null) return;
            Transform t = p.Player.transform;
            t.position = Ground(at);
            Face(t, lookAt);
            Camera view = p.Player.GetComponentInChildren<Camera>(true);
            if (view != null && view.transform != t) view.transform.localRotation = Quaternion.identity;
        }
    }
}
