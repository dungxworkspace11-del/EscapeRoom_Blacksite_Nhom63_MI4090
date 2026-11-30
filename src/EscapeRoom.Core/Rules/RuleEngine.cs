using System;
using EscapeRoom.Core.DTOs;

namespace EscapeRoom.Core.Rules
{
    /// <summary>
    /// Quản lý luật chơi, bộ đếm thời gian, cooldown va chạm và bảo vệ bất biến RemainingTime >= 0, Score >= 0.
    /// </summary>
    public sealed class RuleEngine
    {
        private readonly ScoreCalculator _scoreCalculator;
        private GameConfigDto _config;
        private float _timeLimitSeconds;
        private float _remainingTime;
        private int _stepCount;
        private float _laserCooldownRemaining;
        private float _droneCooldownRemaining;

        public RuleEngine(
            float timeLimitSeconds,
            GameConfigDto config = null,
            ScoreCalculator scoreCalculator = null,
            int initialScore = 0)
        {
            if (timeLimitSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(timeLimitSeconds), "Time limit cannot be negative.");
            }

            _config = config ?? new GameConfigDto();
            _scoreCalculator = scoreCalculator ?? new ScoreCalculator(initialScore: initialScore);
            _timeLimitSeconds = timeLimitSeconds;
            _remainingTime = timeLimitSeconds;
            _stepCount = 0;
        }

        public float TimeLimitSeconds => _timeLimitSeconds;
        public float RemainingTime => _remainingTime;
        public int Score => _scoreCalculator.Score;
        public int StepCount => _stepCount;
        public GameConfigDto Config => _config;
        public ScoreCalculator ScoreCalculator => _scoreCalculator;
        public bool IsTimeExpired => _remainingTime <= 0f;
        public bool CanTriggerLaserPenalty => _laserCooldownRemaining <= 0f;
        public bool CanTriggerDronePenalty => _droneCooldownRemaining <= 0f;

        public float TickTimer(float deltaTime)
        {
            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time cannot be negative.");
            }

            _remainingTime = Math.Max(0f, _remainingTime - deltaTime);
            _laserCooldownRemaining = Math.Max(0f, _laserCooldownRemaining - deltaTime);
            _droneCooldownRemaining = Math.Max(0f, _droneCooldownRemaining - deltaTime);
            return _remainingTime;
        }

        public float ApplyTimePenalty(float penaltySeconds)
        {
            if (penaltySeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(penaltySeconds), "Penalty seconds cannot be negative.");
            }

            _remainingTime = Math.Max(0f, _remainingTime - penaltySeconds);
            return _remainingTime;
        }

        public int ApplyScorePenalty(int penaltyPoints)
        {
            return _scoreCalculator.ApplyPenalty(penaltyPoints);
        }

        public bool TryApplyLaserHitPenalty()
        {
            if (!CanTriggerLaserPenalty)
            {
                return false;
            }

            ApplyTimePenalty(Math.Max(0f, _config.LaserPenaltySeconds));
            ApplyScorePenalty(Math.Max(0, _config.LaserPenaltyScore));
            _laserCooldownRemaining = Math.Max(0f, _config.LaserHitCooldownSeconds);
            return true;
        }

        public bool TryApplyDroneCatchPenalty()
        {
            if (!CanTriggerDronePenalty)
            {
                return false;
            }

            ApplyTimePenalty(Math.Max(0f, _config.DroneCatchPenaltySeconds));
            ApplyScorePenalty(Math.Max(0, _config.DroneCatchPenaltyScore));
            _droneCooldownRemaining = Math.Max(0f, _config.DroneHitCooldownSeconds);
            return true;
        }

        public int ApplyHintPenalty()
        {
            return ApplyScorePenalty(Math.Max(0, _config.HintPenaltyScore));
        }

        public void IncrementStepCount()
        {
            _stepCount++;
        }

        public int AwardInteractionScore(int points)
        {
            return _scoreCalculator.AddPoints(points);
        }

        public int FinalizeVictoryScore(int optimalStepCount)
        {
            return _scoreCalculator.AwardVictoryScore(_config, _remainingTime, _stepCount, optimalStepCount);
        }

        public void RestoreState(float remainingTime, int score, int stepCount)
        {
            _remainingTime = Math.Max(0f, remainingTime);
            _scoreCalculator.Reset(Math.Max(0, score));
            _stepCount = Math.Max(0, stepCount);
            _laserCooldownRemaining = 0f;
            _droneCooldownRemaining = 0f;
        }

        public void Reset(float timeLimitSeconds, GameConfigDto config = null, int initialScore = 0)
        {
            if (timeLimitSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(timeLimitSeconds), "Time limit cannot be negative.");
            }

            if (config != null)
            {
                _config = config;
            }

            _timeLimitSeconds = timeLimitSeconds;
            _remainingTime = timeLimitSeconds;
            _scoreCalculator.Reset(Math.Max(0, initialScore));
            _stepCount = 0;
            _laserCooldownRemaining = 0f;
            _droneCooldownRemaining = 0f;
        }
    }
}
