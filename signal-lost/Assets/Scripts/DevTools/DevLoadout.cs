using System.Collections.Generic;
using SignalLost.Inventory;
using UnityEngine;

namespace SignalLost.DevTools
{
    /// <summary>
    /// TESTING TOOL (the developer menu, docs/dev-menu.md): the pockets a player would arrive with after playing every
    /// island before this one ("shop-complete", Adam 12-06). The pockets don't carry between scenes yet (the save
    /// system's job), so a jump fills them in:
    /// <list type="bullet">
    /// <item>every upgrade sold on the islands already passed, at its top tier (each tier bought in order, so tier
    /// requirements and key-item trade-ins work as in the shop);</item>
    /// <item>the key items those islands give (the Mudlands' Learner's Permit and boss items, the desert's Skimmer
    /// title), which the car upgrades trade in the way they would in the shop;</item>
    /// <item>two of each supply, and a little spare scrap.</item>
    /// </list>
    /// The island you land on adds nothing of its own: its shop is yours to try. The Wasteland keeps its own playtest
    /// loadout (<see cref="SignalLost.Finale.FinaleLoadout"/>: everything).
    /// </summary>
    public static class DevLoadout
    {
        // The shop region each island sells (island order: tutorial, caves, Mudlands, desert).
        private static readonly UpgradeRegion[] Regions =
            { UpgradeRegion.Tutorial, UpgradeRegion.CrystalCaves, UpgradeRegion.Mudlands, UpgradeRegion.DesertDunes };

        // The key items each island leaves in the pockets (the knuckles and the permit's flag come from StageSkip).
        private static readonly string[][] KeyItemsFrom =
        {
            new string[0],
            new string[0],
            new[] { KeyItems.LearnersPermit, KeyItems.KartWheel, KeyItems.MudstoneBead, KeyItems.WitchEmber },
            new[] { KeyItems.KartTitle }
        };

        // A little scrap left over, more the further along the run is.
        private static (ScrapType type, int amount)[] Spare(int island) => new[]
        {
            (ScrapType.ScrapMetal, 10 * island), (ScrapType.Wiring, 5 * island), (ScrapType.CircuitBoards, 3 * island), (ScrapType.FuelCells, island)
        };

        /// <summary>How many upgrades the last <see cref="Apply"/> installed (tests).</summary>
        public static int LastGiven { get; private set; }

        /// <summary>Fills <paramref name="player"/>'s pockets for arriving on island <paramref name="island"/> (0 = the tutorial).</summary>
        public static void Apply(GameObject player, int island)
        {
            LastGiven = 0;
            var pockets = player != null ? player.GetComponent<PlayerInventory>() : null;
            if (pockets == null || island <= 0 || island >= Regions.Length + 1) return;
            if (player.GetComponent<SignalLost.Finale.FinaleLoadout>() != null) return; // the Wasteland gives everything itself

            var regions = new HashSet<UpgradeRegion>();
            for (int i = 0; i < island && i < Regions.Length; i++)
            {
                regions.Add(Regions[i]);
                foreach (string item in KeyItemsFrom[i]) if (!pockets.HasKeyItem(item)) pockets.AddKeyItem(item);
            }

            // Mute the purchase listeners (each would pop an "upgrade installed" card); re-enabling applies it all once.
            var listeners = new List<Behaviour>();
            foreach (Behaviour b in new Behaviour[] { player.GetComponent<SignalLost.Player.PlayerUpgrades>(), player.GetComponent<SignalLost.Mudlands.DrunkDriving>() })
                if (b != null && b.enabled) { b.enabled = false; listeners.Add(b); }
            var before = new Dictionary<ScrapType, int>();
            foreach (ScrapType type in System.Enum.GetValues(typeof(ScrapType)))
            {
                before[type] = pockets.Scrap(type);
                pockets.AddScrap(type, 9999);
            }

            // Every tier in order (a tier needs the one below it, so loop until nothing more can be bought).
            for (bool bought = true; bought;)
            {
                bought = false;
                foreach (Upgrade upgrade in UpgradeCatalog.All)
                    if (upgrade.OneOff && regions.Contains(upgrade.Region) && !pockets.Owns(upgrade.Id) && pockets.Buy(upgrade))
                    {
                        bought = true;
                        LastGiven++;
                    }
            }
            foreach (Upgrade upgrade in UpgradeCatalog.All)
                if (upgrade.IsSupply)
                    while (pockets.SupplyCount(upgrade.Id) < 2 && pockets.Buy(upgrade)) { }

            // What they had, plus the spare.
            foreach (ScrapType type in System.Enum.GetValues(typeof(ScrapType)))
            {
                int keep = before[type];
                foreach ((ScrapType t, int amount) in Spare(island)) if (t == type) keep += amount;
                pockets.Spend(type, Mathf.Max(0, pockets.Scrap(type) - keep));
            }
            foreach (Behaviour b in listeners) b.enabled = true;
            Debug.Log($"[Developer menu] Pockets for {SignalLost.Progression.StageSkip.NameOf(island)}: {LastGiven} upgrades installed.");
        }
    }
}
