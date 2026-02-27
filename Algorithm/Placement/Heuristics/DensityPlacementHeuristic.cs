using System;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Оценивает, насколько плотной станет компоновка после размещения кандидата.
    /// </summary>
    internal sealed class DensityPlacementHeuristic : IPlacementHeuristic
    {
        private readonly float _weight;

        /// <summary>
        /// Создает эвристику плотности.
        /// </summary>
        /// <param name="weight">Вес эвристики.</param>
        public DensityPlacementHeuristic(float weight)
        {
            _weight = weight;
        }

        public bool IsEnabled => _weight > 0f;

        /// <summary>
        /// Возвращает вклад по ожидаемой плотности поля после размещения.
        /// </summary>
        /// <param name="context">Контекст кандидата.</param>
        /// <returns>Вклад эвристики в score.</returns>
        public float Score(in PlacementHeuristicContext context)
        {
            var candidate = context.Candidate;
            string word = context.Word;

            GetPlacementBounds(candidate, word.Length, out int placementMinRow, out int placementMaxRow, out int placementMinCol, out int placementMaxCol);

            int minRow = context.CurrentMinRow < 0 ? placementMinRow : Math.Min(context.CurrentMinRow, placementMinRow);
            int maxRow = context.CurrentMaxRow < 0 ? placementMaxRow : Math.Max(context.CurrentMaxRow, placementMaxRow);
            int minCol = context.CurrentMinCol < 0 ? placementMinCol : Math.Min(context.CurrentMinCol, placementMinCol);
            int maxCol = context.CurrentMaxCol < 0 ? placementMaxCol : Math.Max(context.CurrentMaxCol, placementMaxCol);

            int area = (maxRow - minRow + 1) * (maxCol - minCol + 1);
            if (area <= 0)
                return 0f;

            int newlyFilled = EstimateNewFilledCells(context.State, candidate, word);
            int occupiedAfter = context.CurrentOccupiedCount + newlyFilled;
            if (occupiedAfter <= 0)
                return 0f;

            float density = (float)occupiedAfter / area;
            return density * _weight;
        }

        private static int EstimateNewFilledCells(PlacementGridState state, PlacementCandidate candidate, string word)
        {
            int newlyFilled = 0;
            for (int i = 0; i < word.Length; i++)
            {
                int row = candidate.Row + (candidate.IsVertical ? i : 0);
                int col = candidate.Col + (candidate.IsVertical ? 0 : i);
                if (state.GetCell(row, col).Letter == '\0')
                    newlyFilled++;
            }

            return newlyFilled;
        }

        private static void GetPlacementBounds(
            PlacementCandidate candidate,
            int wordLength,
            out int minRow,
            out int maxRow,
            out int minCol,
            out int maxCol)
        {
            minRow = candidate.Row;
            minCol = candidate.Col;
            maxRow = candidate.IsVertical ? candidate.Row + wordLength - 1 : candidate.Row;
            maxCol = candidate.IsVertical ? candidate.Col : candidate.Col + wordLength - 1;
        }
    }
}
