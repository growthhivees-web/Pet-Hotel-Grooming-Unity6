using System;
using UnityEngine;

namespace PetHotelGrooming
{
    /// <summary>EconomyManager ko save se load karne ke liye chhota data packet (pehle SaveSystem.cs mein tha).</summary>
    [Serializable]
    public class SaveData
    {
        public float cash = 200f;
        public int rickshaws = 1; // Pet Hotel mein: receptionist / manager ki ginti
        public int drivers = 0;   // Pet Hotel mein: staff ki ginti
        public int routes = 1;    // Pet Hotel mein: unlocked rooms ki ginti
        public int[] upgrades = new int[6];
        public long lastSaveTime;
    }

    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        public const float StartingCash = 500f;
        public const float BoostDuration = 60f;
        public const float BoostMultiplier = 2f;

        public float Cash { get; private set; }
        public float IncomePerSecond { get; private set; }
        public float Fare { get; private set; } = 10f;
        public int WaiterCount { get; private set; } = 1;
        public int DriverCount { get; private set; } = 1;
        public int ZoneCount { get; private set; } = 1;
        public int[] UpgradeLevels { get; private set; } = new int[6];
        public bool IsBoostActive => boostTimer > 0f;

        public event Action<float> OnCashChanged;
        public event Action<float> OnIncomeChanged;

        private float boostTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Cash = StartingCash;
        }

        private void Update()
        {
            if (boostTimer > 0f)
            {
                boostTimer -= Time.deltaTime;
                if (boostTimer <= 0f)
                {
                    boostTimer = 0f;
                    RecalculateIncome();
                }
            }
        }

        public void AddCash(float amount)
        {
            if (amount <= 0f) return;
            Cash += amount;
            OnCashChanged?.Invoke(Cash);
        }

        public bool SpendCash(float amount)
        {
            if (amount <= 0f || Cash < amount) return false;
            Cash -= amount;
            OnCashChanged?.Invoke(Cash);
            return true;
        }

        public void SetFare(float newFare)
        {
            Fare = Mathf.Max(1f, newFare);
            RecalculateIncome();
        }

        public void ActivateBoost()
        {
            boostTimer = BoostDuration;
            RecalculateIncome();
        }

        public void RecalculateIncome()
        {
            float multiplier = IsBoostActive ? BoostMultiplier : 1f;
            IncomePerSecond = WaiterCount * Fare * 0.1f * multiplier;
            OnIncomeChanged?.Invoke(IncomePerSecond);
        }

        public void LoadFromSave(SaveData data)
        {
            if (data == null) return;
            Cash = data.cash;
            WaiterCount = Mathf.Max(1, data.rickshaws);
            DriverCount = Mathf.Max(0, data.drivers);
            ZoneCount = Mathf.Max(1, data.routes);
            UpgradeLevels = data.upgrades != null && data.upgrades.Length == 6
                ? data.upgrades : new int[6];
            RecalculateIncome();
            OnCashChanged?.Invoke(Cash);
        }
    }
}
