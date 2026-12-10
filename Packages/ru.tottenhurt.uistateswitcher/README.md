# UI State Switcher & Time Controller

Автономная выжимка трёх инструментов из **Vortex Framework**, собранная как отдельный
Unity-пакет: ставится в любой проект и работает без остального фреймворка.

| Инструмент | Что делает |
|---|---|
| **UIStateSwitcher** | Машина состояний UI. Массив именованных состояний, каждое — набор `StateItem`. 7 встроенных типов элементов, переключение по индексу / имени / enum-у, Odin-drawer с таблицей состояний и кнопкой Sync. |
| **TweenerSystem** | Твинеры: `TweenerHub` (узел-контроллер с логиками `TweenLogic` и пресетами) и `AsyncTween` (лёгкий fluent-твинер на UniTask). Используется свитчером через `TweenerHubSwitch` и `ColorsSwitch`. |
| **TimeController** | Центральный диспетчер отложенных вызовов, аккумуляции и покадровых колбэков + управляемый `Timer` с паузой. На нём держатся `GameObjectsSwitch` и `TweenerHub`. |

Подробная документация каждой подсистемы — в `Documentation~/` (ru + en), перенесена из
исходных README фреймворка.

> **Переезжаешь со старой реализации `UI.StateSwitcher` (сборка `ui`)?**
> Пакет встаёт на её место без потери данных на сценах — GUID скрипта, имена полей и
> типы `[SerializeReference]`-элементов сохранены. Порядок шагов и список различий в
> поведении — в [MIGRATION.md](MIGRATION.md).

---

## Требования

| Зависимость | Как ставится | Зачем |
|---|---|---|
| Unity **6000.0+** | — | целевая версия |
| **Odin Inspector** | asset store / .unitypackage в `Assets/Plugins` | атрибуты инспектора используются в рантайм-классах, зависимость жёсткая |
| **UniTask** | `https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask` | асинхронные твинеры |
| **com.unity.ugui** | подтягивается как зависимость пакета | `Image`, `Graphic`, `Outline`, TextMeshPro |

Odin и UniTask пакет **не объявляет** в `dependencies` (Odin — не UPM-пакет, UniTask —
git-зависимость, которую UPM не резолвит транзитивно). Их нужно поставить в проект самому.

**Spine** необязателен: с UPM-пакетом `com.esotericsoftware.spine.spine-unity` появляется элемент
`SpineAnimationSwitch`. Если Spine стоит не пакетом, а в `Assets`, символ `VORTEX_SPINE` добавляется вручную
в Scripting Define Symbols.

## Установка

Сначала ставятся Odin и UniTask, потом этот пакет: без них он не компилируется.

**Window → Package Manager → + → Install package from tarball** и указать `.tgz`. Или положить `.tgz` в `Packages/`
и добавить строку в `dependencies` файла `Packages/manifest.json`:

```json
"ru.tottenhurt.uistateswitcher": "file:ru.tottenhurt.uistateswitcher-1.1.0.tgz"
```

### Из папки

Скопировать папку в проект и подключить как локальный пакет:

```bash
"ru.tottenhurt.uistateswitcher": "file:../ExportedPackages/ru.tottenhurt.uistateswitcher"
```

Либо через **Window → Package Manager → + → Add package from disk** и указать `package.json`.

Для раздачи как `.tgz`: `npm pack` в корне папки пакета.

---

## Структура

```
ru.tottenhurt.uistateswitcher/
├── package.json
├── README.md · MIGRATION.md · CHANGELOG.md · LICENSE.md
├── Documentation~/                       # ru+en доки по трём подсистемам
├── Extensions/                           # дополнительные элементы, своя сборка
└── Runtime/
    ├── Vortex.Tools.StateSwitcher.asmdef # основная сборка пакета
    ├── TimeSystem/
    │   ├── TimeController.cs             # диспетчер отложенных вызовов
    │   ├── Timer.cs                      # таймер с паузой
    │   └── QueuedAction.cs
    ├── TweenerSystem/
    │   ├── TweenerHub.cs · TweenLogic.cs · TweenPreset.cs
    │   ├── TweenLogics/                  # CanvasOpacity, Color, FillImage, Pivot, RectScale, RectSize
    │   └── UniTaskTweener/               # AsyncTween, Easing, extensions, TweenerDebug
    ├── StateSwitcher/
    │   ├── UIStateSwitcher.cs · StateItem.cs
    │   ├── Items/                        # GameObjects, AnimatorBool, AnimatorState,
    │   │                                 # Colors, Sprites, EventFire, TweenerHub
    │   ├── Handlers/OnEnableStateRunner.cs
    │   └── Internal/OrderResolver.cs
    ├── Attributes/
    │   ├── StateSwitcherAttribute.cs     # биндинг свитчера к enum-у
    │   └── ClassLabelAttribute.cs
    └── EditorSupport/                    # весь код под #if UNITY_EDITOR
        ├── StateSwitcherDrawer.cs        # Odin-drawer с таблицей состояний
        ├── LegacyDataMigration.cs        # перенос данных со старой реализации
        ├── ClassLabelAttributeProcessor.cs
        ├── ToolsSettings.cs · ThemeColors.cs · DefaultColors.cs
        ├── DrawingUtility.cs
        └── AnimatorExt.cs
```

Основная сборка одна намеренно: часть editor-кода (`Clone()`, `DropDownItemName`, дропдауны
параметров аниматора) объявлена внутри рантайм-классов под `#if UNITY_EDITOR` и в
отдельную Editor-сборку не выносится.

---

## Быстрый старт

```csharp
using Vortex.Tools.UI.StateSwitcher;
using Vortex.Tools.UI.Attributes;

public enum ButtonStates { Normal, Hover, Pressed, Disabled }

public class MyView : MonoBehaviour
{
    [SerializeField, StateSwitcher(typeof(ButtonStates))]
    private UIStateSwitcher switcher;

    private void OnEnable() => switcher.Set(ButtonStates.Normal);
}
```

`UIStateSwitcher` вешается на объект, состояния и их `StateItem`-ы набираются в инспекторе.
Атрибут `[StateSwitcher(typeof(Enum))]` рисует над полем таблицу состояний с подсветкой
активного; клик по строке переключает свитчер прямо в редакторе, кнопка **Sync**
синхронизирует имена состояний с описаниями значений enum-а.

```csharp
TimeController.Call(() => Refresh(), 0.5f, this);   // отложенный вызов с владельцем
TimeController.RemoveCall(this);                    // отмена
var timer = new Timer(5f, OnRunOut);                // таймер с паузой
```

## Дополнительные элементы (`Extensions`)

| Элемент | В списке инспектора | Что делает при входе в состояние |
|---|---|---|
| `PositionSwitch` | Graphics → Switch Position | ставит локальную позицию |
| `ScaleSwitch` | Graphics → Switch Scale | задаёт масштаб |
| `SizeSwitch` | Graphics → Switch Size | задаёт ширину и высоту |
| `PivotSwitch` | Graphics → Switch Pivot | задаёт опорную точку |
| `ComponentsSwitch` | Objects → Components Switch | включает компоненты, при выходе выключает |
| `SpineAnimationSwitch` | SpineAnimatorControl → Switch Spine Animation | включает анимацию Spine по имени |

Все, кроме `ComponentsSwitch`, при выходе ничего не возвращают: значение держится, пока другое состояние не задаст своё.

Для `TweenerHub` есть логика `RectSizeLogic`: плавно ведёт ширину и высоту.

## Свои элементы состояния

`StateItem` — абстрактный класс, наследники автоматически попадают в дропдаун инспектора:

```csharp
[Serializable]
public class MySwitch : StateItem
{
    [SerializeField] private MyComponent target;

    public override void Set() => target.TurnOn();
    public override void DefaultState() => target.TurnOff();

#if UNITY_EDITOR
    public override string DropDownGroupName => "My Group";
    public override string DropDownItemName => "My Switch";
    public override StateItem Clone() => new MySwitch { target = target };
#endif
}
```

---

## Отличия от кода внутри фреймворка

Инструменты перенесены как есть; правки — только там, где код тянул за собой другие
подсистемы Vortex. Полный список — в `CHANGELOG.md`, кратко:

- **Неймспейсы** `Vortex.Unity.*` → `Vortex.Tools.*`. Так пакет и полный Vortex Framework
  могут стоять в одном проекте, не конфликтуя типами.
- **`Set(ExtensibleEnum)` → `SetByOrder(object)`.** `ExtensibleEnum` завязан на сериализатор
  фреймворка, поэтому связь сделана duck-typed через рефлексию: свитчеру достаточно
  int-свойства `Order` у значения, а `[StateSwitcher(typeof(T))]` — статического
  `GetAll(Type)` и свойств `Order`/`Key`. В проекте с Vortex Framework поведение прежнее.
- **Флаг лога твинера** переехал из `SettingsSystem` в `TweenerDebug`
  (меню `Tools → Vortex Tools → Async Tween Logs`).
- **Палитра инспектора** (`ToolsSettings`) стала статической со встроенными пресетами
  Light/Pro вместо ScriptableObject-ассета из CoreAssets. Подменяется через
  `ToolsSettings.OverrideTheme(light, pro)`.
- **`TweenPreset`** создаётся через `Create → Vortex Tools → Tween Preset`.
- **`.meta`-файлы пакет несёт свои**, с GUID'ами, отличными от Vortex Framework, — чтобы
  оба могли стоять в одном проекте. Исключение: `UIStateSwitcher.cs`, `StateItem.cs` и
  `OnEnableStateRunner.cs` унаследовали GUID'ы старой реализации `UI.StateSwitcher`
  ради бесшовного переезда — см. [MIGRATION.md](MIGRATION.md).
- **Совместимость со старой реализацией**: `[FormerlySerializedAs]` на переименованных
  полях, `[MovedFrom]` на классах элементов состояния, перенос одиночного
  `ColorSwitch._object` в `ColorsSwitch._objects` и Editor-утилита
  `Tools → Vortex Tools → Migrate legacy StateSwitcher data`.

### Что не вошло

Классы, завязанные на другие подсистемы фреймворка (локализация, реактивные данные,
`UIComponent`, Spine, Naninovel), в пакет не перенесены:

`TextSwitch`, `Bool2StateSwitcherHandler`, `Int2StateSwitcherHandler`,
`ReactiveDataForSwitchHandler`, `SliderValueSwitcher`, `ExtensibleEnumValueSwitcherHandler`,
`ZPositionSwitch`, `MeshRendererOrderSwitch`, `SpineSkinSwitch`. Свой `SpineAnimationSwitch` есть с версии 1.1.0.

Все они — наследники `StateItem` или тонкие мосты к `UIStateSwitcher`, так что при
необходимости переносятся в проект отдельными файлами поверх этого пакета.

---

## Лицензия

MIT, см. `LICENSE.md`.
