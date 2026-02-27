using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Применяет размещение слова к сетке и выполняет откат состояния при возврате.
    /// </summary>
    internal sealed class PlacementApplier
    {
        private readonly PlacementGridState _state;

        /// <summary>
        /// Создает компонент применения и отката размещения.
        /// </summary>
        /// <param name="state">Состояние сетки.</param>
        public PlacementApplier(PlacementGridState state)
        {
            _state = state;
        }

        /// <summary>
        /// Применяет размещение слова и возвращает снимок изменений для возможного отката.
        /// </summary>
        /// <param name="wordIndex">Индекс размещаемого слова.</param>
        /// <param name="word">Размещаемое слово.</param>
        /// <param name="row">Строка старта.</param>
        /// <param name="col">Колонка старта.</param>
        /// <param name="isVertical">Флаг вертикального направления.</param>
        /// <param name="touched">Слова, пересеченные текущим размещением.</param>
        /// <returns>Снимок изменений для последующего Undo.</returns>
        public PlacementSnapshot Place(int wordIndex, string word, int row, int col, bool isVertical, HashSet<int> touched)
        {
            var snapshot = _state.AcquireSnapshot(word.Length);
            _state.Placements.Add(new PlacedWordInfo
            {
                Word = word,
                Row = row,
                Col = col,
                IsVertical = isVertical
            });

            for (int i = 0; i < word.Length; i++)
            {
                int r = row + (isVertical ? i : 0);
                int c = col + (isVertical ? 0 : i);
                var previous = _state.GetCell(r, c);
                snapshot.ChangedCells.Add(new PlacementCellSnapshot { Row = r, Col = c, Previous = previous });

                var current = previous;
                current.Letter = word[i];
                if (isVertical)
                    current.VerticalWord = wordIndex;
                else
                    current.HorizontalWord = wordIndex;
                _state.SetCell(r, c, current);
            }

            foreach (int touchedIndex in touched)
            {
                _state.Intersections[touchedIndex]++;
                _state.Intersections[wordIndex]++;
            }

            return snapshot;
        }

        /// <summary>
        /// Откатывает ранее примененное размещение слова.
        /// </summary>
        /// <param name="snapshot">Снимок изменений ячеек.</param>
        /// <param name="touched">Слова, пересеченные текущим размещением.</param>
        /// <param name="wordIndex">Индекс откатываемого слова.</param>
        public void Undo(PlacementSnapshot snapshot, HashSet<int> touched, int wordIndex)
        {
            for (int i = snapshot.ChangedCells.Count - 1; i >= 0; i--)
            {
                var cell = snapshot.ChangedCells[i];
                _state.SetCell(cell.Row, cell.Col, cell.Previous);
            }

            _state.Placements.RemoveAt(_state.Placements.Count - 1);

            foreach (int touchedIndex in touched)
            {
                _state.Intersections[touchedIndex]--;
                _state.Intersections[wordIndex]--;
            }
        }

        /// <summary>
        /// Возвращает временные объекты размещения обратно в пулы.
        /// </summary>
        /// <param name="snapshot">Снимок изменений.</param>
        /// <param name="touched">Набор пересечений.</param>
        public void Release(PlacementSnapshot snapshot, HashSet<int> touched)
        {
            _state.ReleaseSnapshot(snapshot);
            _state.ReleaseTouchedSet(touched);
        }
    }
}
