using System;
using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Обрабатывает симметричное парное размещение слов в рекурсивном поиске.
    /// </summary>
    internal sealed class SymmetricPairPlacementSearcher
    {
        private readonly PlacementGridState _state;
        private readonly PlacementRulesValidator _rulesValidator;
        private readonly PlacementApplier _applier;

        /// <summary>
        /// Создает компонент симметричного парного размещения.
        /// </summary>
        /// <param name="state">Состояние сетки размещения.</param>
        /// <param name="rulesValidator">Проверка валидности размещения.</param>
        /// <param name="applier">Компонент apply/undo размещения.</param>
        public SymmetricPairPlacementSearcher(
            PlacementGridState state,
            PlacementRulesValidator rulesValidator,
            PlacementApplier applier)
        {
            _state = state;
            _rulesValidator = rulesValidator;
            _applier = applier;
        }

        /// <summary>
        /// Проверяет, требует ли текущий кандидат обязательной зеркальной пары.
        /// </summary>
        /// <param name="word">Слово для размещения.</param>
        /// <param name="candidate">Кандидат текущего слова.</param>
        /// <returns>Истина, если нужно размещать зеркальную пару.</returns>
        public bool RequiresMirrorPair(string word, PlacementCandidate candidate)
        {
            if (_state.SymmetryAxis == PlacementSymmetryAxis.None)
                return false;

            switch (_state.SymmetryAxis)
            {
                case PlacementSymmetryAxis.Vertical:
                {
                    if ((_state.GridWidth & 1) == 0 && UseShiftedEvenAxis() is false)
                        return true;

                    int axisCol = GetVirtualAxisCoordinate(PlacementSymmetryAxis.Vertical);
                    if (candidate.IsVertical)
                        return candidate.Col != axisCol;

                    if ((word.Length & 1) == 0)
                        return true;

                    return candidate.Col + (word.Length / 2) != axisCol;
                }
                case PlacementSymmetryAxis.Horizontal:
                {
                    if ((_state.GridHeight & 1) == 0 && UseShiftedEvenAxis() is false)
                        return true;

                    int axisRow = GetVirtualAxisCoordinate(PlacementSymmetryAxis.Horizontal);
                    if (candidate.IsVertical)
                    {
                        if ((word.Length & 1) == 0)
                            return true;

                        return candidate.Row + (word.Length / 2) != axisRow;
                    }

                    return candidate.Row != axisRow;
                }
                default:
                    return false;
            }
        }

        /// <summary>
        /// Пытается разместить пару симметричных слов и продолжить рекурсивный поиск.
        /// </summary>
        /// <param name="wordIndex">Индекс первого слова пары.</param>
        /// <param name="word">Первое слово пары.</param>
        /// <param name="candidate">Кандидат для первого слова.</param>
        /// <param name="touched">Набор пересечений от первичной проверки кандидата.</param>
        /// <param name="recurse">Колбэк рекурсивного шага поиска.</param>
        /// <returns>Истина, если удалось успешно продолжить поиск.</returns>
        public bool TryPlacePair(
            int wordIndex,
            string word,
            PlacementCandidate candidate,
            HashSet<int> touched,
            Func<int, bool> recurse)
        {
            if (wordIndex + 1 >= _state.TargetWordCount)
            {
                _state.ReleaseTouchedSet(touched);
                return false;
            }

            if (TryBuildMirrorCandidate(candidate, word.Length, out var mirrorCandidate) is false)
            {
                _state.ReleaseTouchedSet(touched);
                return false;
            }

            _state.ReleaseTouchedSet(touched);

            int nextWordIndex = wordIndex + 1;
            for (int partnerIndex = nextWordIndex; partnerIndex < _state.TargetWordCount; partnerIndex++)
            {
                string partnerWord = _state.Words[partnerIndex];
                if (partnerWord.Length != word.Length)
                    continue;

                bool swapped = SwapWords(nextWordIndex, partnerIndex);
                partnerWord = _state.Words[nextWordIndex];

                if (_rulesValidator.CanPlace(
                        wordIndex,
                        word,
                        candidate.Row,
                        candidate.Col,
                        candidate.IsVertical,
                        out var currentTouched,
                        requireConnection: false) is false)
                {
                    if (swapped)
                        SwapWords(nextWordIndex, partnerIndex);
                    continue;
                }

                var currentSnapshot = _applier.Place(wordIndex, word, candidate.Row, candidate.Col, candidate.IsVertical, currentTouched);
                if (_rulesValidator.CanPlace(
                        nextWordIndex,
                        partnerWord,
                        mirrorCandidate.Row,
                        mirrorCandidate.Col,
                        mirrorCandidate.IsVertical,
                        out var mirrorTouched,
                        requireConnection: false) is false)
                {
                    _applier.Undo(currentSnapshot, currentTouched, wordIndex);
                    _applier.Release(currentSnapshot, currentTouched);
                    if (swapped)
                        SwapWords(nextWordIndex, partnerIndex);
                    continue;
                }

                bool pairConnected = wordIndex == 0 ||
                                     TouchesExistingGraph(currentTouched, wordIndex) ||
                                     TouchesExistingGraph(mirrorTouched, wordIndex);
                if (pairConnected is false)
                {
                    _state.ReleaseTouchedSet(mirrorTouched);
                    _applier.Undo(currentSnapshot, currentTouched, wordIndex);
                    _applier.Release(currentSnapshot, currentTouched);
                    if (swapped)
                        SwapWords(nextWordIndex, partnerIndex);
                    continue;
                }

                var mirrorSnapshot = _applier.Place(
                    nextWordIndex,
                    partnerWord,
                    mirrorCandidate.Row,
                    mirrorCandidate.Col,
                    mirrorCandidate.IsVertical,
                    mirrorTouched);
                if (recurse(wordIndex + 2))
                {
                    _applier.Release(mirrorSnapshot, mirrorTouched);
                    _applier.Release(currentSnapshot, currentTouched);
                    if (swapped)
                        SwapWords(nextWordIndex, partnerIndex);
                    return true;
                }

                _applier.Undo(mirrorSnapshot, mirrorTouched, nextWordIndex);
                _applier.Release(mirrorSnapshot, mirrorTouched);

                _applier.Undo(currentSnapshot, currentTouched, wordIndex);
                _applier.Release(currentSnapshot, currentTouched);

                if (swapped)
                    SwapWords(nextWordIndex, partnerIndex);
            }

            return false;
        }

        private bool TryBuildMirrorCandidate(PlacementCandidate source, int wordLength, out PlacementCandidate mirror)
        {
            mirror = source;
            switch (_state.SymmetryAxis)
            {
                case PlacementSymmetryAxis.Vertical:
                {
                    if ((_state.GridWidth & 1) == 0 && UseShiftedEvenAxis() is false)
                    {
                        mirror.Col = source.IsVertical
                            ? _state.GridWidth - 1 - source.Col
                            : _state.GridWidth - source.Col - wordLength;
                        break;
                    }

                    int axisCol = GetVirtualAxisCoordinate(PlacementSymmetryAxis.Vertical);
                    mirror.Col = source.IsVertical
                        ? (axisCol * 2) - source.Col
                        : (axisCol * 2) - source.Col - (wordLength - 1);
                    break;
                }
                case PlacementSymmetryAxis.Horizontal:
                {
                    if ((_state.GridHeight & 1) == 0 && UseShiftedEvenAxis() is false)
                    {
                        mirror.Row = source.IsVertical
                            ? _state.GridHeight - source.Row - wordLength
                            : _state.GridHeight - 1 - source.Row;
                        break;
                    }

                    int axisRow = GetVirtualAxisCoordinate(PlacementSymmetryAxis.Horizontal);
                    mirror.Row = source.IsVertical
                        ? (axisRow * 2) - source.Row - (wordLength - 1)
                        : (axisRow * 2) - source.Row;
                    break;
                }
                default:
                    return false;
            }

            if (mirror.Row < 0 || mirror.Col < 0)
                return false;
            if (mirror.IsVertical && mirror.Row + wordLength > _state.GridHeight)
                return false;
            if (!mirror.IsVertical && mirror.Col + wordLength > _state.GridWidth)
                return false;

            return mirror.Row != source.Row || mirror.Col != source.Col || mirror.IsVertical != source.IsVertical;
        }

        private int GetVirtualAxisCoordinate(PlacementSymmetryAxis axis)
        {
            if (axis == PlacementSymmetryAxis.Vertical)
            {
                if ((_state.GridWidth & 1) == 1)
                    return _state.GridWidth / 2;

                if (UseShiftedEvenAxis() is false)
                    return _state.GridWidth / 2;

                return (_state.GridWidth / 2) - 1;
            }

            if ((_state.GridHeight & 1) == 1)
                return _state.GridHeight / 2;

            if (UseShiftedEvenAxis() is false)
                return _state.GridHeight / 2;

            return (_state.GridHeight / 2) - 1;
        }

        private bool UseShiftedEvenAxis()
        {
            return (_state.GridWidth & 1) == 0 && (_state.GridHeight & 1) == 0;
        }

        private bool SwapWords(int firstIndex, int secondIndex)
        {
            if (firstIndex == secondIndex)
                return false;

            var words = _state.Words;
            (words[firstIndex], words[secondIndex]) = (words[secondIndex], words[firstIndex]);
            return true;
        }

        private static bool TouchesExistingGraph(HashSet<int> touched, int existingWordsCount)
        {
            if (touched == null)
                return false;

            foreach (int touchedWordIndex in touched)
            {
                if (touchedWordIndex >= 0 && touchedWordIndex < existingWordsCount)
                    return true;
            }

            return false;
        }
    }
}
