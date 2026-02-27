using System.Collections.Generic;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Строит последовательности backoff для количества и порядка слов.
    /// </summary>
    internal static class PlacementBackoffPlanner
    {
        /// <summary>
        /// Строит порядок количества слов для попыток backoff.
        /// </summary>
        /// <param name="startCount">Максимум слов для первой попытки.</param>
        /// <param name="minWordsRequired">Минимально допустимое число слов.</param>
        /// <returns>Последовательность размеров набора для попыток размещения.</returns>
        public static List<int> BuildCountBackoffSequence(int startCount, int minWordsRequired)
        {
            var sequence = new List<int>(Mathf.Max(1, startCount - minWordsRequired + 1));
            sequence.Add(startCount);

            if (minWordsRequired < startCount)
                sequence.Add(minWordsRequired);

            for (int count = startCount - 1; count >= minWordsRequired; count--)
            {
                if (count == minWordsRequired)
                    continue;

                sequence.Add(count);
            }

            return sequence;
        }

        /// <summary>
        /// Строит порядок слов: длинные в приоритете, но длины чередуются по проходам.
        /// </summary>
        /// <param name="selectedWords">Выбранные слова.</param>
        /// <param name="minWordLength">Минимальная разрешенная длина слова.</param>
        /// <returns>Список слов в порядке для backoff-размещения.</returns>
        public static List<string> BuildBackoffOrderByLength(List<string> selectedWords, int minWordLength)
        {
            var buckets = new Dictionary<int, List<string>>();
            int maxLen = 0;
            int minLen = int.MaxValue;
            int minAllowedLength = Mathf.Max(2, minWordLength);
            for (int i = 0; i < selectedWords.Count; i++)
            {
                string word = selectedWords[i];
                if (string.IsNullOrEmpty(word) || word.Length < minAllowedLength)
                    continue;

                if (buckets.TryGetValue(word.Length, out var byLength) is false)
                {
                    byLength = new List<string>();
                    buckets[word.Length] = byLength;
                }

                byLength.Add(word);
                if (word.Length > maxLen)
                    maxLen = word.Length;
                if (word.Length < minLen)
                    minLen = word.Length;
            }

            if (buckets.Count == 0)
                return new List<string>();

            var nextIndexByLength = new Dictionary<int, int>(buckets.Count);
            foreach (var pair in buckets)
                nextIndexByLength[pair.Key] = 0;

            var ordered = new List<string>(selectedWords.Count);
            bool addedInPass = true;
            while (addedInPass)
            {
                addedInPass = false;
                for (int len = maxLen; len >= minLen; len--)
                {
                    if (buckets.TryGetValue(len, out var bucket) is false)
                        continue;

                    int idx = nextIndexByLength[len];
                    if (idx >= bucket.Count)
                        continue;

                    ordered.Add(bucket[idx]);
                    nextIndexByLength[len] = idx + 1;
                    addedInPass = true;
                }
            }

            return ordered;
        }
    }
}
