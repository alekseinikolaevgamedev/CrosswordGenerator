using System;
using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Ранжирует кандидаты размещения по набору подключенных эвристик.
    /// </summary>
    internal sealed class PlacementCandidateScorer
    {
        private readonly PlacementGridState _state;
        private readonly List<IPlacementHeuristic> _heuristics;
        private readonly IFirstWordPlacementHeuristic _firstWordHeuristic;

        /// <summary>
        /// Создает скорер кандидатов и подключает набор активных эвристик.
        /// </summary>
        /// <param name="state">Состояние текущей сетки.</param>
        /// <param name="weights">Веса эвристик генератора.</param>
        public PlacementCandidateScorer(PlacementGridState state, GeneratorHeuristicWeights weights)
        {
            _state = state;
            _heuristics = new List<IPlacementHeuristic>(3)
            {
                new IntersectionsPlacementHeuristic(weights.Intersections),
                new DirectionBalancePlacementHeuristic(weights.DirectionBalance),
                new DensityPlacementHeuristic(weights.Density)
            };
            _firstWordHeuristic = new CenterBiasFirstWordHeuristic(state, weights);
        }

        /// <summary>
        /// Применяет эвристику первого слова (центрирование), если она активна.
        /// </summary>
        /// <param name="candidates">Кандидаты размещения первого слова.</param>
        /// <param name="word">Размещаемое слово.</param>
        public void ApplyFirstWordCenterBias(List<PlacementCandidate> candidates, string word)
        {
            if (_firstWordHeuristic.IsEnabled is false)
                return;

            _firstWordHeuristic.Apply(candidates, word);
        }

        /// <summary>
        /// Сортирует кандидаты по суммарному score подключенных эвристик.
        /// </summary>
        /// <param name="candidates">Кандидаты размещения текущего слова.</param>
        /// <param name="word">Размещаемое слово.</param>
        /// <param name="wordIndex">Индекс слова в глубине поиска.</param>
        public void PrioritizeIntersectionsDirectionAndDensity(List<PlacementCandidate> candidates, string word, int wordIndex)
        {
            if (candidates.Count <= 1 || wordIndex <= 0 || string.IsNullOrEmpty(word))
                return;

            bool hasEnabledHeuristics = false;
            for (int i = 0; i < _heuristics.Count; i++)
            {
                if (_heuristics[i].IsEnabled is false)
                    continue;

                hasEnabledHeuristics = true;
                break;
            }

            if (hasEnabledHeuristics is false)
                return;

            bool preferVertical = ShouldPreferVerticalDirection();
            GetCurrentOccupiedBounds(out int minRow, out int maxRow, out int minCol, out int maxCol, out int occupiedCount);

            candidates.Sort((a, b) =>
            {
                float scoreA = ScoreCandidate(a, word, preferVertical, minRow, maxRow, minCol, maxCol, occupiedCount);
                float scoreB = ScoreCandidate(b, word, preferVertical, minRow, maxRow, minCol, maxCol, occupiedCount);
                return scoreB.CompareTo(scoreA);
            });
        }

        private bool ShouldPreferVerticalDirection()
        {
            int horizontalCells = 0;
            int verticalCells = 0;
            var placements = _state.Placements;
            for (int i = 0; i < placements.Count; i++)
            {
                int len = placements[i].Word != null ? placements[i].Word.Length : 0;
                if (placements[i].IsVertical)
                    verticalCells += len;
                else
                    horizontalCells += len;
            }

            return verticalCells < horizontalCells;
        }

        private float ScoreCandidate(
            PlacementCandidate candidate,
            string word,
            bool preferVertical,
            int currentMinRow,
            int currentMaxRow,
            int currentMinCol,
            int currentMaxCol,
            int currentOccupiedCount)
        {
            var context = new PlacementHeuristicContext(
                _state,
                candidate,
                word,
                preferVertical,
                currentMinRow,
                currentMaxRow,
                currentMinCol,
                currentMaxCol,
                currentOccupiedCount);

            float score = 0f;
            for (int i = 0; i < _heuristics.Count; i++)
            {
                var heuristic = _heuristics[i];
                if (heuristic.IsEnabled is false)
                    continue;

                score += heuristic.Score(in context);
            }

            return score;
        }

        private void GetCurrentOccupiedBounds(
            out int minRow,
            out int maxRow,
            out int minCol,
            out int maxCol,
            out int occupiedCount)
        {
            minRow = -1;
            maxRow = -1;
            minCol = -1;
            maxCol = -1;
            occupiedCount = 0;

            for (int row = 0; row < _state.GridHeight; row++)
            for (int col = 0; col < _state.GridWidth; col++)
            {
                if (_state.GetCell(row, col).Letter == '\0')
                    continue;

                occupiedCount++;
                if (minRow < 0 || row < minRow)
                    minRow = row;
                if (maxRow < 0 || row > maxRow)
                    maxRow = row;
                if (minCol < 0 || col < minCol)
                    minCol = col;
                if (maxCol < 0 || col > maxCol)
                    maxCol = col;
            }
        }
    }
}
