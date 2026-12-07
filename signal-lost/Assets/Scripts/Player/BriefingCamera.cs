using System;
using System.Collections.Generic;
using UnityEngine;

namespace SignalLost.Player
{
    /// <summary>
    /// The wide slow-motion view behind an instruction pop-up (<see cref="SignalLost.UI.MechanicBriefing"/>; Adam, 12-06:
    /// a boss combo that ended a phase left the camera glitching badly when the pop-up took the player's drone camera).
    /// A camera of its own, not attached to the player or driven by <see cref="DroneCam"/>: it is placed once when the
    /// pop-up opens, high and back from the player, looking across at what the pop-up is about, and drifts slowly round
    /// on unscaled time. It draws over the player's camera (whatever that is doing: first person, a combo, the drone)
    /// until <see cref="Close"/>. Meanwhile the player's body draws in full (<see cref="PlayerBody.ThirdPerson"/>) and
    /// what is held in front of the eyes is hidden.
    /// </summary>
    public sealed class BriefingCamera : MonoBehaviour
    {
        private const float Distance = 22f, Height = 13f, DriftDegreesPerSecond = 4f;

        private Vector3 centre, offset;
        private Func<Vector3> focus;
        private Transform player;
        private bool ownsThirdPerson;
        private readonly List<Renderer> hidden = new List<Renderer>();

        /// <summary>Opens the view (or re-aims an open one). <paramref name="also"/>: what to look at besides the player.</summary>
        public static BriefingCamera Open(BriefingCamera existing, Transform player, Func<Vector3> also)
        {
            if (player == null) return existing;
            BriefingCamera view = existing;
            if (view == null)
            {
                Camera source = Camera.main;
                var go = new GameObject("Briefing Camera");
                var camera = go.AddComponent<Camera>();
                if (source != null)
                {
                    camera.CopyFrom(source);
                    camera.targetTexture = null;
                }
                camera.depth = (source != null ? source.depth : 0f) + 50f; // over the player's camera, whatever it does
                camera.fieldOfView = 55f;
                camera.farClipPlane = Mathf.Max(camera.farClipPlane, 1500f);
                view = go.AddComponent<BriefingCamera>();
                view.player = player;
                view.TakeThirdPerson();
            }
            view.Aim(also);
            return view;
        }

        /// <summary>Closes the view: the player's own camera shows again, as it was.</summary>
        public void Close()
        {
            if (this != null) Destroy(gameObject);
        }

        private void Aim(Func<Vector3> also)
        {
            focus = also;
            Vector3 eyes = player.position + Vector3.up * 1.2f;
            Vector3 target = also != null ? also() : eyes;
            centre = Vector3.Lerp(eyes, target, 0.4f);
            // From behind the player, looking past them toward what it's about.
            Vector3 back = eyes - target;
            back.y = 0f;
            if (back.sqrMagnitude < 0.01f) back = -player.forward;
            back.Normalize();
            offset = back * Distance + Vector3.up * Height;
            Place();
        }

        private void LateUpdate()
        {
            if (player == null) { Close(); return; }
            offset = Quaternion.AngleAxis(DriftDegreesPerSecond * Time.unscaledDeltaTime, Vector3.up) * offset;
            Place();
        }

        private void Place()
        {
            Vector3 at = centre + offset;
            // Not inside a hill or a wall: pull in in front of anything between the view and the middle.
            Vector3 toward = at - centre;
            if (Physics.SphereCast(centre, 0.5f, toward.normalized, out RaycastHit hit, toward.magnitude, ~0, QueryTriggerInteraction.Ignore))
                at = centre + toward.normalized * Mathf.Max(3f, hit.distance - 0.5f);
            transform.position = at;
            transform.rotation = Quaternion.LookRotation(centre - at);
        }

        // The whole body draws; the tools held at the eyes would float in the air, so they're hidden meanwhile.
        private void TakeThirdPerson()
        {
            if (!PlayerBody.ThirdPerson)
            {
                PlayerBody.ThirdPerson = true;
                ownsThirdPerson = true;
            }
            Camera eyes = player.GetComponentInChildren<Camera>(true);
            if (eyes == null) return;
            foreach (Renderer part in eyes.GetComponentsInChildren<Renderer>(true))
            {
                if (part.forceRenderingOff) continue;
                part.forceRenderingOff = true;
                hidden.Add(part);
            }
        }

        private void OnDestroy()
        {
            if (ownsThirdPerson) PlayerBody.ThirdPerson = false;
            foreach (Renderer part in hidden)
                if (part != null) part.forceRenderingOff = false;
            hidden.Clear();
        }
    }
}
