using System.Collections.Generic;
using System.Text;
using SignalLost.Combat;
using SignalLost.Effects;
using SignalLost.Inventory;
using SignalLost.Player;
using SignalLost.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SignalLost.UI
{
    /// <summary>
    /// The in-game HUD for every scene (meeting notes 10-22). A Signal Lost status bar runs along the bottom, Doom
    /// style: health, the flask and how drunk you are, the mechanic's reacting face, what is in your hands (bolt
    /// cooldown, combo) and your sorted scrap. Around the crosshair: hit marker, charge meter, the target's health and
    /// the E prompt. Full-screen layers handle the hurt flash and the death/blackout fade.
    /// It finds the player's components (<see cref="PlayerLife"/>, <see cref="PlayerGear"/>, <see cref="PlayerFlask"/>,
    /// <see cref="PlayerInteractor"/>) by itself, so it needs no wiring. Created by <see cref="GameSystems"/>.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        private const float BarHeight = 132f;
        /// <summary>Height the status bar takes at the bottom of the screen; other UI sits above it.</summary>
        public const float BottomReserved = BarHeight + 24f;

        private static GameHud instance;

        private PlayerLife life;
        private PlayerGear gear;
        private PlayerFlask flask;
        private PlayerInteractor interactor;
        private PropellerHat hat;
        private Health health;
        private float trail = 1f, hurtFlash, nextFind, shownHealth = -1f, lowHealthLevel;
        private Image lowHealthImage;
        private TextMeshProUGUI lowHealthText;
        private LowHealthPostFx lowHealthFx;

        /// <summary>At or below this much health the screen edges pulse red with a heartbeat: time to drink.</summary>
        public const float LowHealth = 30f;

        private CanvasGroup barGroup, centreGroup, trophyGroup;
        private TextMeshProUGUI trophyName, trophyFrom, trophyLine;
        private string trophyShown;
        private TextMeshProUGUI healthValue, flaskTitle, flaskInfo, handTitle, handInfo, prompt, targetName, chargeText, centreMessage, centreSub;
        private Image healthFill, healthTrail, chargeFill, cooldownFill, targetFill, crosshairH, crosshairV, hurtImage, fade;
        private RectTransform crosshair, chargeGroup, targetGroup;
        private readonly List<Image> drunkPips = new List<Image>();
        private readonly List<Image> comboPips = new List<Image>();
        private readonly List<Image> drunkFills = new List<Image>();
        private readonly List<Image> comboFills = new List<Image>();
        private static readonly Color PipTrack = new Color(1f, 1f, 1f, 0.12f);
        private readonly TextMeshProUGUI[] scrapCounts = new TextMeshProUGUI[4];
        private TextMeshProUGUI scrapToast;
        private readonly Dictionary<ScrapType, int> recentScrap = new Dictionary<ScrapType, int>();
        private float toastUntil;
        private PlayerInventory boundInventory;
        private MechanicPortrait portrait;
        private string respawnMessage;
        private float fadeTarget;
        private Canvas fadeCanvas;
        private HudCompass compass;

        /// <summary>The heading strip at the top of the screen.</summary>
        public HudCompass Compass => compass;

        // 12-06 optimisation pass: the labels are rebuilt only when what they show changes. Building every string every
        // frame (with the key hints) was nearly all of the game's garbage, ~550 KB a frame, and the collections stuttered.
        private readonly Dictionary<TextMeshProUGUI, long> shownKeys = new Dictionary<TextMeshProUGUI, long>();

        /// <summary>True (and remembers <paramref name="key"/>) when <paramref name="label"/> last showed something else.</summary>
        private bool Stale(TextMeshProUGUI label, long key)
        {
            if (shownKeys.TryGetValue(label, out long old) && old == key) return false;
            shownKeys[label] = key;
            return true;
        }

        private static long Key(int a, int b = 0, int c = 0, int d = 0) => (((long)a * 7919L + b) * 7919L + c) * 7919L + d;

        /// <summary>The existing instance, or null. Use this in OnDisable/OnDestroy so nothing is created during unload.</summary>
        public static GameHud Current => instance;

        public static GameHud Instance
        {
            get
            {
                if (instance == null && Application.isPlaying)
                    instance = UiTheme.CreateCanvas("Game HUD", 30).gameObject.AddComponent<GameHud>();
                return instance;
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            Build();
        }

        private void OnDestroy()
        {
            Unbind();
            if (fadeCanvas != null) Destroy(fadeCanvas.gameObject);
            if (instance == this) instance = null;
        }

        // ---------- Binding to the player ----------

        private void Bind()
        {
            if (life != null || Time.unscaledTime < nextFind) return;
            nextFind = Time.unscaledTime + 0.5f;
            life = FindAnyObjectByType<PlayerLife>();
            if (life == null) return;
            gear = life.GetComponent<PlayerGear>();
            flask = life.GetComponent<PlayerFlask>();
            interactor = life.GetComponent<PlayerInteractor>();
            hat = life.GetComponent<PropellerHat>();
            health = life.Health;
            health.Damaged += OnHurt;
            life.RespawnStarted += OnRespawnStarted;
            life.Respawned += OnRespawned;
            boundInventory = gear != null ? gear.Inventory : null;
            if (boundInventory != null) boundInventory.ScrapChanged += OnScrapChanged;
        }

        private void Unbind()
        {
            if (health != null) health.Damaged -= OnHurt;
            if (life != null) { life.RespawnStarted -= OnRespawnStarted; life.Respawned -= OnRespawned; }
            if (boundInventory != null) boundInventory.ScrapChanged -= OnScrapChanged;
        }

        private void OnHurt(Health _, float amount, GameObject source)
        {
            hurtFlash = 1f;
            portrait.Hurt();
        }

        private void OnRespawnStarted(string message)
        {
            respawnMessage = message;
            fadeTarget = 1f;
        }

        private void OnRespawned()
        {
            fadeTarget = 0f;
            respawnMessage = null;
        }

        private void OnScrapChanged(ScrapType type, int change, int total)
        {
            if (change <= 0) return;
            if (Time.unscaledTime > toastUntil) recentScrap.Clear();
            recentScrap.TryGetValue(type, out int sum);
            recentScrap[type] = sum + change;
            var text = new StringBuilder();
            foreach (ScrapType kind in ScrapInfo.All)
                if (recentScrap.TryGetValue(kind, out int count))
                    text.Append($"<color={UiTheme.Hex(ScrapInfo.Color(kind))}>+{count}</color> {ScrapInfo.Inline(kind)}   ");
            scrapToast.text = text.ToString();
            toastUntil = Time.unscaledTime + 2.2f;
        }

        // ---------- Every frame ----------

        private void Update()
        {
            Bind();
            bool hasPlayer = life != null;
            bool fullScreenMenu = UiMenus.FullScreenOpen;
            barGroup.alpha = Mathf.MoveTowards(barGroup.alpha, hasPlayer && !fullScreenMenu ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            compass.SetAlpha(Camera.main != null ? barGroup.alpha : 0f);
            // The hat's and the car's panels sit outside the status bar: they fade with it (gone in the pause menu).
            hatFade.alpha = carFade.alpha = barGroup.alpha;
            centreGroup.alpha = hasPlayer && !UiMenus.AnyOpen && Cursor.lockState == CursorLockMode.Locked ? 1f : 0f;
            hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, Time.unscaledDeltaTime / 0.35f);
            hurtImage.color = new Color(0.75f, 0f, 0f, 0.32f * hurtFlash);
            UpdateLowHealth(hasPlayer);
            fade.color = new Color(0f, 0f, 0f, Mathf.MoveTowards(fade.color.a, fadeTarget, Time.unscaledDeltaTime / 0.45f));
            centreMessage.text = respawnMessage ?? "";
            centreSub.text = respawnMessage != null ? "Coming round..." : "";
            if (!hasPlayer) return;

            UpdateHealth();
            UpdateFlask();
            UpdateHands();
            UpdateScrap();
            UpdateCrosshair();
            UpdateHat();
            UpdateCar();
            portrait.Set(health.Normalized, flask != null ? flask.Drunkenness : 0f, life.IsDead || life.IsRespawning);
        }

        private void UpdateHealth()
        {
            float now = health.Normalized;
            if (shownHealth < 0f) trail = now;
            shownHealth = now;
            trail = now > trail ? now : Mathf.MoveTowards(trail, now, Time.unscaledDeltaTime * 0.6f);
            healthFill.rectTransform.anchorMax = new Vector2(now, 1f);
            healthTrail.rectTransform.anchorMax = new Vector2(trail, 1f);
            bool low = now < 0.25f;
            healthFill.color = low ? Color.Lerp(UiTheme.Warning, new Color(1f, 0.6f, 0.5f), Mathf.PingPong(Time.unscaledTime * 3f, 1f)) : UiTheme.Good;
            int current = Mathf.CeilToInt(health.Current), max = Mathf.CeilToInt(health.Max);
            if (Stale(healthValue, Key(current, max)))
                healthValue.text = $"{current}<size=55%><color={UiTheme.Hex(UiTheme.Muted)}> / {max}</color></size>";
        }

        private void UpdateFlask()
        {
            bool owned = gear != null && gear.Has(PlayerItem.Flask) && flask != null;
            if (Stale(flaskTitle, Key(owned ? 1 : 0, KeyBindings.Version)))
                flaskTitle.text = owned ? $"SCOTCH  <size=80%>{KeyBindings.Hint("drink")}</size>" : "SCOTCH";
            if (!owned)
            {
                if (Stale(flaskInfo, Key(-1))) flaskInfo.text = $"<color={UiTheme.Hex(UiTheme.Muted)}>No flask</color>";
                foreach (Image pip in drunkPips) pip.color = new Color(1f, 1f, 1f, 0.08f);
                foreach (Image fill in drunkFills) SetFill(fill, 0f, false);
                return;
            }
            // 12-07: while Mystery Snacks are in the pockets the drink key eats one first (PlayerFlask.TrySnack).
            SignalLost.Inventory.Upgrade snack = flask.Snacks > 0 ? SignalLost.Inventory.UpgradeCatalog.Find(PlayerFlask.SnackId) : null;
            if (Stale(flaskInfo, Key(flask.DrunkStacks, flask.BlackoutAfterStacks, Mathf.RoundToInt(flask.NextSipHeal * 10f), flask.Snacks)))
                flaskInfo.text = snack != null ? $"<color={UiTheme.Hex(UiTheme.Good)}>Snack next +{snack.Heal:0} HP</color>  ({flask.Snacks} left)" :
                flask.DrunkStacks == 0 ? $"Sober  <color={UiTheme.Hex(UiTheme.Good)}>next sip +{flask.NextSipHeal:0} HP</color>" :
                $"Drunk {flask.DrunkStacks}/{flask.BlackoutAfterStacks}  next sip +{flask.NextSipHeal:0.#} HP";
            // Lit pips are drinks in you; the last one drains right to left as it wears off (a visual timer for the next
            // sip, the same style as the combo pips), then the one before it, and so on.
            bool danger = flask.DrunkStacks >= flask.BlackoutAfterStacks;
            Color drunkColor = danger ? UiTheme.Warning : new Color(1f, 0.72f, 0.3f);
            for (int i = 0; i < drunkPips.Count; i++)
            {
                drunkPips[i].color = i < flask.BlackoutAfterStacks ? PipTrack : new Color(1f, 1f, 1f, 0.04f);
                float fill = i < flask.DrunkStacks - 1 ? 1f : i == flask.DrunkStacks - 1 ? flask.StackWearing : 0f;
                drunkFills[i].color = drunkColor;
                SetFill(drunkFills[i], fill, false);
            }
        }

        private void UpdateHands()
        {
            MiningLaser laser = gear != null ? gear.Laser : null;
            PlayerGear.Held held = gear != null ? gear.InHand : PlayerGear.Held.Nothing;
            bool hasLaser = gear != null && gear.Has(PlayerItem.MiningLaser), hasScanner = gear != null && gear.Has(PlayerItem.Scanner);
            bool fists = gear != null && gear.CanUseFists;
            int tier = held == PlayerGear.Held.Fists && gear.Fists != null ? gear.Fists.KnuckleTier : 0;
            if (Stale(handTitle, Key((int)held, (hasLaser ? 1 : 0) + (hasScanner ? 2 : 0) + (fists ? 4 : 0) + tier * 8, KeyBindings.Version)))
            {
                string title = held == PlayerGear.Held.Laser ? "MINING LASER" : held == PlayerGear.Held.Scanner ? "SCANNER" :
                    held == PlayerGear.Held.Fists ? (tier > 0 ? "GAUSS KNUCKLES " + SignalLost.Melee.MeleeLoadout.Numeral(tier) : "FISTS") : "EMPTY HANDS";
                if (hasLaser)
                {
                    // Keys for the other items (12-06: 1 laser, 2 scanner, 3 fists, wheel cycles).
                    string keys = held == PlayerGear.Held.Laser ? "" : KeyBindings.Hint("laser") + " laser";
                    if (held != PlayerGear.Held.Scanner && hasScanner) keys += (keys.Length > 0 ? "  " : "") + KeyBindings.Hint("swap") + " scanner";
                    if (fists && held != PlayerGear.Held.Fists) keys += (keys.Length > 0 ? "  " : "") + KeyBindings.Hint("fists") + " fists";
                    if (keys.Length > 0) title += $"  <size=80%><color=#A9B4CC>{keys}</color></size>";
                }
                else if (hasScanner && held != PlayerGear.Held.Scanner)
                    title += $"  <size=80%><color=#A9B4CC>{KeyBindings.Hint("swap")} scanner</color></size>";
                handTitle.text = title;
            }

            // The fists (12-06, Christian: the same section as the laser and scanner, not a panel of their own): the combo
            // in the pips, the right-click pull's recharge (or the smash's, before the pull) in the bar.
            if (held == PlayerGear.Held.Fists && gear.Fists != null)
            {
                UpdateFists(gear.Fists);
                return;
            }

            if (laser == null || !gear.Has(PlayerItem.MiningLaser))
            {
                bool scanner = gear != null && gear.Has(PlayerItem.Scanner);
                if (Stale(handInfo, Key(-1, scanner ? 1 : 0))) handInfo.text = scanner ? "Faster beeps: getting closer" : "Find your gear in the wreck";
                cooldownFill.rectTransform.anchorMax = new Vector2(0f, 1f);
                foreach (Image pip in comboPips) pip.color = new Color(1f, 1f, 1f, 0.08f);
                foreach (Image fill in comboFills) SetFill(fill, 0f, false);
                return;
            }
            float cooldown = laser.CurrentCooldownLength > 0f ? 1f - laser.ShotCooldownRemaining / laser.CurrentCooldownLength : 1f;
            cooldownFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(cooldown), 1f);
            cooldownFill.color = laser.IsCoolingDown ? new Color(0.45f, 0.55f, 0.7f) : new Color(0.4f, 0.9f, 1f);
            long info = laser.IsCoolingDown ? Key(1, Mathf.RoundToInt(laser.ShotCooldownRemaining * 10f)) :
                laser.ComboCooldownRemaining > 0f ? Key(2, Mathf.RoundToInt(laser.ComboCooldownRemaining * 10f)) : Key(3);
            if (Stale(handInfo, info))
                handInfo.text = laser.IsCoolingDown ? $"Bolt cooling  {laser.ShotCooldownRemaining:0.0}s" :
                laser.ComboCooldownRemaining > 0f ? $"Bolt ready   Combo recharging {laser.ComboCooldownRemaining:0.0}s" : "Bolt ready   Combo ready";
            // Pips count the combo; after the stunning third hit all three drain right to left as its recharge timer.
            bool recharging = laser.ComboCooldownRemaining > 0f;
            float left = recharging && laser.ComboCooldown > 0f ? laser.ComboCooldownRemaining / laser.ComboCooldown : 0f;
            for (int i = 0; i < comboPips.Count; i++)
            {
                comboPips[i].color = recharging ? PipTrack : new Color(1f, 1f, 1f, 0.3f);
                comboFills[i].color = recharging ? new Color(1f, 0.55f, 0.25f) : UiTheme.Accent;
                SetFill(comboFills[i], recharging ? Mathf.Clamp01(left * comboPips.Count - i) : i < laser.ComboStep ? 1f : 0f, false);
            }
        }

        private void UpdateFists(SignalLost.Melee.PlayerFists fists)
        {
            int tier = fists.KnuckleTier;
            bool pull = tier >= 2;
            float left = pull ? fists.PullCooldownRemaining : fists.SmashCooldownRemaining;
            float total = pull ? fists.PullCooldown : fists.SmashCooldown;
            cooldownFill.rectTransform.anchorMax = new Vector2(total > 0f ? Mathf.Clamp01(1f - left / total) : 1f, 1f);
            cooldownFill.color = left > 0f ? new Color(0.45f, 0.55f, 0.7f) : new Color(0.4f, 0.9f, 1f);
            long info = Key(10 + tier, Mathf.CeilToInt(fists.PullCooldownRemaining * 10f), Mathf.CeilToInt(fists.SmashCooldownRemaining * 10f), KeyBindings.Version);
            if (Stale(handInfo, info))
                handInfo.text = (tier == 0 ? "Punch combo" : tier == 1 ? "Punch to lunge" :
                    fists.PullCooldownRemaining > 0f ? $"Pull {fists.PullCooldownRemaining:0.0}s" : $"{KeyBindings.Hint("charge")} pull") +
                    "   " + SignalLost.Melee.RageHud.SmashText(fists);
            int step = fists.ComboStep;
            for (int i = 0; i < comboPips.Count; i++)
            {
                comboPips[i].color = new Color(1f, 1f, 1f, 0.3f);
                comboFills[i].color = UiTheme.Accent;
                SetFill(comboFills[i], i < step ? 1f : 0f, false);
            }
        }

        // The propeller hat (docs/propeller-hat.md): a small panel above the left end of the status bar, shown once the hat
        // is owned. A spinning propeller icon, a bar (flight left, then the recharge filling up) and a status line.
        private RectTransform hatGroup, hatIcon;
        private Image hatIconImage;
        private Sprite[] hatIconFrames;
        private int hatIconFrame;
        private Image hatFill;
        private TextMeshProUGUI hatTitle, hatInfo;

        private void UpdateHat()
        {
            if (hat == null) hat = life.GetComponent<PropellerHat>(); // added by the controller, maybe after the first bind
            bool owned = hat != null && hat.Owned;
            if (hatGroup.gameObject.activeSelf != owned) hatGroup.gameObject.SetActive(owned);
            if (!owned) return;
            PropellerHat.Phase phase = hat.State;
            if (Stale(hatTitle, Key(KeyBindings.Version)))
                hatTitle.text = $"PROPELLER HAT  <size=80%>{KeyBindings.Hint("propeller_hat")}</size>";
            float fill;
            Color color;
            long key;
            string text = null;
            switch (phase)
            {
                case PropellerHat.Phase.Flying:
                    fill = hat.FlightLeft / Mathf.Max(0.01f, hat.FlightSeconds);
                    color = fill < 0.25f ? new Color(1f, 0.55f, 0.25f) : new Color(0.4f, 0.9f, 1f);
                    key = Key(1, Mathf.CeilToInt(hat.FlightLeft * 10f), KeyBindings.Version);
                    if (Stale(hatInfo, key))
                        text = $"Flying  {hat.FlightLeft:0.0}s   <color=#A9B4CC>{KeyBindings.Display("jump")} up  {KeyBindings.Display("crouch")} down</color>";
                    break;
                case PropellerHat.Phase.Gliding:
                    fill = 0f;
                    color = new Color(1f, 0.55f, 0.25f);
                    if (Stale(hatInfo, Key(2))) text = "Out of puff: gliding down";
                    break;
                case PropellerHat.Phase.Cooldown:
                    fill = 1f - hat.CooldownLeft / Mathf.Max(0.01f, hat.CooldownSeconds);
                    color = new Color(0.45f, 0.55f, 0.7f);
                    if (Stale(hatInfo, Key(3, Mathf.CeilToInt(hat.CooldownLeft * 10f)))) text = $"Recharging  {hat.CooldownLeft:0.0}s";
                    break;
                default:
                    bool grounded = PropellerHat.Grounded;
                    fill = grounded ? 0f : 1f;
                    color = grounded ? new Color(0.6f, 0.6f, 0.65f) : UiTheme.Good;
                    if (Stale(hatInfo, Key(grounded ? 5 : 4))) text = grounded ? PropellerHat.GroundedReason : "Ready to fly";
                    break;
            }
            if (text != null) hatInfo.text = text;
            hatFill.color = color;
            hatFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
            // The frames are a quarter of a half turn apart (the two blades look alike every 180 degrees).
            if (hatIconFrames.Length > 0)
            {
                int frame = (int)(Mathf.Repeat(hat.PropellerAngle, 180f) / (180f / hatIconFrames.Length)) % hatIconFrames.Length;
                if (frame != hatIconFrame)
                {
                    hatIconFrame = frame;
                    hatIconImage.sprite = hatIconFrames[frame];
                }
            }
        }

        // The Drunk Driving car (docs/mudlands.md; Christian 12-06: the car's HUD looks like the hat's): the same panel,
        // shown once the Learner's Permit is in the pockets, stacked above the hat's. Its icon is a pixel-art drawing of
        // the island's car (CarIcon); the bar is the chug, then the bottle left while driving, then the recharge.
        private RectTransform carGroup, carIcon;
        private Image carIconImage, carFill;
        private TextMeshProUGUI carTitle, carInfo;
        private CanvasGroup hatFade, carFade;
        private bool carIconMade;
        private SignalLost.Mudlands.CarModel.Style carIconStyle;

        private void UpdateCar()
        {
            SignalLost.Mudlands.DrunkDriving driving = SignalLost.Mudlands.DrunkDriving.Instance;
            bool shown = driving != null && driving.isActiveAndEnabled && (driving.Unlocked || driving.InCar || driving.Free);
            if (carGroup.gameObject.activeSelf != shown) carGroup.gameObject.SetActive(shown);
            if (!shown) return;
            float y = BottomReserved - 4f + (hatGroup.gameObject.activeSelf ? 92f : 0f);
            if (!Mathf.Approximately(carGroup.anchoredPosition.y, y)) carGroup.anchoredPosition = new Vector2(-760f, y);

            SignalLost.Mudlands.CarModel.Style style = SignalLost.Mudlands.CarModel.Current;
            if (!carIconMade || style != carIconStyle)
            {
                carIconMade = true;
                carIconStyle = style;
                carIconImage.sprite = SignalLost.Mudlands.CarIcon.For(style);
                carIconImage.enabled = carIconImage.sprite != null;
            }
            if (Stale(carTitle, Key(KeyBindings.Version)))
                carTitle.text = $"CAR  <size=80%>hold {KeyBindings.Hint("drink")}</size>";

            float fill;
            Color color;
            string text = null;
            Vector2 iconAt = new Vector2(42f, 0f);
            switch (driving.Current)
            {
                case SignalLost.Mudlands.DrunkDriving.State.Chugging:
                    fill = driving.ChugProgress;
                    color = new Color(0.9f, 0.6f, 0.2f);
                    if (Stale(carInfo, Key(1))) text = "Chugging: here it comes";
                    iconAt.x += Mathf.Sin(Time.unscaledTime * 40f) * 1.5f;
                    break;
                case SignalLost.Mudlands.DrunkDriving.State.Driving when driving.Car != null:
                    SignalLost.Mudlands.DrunkCar car = driving.Car;
                    fill = car.EndlessBottle ? 1f : car.Bottle01;
                    color = fill < 0.25f ? new Color(1f, 0.55f, 0.25f) : new Color(0.4f, 0.9f, 1f);
                    float seconds = car.Bottle01 * driving.RideSeconds;
                    if (car.EndlessBottle) { if (Stale(carInfo, Key(2))) text = "Driving  bottomless flask"; }
                    else if (Stale(carInfo, Key(3, Mathf.CeilToInt(seconds * 10f)))) text = $"Driving  {seconds:0.0}s";
                    iconAt.y += Mathf.Abs(Mathf.Sin(Time.unscaledTime * 9f)) * 2.5f;
                    break;
                case SignalLost.Mudlands.DrunkDriving.State.Tumbling:
                case SignalLost.Mudlands.DrunkDriving.State.Driving:
                    fill = 0f;
                    color = new Color(1f, 0.55f, 0.25f);
                    if (Stale(carInfo, Key(4))) text = "Thrown clear!";
                    break;
                default:
                    float cooling = driving.Free ? 0f : driving.CooldownRemaining;
                    if (cooling > 0f)
                    {
                        fill = 1f - cooling / Mathf.Max(0.01f, driving.CooldownLength);
                        color = new Color(0.45f, 0.55f, 0.7f);
                        if (Stale(carInfo, Key(5, Mathf.CeilToInt(cooling * 10f)))) text = $"Recharging  {cooling:0.0}s";
                    }
                    else if (!driving.Free && flask != null && flask.DrunkStacks + driving.ChugDrinks > flask.BlackoutAfterStacks)
                    {
                        fill = 1f;
                        color = UiTheme.Warning;
                        if (Stale(carInfo, Key(6))) text = "Too drunk to drive: wait it off";
                    }
                    else
                    {
                        fill = 1f;
                        color = UiTheme.Good;
                        if (Stale(carInfo, Key(7, driving.Free ? 1 : 0))) text = driving.Free ? "Ready to drive  (free rides)" : "Ready to drive";
                    }
                    break;
            }
            if (text != null) carInfo.text = text;
            carFill.color = color;
            carFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
            carIcon.anchoredPosition = iconAt;
        }

        private const string HatIconPath = "SignalLost/PropellerHatIcon";

        // The icon strip cut into square frames, drawn with hard pixel edges.
        private static Sprite[] HatIconFrames()
        {
            var strip = Resources.Load<Texture2D>(HatIconPath);
            if (strip == null || strip.height <= 0) return new Sprite[0];
            strip.filterMode = FilterMode.Point;
            int count = Mathf.Max(1, strip.width / strip.height);
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = Sprite.Create(strip, new Rect(i * strip.height, 0f, strip.height, strip.height), new Vector2(0.5f, 0.5f), 100f);
                frames[i].name = "Propeller Hat Icon " + i;
            }
            return frames;
        }

        // Red screen edges that beat like a heart (lub-dub every 0.86 s, matching the heartbeat sound), stronger the
        // lower health goes, plus a reminder to drink. The camera drains of colour and pulses with each beat too
        // (LowHealthPostFx).
        private void UpdateLowHealth(bool hasPlayer)
        {
            Health health = hasPlayer ? life.Health : null;
            bool low = health != null && !health.IsDead && !life.IsRespawning && health.Current <= LowHealth;
            float depth = low ? 1f - Mathf.Clamp01(health.Current / LowHealth) : 0f;
            lowHealthLevel = Mathf.MoveTowards(lowHealthLevel, low ? 0.55f + 0.45f * depth : 0f, Time.unscaledDeltaTime * 2f);
            float t = Mathf.Repeat(Time.unscaledTime, 0.86f);
            float beat = Mathf.Exp(-t * 14f) + 0.7f * Mathf.Exp(-Mathf.Max(0f, t - 0.27f) * 14f) * (t > 0.27f ? 1f : 0f);
            lowHealthImage.color = new Color(0.8f, 0.02f, 0.02f, lowHealthLevel * (0.45f + 0.35f * beat));
            if (lowHealthFx != null) lowHealthFx.Set(lowHealthLevel, beat);
            bool hasFlask = gear != null && gear.Has(PlayerItem.Flask);
            if (Stale(lowHealthText, Key(hasFlask ? 1 : 0, KeyBindings.Version)))
                lowHealthText.text = hasFlask ? $"LOW HEALTH  -  drink  <b>{KeyBindings.Hint("drink")}</b>" : "LOW HEALTH";
            lowHealthText.alpha = UiMenus.AnyOpen ? 0f : Mathf.Clamp01(lowHealthLevel * 1.6f) * (0.75f + 0.25f * beat);
        }

        private static Sprite vignette;

        // Clear in the middle, solid at the edges.
        private static Sprite Vignette()
        {
            if (vignette != null) return vignette;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Low Health Vignette" };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, d));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            texture.Apply();
            return vignette = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        // A coloured bar inside a pip; SetFill grows it upward (vertical) or rightward.
        private static Image Fill(Image pip)
        {
            Image fill = UiTheme.Panel("Fill", pip.transform, Color.white, null, 0.35f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            return fill;
        }

        private static void SetFill(Image fill, float amount, bool vertical)
        {
            amount = Mathf.Clamp01(amount);
            fill.enabled = amount > 0.01f;
            fill.rectTransform.anchorMax = vertical ? new Vector2(1f, amount) : new Vector2(amount, 1f);
        }

        private void UpdateScrap()
        {
            PlayerInventory inventory = gear != null ? gear.Inventory : null;
            for (int i = 0; i < scrapCounts.Length; i++)
            {
                int count = inventory != null ? inventory.Scrap(ScrapInfo.All[i]) : 0;
                if (Stale(scrapCounts[i], Key(count))) scrapCounts[i].text = count.ToString();
            }
            scrapToast.alpha = UiMenus.FullScreenOpen ? 0f : Mathf.Clamp01((toastUntil - Time.unscaledTime) / 0.4f);
        }

        private void UpdateCrosshair()
        {
            MiningLaser laser = gear != null && gear.InHand == PlayerGear.Held.Laser ? gear.Laser : null;
            bool justHit = laser != null && Time.time - laser.LastHitTime < 0.15f;
            Color cross = justHit ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 1f, 1f, 0.85f);
            crosshairH.color = crosshairV.color = cross;
            crosshair.localScale = Vector3.one * (justHit ? 1.5f : 1f);

            bool charging = laser != null && laser.IsCharging;
            chargeGroup.gameObject.SetActive(charging);
            if (charging)
            {
                float charge = laser.Charge01;
                chargeFill.rectTransform.anchorMax = new Vector2(charge, 1f);
                chargeFill.color = charge >= 1f ? UiTheme.Accent : new Color(0.4f, 0.9f, 1f);
                if (Stale(chargeText, Key(charge >= 1f ? 1000 : Mathf.RoundToInt(charge * 100f))))
                    chargeText.text = charge >= 1f ? "FULL CHARGE  -  BLAST" : $"CHARGE {Mathf.RoundToInt(charge * 100f)}%";
            }

            Health target = laser != null ? laser.CurrentTarget : null;
            // Fists and knuckles show the same readout as the laser (12-06, Christian): what's under the crosshair.
            if (laser == null && gear != null && gear.InHand == PlayerGear.Held.Fists)
            {
                if (gear.Fists != null) target = gear.Fists.CurrentTarget;
                if (target == null && gear.Laser != null) target = gear.Laser.TargetUnderCrosshair();
            }
            if (target != null && target.ReadoutAs != null) target = target.ReadoutAs;
            targetGroup.gameObject.SetActive(target != null && !target.Invulnerable && !target.HideReadout);
            if (target != null)
            {
                if (Stale(targetName, Key(target.GetHashCode()))) targetName.text = ReadoutName(target.name);
                targetFill.rectTransform.anchorMax = new Vector2(target.Normalized, 1f);
            }
            prompt.text = interactor != null ? interactor.Prompt : "";
            UpdateTrophyCard();
        }

        // The hover pop-up on a trophy stand (12-06): what it is, where it was won and a line to remember it by. Fades
        // in while the crosshair rests on a stand with a trophy, out when it leaves.
        private void UpdateTrophyCard()
        {
            SignalLost.Progression.TrophyStand stand = interactor != null && !UiMenus.AnyOpen ? interactor.Admiring : null;
            SignalLost.Progression.Trophy trophy = stand != null ? SignalLost.Progression.Trophy.Find(stand.TrophyId) : null;
            if (trophy != null && trophy.Id != trophyShown)
            {
                trophyShown = trophy.Id;
                trophyName.text = trophy.Name;
                trophyFrom.text = "Won from " + trophy.From;
                trophyLine.text = "\u201C" + trophy.Line + "\u201D";
            }
            float target = trophy != null ? 1f : 0f;
            trophyGroup.alpha = Mathf.MoveTowards(trophyGroup.alpha, target, Time.unscaledDeltaTime * (target > 0f ? 5f : 3f));
        }

        /// <summary>The name over a target's bar, without "(Clone)", "(in line)", "(1)" and the like (12-06, Christian).</summary>
        private static string ReadoutName(string name)
        {
            name = System.Text.RegularExpressions.Regex.Replace(name, @"\s*\([^)]*\)", "").Trim();
            // Prefab names have no spaces ("HogBrute", the DMV line, 12-06): split the words ("Mc" stays joined).
            return System.Text.RegularExpressions.Regex.Replace(name, @"(?<=[a-z])(?<!Mc)(?=[A-Z])", " ");
        }

        // ---------- Layout ----------

        private void Build()
        {
            var root = (RectTransform)transform;

            hurtImage = UiTheme.Block("Hurt Flash", root, Color.clear);
            UiTheme.Stretch(hurtImage.rectTransform);
            lowHealthImage = UiTheme.Block("Low Health", root, Color.clear);
            lowHealthImage.sprite = Vignette();
            UiTheme.Stretch(lowHealthImage.rectTransform);
            lowHealthText = UiTheme.Label("Low Health Hint", root, 30f, UiTheme.Warning, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(lowHealthText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, BottomReserved + 70f), new Vector2(900f, 40f));
            lowHealthText.alpha = 0f;
            lowHealthFx = LowHealthPostFx.Create(transform);

            // Crosshair, charge meter, target readout and prompt.
            RectTransform centre = UiTheme.Stretch(UiTheme.Rect("Centre", root));
            centreGroup = centre.gameObject.AddComponent<CanvasGroup>();
            centreGroup.blocksRaycasts = false;
            crosshair = UiTheme.Place(UiTheme.Rect("Crosshair", centre), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));
            crosshairH = UiTheme.Block("H", crosshair, Color.white);
            UiTheme.Place(crosshairH.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 3f));
            crosshairV = UiTheme.Block("V", crosshair, Color.white);
            UiTheme.Place(crosshairV.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, 22f));

            chargeGroup = UiTheme.Place(UiTheme.Rect("Charge", centre), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(300f, 50f));
            chargeText = UiTheme.Label("Label", chargeGroup, 24f, UiTheme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(chargeText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(300f, 28f));
            chargeFill = Meter(chargeGroup, new Vector2(0f, -32f), new Vector2(300f, 14f));

            targetGroup = UiTheme.Place(UiTheme.Rect("Target", centre), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(320f, 50f));
            targetName = UiTheme.Label("Name", targetGroup, 24f, UiTheme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(targetName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(320f, 28f));
            targetFill = Meter(targetGroup, new Vector2(0f, -32f), new Vector2(240f, 10f));
            targetFill.color = UiTheme.Warning;

            prompt = UiTheme.Label("Prompt", centre, 30f, UiTheme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 40f));

            // The trophy pop-up, under the prompt: name, where it was won, and its line.
            Image card = UiTheme.Panel("Trophy Card", centre, UiTheme.PanelColor, new Color(1f, 0.85f, 0.35f, 0.8f), 0.8f);
            UiTheme.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(620f, 132f));
            trophyGroup = card.gameObject.AddComponent<CanvasGroup>();
            trophyGroup.blocksRaycasts = false;
            trophyGroup.alpha = 0f;
            trophyName = UiTheme.Label("Name", card.transform, 24f, new Color(1f, 0.85f, 0.35f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(trophyName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(590f, 28f));
            trophyFrom = UiTheme.Label("From", card.transform, 17f, UiTheme.Muted, TextAlignmentOptions.Center, FontStyles.Italic);
            UiTheme.Place(trophyFrom.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(590f, 22f));
            trophyLine = UiTheme.Label("Line", card.transform, 19f, UiTheme.Text, TextAlignmentOptions.Top);
            UiTheme.Place(trophyLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(590f, 60f));
            trophyLine.textWrappingMode = TextWrappingModes.Normal;
            trophyLine.enableAutoSizing = true;
            trophyLine.fontSizeMin = 14f;
            trophyLine.fontSizeMax = 19f;

            // Status bar.
            Image bar = UiTheme.Panel("Status Bar", root, UiTheme.PanelColor, UiTheme.Edge, 1.2f);
            RectTransform barRect = UiTheme.Place(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(1520f, BarHeight));
            barGroup = barRect.gameObject.AddComponent<CanvasGroup>();
            barGroup.blocksRaycasts = false;
            barGroup.alpha = 0f;
            compass = HudCompass.Create(root);

            RectTransform healthBlock = Block(barRect, "Health", 24f, 360f, "HEALTH");
            healthValue = UiTheme.Label("Value", healthBlock, 48f, UiTheme.Text, TextAlignmentOptions.Left, FontStyles.Bold);
            UiTheme.Place(healthValue.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -30f), new Vector2(360f, 52f));
            RectTransform meter = UiTheme.Place(UiTheme.Rect("Meter", healthBlock), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 14f), new Vector2(360f, 20f));
            UiTheme.Stretch(UiTheme.Panel("Back", meter, new Color(0f, 0f, 0f, 0.5f), null, 0.4f).rectTransform);
            healthTrail = FillBar(meter, new Color(1f, 0.95f, 0.8f, 0.55f));
            healthFill = FillBar(meter, UiTheme.Good);

            RectTransform flaskBlock = Block(barRect, "Flask", 404f, 270f, "SCOTCH");
            flaskTitle = flaskBlock.Find("Title").GetComponent<TextMeshProUGUI>();
            for (int i = 0; i < 6; i++) // five drinks, a sixth with the Cast-Iron Liver upgrade
            {
                Image pip = UiTheme.Panel("Drunk Pip", flaskBlock, Color.white, null, 0.35f);
                UiTheme.Place(pip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * 34f, -40f), new Vector2(26f, 34f));
                drunkPips.Add(pip);
                drunkFills.Add(Fill(pip));
            }
            flaskInfo = UiTheme.Label("Info", flaskBlock, 21f, UiTheme.Text, TextAlignmentOptions.BottomLeft);
            UiTheme.Place(flaskInfo.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(280f, 30f));
            OneLine(flaskInfo);

            portrait = MechanicPortrait.Create(barRect, 116f);
            UiTheme.Place((RectTransform)portrait.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116f, 116f));

            RectTransform handBlock = Block(barRect, "Hands", 840f, 330f, "EMPTY HANDS");
            handTitle = handBlock.Find("Title").GetComponent<TextMeshProUGUI>();
            // One line, shrinking to fit the item keys after the name (12-06).
            handTitle.textWrappingMode = TextWrappingModes.NoWrap;
            handTitle.enableAutoSizing = true;
            handTitle.fontSizeMin = 12f;
            handTitle.fontSizeMax = handTitle.fontSize;
            for (int i = 0; i < 3; i++)
            {
                Image pip = UiTheme.Panel("Combo Pip", handBlock, Color.white, null, 0.35f);
                UiTheme.Place(pip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * 30f, -40f), new Vector2(22f, 22f));
                comboPips.Add(pip);
                comboFills.Add(Fill(pip));
            }
            cooldownFill = Meter(handBlock, new Vector2(110f, -46f), new Vector2(210f, 12f), new Vector2(0f, 1f));
            handInfo = UiTheme.Label("Info", handBlock, 21f, UiTheme.Text, TextAlignmentOptions.BottomLeft);
            UiTheme.Place(handInfo.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(340f, 30f));
            OneLine(handInfo);

            RectTransform scrapBlock = Block(barRect, "Scrap", 1196f, 300f, $"SCRAP  <size=80%>{KeyBindings.Hint("inventory")}</size>");
            for (int i = 0; i < ScrapInfo.All.Length; i++)
            {
                ScrapType type = ScrapInfo.All[i];
                RectTransform chip = UiTheme.Place(UiTheme.Rect(ScrapInfo.Name(type), scrapBlock), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2((i % 2) * 150f, -38f - (i / 2) * 38f), new Vector2(140f, 32f));
                Sprite icon = ScrapCatalog.Icon(type);
                Image dot = icon != null ? UiTheme.Icon("Icon", chip, icon) : UiTheme.Panel("Dot", chip, ScrapInfo.Color(type), null, 0.3f);
                UiTheme.Place(dot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), icon != null ? new Vector2(-8f, 0f) : Vector2.zero,
                    icon != null ? new Vector2(40f, 40f) : new Vector2(20f, 20f));
                scrapCounts[i] = UiTheme.Label("Count", chip, 26f, UiTheme.Text, TextAlignmentOptions.Left, FontStyles.Bold);
                UiTheme.Place(scrapCounts[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(110f, 32f));
            }
            // Propeller hat panel, above the left end of the status bar.
            Image hatPanel = UiTheme.Panel("Propeller Hat", root, UiTheme.PanelColor, UiTheme.Edge, 1.2f);
            hatGroup = UiTheme.Place(hatPanel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(-760f, BottomReserved - 4f), new Vector2(380f, 84f));
            hatFade = hatGroup.gameObject.AddComponent<CanvasGroup>();
            hatFade.blocksRaycasts = false;
            // The pixel-art hat (PropellerHatIcon: four 48 px frames of the modelled hat, its propeller a quarter turn apart).
            hatIcon = UiTheme.Place(UiTheme.Rect("Icon", hatGroup), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(42f, 0f), new Vector2(72f, 72f));
            hatIconImage = hatIcon.gameObject.AddComponent<Image>();
            hatIconImage.raycastTarget = false;
            hatIconImage.preserveAspect = true;
            hatIconFrames = HatIconFrames();
            if (hatIconFrames.Length > 0) hatIconImage.sprite = hatIconFrames[0];
            else hatIconImage.enabled = false;
            hatTitle = UiTheme.Label("Title", hatGroup, 20f, UiTheme.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiTheme.Place(hatTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -8f), new Vector2(290f, 26f));
            hatFill = Meter(hatGroup, new Vector2(84f, -36f), new Vector2(280f, 10f), new Vector2(0f, 1f));
            hatInfo = UiTheme.Label("Info", hatGroup, 18f, UiTheme.Text, TextAlignmentOptions.BottomLeft);
            UiTheme.Place(hatInfo.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(84f, 6f), new Vector2(290f, 26f));
            OneLine(hatInfo);
            hatGroup.gameObject.SetActive(false);

            // The Drunk Driving car's panel, laid out like the hat's (UpdateCar stacks it above the hat's).
            Image carPanel = UiTheme.Panel("Drunk Driving Car", root, UiTheme.PanelColor, UiTheme.Edge, 1.2f);
            carGroup = UiTheme.Place(carPanel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(-760f, BottomReserved - 4f), new Vector2(380f, 84f));
            carFade = carGroup.gameObject.AddComponent<CanvasGroup>();
            carFade.blocksRaycasts = false;
            carIcon = UiTheme.Place(UiTheme.Rect("Icon", carGroup), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(42f, 0f), new Vector2(72f, 72f));
            carIconImage = carIcon.gameObject.AddComponent<Image>();
            carIconImage.raycastTarget = false;
            carIconImage.preserveAspect = true;
            carIconImage.enabled = false;
            carTitle = UiTheme.Label("Title", carGroup, 20f, UiTheme.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiTheme.Place(carTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -8f), new Vector2(290f, 26f));
            carFill = Meter(carGroup, new Vector2(84f, -36f), new Vector2(280f, 10f), new Vector2(0f, 1f));
            carInfo = UiTheme.Label("Info", carGroup, 18f, UiTheme.Text, TextAlignmentOptions.BottomLeft);
            UiTheme.Place(carInfo.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(84f, 6f), new Vector2(290f, 26f));
            OneLine(carInfo);
            carGroup.gameObject.SetActive(false);

            scrapToast = UiTheme.Label("Scrap Toast", root, 26f, UiTheme.Text, TextAlignmentOptions.Right, FontStyles.Bold);
            UiTheme.Place(scrapToast.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(752f, BottomReserved), new Vector2(900f, 36f));
            scrapToast.alpha = 0f;

            // Death / blackout fade on its own canvas, above dialogue and menus' text.
            fadeCanvas = UiTheme.CreateCanvas("Screen Fade", 80);
            fadeCanvas.GetComponent<GraphicRaycaster>().enabled = false;
            fade = UiTheme.Block("Fade", fadeCanvas.transform, Color.clear);
            UiTheme.Stretch(fade.rectTransform);
            centreMessage = UiTheme.Label("Message", fade.transform, 64f, UiTheme.Warning, TextAlignmentOptions.Center, FontStyles.Bold);
            UiTheme.Place(centreMessage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1400f, 80f));
            centreSub = UiTheme.Label("Sub", fade.transform, 28f, UiTheme.Muted, TextAlignmentOptions.Center);
            UiTheme.Place(centreSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1000f, 40f));
        }

        private static RectTransform Block(RectTransform bar, string name, float x, float width, string title)
        {
            RectTransform block = UiTheme.Place(UiTheme.Rect(name, bar), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(x, 0f), new Vector2(width, BarHeight - 16f));
            TextMeshProUGUI label = UiTheme.Label("Title", block, 22f, UiTheme.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiTheme.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(width, 30f));
            label.text = title;
            return block;
        }

        private static Image FillBar(RectTransform parent, Color color)
        {
            Image fill = UiTheme.Panel("Fill", parent, color, null, 0.4f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            return fill;
        }

        private static Image Meter(RectTransform parent, Vector2 position, Vector2 size, Vector2? anchor = null)
        {
            Vector2 a = anchor ?? new Vector2(0.5f, 1f);
            RectTransform meter = UiTheme.Place(UiTheme.Rect("Meter", parent), a, new Vector2(a.x, 1f), position, size);
            UiTheme.Stretch(UiTheme.Panel("Back", meter, new Color(0f, 0f, 0f, 0.55f), null, 0.4f).rectTransform);
            return FillBar(meter, new Color(0.4f, 0.9f, 1f));
        }

        // Status lines shrink to fit rather than wrap up into the title above them.
        private static void OneLine(TextMeshProUGUI text)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 15f;
            text.fontSizeMax = text.fontSize;
        }
    }
}
