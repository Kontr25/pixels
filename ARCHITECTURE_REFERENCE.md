# Как устроен проект

Живые таблицы: папки, узлы, сборки, швы. Правила, по которым они меняются, — в `CLAUDE.md` §2–§5.

## Путь игрока

```
запуск ──► меню ──«Новая игра» (ConfirmDialog при наличии сейва)──► проверка кампании ──► сброс диска и старт
             │                                                                                    │
             └──«Продолжить»──► чтение autosave.json ──► проверка кампании ───────────────────────┤
                                                                                                  ▼
  утро (точка 1) ──► пустой магазин (точка 2) ──«Следующий»──► обслуживание (диалог → гипотеза → товар → крафт → реакция)
                               ▲                                                                  │
                               └──────────────────── ChangeTogether (точка 3) ◄───────────────────┘
                                                                                                  │ (гости закончились)
                                                                                  экран конца дня (NextDay / NextBiome / CampaignComplete)
                                                                                                  │
                                                                    Escape ──► пауза ──«В меню»──► меню (без начисления незавершённого визита)
```

1. `GameEntry` ждёт подъёма Naninovel, создаёт `FilePlayerStateStorage` и `GameHost` (с внутренней `SceneVariablesSection`), подключает к `PlayerState` разделы `ShopNoRepeatSection`, `ProgressionSection`, `InventorySection` (со стартовым снимком из `EconomyConfig`) и `WardrobeSection` (со стартовым снимком из `HorneyAppearanceCatalog`) и связывает хозяина с `MainMenuController`, `PauseController` и `ShopDayController` (включая `ResourceShopController` и `WardrobeController`).
2. При старте `GameHost` в фоне проверяет наличие валидного `autosave.json` и уведомляет `MainMenuController` через `CanContinueChanged`. При нажатии «Новая игра» и наличии сохранения `MainMenuController` запрашивает подтверждение в `ConfirmDialog`.
3. `ShopDayController` валидирует всю кампанию, экономику, внешность Хорни, рецепты, варианты, предпочтения гостей и все каталоги вида с глобальной уникальностью 5 каталогов подсказок (`ShopContentLookValidator.ValidateCampaign`). При ошибках логирует отчёт, показывает `ErrorDialog` и возвращает в меню без изменения файлов на диске. При «Новой игре» очищает прошлые сохранения (`ClearAll`), сбрасывает сцены и `PlayerState`; при «Продолжить» читает `autosave.json` до изменения памяти, восстанавливает состояние и переменные Naninovel, нормализует гардероб (`WardrobeController.NormalizeOnDayStart`) и продолжает день (с зажатием индексов и безопасной пересборкой остатка очереди при изменившихся конфигах).
4. В течение дня `ShopDayController` и `ShopCampaignDayPreparer` фиксируют 3 спокойные точки через `GameHost.ChangeTogether`: сборку очереди дня (плюс `final_day_start.json` в последний день кампании), завершение утра и итог каждого визита (валюты, безопасное списание `ConsumedIngredients` через `InventorySection.TakeUpTo` и перенос неуспешных заскриптованных визитов, включая `FailedNoResources`, в пределах биома). Каждая покупка корзины, обмен валют в `ResourceShopController`, покупка и переодевание в `WardrobeController` также атомарно пишутся через `GameHost.ChangeTogether`; в «Пустом магазине» окна гардероба и магазина ресурсов взаимоисключающи, а перед каждым визитом в Naninovel однонаправленно пишутся скин/аутфит Хорни и флаги предпочтений гостя (сбрасываются в `false` вне визита).
5. На экране конца дня игрок переходит к следующему дню, следующему биому (со сбросом переносов уходящего биома) либо видит `CampaignComplete` — в финале `autosave.json` откатывается к `final_day_start.json`, чтобы «Продолжить» честно запускало начало финального дня с исходными ресурсами.
6. `Escape` сначала закрывает верхнее окно со слоем `EscapeLayer` (например, панель магазина ресурсов со сбросом корзины), а при отсутствии открытых окон ставит игру на паузу; выход в меню обрывает текущий визит без начисления наград и без списания рецепта.

## Узлы и сборки

Код игры лежит в `Assets/Code/`, редакторские инструменты — в `Assets/Tools/`. Пространство имён равно имени сборки.

| Сборка | Что делает | На кого ссылается | Чего не знает |
|---|---|---|---|
| `Game.Ids` | справочник строковых ключей проекта (`IdCatalog`, `IdCategory`, `IdFieldBinding`, `IdFieldKind`: `Guest`, `Product`, `Order`, `GuestSkin`, `Day`, `Biome`, `ScriptedVisit`, `Ingredient`, `ProductVariant`, `HorneySkin`, `HorneyOutfit`; `IdCheck`) | ни на кого | контент, правила, вид, хозяина, Odin Editor |
| `Game.Modifiers` | единый слой модификаторов параметров визита: `ModifierTarget` (7 целей), `ModifierOperation` (`Percent`, `Flat`), `ModifierEntry` (+ `SourceKey`), `VisitModifierContext` (+ `HorneySkinId`, `HorneyOutfitId`), шов `IVisitModifierSource`, реестр `VisitModifierRegistry`, расчётчик `ModifierEvaluator` (`База × (1 + Σ% / 100) + Σплоских`) | ни на кого | контент магазина, внешность, экономику, `Game.Player`, `Game.Host`, вид, Naninovel, DOTween |
| `Game.Player` | ядро данных игрока (`PlayerState`, `PlayerStartingDataAsset`, `IPlayerStateSection`, снимки состояния) и слой хранения `Storage/` (`IPlayerStateStorage`, `FilePlayerStateStorage`, `PlayerSaveLayout`, `PlayerSnapshotCheck`, `PlayerStateRead`, `PlayerStateReadResult`) | ни на кого | контент, правила магазина и экономики, хозяина, вид, Naninovel |
| `Game.Host` | хозяин игры (`GameHost`): стадии (`Menu`, `Transition`, `ShopDay`), фоновая проверка сохранения (`IsCheckingAutosave`), владелец `PlayerState` и `IScenePlayer` (включая `InterruptSceneAsync` для прерывания диалога без сброса переменных), `SceneVariablesSection`, единая защищённая очередь `GameSaveQueue` (автосохранения, точка финала, контрольные точки), `GameSave`, `ChangeTogether` | `Game.Player` | правила и состояние магазина, модификаторов, внешности и экономики, окна, Naninovel |
| `Game.Novel` | проигрыватель сцен (`NovelScenePlayer` с `StopAndHideAsync` без `ResetState`, `NovelSceneVariables`, `NovelStage`); единственное место с кодом Naninovel | `Game.Host`, Naninovel | игрока, магазин, модификаторы, окна |
| `Game.MainMenu` | окна главного меню (включая индикатор фоновой загрузки) и паузы: показывают и сообщают о нажатиях | `StarterKit.UI`, `Vortex.Tools.StateSwitcher`, DOTween | хозяина, игрока, магазин, Naninovel |
| `Game.Economy` | чистые правила и конфиги экономики: `IngredientCatalog`, `IngredientDefinition`, `IngredientAvailabilityMode`, `EconomyConfig`, `IngredientAmount`, `CurrencyExchangeRate`, секция `InventorySection : IPlayerStateSection` (`"economy_inventory"`, снимки, безопасное `TakeUpTo`), `ShoppingCart`, `IngredientAvailabilityRules`, `CurrencyExchangeRules` (анти-арбитраж), `RecipeEconomyRules` (проверка рецептов, предзаполнение, тупик `IsNoResourcesDeadlock`), `ResourceConsumptionCalculator` (множитель расхода + вероятностная экономия 1 случайной единицы ингредиента) | `Game.Ids`, `Game.Player` | `Game.Shop`, `Game.Appearance`, `Game.Modifiers`, вид, спрайты, `Game.Host`, Naninovel, DOTween |
| `Game.Appearance` | чистые правила и конфиги внешности Хорни: `AppearanceAvailabilityMode`, `HorneyOutfitDefinition`, `HorneySkinDefinition`, `HorneyAppearanceCatalog`, секция `WardrobeSection : IPlayerStateSection` (`"appearance_wardrobe"`, `WardrobeSnapshot`, `SkinLastOutfitSnapshot`), `WardrobeItemState`, `WardrobeItemStatus`, `WardrobeRules` (доступность, покупка без автонадевания, переодевание с памятью аутфита, нормализация), `AppearanceContentValidator` (стартовый облик, циклы `RequiredSkinId`, дубли), источник `HorneyAppearanceModifierSource : IVisitModifierSource` | `Game.Ids`, `Game.Player`, `Game.Modifiers` | `Game.Shop`, `Game.Economy`, вид, спрайты, `Game.Host`, Naninovel, DOTween |
| `Game.Shop` | чистые правила и конфиги кампании и дня: `CampaignConfig` (включая правила таймера, дефолтные модификаторы предпочтений и 4 опциональных имени переменных Naninovel), `BiomeConfig` (`ServiceTimeSeconds`), `ShopDayConfig`, `FixedVisitSlot` (`DisableTimer`, `VisitModifiers`), `VisitQueuePlacement`, `ProductAsset` (`BaseRecipe`, `Variants`, `GetEffectiveRecipe`), `RecipeIngredient`, `ProductVariantDefinition`, `ProductVariantRecipeMode`, `OrderAsset` (`VisitModifiers`, `AppearancePreferences`), `OrderProductOption` (+ `VariantId`), `GuestAsset` (`SkinModifiers`, `AppearancePreferences`), `GuestSkinModifierRule`, `AppearancePreferenceKind`, `GuestAppearancePreference`, `GuestPreferenceEvaluation`, `GuestCatalog`, `NoRepeatPool`, `ShopNoRepeatSection`, `ProgressionSection` (+ снимки, `PendingScriptedRetry` и учёт `FailedTimeout`), `DayQueueBuilder`, `ShopContentValidator`, `ShopDaySession`, `ServiceTimer`, `VisitParameters`, `VisitParametersCalculator`, `VisitConfigModifierSource`, `GuestSkinModifierSource`, `GuestPreferenceModifierSource`, `ServiceSession` (пониженный `StartMood`, модифицируемый штраф и награды, `FailByNoResources`, `FailByTimeout`), `ServiceOutcome`, `ServiceResultKind` (+ `FailedNoResources`, `FailedTimeout`), шов `ICraftMode` (`CraftRequest` с параметрами расхода/экономии, `CraftResult`) | `Game.Ids`, `Game.Player`, `Game.Modifiers` | `Game.Appearance`, `Game.Economy`, вид, спрайты, префабы, UI-тексты, `Game.Host`, файлы на диске, Naninovel, DOTween |
| `Game.ShopView` | экран дня `ShopDayView` (общая кнопка-компьютер магазина ресурсов, кнопка гардероба, слот Хорни `SetHorneyAppearance`, `SetTimer`/`HideTimer`, кадровое событие `FrameTicked`), HUD прогрессии, валют, «Настроя» и таймера `ShopHudView` (`ServiceTimerState`), панель итогов `DayEndPanelView` (`DayEndMode`), панели дедукции и заглушек на `UIStateSwitcher` (`ProductSlotState.InsufficientIngredients`, кнопка тупика), всплывающая панель `ResourceShopPanelView` + `ResourceShopItemView`, черновая всплывающая панель `WardrobePanelView` + `WardrobeItemView` (`WardrobeItemVisualState`, `WardrobeActionButtonState` с `Claim`, `EscapeLayer`), `BiomeLookCatalog`, `ProductLookCatalog`, `ProductVariantLookCatalog`, `IngredientLookCatalog`, `HorneySkinLookCatalog`, `HorneyOutfitLookCatalog`, `GuestLookCatalog` | `StarterKit.UI`, `StarterKit.Localization`, `StarterKit.Tooltips`, `Vortex.Tools.StateSwitcher`, UGUI, TMP, DOTween | `Game.Appearance`, `Game.Modifiers`, `Game.Economy`, `Game.Shop`, `Game.Host`, `Game.Player`, Naninovel |
| `Game.Entry` | точка сборки `GameEntry`, контроллеры (`MainMenuController`, `PauseController`, `ShopDayController` с `VisitModifierRegistry`, `ServiceController`, `ResourceShopController`, `WardrobeController`), `AppearanceSceneVariablesSync`, `ShopCampaignDayPreparer`, `ShopContentLookValidator` (включая глобальную уникальность 5 каталогов подсказок), `ShopSceneLoader`, `StubCraftMode` | все игровые сборки, `StarterKit.Localization`, `StarterKit.UI`, `StarterKit.Tooltips` | на неё не ссылается никто |
| `Game.Tools.Inspector.Editor` | editor-only выпадающие списки Odin Inspector по `IdCatalog` (`IdDropdown*`, `IdFieldProcessor`, `IdFieldTable` включая 10 полей внешности и предпочтений, `IdCatalogSource`, `IdOptions`) | `Game.Ids`, Odin Editor | не попадает в билд; на неё не ссылается никто |

### Модуль подсказок (`StarterKit.Tooltips` в пакете `com.buraev.starter-kit`)

- **Назначение:** переносимая MVC-система подсказок при наведении. Ссылается только на `StarterKit.Localization`, `StarterKit.UI`, `Vortex.Tools.StateSwitcher`, `UnityEngine.UI` и `Unity.TextMeshPro`; игровых сборок не знает.
- **Устройство:**
  - `TooltipConfig` (`Assets/_Configs/Tooltips/TooltipConfig.asset`) хранит список каталогов всех типов окон (`StandardTooltipCatalog`, `ProductLookCatalog`, `ProductVariantLookCatalog`, `IngredientLookCatalog`, `HorneySkinLookCatalog`, `HorneyOutfitLookCatalog`), задержку и отступы;
  - под каждый тип окна — свой каталог (`TooltipCatalog<TEntry, TViewData>` с префабом `TooltipView<TViewData>` и записями); базовый тип `StandardTooltipCatalog` + `StandardTooltipView` идёт в пакете; игровые `ProductLookCatalog`, `ProductVariantLookCatalog`, `IngredientLookCatalog`, `HorneySkinLookCatalog` и `HorneyOutfitLookCatalog` (`Game.ShopView`) наследуются от `TooltipCatalog<..., StandardTooltipData>` и рендерятся тем же `StandardTooltipView` (каталоги товаров и вариантов поддерживают динамическое добавление строк рецепта `есть / нужно` через `formatArgs`);
  - `TooltipRegistry` при старте индексирует все каталоги и проверяет уникальность ID;
  - `TooltipHost` на канвасе `Interface` сцены `Entry` (слоем `Tooltips` под окном `Pause`) саморегистрируется в статическом `TooltipController`; при открытии паузы `PauseController` вызывает `TooltipController.HideAll()`;
  - `TooltipTrigger` вешается рядом с `StateButton`, `SelectableStateButton` или на любую иконку и поддерживает передачу `formatArgs` в `SetTooltip`; у окон подсказок принудительно отключены `blocksRaycasts`, `interactable` и `raycastTarget`.

## Швы

| Интерфейс | Где | Кто реализует | Зачем |
|---|---|---|---|
| `IScenePlayer` | `Game.Host` | `NovelScenePlayer` (`Game.Novel`) | граница с Naninovel: хозяин просит сыграть сцену, прервать её со скрытием актёров без сброса переменных (`StopAndHideAsync`), поставить на паузу и читать/писать переменные сценария, не видя движка (одна реализация — осознанное исключение) |
| `IVisitModifierSource` | `Game.Modifiers` | `VisitConfigModifierSource` (`Game.Shop`), `GuestSkinModifierSource` (`Game.Shop`), `HorneyAppearanceModifierSource` (`Game.Appearance`), `GuestPreferenceModifierSource` (`Game.Shop`), стендовые/тестовые источники и будущие источники статусов и сюжета | подключение поставщиков модификаторов параметров визита без изменения `ServiceSession`, `ShopDayController` и `Game.Economy` |
| `IPlayerStateSection` | `Game.Player` | `SceneVariablesSection` (`Game.Host`), `ShopNoRepeatSection` (`Game.Shop`), `ProgressionSection` (`Game.Shop`), `InventorySection` (`Game.Economy`), `WardrobeSection` (`Game.Appearance`) и будущие секции механик | подключаемые разделы состояния игрока без правок сборки `Game.Player` |
| `IPlayerStateStorage` | `Game.Player` | `FilePlayerStateStorage` (`Game.Player`), `MemoryPlayerStateStorage` (временные автопроверки) | изолирует `GameHost`, автосохранения и контрольные точки от файловой системы |
| `ICraftMode` | `Game.Shop` | `StubCraftMode` (`Game.Entry`); в узле 05 — мини-игра крафта | граница режима изготовления товара: принимает `CraftRequest` (товар, вариант, рецепт, множитель расхода, шанс бесплатной экономии, коллбэк магазина) и возвращает `CraftResult` (исход и `ConsumedIngredients`) |

## Конфиги и сцены

- `Assets/Scenes/Entry.unity` (первая в Build Settings) — хост-камера, единственный `EventSystem`, `Audio`, `Startup` (`NovelStartup`, `EscapeListener`, `GameEntry`), инициализатор Naninovel и канвас `Interface` (`MainMenu`, `Tooltips`, `Pause`, `ConfirmDialog`, `ErrorDialog`).
- `Assets/Scenes/ShopDay.unity` (вторая в Build Settings, загружается аддитивно) — канвас рабочего дня (`sortOrder = 10`, под `Interface`) с инстансом префаба `ShopDayScreen.prefab` (`ShopDayView`, включает инстансы `ResourceShopPanel.prefab` и `WardrobePanel.prefab`), без собственной камеры и `EventSystem`.
- Префабы: `Assets/_Content/Prefabs/Dialogs/ConfirmDialog.prefab`, `ErrorDialog.prefab`, `Assets/_Content/Prefabs/ShopDay/ShopDayScreen.prefab`, `ResourceShopPanel.prefab`, `ResourceShopItem.prefab`, `WardrobePanel.prefab`, `WardrobeItem.prefab`.
- Конфиги лежат в `Assets/_Configs/`: `Ids/IdCatalog.asset`, `Player/PlayerStartingData.asset`, `Appearance/` (`HorneyAppearanceCatalog`, `HorneySkinLookCatalog`, `HorneyOutfitLookCatalog`), `Economy/` (`IngredientCatalog`, `EconomyConfig`, `IngredientLookCatalog`), `Shop/` (`CampaignConfig`, `Biomes/`, `Days/`, `GuestCatalog`, `Guests/`, `Products/`, `Orders/`, `BiomeLookCatalog`, `GuestLookCatalog`, `ProductLookCatalog`, `ProductVariantLookCatalog`), `Tooltips/TooltipConfig.asset`.
- Сцены Naninovel, указанные в конфигах дня/заказов, заканчиваются `@stop`; отказ в диалоге передаётся через булеву переменную сценария, имя которой задано в `CampaignConfig.RefuseVariableName` (сбрасывается в `false` перед каждым диалогом).

## Сохранение

- Реализовано на базе `IPlayerStateStorage` (`FilePlayerStateStorage` в папке `<Application.persistentDataPath>/Saves` с настраиваемыми параметрами в `GameEntry`), `GameSaveQueue` и `GameSave`.
- Хранимые файлы: `autosave.json` (активное прохождение), `final_day_start.json` (служебная точка начала последнего дня кампании) и `checkpoints/<checkpointId>.json` (защищённые именованные контрольные точки с белым списком ASCII `[a-z0-9_-]{1,64}` и запретом зарезервированных имён Windows).
- Запись идёт в фоновом потоке под общим замком, атомарной подменой `.tmp` с повторами при блокировке системой и защитой закрытия приложения через `Application.wantsToQuit`.
- Чтение проверяет целостность JSON и всех секций через `PlayerSnapshotCheck` до любых изменений в памяти; повреждённый файл не изменяется на диске.
- Версионирование сохранений отсутствует (`CLAUDE.md` §5 п.11): неизвестные блоки секций переносятся без потерь, отсутствующие поля берут значения по умолчанию, лишние игнорируются.

## Локализация: два конфига

| Что переводит | Конфиг | Куда складывает |
|---|---|---|
| тексты игры: кнопки, окна | `Assets/_Configs/Localization/LocalizationSheets` | `Localization.asset` |
| сцены: реплики, выборы | `Assets/_Configs/Narrative/NarrativeSheets` | `Assets/Scenario` и папка переводов Naninovel |

Язык один на всю игру: его меняет `TextDictionary.Change`, Naninovel повторяет. Списки языков в двух конфигах должны совпадать.
