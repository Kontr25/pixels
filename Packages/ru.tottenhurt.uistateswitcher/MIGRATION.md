# Переезд со старой реализации UI State Switcher

Пакет собран так, чтобы встать **на место** старой реализации из
`Assets/Scripts/UITools` (namespace `UI.StateSwitcher`, сборка `ui`): значения,
выставленные в инспекторе на сценах и префабах, переносятся автоматически.

## Что переносится само

| Механизм | Что чинит |
|---|---|
| GUID `e7e27547ad8e9b940a928d44b8ef63bd` в `Runtime/StateSwitcher/UIStateSwitcher.cs.meta` | Компоненты на сценах не становятся Missing Script — ссылка `m_Script` попадает в новый файл |
| `[FormerlySerializedAs]` | Переименованные поля: `_states` → `states`, `_stateOnEnable` → `stateOnEnable`, `_duplicateOnCreate` → `duplicateOnCreate`, `_name` → `name`, `_stateItems` → `stateItems` |
| `[MovedFrom]` | `[SerializeReference]`-элементы состояний: старые записи `type: {class: X, ns: UI.StateSwitcher, asm: ui}` привязываются к новым классам |
| `ColorsSwitch.MigrateLegacyTarget()` | Старый одиночный `ColorSwitch` хранил цель в `_object`, новый `ColorsSwitch` — в массиве `_objects`. Ссылка подхватывается и переносится в массив |

Таблица соответствия элементов состояния:

| Старый класс (`UI.StateSwitcher`, asm `ui`) | Новый класс | Поля |
|---|---|---|
| `GameObjectSwitch` | `GameObjectsSwitch` | `links` — совпадают |
| `SpritesSwitch` | `SpritesSwitch` | `_sprite`, `_images` — совпадают |
| `ColorSwitch` | `ColorsSwitch` | `_object` → первый элемент `_objects`, остальные совпадают |
| `AnimatorStateSwitch` | `AnimatorStateSwitch` | `_animator`, `_stateName`, `_stateNumber`, `_defaultStateNumber` — совпадают |
| `EventFire` | `EventFire` | `events` — совпадают |
| `OnEnableStateRunner` | `OnEnableStateRunner` | GUID сохранён |

## Что не переносится

У старой версии есть элементы состояния, которых в новой нет:
`AnchorPositionSwitcher`, `ButtonsUnlockSwitch`, `MeshMaterialSwitch`, `OutlineSwitch`,
`PositionSwitch`, `RaycastSwitch`, `ScaleSwitch`, `TweenersSwitch`, а также старый
`ColorsSwitch` (множественный, но с другой семантикой) и вся папка `Tweeners/`
(`TweenerBase` и наследники — их заменяет `TweenerHub`).

Три из них — `PositionSwitch`, `ScaleSwitch`, `ColorSwitch` — были на DOTween.

> В проекте `DoubleTroubleTextMiniGames` на момент сборки пакета **ни один из этих
> классов не встречается ни в одной сцене, префабе или ассете** — проверено обходом
> всех `.unity` / `.prefab` / `.asset`. Реально в данных лежат только
> `GameObjectSwitch` (9 шт.), `SpritesSwitch` (5 шт.) и `ColorSwitch` (4 шт.),
> все три переносятся. Если появится ветка, где эти элементы использовались, —
> их придётся переписать под новый `StateItem` вручную.

---

## Порядок установки

### 1. Удалить старую реализацию — **до** установки пакета

```
Assets/Scripts/UITools/
```

Порядок важен: пакет несёт тот же GUID `e7e27547…` для `UIStateSwitcher.cs`.
Если оба файла окажутся в проекте одновременно, Unity увидит дублирующийся GUID и
выберет один из них произвольно.

Всю папку удалять безопасно: кроме `UIStateSwitcher.cs`, ни один скрипт из неё не
встречается в сценах и префабах (`UIBase`, `AutoHeightSmart`, все `Tweeners/*`,
все неиспользуемые Items — 0 ссылок).

### 2. Поставить UniTask

Пакету он нужен для `AsyncTween`. В `Packages/manifest.json`:

```json
"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask",
```

Odin Inspector в проекте уже есть.

### 3. Поставить пакет

```json
"ru.tottenhurt.uistateswitcher": "file:../ExportedPackages/ru.tottenhurt.uistateswitcher",
```

Путь — относительно папки `Packages`. Либо **Window → Package Manager → + → Add
package from disk** и указать `package.json`.

### 4. Починить ссылку на сборку

`Assets/Battle/Runtime/DoubleTrouble.Battle.asmdef`: заменить `"ui"` на
`"Vortex.Tools.StateSwitcher"`.

```json
{
  "name": "DoubleTrouble.Battle",
  "rootNamespace": "DoubleTrouble.Battle",
  "references": [
    "Vortex.Tools.StateSwitcher"
  ],
  "autoReferenced": true
}
```

### 5. Поправить `using` в четырёх файлах

`using UI.StateSwitcher;` → `using Vortex.Tools.UI.StateSwitcher;`

- `Assets/Battle/Runtime/Characters/CharacterView.cs`
- `Assets/Battle/Runtime/Characters/SwitcherCharacterVisual.cs`
- `Assets/Battle/Runtime/Skills/SkillButtonView.cs`
- `Assets/Battle/Runtime/Skills/SkillPanelView.cs`

Одной командой из корня проекта (Git Bash):

```bash
sed -i 's/^using UI\.StateSwitcher;$/using Vortex.Tools.UI.StateSwitcher;/' Assets/Battle/Runtime/Characters/CharacterView.cs Assets/Battle/Runtime/Characters/SwitcherCharacterVisual.cs Assets/Battle/Runtime/Skills/SkillButtonView.cs Assets/Battle/Runtime/Skills/SkillPanelView.cs
```

### 6. Заменить `[StateModes]` на `[StateSwitcher]`

Единственное место — `Assets/Battle/Runtime/Characters/SwitcherCharacterVisual.cs`:

```csharp
using Vortex.Tools.UI.Attributes;   // было: using UI.Attributes;
...
[StateSwitcher(typeof(CharacterAnimationState))]   // было: [StateModes(...)]
[SerializeField] private UIStateSwitcher _stateSwitcher;
```

Новый атрибут — прямой наследник идеи старого `StateModes`, только рисует таблицу
состояний богаче и умеет кнопку **Sync**. На сериализованные данные не влияет.

### 7. Прогнать миграцию данных и сохранить

Меню **Tools → Vortex Tools → Migrate legacy StateSwitcher data**.

Утилита проходит по всем префабам и открытым сценам, доносит `ColorSwitch._object`
в `ColorsSwitch._objects` и сохраняет ассеты. Без неё всё тоже работает — перенос
случится в рантайме при первом применении состояния, — но легаси-поле останется
висеть в YAML. Повторный запуск безопасен.

Сцену `Assets/Scenes/BattlePrototype.unity` нужно открыть перед запуском (утилита
трогает только открытые сцены, чтобы не переписывать проект целиком без спроса).

Затрагиваемые файлы:

- `Assets/Battle/MiniGameResorces/Prefabs/CharacterBase.prefab`
- `Assets/Battle/MiniGameResorces/Prefabs/SkillButton.prefab`
- `Assets/Scenes/BattlePrototype.unity`

---

## Различия в поведении, за которыми стоит присмотреть

**1. Состояние при повторном включении объекта.** Старая версия применяла
`_stateOnEnable` в `OnEnable` — то есть каждый раз, когда объект включали. Новая
делает это один раз в `Awake` (`ResetStates()`), дальше состояние держится тем, что
выставил код.

Все пять свитчеров в проекте имеют `_setOnEnableState: 1`, и все они управляются
кодом явно (`SkillButtonView`, `SkillPanelView`, `CharacterView`,
`SwitcherCharacterVisual`), так что разницы быть не должно. Если где-то всё же
понадобится старое поведение — на объект вешается компонент **`OnEnableStateRunner`**
из этого же пакета: он ровно это и делает.

**2. Сброс предыдущего состояния.** Старая версия при каждом переключении вызывала
`DefaultState()` у элементов **всех** состояний, новая — только у предыдущего
(плюс у всех сразу при старте, в `ResetStates()`). Итог для `GameObjectSwitch` /
`SpritesSwitch` / `ColorSwitch` тот же, но переключение стало дешевле и перестало
дёргать чужие объекты.

**3. `Set(string)` с несуществующим именем.** Старая версия кидала исключение,
новая пишет `LogError` и откатывается в `stateOnEnable` — свитчер не остаётся в
неопределённом состоянии.

**4. `Reset()` → `ResetStates()`.** Публичный метод переименован (в старой версии
он назывался `Reset()` и заодно перехватывался Unity как magic-метод компонента).
Вызовов из кода проекта нет.

**5. `Set(Enum)`.** Старая версия брала `state.GetHashCode()`, новая —
`Convert.ToInt32(state)`. Для `SkillButtonState`, `VisibilityState`,
`CharacterAnimationState`, `CharacterSelectionState` (обычные int-енамы) результат
одинаковый.

---

## Проверка после установки

1. Консоль чистая, нет `Missing (Mono Script)` ни на одном из трёх файлов.
2. Открыть `SkillButton.prefab` — у свитчеров на месте имена состояний
   (`Deselected` / `Selected` / `Disabled`, `Hidden` / `Visible`) и заполненные
   элементы: у `ColorsSwitch` — цвет и объект в списке, у `GameObjectsSwitch` — ссылки.
3. В инспекторе `SwitcherCharacterVisual` над полем свитчера рисуется таблица
   состояний из `CharacterAnimationState` с подсветкой активного.
4. Запустить `BattlePrototype` — выбор скилла и персонажа переключает визуал.
