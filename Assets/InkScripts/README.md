# Ink-сценарии

Папка содержит исходные Ink-файлы и скомпилированные JSON-файлы, которые читает `ScriptReader`.

| Файл | Ответственность | Заметки |
| --- | --- | --- |
| `Chapter1.ink` | Основной сценарий первой главы. | Это исходник, который нужно редактировать вручную. |
| `Chapter1.json` | Скомпилированная версия `Chapter1.ink` для Ink runtime. | Должен обновляться после изменения `.ink`. |
| `Test.ink` | Тестовый или черновой Ink-сценарий. | Стоит держать отдельно от основного сюжета. |
| `Test.json` | Скомпилированная версия `Test.ink`. | Используется только если сцена явно подключает этот TextAsset. |

## Контракт с C#-кодом

`ScriptReader` ожидает внешние функции Ink:

- `Character(name)`
- `Sound(name)`
- `StartMiniGame(sceneName)`
- `Background(name)`
- `PhoneButton(command)`
- `PhoneReturnLabel(label)`
- `AddStat(statName, value)`
- `SetStat(statName, value)`
- `GetStat(statName)`

При переименовании функций в Ink нужно синхронно обновлять привязки в `ScriptReader`.
