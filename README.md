# Пустышка: проект, с которого начинается новая игра

Пакеты уже стоят, Naninovel, звук, язык и ввод настроены. Есть меню, пауза, сохранение и проигрывание сцен по списку.

Репозиторий держать приватным: внутри платные Naninovel и Odin.

## Как начать новую игру

1. На GitHub у репозитория пустышки — **Use this template** → новый **приватный** репозиторий → склонировать.
   Без GitHub: скопировать папку, кроме `Library`, `Temp`, `Logs`, `UserSettings` и `.git`.
2. Удалить файл `Assets/NaninovelData/.nani/ProjectId.txt`: это номер самой пустышки,
   новой игре он не нужен, без него всё работает.
3. Открыть в Unity **6000.3.12f1**. Первый раз открывается долго: собирается `Library`. Нужен интернет: пакет Unity MCP
   качается с GitHub.
4. Edit → Project Settings → Player: **Company Name** и **Product Name**. От них зависит папка сохранений: если не сменить,
   две игры будут писать в одну.
5. Номера гугл-таблиц и листы, конфигов два:
   - `Assets/_Configs/Localization/LocalizationSheets` — тексты игры, кнопка «Обновить»;
   - `Assets/_Configs/Narrative/NarrativeSheets` — сцены, кнопка «Обновить всё». Она удаляет из `Assets/Scenario` сцены,
     которых нет в таблице, и `Sample.nani` тоже.
6. Сцена `Entry`, объект `Startup`, компонент **Game Entry**, поле **Scenes** — сцены своей истории по порядку вместо `Sample`.
7. Открыть папку в Claude Code. Он спросит, чего не хватает в карточке проекта в `CLAUDE.md`, и заполнит её.

## Что внутри

| Где | Что |
|---|---|
| `Assets/Scenes/Entry` | первая сцена: камера, EventSystem, звук, запуск языка, Escape, Naninovel, запуск игры, меню и пауза |
| `Assets/Code` | каркас игры: хозяин, проигрыватель сцен, меню, запуск. Устройство — в `ARCHITECTURE_REFERENCE.md` |
| `Assets/_Content/Prefabs/MainMenu` | окна меню и паузы, черновой вид без картинок |
| `Assets/_Content/Prefabs/UIPrimitive` | `StateButtonDefault`, `StateButtonWithoutIcon`, `StateSlider` |
| `Assets/_Configs` | звук и микшер, языки и таблица текстов, таблица сцен, действия ввода |
| `Assets/Scenario/Sample.nani` | проверочная сцена с английским переводом; когда появятся свои сцены — удалить вместе с `Sample.txt` |
| `Packages/com.buraev.starter-kit` | кнопки, окна, Escape, звук, локализация |
| `Packages/com.buraev.narrative-import` | сборка сцен Naninovel из гугл-таблицы |
| `Packages/ru.tottenhurt.uistateswitcher` | UIStateSwitcher с нашими дополнениями |
| `CLAUDE.md`, `ARCHITECTURE_REFERENCE.md`, `UI_LAYOUT_RULES.md`, `.claude/skills`, `AITools` | правила и скиллы Claude |

Чужое: Naninovel 1.21, Odin, DOTween, UniTask 2.5.11, Addressables, Input System, Unity MCP.

## Что уже настроено

- Игра — хозяин, Naninovel — проигрыватель: сам он не начинает показывать сцены, титульной и стартовой сцены у него нет.
- Naninovel играет через микшер игры и берёт у неё язык и громкости.
- Объекты Naninovel лежат на слое `Naninovel`, камера игры их не рисует.
- EventSystem один, он в сцене `Entry`.
- Play Mode запускается без перезагрузки домена: статические поля и события сами не сбрасываются.

## Что доделать в новой игре

- Вид меню и паузы: сейчас это белые кнопки без картинок и надписи стандартным шрифтом.
- Надписи меню и паузы только русские: их ключи заводятся в таблице новой игры, потом на надпись ставится `LocalizedLabel`.

## Как обновлять

- Общий код (три наших пакета) правится **только здесь**, не внутри игр. После правки подними `version` в `package.json` пакета.
- Старая игра получает правку заменой папки пакета в `Packages` целиком.
- Сюда возвращается то, что пригодилось уже во второй игре. Механик одной игры (бой, карта, инвентарь) здесь нет.
