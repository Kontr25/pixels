# Узел 04: Таймер, Mood и система модификаторов

Граничный документ узла: зона ответственности, раскладка по сборкам, потоки данных, швы и принятые структурные решения.

## Статус

Реализован.

## Область ответственности

Узел 04 добавляет ограничение по времени на обслуживание гостя, расширенную работу с настроением (`Mood`) и единый сквозной слой модификаторов параметров визита поверх каркаса Узлов 01–03:

- **Единый слой модификаторов (`Game.Modifiers` — нижняя сборка):**
  - Типы: `ModifierTarget` (`ServiceTime`, `StartMood`, `WrongChoiceMoodPenalty`, `CoinsReward`, `LustReward`, `ResourceConsumption`, `FreeIngredientChance`), `ModifierOperation` (`Percent`, `Flat`), `ModifierEntry` (с опциональным `SourceKey`), `VisitModifierContext`, шов `IVisitModifierSource`, реестр `VisitModifierRegistry` и расчётчик `ModifierEvaluator`.
  - Чистый расчёт итоговых параметров визита по правилу `CLAUDE.md` §5 п.8 («разовое — запросом, постоянное — модификатором»): базовые конфиги (`CampaignConfig`, `BiomeConfig`, `OrderAsset`, `ProductAsset`, `EconomyConfig`) никогда не мутируются, а снятие модификатора — это исчезновение записи из расчёта, без обратных операций.
  - Единая формула (`5Б`): `База × (1 + Σ% / 100) + Σплоских` (проценты задаются в виде `25` / `-20`; расчёт ведётся в `double` с безопасным округлением и зажимом). Невалидные runtime-записи (`null`, `NaN`/`Infinity`, `Percent` для `FreeIngredientChance`) безопасно пропускаются с `Debug.LogWarning`.
  - Охватывает 7 целей визита: время таймера, стартовый `Mood`, штраф `Mood` за ошибку, оплату монетами, оплату похотью (только на награде за успех после множителя приоритета `3А`, штрафы провала/отказа не модифицируются), а также оба параметра экономии ингредиентов (`4А`): детерминированный множитель расхода рецепта (`ResourceConsumption`) и вероятностный шанс бесплатной экономии 1 случайной единицы ингредиента (`FreeIngredientChance`, задаётся плоскими процентными пунктами `0..100`).
- **Таймер обслуживания (`Game.Shop` + `Game.Host` + `Game.Novel` + `Game.ShopView` + `Game.Entry`):**
  - Чистая модель `ServiceTimer` без `MonoBehaviour` и `Update` (`CLAUDE.md` §5 п.4): хранит `IsEnabled`, `TotalDuration`, `Remaining`, `MaxTickDelta`, `IsRunning`, `IsExpired`, события `Changed` и однократное `Expired`. Кадровые шаги приходят от `ShopDayView.FrameTicked` в `ServiceController`.
  - Базовое время обслуживания задаётся полем `BiomeConfig.ServiceTimeSeconds` (`0` = без таймера); в `CampaignConfig` задаются `DisableTimerForStoryGuests`, `MinServiceTimeSeconds` и `MaxTimerTickDeltaSeconds`; в `FixedVisitSlot` / `PlannedVisit` поддерживаются `DisableTimer` и `VisitModifiers` (переносятся в `PlannedVisitSnapshot` и `PendingScriptedRetry`, старые сохранения без этих полей читаются с дефолтами `false` и пустой список).
  - Таймер тикает на активных фазах `Dialog`, `HypothesisSelection`, `ProductSelection` (включая открытое окно магазина ресурсов) и `Crafting` (`2В`); замораживается при `GameHost.IsPaused == true` и останавливается перед фазой `Reaction` / `Refused`.
  - При истечении времени `ServiceController` отменяет локальный `timeoutCts` (отдельно от `exitToken` выхода в меню), закрывает магазин ресурсов и подсказки, прерывает активную сцену диалога через `GameHost.InterruptSceneAsync()` → `IScenePlayer.StopAndHideAsync()` (`NovelScenePlayer` останавливает `MainTrack`, отключает ввод/skip/autoplay, очищает откат и скрывает актёров/интерфейс диалога без вызова `StateManager.ResetState()`, сохраняя переменные сценария) либо отменяет `ICraftMode`, и переводит `ServiceSession` в `FailedTimeout` с пустым `ConsumedIngredients`. `ProgressionSection` учитывает `FailedTimeout` в `FailedCount` и переносит заскриптованный визит в пределах биома с сохранением `DisableTimer` и `VisitModifiers`.
  - Отображение таймера живёт в `ShopHudView` (`Game.ShopView`) в блоке `TimerBlock` на `UIStateSwitcher` (`ServiceTimerState`: `Hidden`, `Normal`, `Warning`), выводит целые секунды через `Mathf.CeilToInt`, обновляет полосу заполнения и переключается в `Warning` по `[SerializeField] _timerWarningThresholdSeconds`. `ShopDayCanvas` работает на `sortOrder = 10` — строго выше UI Naninovel (`1..2`) и строго ниже канваса `Interface` (`100`).
- **Расширение `Mood` (`Game.Shop` + `Game.ShopView`):**
  - `VisitParameters` и `VisitParametersCalculator` рассчитывают неизменяемый снимок визита с защитными границами (`ServiceTimeSeconds >= MinServiceTimeSeconds`, `1 <= StartMood <= MoodMax`, `1 <= WrongChoiceMoodPenalty <= MoodMax`, `ResourceConsumptionMultiplier >= 0`, `0 <= FreeIngredientChancePercent <= 100`, награды `>= 0`).
  - `ServiceSession` стартует с `VisitParameters.StartMood`, снимает `VisitParameters.WrongChoiceMoodPenalty`, применяет модификаторы наград поверх `PriorityRewardMultiplier` и реализует взаимоисключающий `FailByTimeout()`.
- **Стыковка с экономикой (`Game.Economy` + `Game.Shop` + `Game.Entry`):**
  - `ResourceConsumptionCalculator` (`Game.Economy`) расширен перегрузкой с `freeIngredientChancePercent` (`0..100`) и `System.Random`: сначала применяется `consumptionMultiplier` + округление, затем при одном броске `roll < chance` убирается ровно 1 случайная единица ингредиента, выбранная равновероятно среди всех оставшихся штук рецепта.
  - На этапе `ProductSelection` проверки `HasIngredients`, строки рецепта в подсказке, предзаполнение корзины и проверка тупика `IsNoResourcesDeadlock` используют детерминированный рецепт после `ResourceConsumptionMultiplier` без вероятностной экономии.
  - `CraftRequest` (`ICraftMode`) передаёт `ResourceConsumptionMultiplier` и `FreeIngredientChancePercent`; `StubCraftMode` применяет их через `ResourceConsumptionCalculator`.
  - `ShopContentValidator` проверяет новые поля `CampaignConfig`, `BiomeConfig`, а также все `ModifierEntry` в `OrderAsset` и `FixedVisitSlot` (включая запрет `Percent` для `FreeIngredientChance`).

### Что НЕ входит в узел 04

- Реальная мини-игра крафта и её внутренние этапы/ошибки (Узел 05).
- Задание отдельного базового времени обслуживания на уровне каждого гостя или товара (отложено до уточнения с геймдизайнером; в Узле 04 база времени задаётся в `BiomeConfig`).
- Конкретные модификаторы особых скинов NPC, 6 скинов Хорни, аутфиты и экран переодевания (Узел 06).
- Конкретные 9 статусов клиентов, таблицы вероятностей/несовместимостей и спецмеханики статусов (Узел 07).
- Интерактивные эпизоды подглядывания и QTE (Узел 08).
- Интерфейс компьютера, фото, переписка и вебкам (Узел 09).
- Квест-лог и сюжетные условия/развилки (Узел 10).

## Сборки и границы знаний

Добавляется одна новая лёгкая сборка `Game.Modifiers` без ссылок на другие игровые узлы (на нижнем уровне рядом с `Game.Ids`). Ссылка `Game.Shop -> Game.Modifiers` добавляется; `Game.Shop` и `Game.Economy` по-прежнему не знают друг о друге. `Game.Player` и `Game.MainMenu` не меняются.

| Сборка | Роль в Узле 04 | На кого ссылается | Запрещённые зависимости |
|---|---|---|---|
| `Game.Modifiers` | `ModifierTarget`, `ModifierOperation`, `ModifierEntry`, `VisitModifierContext`, `IVisitModifierSource`, `VisitModifierRegistry`, `ModifierEvaluator` (формула `База × (1 + Σ% / 100) + Σплоских`) | ни на один игровой узел | контент магазина, экономику, `Game.Player`, `Game.Host`, вид, Naninovel, DOTween |
| `Game.Host` | `IScenePlayer.StopAndHideAsync()` и `GameHost.InterruptSceneAsync()` для прерывания активной сцены диалога в рабочем дне без выхода в меню и без сброса переменных сценария | `Game.Player` | правила и состояние магазина/модификаторов, окна, Naninovel |
| `Game.Novel` | `NovelScenePlayer.StopAndHideAsync()` и мгновенное скрытие в `NovelStage.HideAllActors(immediate: true)` без вызова `StateManager.ResetState()` | `Game.Host`, Naninovel | игрока, магазин, модификаторы, окна |
| `Game.Shop` | `ServiceTimer`, `VisitParameters`, `VisitParametersCalculator`, `VisitConfigModifierSource`, поля таймера/модификаторов в `BiomeConfig`, `CampaignConfig`, `OrderAsset`, `FixedVisitSlot`, `PlannedVisit`, `PlannedVisitSnapshot`, `PendingScriptedRetry`, `DayQueueBuilder`, `ServiceResultKind.FailedTimeout`, `CraftRequest`, `ServiceSession.FailByTimeout()`, учёт `FailedTimeout` в `ProgressionSection`, проверки в `ShopContentValidator` | `Game.Ids`, `Game.Player`, `Game.Modifiers` | `Game.Economy`, вид, спрайты, `Game.Host`, Naninovel, DOTween |
| `Game.Economy` | Расширение `ResourceConsumptionCalculator.CalculateConsumption` параметрами `freeIngredientChancePercent` (`0..100`) и `System.Random` | `Game.Ids`, `Game.Player` | `Game.Shop`, `Game.Modifiers`, вид, спрайты, `Game.Host`, Naninovel, DOTween |
| `Game.ShopView` | `ServiceTimerState` (`Hidden`, `Normal`, `Warning`), блок таймера в `ShopHudView` (`SetTimer` / `HideTimer`, порог `_timerWarningThresholdSeconds`), `SetTimer` / `HideTimer` и событие `FrameTicked` в `ShopDayView` | `Game.Player`, `StarterKit.UI`, `StarterKit.Localization`, `StarterKit.Tooltips`, `Vortex.Tools.StateSwitcher`, `UnityEngine.UI`, `Unity.TextMeshPro` | `Game.Entry`, `Game.Host`, Naninovel, команды изменения модели и файловое хранилище |
| `Game.Entry` | общий `VisitModifierRegistry` в `ShopDayComposition`, доступный через `ShopDayController.VisitModifiers`, управление таймером, паузой, прерыванием диалога/крафта и детерминированным рецептом на столе в `ServiceController`, расчёт расхода/экономии в `StubCraftMode` | все игровые сборки, `StarterKit.*` | на неё не ссылается никто |

## Потоки данных

- **Подготовка параметров визита:** до создания `ServiceSession` контроллер собирает модификаторы из всех подключённых источников, рассчитывает неизменяемый снимок эффективных параметров визита по формуле `База × (1 + Σ%) + Σплоских` с защитными границами (базовые ассеты не меняются) и передаёт его в `ServiceSession` и чистую модель таймера.
- **Ход таймера и таймаут (`2В`):** внешний кадровый тикер сообщает шаг времени в `ServiceController`. Пока идёт визит с активным таймером, игра не на паузе (`!GameHost.IsPaused`) и фаза относится к активным (`Dialog`, `HypothesisSelection`, `ProductSelection` в т.ч. при открытом магазине ресурсов, `Crafting`), контроллер двигает чистую модель таймера и обновляет `ShopHudView`. При достижении `0` контроллер немедленно прерывает активную сцену диалога (через `GameHost` без сброса переменных) или активную фазу / `ICraftMode` (через отдельный токен таймаута, не смешивая с выходом в меню) и переводит `ServiceSession` в `FailedTimeout`.
- **Награды и расход ингредиентов:** при успехе `ServiceSession` применяет модификаторы оплаты к награде; в `CraftRequest` передаются вычисленные множитель расхода и шанс экономии (`4А`), которые `StubCraftMode` (и в Узле 05 — мини-игра крафта) передаёт в `ResourceConsumptionCalculator`. Итог (`CoinsDelta`, `LustDelta`, `ConsumedIngredients`, перенос заскриптованного визита) применяется атомарно через `GameHost.ChangeTogether`.

## Швы и точки расширения

| Граница / шов | Где объявляется | Кто реализует / использует | Зачем |
|---|---|---|---|
| `IVisitModifierSource` | `Game.Modifiers` | `VisitConfigModifierSource` (`Game.Shop`), стендовые/тестовые источники; в Узлах 06, 07, 10 — скины NPC, аутфиты Хорни, статусы клиентов и сюжетные условия | Подключение новых источников модификаторов к визиту без изменения `ServiceSession`, `ShopDayController` и `Game.Economy` |
| `IScenePlayer` | `Game.Host` | `NovelScenePlayer` (`Game.Novel`) | Прерывание идущей сцены диалога через `StopAndHideAsync()` со скрытием актёров и UI без сброса сюжетных переменных кампании |
| `ICraftMode` / `CraftRequest` | `Game.Shop` | `StubCraftMode` (`Game.Entry`); в Узле 05 — мини-игра крафта | Передача эффективных параметров расхода и шанса экономии ингредиентов в крафт и отмена по токену таймаута |
| `ResourceConsumptionCalculator` | `Game.Economy` | `StubCraftMode`, `ServiceController` (`Game.Entry`); в Узле 05 — мини-игра крафта | Единая точка расчёта детерминированного и фактического расхода рецепта с учётом множителя и шанса экономии |

## Принятые структурные решения владельца

- **Сборки (`1А`):** новая лёгкая сборка `Game.Modifiers` без ссылок на другие игровые узлы (как `Game.Ids`); таймер и расширение `Mood` живут в `Game.Shop`.
- **Этапы хода таймера (`2В`):** таймер тикает на всём обслуживании от появления гостя, включая диалог Naninovel, выбор гипотезы, выбор товара (включая открытое окно магазина ресурсов) и крафт; замораживается на паузе (`Escape`) и останавливается перед реакцией/уходом. При истечении времени прерывает любую активную фазу, включая диалог.
- **Базовое время таймера (п. 3):** на текущем этапе задаётся одним полем на уровне биома в `BiomeConfig` (0 = без таймера; для сюжетных гостей отключаемо); решение о задании времени на уровне отдельных гостей или товаров отложено до уточнения с геймдизайнером.
- **Экономия ингредиентов (`4А`):** поддерживаются оба параметра — детерминированный множитель расхода рецепта и вероятностный шанс бесплатной экономии ингредиента.
- **Формула модификаторов (`5Б`):** `База × (1 + Сумма процентов) + Сумма плоских` — проценты применяются к чистой базе, плоские добавки прибавляются поверх без искажения.
