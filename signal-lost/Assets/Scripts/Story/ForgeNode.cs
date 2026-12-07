using System;
using SignalLost.Audio;
using SignalLost.Effects;
using SignalLost.Enemies.Desert;
using SignalLost.Player;
using SignalLost.Scanner;
using UnityEngine;

namespace SignalLost.Story
{
    /// <summary>
    /// One of the forge mini-game's three gather nodes (docs/caves-knuckle-quest.md): a brass scrap pile, a gauss ore
    /// rock or an old machine casing on the ledge. Once the story has it <see cref="Armed"/>, E lends the
    /// <see cref="ForgeHammer"/>. Any hammer hit counts, with sparks and a ding (Amanda, 12-06: no weak spot); three
    /// break it for good and give its part (<see cref="Broken"/>). Nothing else hurts it: it has no Health, so bolts, punches and blasts pass it by.
    /// </summary>
    public sealed class ForgeNode : MonoBehaviour, IInteractable, ForgeHammer.ITarget
    {
        [SerializeField] private string partName = "Part";
        [SerializeField] private ForgeHammer hammer;
        [Tooltip("Hidden when it breaks (the pile, the rock or the casing, with their colliders).")]
        [SerializeField] private GameObject model;
        [Tooltip("Crack sets on the rocks, shown one more per hit (the first after the first hit).")]
        [SerializeField] private GameObject[] crackStages = Array.Empty<GameObject>();
        [Tooltip("Hammer hits it takes to break.")]
        [SerializeField, Min(1)] private int toughness = 3;

        private QuestSignalSource signal;
        private bool armed;
        private int damage;
        private float shake;
        private Vector3 modelPosition;

        public event Action<ForgeNode> Broken;
        public string PartName => partName;
        public bool IsBroken { get; private set; }
        public Vector3 Centre => transform.position;
        public bool Finished => IsBroken;
        public string Prompt => CanInteract(null) ? "Take up the forge hammer" : "";

        /// <summary>Only an armed node can be worked, and only an armed one shows on the scanner.</summary>
        public bool Armed
        {
            get => armed;
            set
            {
                armed = value;
                if (signal != null) signal.enabled = armed && !IsBroken;
            }
        }

        private void Awake()
        {
            signal = GetComponent<QuestSignalSource>();
            if (model != null) modelPosition = model.transform.localPosition;
            foreach (GameObject stage in crackStages) if (stage != null) stage.SetActive(false);
            Armed = armed;
        }

        public bool CanInteract(PlayerInteractor player) => isActiveAndEnabled && armed && !IsBroken && hammer != null && !hammer.InUse;

        public bool Interact(PlayerInteractor player) => CanInteract(player) && hammer.Lend(this, player);

        public void Strike(Vector3 point)
        {
            if (IsBroken) return;
            damage++;
            Vector3 outward = (point - transform.position - Vector3.up * 0.5f).normalized;
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, point, outward, 16, 0.25f, 4f, 50f);
            Sfx.PlayAt("gong", point, 0.6f, 1.7f, 25f);
            CameraShake.Add(0.08f);
            shake = 0.15f;
            if (damage >= toughness) Break();
            else for (int i = 0; i < crackStages.Length; i++) if (crackStages[i] != null) crackStages[i].SetActive(i < damage);
        }

        private void Break()
        {
            IsBroken = true;
            if (model != null) model.SetActive(false);
            Vector3 at = transform.position + Vector3.up * 0.6f;
            ParticleBurst.Spawn(ParticleBurst.Kind.Smoke, at, Vector3.up, 24, 0.9f, 3f, 80f);
            ParticleBurst.Spawn(ParticleBurst.Kind.Sparks, at, Vector3.up, 20, 0.3f, 5f, 80f);
            Sfx.PlayAt("wood_smash", at, 0.9f, 0.8f, 40f);
            Sfx.Play("item_pickup");
            MiniBossHud.Message("+ " + partName, new Color(1f, 0.85f, 0.45f), 2f);
            Armed = armed;
            Broken?.Invoke(this);
        }

        // A short shudder on each hit.
        private void Update()
        {
            if (IsBroken || model == null) return;
            shake = Mathf.Max(0f, shake - Time.deltaTime);
            model.transform.localPosition = modelPosition + (shake > 0f ? UnityEngine.Random.insideUnitSphere * 0.03f : Vector3.zero);
        }
    }
}
