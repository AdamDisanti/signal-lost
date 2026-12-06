using System.Collections.Generic;
using UnityEngine;

namespace SignalLost.Scanner
{
    public sealed class EnemySignalSource : TrackableTarget
    {
        [SerializeField] private bool isBuried = false;
        public bool IsBuried => isBuried;

        private static readonly List<EnemySignalSource> live = new List<EnemySignalSource>();

        /// <summary>Every enabled source (12-06 optimisation pass), so the scanner needn't search the scene on each scan.</summary>
        public static IReadOnlyList<EnemySignalSource> Live => live;

        private void OnEnable() => live.Add(this);

        protected override void OnDisable()
        {
            base.OnDisable();
            live.Remove(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLive() => live.Clear();

        public void SetBuried(bool buried)
        {
            isBuried = buried;
            if (buried)
            {
                SetSignalType(SignalType.UnderGround);
            }
            else
            {
                SetSignalType(SignalType.AboveGround);
            }

        }
    }
}
