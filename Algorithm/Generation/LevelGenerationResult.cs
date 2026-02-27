using App.Scripts.Features.Crosswords.Core;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Описывает итог генерации одного уровня.
    /// </summary>
    public struct LevelGenerationResult
    {
        public readonly bool IsSuccess;
        public readonly LevelCrosswordData Level;
        public readonly GenerationFailureReason FailureReason;
        public readonly AttemptStats Stats;
        public readonly float BestScore;
        public readonly int BestAttemptNumber;
        public readonly float BestAttemptDurationSeconds;

        /// <summary>
        /// Создает структуру результата генерации.
        /// </summary>
        /// <param name="isSuccess">Флаг успешности.</param>
        /// <param name="level">Сгенерированный уровень.</param>
        /// <param name="failureReason">Причина неуспеха.</param>
        /// <param name="stats">Собранная статистика попыток.</param>
        /// <param name="bestScore">Лучший найденный балл качества.</param>
        private LevelGenerationResult(
            bool isSuccess,
            LevelCrosswordData level,
            GenerationFailureReason failureReason,
            AttemptStats stats,
            float bestScore,
            int bestAttemptNumber,
            float bestAttemptDurationSeconds)
        {
            IsSuccess = isSuccess;
            Level = level;
            FailureReason = failureReason;
            Stats = stats;
            BestScore = bestScore;
            BestAttemptNumber = bestAttemptNumber;
            BestAttemptDurationSeconds = bestAttemptDurationSeconds;
        }

        /// <summary>
        /// Создает успешный результат генерации.
        /// </summary>
        /// <param name="level">Сгенерированный уровень.</param>
        /// <param name="stats">Собранная статистика попыток.</param>
        /// <param name="bestScore">Лучший найденный балл качества.</param>
        /// <returns>Успешный результат генерации.</returns>
        public static LevelGenerationResult Success(
            LevelCrosswordData level,
            AttemptStats stats,
            float bestScore,
            int bestAttemptNumber = 0,
            float bestAttemptDurationSeconds = 0f)
        {
            return new LevelGenerationResult(
                true,
                level,
                GenerationFailureReason.None,
                stats,
                bestScore,
                bestAttemptNumber,
                bestAttemptDurationSeconds);
        }

        /// <summary>
        /// Создает неуспешный результат генерации.
        /// </summary>
        /// <param name="failureReason">Причина неуспеха.</param>
        /// <param name="stats">Собранная статистика попыток.</param>
        /// <param name="bestScore">Лучший найденный балл качества.</param>
        /// <returns>Неуспешный результат генерации.</returns>
        public static LevelGenerationResult Failed(
            GenerationFailureReason failureReason,
            AttemptStats stats,
            float bestScore,
            int bestAttemptNumber = 0,
            float bestAttemptDurationSeconds = 0f)
        {
            return new LevelGenerationResult(
                false,
                null,
                failureReason,
                stats,
                bestScore,
                bestAttemptNumber,
                bestAttemptDurationSeconds);
        }
    }
}
