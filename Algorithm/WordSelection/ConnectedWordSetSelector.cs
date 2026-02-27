using System.Collections.Generic;
using App.Scripts.Features.Crosswords.CrossWordGenerator.Models;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Оркестрирует подбор связанного набора слов для попытки генерации кроссворда.
    /// </summary>
    public class ConnectedWordSetSelector
    {
        private readonly IRandomSource _random;
        private readonly SeedSelector _seedSelector;
        private readonly WordCompositionFilter _compositionFilter;

        /// <summary>
        /// Создает селектор набора слов.
        /// </summary>
        /// <param name="random">Источник случайности для выбора опорных слов.</param>
        public ConnectedWordSetSelector(IRandomSource random)
        {
            _random = random ?? new UnityRandomSource();
            _seedSelector = new SeedSelector(_random);
            _compositionFilter = new WordCompositionFilter();
        }

        /// <summary>
        /// Выбирает связанный набор слов, удовлетворяющий ограничениям параметров генерации.
        /// </summary>
        /// <param name="options">Параметры генерации.</param>
        /// <param name="index">Индекс словаря.</param>
        /// <param name="deadlineTime">Время, после которого подбор должен быть прерван.</param>
        /// <param name="levelNumber">Номер уровня (не влияет на случайный выбор seed).</param>
        /// <param name="attemptNumber">Номер попытки (не влияет на случайный выбор seed).</param>
        /// <param name="selectedWords">Выбранный список слов при успехе.</param>
        /// <returns>Истина, если подходящий набор найден.</returns>
        public bool TrySelect(
            GenerationOptions options,
            WordDictionaryIndex index,
            float deadlineTime,
            int levelNumber,
            int attemptNumber,
            out string selectedSeed,
            out List<string> selectedWords)
        {
            selectedSeed = string.Empty;
            selectedWords = new List<string>();
            if (_seedSelector.TryBuildConstraints(options, out var constraints) is false)
                return false;

            var eligibleSeeds = new List<string>();
            for (int seedLength = constraints.SeedMaxLen; seedLength >= constraints.SeedMinLen; seedLength--)
            {
                if (Time.realtimeSinceStartup >= deadlineTime)
                    break;

                var seeds = _seedSelector.GetSeedsForLength(index, seedLength);
                foreach (var seed in seeds)
                {
                    if (Time.realtimeSinceStartup >= deadlineTime)
                        break;

                    if (seed.Length > constraints.MaxPatternLength)
                        continue;
                    if (seed.Length < constraints.MinLen || seed.Length > constraints.MaxLen)
                        continue;

                    eligibleSeeds.Add(seed);
                }
            }

            if (eligibleSeeds.Count == 0)
                return false;

            int selectedSeedIndex = _random.Range(0, eligibleSeeds.Count);
            selectedSeed = eligibleSeeds[selectedSeedIndex];
            var selectedPattern = _compositionFilter.BuildCounts(selectedSeed);
            var candidatesForSeed = _compositionFilter.FindComposableCandidates(index, selectedPattern, constraints.MinLen, constraints.MaxLen);
            if (candidatesForSeed.Contains(selectedSeed) is false)
                candidatesForSeed.Add(selectedSeed);

            selectedWords = candidatesForSeed;
            return selectedWords.Count > 0;
        }
    }
}
