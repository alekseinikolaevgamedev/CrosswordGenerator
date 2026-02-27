using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Строит и перемешивает кандидаты размещения слов на текущем состоянии сетки.
    /// </summary>
    internal sealed class PlacementCandidateBuilder
    {
        private readonly IRandomSource _random;
        private readonly PlacementCandidateEnumerator _enumerator;
        private readonly PlacementCandidateScorer _scorer;

        /// <summary>
        /// Создает построитель кандидатов размещения.
        /// </summary>
        /// <param name="state">Состояние сетки.</param>
        /// <param name="random">Источник случайности для перемешивания.</param>
        /// <param name="weights">Веса эвристик генератора.</param>
        public PlacementCandidateBuilder(PlacementGridState state, IRandomSource random, GeneratorHeuristicWeights weights)
        {
            _random = random;
            _enumerator = new PlacementCandidateEnumerator(state);
            _scorer = new PlacementCandidateScorer(state, weights);
        }

        /// <summary>
        /// Возвращает список кандидатов для размещения слова на заданной глубине.
        /// </summary>
        /// <param name="wordIndex">Индекс слова в рекурсии.</param>
        /// <param name="word">Слово для размещения.</param>
        /// <returns>Список позиций и направлений для попыток размещения.</returns>
        public List<PlacementCandidate> BuildCandidates(int wordIndex, string word)
        {
            var result = _enumerator.BuildCandidates(wordIndex, word);
            // Рандомизируем исходный порядок для разнообразия при равных score.
            Shuffle(result);

            if (wordIndex == 0)
                _scorer.ApplyFirstWordCenterBias(result, word);
            else
                _scorer.PrioritizeIntersectionsDirectionAndDensity(result, word, wordIndex);

            return result;
        }

        /// <summary>
        /// Перемешивает список кандидатов алгоритмом Фишера-Йетса.
        /// </summary>
        /// <typeparam name="T">Тип элементов списка.</typeparam>
        /// <param name="list">Список для перемешивания.</param>
        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
