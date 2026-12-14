using System;
using System.Threading;
using Game.Shop;
using Game.ShopView;
using UnityEngine;

namespace Game.Entry
{
    /// <summary>
    /// Заглушка режима крафта для узла 01: показывает панель-заглушку с кнопками «Успех» и «Провал»
    /// и возвращает исход по контракту <see cref="ICraftMode"/>.
    /// </summary>
    public sealed class StubCraftMode : ICraftMode
    {
        /// <summary>
        /// Экран рабочего дня, на котором отображается панель-заглушка крафта.
        /// </summary>
        private readonly ShopDayView _view;

        /// <summary>
        /// Создаёт заглушку режима крафта поверх указанного экрана дня.
        /// </summary>
        public StubCraftMode(ShopDayView view)
        {
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
        }

        /// <summary>
        /// Открывает панель-заглушку крафта и ждёт выбора «Успех», «Провал» или отмены.
        /// </summary>
        public async Awaitable<CraftResult> Run(CraftRequest request, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return new CraftResult(CraftOutcomeKind.Cancelled);

            var completion = new AwaitableCompletionSource<CraftResult>();

            void OnSucceed() => completion.TrySetResult(new CraftResult(CraftOutcomeKind.Succeeded));
            void OnFail() => completion.TrySetResult(new CraftResult(CraftOutcomeKind.Failed));

            _view.CraftSucceedClicked += OnSucceed;
            _view.CraftFailClicked += OnFail;
            _view.ShowCraftStub(request.ProductId);

            try
            {
                using (cancellationToken.Register(
                    () => completion.TrySetResult(new CraftResult(CraftOutcomeKind.Cancelled))))
                {
                    return await completion.Awaitable;
                }
            }
            finally
            {
                _view.CraftSucceedClicked -= OnSucceed;
                _view.CraftFailClicked -= OnFail;
            }
        }
    }
}
