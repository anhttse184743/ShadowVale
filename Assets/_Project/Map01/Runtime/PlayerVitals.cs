using System;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>What a save keeps of <see cref="VitalsModel"/>. A negative value (an older save) means a full bar.</summary>
    [Serializable] public sealed class VitalsState
    {
        public float stamina = -1, hunger = -1, thirst = -1, saltSeconds;
        /// <summary>How many times faster thirst falls while <see cref="saltSeconds"/> last; 0 = the rules' own.</summary>
        public float saltMultiplier;

        /// <summary>A save's vitals, or for a save from before hunger and thirst (none, or JsonUtility's empty default)
        /// its old stamina with full bars.</summary>
        public static VitalsState Upgrade(VitalsState saved, float stamina)
        {
            var state = saved ?? new VitalsState();
            if (state.stamina < 0) state.stamina = stamina;
            return state;
        }
    }

    /// <summary>
    /// Nam's breath, hunger and thirst, the same in both maps. Breath empties while he sprints and comes back
    /// otherwise; hunger and thirst only fall, faster while sprinting (a full bar lasts the "sprint" minutes of
    /// <see cref="SurvivalSettings"/> when he runs the whole way, the "idle" minutes otherwise), and come back only by
    /// eating and drinking. An empty bar costs health every second. Plain C#: the tests drive it without a scene.
    /// </summary>
    public sealed class VitalsModel
    {
        private readonly ForestSettings settings;
        private SurvivalSettings S => settings.survival ?? (settings.survival = new SurvivalSettings());

        public float Stamina { get; private set; }
        public float Hunger { get; private set; }
        public float Thirst { get; private set; }
        /// <summary>Seconds left of salt water's faster thirst.</summary>
        public float SaltSeconds { get; private set; }
        /// <summary>The salt water's own multiplier while it lasts; 0 = <see cref="SurvivalSettings.salt_thirst_multiplier"/>.</summary>
        public float SaltMultiplier { get; private set; }
        private float ActiveSaltMultiplier => Mathf.Max(1, SaltMultiplier > 0 ? SaltMultiplier : S.salt_thirst_multiplier);

        public float StaminaMax => Mathf.Max(1, settings.stamina);
        public float HungerMax => Mathf.Max(1, S.hunger_max);
        public float ThirstMax => Mathf.Max(1, S.thirst_max);
        public float HungerFraction => Mathf.Clamp01(Hunger / HungerMax);
        public float ThirstFraction => Mathf.Clamp01(Thirst / ThirstMax);
        public float WarningThreshold => S.warning_threshold;
        public bool Starving => Hunger <= 0;
        public bool Parched => Thirst <= 0;
        public bool HungerLow => Hunger <= S.warning_threshold;
        public bool ThirstLow => Thirst <= S.warning_threshold;
        public SurvivalSettings Survival => S;

        public VitalsModel(ForestSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Stamina = StaminaMax; Hunger = HungerMax; Thirst = ThirstMax;
        }

        /// <summary>Hunger lost per second, standing or running.</summary>
        public float HungerRate(bool running) => HungerMax / (60f * Mathf.Max(.01f, running ? S.hunger_sprint_minutes : S.hunger_idle_minutes));
        /// <summary>Thirst lost per second, standing or running, salt water included.</summary>
        public float ThirstRate(bool running) => ThirstMax / (60f * Mathf.Max(.01f, running ? S.thirst_sprint_minutes : S.thirst_idle_minutes))
            * (SaltSeconds > 0 ? ActiveSaltMultiplier : 1);
        /// <summary>Health lost per second with the bars as they are now.</summary>
        public float DamagePerSecond => (Starving ? Mathf.Max(0, S.hunger_damage_per_second) : 0) + (Parched ? Mathf.Max(0, S.thirst_damage_per_second) : 0);

        /// <summary>
        /// One frame of play. <paramref name="needs"/> false (the tutorial, a save with the bars switched off) leaves
        /// hunger and thirst alone; breath always runs. Returns the health this frame costs.
        /// </summary>
        public float Tick(float dt, bool running, bool needs)
        {
            if (dt <= 0) return 0;
            Stamina = Mathf.Clamp(Stamina + (running ? -settings.staminaDrain : settings.staminaRecovery) * dt, 0, StaminaMax);
            if (!needs) return 0;
            // An empty bar costs health from the frame it empties, not from the next one.
            Hunger = Mathf.Max(0, Hunger - HungerRate(running) * dt);
            Thirst = Mathf.Max(0, Thirst - ThirstRate(running) * dt);
            SaltSeconds = Mathf.Max(0, SaltSeconds - dt);
            if (SaltSeconds <= 0) SaltMultiplier = 0;
            return DamagePerSecond * dt;
        }

        /// <summary>Eating or drinking: either amount may be negative (dry rations cost a little water).</summary>
        public void Restore(float hunger, float thirst)
        {
            Hunger = Mathf.Clamp(Hunger + hunger, 0, HungerMax);
            Thirst = Mathf.Clamp(Thirst + thirst, 0, ThirstMax);
        }
        /// <summary>Salt water: thirst falls <paramref name="multiplier"/> times faster for <paramref name="seconds"/>
        /// (the settings' own when 0). Another drink before it wears off starts the clock again, never shortens it.</summary>
        public void DrankSaltWater(float seconds = 0, float multiplier = 0)
        {
            SaltSeconds = Mathf.Max(SaltSeconds, seconds > 0 ? seconds : S.salt_effect_seconds);
            if (multiplier > 0) SaltMultiplier = Mathf.Max(SaltMultiplier, multiplier);
        }
        /// <summary>Eats or drinks <paramref name="food"/>: its hunger and thirst, and salt water's faster thirst.</summary>
        public void Consume(ForestConsumable food)
        {
            if (food == null) return;
            Restore(food.restore_hunger, food.restore_thirst);
            if (food.Salty) DrankSaltWater(food.effect_seconds, food.thirst_drain_multiplier);
        }
        /// <summary>True when <paramref name="food"/> would do him any good now (it gives back what is not full).</summary>
        public bool Wants(ForestConsumable food) => food != null &&
            (food.restore_hunger > 0 && Hunger < HungerMax - .5f || food.restore_thirst > 0 && Thirst < ThirstMax - .5f);
        /// <summary>A full meal (Map 2's supper): both bars full, salt water forgotten.</summary>
        public void Refill() { Hunger = HungerMax; Thirst = ThirstMax; SaltSeconds = 0; SaltMultiplier = 0; }
        public void SetStamina(float value) => Stamina = Mathf.Clamp(value, 0, StaminaMax);

        public VitalsState Capture() => new VitalsState { stamina = Stamina, hunger = Hunger, thirst = Thirst, saltSeconds = SaltSeconds, saltMultiplier = SaltMultiplier };
        public void Restore(VitalsState state)
        {
            state ??= new VitalsState();
            Stamina = Valid(state.stamina) ? Mathf.Min(state.stamina, StaminaMax) : StaminaMax;
            Hunger = Valid(state.hunger) ? Mathf.Min(state.hunger, HungerMax) : HungerMax;
            Thirst = Valid(state.thirst) ? Mathf.Min(state.thirst, ThirstMax) : ThirstMax;
            SaltSeconds = Valid(state.saltSeconds) ? state.saltSeconds : 0;
            SaltMultiplier = SaltSeconds > 0 && Valid(state.saltMultiplier) ? state.saltMultiplier : 0;
        }
        private static bool Valid(float value) => float.IsFinite(value) && value >= 0;
    }

    /// <summary>
    /// Runs <see cref="VitalsModel"/> on a map's mission object (Map01Mission or Map02Mission): ticks it while the
    /// player has control (<see cref="Controllable"/>, set by the map), takes the health an empty bar costs through
    /// <see cref="ShadowVale.Gameplay.Combat.Health.Drain"/> (no hit flash, no hit reactions; death as any death),
    /// and says when a bar runs low or empties.
    /// </summary>
    public sealed class PlayerVitals : MonoBehaviour
    {
        /// <summary>Editor SessionState flag the scene test base sets so long tests never starve; the survival tests clear it.</summary>
        public const string NeedsOffKey = "ShadowVale.Tests.NeedsOff";

        public VitalsModel Model { get; private set; }
        /// <summary>Whether hunger and thirst run here at all (not in the tutorial).</summary>
        public bool NeedsEnabled { get; set; } = true;
        /// <summary>True while the player is in control and the world runs: the map decides (panels, cutscenes, pause).</summary>
        public Func<bool> Controllable { get; set; }
        /// <summary>Hunger and thirst fall only while this is true; <see cref="NeedsEnabled"/> and the test flag aside.</summary>
        public bool NeedsRunning => NeedsEnabled && !NeedsHeldOff;
        /// <summary>True while Nam stands in or at the edge of the river (or Map 1's flooded flats): an empty flask fills
        /// with salt water there. Set by the map; null = nowhere.</summary>
        public Func<bool> NearWater { get; set; }
        public bool AtWater => NearWater != null && NearWater();
        /// <summary>The blur that swims in and out while a bar is low or empty.</summary>
        public SurvivalVisionEffect Vision { get; private set; }

        private CharacterHudSession session;
        private bool warnedHunger, warnedThirst, saidStarving, saidParched;

        public static PlayerVitals Attach(GameObject owner, ForestSettings settings, bool needs)
        {
            var vitals = owner.GetComponent<PlayerVitals>();
            if (vitals == null) vitals = owner.AddComponent<PlayerVitals>();
            vitals.Model = new VitalsModel(settings);
            vitals.NeedsEnabled = needs;
            if (vitals.Vision == null) vitals.Vision = SurvivalVisionEffect.Attach(vitals);
            return vitals;
        }

        private static bool NeedsHeldOff
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool(NeedsOffKey, false);
#else
                return false;
#endif
            }
        }

        private void Update()
        {
            if (Model == null || Controllable == null || !Controllable()) return;
            session ??= CharacterHudSession.For(gameObject);
            var player = session.ModernPlayer;
            // Sprint is a toggle: only running on it costs breath (and food and water), not standing still with it on.
            bool running = player != null && player.IsSprinting && player.IsMoving;
            float damage = Model.Tick(Time.deltaTime, running, NeedsRunning);
            if (damage > 0)
            {
                var health = session.ModernHealth;
                if (health != null) health.Drain(damage);
                else session.Damage(damage);
            }
            if (NeedsRunning) Warn();
        }

        /// <summary>One line when a bar runs low, another when it empties; again only after it has been refilled.</summary>
        private void Warn()
        {
            if (!Model.HungerLow) warnedHunger = false;
            if (!Model.ThirstLow) warnedThirst = false;
            if (!Model.Starving) saidStarving = false;
            if (!Model.Parched) saidParched = false;
            if (Model.Parched && !saidParched) { saidParched = warnedThirst = true; session.Say("Nam khát khô cổ, đang mất máu nhanh! Uống nước ngay (Tab).", 5); }
            else if (Model.Starving && !saidStarving) { saidStarving = warnedHunger = true; session.Say("Nam đói lả, đang mất máu! Ăn lương khô hoặc rau dại (Tab).", 5); }
            else if (Model.ThirstLow && !warnedThirst) { warnedThirst = true; session.Say("Nam khát nước. Uống bình nước trong túi (Tab).", 4); }
            else if (Model.HungerLow && !warnedHunger) { warnedHunger = true; session.Say("Nam bắt đầu đói. Ăn lương khô hoặc rau dại (Tab).", 4); }
        }
    }
}
