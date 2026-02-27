using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Контракт эвристики, которая обрабатывает кандидаты для первого слова.
    /// </summary>
    internal interface IFirstWordPlacementHeuristic
    {
        /// <summary>
        /// Показывает, активна ли эвристика при текущих весах.
        /// </summary>
        bool IsEnabled { get; }

        /// <summary>
        /// Применяет фильтрацию/приоритизацию к списку кандидатов первого слова.
        /// </summary>
        /// <param name="candidates">Кандидаты размещения первого слова.</param>
        /// <param name="word">Размещаемое слово.</param>
        void Apply(List<PlacementCandidate> candidates, string word);
    }
}
