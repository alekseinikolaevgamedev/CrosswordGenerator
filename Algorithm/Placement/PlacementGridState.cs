using System.Collections.Generic;
using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Хранит состояние сетки и рабочие буферы для алгоритма размещения.
    /// </summary>
    internal sealed class PlacementGridState
    {
        private PlacementCellState[,] _grid;
        private readonly List<string> _words = new List<string>();
        private readonly List<PlacedWordInfo> _placements = new List<PlacedWordInfo>();
        private readonly List<int> _intersections = new List<int>();
        private readonly List<List<PlacementCandidate>> _candidateBuffersByDepth = new List<List<PlacementCandidate>>();
        private readonly Stack<HashSet<int>> _touchedPool = new Stack<HashSet<int>>();
        private readonly Stack<PlacementSnapshot> _snapshotPool = new Stack<PlacementSnapshot>();

        public int GridWidth { get; private set; }
        public int GridHeight { get; private set; }
        public int TargetWordCount { get; private set; }
        public int MinWordLength { get; private set; }
        public PlacementSymmetryAxis SymmetryAxis { get; private set; }

        public List<string> Words => _words;
        public List<PlacedWordInfo> Placements => _placements;
        public List<int> Intersections => _intersections;

        /// <summary>
        /// Подготавливает состояние сетки для новой попытки размещения.
        /// </summary>
        /// <param name="size">Размер поля.</param>
        /// <param name="words">Список слов.</param>
        /// <param name="wordLimit">Максимальное число слов для текущей попытки.</param>
        /// <param name="minWordLength">Минимально разрешенная длина слова.</param>
        /// <returns>Истина, если входные данные корректны.</returns>
        public bool Initialize(Vector2Int size, List<string> words, int wordLimit, int minWordLength, PlacementSymmetryAxis symmetryAxis)
        {
            int limit = words != null ? Mathf.Clamp(wordLimit, 0, words.Count) : 0;
            if (size.x <= 0 || size.y <= 0 || words == null || limit < 2)
                return false;

            GridWidth = size.x;
            GridHeight = size.y;
            EnsureGrid(GridHeight, GridWidth);
            ResetGrid(_grid, GridHeight, GridWidth);

            TargetWordCount = limit;
            MinWordLength = Mathf.Max(2, minWordLength);
            SymmetryAxis = symmetryAxis;
            _words.Clear();
            if (_words.Capacity < TargetWordCount)
                _words.Capacity = TargetWordCount;
            for (int i = 0; i < TargetWordCount; i++)
                _words.Add(words[i]);
            _words.Sort((a, b) => b.Length.CompareTo(a.Length));

            _placements.Clear();
            if (_placements.Capacity < TargetWordCount)
                _placements.Capacity = TargetWordCount;

            _intersections.Clear();
            if (_intersections.Capacity < TargetWordCount)
                _intersections.Capacity = TargetWordCount;
            for (int i = 0; i < TargetWordCount; i++)
                _intersections.Add(0);

            return true;
        }

        /// <summary>
        /// Проверяет, что каждое размещенное слово имеет хотя бы одно пересечение
        /// и что все слова образуют одну связную компоненту.
        /// </summary>
        /// <returns>Истина, если все слова связаны пересечениями в единый граф.</returns>
        public bool AreAllWordsIntersected()
        {
            for (int i = 0; i < TargetWordCount; i++)
            {
                if (_intersections[i] <= 0)
                    return false;
            }

            var adjacency = new List<int>[TargetWordCount];
            for (int i = 0; i < TargetWordCount; i++)
                adjacency[i] = new List<int>(2);

            for (int r = 0; r < GridHeight; r++)
            for (int c = 0; c < GridWidth; c++)
            {
                var cell = _grid[r, c];
                int h = cell.HorizontalWord;
                int v = cell.VerticalWord;
                if (h < 0 || v < 0 || h == v)
                    continue;

                adjacency[h].Add(v);
                adjacency[v].Add(h);
            }

            var visited = new bool[TargetWordCount];
            var queue = new Queue<int>(TargetWordCount);
            visited[0] = true;
            queue.Enqueue(0);
            int visitedCount = 1;

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                var neighbors = adjacency[current];
                for (int i = 0; i < neighbors.Count; i++)
                {
                    int next = neighbors[i];
                    if (next < 0 || next >= TargetWordCount || visited[next])
                        continue;

                    visited[next] = true;
                    visitedCount++;
                    queue.Enqueue(next);
                }
            }

            return visitedCount == TargetWordCount;
        }

        /// <summary>
        /// Возвращает состояние ячейки по координатам.
        /// </summary>
        /// <param name="row">Строка ячейки.</param>
        /// <param name="col">Колонка ячейки.</param>
        /// <returns>Состояние ячейки.</returns>
        public PlacementCellState GetCell(int row, int col)
        {
            return _grid[row, col];
        }

        /// <summary>
        /// Записывает состояние ячейки по координатам.
        /// </summary>
        /// <param name="row">Строка ячейки.</param>
        /// <param name="col">Колонка ячейки.</param>
        /// <param name="value">Новое состояние ячейки.</param>
        public void SetCell(int row, int col, PlacementCellState value)
        {
            _grid[row, col] = value;
        }

        /// <summary>
        /// Проверяет, занята ли ячейка буквой.
        /// </summary>
        /// <param name="row">Строка ячейки.</param>
        /// <param name="col">Колонка ячейки.</param>
        /// <returns>Истина, если ячейка занята.</returns>
        public bool IsOccupied(int row, int col)
        {
            if (row < 0 || col < 0 || row >= GridHeight || col >= GridWidth)
                return false;

            return _grid[row, col].Letter != '\0';
        }

        /// <summary>
        /// Возвращает буфер кандидатов для указанной глубины рекурсии.
        /// </summary>
        /// <param name="depth">Глубина рекурсивного шага.</param>
        /// <param name="initialCapacity">Начальная емкость буфера.</param>
        /// <returns>Очищенный список кандидатов.</returns>
        public List<PlacementCandidate> GetCandidateBuffer(int depth, int initialCapacity)
        {
            while (_candidateBuffersByDepth.Count <= depth)
                _candidateBuffersByDepth.Add(new List<PlacementCandidate>(initialCapacity));

            var buffer = _candidateBuffersByDepth[depth];
            buffer.Clear();
            if (buffer.Capacity < initialCapacity)
                buffer.Capacity = initialCapacity;
            return buffer;
        }

        /// <summary>
        /// Выдает набор пересечений из пула или создает новый.
        /// </summary>
        /// <returns>Набор индексов затронутых слов.</returns>
        public HashSet<int> AcquireTouchedSet()
        {
            if (_touchedPool.Count > 0)
            {
                var pooled = _touchedPool.Pop();
                pooled.Clear();
                return pooled;
            }

            return new HashSet<int>();
        }

        /// <summary>
        /// Возвращает набор пересечений обратно в пул.
        /// </summary>
        /// <param name="touched">Набор пересечений.</param>
        public void ReleaseTouchedSet(HashSet<int> touched)
        {
            if (touched == null)
                return;

            touched.Clear();
            _touchedPool.Push(touched);
        }

        /// <summary>
        /// Выдает снимок изменений ячеек из пула или создает новый.
        /// </summary>
        /// <param name="expectedCellCount">Ожидаемое число изменяемых ячеек.</param>
        /// <returns>Снимок изменений.</returns>
        public PlacementSnapshot AcquireSnapshot(int expectedCellCount)
        {
            var snapshot = _snapshotPool.Count > 0 ? _snapshotPool.Pop() : new PlacementSnapshot(expectedCellCount);
            snapshot.ChangedCells.Clear();
            if (snapshot.ChangedCells.Capacity < expectedCellCount)
                snapshot.ChangedCells.Capacity = expectedCellCount;
            return snapshot;
        }

        /// <summary>
        /// Возвращает снимок изменений обратно в пул.
        /// </summary>
        /// <param name="snapshot">Снимок изменений.</param>
        public void ReleaseSnapshot(PlacementSnapshot snapshot)
        {
            if (snapshot == null)
                return;

            snapshot.ChangedCells.Clear();
            _snapshotPool.Push(snapshot);
        }

        /// <summary>
        /// Гарантирует, что сетка имеет нужные размеры.
        /// </summary>
        /// <param name="height">Высота сетки.</param>
        /// <param name="width">Ширина сетки.</param>
        private void EnsureGrid(int height, int width)
        {
            if (_grid != null && _grid.GetLength(0) == height && _grid.GetLength(1) == width)
                return;

            _grid = new PlacementCellState[height, width];
        }

        /// <summary>
        /// Очищает содержимое сетки и сбрасывает индексы размещенных слов.
        /// </summary>
        /// <param name="grid">Сетка для очистки.</param>
        /// <param name="height">Высота сетки.</param>
        /// <param name="width">Ширина сетки.</param>
        private static void ResetGrid(PlacementCellState[,] grid, int height, int width)
        {
            for (int r = 0; r < height; r++)
            for (int c = 0; c < width; c++)
            {
                grid[r, c].Letter = '\0';
                grid[r, c].HorizontalWord = -1;
                grid[r, c].VerticalWord = -1;
            }
        }
    }
}
