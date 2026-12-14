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

1. `GameEntry` ждёт подъёма Naninovel, создаёт `FilePlayerStateStorage` и `GameHost` (с внутренней `SceneVariablesSection`), подключает к `PlayerState` разделы `ShopNoRepeatSection` и `ProgressionSection` и связывает хозяина с `MainMenuController`, `PauseController` и `ShopDayController`.
2. При старте `GameHost` в фоне проверяет наличие валидного `autosave.json` и уведомляет `MainMenuController` через `CanContinueChanged`. При нажатии «Новая игра» и наличии сохранения `MainMenuController` запрашивает подтверждение в `ConfirmDialog`.
3. `ShopDayController` валидирует всю кампанию (`ShopContentLookValidator.ValidateCampaign`). При ошибках логирует отчёт, показывает `ErrorDialog` и возвращает в меню без изменения файлов на диске. При «Новой игре» очищает прошлые сохранения (`ClearAll`), сбрасывает сцены и `PlayerState`; при «Продолжить» читает `autosave.json` до изменения памяти, восстанавливает состояние и переменные Naninovel и продолжает день (с зажатием индексов и безопасной пересборкой остатка очереди при изменившихся конфигах).
4. В течение дня `ShopDayController` и `ShopCampaignDayPreparer` фиксируют 3 спокойные точки через `GameHost.ChangeTogether`: сборку очереди дня (плюс `final_day_start.json` в последний день кампании), завершение утра и итог каждого визита (включая перенос неуспешных заскриптованных визитов в пределах биома).
5. На экране конца дня игрок переходит к следующему дню, следующему биому (со сбросом переносов уходящего биома) либо видит `CampaignComplete` — в финале `autosave.json` откатывается к `final_day_start.json`, чтобы «Продолжить» честно запускало начало финального дня с исходными ресурсами.
6. `Escape` ставит игру на паузу; выход в меню обрывает текущий визит без начисления наград и без записи сохранения.

## Узлы и сборки

Код игры лежит в `Assets/Code/`, редакторские инструменты — в `Assets/Tools/`. Пространство имён равно имени сборки.

| Сборка | Что делает | На кого ссылается | Чего не знает |
|---|---|---|---|
| `Game.Ids` | справочник строковых ключей проекта (`IdCatalog`, `IdCategory`, `IdFieldBinding`, `IdFieldKind`: `Guest`, `Product`, `Order`, `GuestSkin`, `Day`, `Biome`, `ScriptedVisit`; `IdCheck`) | ни на кого | контент, правила, вид, хозяина, Odin Editor |
| `Game.Player` | ядро данных игрока (`PlayerState`, `PlayerStartingDataAsset`, `IPlayerStateSection`, снимки состояния) и слой хранения `Storage/` (`IPlayerStateStorage`, `FilePlayerStateStorage`, `PlayerSaveLayout`, `PlayerSnapshotCheck`, `PlayerStateRead`, `PlayerStateReadResult`) | ни на кого | контент, правила магазина, хозяина, вид, Naninovel |
| `Game.Host` | хозяин игры (`GameHost`): стадии (`Menu`, `Transition`, `ShopDay`), владелец `PlayerState` и `IScenePlayer`, `SceneVariablesSection`, фоновая очередь `GameSaveQueue`, `GameSave`, `ChangeTogether`, автосохранения, служебная точка финала и одноразовые контрольные точки | `Game.Player` | правила и состояние магазина, окна, Naninovel |
| `Game.Novel` | проигрыватель сцен (`NovelScenePlayer`, `NovelSceneVariables`, `NovelStage`); единственное место с кодом Naninovel | `Game.Host`, Naninovel | игрока, магазин, окна |
| `Game.MainMenu` | окна главного меню и паузы: показывают и сообщают о нажатиях | `StarterKit.UI`, `Vortex.Tools.StateSwitcher` | хозяина, игрока, магазин, Naninovel |
| `Game.Shop` | чистые правила и конфиги кампании и дня: `CampaignConfig`, `BiomeConfig`, `ShopDayConfig`, `FixedVisitSlot`, `VisitQueuePlacement`, `ProductAsset`, `OrderAsset`, `GuestAsset`, `GuestCatalog`, `NoRepeatPool`, `ShopNoRepeatSection`, `ProgressionSection` (+ снимки и `PendingScriptedRetry`), `DayQueueBuilder`, `ShopContentValidator`, `ShopDaySession`, `ServiceSession`, `ServiceOutcome`, шов `ICraftMode` | `Game.Ids`, `Game.Player` | вид, спрайты, префабы, UI-тексты, `Game.Host`, файлы на диске, Naninovel, DOTween |
| `Game.ShopView` | экран дня `ShopDayView`, HUD прогрессии и валют `ShopHudView`, панель итогов `DayEndPanelView` (`DayEndMode`), панели дедукции и заглушек на `UIStateSwitcher`, `BiomeLookCatalog`, `ProductLookCatalog` (подсказки + иконки), `GuestLookCatalog`, `ShopLocalization` | `StarterKit.UI`, `StarterKit.Localization`, `StarterKit.Tooltips`, `Vortex.Tools.StateSwitcher`, UGUI, TMP, DOTween | `Game.Shop`, `Game.Host`, `Game.Player`, Naninovel |
| `Game.Entry` | точка сборки `GameEntry`, контроллеры (`MainMenuController`, `PauseController`, `ShopDayController`, `ServiceController`), `ShopCampaignDayPreparer`, `ShopContentLookValidator`, `ShopSceneLoader`, `StubCraftMode` | все игровые сборки, `StarterKit.UI`, `StarterKit.Tooltips` | на неё не ссылается никто |
| `Game.Tools.Inspector.Editor` | editor-only выпадающие списки Odin Inspector по `IdCatalog` (`IdDropdown*`, `IdFieldProcessor`, `IdFieldTable`, `IdCatalogSource`, `IdOptions`) | `Game.Ids`, Odin Editor | не попадает в билд; на неё не ссылается никто |

### Модуль подсказок (`StarterKit.Tooltips` в пакете `com.buraev.starter-kit`)

- **Назначение:** переносимая MVC-система подсказок при наведении. Ссылается только на `StarterKit.Localization`, `StarterKit.UI`, `Vortex.Tools.StateSwitcher`, `UnityEngine.UI` и `Unity.TextMeshPro`; игровых сборок не знает.
- **Устройство:**
  - `TooltipConfig` (`Assets/_Configs/Tooltips/TooltipConfig.asset`) хранит список каталогов всех типов окон (`StandardTooltipCatalog`, `ProductLookCatalog`), задержку и отступы;
  - под каждый тип окна — свой каталог (`TooltipCatalog<TEntry, TViewData>` с префабом `TooltipView<TViewData>` и записями); базовый тип `StandardTooltipCatalog` + `StandardTooltipView` идёт в пакете; игровой `ProductLookCatalog` (`Game.ShopView`) наследуется от `TooltipCatalog<ProductLookEntry, StandardTooltipData>` и рендерится тем же `StandardTooltipView`;
  - `TooltipRegistry` при старте индексирует все каталоги и проверяет уникальность ID;
  - `TooltipHost` на канвасе `Interface` сцены `Entry` (слоем `Tooltips` под окном `Pause`) саморегистрируется в статическом `TooltipController`; при открытии паузы `PauseController` вызывает `TooltipController.HideAll()`;
  - `TooltipTrigger` вешается рядом с `StateButton`, `SelectableStateButton` или на любую иконку; у окон подсказок принудительно отключены `blocksRaycasts`, `interactable` и `raycastTarget`.

## Швы

| Интерфейс | Где | Кто реализует | Зачем |
|---|---|---|---|
| `IScenePlayer` | `Game.Host` | `NovelScenePlayer` (`Game.Novel`) | граница с Naninovel: хозяин просит сыграть сцену, поставить на паузу и читать/писать переменные сценария, не видя движка (одна реализация — осознанное исключение) |
| `IPlayerStateSection` | `Game.Player` | `SceneVariablesSection` (`Game.Host`), `ShopNoRepeatSection` (`Game.Shop`), `ProgressionSection` (`Game.Shop`) и будущие секции механик | подключаемые разделы состояния игрока без правок сборки `Game.Player` |
| `IPlayerStateStorage` | `Game.Player` | `FilePlayerStateStorage` (`Game.Player`), `MemoryPlayerStateStorage` (временные автопроверки) | изолирует `GameHost`, автосохранения и контрольные точки от файловой системы |
| `ICraftMode` | `Game.Shop` | `StubCraftMode` (`Game.Entry`); в узле 05 — мини-игра крафта | граница режима изготовления товара: заглушка и будущая мини-игра подключаются по одному контракту (одна реализация до узла 05 — осознанное исключение) |

## Конфиги и сцены

- `Assets/Scenes/Entry.unity` (первая в Build Settings) — хост-камера, единственный `EventSystem`, `Audio`, `Startup` (`NovelStartup`, `EscapeListener`, `GameEntry`), инициализатор Naninovel и канвас `Interface` (`MainMenu`, `Tooltips`, `Pause`, `ConfirmDialog`, `ErrorDialog`).
- `Assets/Scenes/ShopDay.unity` (вторая в Build Settings, загружается аддитивно) — канвас рабочего дня (`sortOrder = 10`, под `Interface`) с инстансом префаба `ShopDayScreen.prefab` (`ShopDayView`), без собственной камеры и `EventSystem`.
- Префабы диалогов: `Assets/_Content/Prefabs/Dialogs/ConfirmDialog.prefab` и `ErrorDialog.prefab`.
- Конфиги лежат в `Assets/_Configs/`: `Ids/IdCatalog.asset`, `Player/PlayerStartingData.asset`, `Shop/` (`CampaignConfig`, `Biomes/`, `Days/`, `GuestCatalog`, `Guests/`, `Products/`, `Orders/`, `BiomeLookCatalog`, `GuestLookCatalog`, `ProductLookCatalog`).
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
