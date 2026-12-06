using System.Collections;
using SignalLost.Audio;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// The Dustbowl Speedway's boom across the start gate (docs/desert-revamp.md, Act 2): down until Marshal Mo hands over
    /// the Pit Pass, then it swings up. The arm is this object's child; it pivots about its own local Z.
    /// </summary>
    public sealed class BoomGate : MonoBehaviour
    {
        [SerializeField] private Transform arm;
        [SerializeField] private float openAngle = 80f;

        public bool Open { get; private set; }

        public void Raise()
        {
            if (Open || arm == null) return;
            Open = true;
            if (isActiveAndEnabled) StartCoroutine(Swing());
            else arm.localRotation = Quaternion.Euler(0f, 0f, openAngle);
        }

        private IEnumerator Swing()
        {
            Sfx.PlayAt("stone_rise", transform.position, 0.6f, 1.5f, 30f);
            Quaternion from = arm.localRotation, to = Quaternion.Euler(0f, 0f, openAngle);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                arm.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / 1.2f));
                yield return null;
            }
            arm.localRotation = to;
        }
    }
}
