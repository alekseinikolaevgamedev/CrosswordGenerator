using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Фильтрует слова по возможности составления из букв опорного слова.
    /// </summary>
    internal sealed class WordCompositionFilter
    {
        /// <summary>
        /// Находит слова, которые можно составить из заданного мультимножества букв.
        /// </summary>
        /// <param name="index">Индекс словаря.</param>
        /// <param name="patternCounts">Количество доступных букв.</param>
        /// <param name="minLen">Минимальная длина слова.</param>
        /// <param name="maxLen">Максимальная длина слова.</param>
        /// <returns>Список подходящих слов.</returns>
        public List<string> FindComposableCandidates(WordDictionaryIndex index, Dictionary<char, int> patternCounts, int minLen, int maxLen)
        {
            var bag = new HashSet<string>();
            foreach (var letter in patternCounts.Keys)
            {
                var wordsWithLetter = index.GetByLetter(letter);
                foreach (var word in wordsWithLetter)
                    bag.Add(word);
            }

            var result = new List<string>();
            foreach (var word in bag)
            {
                if (word.Length < minLen || word.Length > maxLen)
                    continue;

                if (CanComposeByCounts(word, patternCounts))
                    result.Add(word);
            }

            return result;
        }

        /// <summary>
        /// Строит карту количества символов в слове.
        /// </summary>
        /// <param name="word">Слово для анализа.</param>
        /// <returns>Карта "буква -> количество".</returns>
        public Dictionary<char, int> BuildCounts(string word)
        {
            var counts = new Dictionary<char, int>();
            foreach (var ch in word)
            {
                counts.TryGetValue(ch, out int value);
                counts[ch] = value + 1;
            }

            return counts;
        }

        /// <summary>
        /// Проверяет, что слово можно составить из заданных количеств букв.
        /// </summary>
        /// <param name="word">Проверяемое слово.</param>
        /// <param name="patternCounts">Количество доступных букв.</param>
        /// <returns>Истина, если слово составимо.</returns>
        private static bool CanComposeByCounts(string word, Dictionary<char, int> patternCounts)
        {
            if (string.IsNullOrEmpty(word) || patternCounts == null || patternCounts.Count == 0)
                return false;

            var used = new Dictionary<char, int>();
            foreach (var ch in word)
            {
                if (patternCounts.TryGetValue(ch, out int maxCount) is false)
                    return false;

                used.TryGetValue(ch, out int usedCount);
                usedCount++;
                if (usedCount > maxCount)
                    return false;

                used[ch] = usedCount;
            }

            return true;
        }
    }
}
