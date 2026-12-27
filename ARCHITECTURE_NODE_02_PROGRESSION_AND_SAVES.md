# Узел 02: Прогрессия дней, биомы и сохранения

Граничный документ узла: зона ответственности, фактическая раскладка по сборкам, потоки данных, швы и принятые решения.

## Статус

Реализован.

## Область ответственности

Узел 02 реализует линейную кампанию по биомам и дням с системой автосохранений в спокойных точках, служебной точкой начала финального дня и защищёнными именованными контрольными точками:

- **Кампания и биомы (`Game.Shop`):**
  - `CampaignConfig` хранит упорядоченный список `BiomeConfig` и общие правила обслуживания (`RefuseVariableName`, `MoodMax`, `WrongChoiceMoodPenalty`, `PriorityRewardMultiplier`, `FallbackLeaveScenes`, `FallbackLeaveTextKeys`).
  - `BiomeConfig` хранит `BiomeId`, пул допустимых рядовых гостей биома `RegularGuestIds` и упорядоченный список дней `ShopDayConfig`.
  - `ShopDayConfig` хранит `DayId`, опциональную утреннюю сцену `MorningScene`, фиксированные визиты `FixedVisits` (`FixedVisitSlot` с правилом расстановки `VisitQueuePlacement`) и диапазон числа рядовых гостей `RegularMinCount..RegularMaxCount`.
  - `ProgressionSection : IPlayerStateSection` (ключ `"shop_progression"`) хранит текущие `BiomeIndex`, `DayIndex`, спокойную точку `DayProgressStage`, `NextVisitIndex`, накопленную статистику дня, плоский снимок активной очереди `ActiveDayVisits` и отложенные возвраты `PendingRetries` (`PendingScriptedRetry`).
- **Типы визитов и сборка очереди (`Game.Shop`):**
  - **Рядовые (`Regular`):** генерируются в количестве `Random(RegularMinCount..RegularMaxCount)` из `BiomeConfig.RegularGuestIds` через общую колоду без повторов `ShopNoRepeatSection.RegularGuestsPoolKey` (`"regular_guests"`).
  - **Сюжетные (`Story`):** задаются в `ShopDayConfig.FixedVisits` с опциональными фиксированными заказом/скином и правилом позиции (`First`, `AtIndex`, `Last`, `Random`).
  - **Заскриптованные (`Scripted`):** задаются в `ShopDayConfig.FixedVisits` с обязательными уникальным `ScriptedVisitId`, `FixedOrder`, `FixedSkinId`, параметрами переноса `MaxRetries` / `RetryWindowDays` и опциональным `PostServiceInteractiveId` (задел под Узел 08). При неуспешном обслуживании (`Refused`, `FailedMood`, `FailedCraft`, `FailedNoResources`, `FailedTimeout`) визит переносится на следующий день строго в пределах своего биома; при переходе к следующему биому `PendingRetries` очищается целиком.
  - **Приоритет коллизий позиций (`DayQueueBuilder`):** `Story` → `Scripted` текущего дня → `PendingRetries`, при занятой позиции сдвиг на ближайшую свободную вперёд по кругу; оставшиеся слоты заполняются рядовыми гостями.
  - **Восстановление при изменившихся конфигах:** `ProgressionSection.ResolveDay` выбирает допустимые индексы без изменения состояния. Сборка дня и пересборка остатка работают на копиях колод, которые принимаются после успеха; если в сохранённой середине дня часть оставшихся визитов ссылается на удалённых гостей, скины или заказы либо содержит пустые идентификаторы, пересобирается ровно оставшееся число визитов дня с сохранением валют и статистики дня.
- **Носитель сохранений (`Game.Player/Storage/`):**
  - `IPlayerStateStorage` и `FilePlayerStateStorage`: фоновая запись под общим замком, атомарная подмена через `.tmp` и чтение, удаление файлов/папок с повторами при блокировке системой (`PlayerSaveLayout`, при очистке `autosave.json` удаляется последним), проверка структуры файла через `PlayerSnapshotCheck` и типов полей подключённых секций через `SnapshotJson` и `IPlayerStateSection.PayloadType` до сброса сцены, предупреждения о чужих и брошенных `.tmp` файлах.
  - Хранимые файлы: `autosave.json`, `final_day_start.json` и `checkpoints/<checkpointId>.json`. Идентификаторы контрольных точек проходят белый список ASCII `[a-z0-9_-]{1,64}` с запретом зарезервированных имён Windows (`con`, `prn`, `aux`, `nul`, `com1..9`, `lpt1..9`).
  - Версионирование сохранений отсутствует (`CLAUDE.md` §5 п.11): отсутствующие поля берут значения по умолчанию, лишние игнорируются; битый файл не изменяется на диске и возвращает `PlayerStateReadResult.Unreadable`.
- **Хозяин игры и спокойные точки (`Game.Host`, `Game.Entry`):**
  - `SceneVariablesSection : IPlayerStateSection` (ключ `"scene_variables"`) подключается внутри `GameHost` для единого снимка с переменными Naninovel.
  - `GameSaveQueue` — единая последовательная FIFO-очередь всех дисковых операций (автосохранения, чтения, очистка, точка финала, контрольные точки): ни одна операция не прерывает и не обгоняет текущую, подряд идущие автосохранения в хвосте схлопываются до последнего снимка, а закрытие приложения (в редакторе — выход из Play Mode) откладывается через `Application.wantsToQuit` до опустошения очереди.
  - `GameHost.ChangeTogether` группирует правки валют и секций в одну запись автосохранения; исключение внутри группы выставляет `SavesBlocked = true` и уведомляет через `SavesBlockedChanged` (а сбои диска — через `SaveFailedChanged`), после чего `ShopDayDialogs` показывает `ErrorDialog`.
  - 3 спокойные точки рабочего дня: старт дня с собранной очередью (`MorningPending`, через единый `ProgressionSection.StartDay` после нормализации гардероба), окончание утреннего инструктажа (`InDay`) и завершение обслуживания каждого гостя. Единственным источником текущей фазы (`DayProgressStage`) и курсора (`NextVisitIndex`) является `ProgressionSection`; `ShopDaySession` хранит только неизменяемый список разрезолвленных визитов дня.
  - Меню различает отсутствие файла, успешное чтение и ошибку через `GameHost.AutosaveStatus`. При ошибке «Продолжить» повторяет чтение, «Новая игра» требует подтверждения.
  - В течение визитов `ShopDayAccounting` учитывает через `RecordCurrencyChange` фактическую разницу балансов после ограничения нулём, включая покупки и обмен. `RecordVisitResult` обновляет очередь и счётчики без повторного начисления. После загрузки отсчёт продолжается от сохранённых сумм.
  - Финал кампании: при старте последнего дня последнего биома `SaveFinalDayStartAndAutosaveAsync` одной операцией в очереди сначала записывает `final_day_start.json`, затем тот же снимок в `autosave.json`. При продолжении утра финала совпадающая точка не переписывается. При пересборке очереди или несовпадении снимков действует тот же порядок записи. Операция выполняется без отдельного `ErrorDialog` (сброс `SaveFailed` при успехе); при сбое до утра показывается одно окно `ConfirmDialog` с повтором или выходом в меню без автозакрытия других окон. После последнего гостя кампании `autosave.json` перезаписывается из `final_day_start.json`, поэтому «Продолжить» возвращает к началу финального дня с исходными валютами и колодами. При отсутствии или повреждении точки и при ошибке записи игра показывает ошибку и оставляет последнее успешное автосохранение. В памяти день остаётся завершённым. На время переходов (`Transition`), старта/восстановления дня, повтора записи и завершения финала ввод и `Escape` блокируются оверлеем `BusyOverlayView` (`BusyOverlay.prefab`).
  - Контрольные точки: `SaveCheckpointAsync`, одноразовый `RollbackToCheckpointAsync` (валидация через очередь → перезапись `autosave.json` до смены стадии → `Transition` → сброс сцены и восстановление состояния → удаление точки → `RollbackRequested` с ожиданием завершения прежнего цикла дня) и `DeleteCheckpointAsync`.
- **Отображение прогрессии и диалоги (`Game.ShopView`, `Game.MainMenu`, `Game.Entry`):**
  - По правилу MVC баланс можно читать в HUD и отслеживать через событие модели. Подписками управляет сам вид. Запрос покупки идёт через контроллер, баланс изменяет хозяин. Учёт дня работает независимо от HUD.
  - При подключении `ShopDayController` передаёт `GameHost.Currencies` через `ShopDayView.BindCurrencies` в `ShopHudView.BindCurrencies`. Единственный `PlayerCurrencies` создаётся с игроком, читает `Coins` и `Lust` и подключает обработчики прямо к `PlayerState.CurrenciesChanged`. HUD сразу рисует оба числа, при смене источника отписывается от прежнего, при повторной привязке обновляет цифры без второй подписки. `DisposeView` и `OnDestroy` снимают подписку. Ошибка отрисовки попадает в журнал и не прерывает сохранение. Номер активного гостя и число завершённых визитов различаются. Выбор момента показа остаётся у контроллера, итоги передаются снимком `DaySummaryViewData`.
  - `BiomeLookCatalog` / `BiomeLookEntry` сопоставляют `BiomeId` с ключом локализации названия биома и опциональным фоном магазина.
  - `ShopHudView` показывает название биома и номер дня в биоме; `DayEndPanelView` переключает режимы `DayEndMode` (`NextDay`, `NextBiome`, `CampaignComplete`) через `UIStateSwitcher`.
  - В `Entry.unity` подключены `BusyOverlay` (блокирующий оверлей ожидания с крутилкой и `EscapeLayer`), `ConfirmDialog` (подтверждение перезаписи сохранения при «Новой игре» и повтор записи старта финала) и `ErrorDialog` (битый файл сохранения, сбой записи или ошибки валидации контента).

## Сборки и границы знаний

Ссылка `Game.ShopView → Game.Player` нужна для чтения баланса. У вида нет доступа к экземпляру хозяина, разделам или командам через этот источник.

| Сборка | Роль в Узле 02 | На кого ссылается | Запрещённые зависимости |
|---|---|---|---|
| `Game.Ids` | В конец `IdFieldKind` добавлены `Biome = 5` и `ScriptedVisit = 6` | ни на кого | контент, правила, вид, хозяина |
| `Game.Player` | `PlayerCurrencies` и папка `Storage/` (`IPlayerStateStorage`, `FilePlayerStateStorage`, `PlayerSaveLayout`, `PlayerSnapshotCheck`, `PlayerStateRead`, `PlayerStateReadResult`) | ни на кого | контент, правила, хозяина, вид, Naninovel |
| `Game.Host` | `SceneVariablesSection`, `GameSaveQueue`, `GameSave`; расширенный `GameHost : IDisposable` (`CanContinue` + событие, `SaveFailedChanged`, `SavesBlockedChanged`, `Continue`, `ChangeTogether`, финал `final_day_start.json`, контрольные точки) | `Game.Player` | правила и состояние магазина, окна, Naninovel |
| `Game.Shop` | `CampaignConfig`, `BiomeConfig`, `FixedVisitSlot`, `VisitQueuePlacement`, `ProgressionSection` (+ `StartDay`, `ResolveDay`, `RebuildRemaining`, плоские снимки и `PendingScriptedRetry`), обновлённые `ShopDayConfig`, `PlannedVisit`, `ShopNoRepeatSection`, `ShopDaySession`, `DayQueueBuilder`, `ServiceSession`, `ShopContentValidator` | `Game.Ids`, `Game.Player` | вид, спрайты, `Game.Host`, файлы на диске, Naninovel |
| `Game.ShopView` | `BiomeLookCatalog`, `BiomeLookEntry`, `DayEndMode`, обновлённые `ShopHudView`, `DayEndPanelView`, `DaySummaryViewData`, `ShopDayView` | `Game.Player`, `Game.Shop`, `StarterKit.UI`, `StarterKit.Localization`, `StarterKit.Tooltips`, `Vortex.Tools.StateSwitcher`, `UnityEngine.UI`, `Unity.TextMeshPro` | `Game.Entry`, `Game.Host`, Naninovel, команды изменения модели и файловое хранилище |
| `Game.Entry` | `ShopDayComposition`, `ShopCampaignController`, `ShopDayFlow`, `ShopVisitLoop`, `ShopFinalDayController`, `ShopDayInteraction`, `ShopCampaignValidation`, `ShopDayDialogs`, `ShopBusyController`, `GameEntry`, `MainMenuController`, `ShopContentLookValidator`, `ServiceController`, `ShopDayController`, `ShopDayAccounting` и `ShopCampaignDayPreparer` | все игровые сборки, `StarterKit.UI`, `StarterKit.Tooltips` | на неё не ссылается никто |
| `Game.Tools.Inspector.Editor` | Обновлена `IdFieldTable` под `BiomeConfig`, `FixedVisitSlot`, `BiomeLookEntry` | `Game.Ids`, Odin Editor | не попадает в билд |

## Управление режимом

- `ShopDayController` владеет отменой, ожиданием предыдущего запуска и подключением экрана. В `ShopDayControllerConstructors.cs` находятся три варианта создания для игры и стендов. `ShopDayComposition` связывает исполнителей, общий генератор случайных чисел, реестр модификаторов, магазин и необязательный гардероб.
- `ShopCampaignValidation` запоминает успешную проверку контента. `ShopBusyController` совмещает блокировку стадии перехода и вложенных операций. `ShopDayDialogs` отвечает за ошибки и вопрос о повторе.
- `ShopCampaignController` ведёт индексы в рамках запуска, создаёт крафт и вызывает `ShopCampaignDayPreparer`. Только первая итерация продолжения или отката восстанавливает очередь. `ShopDayFlow` открывает подготовленный день, синхронизирует внешность и проводит утро. `ShopDayInteraction` ждёт действия игрока утром, между гостями и на итогах.
- `ShopVisitLoop` читает фазу и курсор через `DayProgressState.Read`, показывает активный номер после приглашения гостя и ждёт `ServiceController`. После загрузки с одним завершённым визитом из трёх счётчик показывает 1/3, при приглашении второго гостя 2/3. Отменённое обслуживание не передаётся в `ShopDayAccounting.Commit`.
- `ShopFinalDayController` повторяет запись подготовленного дня без новой раздачи или возвращает отказ до утра. Последний визит проходит без обычного автосохранения. Восстановление точки на диске выполняет хозяин.
- При очистке `PlayerSaveLayout.DeleteFile` считает отсутствие родительской папки успехом, включая временный файл и точку. Папка создаётся при записи. Другие ошибки сохраняют повторы и могут остановить новую игру до сброса игрока.

## Потоки данных

- **Вход:** `CampaignConfig`, `GuestCatalog`, `IdCatalog`, `BiomeLookCatalog`, `GuestLookCatalog`, `ProductLookCatalog` и сохранённый `PlayerStateSnapshot` из `IPlayerStateStorage`. Валидация всей кампании (`ShopContentLookValidator.ValidateCampaign`) выполняется до старта игры и до очистки диска при «Новой игре».
- **Прогресс дня и биома:** после завершения обслуживания `ShopDayAccounting` внутри `GameHost.ChangeTogether` применяет валюты и обновляет `ProgressionSection`; `GameHost` снимает единый `PlayerStateSnapshot` (включая `SceneVariablesSection`) и ставит его в `GameSaveQueue`. При смене биома `PendingRetries` очищается целиком.
- **Откат контрольной точки:** `GameHost.RollbackToCheckpointAsync` читает точку в общей очереди, проверяет структуру снимка и типы полей, перезаписывает `autosave.json`, сбрасывает сцены, восстанавливает `PlayerState` и переменные сценария, затем удаляет контрольную точку и уведомляет `ShopDayController` через `RollbackRequested`.

## Швы

| Интерфейс | Где объявлен | Реализации | Зачем |
|---|---|---|---|
| `IPlayerStateStorage` | `Game.Player` | `FilePlayerStateStorage` (`Game.Player`) + `MemoryPlayerStateStorage` (временные автопроверки) | Изолирует `GameHost`, автосохранения и контрольные точки от файловой системы |

## Принятые решения

- **Спокойные точки внутри дня:** сохраняются старт дня (`MorningPending`), выход из утра (`InDay`) и завершение каждого гостя; «Продолжить» возвращает в пустой магазин перед следующим гостем.
- **Модель файлов:** одно активное автосохранение (`autosave.json`), служебная точка начала последнего дня (`final_day_start.json`) и отдельные именованные контрольные точки (`checkpoints/<id>.json`).
- **Очередь дня:** фиксированные `Story` и `Scripted` визиты + перенесённые `PendingRetries` вставляются поверх случайного числа рядовых `RegularMinCount..RegularMaxCount`, выбираемых из пула биома через общую колоду `regular_guests`.
- **Финал кампании:** экран итогов в режиме `CampaignComplete` (только выход в главное меню), а `autosave.json` откатывается к `final_day_start.json` для честной переигровки финального дня без повторного накопления валют.
- **Локализация диалогов:** ключи `ui_confirm_new_game`, `ui_error_save_unreadable`, `ui_error_content_invalid`, `ui_error_save_clear_failed`, `ui_error_save_failed` (запись), `ui_error_saves_blocked` (блокировка), `ui_retry_final_day_save` (повтор записи точки финала) заданы полями инспектора на `GameEntry` и переводятся при показе через `TextDictionary`. Для ошибки записи, блокировки и повтора записи начала финала при отсутствии перевода используется исходный русский текст из `GameEntry` в сцене `Entry`.
