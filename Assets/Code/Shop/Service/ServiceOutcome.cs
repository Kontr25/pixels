using System;
using System.Collections.Generic;

namespace Game.Shop
{
    /// <summary>
    /// Неизменяемый итог обслуживания одного гостя: вид результата, выбранный товар и вариант,
    /// изменения валют, фактически потраченные ингредиенты и имена сцен реакции или ухода.
    /// </summary>
    public sealed class ServiceOutcome
    {
        /// <summary>
        /// Создаёт неизменяемый итог обслуживания.
        /// </summary>
        public ServiceOutcome(
            ServiceResultKind resultKind,
            string productId,
            int coinsDelta,
            int lustDelta,
            string reactionScene,
            string extraDialogScene,
            string leaveScene,
            string leaveTextKey,
            string variantId = "",
            IReadOnlyList<RecipeIngredient> consumedIngredients = null)
        {
            ResultKind = resultKind;
            ProductId = productId ?? string.Empty;
            VariantId = variantId ?? string.Empty;
            CoinsDelta = coinsDelta;
            LustDelta = lustDelta;
            ReactionScene = reactionScene ?? string.Empty;
            ExtraDialogScene = extraDialogScene ?? string.Empty;
            LeaveScene = leaveScene ?? string.Empty;
            LeaveTextKey = leaveTextKey ?? string.Empty;
            ConsumedIngredients = consumedIngredients ?? Array.Empty<RecipeIngredient>();
        }

        /// <summary>
        /// Вид результата обслуживания.
        /// </summary>
        public ServiceResultKind ResultKind { get; }

        /// <summary>
        /// Идентификатор выбранного товара или пустая строка при уходе до выбора товара.
        /// </summary>
        public string ProductId { get; }

        /// <summary>
        /// Идентификатор выбранного визуального варианта товара или пустая строка.
        /// </summary>
        public string VariantId { get; }

        /// <summary>
        /// Изменение монет игрока (может быть отрицательным при штрафе).
        /// </summary>
        public int CoinsDelta { get; }

        /// <summary>
        /// Изменение похоти игрока (может быть отрицательным при штрафе).
        /// </summary>
        public int LustDelta { get; }

        /// <summary>
        /// Имя сцены реакции при успешном обслуживании.
        /// </summary>
        public string ReactionScene { get; }

        /// <summary>
        /// Имя необязательного дополнительного диалога после сцены реакции.
        /// </summary>
        public string ExtraDialogScene { get; }

        /// <summary>
        /// Имя сцены ухода при провале обслуживания.
        /// </summary>
        public string LeaveScene { get; }

        /// <summary>
        /// Ключ локализации реплики ухода для панели-заглушки.
        /// </summary>
        public string LeaveTextKey { get; }

        /// <summary>
        /// Список фактически потраченных ингредиентов, подлежащих списанию со склада.
        /// </summary>
        public IReadOnlyList<RecipeIngredient> ConsumedIngredients { get; }
    }
}
