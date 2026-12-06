# Сборка и запуск RISC CPU Simulation

## 1. Назначение проекта

`RISC CPU Simulation` — консольное приложение для выполнения бинарных программ, созданных проектным ассемблером. Симулятор принимает файл `.bin`, загружает машинный код и выполняет его на модели процессора с пятистадийным конвейером.

Исходный файл `.asm` симулятор напрямую не принимает. Сначала его нужно обработать проектом `RISC CPU Assembler`.

## 2. Требования

Для сборки требуется **.NET 10 SDK**, поскольку проект нацелен на `net10.0`.

Проверить установленные SDK:

```bash
dotnet --list-sdks
```

Если версии `10.x` нет, установите .NET 10 SDK: <https://dotnet.microsoft.com/download/dotnet/10.0>.

Проект симулятора ссылается на `RISC CPU Assembler` через `ProjectReference`, поэтому при сборке симулятора также собирается необходимая библиотека ассемблера.

## 3. Структура проекта Simulation

| Каталог / файл | Назначение |
|---|---|
| `Cli/Program.cs` | Точка входа, загрузка программы и запуск симуляции |
| `Cli/CommandLine.cs` | Разбор параметров командной строки |
| `Cli/BinaryReader.cs` | Чтение заголовка и машинного кода бинарного файла |
| `Cpu.cs` | Создание и управление моделью CPU |
| `Decoder.cs` | Декодирование машинных инструкций |
| `Core/Alu.cs` | Арифметические и логические операции |
| `Core/ControlUnit.cs` | Управляющие сигналы инструкций |
| `Core/Memory.cs` | Память инструкций и данных |
| `Core/RegisterFile.cs` | Регистровый файл |
| `Pipeline/Pipeline.cs` | Пятистадийный конвейер |
| `Pipeline/PipelineRegisters.cs` | Межстадийные регистры |
| `Pipeline/ForwardingUint.cs` | Обход данных |
| `Pipeline/HazardUnit.cs` | Обработка конфликтов |

## 4. Сборка

Перейдите в корневой каталог решения, где находится `RISC CPU.slnx`:

## 1. Установка и запуск
Установка:
```bash
git clone https://github.com/amesu-dev/RISC-CPU.git
cd "RISC-CPU/RISC CPU Assembler"
```

Сборка:
```bash
dotnet build "RISC CPU Assembler.csproj"
```

Запуск:
```bash
dotnet run --project "RISC CPU Assembler.csproj" -- <input.asm> [options]
```

Справка:
```bash
dotnet run --project "RISC CPU Assembler.csproj" -- --help
```

## 5. Подготовка бинарного файла

Симулятору требуется `.bin`, созданный [ассемблером проекта](../RISC%20CPU%20Assembler/docs/INSTALL.md).

Например, из корневого каталога решения:

```bash
dotnet run --project "RISC CPU Assembler/RISC CPU Assembler.csproj" -c Release -- \
  "Examples/src/loop.asm" \
  -o "Examples/bin"
```

После успешной сборки программы должен появиться файл `Examples/bin/loop.bin`.

Если в вашей копии проекта исходный пример расположен в другом каталоге, укажите фактический путь к `.asm`.

## 6. Обычный запуск

Запустите симулятор, передав путь к бинарному файлу:

```bash
dotnet run --project "RISC CPU Simulation/RISC CPU Simulation.csproj" -c Release -- \
  "Examples/bin/loop.bin"
```

При запуске уже собранного приложения можно вызвать DLL напрямую:

```bash
dotnet "RISC CPU Simulation/bin/Release/net10.0/RISC CPU Simulation.dll" \
  "Examples/bin/loop.bin"
```

Путь к файлу может быть абсолютным или относительным. Относительный путь разрешается относительно текущего рабочего каталога терминала.

## 7. Трассировка конвейера

Параметр `-t` или `--trace` включает вывод состояния пяти стадий конвейера и регистров:

```bash
dotnet run --project "RISC CPU Simulation/RISC CPU Simulation.csproj" -c Release -- \
  "Examples/bin/loop.bin" --trace
```

В каждой записи трассировки отображаются:

- IF — выборка инструкции;
- ID — декодирование и чтение регистров;
- EX — ALU и вычисление переходов;
- ME — доступ к памяти;
- WB — запись результата;
- PC каждой стадии;
- значения регистров `r00`–`r31`.

Трассировка выводится по событию `Pipeline.OnTrace`. Если параметр `--trace` не задан, обработчик события не печатает состояние.

## 8. Пошаговое выполнение

Параметр `--steps` включает паузу после каждого такта. Для продолжения нажмите Enter:

```bash
dotnet run --project "RISC CPU Simulation/RISC CPU Simulation.csproj" -c Release -- \
  "Examples/bin/loop.bin" --trace --steps
```

Параметр `--steps` можно использовать без `--trace`, но для анализа работы конвейера обычно удобнее включать оба параметра.

В пошаговом режиме CLI выполняет не более 10 000 тактов. Для перехода к следующему такту требуется нажатие Enter; остальные клавиши не продолжают выполнение.

## 9. Аргументы командной строки

| Параметр | Назначение |
|---|---|
| `<input.bin>` | Путь к входному бинарному файлу; обязателен |
| `-t`, `--trace` | Вывод состояния конвейера и регистров |
| `--steps` | Пауза после каждого такта до нажатия Enter |
| `-h`, `--help` | Вывести справку |
| `-v`, `--version` | Вывести версию |

Версия, указанная в текущем исходном коде: `0.1.0`.

Примеры:

```bash
# Справка
dotnet run --project "RISC CPU Simulation/RISC CPU Simulation.csproj" -- --help

# Версия
dotnet run --project "RISC CPU Simulation/RISC CPU Simulation.csproj" -- --version

# Обычный запуск
dotnet run --project "RISC CPU Simulation/RISC CPU Simulation.csproj" -- "program.bin"

# Трассировка
dotnet run --project "RISC CPU Simulation/RISC CPU Simulation.csproj" -- "program.bin" -t

# Пошаговый режим с трассировкой
dotnet run --project "RISC CPU Simulation/RISC CPU Simulation.csproj" -- "program.bin" --steps --trace
```

В текущем парсере надёжно используйте позиционный аргумент `<input.bin>`. Хотя в парсере присутствуют ветки для `--input`, обработка значения не согласована с циклом разбора аргументов; вариант `--input=...` также попадает в обработку лишнего аргумента.

## 10. Настройка запуска в Visual Studio

В проекте есть профиль `RISC CPU Simulation` в `Properties/launchSettings.json`. В нём задан пример аргументов с абсолютным путём к `memory.bin` и параметрами `--trace --steps`.

Этот путь относится к машине, на которой создавался профиль. Перед запуском на другой машине замените его на путь к вашему `.bin`.

Порядок настройки:

1. Откройте `RISC CPU.slnx`.
2. Восстановите NuGet-пакеты и дождитесь завершения загрузки проектов.
3. Выберите `RISC CPU Simulation` в качестве запускаемого проекта.
4. Откройте свойства отладки / профиль запуска.
5. Замените аргументы командной строки на путь к существующему `.bin`.
6. При необходимости добавьте `--trace` и/или `--steps`.
7. Запустите проект.

## 11. Запуск тестов

Тесты CPU находятся в проекте `RISC CPU Tests`. Из корневого каталога решения выполните:

```bash
dotnet test "RISC CPU Tests/RISC CPU Tests.csproj" -c Release
```

Или запустите все тесты решения:

```bash
dotnet test "RISC CPU.slnx" -c Release
```

## 12. Полный цикл: сборка, ассемблирование, симуляция

```bash
# 1. Собрать решение
dotnet build "RISC CPU.slnx" -c Release

# 2. Создать бинарную программу
dotnet run --project "RISC CPU Assembler/RISC CPU Assembler.csproj" -c Release -- \
  "Examples/src/loop.asm" \
  -o "Examples/bin/loop.bin"

# 3. Запустить симуляцию
dotnet run --project "RISC CPU Simulation/RISC CPU Simulation.csproj" -c Release -- \
  "Examples/bin/loop.bin" --trace
```

```text
        loop.asm
            |
            v
+------------------------+
|     RISC CPU Assembler |
+------------------------+
            |
            v
        loop.bin
            |
            v
+------------------------+
|    RISC CPU Simulation |
+------------------------+
            |
            v
     Pipeline.Tick()
            |
            v
       выполнение
```

## 13. Остановка и лимиты

- `ECALL` и `EBREAK` переводят конвейер в режим draining: новые инструкции перестают поступать, а уже находящиеся в конвейере завершаются.
- `Cpu.Run()` по умолчанию выполняет не более 1 000 000 тактов за один вызов.
- Пошаговый режим CLI ограничен 10 000 тактами.
- `Cpu.Run()` возвращает число выполненных за вызов тактов. Достижение лимита не означает, что `Halted` стал `true`.
- Причина остановки доступна через `Cpu.HaltReason`.

## 14. Типичные ошибки

| Сообщение / ситуация | Что проверить |
|---|---|
| `no input file specified` | Передан ли позиционный путь к `.bin` |
| `File '...' does not exists` | Существует ли файл и правильно ли указан путь |
| `File is not executable` | Передан ли бинарный файл с сигнатурой `RCPU`, созданный ассемблером проекта |
| `unknown instruction ...` | Корректно ли машинное слово и поддерживается ли его кодировка декодером |
| `out-of-range memory access ...` | Не выходит ли обращение к памяти за пределы выделенного массива |
| `image does not fit in memory` | Не превышает ли загружаемый образ размер памяти CPU (по умолчанию 64 KiB) |
| Ошибка `dotnet` / `net10.0` | Установлен ли .NET 10 SDK |
| Пошаговый режим ждёт ввода | Нажмите Enter для выполнения следующего такта |

## 15. Ограничения текущей реализации

Загрузчик `ProgramBinaryReader` выделяет массив данных по размеру из заголовка, но не читает содержимое секции данных из файла. Поэтому при запуске через CLI программа получает нулевую область данных, даже если ассемблер записал данные в `.bin`. При использовании `Cpu.FromProgram()` напрямую с объектом `AssembledProgram`, созданным ассемблером в памяти, метод `ToMemoryImage()` переносит секцию данных корректно.

Кроме того, в текущем парсере аргументов используйте позиционный путь к бинарному файлу: варианты `--input` и `--input=...` присутствуют в коде, но обрабатываются некорректно.

