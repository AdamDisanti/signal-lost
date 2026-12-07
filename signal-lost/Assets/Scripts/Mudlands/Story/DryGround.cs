using UnityEngine;

namespace SignalLost.Mudlands
{
    /// <summary>
    /// Dry footing over the bog (12-05): its collider's box counts as land (<see cref="MudZone.Dry"/>), so you don't
    /// wade while standing on it. On the gong islands; the stepping stones manage their own (they sink and bob).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class DryGround : MonoBehaviour
    {
        private Bounds box;
        private bool added;

        private void OnEnable()
        {
            Physics.SyncTransforms();
            box = GetComponent<Collider>().bounds;
            MudZone.Dry.Add(box);
            added = true;
        }

        private void OnDisable()
        {
            if (added) MudZone.Dry.Remove(box);
            added = false;
        }
    }
}
