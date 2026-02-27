namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator.Algorithm
{
    /// <summary>
    /// Перечисляет типовые причины, по которым генерация уровня может завершиться неуспехом.
    /// </summary>
    public enum GenerationFailureReason
    {
        None = 0,
        NoWordSet = 1,
        PlacementFailed = 2,
        QualityTooLow = 3,
        AttemptsExhausted = 4,
        UnexpectedException = 5
    }
}
