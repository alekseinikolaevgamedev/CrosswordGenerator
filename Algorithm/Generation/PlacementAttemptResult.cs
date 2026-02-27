using System.Collections.Generic;
using App.Scripts.Features.Crosswords.Core;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Результат одной стратегии/серии попыток размещения слов.
    /// </summary>
    internal readonly struct PlacementAttemptResult
    {
        /// <summary>
        /// Создает результат попытки размещения.
        /// </summary>
        /// <param name="success">Признак успешного размещения.</param>
        /// <param name="words">Список размещенных слов для лучшего результата.</param>
        /// <param name="placedWordsMax">Максимум слов, которые удалось разместить по ходу поиска.</param>
        public PlacementAttemptResult(bool success, List<WordData> words, int placedWordsMax)
        {
            Success = success;
            Words = words;
            PlacedWordsMax = placedWordsMax;
        }

        /// <summary>Признак успешного размещения.</summary>
        public bool Success { get; }

        /// <summary>Список слов лучшей найденной раскладки.</summary>
        public List<WordData> Words { get; }

        /// <summary>Максимум слов, размещенных в ходе поиска.</summary>
        public int PlacedWordsMax { get; }
    }
}
