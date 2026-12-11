using System;
using UnityEngine;

namespace PetHotelGrooming
{
    /// <summary>Timed pet hotel events: Weekend Rush se demand 2x, Pet Mela (festival) se income 2.5x. Auto-scheduler ya method se start/stop; multipliers read-only properties hain.</summary>
    public class EventManager : MonoBehaviour
    {
        public enum GameEvent { None, WeekendRush, PetMela }

        [Header("Durations (seconds)")]
        public float weekendRushDuration = 45f;
        public float petMelaDuration = 45f;
        public float cooldownBetweenEvents = 60f;
        public float randomEventDelay = 90f;

        [Header("Multipliers")]
        public float weekendRushMultiplier = 2f;
        public float petMelaMultiplier = 2.5f;

        [Header("Scheduler")]
        public bool autoScheduleEvents = true;

        public GameEvent CurrentEvent { get; private set; } = GameEvent.None;
        public float EventTimeRemaining { get; private set; }
        public float DemandMultiplier => CurrentEvent == GameEvent.WeekendRush ? weekendRushMultiplier : 1f;
        public float PetMelaBonusMultiplier => CurrentEvent == GameEvent.PetMela ? petMelaMultiplier : 1f;
        public bool IsEventActive => CurrentEvent != GameEvent.None;

        public event Action<GameEvent> OnEventStarted;
        public event Action<GameEvent> OnEventEnded;

        private float cooldownTimer;
        private float scheduleTimer;

        private void Start() { scheduleTimer = randomEventDelay; }

        private void Update()
        {
            if (IsEventActive)
            {
                EventTimeRemaining -= Time.deltaTime;
                if (EventTimeRemaining <= 0f) StopEvent();
                return;
            }
            cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
            if (!autoScheduleEvents || cooldownTimer > 0f) return;
            scheduleTimer -= Time.deltaTime;
            if (scheduleTimer <= 0f) StartRandomEvent();
        }

        public bool StartWeekendRush() { return TryStartEvent(GameEvent.WeekendRush, weekendRushDuration); }
        public bool StartPetMela() { return TryStartEvent(GameEvent.PetMela, petMelaDuration); }

        public bool TryStartEvent(GameEvent gameEvent, float duration)
        {
            if (gameEvent == GameEvent.None || IsEventActive || duration <= 0f) return false;
            CurrentEvent = gameEvent;
            EventTimeRemaining = duration;
            OnEventStarted?.Invoke(gameEvent);
            return true;
        }

        public void StopEvent()
        {
            if (!IsEventActive) return;
            GameEvent ended = CurrentEvent;
            CurrentEvent = GameEvent.None;
            EventTimeRemaining = 0f;
            cooldownTimer = cooldownBetweenEvents;
            scheduleTimer = randomEventDelay;
            OnEventEnded?.Invoke(ended);
        }

        private void StartRandomEvent()
        {
            GameEvent next = UnityEngine.Random.value < 0.5f ? GameEvent.WeekendRush : GameEvent.PetMela;
            float duration = next == GameEvent.WeekendRush ? weekendRushDuration : petMelaDuration;
            TryStartEvent(next, duration);
        }
    }
}
