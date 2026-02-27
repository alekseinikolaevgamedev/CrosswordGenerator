namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Добавляет бонус кандидатам в предпочтительном направлении (вертикаль/горизонталь).
    /// </summary>
    internal sealed class DirectionBalancePlacementHeuristic : IPlacementHeuristic
    {
        private readonly float _weight;

        /// <summary>
        /// Создает эвристику баланса направлений.
        /// </summary>
        /// <param name="weight">Вес эвристики.</param>
        public DirectionBalancePlacementHeuristic(float weight)
        {
            _weight = weight;
        }

        public bool IsEnabled => _weight > 0f;

        /// <summary>
        /// Возвращает вес, если направление кандидата совпадает с предпочтительным.
        /// </summary>
        /// <param name="context">Контекст кандидата.</param>
        /// <returns>Вклад эвристики в score.</returns>
        public float Score(in PlacementHeuristicContext context)
        {
            if (context.Candidate.IsVertical == context.PreferVertical)
                return _weight;

            return 0f;
        }
    }
}
