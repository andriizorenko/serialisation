# Homework.IO

Консольний застосунок на C# під завдання з `System.IO`, потоків, бінарних форматів, JSON і `FileSystemWatcher`.

## Що є в проєкті

- `Homework.IO.Core` — основна логіка по 5 завданнях.
- `Homework.IO.App` — консольний застосунок з підкомандами.
- `Homework.IO.Tests` — кілька простих unit-тестів на крайні випадки.

## Завдання 1. Нормалізатор текстових файлів

Реалізовано:
- читання тексту з виявленням BOM;
- видалення пробілів і табів у кінці рядків;
- нормалізація переносів (`--lf` або `--crlf`);
- запис у UTF-8 без BOM;
- рекурсивна обробка `.txt`;
- пропуск великих файлів;
- CSV-звіт;
- strict UTF-8 режим;
- збереження невалідних файлів у `invalid/`;
- атомарний запис через temp file і `File.Move` / `File.Replace`.

Приклад:
```bash
 dotnet run --project .\src\Homework.IO.App -- normalize .\input .\output --lf --strict
```

## Завдання 2. Надійне оновлення конфігурації

Реалізовано:
- запис конфігурації UTF-8 без BOM;
- явний `Flush`;
- атомарне оновлення через `*.tmp` + `File.Replace`;
- `.bak` резервна копія;
- retry з простим backoff на `IOException` і `UnauthorizedAccessException`;
- під час запису тимчасового файлу використано `FileShare.Read`.

Приклад:
```bash
 dotnet run --project .\src\Homework.IO.App -- config .\data\appsettings.txt
```

## Завдання 3. Двійкове сховище товарів

Формат:
- 4 байти ASCII `MAGC`;
- `Int32 Version`;
- v1: `Id`, `Price`, `Name`;
- v2: `Id`, `Price`, `Name`, `Category`.

Реалізовано:
- запис і читання v1/v2;
- перевірка `Magic` і `Version`;
- опція `--big-endian` для експорту лише `Id`.

Приклади:
```bash
 dotnet run --project .\src\Homework.IO.App -- products write .\data\products.bin --v2
 dotnet run --project .\src\Homework.IO.App -- products read .\data\products.bin
```

## Завдання 4. Профілі користувачів: JSON

Реалізовано:
- `System.Text.Json`;
- `JsonPropertyName`;
- `JsonIgnore` для `IsInternal`;
- UTC-час;
- список профілів в одному файлі;
- поле `Phone` зі зворотною сумісністю;
- `JsonExtensionData` для додаткових невідомих полів;
- валідація `Email` і `FullName` до збереження.

Приклади:
```bash
 dotnet run --project .\src\Homework.IO.App -- profiles save .\data\profile.json
 dotnet run --project .\src\Homework.IO.App -- profiles load .\data\profile.json
 dotnet run --project .\src\Homework.IO.App -- profiles save-list .\data\profiles.json
 dotnet run --project .\src\Homework.IO.App -- profiles load-list .\data\profiles.json
```

## Завдання 5. Міні-імпортер з теки

Реалізовано:
- `FileSystemWatcher` для `*.csv`;
- `Created/Changed`;
- `IncludeSubdirectories=true`;
- debounce через `Timer`;
- retry при блокуванні файлу;
- `errors.log`;
- канонізація шляху і перевірка, що він всередині sandbox;
- перенос у `processed/` з датою в імені;
- щоденний CSV-звіт.

Приклад:
```bash
 dotnet run --project .\src\Homework.IO.App -- watch .\sandbox
```

## Запуск тестів

```bash
 dotnet test
```

## Примітка

У мене тут не було встановленого `dotnet` SDK, тому я не зміг реально прогнати `build/test` у контейнері. Структуру і код перевірив вручну, але перед здачею краще один раз локально виконати:

```bash
 dotnet build
 dotnet test
```
