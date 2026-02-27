using App.Scripts.Features.Crosswords.CrossWordGenerator.Models;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Вычисляет, как применять приоритет симметрии в стратегии генерации.
    /// </summary>
    internal sealed class SymmetryPriorityPolicy
    {
        /// <summary>
        /// Создает политику симметрии на основе весов эвристик.
        /// </summary>
        /// <param name="weights">Веса эвристик генератора.</param>
        public SymmetryPriorityPolicy(GeneratorHeuristicWeights weights)
        {
            _ = weights;
        }

        /// <summary>
        /// Определяет, нужно ли использовать симметрию и является ли она первичным приоритетом.
        /// В текущей стратегии симметрия всегда участвует в попытке размещения.
        /// </summary>
        /// <returns>Решение политики симметрии.</returns>
        public SymmetryPriorityDecision Evaluate()
        {
            bool useSymmetryStrategy = true;
            bool symmetryPrimary = true;
            return new SymmetryPriorityDecision(useSymmetryStrategy, symmetryPrimary);
        }

        /// <summary>
        /// Выбирает ось симметрии для текущей попытки генерации.
        /// </summary>
        /// <param name="size">Размер поля.</param>
        /// <param name="levelNumber">Номер уровня.</param>
        /// <param name="attemptNumber">Номер попытки.</param>
        /// <returns>Выбранная ось симметрии или <see cref="PlacementSymmetryAxis.None"/>.</returns>
        public PlacementSymmetryAxis SelectAxis(Vector2Int size, int levelNumber, int attemptNumber)
        {
            bool canVertical = size.x > 1;
            bool canHorizontal = size.y > 1;
            if (canVertical is false && canHorizontal is false)
                return PlacementSymmetryAxis.None;
            if (canVertical && canHorizontal)
            {
                int selector = (Mathf.Max(1, levelNumber) + Mathf.Max(1, attemptNumber)) & 1;
                return selector == 0 ? PlacementSymmetryAxis.Vertical : PlacementSymmetryAxis.Horizontal;
            }

            return canVertical ? PlacementSymmetryAxis.Vertical : PlacementSymmetryAxis.Horizontal;
        }
    }
}
