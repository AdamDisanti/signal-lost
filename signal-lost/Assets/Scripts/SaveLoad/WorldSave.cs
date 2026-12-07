using System;
using System.Collections.Generic;
using System.Globalization;
using SignalLost.Combat;
using SignalLost.Mudlands;
using SignalLost.Progression;
using SignalLost.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SignalLost.SaveLoad
{
    /// <summary>
    /// The level's things that change for good as you play, the same way on every island (12-07): quest tasks done
    /// (eggs taken, crystals socketed, fires smothered), cracked stones punched away, and anything smashed (barricades,
    /// barrels, crates, lantern poles, the dam). Each is remembered by where it sits in the scene's hierarchy
    /// (<see cref="PathOf"/>), and put back quietly on load: no dust, no sound, no item cards.
    /// Trophies lying in the loot, not yet picked up, are kept with where they lie.
    /// </summary>
    public static class WorldSave
    {
        public const string Task = "task", Post = "post", Smash = "smash", Crowd = "crowd", Down = "down";

        // ---------- Paths ----------

        /// <summary>
        /// Where <paramref name="item"/> sits in its scene: each name from the root down, with "#n" when siblings share
        /// the name (n counts only those), so the same object gets the same path every time the scene loads.
        /// </summary>
        public static string PathOf(Transform item)
        {
            var parts = new List<string>();
            for (Transform at = item; at != null; at = at.parent)
            {
                int index = 0, count = 0;
                if (at.parent != null)
                {
                    for (int i = 0; i < at.parent.childCount; i++)
                    {
                        Transform sibling = at.parent.GetChild(i);
                        if (sibling.name != at.name) continue;
                        if (sibling == at) index = count;
                        count++;
                    }
                }
                else
                {
                    GameObject[] roots = at.gameObject.scene.IsValid() ? at.gameObject.scene.GetRootGameObjects() : new GameObject[0];
                    foreach (GameObject root in roots)
                    {
                        if (root.name != at.name) continue;
                        if (root.transform == at) index = count;
                        count++;
                    }
                }
                parts.Add(count > 1 ? $"{at.name}#{index}" : at.name);
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        /// <summary>Every <typeparamref name="T"/> in the open scene (inactive ones too), by path.</summary>
        public static Dictionary<string, T> ByPath<T>() where T : Component
        {
            var found = new Dictionary<string, T>();
            Scene scene = SceneManager.GetActiveScene();
            foreach (T item in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (item == null || item.gameObject.scene != scene) continue;
                string path = PathOf(item.transform);
                if (!found.ContainsKey(path)) found.Add(path, item);
            }
            return found;
        }

        /// <summary>The <typeparamref name="T"/> at <paramref name="path"/> in a map from <see cref="ByPath{T}"/>, or null.</summary>
        public static T Find<T>(Dictionary<string, T> map, string path) where T : Component =>
            path != null && map.TryGetValue(path, out T item) ? item : null;

        private static string Fact(string kind, Component item) => kind + "|" + PathOf(item.transform);

        /// <summary>The paths saved for <paramref name="kind"/>.</summary>
        public static IEnumerable<string> PathsOf(SaveData data, string kind)
        {
            string prefix = kind + "|";
            foreach (string fact in data.world)
                if (fact.StartsWith(prefix, StringComparison.Ordinal)) yield return fact.Substring(prefix.Length);
        }

        // ---------- Saving ----------

        public static void Capture(SaveData data)
        {
            Scene scene = SceneManager.GetActiveScene();
            foreach (QuestTask task in UnityEngine.Object.FindObjectsByType<QuestTask>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (task.IsDone && task.gameObject.scene == scene) data.world.Add(Fact(Task, task));
            foreach (PunchPost post in UnityEngine.Object.FindObjectsByType<PunchPost>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (post.IsBroken && post.gameObject.scene == scene) data.world.Add(Fact(Post, post));
            foreach (Destructible piece in UnityEngine.Object.FindObjectsByType<Destructible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (piece.IsBroken && piece.gameObject.scene == scene) data.world.Add(Fact(Smash, piece));
            foreach (CritterGroup group in UnityEngine.Object.FindObjectsByType<CritterGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (group.gameObject.scene != scene) continue;
                string path = PathOf(group.transform);
                if (group.WasShown) data.world.Add(Crowd + "|" + path);
                foreach (int i in group.Downed()) data.world.Add(Down + "|" + path + "|" + i);
            }
            foreach (TrophyPickup trophy in UnityEngine.Object.FindObjectsByType<TrophyPickup>(FindObjectsSortMode.None))
            {
                if (trophy.Trophy == null || CampSave.IsPlaced(trophy.Trophy.Id)) continue;
                data.lyingTrophies.Add(trophy.Trophy.Id);
                data.lyingTrophyAt.Add(trophy.transform.position);
            }
        }

        // ---------- Loading ----------

        /// <summary>The world's done and broken things, back quietly (before the story's step is put back).</summary>
        public static void Restore(SaveData data)
        {
            Dictionary<string, QuestTask> tasks = ByPath<QuestTask>();
            foreach (string path in PathsOf(data, Task)) Find(tasks, path)?.RestoreDone();
            Dictionary<string, PunchPost> posts = ByPath<PunchPost>();
            foreach (string path in PathsOf(data, Post)) Find(posts, path)?.RestoreBroken();
            Dictionary<string, Destructible> pieces = ByPath<Destructible>();
            foreach (string path in PathsOf(data, Smash)) Find(pieces, path)?.RestoreBroken();
            // Crowds: the ones that had sprung up, and the creatures in them already beaten.
            Dictionary<string, CritterGroup> groups = ByPath<CritterGroup>();
            var shownGroups = new HashSet<string>(PathsOf(data, Crowd));
            var downed = new Dictionary<string, List<int>>();
            foreach (string fact in PathsOf(data, Down))
            {
                int bar = fact.LastIndexOf('|');
                if (bar < 0 || !int.TryParse(fact.Substring(bar + 1), out int index)) continue;
                string path = fact.Substring(0, bar);
                if (!downed.TryGetValue(path, out List<int> list)) downed[path] = list = new List<int>();
                list.Add(index);
            }
            foreach (KeyValuePair<string, CritterGroup> pair in groups)
            {
                bool shown = shownGroups.Contains(pair.Key);
                downed.TryGetValue(pair.Key, out List<int> gone);
                if (shown || gone != null) pair.Value.RestoreState(shown, gone ?? new List<int>());
            }
        }

        /// <summary>
        /// Trophies that were lying in the loot, back where they lay (after the story, which may have dropped its own:
        /// a trophy already lying, carried or on a stand isn't dropped twice).
        /// </summary>
        public static void RestoreLying(SaveData data)
        {
            var lying = new HashSet<string>();
            foreach (TrophyPickup trophy in UnityEngine.Object.FindObjectsByType<TrophyPickup>(FindObjectsSortMode.None))
                if (trophy.Trophy != null) lying.Add(trophy.Trophy.Id);
            var pockets = SignalLost.Inventory.PlayerInventory.Current;
            for (int i = 0; i < data.lyingTrophies.Count && i < data.lyingTrophyAt.Count; i++)
            {
                string id = data.lyingTrophies[i];
                if (string.IsNullOrEmpty(id) || lying.Contains(id) || CampSave.IsPlaced(id) || (pockets != null && pockets.HasKeyItem(id))) continue;
                TrophyPickup pickup = TrophyPickup.Create(id, data.lyingTrophyAt[i]);
                pickup.gameObject.AddComponent<SignalLost.Scanner.QuestSignalSource>();
                lying.Add(id);
            }
        }

        /// <summary>Every trophy lying in the loot in the open scene, by Id (stories hook their own up to them).</summary>
        public static Dictionary<string, TrophyPickup> LyingTrophies()
        {
            var found = new Dictionary<string, TrophyPickup>();
            foreach (TrophyPickup trophy in UnityEngine.Object.FindObjectsByType<TrophyPickup>(FindObjectsSortMode.None))
                if (trophy.Trophy != null && !found.ContainsKey(trophy.Trophy.Id)) found.Add(trophy.Trophy.Id, trophy);
            return found;
        }

        /// <summary>A number for a save's key/value list, the same on every machine.</summary>
        public static string Number(float value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
