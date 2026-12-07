using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SignalLost.Player
{
    /// <summary>
    /// Third person while the <see cref="PropellerHat"/> flies (Lawson, 12-06). The view eases back behind and above
    /// the player, so you see the body dangling from the hat; it eases back into the eyes on landing.
    /// <list type="bullet">
    /// <item>The camera only moves while it draws. Its transform stays in the eyes the rest of the frame, so aiming,
    /// the interaction ray and the hat's steering all still work from the eyes.</item>
    /// <item>It pulls in in front of walls (a sphere cast from the eyes).</item>
    /// <item>While it is out, <see cref="PlayerBody.ThirdPerson"/> is on (the whole body draws), and everything
    /// held in front of the camera (the laser and the scanner) is hidden; the arms go back to the body's own clips.
    /// Except (12-06) the tool the body is holding in its own hand (<see cref="PlayerBody.ThirdPersonTool"/>): that
    /// stays drawn, and is held still in the body's hand while the camera is pulled back to draw.</item>
    /// </list>
    /// Added by <see cref="FirstPersonController"/> at start-up. Numbers are provisional.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HatCamera : MonoBehaviour
    {
        [Tooltip("How far behind the eyes the camera sits in flight (metres).")]
        [SerializeField, Min(0.5f)] private float distance = 3.6f;
        [Tooltip("How far above the eyes the camera sits in flight (metres, in the view's own up).")]
        [SerializeField] private float height = 0.5f;
        [Tooltip("Seconds to ease out to third person, and back.")]
        [SerializeField, Min(0.01f)] private float easeTime = 0.45f;
        [Tooltip("Room kept between the camera and a wall (metres).")]
        [SerializeField, Min(0.01f)] private float wallMargin = 0.25f;

        private FirstPersonController runner;
        private PlayerBody body;
        private Camera view;
        private Transform keptTool;
        private Vector3 keptPosition;
        private Quaternion keptRotation;
        private float blend;            // 0 = in the eyes, 1 = all the way out
        private float reach;            // how far out the camera may go this frame (walls pull it in)
        private bool ownsThirdPerson, moved;
        private Vector3 eyePosition;
        private readonly List<Renderer> held = new List<Renderer>();
        private readonly List<Renderer> hidden = new List<Renderer>();

        /// <summary>0 in first person, 1 in full third person.</summary>
        public float Blend => blend;
        /// <summary>Where the camera draws from this frame (the eyes in first person).</summary>
        public Vector3 DrawPosition { get; private set; }

        private void Awake()
        {
            runner = GetComponent<FirstPersonController>();
            body = GetComponent<PlayerBody>();
            view = GetComponentInChildren<Camera>(true);
            reach = distance;
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += BeforeDraw;

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeDraw;
            RenderPipelineManager.endCameraRendering -= AfterDraw;
            blend = 0f;
            ShowHeld(false);
            ReleaseThirdPerson();
        }

        private void LateUpdate()
        {
            PropellerHat hat = runner != null ? runner.Hat : null;
            if (body == null) body = GetComponent<PlayerBody>(); // added by the controller at start-up
            bool active = runner != null && runner.enabled && runner.isActiveAndEnabled &&
                          TryGetComponent(out CharacterController capsule) && capsule.enabled;
            bool flying = active && hat != null && hat.Airborne;
            // Cars, the voyage and cutscenes take the camera over: snap back at once rather than ease.
            blend = !active ? 0f : Mathf.MoveTowards(blend, flying ? 1f : 0f, Time.deltaTime / easeTime);

            bool outside = blend > 0.3f;
            if (outside) { PlayerBody.ThirdPerson = true; ownsThirdPerson = true; }
            else ReleaseThirdPerson();
            ShowHeld(outside);

            DrawPosition = view != null ? Offset(view.transform) : transform.position;
        }

        private void ReleaseThirdPerson()
        {
            if (!ownsThirdPerson) return;
            PlayerBody.ThirdPerson = false;
            ownsThirdPerson = false;
        }

        // Where the camera draws from: back along the view, pulled in in front of walls.
        private Vector3 Offset(Transform eyes)
        {
            if (blend <= 0f) { reach = distance; return eyes.position; }
            float eased = blend * blend * (3f - 2f * blend);
            Vector3 back = eyes.rotation * new Vector3(0f, height, -distance);
            float length = back.magnitude;
            Vector3 direction = back / length;
            float free = length;
            // The sphere starts inside the player's own capsule, which a cast ignores.
            if (Physics.SphereCast(eyes.position, wallMargin, direction, out RaycastHit hit, length, ~0, QueryTriggerInteraction.Ignore))
                free = Mathf.Max(0f, hit.distance);
            // Snap in at a wall, ease back out once it's clear.
            reach = free < reach ? free : Mathf.MoveTowards(reach, free, length * 2f * Time.deltaTime);
            return eyes.position + direction * (Mathf.Min(reach, length) * eased);
        }

        // Hide or show everything held in front of the camera (the laser, the scanner), all but the tool the body holds.
        // forceRenderingOff is a separate switch from enabled, so it doesn't fight code that shows or hides those parts.
        private void ShowHeld(bool hide)
        {
            if (hide && view != null)
            {
                Transform keep = body != null ? body.ThirdPersonTool : null;
                view.GetComponentsInChildren(true, held);
                foreach (Renderer part in held)
                {
                    if (keep != null && part.transform.IsChildOf(keep))
                    {
                        if (hidden.Remove(part)) part.forceRenderingOff = false;
                        continue;
                    }
                    if (part.forceRenderingOff) continue;
                    part.forceRenderingOff = true;
                    hidden.Add(part);
                }
                return;
            }
            if (hidden.Count == 0) return;
            foreach (Renderer part in hidden)
                if (part != null) part.forceRenderingOff = false;
            hidden.Clear();
        }

        private void BeforeDraw(ScriptableRenderContext context, Camera camera)
        {
            if (camera != view || blend <= 0f || moved) return;
            eyePosition = view.transform.position;
            // The tool in the body's hand hangs under the camera: keep it where the hand has it while the camera moves.
            keptTool = body != null ? body.ThirdPersonTool : null;
            if (keptTool != null && !keptTool.IsChildOf(view.transform)) keptTool = null;
            if (keptTool != null) { keptPosition = keptTool.position; keptRotation = keptTool.rotation; }
            view.transform.position = DrawPosition;
            if (keptTool != null) keptTool.SetPositionAndRotation(keptPosition, keptRotation);
            moved = true;
            RenderPipelineManager.endCameraRendering += AfterDraw;
        }

        private void AfterDraw(ScriptableRenderContext context, Camera camera)
        {
            if (camera != view) return;
            RenderPipelineManager.endCameraRendering -= AfterDraw;
            if (!moved) return;
            view.transform.position = eyePosition;
            if (keptTool != null) keptTool.SetPositionAndRotation(keptPosition, keptRotation);
            keptTool = null;
            moved = false;
        }
    }
}
