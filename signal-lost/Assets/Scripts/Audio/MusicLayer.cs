using SignalLost.Core;
using UnityEngine;

namespace SignalLost.Audio
{
    /// <summary>
    /// One looping 2D music track that fades in and out (used by <see cref="SoundDirector"/> for the camp, fight and final
    /// boss music). Fading out pauses the track rather than stopping it, so a short break picks up where it left off; after
    /// a long silence it starts again from the top instead. Follows the Music slider.
    /// </summary>
    public sealed class MusicLayer
    {
        /// <summary>
        /// The highest priority (0): music is never the sound Unity drops when it runs short of voices. At the default
        /// (128) quiet music lost its voice to world sounds, and took turns with the scanner's beeps (12-07).
        /// </summary>
        public const int Priority = 0;

        public AudioSource Source { get; }
        /// <summary>0 to 1: how far faded in.</summary>
        public float Fade { get; private set; }

        private readonly float level, restartAfter;
        private bool started;
        private float silentSince;

        /// <param name="level">Volume at full fade, before the Music slider.</param>
        /// <param name="restartAfter">Seconds of silence after which it starts from the top (infinity: always resume).</param>
        public MusicLayer(Transform parent, string name, string clip, float level, float restartAfter)
        {
            this.level = level;
            this.restartAfter = restartAfter;
            Source = new GameObject(name).AddComponent<AudioSource>();
            Source.transform.SetParent(parent, false);
            Source.loop = true;
            Source.playOnAwake = false;
            Source.spatialBlend = 0f;
            Source.volume = 0f;
            Source.priority = Priority;
            Source.clip = Sfx.Clip(clip);
        }

        /// <summary>Moves towards <paramref name="target"/> (0 to 1), taking fadeIn / fadeOut seconds for a full fade.</summary>
        public void Tick(float target, float fadeIn, float fadeOut)
        {
            if (Source.clip == null || AudioListener.pause) return; // the pause menu holds everything as it is
            float seconds = target > Fade ? fadeIn : fadeOut;
            Fade = Mathf.MoveTowards(Fade, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds));
            Source.volume = Fade * level * GameSettings.MusicVolume;

            if (Fade <= 0f)
            {
                if (Source.isPlaying)
                {
                    Source.Pause();
                    silentSince = Time.unscaledTime;
                }
            }
            else if (!Source.isPlaying)
            {
                if (started && Time.unscaledTime - silentSince < restartAfter) Source.UnPause();
                else
                {
                    Source.Stop();
                    Source.Play();
                    started = true;
                }
            }
        }

        /// <summary>Silences it at once (new scene).</summary>
        public void Cut()
        {
            Fade = 0f;
            Source.volume = 0f;
            if (Source.isPlaying) Source.Pause();
            silentSince = Time.unscaledTime;
        }
    }
}
