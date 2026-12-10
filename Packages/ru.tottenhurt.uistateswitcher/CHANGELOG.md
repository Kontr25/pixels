# Changelog

## [1.1.0]

Добавлены элементы, дописанные поверх 1.0.0. Существующие файлы кода не менялись.

- Элементы состояния (папка `Extensions`): `PositionSwitch`, `ScaleSwitch`, `SizeSwitch`, `PivotSwitch`,
  `ComponentsSwitch`, `SpineAnimationSwitch`.
- Логика твинера `RectSizeLogic` — ведёт ширину и высоту `RectTransform`.
- Spine необязателен: `SpineAnimationSwitch` компилируется, только если в проекте есть UPM-пакет
  `com.esotericsoftware.spine.spine-unity` (символ `VORTEX_SPINE`). Остальные элементы от Spine не зависят.
- Имя сборки и неймспейс `…StateSwitcher.Spine` у всех элементов `Extensions` оставлены прежними: по ним префабы
  находят свои `[SerializeReference]`-элементы.

## [1.0.0]

Первый релиз. Выделено из Vortex Framework `ru.tottenhurt.vortex@1.0.260713`.

### Содержимое

- `UIStateSwitcher` + `StateItem` и 7 встроенных типов элементов состояния
- `StateSwitcherAttribute` + Odin-drawer (таблица состояний, подсветка активного, кнопка Sync)
- `OnEnableStateRunner`
- `TweenerHub`, `TweenLogic` + 5 логик, `TweenPreset`
- `AsyncTween`, `AsyncTweenExtensions`, `Easing`
- `TimeController`, `Timer`, `QueuedAction`

### Отличия от кода внутри фреймворка

- Неймспейсы перенесены из `Vortex.Unity.*` в `Vortex.Tools.*`, чтобы пакет мог
  сосуществовать с полным Vortex Framework в одном проекте.
- `UIStateSwitcher.Set(ExtensibleEnum)` → `UIStateSwitcher.SetByOrder(object)`:
  связь с расширяемыми перечислениями сделана duck-typed через рефлексию
  (`Order`/`Key`/`GetAll(Type)`), чтобы не тащить сериализатор фреймворка.
  То же в `StateSwitcherAttribute`.
- Флаг лога твинера переехал из `SettingsSystem` в `TweenerDebug`
  (меню `Tools/Vortex Tools/Async Tween Logs`).
- Палитра инспектора (`ToolsSettings`) стала статической со встроенными
  пресетами Light/Pro вместо ScriptableObject-ассета из CoreAssets.
- `TweenPreset` создаётся через `Create → Vortex Tools → Tween Preset`.
- Не перенесены (завязаны на другие подсистемы фреймворка):
  `TextSwitch`, `Bool2StateSwitcherHandler`, `Int2StateSwitcherHandler`,
  `ReactiveDataForSwitchHandler`, `ExtensibleEnumValueSwitcherHandler`,
  Spine- и Naninovel-элементы состояний.

### Совместимость со старой реализацией `UI.StateSwitcher` (сборка `ui`)

- `UIStateSwitcher.cs`, `StateItem.cs` и `OnEnableStateRunner.cs` несут GUID'ы старых
  файлов — компоненты на сценах не отваливаются в Missing Script.
- `[FormerlySerializedAs]` на `states`, `stateOnEnable`, `duplicateOnCreate`,
  `StateData.name`, `StateData.stateItems`.
- `[MovedFrom]` на `UIStateSwitcher`, `StateItem`, `GameObjectsSwitch`
  (старое имя `GameObjectSwitch`), `SpritesSwitch`, `ColorsSwitch`
  (старое имя `ColorSwitch`), `AnimatorStateSwitch`, `EventFire`.
- `ColorsSwitch` подхватывает одиночную цель старого `ColorSwitch._object` и
  переносит её в `_objects`.
- Editor-утилита `Tools → Vortex Tools → Migrate legacy StateSwitcher data`
  закрепляет перенос в префабах и открытых сценах.

Подробности и порядок установки — в `MIGRATION.md`.
