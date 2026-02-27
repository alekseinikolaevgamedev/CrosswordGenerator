namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Контекст входных данных для расчета score конкретного кандидата.
    /// </summary>
    internal readonly struct PlacementHeuristicContext
    {
        /// <summary>
        /// Создает контекст для вычисления эвристик кандидата.
        /// </summary>
        /// <param name="state">Текущее состояние сетки.</param>
        /// <param name="candidate">Оцениваемый кандидат размещения.</param>
        /// <param name="word">Слово, которое размещается.</param>
        /// <param name="preferVertical">Предпочтительное направление на текущем шаге.</param>
        /// <param name="currentMinRow">Текущая верхняя граница занятых клеток.</param>
        /// <param name="currentMaxRow">Текущая нижняя граница занятых клеток.</param>
        /// <param name="currentMinCol">Текущая левая граница занятых клеток.</param>
        /// <param name="currentMaxCol">Текущая правая граница занятых клеток.</param>
        /// <param name="currentOccupiedCount">Текущее число занятых клеток.</param>
        public PlacementHeuristicContext(
            PlacementGridState state,
            PlacementCandidate candidate,
            string word,
            bool preferVertical,
            int currentMinRow,
            int currentMaxRow,
            int currentMinCol,
            int currentMaxCol,
            int currentOccupiedCount)
        {
            State = state;
            Candidate = candidate;
            Word = word;
            PreferVertical = preferVertical;
            CurrentMinRow = currentMinRow;
            CurrentMaxRow = currentMaxRow;
            CurrentMinCol = currentMinCol;
            CurrentMaxCol = currentMaxCol;
            CurrentOccupiedCount = currentOccupiedCount;
        }

        /// <summary>Состояние сетки до размещения кандидата.</summary>
        public PlacementGridState State { get; }

        /// <summary>Оцениваемый кандидат размещения.</summary>
        public PlacementCandidate Candidate { get; }

        /// <summary>Слово, которое оценивается для размещения.</summary>
        public string Word { get; }

        /// <summary>Предпочтительное направление для текущего шага.</summary>
        public bool PreferVertical { get; }

        /// <summary>Текущая верхняя граница занятых клеток.</summary>
        public int CurrentMinRow { get; }

        /// <summary>Текущая нижняя граница занятых клеток.</summary>
        public int CurrentMaxRow { get; }

        /// <summary>Текущая левая граница занятых клеток.</summary>
        public int CurrentMinCol { get; }

        /// <summary>Текущая правая граница занятых клеток.</summary>
        public int CurrentMaxCol { get; }

        /// <summary>Текущее количество занятых клеток на поле.</summary>
        public int CurrentOccupiedCount { get; }
    }
}
