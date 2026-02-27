namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Контракт эвристики, которая начисляет оценку кандидату размещения.
    /// </summary>
    internal interface IPlacementHeuristic
    {
        /// <summary>
        /// Показывает, активна ли эвристика при текущих весах.
        /// </summary>
        bool IsEnabled { get; }

        /// <summary>
        /// Возвращает вклад эвристики в итоговый score кандидата.
        /// </summary>
        /// <param name="context">Контекст текущего кандидата и состояния поля.</param>
        /// <returns>Значение вклада в общий score.</returns>
        float Score(in PlacementHeuristicContext context);
    }
}
