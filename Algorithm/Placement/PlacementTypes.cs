using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    public enum PlacementSymmetryAxis
    {
        None = 0,
        Horizontal = 1,
        Vertical = 2
    }

    /// <summary>
    /// Описывает кандидат на размещение слова в сетке.
    /// </summary>
    internal struct PlacementCandidate
    {
        public int Row;
        public int Col;
        public bool IsVertical;
    }

    /// <summary>
    /// Хранит состояние одной клетки сетки.
    /// </summary>
    internal struct PlacementCellState
    {
        public char Letter;
        public int HorizontalWord;
        public int VerticalWord;
    }

    /// <summary>
    /// Хранит предыдущее состояние клетки для операции отката.
    /// </summary>
    internal struct PlacementCellSnapshot
    {
        public int Row;
        public int Col;
        public PlacementCellState Previous;
    }

    /// <summary>
    /// Содержит набор измененных клеток для отката одного шага размещения.
    /// </summary>
    internal sealed class PlacementSnapshot
    {
        public readonly List<PlacementCellSnapshot> ChangedCells;

        /// <summary>
        /// Создает контейнер снимка изменений.
        /// </summary>
        /// <param name="capacity">Начальная емкость списка измененных клеток.</param>
        public PlacementSnapshot(int capacity)
        {
            ChangedCells = new List<PlacementCellSnapshot>(capacity);
        }
    }

    /// <summary>
    /// Описывает уже размещенное слово на поле.
    /// </summary>
    internal struct PlacedWordInfo
    {
        public string Word;
        public int Row;
        public int Col;
        public bool IsVertical;
    }
}
