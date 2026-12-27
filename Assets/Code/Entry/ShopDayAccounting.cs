using System;
using System.Threading;
using Game.Economy;
using Game.Host;
using Game.Shop;

namespace Game.Entry
{
    /// <summary>Учитывает сделки и визиты с открытия магазина до окончания рабочего дня.</summary>
    internal sealed class ShopDayAccounting : IDisposable
    {
        /// <summary>Владелец валют, прогрессии и инвентаря.</summary>
        private readonly GameHost _host;

        /// <summary>День, в котором планируются повторные визиты.</summary>
        private readonly ShopCampaignDayPreparer.PreparedDayContext _day;

        /// <summary>Останавливает учёт при отмене сессии, в том числе при откате.</summary>
        private readonly CancellationToken _cancellation;

        /// <summary>Последний учтённый баланс монет.</summary>
        private int _coins;

        /// <summary>Последний учтённый баланс похоти.</summary>
        private int _lust;

        /// <summary>Продолжает отсчёт с фактического баланса на момент входа в магазин.</summary>
        public ShopDayAccounting(
            GameHost host, ShopCampaignDayPreparer.PreparedDayContext day, CancellationToken cancellation)
        {
            _host = host;
            _day = day;
            _cancellation = cancellation;
            _coins = host.Coins;
            _lust = host.Lust;
            _host.CurrenciesChanged += RecordBalance;
        }

        /// <summary>Прекращает учёт изменений баланса при любом выходе из цикла визитов.</summary>
        public void Dispose()
        {
            _host.CurrenciesChanged -= RecordBalance;
        }

        /// <summary>Проводит результат визита и расход ингредиентов одной операцией хозяина.</summary>
        public bool Commit(PlannedVisit visit, ServiceOutcome outcome, bool writeAutosave)
        {
            return _host.ChangeTogether(() =>
            {
                var recorded = _host.ChangeSection<ProgressionSection, bool>(section => section.RecordVisitResult(
                    outcome.ResultKind, visit, _day.Biome.BiomeId, _day.DayIndex, _day.Biome.Days.Count));
                if (!recorded)
                    throw new InvalidOperationException("Попытка повторно учесть завершённый визит.");

                _host.ApplyCurrenciesDelta(outcome.CoinsDelta, outcome.LustDelta);
                if (outcome.ConsumedIngredients != null && outcome.ConsumedIngredients.Count > 0)
                    _host.ChangeSection<InventorySection>(inventory => Consume(inventory, outcome));
            }, writeAutosave);
        }

        /// <summary>Учитывает фактическую разницу после ограничения баланса для покупок, обмена и наград.</summary>
        private void RecordBalance(int coins, int lust)
        {
            if (_cancellation.IsCancellationRequested || _host.Stage != GameStage.ShopDay)
                return;

            _host.ChangeSection<ProgressionSection>(section =>
                section.RecordCurrencyChange(coins - _coins, lust - _lust));
            _coins = coins;
            _lust = lust;
        }

        /// <summary>Списывает не более фактического остатка каждого потраченного ингредиента.</summary>
        private static void Consume(InventorySection inventory, ServiceOutcome outcome)
        {
            foreach (var consumed in outcome.ConsumedIngredients)
                if (consumed != null && consumed.Amount > 0)
                    inventory.TakeUpTo(consumed.IngredientId, consumed.Amount);
        }
    }
}
