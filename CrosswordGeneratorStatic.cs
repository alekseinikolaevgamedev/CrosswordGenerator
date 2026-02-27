using System.Collections.Generic;
using App.Scripts.Features.Crosswords.Core;
using App.Scripts.Features.Crosswords.CrossWordGenerator.Config;
using App.Scripts.Features.Crosswords.CrossWordGenerator.Models;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator
{
    /// <summary>
    /// Генератор, который загружает заранее подготовленные кроссворды из ресурсов.
    /// </summary>
    public class CrosswordGeneratorStatic : ICrosswordGenerator
    {
        private readonly SettingsStaticGenerator _settings;

        /// <summary>
        /// Создает генератор статических кроссвордов.
        /// </summary>
        /// <param name="settings">Настройки пути к ресурсам с уровнями.</param>
        public CrosswordGeneratorStatic(SettingsStaticGenerator settings)
        {
            _settings = settings;
        }

        /// <summary>
        /// Возвращает список уровней, считанных из ресурсов проекта.
        /// </summary>
        /// <param name="options">Параметры генерации.</param>
        public UniTask<List<LevelCrosswordData>> Generate(GenerationOptions options)
        {
            var result = LoadLevelsFromResources();
            return UniTask.FromResult(result);
        }

        /// <summary>
        /// Загружает и десериализует уровни кроссворда из указанного в настройках ресурса.
        /// </summary>
        private List<LevelCrosswordData> LoadLevelsFromResources()
        {
            var result = new List<LevelCrosswordData>();
            var path = _settings.LevelsResourcePath;

            if (string.IsNullOrEmpty(path))
                return result;

            var textAssets = Resources.LoadAll<TextAsset>(path);

            foreach (var textAsset in textAssets)
            {
                if (textAsset == null || string.IsNullOrEmpty(textAsset.text))
                    continue;

                var level = JsonUtility.FromJson<LevelCrosswordData>(textAsset.text);
                if (level != null)
                    result.Add(level);
            }

            return result;
        }
    }
}
