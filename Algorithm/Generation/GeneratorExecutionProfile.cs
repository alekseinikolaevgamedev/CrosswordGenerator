using UnityEngine;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Хранит лимиты, ограничивающие длительность и сложность генерации.
    /// </summary>
    public sealed class GeneratorExecutionProfile
    {
        public int MaxAttemptsPerLevel = 800;
        public float MaxSearchTimeSeconds = 0.9f;

        /// <summary>
        /// Нормализует значения лимитов до безопасных минимальных границ.
        /// </summary>
        public void Validate()
        {
            MaxAttemptsPerLevel = Mathf.Max(1, MaxAttemptsPerLevel);
            MaxSearchTimeSeconds = Mathf.Max(0.01f, MaxSearchTimeSeconds);
        }
    }
}
