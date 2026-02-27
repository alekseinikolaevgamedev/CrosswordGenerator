using System.Collections.Generic;
using App.Scripts.Features.Crosswords.Core;
using App.Scripts.Features.Crosswords.CrossWordGenerator.Models;
using Cysharp.Threading.Tasks;

namespace App.Scripts.Features.Crosswords.CrossWordGenerator.Services.Generator
{
    /// <summary>
    /// Контракт сервиса генерации кроссвордов.
    /// </summary>
    public interface ICrosswordGenerator
    {
        /// <summary>
        /// Генерирует набор уровней кроссворда.
        /// </summary>
        /// <param name="options">Параметры генерации.</param>
        UniTask<List<LevelCrosswordData>> Generate(GenerationOptions options);
    }
}
