using App.Scripts.Features.Crosswords.CrosswordQualityChecker.Config;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Хранит внутренние веса эвристик генератора.
    /// </summary>
    public readonly struct GeneratorHeuristicWeights
    {
        private const float DefaultHeuristicWeight = 1f;

        /// <summary>
        /// Создает неизменяемый набор весов эвристик генератора из уже рассчитанных значений.
        /// </summary>
        private GeneratorHeuristicWeights(float symmetry, float centerBias, float directionBalance, float intersections, float density)
        {
            Symmetry = symmetry;
            CenterBias = centerBias;
            DirectionBalance = directionBalance;
            Intersections = intersections;
            Density = density;
        }

        public float Symmetry { get; }
        public float CenterBias { get; }
        public float DirectionBalance { get; }
        public float Intersections { get; }
        public float Density { get; }

        /// <summary>
        /// Возвращает профиль эвристик генератора.
        /// Генератор не зависит от весов quality-checker: все эвристики всегда активны.
        /// </summary>
        /// <param name="settings">Настройки весов quality checker.</param>
        /// <returns>Набор весов, который используется генератором для выбора приоритетов эвристик.</returns>
        public static GeneratorHeuristicWeights FromSettings(SettingsCrosswordQualityWeights settings)
        {
            return new GeneratorHeuristicWeights(
                DefaultHeuristicWeight,
                DefaultHeuristicWeight,
                DefaultHeuristicWeight,
                DefaultHeuristicWeight,
                DefaultHeuristicWeight);
        }
    }
}
