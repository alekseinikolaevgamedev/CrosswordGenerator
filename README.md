# Документация модуля Generator

## Область документа
Документ описывает модуль генерации кроссвордов:
`Scripts/Features/Crosswords/CrossWordGenerator/Services/Generator`.

## Назначение
Модуль предоставляет интерфейс `ICrosswordGenerator`.
Используется для генерации уровней кроссворда по заданным параметрам:
- подбор слов из словаря,
- размещение слов по правилам,
- оценку качества уровня,
- возврат готовых `LevelCrosswordData`.

## Ключевая архитектурная идея
В текущей версии приоритеты разделены на 2 уровня:
- Стратегия генерации уровня (search-level):
  - симметрия (`Symmetry`) управляет тем, как запускать размещение (по осям, с fallback),
  - реализовано в `Generation/Priorities` и `PlacementStrategyRunner`.
- Эвристики размещения кандидатов (candidate-level):
  - `CenterBias`, `Density`, `Intersections`, `DirectionBalance` управляют ранжированием кандидатов,
  - реализовано в `Placement/Heuristics` и `PlacementCandidateScorer`.

Это сделано намеренно: симметрия — глобальное свойство уровня, а остальные приоритеты — локальные подсказки для выбора позиции слова.

## Структура (актуально)
```text
Generator/
  ICrosswordGenerator.cs
  CrosswordGeneratorStatic.cs
  Algorithm/
    CrosswordGeneratorBruteforce.cs
    ResourceWordRepository.cs
    WordDictionaryIndex.cs
    Generation/
      AttemptStats.cs
      GenerationFailureReason.cs
      GenerationFailureReasonExtensions.cs
      GeneratorExecutionProfile.cs
      GeneratorHeuristicWeights.cs
      LevelGenerationOrchestrator.cs
      LevelGenerationResult.cs
      PlacementAttemptResult.cs
      PlacementBackoffPlanner.cs
      PlacementStrategyRunner.cs
      Priorities/
        SymmetryPriorityDecision.cs
        SymmetryPriorityPolicy.cs
    Random/
      IRandomSource.cs
      UnityRandomSource.cs
    WordSelection/
      ConnectedWordSetSelector.cs
      SeedSelector.cs
      WordCompositionFilter.cs
    Placement/
      BacktrackingPlacementEngine.cs
      PlacementSearchEngine.cs
      SymmetricPairPlacementSearcher.cs
      PlacementCandidateBuilder.cs
      PlacementCandidateEnumerator.cs
      PlacementCandidateScorer.cs
      Heuristics/
        IPlacementHeuristic.cs
        IFirstWordPlacementHeuristic.cs
        PlacementHeuristicContext.cs
        CenterBiasFirstWordHeuristic.cs
        DirectionBalancePlacementHeuristic.cs
        IntersectionsPlacementHeuristic.cs
        DensityPlacementHeuristic.cs
      PlacementRulesValidator.cs
      PlacementApplier.cs
      PlacementGridState.cs
      PlacementTypes.cs
```

## Поток генерации
1. `CrosswordGeneratorBruteforce.Generate(options)` запускает цикл по уровням.
2. `LevelGenerationOrchestrator.TryGenerateLevel(...)` управляет попытками уровня:
   - на каждый уровень выполняется до `MaxAttemptsPerLevel` попыток (по умолчанию `800`),
   - по завершении выбирается лучший результат по количеству слов (при равенстве — по score качества),
   - при полном равенстве применяется случайный tie-break для разнообразия уровней.
3. `ConnectedWordSetSelector` подбирает связный набор слов из словаря.
4. `PlacementStrategyRunner` выбирает стратегию размещения:
   - если вес симметрии > 0: симметричные прогоны + fallback,
   - если вес симметрии = 0: обычный прогон без симметрии.
5. `BacktrackingPlacementEngine` + `PlacementSearchEngine` выполняют размещение.
6. `PlacementCandidateScorer` ранжирует кандидаты через набор эвристик `Placement/Heuristics`.
7. Проверка качества через `ICrosswordQualityChecker` (если `DesiredLevelQuality > 0`).

## Надежность и производительность
- Пулы временных структур в Placement (`snapshot`, `touched`, буферы кандидатов) уменьшают GC.
- Лимиты `MaxAttemptsPerLevel` и `MaxSearchTimeSeconds` защищают от затяжных кейсов.
- Для каждого уровня выполняется до `800` попыток (`MaxAttemptsPerLevel` по умолчанию), после чего возвращается лучший найденный вариант.
- Проверки валидности размещения не допускают:
    - выход за границы,
    - боковые "слипания",
    - разрывы связности графа слов,
    - некорректные пересечения.

## Что по SOLID
Выполняются принципы:
- SRP: крупные классы разрезаны по ролям (оркестрация, backoff, поиск, эвристики, симметричная политика).
- OCP: новые candidate-эвристики добавляются через новый класс `IPlacementHeuristic` без изменения ядра скоринга.
- DIP/ISP: применены частично (интерфейсы есть в эвристиках и генераторе, но не везде).
Практический итог: новый приоритет обычно добавляется как отдельный класс, не ломая существующее ядро генератора.

## Симметрия: как работает сейчас
Симметрия активируется только по весу в `SettingsCrosswordQualityWeights`:
- `Symmetry > 0` — симметричная стратегия включена.
- `Symmetry == 0` — симметричная стратегия выключена.

## Коллекции

- `_allWords` (`List<string>`)
  Базовое хранилище нормализованных уникальных слов.
  Полный проход по словарю и источник данных для индексов.

- `_byLength` (`Dictionary<int, List<string>>`)
  Быстрый отбор слов нужной длины по ограничениям `WordCharCount`.
  Основной первичный фильтр перед более дорогими проверками.

- `_byLetter` (`Dictionary<char, List<string>>`)
  Быстрый отбор слов по наличию букв.
  Дополнительный фильтр для задач пересечения и составления слов из паттерна.
  Прирост скорости при низкой цене по памяти.

- `uniqueWords` (`HashSet<string>`, временная при индексации)
  Дедупликация слов на этапе построения индекса.

- `uniqueLetters` (`HashSet<char>`, временная на слово)
  Исключение повторной вставки одного слова в `_byLetter` по одинаковой букве.
  Снижение лишних ссылок в индексе.


## Обоснование коллекции `_byLetter`
`WordDictionaryIndex` использует `_byLetter` как индекс "буква -> список слов".

Почему это выгодно:
- `_byLetter` дает ускорение отбора кандидатов,
- цена по памяти невысокая.

Замеры на текущем словаре (`data.txt`):
- Уникальных слов после нормализации: `3642`
- Индекс `_byLetter`: `32` буквы, `17797` ссылок на слова
- Реально выделено слотов в `List` (с учетом `Capacity`): `25320`
- Память `_byLetter`: примерно `~210–230 KB RAM` (включая служебные структуры)

Эффект по отсеву кандидатов (доля слов, попадающих в проверку):
- `unique=3` -> `~59.8%` словаря
- `unique=5` -> `~82.2%`
- `unique=6` -> `~86.8%`
- `unique=7` -> `~90.8%`

Вывод:
- Для коротких слов (в среднем ~4 буквы) `_byLetter` обычно ускоряет подбор,
- потому что уменьшает число дорогих проверок,
- при очень небольшом расходе памяти.

## Публичный API
### `ICrosswordGenerator`
- `UniTask<List<LevelCrosswordData>> Generate(GenerationOptions options)`
  - Используется для запуска генерации уровней с учетом параметров `GenerationOptions`, потому что на входе задаются ограничения (размер поля, число слов, качество и т.д.), а на выходе нужен готовый набор уровней.
  - Используется в асинхронном виде (`UniTask`), потому что генерация может быть длительной и не должна блокировать кадр в Unity.

### `CrosswordGeneratorBruteforce`
- создает уровни алгоритмически,
- учитывает лимиты профиля (`GeneratorExecutionProfile`),
- логирует причины неуспеха.

## Зависимости
- `GenerationOptions`, `LevelCrosswordData`, `WordData`
- `ICrosswordQualityChecker`
- `Cysharp.Threading.Tasks` (`UniTask`)
- `UnityEngine` (`Vector2Int`, `Time`, `Debug`, `Resources`)
