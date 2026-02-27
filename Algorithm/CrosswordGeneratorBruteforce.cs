using System.Collections.Generic;
using System.Threading;
using App.Scripts.Features.Crosswords.Core;
using App.Scripts.Features.Crosswords.CrosswordQualityChecker.Config;
using App.Scripts.Features.Crosswords.CrossWordGenerator.Models;
using App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator;
using App.Scripts.Features.Crosswords.CrosswordQualityChecker;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Запускает генерацию набора уровней и связывает между собой компоненты алгоритма.
    /// </summary>
    public class CrosswordGeneratorBruteforce : ICrosswordGenerator
    {
        private readonly WordDictionaryIndex _index;
        private readonly LevelGenerationOrchestrator _orchestrator;
        private readonly GeneratorExecutionProfile _profile;

        /// <summary>
        /// Создает генератор с настройками по умолчанию и стандартным источником случайности.
        /// </summary>
        /// <param name="qualityChecker">Сервис оценки качества сгенерированного кроссворда.</param>
        /// <param name="settingsQualityWeights">Настройки весов quality checker.</param>
        public CrosswordGeneratorBruteforce(ICrosswordQualityChecker qualityChecker, SettingsCrosswordQualityWeights settingsQualityWeights)
            : this(qualityChecker, settingsQualityWeights, new UnityRandomSource(), new GeneratorExecutionProfile())
        {
        }

        /// <summary>
        /// Создает генератор с явными зависимостями алгоритма.
        /// </summary>
        /// <param name="qualityChecker">Сервис оценки качества сгенерированного кроссворда.</param>
        /// <param name="settingsQualityWeights">Настройки весов quality checker.</param>
        /// <param name="random">Источник случайности для выбора кандидатов.</param>
        /// <param name="profile">Профиль лимитов генерации и поиска.</param>
        public CrosswordGeneratorBruteforce(
            ICrosswordQualityChecker qualityChecker,
            SettingsCrosswordQualityWeights settingsQualityWeights,
            IRandomSource random,
            GeneratorExecutionProfile profile)
        {
            _profile = profile ?? new GeneratorExecutionProfile();
            _profile.Validate();
            var randomSource = random ?? new UnityRandomSource();
            var heuristicWeights = GeneratorHeuristicWeights.FromSettings(settingsQualityWeights);

            _index = new WordDictionaryIndex(ResourceWordRepository.LoadWords());
            var selector = new ConnectedWordSetSelector(randomSource);
            var placementEngine = new BacktrackingPlacementEngine(randomSource, _profile, heuristicWeights);
            _orchestrator = new LevelGenerationOrchestrator(qualityChecker, _index, selector, placementEngine, _profile, heuristicWeights);
        }

        /// <summary>
        /// Генерирует набор уровней кроссворда по заданным параметрам.
        /// </summary>
        /// <param name="options">Параметры генерации.</param>
        /// <returns>Список успешно сгенерированных уровней.</returns>
        public async UniTask<List<LevelCrosswordData>> Generate(GenerationOptions options)
        {
            var result = new List<LevelCrosswordData>();
            if (options == null || _index.AllWords.Count == 0)
            {
                PauseWithFatal($"Критическая ошибка входных данных: optionsNull={options == null}, dictionaryCount={_index.AllWords.Count}.");
                return result;
            }

            // Генерация идет до старта геймплея, но периодическая передача управления нужна для предотвращения длинных фризов кадра.
            var token = CancellationToken.None;
            int levelsCount = Mathf.Max(1, options.GenerationCount);
            for (int i = 0; i < levelsCount; i++)
            {
                var levelResult = await _orchestrator.TryGenerateLevel(options, i + 1, token);
                if (levelResult.IsSuccess)
                    result.Add(levelResult.Level);
                else
                    LogLevelFailure(i + 1, levelResult, options.DesiredLevelQuality);

                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            if (result.Count == 0)
                PauseWithFatal("Не удалось сгенерировать ни одного уровня.");

            return result;
        }

        /// <summary>
        /// Логирует фатальную ошибку генератора.
        /// </summary>
        /// <param name="reason">Причина остановки.</param>
        private static void PauseWithFatal(string reason)
        {
            Debug.LogError("[CrosswordGeneratorBruteforce] КРИТИЧЕСКАЯ ОШИБКА: " + reason);
        }

        /// <summary>
        /// Логирует статистику неудачной генерации уровня.
        /// </summary>
        /// <param name="levelNumber">Номер уровня.</param>
        /// <param name="levelResult">Результат попыток генерации уровня.</param>
        /// <param name="desiredQuality">Минимально допустимая оценка качества.</param>
        private void LogLevelFailure(int levelNumber, LevelGenerationResult levelResult, float desiredQuality)
        {
            int placedWords = levelResult.Stats?.MaxPlacedWords ?? 0;
            string seedAtMaxPlaced = string.IsNullOrWhiteSpace(levelResult.Stats?.SeedAtMaxPlacedWords)
                ? "-"
                : levelResult.Stats.SeedAtMaxPlacedWords;
            string qualityDetails = levelResult.FailureReason == GenerationFailureReason.QualityTooLow
                ? $"ОценкаУровня = {levelResult.BestScore:0.###} < Требуемой = {desiredQuality:0.###}; \n"
                : string.Empty;
            Debug.LogWarning($"[CrosswordGeneratorBruteforce] Уровень {levelNumber:00} не сгенерирован. \n" +
                             $"Причина = {levelResult.FailureReason.ToRussianString()}; \n" +
                             qualityDetails +
                             $"РазмещеноСловДоОстановки = {placedWords}; \n" +
                             $"Seed(макс. размещение) = {seedAtMaxPlaced}; \n" +
                             $"Лучший Балл = {levelResult.BestScore:0.###}; \n" +
                             $"Статистика = {levelResult.Stats.ToCompactString()}; \n" +
                             $"Лимиты : \n" +
                             $"Попытки: {_profile.MaxAttemptsPerLevel}; \n" +
                             $"Время Поиска: {_profile.MaxSearchTimeSeconds:0.###}с \n");
        }
    }
}
