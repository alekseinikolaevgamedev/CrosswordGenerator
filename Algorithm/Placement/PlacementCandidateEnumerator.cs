using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Строит набор допустимых кандидатов размещения без их ранжирования.
    /// </summary>
    internal sealed class PlacementCandidateEnumerator
    {
        private readonly PlacementGridState _state;
        private readonly HashSet<long> _uniqueCandidates = new HashSet<long>();

        /// <summary>
        /// Создает перечислитель кандидатов размещения.
        /// </summary>
        /// <param name="state">Состояние сетки размещения.</param>
        public PlacementCandidateEnumerator(PlacementGridState state)
        {
            _state = state;
        }

        /// <summary>
        /// Строит список кандидатов для слова на заданной глубине рекурсии.
        /// </summary>
        /// <param name="wordIndex">Индекс слова в текущем поиске.</param>
        /// <param name="word">Слово для размещения.</param>
        /// <returns>Список допустимых кандидатов.</returns>
        public List<PlacementCandidate> BuildCandidates(int wordIndex, string word)
        {
            int initialCapacity = wordIndex == 0 ? _state.GridHeight * _state.GridWidth * 2 : 32;
            var result = _state.GetCandidateBuffer(wordIndex, initialCapacity);
            if (wordIndex == 0)
            {
                for (int row = 0; row < _state.GridHeight; row++)
                for (int col = 0; col < _state.GridWidth; col++)
                {
                    if (CanPotentiallyPlace(word, row, col, isVertical: false))
                        result.Add(new PlacementCandidate { Row = row, Col = col, IsVertical = false });
                    if (CanPotentiallyPlace(word, row, col, isVertical: true))
                        result.Add(new PlacementCandidate { Row = row, Col = col, IsVertical = true });
                }

                return result;
            }

            _uniqueCandidates.Clear();
            var placements = _state.Placements;
            for (int placedIndex = 0; placedIndex < placements.Count; placedIndex++)
            {
                var placed = placements[placedIndex];
                for (int j = 0; j < placed.Word.Length; j++)
                {
                    char anchorLetter = placed.Word[j];
                    bool isVertical = !placed.IsVertical;
                    int crossRow = placed.Row + (placed.IsVertical ? j : 0);
                    int crossCol = placed.Col + (placed.IsVertical ? 0 : j);

                    int cellsBefore = CountAvailableCells(crossRow, crossCol, isVertical, stepSign: -1);
                    int cellsAfter = CountAvailableCells(crossRow, crossCol, isVertical, stepSign: +1);
                    int maxPossibleLength = 1 + cellsBefore + cellsAfter;
                    if (maxPossibleLength < _state.MinWordLength)
                        continue;

                    int minAnchorIndex = word.Length - 1 - cellsAfter;
                    if (minAnchorIndex < 0)
                        minAnchorIndex = 0;

                    int maxAnchorIndex = cellsBefore;
                    if (maxAnchorIndex > word.Length - 1)
                        maxAnchorIndex = word.Length - 1;

                    if (minAnchorIndex > maxAnchorIndex)
                        continue;

                    for (int i = minAnchorIndex; i <= maxAnchorIndex; i++)
                    {
                        if (word[i] != anchorLetter)
                            continue;

                        int row = isVertical ? crossRow - i : crossRow;
                        int col = isVertical ? crossCol : crossCol - i;

                        if (row < 0 || col < 0)
                            continue;
                        if (isVertical && row + word.Length > _state.GridHeight)
                            continue;
                        if (!isVertical && col + word.Length > _state.GridWidth)
                            continue;
                        if (CanPotentiallyPlace(word, row, col, isVertical) is false)
                            continue;

                        long key = ToCandidateKey(row, col, isVertical);
                        if (_uniqueCandidates.Add(key))
                            result.Add(new PlacementCandidate { Row = row, Col = col, IsVertical = isVertical });
                    }
                }
            }

            return result;
        }

        private static long ToCandidateKey(int row, int col, bool isVertical)
        {
            return ((long)row << 32) | ((long)(uint)col << 1) | (isVertical ? 1L : 0L);
        }

        private bool CanPotentiallyPlace(string word, int row, int col, bool isVertical)
        {
            if (isVertical)
            {
                if (row < 0 || row + word.Length > _state.GridHeight || col < 0 || col >= _state.GridWidth)
                    return false;
            }
            else
            {
                if (col < 0 || col + word.Length > _state.GridWidth || row < 0 || row >= _state.GridHeight)
                    return false;
            }

            int beforeRow = row - (isVertical ? 1 : 0);
            int beforeCol = col - (isVertical ? 0 : 1);
            int afterRow = row + (isVertical ? word.Length : 0);
            int afterCol = col + (isVertical ? 0 : word.Length);
            if (_state.IsOccupied(beforeRow, beforeCol) || _state.IsOccupied(afterRow, afterCol))
                return false;

            for (int i = 0; i < word.Length; i++)
            {
                int r = row + (isVertical ? i : 0);
                int c = col + (isVertical ? 0 : i);
                var cell = _state.GetCell(r, c);
                char ch = word[i];

                if (cell.Letter != '\0' && cell.Letter != ch)
                    return false;

                if (isVertical && cell.VerticalWord >= 0)
                    return false;
                if (!isVertical && cell.HorizontalWord >= 0)
                    return false;

                bool crossing = isVertical ? cell.HorizontalWord >= 0 : cell.VerticalWord >= 0;
                if (crossing)
                    continue;

                if (isVertical)
                {
                    if (_state.IsOccupied(r, c - 1) || _state.IsOccupied(r, c + 1))
                        return false;
                }
                else
                {
                    if (_state.IsOccupied(r - 1, c) || _state.IsOccupied(r + 1, c))
                        return false;
                }
            }

            return true;
        }

        private int CountAvailableCells(int anchorRow, int anchorCol, bool isVertical, int stepSign)
        {
            int count = 0;
            int dRow = isVertical ? stepSign : 0;
            int dCol = isVertical ? 0 : stepSign;
            int row = anchorRow + dRow;
            int col = anchorCol + dCol;
            while (row >= 0 && col >= 0 && row < _state.GridHeight && col < _state.GridWidth)
            {
                var cell = _state.GetCell(row, col);
                if (cell.Letter != '\0')
                    break;

                count++;
                row += dRow;
                col += dCol;
            }

            return count;
        }
    }
}
