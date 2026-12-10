# Starter Kit

Общая механика для нового проекта на Naninovel. Игры внутри нет: только кнопки, окна, звук и язык.

| Сборка | Что внутри |
|---|---|
| `StarterKit.UI` | `StateButton`, `SelectableStateButton` и группа, `StateSlider`, `ConfirmDialog`, `ErrorDialog`, `EscapeLayer` и `EscapeListener`, `VisibilityState` |
| `StarterKit.Audio` | `AudioController` — единственный вход в звук; проигрыватель, каталоги звуков, музыки и окружения, громкости, `SoundTrigger`, `MusicTrigger`, `VolumeSlider` |
| `StarterKit.Localization` | `TextDictionary`, `LocalizedLabel`, ассет локализации, файл выбранного языка |
| `StarterKit.Novel` | `NovelStartup` — запускает язык и громкости вместе с Naninovel; `NovelLanguage` — держит язык Naninovel тем же, что у игры |
| `StarterKit.Tools.Editor` | загрузка таблицы текстов из Google, выбор ключа в инспекторе, проверка ключей |

Нужны: Odin, UniTask, DOTween, Naninovel, UIStateSwitcher 1.1.0. В `dependencies` их нет, потому что они ставятся
файлами, — порядок установки описан в `README.md` стартового набора.

В проект Double Trouble пакет не ставится: там лежат исходники с теми же GUID.
