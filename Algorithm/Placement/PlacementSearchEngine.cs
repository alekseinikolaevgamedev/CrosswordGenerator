using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Выполняет рекурсивный поиск размещения слов с учетом лимитов по времени и узлам.
    /// </summary>
    internal sealed class PlacementSearchEngine
    {
        private readonly PlacementGridState _state;
        private readonly PlacementCandidateBuilder _candidateBuilder;
        private readonly PlacementRulesValidator _rulesValidator;
        private readonly PlacementApplier _applier;
        private readonly GeneratorExecutionProfile _profile;
        private readonly SymmetricPairPlacementSearcher _symmetricPairSearcher;
        private float _deadlineTime;
        private int _maxPlacedWords;

        /// <summary>
        /// Максимальное число слов, одновременно размещенных в ходе последнего поиска.
        /// </summary>
        public int MaxPlacedWords => _maxPlacedWords;

        /// <summary>
        /// Создает поисковый компонент размещения.
        /// </summary>
        /// <param name="state">Состояние сетки и буферов.</param>
        /// <param name="candidateBuilder">Построитель кандидатов размещения.</param>
        /// <param name="rulesValidator">Валидатор правил размещения.</param>
        /// <param name="applier">Компонент применения и отката размещения.</param>
        /// <param name="profile">Профиль ограничений поиска.</param>
        public PlacementSearchEngine(
            PlacementGridState state,
            PlacementCandidateBuilder candidateBuilder,
            PlacementRulesValidator rulesValidator,
            PlacementApplier applier,
            GeneratorExecutionProfile profile)
        {
            _state = state;
            _candidateBuilder = candidateBuilder;
            _rulesValidator = rulesValidator;
            _applier = applier;
            _profile = profile;
            _symmetricPairSearcher = new SymmetricPairPlacementSearcher(_state, _rulesValidator, _applier);
        }

        /// <summary>
        /// Запускает поиск размещения с нулевой глубины.
        /// </summary>
        /// <returns>Истина, если найдено корректное размещение.</returns>
        public bool TrySearch()
        {
            _maxPlacedWords = 0;
            _deadlineTime = Time.realtimeSinceStartup + _profile.MaxSearchTimeSeconds;
            return PlaceRecursive(0);
        }

        /// <summary>
        /// Рекурсивно размещает очередное слово и откатывает ход при неудаче.
        /// </summary>
        /// <param name="wordIndex">Индекс слова в отсортированном списке.</param>
        /// <returns>Истина, если удалось завершить размещение до конца.</returns>
        private bool PlaceRecursive(int wordIndex)
        {
            if (wordIndex > _maxPlacedWords)
                _maxPlacedWords = wordIndex;

            bool timedOut = Time.realtimeSinceStartup >= _deadlineTime;
            if (timedOut)
                return false;

            if (wordIndex >= _state.TargetWordCount)
                return _state.AreAllWordsIntersected();

            string word = _state.Words[wordIndex];
            var candidates = _candidateBuilder.BuildCandidates(wordIndex, word);
            for (int i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                bool requiresMirrorPair = _symmetricPairSearcher.RequiresMirrorPair(word, candidate);
                if (_rulesValidator.CanPlace(
                        wordIndex,
                        word,
                        candidate.Row,
                        candidate.Col,
                        candidate.IsVertical,
                        out var touched,
                        requireConnection: requiresMirrorPair is false) is false)
                    continue;

                if (requiresMirrorPair is false)
                {
                    var snapshot = _applier.Place(wordIndex, word, candidate.Row, candidate.Col, candidate.IsVertical, touched);
                    if (PlaceRecursive(wordIndex + 1))
                    {
                        _applier.Release(snapshot, touched);
                        return true;
                    }

                    _applier.Undo(snapshot, touched, wordIndex);
                    _applier.Release(snapshot, touched);
                    continue;
                }

                if (_symmetricPairSearcher.TryPlacePair(wordIndex, word, candidate, touched, PlaceRecursive))
                    return true;
            }

            return false;
        }
    }
}
