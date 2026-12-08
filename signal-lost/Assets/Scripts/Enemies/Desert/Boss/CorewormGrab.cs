using System.Collections;
using SignalLost.Effects;
using SignalLost.Player;
using UnityEngine;

namespace SignalLost.Enemies.Desert
{
    /// <summary>
    /// The Sand Worm's grab (Adam, 12-06), in the desert fight and on the Wasteland's Mecha-Worm alike:
    /// <list type="bullet">
    /// <item>It races under the sand to the player, a ring warns, and it bursts up under them, jaws wide, and SNAPS shut
    /// (Blender's Bite clip, <see cref="WormGrabAnimation"/>). A player who got clear just takes the eruption.</item>
    /// <item>Caught: it plunges back under and drags them through the sand. The camera goes to the drone view
    /// (<see cref="DroneCam"/>), always above ground, following the ridge it leaves (the Drag clip loops: chewing, the
    /// throat heaving).</item>
    /// <item>Inside, a quick-time prompt (<see cref="WormGrabHud"/>): mash attack to punch it from the inside, 30 punches
    /// to escape (each one a Flinch). It deals 1% of the player's health a second, never more than 10% in all.</item>
    /// <item>Out: it surfaces and retches them up (the Spit clip) and they're thrown clear; then first person once their
    /// feet are down. Punched out, it reels for a moment with its mouth open (a chance at its core); held the full time
    /// (<see cref="GrabMaxSeconds"/>) it spits them out anyway, sated.</item>
    /// <item>In the knuckles' boss combo it's stun-locked above the sand (<see cref="ComboLocked"/>): it can't dive and
    /// drag a climbing player underground. It can only be climbed while its head is above the sand.</item>
    /// </list>
    /// </summary>
    public sealed partial class Coreworm
    {
        /// <summary>Punches from inside that make it spit the player out.</summary>
        public const int GrabPunchesNeeded = 30;
        /// <summary>The most of the player's health it can take while they're inside.</summary>
        public const float GrabMaxDamageShare = 0.10f;
        /// <summary>Share of the player's health it takes each second while they're inside.</summary>
        public const float GrabDamagePerSecond = 0.01f;
        /// <summary>Seconds it holds on before spitting the player out anyway (by then it has done its 10%).</summary>
        public const float GrabMaxSeconds = 12f;

        /// <summary>True while it has the player.</summary>
        public bool Grabbing { get; private set; }
        /// <summary>Punches landed from inside this grab.</summary>
        public int GrabPunches { get; private set; }
        /// <summary>Share of the player's health taken this grab.</summary>
        public float GrabDamageShare { get; private set; }
        /// <summary>Grabs that caught the player (for tests).</summary>
        public int GrabsLanded { get; private set; }
        /// <summary>Whether the last grab ended with the player punching out.</summary>
        public bool LastGrabEscaped { get; private set; }
        /// <summary>A boss combo has hold of it: it stays above the sand, stunned, until the player lets go.</summary>
        public bool ComboLocked { get; private set; }

        private WormGrabAnimation.Pose grabPose = WormGrabAnimation.Pose.Rest;
        private string grabClip;
        private float grabClipStart;
        private bool grabLoop;
        private float appliedLift, appliedPitch;
        private PlayerLife grabbedLife;
        private CharacterController grabbedBody;
        private FirstPersonController grabbedMove;
        private float lastLockedAt = float.NegativeInfinity;
        private Coroutine lockRoutine;

        /// <summary>Starts the grab now (tests). False if it's not fighting.</summary>
        public bool ForceGrab()
        {
            if (!Fighting || IsDefeated || Grabbing || ComboLocked) return false;
            StopFight();
            fight = StartCoroutine(Inline(GrabThenFight()));
            return true;
        }

        private IEnumerator GrabThenFight()
        {
            yield return GrabAttack();
            yield return Fight();
        }

        /// <summary>Whether the head is up out of the sand (the boss combo can only start then).</summary>
        private bool HeadAboveSand => head != null && head.position.y > GroundY + 1f;

        // ---------- The attack ----------

        private IEnumerator GrabAttack()
        {
            AttackName = "Grab"; MoveName = "Grab";
            yield return GoUnder();
            yield return SwimTo(() => PlayerGround(0.35f), 17f * Fierce, 3f, 2f, true);
            Vector3 spot = PlayerGround(0f);
            GroundMarker marker = Marker(spot, 3.2f);
            yield return Countdown(marker, 0.85f / Mathf.Sqrt(Fierce));
            Destroy(marker.gameObject);

            if (!CanCatch(spot))
            {
                // Missed: just the eruption.
                PlayClip("Bite");
                yield return Rise(spot, 8f, 0.35f, true, eruptDamage * 0.7f);
                mouthTarget = 1f;
                yield return Hold(0.9f, true);
                mouthTarget = 0f;
                yield return DiveInto(spot + Flat(head.forward) * 6f, 0.7f);
                StopClip();
                yield break;
            }

            // Caught.
            BeginSwallow();
            PlayClip("Bite");
            yield return Rise(spot, 6.5f, 0.4f, false);
            float bite = Mathf.Max(0.2f, WormGrabAnimation.Shared.Length("Bite") - 0.4f);
            yield return Hold(bite * 0.6f, false);
            SignalLost.Audio.Sfx.PlayAt("crab_snip", Mouth, 1f, 0.3f, 80f);
            SignalLost.Audio.Sfx.PlayAt("kong_roar", Mouth, 0.7f, 0.6f, 100f);
            CameraShake.Add(0.4f);
            yield return Hold(bite * 0.4f, false);
            yield return DiveInto(spot + Flat(head.forward) * 7f, 0.7f);
            PlayClip("Drag", true);

            // Dragged about under the sand until punched out or sated.
            float held = 0f;
            Vector3 goal = Wander();
            while (Grabbing)
            {
                if (GrabPunches >= GrabPunchesNeeded || held >= GrabMaxSeconds || !StillHeld()) break;
                float dt = Time.deltaTime;
                held += dt;
                TakeGrabDamage(dt);
                if (Flat(goal - head.position).magnitude < 3f) goal = Wander();
                SwimStep(goal, 10f * Mathf.Sqrt(Fierce));
                if (PunchPressed()) Punch();
                yield return null;
            }
            bool escaped = GrabPunches >= GrabPunchesNeeded;
            if (!StillHeld()) { EndSwallow(false); StopClip(); yield break; }

            // Out they come.
            Vector3 up = ClampToArena(head.position);
            PlayClip("Spit");
            yield return Rise(up, 7f, 0.45f, false);
            yield return Hold(WormGrabAnimation.Shared.Length("Spit") * 0.3f, false);
            EndSwallow(true);
            LastGrabEscaped = escaped;
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, Mouth, head.forward, 30, 1f, 9f, 40f);
            SignalLost.Audio.Sfx.PlayAt("kong_roar", Mouth, 1f, escaped ? 0.75f : 0.5f, 120f);
            mouthTarget = 1f;
            glowTarget = escaped ? 1.2f : 0.6f;
            // Punched out, it reels, mouth hanging open on its core; otherwise it's merely done with them.
            if (escaped) MiniBossHud.Message("PUNCHED OUT!", new Color(1f, 0.75f, 0.3f), 2f, "It's reeling: hit the core in its mouth!");
            yield return Hold(escaped ? 2.2f : 0.7f, !escaped);
            StopClip();
            mouthTarget = 0f;
            glowTarget = 0.5f;
            yield return DiveInto(up + Flat(head.forward) * 6f, 0.7f);
        }

        private bool CanCatch(Vector3 spot)
        {
            if (player == null || playerHealth == null || playerHealth.IsDead) return false;
            var life = player.GetComponent<PlayerLife>();
            if (life != null && life.IsRespawning) return false;
            var combo = SignalLost.Melee.BossCombo.Instance;
            if (combo != null && combo.Current != SignalLost.Melee.BossCombo.Step.None) return false; // on another boss
            Vector3 offset = player.position - spot;
            return Flat(offset).magnitude <= 3.4f && Mathf.Abs(player.position.y - GroundY) < 2.5f;
        }

        private bool StillHeld() =>
            Grabbing && grabbedLife != null && !grabbedLife.IsRespawning && playerHealth != null && !playerHealth.IsDead;

        private static bool PunchPressed() =>
            SignalLost.Core.KeyBindings.WasPressed("attack") ||
            (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame);

        /// <summary>One punch from inside (the attack button, or tests).</summary>
        public void Punch()
        {
            if (!Grabbing) return;
            GrabPunches++;
            PlayClip("Flinch");
            flinchUntil = Time.time + WormGrabAnimation.Shared.Length("Flinch");
            Vector3 above = new Vector3(head.position.x, GroundY + 0.2f, head.position.z);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sand, above, Vector3.up, 10, 0.8f, 6f, 35f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, above, Vector3.up, 6, 0.1f, 6f, 50f);
            SignalLost.Audio.Sfx.PlayAt("bolt_impact", above, 0.9f, Random.Range(0.6f, 0.8f), 40f);
            CameraShake.Add(0.08f);
            WormGrabHud.Punched();
        }

        private float flinchUntil;

        private void TakeGrabDamage(float dt)
        {
            if (playerHealth == null || GrabDamageShare >= GrabMaxDamageShare) return;
            float share = Mathf.Min(GrabDamagePerSecond * dt, GrabMaxDamageShare - GrabDamageShare);
            GrabDamageShare += share;
            // Exact, past guards (it's the worm's stomach, not a hit to dodge); god mode still blocks it.
            playerHealth.TakeUnblockableDamage(share * playerHealth.Max, gameObject);
        }

        // A point to drag them to: somewhere else in the arena, 12-22 m off, never back on the same spot.
        private Vector3 Wander()
        {
            Vector3 from = Flat(head.position);
            for (int i = 0; i < 8; i++)
            {
                Vector3 to = ClampToArena(head.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(12f, 22f));
                if (Flat(to - from).magnitude > 8f) return to;
            }
            return ClampToArena(ArenaCentre);
        }

        // One frame of swimming toward a point under the sand, leaving its ridge (the drone follows it).
        private float nextGrabPuff;

        private void SwimStep(Vector3 goal, float speed)
        {
            Vector3 flat = Flat(goal - head.position);
            if (flat.sqrMagnitude > 0.01f)
                heading = Vector3.RotateTowards(Flat(heading).normalized, flat.normalized, 2.5f * Time.deltaTime, 0f);
            if (heading.sqrMagnitude < 0.01f) heading = flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.forward;
            Vector3 p = head.position + heading * speed * Time.deltaTime;
            p.y = Mathf.MoveTowards(head.position.y, UnderY, 12f * Time.deltaTime);
            MoveHead(p);
            if (Time.time >= nextGrabPuff)
            {
                nextGrabPuff = Time.time + 0.06f;
                Ridge(new Vector3(p.x, GroundY, p.z), true);
            }
        }

        // ---------- Holding the player ----------

        private void BeginSwallow()
        {
            grabbedLife = player != null ? player.GetComponent<PlayerLife>() : null;
            grabbedBody = playerBody;
            grabbedMove = player != null ? player.GetComponent<FirstPersonController>() : null;
            Grabbing = true;
            GrabsLanded++;
            GrabPunches = 0;
            GrabDamageShare = 0f;
            LastGrabEscaped = false;
            if (grabbedMove != null) grabbedMove.Hold();
            if (grabbedBody != null) grabbedBody.enabled = false;
            // The drone view, always above the sand, following the ridge it drags them along.
            DroneCam drone = DroneCam.For(player);
            if (drone != null)
                drone.Take(this, new DroneCam.Shot
                {
                    Focus = () => new Vector3(head.position.x, GroundY + 1f, head.position.z),
                    Position = () => new Vector3(head.position.x, GroundY, head.position.z) - Flat(heading).normalized * 13f + Vector3.up * 10f,
                    Follow = 3.5f,
                    Cut = true, // straight to the drone: gliding from the player's eye, already under the sand, showed the inside of the dune
                    Unscaled = false,
                    ShowFigure = false,
                    KeepAboveGround = true,
                    FieldOfView = 60f,
                });
            WormGrabHud.Show(this);
        }

        // Puts the player back in the world: thrown out of the mouth (spat) or just set on the sand above (cut short).
        private void EndSwallow(bool spat)
        {
            if (!Grabbing) return;
            Grabbing = false;
            WormGrabHud.Hide(this);
            if (player != null)
            {
                Vector3 at = spat ? Mouth + head.forward * 1.5f + Vector3.up * 0.5f : new Vector3(head.position.x, GroundY + 0.5f, head.position.z);
                if (at.y < GroundY + 0.3f) at.y = GroundY + 0.3f;
                if (grabbedLife == null || !grabbedLife.IsRespawning) player.position = at;
                if (grabbedBody != null) grabbedBody.enabled = true;
                Vector3 throwDir = Flat(head.forward);
                if (throwDir.sqrMagnitude < 0.01f) throwDir = Vector3.forward;
                if (grabbedMove != null) grabbedMove.Release(spat ? throwDir.normalized * 9f + Vector3.up * 8f : Vector3.up * 2f);
                DroneCam drone = DroneCam.For(player);
                if (drone != null) drone.ReleaseWhenGrounded(this);
            }
            grabbedLife = null;
            grabbedBody = null;
            grabbedMove = null;
        }

        // While held, the player rides inside its head (hidden from the drone view, under the sand).
        private void CarryPlayer()
        {
            if (!Grabbing || player == null) return;
            if (!StillHeld()) { EndSwallow(false); return; }
            player.position = head.position - head.forward * 1.2f;
        }

        // ---------- The Blender clips over the code motion ----------

        private void PlayClip(string clip, bool loop = false)
        {
            grabClip = clip;
            grabLoop = loop;
            grabClipStart = Time.time;
        }

        private void StopClip()
        {
            grabClip = null;
        }

        // Called at the start of LateUpdate, before the body is laid along the head's path.
        private void ApplyGrabPose()
        {
            CarryPlayer();
            UpdateComboLock();
            if (head == null) return;
            WormGrabAnimation.Pose pose = WormGrabAnimation.Pose.Rest;
            if (grabClip != null)
            {
                // A flinch plays over the drag, then the drag carries on.
                if (grabClip == "Flinch" && Time.time >= flinchUntil && Grabbing) PlayClip("Drag", true);
                pose = WormGrabAnimation.Shared.Sample(grabClip, Time.time - grabClipStart, grabLoop);
            }
            grabPose = pose;
            // Lift and pitch as changes from what's already applied, so they never pile up frame on frame.
            head.position += Vector3.up * (pose.Lift - appliedLift);
            appliedLift = pose.Lift;
            Vector3 side = head.right.sqrMagnitude > 0.01f ? head.right : Vector3.right;
            head.rotation = Quaternion.AngleAxis(-(pose.Pitch - appliedPitch), side) * head.rotation;
            appliedPitch = pose.Pitch;
            head.localScale = Vector3.one * Mathf.Lerp(head.localScale.x, pose.Throat, 1f - Mathf.Exp(-20f * Time.deltaTime));
        }

        /// <summary>The extra jaw opening from the grab clip (degrees), for <c>Animate</c>.</summary>
        private float GrabJaw => grabClip != null ? grabPose.Jaw : 0f;

        // ---------- The boss combo's stun lock ----------

        private void UpdateComboLock()
        {
            var combo = SignalLost.Melee.BossCombo.Instance;
            bool held = combo != null && combo.Holding && combo.Target != null && combo.Target.Body == health;
            if (held) lastLockedAt = Time.time;
            bool locked = held || Time.time - lastLockedAt < 1.2f; // a moment more to let the player drop clear
            if (locked && !ComboLocked && Fighting && !IsDefeated)
            {
                ComboLocked = true;
                if (Grabbing) EndSwallow(false);
                StopFight();
                fight = StartCoroutine(Inline(StunLocked()));
            }
        }

        // Up out of the sand where it is, and it stays there, dazed and swaying, until the combo lets it go.
        private IEnumerator StunLocked()
        {
            AttackName = "Stunned"; MoveName = "Stunned";
            StopClip();
            if (!HeadAboveSand) yield return Rise(ClampToArena(head.position), 8f, 0.4f, false);
            Vector3 rest = head.position;
            mouthTarget = 0.3f;
            while (Time.time - lastLockedAt < 1.2f && !IsDefeated)
            {
                head.position = rest + new Vector3(Mathf.Sin(Time.time * 1.7f) * 0.25f, Mathf.Sin(Time.time * 2.3f) * 0.2f, 0f);
                if (Random.value < Time.deltaTime * 3f)
                    ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, head.position + Random.insideUnitSphere, Vector3.up, 6, 0.1f, 4f, 60f);
                MoveHead(head.position, false);
                yield return null;
            }
            ComboLocked = false;
            mouthTarget = 0f;
            yield return DiveInto(ClampToArena(head.position + Flat(head.forward) * 6f), 0.7f);
            yield return Fight();
        }
    }
}
