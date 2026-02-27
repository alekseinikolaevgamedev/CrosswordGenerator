namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Предоставляет русскоязычные представления причин неуспешной генерации.
    /// </summary>
    public static class GenerationFailureReasonExtensions
    {
        /// <summary>
        /// Преобразует причину неуспеха в строку на русском языке.
        /// </summary>
        /// <param name="reason">Причина неуспеха генерации.</param>
        /// <returns>Локализованное имя причины.</returns>
        public static string ToRussianString(this GenerationFailureReason reason)
        {
            switch (reason)
            {
                case GenerationFailureReason.None:
                    return "Нет";
                case GenerationFailureReason.NoWordSet:
                    return "Не подобран набор слов";
                case GenerationFailureReason.PlacementFailed:
                    return "Не удалось разместить";
                case GenerationFailureReason.QualityTooLow:
                    return "Низкое качество";
                case GenerationFailureReason.AttemptsExhausted:
                    return "Попытки исчерпаны";
                case GenerationFailureReason.UnexpectedException:
                    return "Неожиданное исключение";
                default:
                    return reason.ToString();
            }
        }
    }
}
