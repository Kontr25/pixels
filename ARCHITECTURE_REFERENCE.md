# Как устроен проект

Живые таблицы: папки, узлы, сборки, швы. Правила, по которым они меняются, — в `CLAUDE.md` §2–§5.

## Путь игрока

```
запуск ──► меню ──«Новая игра»──► проверка контента ──► день магазина (ShopDay.unity)
                                                             │
  утренний инструктаж ──► пустой магазин ──«Следующий»──► обслуживание (диалог → гипотеза → товар → крафт → реакция)
                                ▲                                                              │
                                └────────────────────────── итог в PlayerState ◄───────────────┘
                                                             │ (гости закончились)
                                                        экран конца дня ──► заново / в меню
                                                             │
                                               Escape ──► пауза ──«В меню»──► меню (без начисления незавершённого визита)
```

1. `GameEntry` ждёт, пока поднимется Naninovel, собирает `GameHost` (подключая `ShopNoRepeatSection` к `PlayerState`) и связывает его с контроллерами меню, паузы и рабочего дня.
2. Окно меню сообщает о нажатии «Новая игра», `MainMenuController` просит `GameHost` начать новую игру.
3. `ShopDayController` сбрасывает проигрыватель сцен и состояние игрока, запускает полную проверку контента и каталогов вида (`ShopContentLookValidator`). При ошибках выводит их одним списком и возвращает в меню; при успехе аддитивно загружает `ShopDay.unity`, строит очередь визитов через `DayQueueBuilder` и `ShopNoRepeatSection`, переводит хозяина в `GameStage.ShopDay` и запускает цикл дня.
4. `ServiceController` ведёт `ServiceSession` по шагам `диалог → гипотеза → товар → крафт (ICraftMode) → реакция/уход`. Награда применяется одной операцией через `GameHost.ApplyCurrenciesDelta` строго после завершения сцены реакции.
5. `Escape` в любой момент дня ставит игру на паузу (придерживает сцену Naninovel, скрывает подсказки, блокирует ввод магазина). Выход в меню обрывает сцену и крафт без начисления наград, выгружает `ShopDay.unity` и возвращает в `GameStage.Menu`.

## Узлы и сборки

Код игры лежит в `Assets/Code/`, редакторские инструменты — в `Assets/Tools/`. Пространство имён равно имени сборки.

| Сборка | Что делает | На кого ссылается | Чего не знает |
|---|---|---|---|
| `Game.Ids` | справочник строковых ключей проекта (`IdCatalog`, `IdCategory`, `IdFieldBinding`, `IdFieldKind`, `IdCheck`) | ни на кого | контент, правила, вид, хозяина, Odin Editor |
| `Game.Player` | ядро данных игрока (`PlayerState`, `PlayerStartingDataAsset`, `IPlayerStateSection`, снимки состояния) | ни на кого | контент, правила магазина, хозяина, вид, Naninovel |
| `Game.Host` | хозяин игры: стадии (`Menu`, `Transition`, `ShopDay`), владелец `PlayerState` и `IScenePlayer`, пауза, атомарное применение валют | `Game.Player` | правила и состояние магазина, окна, Naninovel |
| `Game.Novel` | проигрыватель сцен (`NovelScenePlayer`, `NovelSceneVariables`, `NovelStage`); единственное место с кодом Naninovel | `Game.Host`, Naninovel | игрока, магазин, окна |
| `Game.MainMenu` | окна главного меню и паузы: показывают и сообщают о нажатиях | `StarterKit.UI`, `Vortex.Tools.StateSwitcher` | хозяина, игрока, магазин, Naninovel |
| `Game.Shop` | чистые правила и конфиги дня: `ProductAsset`, `OrderAsset`, `GuestAsset`, `GuestCatalog`, `ShopDayConfig`, `NoRepeatPool`, `ShopNoRepeatSection`, `ShopContentValidator`, `ShopDaySession`, `ServiceSession`, `ServiceOutcome`, шов `ICraftMode` | `Game.Ids`, `Game.Player` | вид, спрайты, префабы, UI-тексты, `Game.Host`, Naninovel, DOTween |
| `Game.ShopView` | экран дня `ShopDayView`, панели дедукции и заглушек на `UIStateSwitcher`, `ProductLookCatalog` (подсказки + иконки) и `GuestLookCatalog` | `StarterKit.UI`, `StarterKit.Localization`, `StarterKit.Tooltips`, `Vortex.Tools.StateSwitcher`, UGUI, TMP, DOTween | `Game.Shop`, `Game.Host`, `Game.Player`, Naninovel |
| `Game.Entry` | точка сборки `GameEntry`, контроллеры (`MainMenuController`, `PauseController`, `ShopDayController`, `ServiceController`), `ShopContentLookValidator`, `ShopSceneLoader`, `StubCraftMode` | все игровые сборки, `StarterKit.UI`, `StarterKit.Tooltips` | на неё не ссылается никто |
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
| `IPlayerStateSection` | `Game.Player` | `ShopNoRepeatSection` (`Game.Shop`) и будущие секции механик | подключаемые разделы состояния игрока без правок сборки `Game.Player` |
| `ICraftMode` | `Game.Shop` | `StubCraftMode` (`Game.Entry`); в узле 05 — мини-игра крафта | граница режима изготовления товара: заглушка и будущая мини-игра подключаются по одному контракту (одна реализация в узле 01 — осознанное исключение) |

## Конфиги и сцены

- `Assets/Scenes/Entry.unity` (первая в Build Settings) — хост-камера, единственный `EventSystem`, `Audio`, `Startup` (`NovelStartup`, `EscapeListener`, `GameEntry`), инициализатор Naninovel и канвас `Interface` (`MainMenu`, `Tooltips`, `Pause`).
- `Assets/Scenes/ShopDay.unity` (вторая в Build Settings, загружается аддитивно) — канвас рабочего дня (`sortOrder = 10`, под `Interface`) с инстансом префаба `ShopDayScreen.prefab` (`ShopDayView`), без собственной камеры и `EventSystem`.
- Конфиги лежат в `Assets/_Configs/`: `Ids/IdCatalog.asset`, `Player/PlayerStartingData.asset`, `Shop/` (`GuestCatalog`, `Guests/`, `Products/`, `Orders/`, `Days/`, `GuestLookCatalog`, `ProductLookCatalog`).
- Сцены Naninovel, указанные в конфигах дня/заказов, заканчиваются `@stop`; отказ в диалоге передаётся через булеву переменную сценария, имя которой задано в `ShopDayConfig.RefuseVariableName` (сбрасывается в `false` перед каждым диалогом).

## Сохранение

Запись сохранений на диск отложена на узел 02 (`GameHost.CanContinue == false`). Ядро `PlayerState` уже поддерживает снятие и восстановление снимков `PlayerStateSnapshot` со всеми подключёнными `IPlayerStateSection` и переносом нераспознанных блоков без потерь.

## Локализация: два конфига

| Что переводит | Конфиг | Куда складывает |
|---|---|---|
| тексты игры: кнопки, окна | `Assets/_Configs/Localization/LocalizationSheets` | `Localization.asset` |
| сцены: реплики, выборы | `Assets/_Configs/Narrative/NarrativeSheets` | `Assets/Scenario` и папка переводов Naninovel |

Язык один на всю игру: его меняет `TextDictionary.Change`, Naninovel повторяет. Списки языков в двух конфигах должны совпадать.
