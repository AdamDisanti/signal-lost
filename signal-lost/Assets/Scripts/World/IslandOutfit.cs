using SignalLost.NPC;
using UnityEngine;

namespace SignalLost.World
{
    /// <summary>
    /// Dresses this Cavendish or Eugene for one island's look whatever the scene's <see cref="StageTheme"/> says (12-05):
    /// the Mudlands has no stage theme (the mechanic keeps the meadow look there) but wants the cast in moss and mushrooms.
    /// </summary>
    [RequireComponent(typeof(NpcActor))]
    public sealed class IslandOutfit : MonoBehaviour
    {
        [SerializeField] private IslandLook look = IslandLook.Swamp;

        public void Configure(IslandLook islandLook) => look = islandLook;

        private void Start() => Outfits.Dress(GetComponent<NpcActor>(), look);
    }
}
