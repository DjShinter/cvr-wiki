---
title: Процесс сборки
description: Как CCK компилирует скрипты C# в модуль .wasm с помощью NativeAOT из предварительной версии .NET 10, WASI SDK 25 и модуля WASM для CCK версии 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

При каждой сборке аватара, предмета или мира в CCK обработчик `WasmBuildProcessor` собирает все компоненты `WasmBehaviour` и скрипты из `CCKWasmProjectDescriptor.includedScripts`, создаёт `WasmModule.csproj` и запускает для него `dotnet publish`. Полученный `Assets/WasmModule.wasm` хранится в `WasmVMAnchor` на корневом объекте. Инструменты сборки (предварительная версия .NET 10 SDK, WASI SDK 25 и модуль WASM для CCK версии 0.0.86) скачиваются при первом обращении в `ChilloutVR/CVRBuildTools/` внутри каталога локальных данных приложений.

## Закреплённые версии инструментов

Версии заданы константами в `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Инструмент | Назначение |
|------|------|
| .NET SDK 10.0.100-preview | Компилятор NativeAOT (ILC) для WASI/WASM. |
| WASI SDK 25.0 | Инструменты сборки `clang` и `wasm-ld`. |
| Модуль WASM для CCK версии 0.0.86 (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` и сборки-заглушки, на которые ссылаются скрипты при компиляции. |

## Куда устанавливаются инструменты

Инструменты устанавливаются в `ChilloutVR/CVRBuildTools/` внутри `Environment.SpecialFolder.LocalApplicationData`. В Windows это `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Методы `EnsureDotnetInstalled`, `EnsureWasiInstalled` и `EnsureCCKWasmModuleInstalled` в `WasmBuildUtility` проверяют установленную версию своего инструмента и скачивают закреплённую версию, если она отличается. .NET SDK устанавливается официальным скриптом `dotnet-install.ps1` или `dotnet-install.sh` (x64), WASI SDK берётся из выпусков `github.com/WebAssembly/wasi-sdk`, а модуль WASM для CCK скачивается как `release-0.0.86.zip` с `files.chilloutvr.net/wasm_module/`. Если в настройках редактора включён `UseDevWasmModule`, CCK пропускает скачивание модуля, а csproj импортирует `CCKWasmModule-dev`.

## Генерируемый csproj

При обычной сборке, когда `externalProjectPath` пуст, `WasmBuildUtility.GenerateCsproj` создаёт такой файл проекта.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{Unity Application.dataPath}/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_{AVATAR|PROP|WORLD};{custom defines}</DefineConstants>
    <!-- Added only if enableReflection == false on the descriptor: -->
    <IlcDisableReflection>true</IlcDisableReflection>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="{absolute path 1}" />
    <Compile Include="{absolute path 2}" />
    <!-- ... one line per script path collected ... -->
  </ItemGroup>

  <Import Project="{CVRBuildTools/CCKWasmModule[-dev]}/WasmModule.props" />
</Project>
```

Основные настройки подключаются через `WasmModule.props`. Там указаны целевая платформа .NET и RID для WASI/WASM, сборки-заглушки для типов Unity и доступного API CVR, параметры ILC и путь к выходному файлу `{WasmOutputPath}WasmModule.wasm`.

## Поиск скриптов

Метод `WasmBuildProcessor.BuildScripts` запускается при `OnPreProcess{Avatar|Spawnable|World}` и выполняет следующие шаги.

1. Обходит все компоненты `WasmBehaviour` в текущей иерархии и добавляет в список компиляции путь к исходному `MonoScript` каждого компонента. На его место обработчик добавляет `WasmRuntimeBehaviour` методом `CCKCommonTools.AddComponentInPlace`, копируя `enabled` и сериализованные данные полей. Исходный компонент удаляется после переназначения ссылок и событий UnityEvent.
2. Обходит `CCKWasmProjectDescriptor.includedScripts` и добавляет путь к файлу каждого `MonoScript`. Абстрактные типы и типы, которые не наследуют `WasmBehaviour`, пропускаются.
3. Проверяет каждый найденный тип с помощью рефлексии. `ScanForUnityEvents` ищет методы с именами флагов перечисления `UnityEvents` и выставляет соответствующие биты. `ScanForGameEvents` делает то же для `GameEvents`. Результат сохраняется в `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Сортирует классы по `WasmBuildUtility.GetHash` (хешу FNV-1a имени класса) и нумерует их с 0. Индекс становится значением `behaviourId`.
5. Генерирует `UnityEventRegister.cs` из `UnityEventSerializationContext` и помещает его рядом с csproj. Этот файл регистрирует все постоянные обработчики событий, найденные в сцене.
6. Запускает `dotnet publish -c Release`, а при отладке или в Play Mode использует `-c Debug`. Для сгенерированного проекта добавляет `--source https://api.nuget.org/v3/index.json`. Обработчик читает стандартный вывод и поток ошибок построчно и пишет в журнал через `Debug.LogWarning` строки с `: warning `, через `Debug.LogError` строки с `: error `, а при включённом подробном журнале сборки остальные строки пишет через `Debug.Log`. Строка с ошибкой или ненулевой код завершения прерывает сборку с исключением `WasmCompilationException`.
7. Импортирует полученный `Assets/WasmModule.wasm`. Если файла нет или импорт не удался, сборка завершается с исключением `FileNotFoundException`. Обработчик добавляет `WasmVMAnchor` на корневой объект, если компонента ещё нет, и задаёт `moduleAsset`, `behaviourInfos`, объединение всех `definedGameEvents` и `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, сейчас `1`).

Если обработчик не нашёл ни одного пути к скрипту, он останавливается до компиляции и контент собирается без модуля.

## Каталог проекта

Если вы не указали внешний проект, сгенерированный проект размещается в `Library/CCKWasmBuilds/{localEditorIdentifier}/` внутри проекта Unity. CCK перезаписывает csproj и `UnityEventRegister.cs` только при изменении их содержимого, поэтому при повторном запуске сборка остаётся инкрементальной.

## Модули предметов и аватаров

Процесс сборки одинаков для всех типов контента и различается только символом условной компиляции `CVR_SCRIPTING_CONTEXT_*`. При загрузке модули миров используют компоновщик для миров, а модули предметов и аватаров используют компоновщик для предметов. Модуль предмета или аватара с вызовами API, доступного только в мирах, по-прежнему собирается и загружается, но сами вызовы ничего не делают. Причина описана в разделе [«Компоновщики для миров и предметов»](architecture.md#two-linkers-world-and-prop).

## Путь к внешнему проекту

Если задан `CCKWasmProjectDescriptor.externalProjectPath`, CCK пропускает генерацию csproj и запускает `dotnet publish` для вашего проекта. Используйте этот вариант, если вам нужны пакеты NuGet (добавьте строки `<PackageReference>`), своя структура каталогов или проект модуля WASM, с которым смогут работать инструменты вне Unity. CCK публикует ваш проект без аргумента `--source`. Пакеты восстанавливаются из источников, заданных в вашей конфигурации NuGet. Сгенерированный проект всегда восстанавливает пакеты с nuget.org.

Перед запуском `dotnet` CCK удаляет переменную `MSBuildSDKsPath` из окружения, которое процесс наследует от редактора. Благодаря этому путь к SDK, заданный в другом месте, не влияет на сборку.

## Конфигурации Debug и Release

| Конфигурация | Когда используется | Команда | Результат |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, вне Play Mode | `dotnet publish -c Release` | Меньший и более быстрый `.wasm` без отладочной информации. |
| Debug | `enableDebugging == true` или Play Mode | `dotnet publish -c Debug` | Более крупный `.wasm` с секциями DWARF. Вызов Wasmtime `WithDebugInfo(true)` в конфигурации `WasmManager` позволяет получать полезные трассировки стека. |

`CCKEditorPrefs.WasmVerboseBuild` добавляет к команде публикации `-bl` (двоичный журнал) и выводит каждую строку через `Debug.Log`.

## Рефлексия

По умолчанию csproj задаёт `<IlcDisableReflection>true</IlcDisableReflection>`, чтобы ILC удалил таблицы метаданных для рефлексии. Модуль получается меньше, но код, который обращается к типам через рефлексию, перестаёт работать. Если включить `CCKWasmProjectDescriptor.enableReflection`, CCK уберёт это свойство и опубликует модуль с полной поддержкой рефлексии. Размер файла при этом заметно вырастет.

## Перенастройка событий Unity

При выполнении `BuildScripts` обработчик также проверяет все `SerializedProperty` типа `PersistentCall` (сериализованные данные обработчиков событий Unity). Если целью был экземпляр `WasmBehaviour`, обработчик заменяет её на соответствующий `WasmRuntimeBehaviour` и передаёт имя метода строкой. Подробности на странице [«Перенастройка событий Unity»](unity-events-rewiring.md).

## Результаты сборки

| Результат | Описание |
|--------|-------------|
| `Assets/WasmModule.wasm` | Двоичный файл модуля. Он создаётся заново при каждой сборке, поэтому не добавляйте его в коммиты и не правьте вручную. |
| `WasmVMAnchor` на корневом GameObject | Хранит ссылку на модуль для загрузки во время выполнения и метаданные компонентов поведения. |
| `{projectDirectory}/UnityEventRegister.cs` | Перезаписывается при изменении содержимого. Регистрирует постоянные обработчики событий UnityEvent. |
| `{projectDirectory}/WasmModule.csproj` | Перезаписывается при изменении содержимого. |

## Частые проблемы

Если сборка стоит на 50 %, обычно ещё идёт первая установка .NET SDK или WASI SDK. Посмотрите на подпись у индикатора выполнения. Если там написано «Installing .NET SDK», скачивание ещё идёт.

Ошибка `error CS0103` в классах `WasmModule` связана с тем, что проект компилируется через `Microsoft.NET.Sdk`, а типы вроде `UnityEngine.Object` берутся из сборок-заглушек, подключённых через `WasmModule.props`. Если пространства имён в скрипте расходятся с теми, которые предоставляют заглушки, сборка завершится ошибкой, даже если редактор Unity успешно скомпилировал скрипт.

Некоторые привязки всё ещё выбрасывают `NotImplementedException`, например `Player.SetOriginPosition`. Их список приведён на странице [«Функции хоста CVR»](api/cvr-bindings.md). Если вызов компилируется, но ничего не делает в предмете или аватаре, он доступен только в мирах. Это можно проверить в [каталоге привязок](api/bindings-surface.mdx).

## См. также

На странице [«Создание скрипта WASM»](authoring.md) описано, как писать скрипты. В разделе о [жизненном цикле модуля](runtime-lifecycle.md) описано, что происходит с ним после сборки, а на странице [«Ограничения»](limits.md) указано, что происходит, когда вызов выполняется слишком долго.
