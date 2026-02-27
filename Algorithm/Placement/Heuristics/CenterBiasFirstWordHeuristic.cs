using System;
using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Оставляет кандидаты первого слова, чьи центры максимально близки к центру поля.
    /// </summary>
    internal sealed class CenterBiasFirstWordHeuristic : IFirstWordPlacementHeuristic
    {
        private readonly PlacementGridState _state;
        private readonly GeneratorHeuristicWeights _weights;

        /// <summary>
        /// Создает эвристику центрирования первого слова.
        /// </summary>
        /// <param name="state">Состояние текущей сетки.</param>
        /// <param name="weights">Веса эвристик генератора.</param>
        public CenterBiasFirstWordHeuristic(PlacementGridState state, GeneratorHeuristicWeights weights)
        {
            _state = state;
            _weights = weights;
        }

        public bool IsEnabled
        {
            get
            {
                return _weights.CenterBias > 0f;
            }
        }

        /// <summary>
        /// Фильтрует кандидаты, оставляя только те, что ближе всего к центру.
        /// </summary>
        /// <param name="candidates">Список кандидатов первого слова.</param>
        /// <param name="word">Размещаемое слово.</param>
        public void Apply(List<PlacementCandidate> candidates, string word)
        {
            if (candidates.Count == 0)
                return;

            float centerR = (_state.GridHeight - 1) * 0.5f;
            float centerC = (_state.GridWidth - 1) * 0.5f;
            int length = string.IsNullOrEmpty(word) ? 0 : word.Length;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < candidates.Count; i++)
            {
                float distance = GetWordCenterDistance(candidates[i], length, centerR, centerC);
                if (distance < bestDistance)
                    bestDistance = distance;
            }

            int writeIndex = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                float distance = GetWordCenterDistance(candidates[i], length, centerR, centerC);
                if (Math.Abs(distance - bestDistance) > 0.0001f)
                    continue;

                candidates[writeIndex++] = candidates[i];
            }

            if (writeIndex < candidates.Count)
                candidates.RemoveRange(writeIndex, candidates.Count - writeIndex);
        }

        private static float GetWordCenterDistance(PlacementCandidate candidate, int wordLength, float centerR, float centerC)
        {
            float half = wordLength > 0 ? (wordLength - 1) * 0.5f : 0f;
            float wordCenterR = candidate.Row + (candidate.IsVertical ? half : 0f);
            float wordCenterC = candidate.Col + (candidate.IsVertical ? 0f : half);
            return Math.Abs(wordCenterR - centerR) + Math.Abs(wordCenterC - centerC);
        }
    }
}
