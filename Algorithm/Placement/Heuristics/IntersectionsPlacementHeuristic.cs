namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Начисляет score за количество пересечений, которые образует кандидат.
    /// </summary>
    internal sealed class IntersectionsPlacementHeuristic : IPlacementHeuristic
    {
        private readonly float _weight;

        /// <summary>
        /// Создает эвристику пересечений.
        /// </summary>
        /// <param name="weight">Вес эвристики.</param>
        public IntersectionsPlacementHeuristic(float weight)
        {
            _weight = weight;
        }

        public bool IsEnabled => _weight > 0f;

        /// <summary>
        /// Вычисляет вклад по числу валидных пересечений кандидата.
        /// </summary>
        /// <param name="context">Контекст кандидата.</param>
        /// <returns>Вклад эвристики в score.</returns>
        public float Score(in PlacementHeuristicContext context)
        {
            int intersections = 0;
            string word = context.Word;
            var candidate = context.Candidate;
            var state = context.State;
            for (int i = 0; i < word.Length; i++)
            {
                int row = candidate.Row + (candidate.IsVertical ? i : 0);
                int col = candidate.Col + (candidate.IsVertical ? 0 : i);
                var cell = state.GetCell(row, col);
                if (cell.Letter == '\0')
                    continue;

                if (cell.Letter != word[i])
                    continue;

                bool hasOppositeWord = candidate.IsVertical
                    ? cell.HorizontalWord >= 0
                    : cell.VerticalWord >= 0;
                if (hasOppositeWord)
                    intersections++;
            }

            return intersections * _weight;
        }
    }
}
