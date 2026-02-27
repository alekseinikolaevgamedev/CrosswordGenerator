using System.Collections.Generic;
using App.Scripts.Features.Crosswords.Core;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Фасад размещения слов на поле с использованием поиска с возвратом.
    /// </summary>
    public class BacktrackingPlacementEngine
    {
        private readonly PlacementGridState _state;
        private readonly PlacementSearchEngine _searchEngine;
        public int LastMaxPlacedWords { get; private set; }

        /// <summary>
        /// Создает движок размещения и инициализирует его внутренние компоненты.
        /// </summary>
        /// <param name="random">Источник случайности.</param>
        /// <param name="profile">Профиль ограничений поиска.</param>
        /// <param name="heuristicWeights">Веса эвристик генератора.</param>
        public BacktrackingPlacementEngine(IRandomSource random, GeneratorExecutionProfile profile, GeneratorHeuristicWeights heuristicWeights)
        {
            var profileValue = profile ?? new GeneratorExecutionProfile();
            profileValue.Validate();
            var randomSource = random ?? new UnityRandomSource();

            _state = new PlacementGridState();
            var candidateBuilder = new PlacementCandidateBuilder(_state, randomSource, heuristicWeights);
            var rulesValidator = new PlacementRulesValidator(_state);
            var applier = new PlacementApplier(_state);
            _searchEngine = new PlacementSearchEngine(_state, candidateBuilder, rulesValidator, applier, profileValue);
        }

        /// <summary>
        /// Пытается разместить все переданные слова на поле.
        /// </summary>
        /// <param name="size">Размер поля.</param>
        /// <param name="words">Слова для размещения.</param>
        /// <param name="resultWords">Результат размещения.</param>
        /// <returns>Истина, если размещение удалось.</returns>
        public bool TryPlace(Vector2Int size, List<string> words, out List<WordData> resultWords)
        {
            int limit = words != null ? words.Count : 0;
            return TryPlace(size, words, limit, 2, PlacementSymmetryAxis.None, out resultWords);
        }

        /// <summary>
        /// Пытается разместить ограниченное число слов на поле.
        /// </summary>
        /// <param name="size">Размер поля.</param>
        /// <param name="words">Слова для размещения.</param>
        /// <param name="wordLimit">Максимальное число слов из начала списка.</param>
        /// <param name="minWordLength">Минимально разрешенная длина слова.</param>
        /// <param name="resultWords">Результат размещения.</param>
        /// <returns>Истина, если размещение удалось.</returns>
        public bool TryPlace(Vector2Int size,
            List<string> words,
            int wordLimit,
            int minWordLength,
            PlacementSymmetryAxis symmetryAxis,
            out List<WordData> resultWords)
        {
            resultWords = new List<WordData>();
            LastMaxPlacedWords = 0;
            if (_state.Initialize(size, words, wordLimit, minWordLength, symmetryAxis) is false)
                return false;

            if (_searchEngine.TrySearch() is false)
            {
                LastMaxPlacedWords = _searchEngine.MaxPlacedWords;
                return false;
            }

            LastMaxPlacedWords = _searchEngine.MaxPlacedWords;

            var placements = _state.Placements;
            resultWords = new List<WordData>(placements.Count);
            for (int i = 0; i < placements.Count; i++)
            {
                var p = placements[i];
                resultWords.Add(new WordData
                {
                    word = p.Word,
                    gridIndex = p.Row * _state.GridWidth + p.Col,
                    isVertical = p.IsVertical
                });
            }

            return true;
        }
    }
}
