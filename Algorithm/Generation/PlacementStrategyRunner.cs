using System.Collections.Generic;
using System.Threading;
using App.Scripts.Features.Crosswords.Core;
using App.Scripts.Features.Crosswords.CrossWordGenerator.Models;
using App.Scripts.Features.Crosswords.CrosswordQualityChecker.Checkers;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Управляет выбором стратегии размещения (симметрия/обычный режим) и backoff-попытками.
    /// </summary>
    internal sealed class PlacementStrategyRunner
    {
        private static readonly QualityCheckerSymmetry SymmetryChecker = new QualityCheckerSymmetry();
        private readonly BacktrackingPlacementEngine _placementEngine;
        private readonly GeneratorExecutionProfile _profile;
        private readonly SymmetryPriorityPolicy _symmetryPriorityPolicy;

        /// <summary>
        /// Создает раннер стратегий размещения.
        /// </summary>
        /// <param name="placementEngine">Движок размещения слов.</param>
        /// <param name="profile">Профиль лимитов поиска.</param>
        /// <param name="heuristicWeights">Веса эвристик генератора.</param>
        public PlacementStrategyRunner(
            BacktrackingPlacementEngine placementEngine,
            GeneratorExecutionProfile profile,
            GeneratorHeuristicWeights heuristicWeights)
        {
            _placementEngine = placementEngine;
            _profile = profile;
            _symmetryPriorityPolicy = new SymmetryPriorityPolicy(heuristicWeights);
        }

        /// <summary>
        /// Выполняет размещение с учетом настройки приоритета симметрии и fallback-стратегий.
        /// </summary>
        /// <param name="size">Размер поля.</param>
        /// <param name="selectedWords">Список выбранных слов.</param>
        /// <param name="minWordsRequired">Минимально допустимое число слов.</param>
        /// <param name="minWordLength">Минимальная длина слова.</param>
        /// <param name="levelNumber">Номер уровня.</param>
        /// <param name="attemptNumber">Номер попытки.</param>
        /// <param name="token">Токен отмены.</param>
        /// <returns>Результат лучшей найденной попытки размещения.</returns>
        public async UniTask<PlacementAttemptResult> TryPlaceBySymmetryStrategy(
            Vector2Int size,
            List<string> selectedWords,
            int minWordsRequired,
            int maxWordsAllowed,
            int minWordLength,
            int levelNumber,
            int attemptNumber,
            CancellationToken token)
        {
            var symmetryDecision = _symmetryPriorityPolicy.Evaluate();
            bool useSymmetryStrategy = symmetryDecision.UseSymmetryStrategy;
            bool symmetryPrimary = symmetryDecision.IsSymmetryPrimary;

            if (useSymmetryStrategy &&
                size.x > 1 &&
                size.y > 1 &&
                size.x == size.y)
            {
                if (symmetryPrimary is false)
                {
                    var noSymmetryFirst = await TryPlaceWithBackoff(
                        size,
                        selectedWords,
                        minWordsRequired,
                        maxWordsAllowed,
                        minWordLength,
                        PlacementSymmetryAxis.None,
                        token);
                    if (noSymmetryFirst.Success)
                        return noSymmetryFirst;
                }

                var verticalResult = await TryPlaceWithBackoff(
                    size,
                    selectedWords,
                    minWordsRequired,
                    maxWordsAllowed,
                    minWordLength,
                    PlacementSymmetryAxis.Vertical,
                    token);
                var horizontalResult = await TryPlaceWithBackoff(
                    size,
                    selectedWords,
                    minWordsRequired,
                    maxWordsAllowed,
                    minWordLength,
                    PlacementSymmetryAxis.Horizontal,
                    token);

                var bestSymmetric = ChooseBetterPlacement(size, verticalResult, horizontalResult);
                if (bestSymmetric.Success)
                    return bestSymmetric;

                return await TryPlaceWithBackoff(
                    size,
                    selectedWords,
                    minWordsRequired,
                    maxWordsAllowed,
                    minWordLength,
                    PlacementSymmetryAxis.None,
                    token);
            }

            if (useSymmetryStrategy is false)
            {
                return await TryPlaceWithBackoff(
                    size,
                    selectedWords,
                    minWordsRequired,
                    maxWordsAllowed,
                    minWordLength,
                    PlacementSymmetryAxis.None,
                    token);
            }

            PlacementSymmetryAxis selectedAxis = _symmetryPriorityPolicy.SelectAxis(size, levelNumber, attemptNumber);
            if (symmetryPrimary is false)
            {
                var noSymmetryFirst = await TryPlaceWithBackoff(
                    size,
                    selectedWords,
                    minWordsRequired,
                    maxWordsAllowed,
                    minWordLength,
                    PlacementSymmetryAxis.None,
                    token);
                if (noSymmetryFirst.Success)
                    return noSymmetryFirst;
            }

            var primary = await TryPlaceWithBackoff(
                size,
                selectedWords,
                minWordsRequired,
                maxWordsAllowed,
                minWordLength,
                selectedAxis,
                token);
            if (primary.Success)
                return primary;

            return await TryPlaceWithBackoff(
                size,
                selectedWords,
                minWordsRequired,
                maxWordsAllowed,
                minWordLength,
                PlacementSymmetryAxis.None,
                token);
        }

        private async UniTask<PlacementAttemptResult> TryPlaceWithBackoff(
            Vector2Int size,
            List<string> selectedWords,
            int minWordsRequired,
            int maxWordsAllowed,
            int minWordLength,
            PlacementSymmetryAxis symmetryAxis,
            CancellationToken token)
        {
            int placedWordsMax = 0;
            int normalizedMinWords = Mathf.Max(2, minWordsRequired);
            int normalizedMaxWords = Mathf.Max(normalizedMinWords, maxWordsAllowed);
            if (selectedWords == null || selectedWords.Count < normalizedMinWords)
                return new PlacementAttemptResult(false, null, placedWordsMax);

            var backoffOrder = PlacementBackoffPlanner.BuildBackoffOrderByLength(selectedWords, minWordLength);
            if (backoffOrder.Count < normalizedMinWords)
                return new PlacementAttemptResult(false, null, placedWordsMax);

            int startCount = Mathf.Min(backoffOrder.Count, normalizedMaxWords);
            var countsToTry = PlacementBackoffPlanner.BuildCountBackoffSequence(startCount, normalizedMinWords);
            int bestCount = 0;
            List<WordData> bestWords = null;
            for (int i = 0; i < countsToTry.Count; i++)
            {
                int count = countsToTry[i];
                float searchStartTime = Time.realtimeSinceStartup;
                if (_placementEngine.TryPlace(size, backoffOrder, count, minWordLength, symmetryAxis, out var currentWords))
                {
                    placedWordsMax = Mathf.Max(placedWordsMax, _placementEngine.LastMaxPlacedWords);
                    if (count > bestCount)
                    {
                        bestCount = count;
                        bestWords = currentWords;
                    }

                    if (count >= startCount)
                        return new PlacementAttemptResult(true, currentWords, placedWordsMax);
                }
                else
                {
                    placedWordsMax = Mathf.Max(placedWordsMax, _placementEngine.LastMaxPlacedWords);
                }

                float searchElapsed = Time.realtimeSinceStartup - searchStartTime;
                if (searchElapsed >= _profile.MaxSearchTimeSeconds * 0.9f)
                    await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            if (bestWords != null)
                return new PlacementAttemptResult(true, bestWords, Mathf.Max(placedWordsMax, bestWords.Count));

            return new PlacementAttemptResult(false, null, placedWordsMax);
        }

        private static PlacementAttemptResult ChooseBetterPlacement(
            Vector2Int size,
            PlacementAttemptResult first,
            PlacementAttemptResult second)
        {
            if (first.Success && second.Success)
            {
                float firstSymmetry = GetSymmetryMark(size, first.Words);
                float secondSymmetry = GetSymmetryMark(size, second.Words);
                if (secondSymmetry > firstSymmetry)
                    return second;
                if (firstSymmetry > secondSymmetry)
                    return first;

                int firstCount = first.Words != null ? first.Words.Count : 0;
                int secondCount = second.Words != null ? second.Words.Count : 0;
                return secondCount > firstCount ? second : first;
            }

            if (first.Success)
                return first;
            if (second.Success)
                return second;

            return first.PlacedWordsMax >= second.PlacedWordsMax ? first : second;
        }

        private static float GetSymmetryMark(Vector2Int size, List<WordData> words)
        {
            if (words == null)
                return 0f;

            var probe = new LevelCrosswordData
            {
                id = "symmetry_probe",
                size = size,
                words = words
            };
            return SymmetryChecker.GetMark(probe);
        }
    }
}
