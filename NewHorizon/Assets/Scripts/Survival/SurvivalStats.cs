using System;
using UnityEngine;
using NewHorizon.Core;

namespace NewHorizon.Survival
{
    public class SurvivalStats : MonoBehaviour
    {
        [Header("Maximums")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float maxHunger = 100f;
        [SerializeField] private float maxThirst = 100f;
        [SerializeField] private float maxStamina = 100f;

        [Header("Base Drain Rates (per second)")]
        [SerializeField] private float baseHungerDrainPerSecond = 0.08f;
        [SerializeField] private float baseThirstDrainPerSecond = 0.12f;
        [SerializeField] private float starvationDamagePerSecond = 1.5f;
        [SerializeField] private float dehydrationDamagePerSecond = 2.0f;

        [Header("Stamina")]
        [SerializeField] private float sprintStaminaDrain = 18f;
        [SerializeField] private float swimFastStaminaDrain = 14f;
        [SerializeField] private float staminaRegenRate = 14f;
        [SerializeField] private float staminaRegenDelay = 1.2f;

        public float Health { get; private set; }
        public float Hunger { get; private set; }
        public float Thirst { get; private set; }
        public float Stamina { get; private set; }

        public float MaxHealth => maxHealth;
        public float MaxHunger => maxHunger;
        public float MaxThirst => maxThirst;
        public float MaxStamina => maxStamina;

        public bool IsDead { get; private set; }
        public bool CanSprint => Stamina > 5f && !IsDead;

        public event Action OnStatsChanged;
        public event Action OnPlayerDied;

        private float _lastStaminaUseTime;

        private void Awake()
        {
            ResetStats();
        }

        public void ResetStats()
        {
            Health = maxHealth;
            Hunger = maxHunger;
            Thirst = maxThirst;
            Stamina = maxStamina;
            IsDead = false;
            OnStatsChanged?.Invoke();
        }

        private void Update()
        {
            if (IsDead) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            GameModeSettings settings = GameManager.Instance != null
                ? GameManager.Instance.ModeSettings
                : GameModeSettings.ForMode(GameModeType.NormalSurvival);

            if (settings.godMode)
            {
                Health = maxHealth;
                Hunger = maxHunger;
                Thirst = maxThirst;
                Stamina = maxStamina;
                OnStatsChanged?.Invoke();
                return;
            }

            float dt = Time.deltaTime;
            Hunger = Mathf.Max(0f, Hunger - baseHungerDrainPerSecond * settings.hungerDrainMultiplier * dt);
            Thirst = Mathf.Max(0f, Thirst - baseThirstDrainPerSecond * settings.thirstDrainMultiplier * dt);

            float damage = 0f;
            if (Hunger <= 0f) damage += starvationDamagePerSecond * dt;
            if (Thirst <= 0f) damage += dehydrationDamagePerSecond * dt;

            if (damage > 0f)
            {
                ApplyDamage(damage);
            }

            if (Time.time - _lastStaminaUseTime >= staminaRegenDelay && Stamina < maxStamina)
            {
                float hungerPenalty = Hunger < 20f ? 0.5f : 1f;
                Stamina = Mathf.Min(maxStamina, Stamina + staminaRegenRate * hungerPenalty * dt);
            }

            OnStatsChanged?.Invoke();
        }

        public bool ConsumeSprintStamina(float dt, bool isSwimming = false)
        {
            GameModeSettings settings = GameManager.Instance != null
                ? GameManager.Instance.ModeSettings
                : GameModeSettings.ForMode(GameModeType.NormalSurvival);

            if (settings.godMode) return true;

            float rate = isSwimming ? swimFastStaminaDrain : sprintStaminaDrain;
            float cost = rate * settings.staminaDrainMultiplier * dt;
            if (Stamina <= 0.1f) return false;

            Stamina = Mathf.Max(0f, Stamina - cost);
            _lastStaminaUseTime = Time.time;
            OnStatsChanged?.Invoke();
            return Stamina > 0.1f;
        }

        public bool ConsumeJumpStamina(float amount = 8f)
        {
            GameModeSettings settings = GameManager.Instance != null
                ? GameManager.Instance.ModeSettings
                : GameModeSettings.ForMode(GameModeType.NormalSurvival);

            if (settings.godMode) return true;
            if (Stamina < amount) return false;

            Stamina = Mathf.Max(0f, Stamina - amount * settings.staminaDrainMultiplier);
            _lastStaminaUseTime = Time.time;
            OnStatsChanged?.Invoke();
            return true;
        }

        public void ApplyDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            GameModeSettings settings = GameManager.Instance != null
                ? GameManager.Instance.ModeSettings
                : GameModeSettings.ForMode(GameModeType.NormalSurvival);

            if (settings.godMode) return;

            Health = Mathf.Max(0f, Health - amount * settings.damageTakenMultiplier);
            OnStatsChanged?.Invoke();

            if (Health <= 0f)
            {
                IsDead = true;
                OnPlayerDied?.Invoke();
            }
        }

        public void RestoreVitals(float health = 0f, float hunger = 0f, float thirst = 0f)
        {
            if (IsDead) return;
            Health = Mathf.Min(maxHealth, Health + Mathf.Max(0f, health));
            Hunger = Mathf.Min(maxHunger, Hunger + Mathf.Max(0f, hunger));
            Thirst = Mathf.Min(maxThirst, Thirst + Mathf.Max(0f, thirst));
            OnStatsChanged?.Invoke();
        }
    }
}
