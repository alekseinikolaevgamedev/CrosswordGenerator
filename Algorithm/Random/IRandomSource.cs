namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Определяет источник случайных чисел для алгоритма генерации.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>
        /// Возвращает случайное число в диапазоне [minInclusive, maxExclusive).
        /// </summary>
        /// <param name="minInclusive">Нижняя граница, включительно.</param>
        /// <param name="maxExclusive">Верхняя граница, не включительно.</param>
        /// <returns>Случайное число в заданном диапазоне.</returns>
        int Range(int minInclusive, int maxExclusive);
    }
}
