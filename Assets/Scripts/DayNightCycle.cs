using System;
using UnityEngine;

namespace PetHotelGrooming
{
    /// <summary>
    /// Full day lasts 120 seconds. The sun rotates and dims at night;
    /// night hours pay a bonus on income. Other systems read
    /// IsNight / CurrentIncomeMultiplier or listen to OnNightChanged.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Cycle")]
        public float dayLengthSeconds = 120f;
        public float timeOfDay = 0.25f;

        [Header("Sun")]
        public Light sun;
        public float dayIntensity = 1.2f;
        public float nightIntensity = 0.15f;
        public Color dayColor = new Color(1f, 0.95f, 0.85f);
        public Color nightColor = new Color(0.35f, 0.45f, 0.8f);

        [Header("Night Bonus")]
        public float nightIncomeMultiplier = 2f;
        public float nightStart = 0.7f;
        public float nightEnd = 0.05f;

        public bool IsNight { get; private set; }
        public float CurrentIncomeMultiplier => IsNight ? nightIncomeMultiplier : 1f;
        public int DayCount { get; private set; } = 1;

        public event Action<bool> OnNightChanged;
        public event Action<int> OnNewDay;

        private void Update()
        {
            AdvanceTime();
            UpdateSun();
            UpdateNightState();
        }

        private void AdvanceTime()
        {
            timeOfDay += Time.deltaTime / dayLengthSeconds;
            if (timeOfDay >= 1f)
            {
                timeOfDay -= 1f;
                DayCount++;
                OnNewDay?.Invoke(DayCount);
            }
        }

        private void UpdateSun()
        {
            if (sun == null)
                return;

            float daylight = Mathf.Clamp01(Mathf.Sin(timeOfDay * Mathf.PI));
            sun.intensity = Mathf.Lerp(nightIntensity, dayIntensity, daylight);
            sun.color = Color.Lerp(nightColor, dayColor, daylight);
            // Suraj hamesha upar se aaye (20°–60° elevation) — seedha ufuq (horizon) se nahi,
            // warna subah/shaam scene andhera aur ajeeb lagta hai.
            float elev = Mathf.Lerp(20f, 60f, daylight);
            sun.transform.rotation = Quaternion.Euler(elev, -35f, 0f);
        }

        private void UpdateNightState()
        {
            bool nightNow = timeOfDay >= nightStart || timeOfDay < nightEnd;
            if (nightNow == IsNight)
                return;

            IsNight = nightNow;
            OnNightChanged?.Invoke(IsNight);
        }

        public void SetTimeOfDay(float value)
        {
            timeOfDay = Mathf.Repeat(value, 1f);
        }
    }
}
