using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Строит индексы словаря по длине слова и по наличию букв для ускорения отбора слов.
    /// </summary>
    public class WordDictionaryIndex
    {
        private readonly List<string> _allWords;
        private readonly Dictionary<int, List<string>> _byLength; 
        private readonly Dictionary<char, List<string>> _byLetter;

        /// <summary>
        /// Нормализует и индексирует входной набор слов.
        /// </summary>
        /// <param name="words">Исходная коллекция слов.</param>
        public WordDictionaryIndex(IEnumerable<string> words)
        {
            _allWords = new List<string>();
            _byLength = new Dictionary<int, List<string>>();
            _byLetter = new Dictionary<char, List<string>>();

            var uniqueWords = new HashSet<string>();
            foreach (var raw in words)
            {
                var word = Normalize(raw);
                if (word.Length < 2)
                    continue;

                if (uniqueWords.Add(word) is false)
                    continue;

                _allWords.Add(word);

                if (_byLength.TryGetValue(word.Length, out var byLen) is false)
                {
                    byLen = new List<string>();
                    _byLength[word.Length] = byLen;
                }
                byLen.Add(word);

                var uniqueLetters = new HashSet<char>(word);
                foreach (var letter in uniqueLetters)
                {
                    if (_byLetter.TryGetValue(letter, out var byChar) is false)
                    {
                        byChar = new List<string>();
                        _byLetter[letter] = byChar;
                    }
                    byChar.Add(word);
                }
            }
        }
        
        


        public IReadOnlyList<string> AllWords => _allWords;

        /// <summary>
        /// Возвращает слова заданной длины.
        /// </summary>
        /// <param name="length">Длина слова.</param>
        /// <returns>Список слов подходящей длины.</returns>
        public IReadOnlyList<string> GetByLength(int length) 
        {
            return _byLength.TryGetValue(length, out var list) ? list : System.Array.Empty<string>();
        }

        /// <summary>
        /// Возвращает слова, содержащие указанную букву.
        /// </summary>
        /// <param name="letter">Искомая буква.</param>
        /// <returns>Список слов, где присутствует буква.</returns>
        public IReadOnlyList<string> GetByLetter(char letter) 
        {
            return _byLetter.TryGetValue(letter, out var list) ? list : System.Array.Empty<string>();
        }

        /// <summary>
        /// Приводит слово к каноническому виду: верхний регистр, замена Ё на Е, фильтр кириллицы.
        /// </summary>
        /// <param name="source">Исходная строка.</param>
        /// <returns>Нормализованное слово или пустая строка.</returns>
        public static string Normalize(string source) 
        {
            if (string.IsNullOrWhiteSpace(source))
                return string.Empty;

            var trimmed = source.Trim().ToUpperInvariant().Replace('Ё', 'Е');
            var chars = new List<char>(trimmed.Length);
            foreach (var ch in trimmed)
            {
                if (ch >= 'А' && ch <= 'Я')
                    chars.Add(ch);
            }

            return chars.Count == 0 ? string.Empty : new string(chars.ToArray());
        }
    }
}
