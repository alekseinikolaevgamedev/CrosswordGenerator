namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Результат вычисления политики приоритета симметрии для текущей генерации.
    /// </summary>
    internal readonly struct SymmetryPriorityDecision
    {
        /// <summary>
        /// Создает результат решения по использованию симметрии.
        /// </summary>
        /// <param name="useSymmetryStrategy">Нужно ли включать симметричный режим.</param>
        /// <param name="isSymmetryPrimary">Доминирует ли симметрия над прочими эвристиками.</param>
        public SymmetryPriorityDecision(bool useSymmetryStrategy, bool isSymmetryPrimary)
        {
            UseSymmetryStrategy = useSymmetryStrategy;
            IsSymmetryPrimary = isSymmetryPrimary;
        }

        /// <summary>Нужно ли использовать симметричный режим.</summary>
        public bool UseSymmetryStrategy { get; }

        /// <summary>Является ли симметрия главным приоритетом.</summary>
        public bool IsSymmetryPrimary { get; }
    }
}
