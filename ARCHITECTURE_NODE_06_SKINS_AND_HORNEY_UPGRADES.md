# Узел 06: Модификаторы скинов NPC и прокачка Хорни

Граничный документ узла: зона ответственности, раскладка по сборкам, потоки данных, швы и принятые структурные решения.

## Статус

Реализован.

## Область ответственности

Узел 06 подключает к слою модификаторов `Game.Modifiers` (Узел 04) три игровых источника влияния на визит, добавляет прогрессию внешности героини (Хорни) с сохранением в данных игрока и черновой интерфейс гардероба в паузе «Пустой магазин»:

- **Модификаторы особых скинов NPC (`Game.Shop`):**
  - Привязка опционального списка `ModifierEntry` к конкретным `SkinId` внутри `GuestAsset` (существующее поле `_skinIds` и цикл скинов/имён без повторов из Узла 01 сохраняются без поломок ассетов).
  - Источник модификаторов `IVisitModifierSource`, который по паре `(GuestId, SkinId)` из `VisitModifierContext` выдаёт модификаторы особого скина гостя (таймер, стартовый `Mood`, штраф за ошибку, оплата монетами/похотью, множитель расхода или шанс экономии ингредиентов).
- **Прокачка Хорни — скины и аутфиты (`Game.Appearance` — новая чистая сборка):**
  - Единые строковые идентификаторы в `Game.Ids` (`IdFieldKind`: `HorneySkin` и `HorneyOutfit`, в конец перечисления) и выпадающие списки Odin Inspector в `IdFieldTable` (`Game.Tools.Inspector.Editor`).
  - Конфиг скинов Хорни (`HorneyAppearanceCatalog`, по ГДД — 6 уровней развития: волосы/кожа/глаза, без хардкода числа в коде) и привязанных к каждому скину `0+` аутфитов: каждый скин имеет собственный базовый облик и свой набор аутфитов; при смене скина надевается последний выбранный аутфит нового скина или его базовый вид (`EquippedOutfitId == ""`).
  - Условия открытия и покупки скинов/аутфитов: цены в монетах и/или похоти, режимы доступности (`Always`, `FromBiomeDay`, `StoryOnly`), опциональный предыдущий скин (`RequiredSkinId`) и программное API открытия/выдачи в контроллере и секции гардероба (по образцу `Game.Economy` Узла 03; хозяин открытий — только игра, без чтения переменных Naninovel в правилах гардероба).
  - Подключаемая секция состояния игрока `WardrobeSection : IPlayerStateSection` (ключ `"appearance_wardrobe"`) для хранения открытых скинов/аутфитов, сюжетно разблокированных позиций, последнего выбранного аутфита на каждый скин и текущего надетого облика Хорни; сохранение и восстановление идут через `GameHost.ChangeTogether` и `FilePlayerStateStorage` без версионирования сейвов.
  - Чистые правила проверки доступности, покупки (без автонадевания) и переодевания (без ссылок на спрайты, UI и `Game.Host`) и источник модификаторов `IVisitModifierSource` для текущего надетого скина и аутфита Хорни.
- **Предпочтения гостей — грин-флаги и ред-флаги (`Game.Shop` + `Game.Modifiers` + `Game.Entry`):**
  - Настройка любимых (`GreenFlag`) и нежелательных (`RedFlag`) скинов и/или аутфитов Хорни в `GuestAsset` и опционально в `OrderAsset` (ссылки только по строковым ID из `Game.Ids`, без зависимости `Game.Shop` от `Game.Appearance`). Все совпавшие правила суммируются независимо.
  - Общие списки модификаторов по умолчанию для `GreenFlag` и `RedFlag` в `CampaignConfig` с возможностью переопределить эффект собственным списком `ModifierEntry` в конкретном правиле гостя или заказа.
  - Расширение `VisitModifierContext` полями `HorneySkinId` и `HorneyOutfitId` (с дефолтом `""`), чтобы источник предпочтений гостей в `Game.Shop` вычислял модификаторы визита напрямую через `IVisitModifierSource`.
  - Однонаправленный проброс (Игра → Naninovel) 4 опциональных переменных через `GameHost.WriteSceneVariable` (имена настраиваются в `CampaignConfig`, пустое имя = не писать): текущий скин Хорни, текущий аутфит Хорни, флаг срабатывания `GreenFlag` и флаг срабатывания `RedFlag` текущего гостя.
- **Отображение облика Хорни и черновой гардероб (`Game.ShopView` + `Game.Entry`):**
  - Два отдельных каталога вида и подсказок Хорни на базе `StarterKit.Tooltips`: `HorneySkinLookCatalog` и `HorneyOutfitLookCatalog` (подключаются в `TooltipConfig` с `StandardTooltipView`, без спрайтов в правилах) и сквозная проверка целостности и глобальной уникальности ключей подсказок в `ShopContentLookValidator` до старта игры.
  - Показ текущего облика Хорни в сцене `ShopDay.unity` и мгновенное обновление при смене скина/аутфита, старте дня, загрузке сохранения и откате контрольной точки.
  - Черновая всплывающая панель гардероба (`WardrobePanelView` с `EscapeLayer`) и кнопка её открытия, доступная только в паузе «Пустой магазин» (между гостями): отображение всех скинов и аутфитов из каталога (недоступные — с замком `Locked`), покупка доступных (без автонадевания) и переодевание с атомарным сохранением через `GameHost.ChangeTogether`.
  - Контроллер гардероба в `Game.Entry`, устроенный по аналогии с `ResourceShopController`, чтобы в Узле 09 та же логика подключилась во вкладку Компьютера без переписывания правил.

### Что НЕ входит в узел 06

- Реальная мини-игра крафта (Узел 05 — отложен до появления описания мини-игры; Узел 06 от него не зависит).
- Статусы клиентов (до 3 статусов на гостя, вероятности, несовместимости и спецповедения — Узел 07).
- Интерактивные эпизоды подглядывания и QTE (Узел 08).
- Полноценный интерфейс компьютера, Делайла, фото, переписка и вебкам (Узел 09 — в Узле 06 делается только черновой гардероб, переиспользуемый позже в Компьютере).
- Квест-лог, сроки и сюжетные триггеры/концовки (Узел 10 — именно там сюжетные события будут вызывать программное API открытия скинов/аутфитов).

## Сборки и границы знаний

В проект включена чистая сборка `Game.Appearance` (ссылки: `Game.Ids`, `Game.Player`, `Game.Modifiers`). `Game.Shop` и `Game.Appearance` не ссылаются друг на друга; связь идёт через строковые ключи `Game.Ids`, поля `HorneySkinId`/`HorneyOutfitId` в `VisitModifierContext` (`Game.Modifiers`) и координацию в `Game.Entry`. Сборки `Game.Player`, `Game.Host`, `Game.Novel`, `Game.MainMenu` и `Game.Economy` не изменяются.

| Сборка | Роль в Узле 06 | На кого ссылается | Запрещённые зависимости |
|---|---|---|---|
| `Game.Ids` | В `IdFieldKind` добавлены `HorneySkin = 9` и `HorneyOutfit = 10` | ни на кого | контент, правила, вид, хозяина, Odin Editor |
| `Game.Modifiers` | `VisitModifierContext` содержит опциональные поля `HorneySkinId` и `HorneyOutfitId` (по умолчанию `""`) | ни на кого | контент магазина, внешность Хорни, `Game.Player`, `Game.Host`, вид, Naninovel |
| `Game.Appearance` | `HorneyAppearanceCatalog`, `HorneySkinDefinition`, `HorneyOutfitDefinition`, `AppearanceAvailabilityMode`, `WardrobeSection : IPlayerStateSection` (`"appearance_wardrobe"`, `WardrobeSnapshot`, `SkinLastOutfitSnapshot`), чистые правила `WardrobeRules` (`WardrobeItemState`, `WardrobeItemStatus`), валидатор `AppearanceContentValidator`, источник `HorneyAppearanceModifierSource : IVisitModifierSource` | `Game.Ids`, `Game.Player`, `Game.Modifiers` | `Game.Shop`, `Game.Economy`, вид, спрайты, `Game.Host`, Naninovel, DOTween |
| `Game.Shop` | `GuestSkinModifierRule` на `GuestAsset`, `AppearancePreferenceKind` и `GuestAppearancePreference` на `GuestAsset` и `OrderAsset`, дефолтные модификаторы флагов и имена 4 переменных Naninovel в `CampaignConfig`, источники `GuestSkinModifierSource` и `GuestPreferenceModifierSource` (+ `GuestPreferenceEvaluation`), проверки и сбор задействованных ключей Хорни в `ShopContentValidator` | `Game.Ids`, `Game.Player`, `Game.Modifiers` | `Game.Appearance`, `Game.Economy`, вид, спрайты, `Game.Host`, Naninovel, DOTween |
| `Game.ShopView` | `HorneySkinLookCatalog` (`HorneySkinLookEntry`) и `HorneyOutfitLookCatalog` (`HorneyOutfitLookEntry`) на базе `StarterKit.Tooltips`, `WardrobeItemVisualState`, `WardrobeActionButtonState` (включая `Claim` для бесплатных `0/0`), `WardrobeItemViewData`, `WardrobeViewData`, `WardrobeItemView`, черновая всплывающая панель `WardrobePanelView` (с `EscapeLayer` и `UIStateSwitcher`), слот Хорни (`SetHorneyAppearance`) и кнопка гардероба (`SetWardrobeAvailable`, `WardrobeClicked`) в `ShopDayView` | `Game.Player`, `Game.Shop`, `StarterKit.UI`, `StarterKit.Localization`, `StarterKit.Tooltips`, `Vortex.Tools.StateSwitcher`, `UnityEngine.UI`, `Unity.TextMeshPro` | `Game.Entry`, `Game.Host`, Naninovel, команды изменения модели и файловое хранилище |
| `Game.Entry` | Подключение `WardrobeSection` в `GameEntry`, регистрация 3 источников (`GuestSkinModifierSource`, `HorneyAppearanceModifierSource`, `GuestPreferenceModifierSource`) в `VisitModifierRegistry`, `WardrobeController` (включая программное API `Unlock*ForPurchase` / `Grant*`), `AppearanceSceneVariablesSync` (однонаправленная запись 4 переменных в Naninovel через `GameHost`), взаимоисключение гардероба и магазина ресурсов, проброс облика Хорни в `VisitModifierContext` и вид, сквозная проверка и глобальная уникальность 5 каталогов подсказок в `ShopContentLookValidator` | все игровые сборки, `StarterKit.*` | на неё не ссылается никто |
| `Game.Tools.Inspector.Editor` | 10 строковых ID-полей Узла 06 зарегистрированы в `IdFieldTable` для выпадающих списков Odin | `Game.Ids`, Odin Editor | не попадает в билд |

## Потоки данных

- **Вход и валидация до старта:** `IdCatalog`, `HorneyAppearanceCatalog`, `GuestCatalog`, `CampaignConfig`, `HorneySkinLookCatalog` и `HorneyOutfitLookCatalog` проверяются целиком в `ShopContentLookValidator` до начала дня и до очистки сохранений (пустые ID, дубли, циклы `RequiredSkinId`, невалидные `ModifierEntry`, перекрёстные ссылки предпочтений, отсутствующие спрайты/ключи локализации, глобальная уникальность ключей подсказок).
- **Покупка и смена внешности (в паузе «Пустой магазин»):**
  1. Вид `WardrobePanelView` сообщает события выбора скина для просмотра, покупки скина/аутфита, надевания открытого скина или аутфита (либо базового вида скина).
  2. `WardrobeController` в `Game.Entry` проверяет условия доступности (режим, Биом/День, `RequiredSkinId`, родительский скин, `StoryUnlocked*`) и достаточность валют через чистые правила `Game.Appearance`.
  3. При успехе контроллер одной операцией `GameHost.ChangeTogether(..., writeAutosave: true)` списывает валюты (при покупке) и обновляет `WardrobeSection`. Покупка только открывает позицию; переодевание происходит по явному действию игрока.
  4. Вид магазина сразу обновляет спрайт Хорни (при переодевании) и панель гардероба; контроллер обновляет переменные текущего скина и аутфита в Naninovel.
- **Сбор модификаторов визита и проброс флагов предпочтений:**
  1. Перед стартом визита `ServiceController` читает текущий надетый скин и аутфит Хорни из `WardrobeSection` и передаёт их в `VisitModifierContext`.
  2. `VisitModifierRegistry` опрашивает все зарегистрированные источники:
     - `VisitConfigModifierSource` (модификаторы заказа и слота визита — с Узла 04);
     - `GuestSkinModifierSource` (модификаторы особого скина NPC);
     - `HorneyAppearanceModifierSource` (модификаторы текущего скина и аутфита Хорни);
     - `GuestPreferenceModifierSource` (модификаторы всех совпавших грин- и ред-флагов гостя и заказа).
  3. `VisitParametersCalculator` рассчитывает неизменяемый снимок `VisitParameters` по единой формуле Узла 04 `База × (1 + Σ% / 100) + Σплоских` с защитными границами.
  4. Перед диалогом гостя контроллер записывает в Naninovel текущие скин/аутфит Хорни и независимые булевы флаги срабатывания `GreenFlag` и `RedFlag` текущего визита (если имена переменных заданы в `CampaignConfig`); вне визита флаги предпочтений сбрасываются в `false`.

## Швы и точки расширения

| Граница / шов | Где объявляется | Кто реализует / использует | Зачем |
|---|---|---|---|
| `IVisitModifierSource` *(существующий)* | `Game.Modifiers` | 3 новых источника Узла 06: `GuestSkinModifierSource`, `HorneyAppearanceModifierSource`, `GuestPreferenceModifierSource` | Подключение всех эффектов внешности к расчёту визита без изменения `ServiceSession`, `VisitParametersCalculator` и `Game.Economy` |
| `IPlayerStateSection` *(существующий)* | `Game.Player` | `WardrobeSection` (`Game.Appearance`) | Автоматическое сохранение, восстановление и откат открытой и надетой внешности Хорни без правок `Game.Player` |
| `VisitModifierContext` *(существующий, расширяется)* | `Game.Modifiers` | Заполняется в `ServiceController`, читается источниками в `Game.Shop` и `Game.Appearance` | Передаёт текущие `HorneySkinId` и `HorneyOutfitId` в `Game.Shop` без прямой ссылки между `Game.Shop` и `Game.Appearance` |
| `WardrobeController` | `Game.Entry` | В Узле 06 — черновая панель `WardrobePanelView`; в Узле 09 — вкладка Компьютера; в Узле 10 — сюжетные разблокировки/выдачи | Переиспользование правил покупки, переодевания и сюжетного открытия без дублирования |

## Принятые решения владельца

- **Сборки (`1А`):** новая чистая сборка `Game.Appearance` (ссылки: `Game.Ids`, `Game.Player`, `Game.Modifiers`), без зависимости между `Game.Shop` и `Game.Appearance`; отображение Хорни и черновой гардероб живут в `Game.ShopView`, контроллер — в `Game.Entry`.
- **Связь скинов Хорни и аутфитов (`2А`):** каждый скин Хорни имеет свой базовый облик и `0+` привязанных конкретно к нему аутфитов; пустой `EquippedOutfitId` (`""`) означает базовый вид текущего скина; при смене скина надевается последний выбранный аутфит нового скина (или его базовый вид).
- **Предпочтения гостей (`3А` + Фаза 1 `2А`):** грин-флаги и ред-флаги настраиваются опционально на типе гостя (`GuestAsset`) и на заказе (`OrderAsset`); в `CampaignConfig` задаются модификаторы по умолчанию для грин-флага и ред-флага с возможностью переопределения в конкретном правиле; все совпавшие правила (по скину и аутфиту, с гостя и заказа) суммируются независимо, флаги для Naninovel независимы.
- **Условия открытия скинов и аутфитов (`4А` + Фаза 1 `1А`):** хозяин открытий — только игра (`WardrobeSection`), без чтения переменных Naninovel. Режимы доступности `Always` / `FromBiomeDay` / `StoryOnly` + опциональный предыдущий скин (`RequiredSkinId`) + программное API открытия и выдачи в контроллере гардероба (по образцу `Game.Economy`). Все заданные условия проверяются по логическому «И»; аутфит можно купить только при открытом родительском скине; доступная позиция с ценой `0` берётся кликом «Получить» (для мгновенной выдачи без клика есть программный `Grant`).
- **Проброс в Naninovel (`5А`, строго однонаправленный Игра → Naninovel):** 4 опциональные переменные с настраиваемыми именами в `CampaignConfig` — текущий `SkinId` Хорни, текущий `OutfitId` Хорни, флаг срабатывания `GreenFlag` и флаг срабатывания `RedFlag` текущего гостя (пустое имя = переменная не пишется).
- **Черновой гардероб и каталоги вида (Фаза 1 `3В`, `4Б`, `5А` + Фаза 2 `1А`):** в гардеробе показываются все позиции из каталога (закрытые, включая `StoryOnly`, — с замком `Locked`); покупка только открывает позицию (надевание отдельным кликом); внешний вид и подсказки Хорни разделены на два каталога `HorneySkinLookCatalog` и `HorneyOutfitLookCatalog` на базе `StarterKit.Tooltips` с регистрацией в `TooltipConfig`.
