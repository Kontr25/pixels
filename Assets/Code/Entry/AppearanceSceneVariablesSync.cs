using Game.Host;
using Game.Shop;

namespace Game.Entry
{
    /// <summary>
    /// Однонаправленный проброс (Игра → Naninovel) 4 опциональных переменных внешности Хорни
    /// и флагов предпочтений текущего гостя через <see cref="GameHost.WriteSceneVariable"/>.
    /// Пустое имя переменной в <see cref="CampaignConfig"/> означает, что переменная не записывается.
    /// </summary>
    internal static class AppearanceSceneVariablesSync
    {
        /// <summary>
        /// Записывает текущий надетый скин и аутфит Хорни в переменные сценария, если их имена заданы.
        /// </summary>
        public static void WriteAppearance(
            GameHost host,
            CampaignConfig campaignConfig,
            string horneySkinId,
            string horneyOutfitId)
        {
            if (host == null || campaignConfig == null)
                return;

            if (!string.IsNullOrWhiteSpace(campaignConfig.HorneySkinVariableName))
            {
                host.WriteSceneVariable(new SceneVariable(
                    campaignConfig.HorneySkinVariableName,
                    SceneVariableKind.Text,
                    horneySkinId ?? string.Empty));
            }

            if (!string.IsNullOrWhiteSpace(campaignConfig.HorneyOutfitVariableName))
            {
                host.WriteSceneVariable(new SceneVariable(
                    campaignConfig.HorneyOutfitVariableName,
                    SceneVariableKind.Text,
                    horneyOutfitId ?? string.Empty));
            }
        }

        /// <summary>
        /// Записывает независимые булевы флаги срабатывания грин-флага и ред-флага текущего гостя.
        /// </summary>
        public static void WritePreferenceFlags(
            GameHost host,
            CampaignConfig campaignConfig,
            bool hasGreenFlag,
            bool hasRedFlag)
        {
            if (host == null || campaignConfig == null)
                return;

            if (!string.IsNullOrWhiteSpace(campaignConfig.GuestGreenFlagVariableName))
            {
                host.WriteSceneVariable(new SceneVariable(
                    campaignConfig.GuestGreenFlagVariableName,
                    SceneVariableKind.Flag,
                    hasGreenFlag ? bool.TrueString : bool.FalseString));
            }

            if (!string.IsNullOrWhiteSpace(campaignConfig.GuestRedFlagVariableName))
            {
                host.WriteSceneVariable(new SceneVariable(
                    campaignConfig.GuestRedFlagVariableName,
                    SceneVariableKind.Flag,
                    hasRedFlag ? bool.TrueString : bool.FalseString));
            }
        }

        /// <summary>
        /// Сбрасывает оба флага предпочтений гостей в ложь вне визита (утро, пустой магазин, конец дня).
        /// </summary>
        public static void ResetPreferenceFlags(GameHost host, CampaignConfig campaignConfig)
        {
            WritePreferenceFlags(host, campaignConfig, hasGreenFlag: false, hasRedFlag: false);
        }
    }
}
