using System.Collections.Generic;
using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// The Sand Worm grab's Blender-made motion (tools/blender/worm_grab.py, Resources/SignalLostAnimations/WormGrab.fbx):
    /// clips keyed on a small control rig (Lift, Rear, Lunge, Jaw, Throat). A hidden copy of the rig is posed at a clip's
    /// time and each bone's change from its rest pose is read as a size (metres, degrees, scale), so the FBX's axis
    /// conversion can't flip anything. <see cref="Coreworm"/> lays the result over its own procedural head and jaws.
    /// </summary>
    public sealed class WormGrabAnimation
    {
        public struct Pose
        {
            /// <summary>Metres the head rears up.</summary>
            public float Lift;
            /// <summary>Degrees it tips back (positive) or snaps forward (negative).</summary>
            public float Pitch;
            /// <summary>Degrees the jaws open on top of the worm's own mouth.</summary>
            public float Jaw;
            /// <summary>The gulp's swelling of the head (1 = none).</summary>
            public float Throat;

            public static readonly Pose Rest = new Pose { Throat = 1f };
        }

        private const string Path = "SignalLostAnimations/WormGrab";
        private static WormGrabAnimation shared;

        private readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        private GameObject rig;
        private Transform lift, rear, lunge, jaw, throat;
        private Vector3 liftRest, throatRest;
        private Quaternion rearRest, lungeRest, jawRest;

        /// <summary>True if the clips loaded (the worm falls back to plain code motion if not).</summary>
        public bool Loaded => rig != null && clips.Count > 0;
        public IEnumerable<string> ClipNames => clips.Keys;

        /// <summary>The shared player (built on first use).</summary>
        public static WormGrabAnimation Shared
        {
            get
            {
                if (shared == null || shared.rig == null) shared = new WormGrabAnimation();
                return shared;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => shared = null;

        private WormGrabAnimation()
        {
            var model = Resources.Load<GameObject>(Path);
            if (model == null) return;
            foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>(Path))
            {
                if (clip == null || clip.name.StartsWith("__preview")) continue;
                // Takes come in as "WormGrab_Bite" or "WormGrabRig|WormGrab_Bite": keep the last word.
                string name = clip.name;
                int cut = Mathf.Max(name.LastIndexOf('_'), name.LastIndexOf('|'));
                clips[cut >= 0 ? name.Substring(cut + 1) : name] = clip;
            }
            rig = Object.Instantiate(model);
            rig.name = "Worm Grab Rig (hidden)";
            rig.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            foreach (Renderer r in rig.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            Object.DontDestroyOnLoad(rig);
            lift = Find("Lift");
            rear = Find("Rear");
            lunge = Find("Lunge");
            jaw = Find("Jaw");
            throat = Find("Throat");
            if (lift != null) liftRest = lift.localPosition;
            if (rear != null) rearRest = rear.localRotation;
            if (lunge != null) lungeRest = lunge.localRotation;
            if (jaw != null) jawRest = jaw.localRotation;
            if (throat != null) throatRest = throat.localScale;
        }

        private Transform Find(string bone)
        {
            foreach (Transform t in rig.GetComponentsInChildren<Transform>(true))
                if (t.name == bone) return t;
            return null;
        }

        /// <summary>Length of a clip in seconds (0 if missing).</summary>
        public float Length(string clip) => clips.TryGetValue(clip, out AnimationClip c) ? c.length : 0f;

        /// <summary>The pose at <paramref name="time"/> seconds into <paramref name="clip"/> (looped if asked).</summary>
        public Pose Sample(string clip, float time, bool loop = false)
        {
            if (!Loaded || !clips.TryGetValue(clip, out AnimationClip c)) return Pose.Rest;
            float t = loop && c.length > 0f ? Mathf.Repeat(time, c.length) : Mathf.Clamp(time, 0f, c.length);
            c.SampleAnimation(rig, t);
            var pose = new Pose
            {
                Lift = lift != null ? (lift.localPosition - liftRest).magnitude : 0f,
                Pitch = (rear != null ? Quaternion.Angle(rearRest, rear.localRotation) : 0f) - (lunge != null ? Quaternion.Angle(lungeRest, lunge.localRotation) : 0f),
                Jaw = jaw != null ? Quaternion.Angle(jawRest, jaw.localRotation) : 0f,
                Throat = 1f,
            };
            if (throat != null)
            {
                Vector3 s = throat.localScale;
                float rest = Mathf.Max(0.0001f, Mathf.Max(throatRest.x, Mathf.Max(throatRest.y, throatRest.z)));
                pose.Throat = Mathf.Max(s.x, Mathf.Max(s.y, s.z)) / rest;
            }
            return pose;
        }
    }
}
