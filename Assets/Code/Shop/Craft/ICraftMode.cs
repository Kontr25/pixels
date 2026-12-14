using System.Threading;
using UnityEngine;

namespace Game.Shop
{
    /// <summary>
    /// Шов режима изготовления товара: принимает входной запрос и возвращает исход крафта.
    /// В узле 01 реализуется заглушкой, в узле 05 заменяется полноценной мини-игрой по тому же контракту.
    /// </summary>
    public interface ICraftMode
    {
        /// <summary>
        /// Запускает режим крафта для указанного товара и дожидается исхода или отмены.
        /// </summary>
        Awaitable<CraftResult> Run(CraftRequest request, CancellationToken cancellationToken);
    }
}
