using System;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Waves;
using UnityEngine;

namespace PixelZombieSurvivor.Player
{
    /// <summary>Upgrades offered after milestone waves.</summary>
    public enum BuffType
    {
        Vampirism = 0,
        Speed = 1,
        Shield = 2, Damage, Rate, Reload, Pellet, Aim, Velocity, Range,
        Armor, Stamina, Dash, Leap, Medic, Power, Servo, Radar, Mechanic, Crew,
        Dividends, Contract, Bounty, Resupply, Cache, Berserk, Bargain, Double, Stim, Heat
    }

    public sealed partial class PlayerBuffs : MonoBehaviour
    {
        [Header("Numbers")]
        [SerializeField, Min(0f)] private float vampireHealPerKill = 3f;
        [SerializeField, Range(0.01f, 1f)] private float speedBonusPerPick = 0.12f;
        [SerializeField, Min(0f)] private float shieldPerPick = 30f;

        [Header("Timing")]
        [SerializeField, Min(1)] private int firstChoiceWave = 3;
        [SerializeField, Min(1)] private int choiceEveryWaves = 3;

        private WaveManager waves;
        private PlayerHealth health;
        private PlayerController controller;
        private int lastKills;

        /// <summary>Raised when any buff level changes, so the HUD can refresh.</summary>
        public event Action BuffsChanged;

        /// <summary>Raised with the completed wave number when a choice must be shown.</summary>
        public event Action<int> ChoiceRequested;

        /// <summary>Raised after the player picks an upgrade.</summary>
        public event Action ChoiceResolved;

        public bool AwaitingChoice { get; private set; }
        public int VampirismLevel { get; private set; }
        public int SpeedLevel { get; private set; }
        public int ShieldLevel { get; private set; }
        public float VampireHealPerKill => vampireHealPerKill * VampirismLevel;
        public float ShieldCapacity => shieldPerPick * ShieldLevel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
            if (player != null && player.GetComponent<PlayerBuffs>() == null)
            {
                player.gameObject.AddComponent<PlayerBuffs>();
            }
        }

        private void Start()
        {
            active = this;
            health = GetComponent<PlayerHealth>();
            controller = GetComponent<PlayerController>();

            waves = GameManager.Instance != null
                ? GameManager.Instance.WaveManager
                : FindAnyObjectByType<WaveManager>();

            if (waves == null)
            {
                return;
            }

            lastKills = waves.TotalKills;
            waves.WaveStarted += HandleWaveStarted;
            waves.WaveCompleted += HandleWaveCompleted;
            waves.KillsChanged += HandleKillsChanged;
        }

        public void Choose(BuffType type)
        {
            if (!AwaitingChoice)
            {
                return;
            }

            if (!choices.Contains(type)) return;
            Grant(type);
            choices.Clear();
            AwaitingChoice = false;
            BuffsChanged?.Invoke();
            ChoiceResolved?.Invoke();
        }

        private void HandleWaveStarted(int waveNumber)
        {
            Restock();
            if (ShieldLevel > 0)
            {
                health?.SetShield(ShieldCapacity);
            }

            BuffsChanged?.Invoke();
        }

        private void HandleWaveCompleted(int waveNumber)
        {
            if (waveNumber < firstChoiceWave || (waveNumber - firstChoiceWave) % choiceEveryWaves != 0)
            {
                return;
            }

            Deal();
            AwaitingChoice = true;
            ChoiceRequested?.Invoke(waveNumber);
        }

        private void HandleKillsChanged(int totalKills)
        {
            int killed = Mathf.Max(0, totalKills - lastKills);
            lastKills = totalKills;

            CurrencyManager.Instance.Add(2*killed*Rank(BuffType.Bounty));
            if (killed <= 0 || VampirismLevel <= 0)
            {
                return;
            }

            health?.Heal(VampireHealPerKill * killed);
        }

        private void OnDestroy()
        {
            if (waves == null)
            {
                return;
            }

            waves.WaveStarted -= HandleWaveStarted;
            waves.WaveCompleted -= HandleWaveCompleted;
            waves.KillsChanged -= HandleKillsChanged;
        }
    }
}
