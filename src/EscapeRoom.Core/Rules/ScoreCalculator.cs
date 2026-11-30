using System;
using EscapeRoom.Core.DTOs;

namespace EscapeRoom.Core.Rules
{
    /// <summary>
    /// Hợp đồng chiến lược tính điểm có thể hoán đổi tại runtime (Strategy Pattern).
    /// </summary>
    public interface IScoringStrategy
    {
        string StrategyName { get; }
        int CalculateClearScore(GameConfigDto config, float remainingTime, int stepCount, int optimalStepCount);
    }

    /// <summary>
    /// Chiến lược tính điểm tiêu chuẩn dựa trên cấu hình GameConfigDto.
    /// </summary>
    public sealed class StandardScoringStrategy : IScoringStrategy
    {
        public string StrategyName => nameof(StandardScoringStrategy);

        public int CalculateClearScore(GameConfigDto config, float remainingTime, int stepCount, int optimalStepCount)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            int timeBonus = (int)Math.Round(Math.Max(0f, remainingTime) * Math.Max(0, config.TimeBonusPerSecond));
            int stepBonus = (optimalStepCount > 0 && stepCount <= optimalStepCount)
                ? Math.Max(0, config.OptimalStepBonus)
                : 0;

            return Math.Max(0, config.BaseClearScore) + timeBonus + stepBonus;
        }
    }

    /// <summary>
    /// Chiến lược tính điểm ưu tiên tốc độ (nhân 1.5x thưởng thời gian).
    /// </summary>
    public sealed class TimeBonusScoringStrategy : IScoringStrategy
    {
        public string StrategyName => nameof(TimeBonusScoringStrategy);

        public int CalculateClearScore(GameConfigDto config, float remainingTime, int stepCount, int optimalStepCount)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            int timeBonus = (int)Math.Round(Math.Max(0f, remainingTime) * Math.Max(0, config.TimeBonusPerSecond) * 1.5f);
            int stepBonus = (optimalStepCount > 0 && stepCount <= optimalStepCount)
                ? Math.Max(0, config.OptimalStepBonus)
                : 0;

            return Math.Max(0, config.BaseClearScore) + timeBonus + stepBonus;
        }
    }

    /// <summary>
    /// Quản lý điểm số và bảo vệ tuyệt đối bất biến Score >= 0.
    /// </summary>
    public sealed class ScoreCalculator
    {
        private int _score;
        private IScoringStrategy _strategy;

        public ScoreCalculator(IScoringStrategy strategy = null, int initialScore = 0)
        {
            _strategy = strategy ?? new StandardScoringStrategy();
            _score = Math.Max(0, initialScore);
        }

        public int Score => _score;
        public string StrategyName => _strategy.StrategyName;

        public void SetStrategy(IScoringStrategy strategy)
        {
            if (strategy == null)
            {
                throw new ArgumentNullException(nameof(strategy));
            }

            _strategy = strategy;
        }

        public int AddPoints(int points)
        {
            if (points < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(points), "Points cannot be negative.");
            }

            _score = checked(_score + points);
            return _score;
        }

        public int ApplyPenalty(int penaltyPoints)
        {
            if (penaltyPoints < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(penaltyPoints), "Penalty points cannot be negative.");
            }

            _score = Math.Max(0, _score - penaltyPoints);
            return _score;
        }

        public int AwardVictoryScore(GameConfigDto config, float remainingTime, int stepCount, int optimalStepCount)
        {
            int bonus = _strategy.CalculateClearScore(config, remainingTime, stepCount, optimalStepCount);
            return AddPoints(bonus);
        }

        public void Reset(int initialScore = 0)
        {
            _score = Math.Max(0, initialScore);
        }
    }
}
