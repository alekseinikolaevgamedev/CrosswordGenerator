using System.Collections.Generic;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Проверяет, можно ли разместить слово в заданной позиции по правилам кроссворда.
    /// </summary>
    internal sealed class PlacementRulesValidator
    {
        private readonly PlacementGridState _state;

        /// <summary>
        /// Создает валидатор правил размещения.
        /// </summary>
        /// <param name="state">Состояние сетки.</param>
        public PlacementRulesValidator(PlacementGridState state)
        {
            _state = state;
        }

        /// <summary>
        /// Проверяет корректность размещения слова и собирает пересечения с уже размещенными словами.
        /// </summary>
        /// <param name="wordIndex">Индекс размещаемого слова.</param>
        /// <param name="word">Размещаемое слово.</param>
        /// <param name="row">Строка старта слова.</param>
        /// <param name="col">Колонка старта слова.</param>
        /// <param name="isVertical">Флаг вертикального направления.</param>
        /// <param name="touched">Индексы слов, с которыми образуются пересечения.</param>
        /// <returns>Истина, если размещение допустимо.</returns>
        public bool CanPlace(int wordIndex, string word, int row, int col, bool isVertical, out HashSet<int> touched, bool requireConnection = true)
        {
            touched = _state.AcquireTouchedSet();

            if (isVertical)
            {
                if (row < 0 || row + word.Length > _state.GridHeight || col < 0 || col >= _state.GridWidth)
                    return FailCanPlace(ref touched);
            }
            else
            {
                if (col < 0 || col + word.Length > _state.GridWidth || row < 0 || row >= _state.GridHeight)
                    return FailCanPlace(ref touched);
            }

            int beforeRow = row - (isVertical ? 1 : 0);
            int beforeCol = col - (isVertical ? 0 : 1);
            int afterRow = row + (isVertical ? word.Length : 0);
            int afterCol = col + (isVertical ? 0 : word.Length);
            if (_state.IsOccupied(beforeRow, beforeCol) || _state.IsOccupied(afterRow, afterCol))
                return FailCanPlace(ref touched);

            for (int i = 0; i < word.Length; i++)
            {
                int r = row + (isVertical ? i : 0);
                int c = col + (isVertical ? 0 : i);
                var cell = _state.GetCell(r, c);
                char ch = word[i];

                if (cell.Letter != '\0' && cell.Letter != ch)
                    return FailCanPlace(ref touched);

                if (isVertical && cell.VerticalWord >= 0)
                    return FailCanPlace(ref touched);
                if (!isVertical && cell.HorizontalWord >= 0)
                    return FailCanPlace(ref touched);

                bool crossing = isVertical ? cell.HorizontalWord >= 0 : cell.VerticalWord >= 0;
                if (crossing)
                {
                    // Каждое слово после первого должно соединяться с уже построенным графом через пересечение.
                    touched.Add(isVertical ? cell.HorizontalWord : cell.VerticalWord);
                    continue;
                }

                if (isVertical)
                {
                    // Боковое касание занятых клеток создает некорректные «слипшиеся» слова.
                    if (_state.IsOccupied(r, c - 1) || _state.IsOccupied(r, c + 1))
                        return FailCanPlace(ref touched);
                }
                else
                {
                    // Боковое касание занятых клеток создает некорректные «слипшиеся» слова.
                    if (_state.IsOccupied(r - 1, c) || _state.IsOccupied(r + 1, c))
                        return FailCanPlace(ref touched);
                }
            }

            // Слова после первого обязаны пересекаться с уже размещенными, чтобы поле оставалось связным.
            if (requireConnection && wordIndex > 0 && touched.Count == 0)
                return FailCanPlace(ref touched);

            return true;
        }

        /// <summary>
        /// Возвращает пулу временный набор пересечений и фиксирует неуспех проверки.
        /// </summary>
        /// <param name="touched">Временный набор пересечений.</param>
        /// <returns>Всегда false для компактного выхода из проверок.</returns>
        private bool FailCanPlace(ref HashSet<int> touched)
        {
            _state.ReleaseTouchedSet(touched);
            touched = null;
            return false;
        }
    }
}
