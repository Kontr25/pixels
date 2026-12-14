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
  - **Заскриптованные (`Scripted`):** задаются в `ShopDayConfig.FixedVisits` с обязательными уникальным `ScriptedVisitId`, `FixedOrder`, `FixedSkinId`, параметрами переноса `MaxRetries` / `RetryWindowDays` и опциональным `PostServiceInteractiveId` (задел под Узел 08). При неуспешном обслуживании (`Refused`, `FailedMood`, `FailedCraft`) визит переносится на следующий день строго в пределах своего биома; при переходе к следующему биому `PendingRetries` очищается целиком.
  - **Приоритет коллизий позиций (`DayQueueBuilder`):** `Story` → `Scripted` текущего дня → `PendingRetries`, при занятой позиции сдвиг на ближайшую свободную вперёд по кругу; оставшиеся слоты заполняются рядовыми гостями.
  - **Восстановление при изменившихся конфигах:** индексы биома и дня зажимаются к актуальным границам кампании; если в сохранённой середине дня часть оставшихся визитов ссылается на удалённых гостей, скины или заказы, пересобирается ровно оставшееся число визитов дня с сохранением валют и статистики дня.
- **Носитель сохранений (`Game.Player/Storage/`):**
  - `IPlayerStateStorage` и `FilePlayerStateStorage`: фоновая запись под общим замком, атомарная подмена через `.tmp` с повторами при блокировке системой (`PlayerSaveLayout`), проверка целостности всех секций до изменения памяти (`PlayerSnapshotCheck`), предупреждения о чужих и брошенных `.tmp` файлах.
  - Хранимые файлы: `autosave.json`, `final_day_start.json` и `checkpoints/<checkpointId>.json`. Идентификаторы контрольных точек проходят белый список ASCII `[a-z0-9_-]{1,64}` с запретом зарезервированных имён Windows (`con`, `prn`, `aux`, `nul`, `com1..9`, `lpt1..9`).
  - Версионирование сохранений отсутствует (`CLAUDE.md` §5 п.11): отсутствующие поля берут значения по умолчанию, лишние игнорируются; битый файл не изменяется на диске и возвращает `PlayerStateReadResult.Unreadable`.
- **Хозяин игры и спокойные точки (`Game.Host`, `Game.Entry`):**
  - `SceneVariablesSection : IPlayerStateSection` (ключ `"scene_variables"`) подключается внутри `GameHost` для единого снимка с переменными Naninovel.
  - `GameSaveQueue` держит один ожидающий снимок (схлопывает частые записи до последней) и откладывает закрытие приложения через `Application.wantsToQuit` до завершения записи.
  - `GameHost.ChangeTogether` группирует правки валют и секций в одну запись автосохранения; исключение внутри группы выставляет `SavesBlocked = true` и блокирует дальнейшие записи до новой игры или загрузки.
  - 3 спокойные точки рабочего дня: старт дня с собранной очередью (`MorningPending`), окончание утреннего инструктажа (`InDay`) и завершение обслуживания каждого гостя.
  - Финал кампании: при старте последнего дня последнего биома сохраняется `final_day_start.json`; после последнего гостя кампании `autosave.json` перезаписывается из `final_day_start.json`, поэтому «Продолжить» возвращает к началу финального дня с исходными валютами и колодами.
  - Контрольные точки: `SaveCheckpointAsync`, одноразовый `RollbackToCheckpointAsync` (валидация → перезапись `autosave.json` → удаление точки → сброс сцены и восстановление состояния → `RollbackRequested`) и `DeleteCheckpointAsync`.
- **Отображение прогрессии и диалоги (`Game.ShopView`, `Game.Entry`):**
  - `BiomeLookCatalog` / `BiomeLookEntry` сопоставляют `BiomeId` с ключом локализации названия биома и опциональным фоном магазина.
  - `ShopHudView` показывает название биома и номер дня в биоме; `DayEndPanelView` переключает режимы `DayEndMode` (`NextDay`, `NextBiome`, `CampaignComplete`) через `UIStateSwitcher`.
  - В `Entry.unity` подключены `ConfirmDialog` (подтверждение перезаписи сохранения при «Новой игре») и `ErrorDialog` (битый файл сохранения или ошибки валидации контента).

## Сборки и границы знаний

Новых сборок (`.asmdef`) и новых ссылок между сборками не добавлялось:

| Сборка | Роль в Узле 02 | На кого ссылается | Чего никогда не знает |
|---|---|---|---|
| `Game.Ids` | В конец `IdFieldKind` добавлены `Biome = 5` и `ScriptedVisit = 6` | ни на кого | контент, правила, вид, хозяина |
| `Game.Player` | Добавлена папка `Storage/` (`IPlayerStateStorage`, `FilePlayerStateStorage`, `PlayerSaveLayout`, `PlayerSnapshotCheck`, `PlayerStateRead`, `PlayerStateReadResult`) | ни на кого | контент, правила, хозяина, вид, Naninovel |
| `Game.Host` | `SceneVariablesSection`, `GameSaveQueue`, `GameSave`; расширенный `GameHost` (`CanContinue` + событие, `SaveFailed`, `SavesBlocked`, `Continue`, `ChangeTogether`, финал `final_day_start.json`, контрольные точки) | `Game.Player` | правила и состояние магазина, окна, Naninovel |
| `Game.Shop` | `CampaignConfig`, `BiomeConfig`, `FixedVisitSlot`, `VisitQueuePlacement`, `ProgressionSection` (+ плоские снимки и `PendingScriptedRetry`), обновлённые `ShopDayConfig`, `PlannedVisit`, `ShopNoRepeatSection`, `ShopDaySession`, `DayQueueBuilder`, `ServiceSession`, `ShopContentValidator` | `Game.Ids`, `Game.Player` | вид, спрайты, `Game.Host`, файлы на диске, Naninovel |
| `Game.ShopView` | `BiomeLookCatalog`, `BiomeLookEntry`, `DayEndMode`, публичный `ShopLocalization`, обновлённые `ShopHudView`, `DayEndPanelView`, `DaySummaryViewData`, `ShopDayView` | `StarterKit.*`, `UIStateSwitcher`, UGUI, TMP, DOTween | `Game.Shop`, `Game.Host`, `Game.Player`, Naninovel |
| `Game.Entry` | Обновлённые `GameEntry`, `MainMenuController`, `ShopContentLookValidator`, `ServiceController`, `ShopDayController` и помощник `ShopCampaignDayPreparer` | все игровые сборки, `StarterKit.UI`, `StarterKit.Tooltips` | на неё не ссылается никто |
| `Game.Tools.Inspector.Editor` | Обновлена `IdFieldTable` под `BiomeConfig`, `FixedVisitSlot`, `BiomeLookEntry` | `Game.Ids`, Odin Editor | не попадает в билд |

## Потоки данных

- **Вход:** `CampaignConfig`, `GuestCatalog`, `IdCatalog`, `BiomeLookCatalog`, `GuestLookCatalog`, `ProductLookCatalog` и сохранённый `PlayerStateSnapshot` из `IPlayerStateStorage`. Валидация всей кампании (`ShopContentLookValidator.ValidateCampaign`) выполняется до старта игры и до очистки диска при «Новой игре».
- **Прогресс дня и биома:** после завершения обслуживания `ShopDayController` внутри `GameHost.ChangeTogether` применяет валюты и обновляет `ProgressionSection`; `GameHost` снимает единый `PlayerStateSnapshot` (включая `SceneVariablesSection`) и ставит его в `GameSaveQueue`. При смене биома `PendingRetries` очищается целиком.
- **Откат контрольной точки:** `GameHost.RollbackToCheckpointAsync` дожидается опустошения очереди, проверяет снимок через `PlayerSnapshotCheck`, перезаписывает `autosave.json`, удаляет контрольную точку, сбрасывает сцены, восстанавливает `PlayerState` и переменные сценария и уведомляет `ShopDayController` через `RollbackRequested`.

## Швы

| Интерфейс | Где объявлен | Реализации | Зачем |
|---|---|---|---|
| `IPlayerStateStorage` | `Game.Player` | `FilePlayerStateStorage` (`Game.Player`) + `MemoryPlayerStateStorage` (временные автопроверки) | Изолирует `GameHost`, автосохранения и контрольные точки от файловой системы |

## Принятые решения

- **Спокойные точки внутри дня:** сохраняются старт дня (`MorningPending`), выход из утра (`InDay`) и завершение каждого гостя; «Продолжить» возвращает в пустой магазин перед следующим гостем.
- **Модель файлов:** одно активное автосохранение (`autosave.json`), служебная точка начала последнего дня (`final_day_start.json`) и отдельные именованные контрольные точки (`checkpoints/<id>.json`).
- **Очередь дня:** фиксированные `Story` и `Scripted` визиты + перенесённые `PendingRetries` вставляются поверх случайного числа рядовых `RegularMinCount..RegularMaxCount`, выбираемых из пула биома через общую колоду `regular_guests`.
- **Финал кампании:** экран итогов в режиме `CampaignComplete` (только выход в главное меню), а `autosave.json` откатывается к `final_day_start.json` для честной переигровки финального дня без повторного накопления валют.
- **Локализация диалогов:** ключи `ui_confirm_new_game`, `ui_error_save_unreadable`, `ui_error_content_invalid` заданы полями инспектора на `GameEntry` и переводятся через `ShopLocalization.Resolve`.
