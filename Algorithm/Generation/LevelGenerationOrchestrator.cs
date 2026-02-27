using System.Threading;
using App.Scripts.Features.Crosswords.Core;
using App.Scripts.Features.Crosswords.CrossWordGenerator.Models;
using App.Scripts.Features.Crosswords.CrosswordQualityChecker;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Управляет попытками генерации одного уровня и собирает причины неудач.
    /// </summary>
    public sealed class LevelGenerationOrchestrator
    {
        private readonly ICrosswordQualityChecker _qualityChecker;
        private readonly WordDictionaryIndex _index;
        private readonly ConnectedWordSetSelector _selector;
        private readonly PlacementStrategyRunner _strategyRunner;
        private readonly GeneratorExecutionProfile _profile;

        /// <summary>
        /// Создает оркестратор генерации уровня.
        /// </summary>
        /// <param name="qualityChecker">Сервис оценки качества уровня.</param>
        /// <param name="index">Индекс словаря слов.</param>
        /// <param name="selector">Селектор связанного набора слов.</param>
        /// <param name="placementEngine">Движок размещения слов на поле.</param>
        /// <param name="profile">Профиль ограничений по времени и попыткам.</param>
        /// <param name="heuristicWeights">Веса эвристик генератора, извлеченные из настроек качества.</param>
        public LevelGenerationOrchestrator(
            ICrosswordQualityChecker qualityChecker,
            WordDictionaryIndex index,
            ConnectedWordSetSelector selector,
            BacktrackingPlacementEngine placementEngine,
            GeneratorExecutionProfile profile,
            GeneratorHeuristicWeights heuristicWeights)
        {
            _qualityChecker = qualityChecker;
            _index = index;
            _selector = selector;
            _profile = profile ?? new GeneratorExecutionProfile();
            _profile.Validate();
            _strategyRunner = new PlacementStrategyRunner(placementEngine, _profile, heuristicWeights);
        }

        /// <summary>
        /// Пытается сгенерировать один уровень в рамках лимитов профиля.
        /// </summary>
        /// <param name="options">Параметры генерации.</param>
        /// <param name="levelNumber">Порядковый номер уровня.</param>
        /// <param name="token">Токен отмены асинхронной работы.</param>
        /// <returns>Успешный или неуспешный результат генерации уровня.</returns>
        public async UniTask<LevelGenerationResult> TryGenerateLevel(GenerationOptions options, int levelNumber, CancellationToken token)
        {
            int minWordsRequired = Mathf.Max(2, options.WordCount.min);
            int maxWordsAllowed = Mathf.Max(minWordsRequired, options.WordCount.max);
            float desiredQuality = Mathf.Max(0f, options.DesiredLevelQuality);
            float bestAnyScore = float.MinValue;
            LevelCrosswordData bestAny = null;
            int bestAnyAttemptNumber = 0;
            float bestAnyAttemptDurationSeconds = 0f;
            float bestQualifiedScore = float.MinValue;
            LevelCrosswordData bestQualified = null;
            int bestQualifiedAttemptNumber = 0;
            float bestQualifiedAttemptDurationSeconds = 0f;
            var size = new Vector2Int(Mathf.Max(1, options.FieldSize.x), Mathf.Max(1, options.FieldSize.y));
            var stats = new AttemptStats();
            for (int attempt = 0; attempt < _profile.MaxAttemptsPerLevel; attempt++)
            {
                try
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, token);
                    Debug.Log($"Уровень {levelNumber}, вариант {attempt + 1}");
                    float attemptStartTime = Time.realtimeSinceStartup;

                    if (_selector.TrySelect(
                            options,
                            _index,
                            float.PositiveInfinity,
                            levelNumber,
                            attempt + 1,
                            out var selectedSeed,
                            out var selectedWords) is false)
                    {
                        stats.Increment(GenerationFailureReason.NoWordSet);
                        continue;
                    }

                    int minWordLength = Mathf.Max(2, options.WordCharCount.min);
                    var placementResult = await _strategyRunner.TryPlaceBySymmetryStrategy(
                        size,
                        selectedWords,
                        minWordsRequired,
                        maxWordsAllowed,
                        minWordLength,
                        levelNumber,
                        attempt + 1,
                        token);
                    if (placementResult.Success is false)
                    {
                        stats.RegisterPlacedWords(placementResult.PlacedWordsMax, selectedSeed);
                        stats.Increment(GenerationFailureReason.PlacementFailed);
                        continue;
                    }

                    var candidate = new LevelCrosswordData
                    {
                        id = $"level_{levelNumber:00}",
                        size = size,
                        words = placementResult.Words
                    };

                    float score = _qualityChecker != null ? _qualityChecker.GetMark(candidate) : 0f;
                    float attemptDurationSeconds = Time.realtimeSinceStartup - attemptStartTime;

                    if (IsCandidateBetter(candidate, score, bestAny, bestAnyScore))
                    {
                        bestAny = candidate;
                        bestAnyScore = score;
                        bestAnyAttemptNumber = attempt + 1;
                        bestAnyAttemptDurationSeconds = attemptDurationSeconds;
                    }

                    if (desiredQuality <= 0f)
                        continue;

                    if (score >= desiredQuality)
                    {
                        if (IsCandidateBetter(candidate, score, bestQualified, bestQualifiedScore))
                        {
                            bestQualified = candidate;
                            bestQualifiedScore = score;
                            bestQualifiedAttemptNumber = attempt + 1;
                            bestQualifiedAttemptDurationSeconds = attemptDurationSeconds;
                        }
                    }
                    else
                    {
                        stats.Increment(GenerationFailureReason.QualityTooLow);
                    }
                }
                catch
                {
                    stats.Increment(GenerationFailureReason.UnexpectedException);
                }
            }

            if (desiredQuality > 0f)
            {
                if (bestQualified != null)
                    return LevelGenerationResult.Success(
                        bestQualified,
                        stats,
                        bestQualifiedScore,
                        bestQualifiedAttemptNumber,
                        bestQualifiedAttemptDurationSeconds);
                if (bestAny != null)
                    return LevelGenerationResult.Failed(
                        GenerationFailureReason.QualityTooLow,
                        stats,
                        bestAnyScore,
                        bestAnyAttemptNumber,
                        bestAnyAttemptDurationSeconds);
                return LevelGenerationResult.Failed(GenerationFailureReason.AttemptsExhausted, stats, bestAnyScore, 0, 0f);
            }

            if (bestAny != null)
                return LevelGenerationResult.Success(
                    bestAny,
                    stats,
                    bestAnyScore,
                    bestAnyAttemptNumber,
                    bestAnyAttemptDurationSeconds);

            return LevelGenerationResult.Failed(GenerationFailureReason.AttemptsExhausted, stats, bestAnyScore, 0, 0f);
        }

        /// <summary>
        /// Сравнивает кандидатов и определяет, какой результат генерации лучше.
        /// Приоритет: сначала количество слов, затем оценка качества.
        /// При равенстве метрик используется случайный tie-break для разнообразия результатов.
        /// </summary>
        /// <param name="candidate">Новый кандидат на лучший результат.</param>
        /// <param name="candidateScore">Оценка качества нового кандидата.</param>
        /// <param name="currentBest">Текущий лучший кандидат.</param>
        /// <param name="currentBestScore">Оценка качества текущего лучшего кандидата.</param>
        /// <returns>Истина, если новый кандидат лучше текущего лучшего.</returns>
        private static bool IsCandidateBetter(LevelCrosswordData candidate, float candidateScore, LevelCrosswordData currentBest, float currentBestScore)
        {
            const float scoreEpsilon = 0.0001f;

            if (candidate == null)
                return false;
            if (currentBest == null)
                return true;

            int candidateWords = candidate.words != null ? candidate.words.Count : 0;
            int currentWords = currentBest.words != null ? currentBest.words.Count : 0;
            if (candidateWords != currentWords)
                return candidateWords > currentWords;

            if (candidateScore > currentBestScore + scoreEpsilon)
                return true;
            if (currentBestScore > candidateScore + scoreEpsilon)
                return false;

            return Random.value >= 0.5f;
        }
    }
}
