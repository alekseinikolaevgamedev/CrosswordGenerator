using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Источник случайности на базе UnityEngine.Random.
    /// </summary>
    public sealed class UnityRandomSource : IRandomSource
    {
        /// <summary>
        /// Возвращает случайное число в диапазоне [minInclusive, maxExclusive).
        /// </summary>
        /// <param name="minInclusive">Нижняя граница, включительно.</param>
        /// <param name="maxExclusive">Верхняя граница, не включительно.</param>
        /// <returns>Случайное число.</returns>
        public int Range(int minInclusive, int maxExclusive)
        {
            return Random.Range(minInclusive, maxExclusive);
        }
    }
}
