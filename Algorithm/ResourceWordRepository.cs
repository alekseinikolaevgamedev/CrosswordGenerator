using System.Collections.Generic;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Загружает словарь слов из ресурсов проекта и подставляет резервный набор при отсутствии файла.
    /// </summary>
    public static class ResourceWordRepository
    {
        private const string ResourcePath = "LevelData/data";

        private static readonly string[] FallbackWords =
        {
            "КОТ", "ТОК", "РОТ", "РОК", "КИТ", "ТОРТ", "НОС", "СОН", "ЛЕС", "ДОМ",
            "МОСТ", "ОКНО", "РЕКА", "ГОРА", "ПОЛЕ", "СЛОВО", "ИГРА", "ПАРК"
        };

        /// <summary>
        /// Возвращает список слов из ресурса или из резервного набора.
        /// </summary>
        /// <returns>Список слов для генерации кроссворда.</returns>
        public static IReadOnlyList<string> LoadWords()
        {
            var result = new List<string>();
            var asset = Resources.Load<TextAsset>(ResourcePath);

            if (asset != null && string.IsNullOrWhiteSpace(asset.text) is false)
            {
                var rows = asset.text.Split('\n');
                foreach (var row in rows)
                    result.Add(row);
            }
            else
            {
                result.AddRange(FallbackWords);
            }

            return result;
        }
    }
}
