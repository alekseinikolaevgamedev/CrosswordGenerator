using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Копит статистику причин неудачных попыток генерации.
    /// </summary>
    public sealed class AttemptStats
    {
        private readonly Dictionary<GenerationFailureReason, int> _reasons = new Dictionary<GenerationFailureReason, int>();
        private int _maxPlacedWords;
        private string _seedAtMaxPlacedWords;

        /// <summary>
        /// Максимальное число слов, которое удалось одновременно разместить в неуспешных попытках.
        /// </summary>
        public int MaxPlacedWords => _maxPlacedWords;
        public string SeedAtMaxPlacedWords => _seedAtMaxPlacedWords;

        /// <summary>
        /// Увеличивает счетчик для указанной причины.
        /// </summary>
        /// <param name="reason">Причина отказа.</param>
        public void Increment(GenerationFailureReason reason)
        {
            if (reason == GenerationFailureReason.None)
                return;

            _reasons.TryGetValue(reason, out int count);
            _reasons[reason] = count + 1;
        }

        /// <summary>
        /// Фиксирует достигнутое число размещенных слов, сохраняя максимум.
        /// </summary>
        /// <param name="placedWordsCount">Число одновременно размещенных слов.</param>
        public void RegisterPlacedWords(int placedWordsCount, string seed)
        {
            if (placedWordsCount > _maxPlacedWords)
            {
                _maxPlacedWords = placedWordsCount;
                _seedAtMaxPlacedWords = seed;
            }
        }

        /// <summary>
        /// Преобразует статистику в компактную строку для логирования.
        /// </summary>
        /// <returns>Строка вида "Причина:Количество".</returns>
        public string ToCompactString()
        {
            if (_reasons.Count == 0)
                return "нет";

            var parts = new List<string>(_reasons.Count);
            foreach (var pair in _reasons)
                parts.Add($"{pair.Key.ToRussianString()}:{pair.Value}");

            return string.Join(", ", parts);
        }
    }
}
