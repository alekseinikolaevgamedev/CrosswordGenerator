using System.Collections.Generic;
using App.Scripts.Features.Crosswords.CrossWordGenerator.Models;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Содержит ограничения, рассчитанные из параметров генерации для выбора опорных слов.
    /// </summary>
    internal readonly struct SeedSelectionConstraints
    {
        public readonly int MinWords;
        public readonly int MaxWords;
        public readonly int MinLen;
        public readonly int MaxLen;
        public readonly int SeedMinLen;
        public readonly int SeedMaxLen;
        public readonly int MaxPatternLength;

        /// <summary>
        /// Создает набор ограничений выбора опорных слов.
        /// </summary>
        /// <param name="minWords">Минимальное количество слов.</param>
        /// <param name="maxWords">Максимальное количество слов.</param>
        /// <param name="minLen">Минимальная длина слова.</param>
        /// <param name="maxLen">Максимальная длина слова.</param>
        /// <param name="seedMinLen">Минимальная длина опорного слова.</param>
        /// <param name="seedMaxLen">Максимальная длина опорного слова.</param>
        /// <param name="maxPatternLength">Максимальная длина паттерна ввода (с учетом повторяющихся букв).</param>
        public SeedSelectionConstraints(
            int minWords,
            int maxWords,
            int minLen,
            int maxLen,
            int seedMinLen,
            int seedMaxLen,
            int maxPatternLength)
        {
            MinWords = minWords;
            MaxWords = maxWords;
            MinLen = minLen;
            MaxLen = maxLen;
            SeedMinLen = seedMinLen;
            SeedMaxLen = seedMaxLen;
            MaxPatternLength = maxPatternLength;
        }
    }

    /// <summary>
    /// Выбирает и перемешивает кандидаты опорных слов по длине и ограничениям генерации.
    /// </summary>
    internal sealed class SeedSelector
    {
        private readonly IRandomSource _random;

        /// <summary>
        /// Создает компонент выбора опорных слов.
        /// </summary>
        /// <param name="random">Источник случайности.</param>
        public SeedSelector(IRandomSource random)
        {
            _random = random;
        }

        /// <summary>
        /// Вычисляет ограничения выбора опорных слов из параметров генерации.
        /// </summary>
        /// <param name="options">Параметры генерации.</param>
        /// <param name="constraints">Вычисленные ограничения.</param>
        /// <returns>Истина, если диапазоны ограничений корректны.</returns>
        public bool TryBuildConstraints(GenerationOptions options, out SeedSelectionConstraints constraints)
        {
            int minWords = Mathf.Max(2, options.WordCount.min);
            int maxWords = Mathf.Max(minWords, options.WordCount.max);

            int minLen = Mathf.Max(2, options.WordCharCount.min);
            int maxLen = Mathf.Max(minLen, options.WordCharCount.max);
            int maxByGrid = Mathf.Max(2, Mathf.Max(options.FieldSize.x, options.FieldSize.y));
            maxLen = Mathf.Min(maxLen, maxByGrid);
            minLen = Mathf.Clamp(minLen, 2, maxLen);
            // Опорное слово не должно быть длиннее максимально разрешенной длины слова.
            int seedMaxLen = maxLen;
            int seedMinLen = Mathf.Max(2, minLen);
            int maxPatternLength = Mathf.Max(1, options.MaxInputCharCount);

            constraints = new SeedSelectionConstraints(
                minWords,
                maxWords,
                minLen,
                maxLen,
                seedMinLen,
                seedMaxLen,
                maxPatternLength);

            return minLen <= maxLen;
        }

        /// <summary>
        /// Возвращает перемешанный список опорных слов заданной длины.
        /// </summary>
        /// <param name="index">Индекс словаря.</param>
        /// <param name="seedLength">Требуемая длина опорного слова.</param>
        /// <returns>Список опорных слов.</returns>
        public List<string> GetSeedsForLength(WordDictionaryIndex index, int seedLength)
        {
            var seedSource = index.GetByLength(seedLength);
            var seeds = new List<string>(seedSource.Count);
            for (int i = 0; i < seedSource.Count; i++)
                seeds.Add(seedSource[i]);

            Shuffle(seeds);
            return seeds;
        }

        /// <summary>
        /// Перемешивает список методом Фишера-Йетса.
        /// </summary>
        /// <typeparam name="T">Тип элементов списка.</typeparam>
        /// <param name="list">Список для перемешивания.</param>
        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
