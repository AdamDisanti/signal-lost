using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SignalLost.Enemies.Desert;
using SignalLost.Progression;
using SignalLost.SaveLoad;
using UnityEngine;

namespace SignalLost.Mudlands
{
    // Save and load for the Mudlands (12-07). This is the save-only part of MudlandsStory; the story itself is in
    // Mudlands/Story/MudlandsStory.cs, which only calls AttachSave() at the end of Start.
    //
    // The story already keeps its progress as MudlandsProgress flags ("step.Gongs", "stock.2"), which the save carries
    // with the run. On top of that a save keeps the gongs rung, the Practical's course time and the loot of the boss
    // just beaten; SaveLevel (WorldSave) keeps everything smashed (barricades, the still, the log jam, the dam, lantern
    // poles, barrels and crates). Loading puts the world back as the steps before left it: beaten bosses gone, their
    // parts on Cavendish's pile, the Spirit Road up, the flood drained, the hex lanterns on the roofs, the roadhouse
    // gate open, the warm lanterns lit.
    public sealed partial class MudlandsStory : ISaveableLevel
    {
        public string Place => "The Mudlands";

        private void AttachSave() => SaveLevel.Attach(this);

        public bool CanSaveStep(out string reason)
        {
            reason = null;
            if (Fights.Any(f => f != null && (f.Current == MudBossEncounter.State.Cutscene || f.Current == MudBossEncounter.State.Fighting)))
                reason = "You can't save with enemies nearby. Get clear of the fight first.";
            else if (step == Step.Practical && courseStart >= 0f && courseTime < 0f)
                reason = "You can't save in the middle of the timed course.";
            return reason == null;
        }

        public void Capture(SaveData data)
        {
            data.stage = step.ToString();
            data.label = step == Step.Done ? "All Clear" : QuestNames[QuestNumber(step)];
            data.Set("courseTime", courseTime);
            for (int i = 0; i < gongs.Length; i++) if (gongs[i] != null && gongs[i].Rung) data.downed.Add("gong" + i);
        }

        // The step from which each boss counts as beaten, and the one from which its part is on the pile.
        private Step BeatenFrom(MudBossEncounter fight) =>
            fight == kong ? Step.KongLoot : fight == otter ? Step.SiltLoot : fight == witch ? Step.WitchLoot : Step.ClutchLoot;

        private Step PiledFrom(MudBossEncounter fight) =>
            fight == kong ? Step.Gongs : fight == otter ? Step.Lanterns : fight == witch ? Step.Clutch : Step.Done;

        private Step LootStep(MudBossEncounter fight) => BeatenFrom(fight);

        public IEnumerator Restore(SaveData save)
        {
            if (!Enum.TryParse(save.stage, out Step saved)) saved = Step.Arrive;
            // A fight can't be saved; older saves made in one pick up before it.
            courseTime = save.GetFloat("courseTime", -1f);
            courseStart = -1f;
            for (int level = Shelves.Length - 1; level > 0; level--)
                if (MudlandsProgress.Has("stock." + level)) { stock = Mathf.Max(stock, level); break; }

            // The bosses already beaten, and the loot of the one just beaten.
            foreach (MudBossEncounter fight in Fights)
            {
                if (fight == null || saved < BeatenFrom(fight)) continue;
                Transform part = fight.Boss != null ? fight.Boss.CarriedPart : null;
                fight.RestoreDefeated();
                var found = new Loot { Part = fight.Boss != null ? fight.Boss.PartName : null, Trophy = TrophyOf(fight) };
                loot[fight] = found;
                if (saved >= PiledFrom(fight))
                {
                    found.Copy = PileCopy(part);
                    Pile(fight);
                }
                if (saved != LootStep(fight)) continue;
                // Its part, if never picked up, is in the pockets (it can't be dropped again); its trophy, if it was
                // lying in the mud, is back where it lay.
                if (!string.IsNullOrEmpty(found.Part) && !ShipPartDrop.Recovered.Contains(found.Part))
                    ShipPartDrop.RecordRecovered(found.Part, MudlandsProgress.Stage);
                var drops = new List<TrophyPickup>();
                int lying = save.lyingTrophies.IndexOf(found.Trophy);
                if (lying >= 0 && lying < save.lyingTrophyAt.Count && !CampSave.IsPlaced(found.Trophy) && !Carrying(found.Trophy))
                    drops.Add(TrophyPickup.Create(found.Trophy, save.lyingTrophyAt[lying]));
                trophyDrops[fight] = drops;
            }

            // The Spirit Road: one section up for each gong rung.
            for (int i = 0; i < gongs.Length; i++)
            {
                if (gongs[i] == null || !save.downed.Contains("gong" + i)) continue;
                gongs[i].RestoreRung();
            }
            if (spiritRoad != null) for (int i = gongs.Count(g => g != null && g.Rung); i > 0; i--) spiritRoad.RaiseNext(true);

            // The curse on the rooftops, and the warm lanterns once the witch is beaten.
            if (saved >= Step.HexLanterns)
                foreach (CursedLantern hex in hexLanterns) if (hex != null && !hex.Out) hex.RestoreRevealed();
            if (saved > Step.ReportWitch)
                foreach (GameObject lamp in relitLanterns) if (lamp != null) lamp.SetActive(true);
            if (saved >= Step.Clutch && gate != null) gate.Open();
            yield return null;

            step = saved;
            if (step != Step.Arrive) MudlandsProgress.Set("step." + step); // as Advance and Finish do
            Setup(step);
            UpdateObjectives();
        }

        // A copy of a beaten boss's part for the safe-keeping pile at camp, as CopyForPile makes from the dropped one
        // (the boss is switched off here, so its size comes from the meshes, not the renderers).
        private GameObject PileCopy(Transform part)
        {
            if (safeKeeping == null || part == null) return null;
            var bounds = new Bounds(part.position, Vector3.zero);
            bool any = false;
            foreach (MeshFilter filter in part.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                Bounds local = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = filter.transform.TransformPoint(local.center + Vector3.Scale(local.extents,
                        new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f)));
                    if (!any) { bounds = new Bounds(point, Vector3.zero); any = true; }
                    else bounds.Encapsulate(point);
                }
            }
            var holder = new GameObject("Kept: " + part.name);
            holder.SetActive(false);
            holder.transform.SetParent(safeKeeping, false);
            GameObject copy = Instantiate(part.gameObject, part.position, part.rotation, holder.transform);
            copy.name = part.name;
            copy.SetActive(true);
            foreach (Component piece in copy.GetComponentsInChildren<Component>(true))
                if (!(piece is Transform) && !(piece is MeshFilter) && !(piece is MeshRenderer)) Destroy(piece);
            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            float scale = size > 0.01f ? Mathf.Clamp(0.8f / size, 0.2f, 3f) : 1f;
            copy.transform.localScale = part.lossyScale * scale;
            copy.transform.position = holder.transform.position + (part.position - bounds.center) * scale + Vector3.up * bounds.extents.y * scale;
            return holder;
        }
    }
}
