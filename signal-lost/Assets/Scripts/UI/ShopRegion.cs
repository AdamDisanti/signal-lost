using SignalLost.Inventory;
using UnityEngine;

namespace SignalLost.UI
{
    /// <summary>
    /// Put one in a level to tell Eugene's shop which island it is on (<see cref="MerchantMenuUi.Region"/>). Since 12-07
    /// every shop stocks every upgrade not yet bought, whatever its region.
    /// </summary>
    public sealed class ShopRegion : MonoBehaviour
    {
        [SerializeField] private UpgradeRegion region = UpgradeRegion.Tutorial;

        public UpgradeRegion Region => region;

        private void Start() => MerchantMenuUi.Instance.Region = region;
    }
}
