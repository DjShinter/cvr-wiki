---
title: Процесс сборки
description: Подготовка модуля .wasm из скриптов C# в CCK с помощью NativeAOT из предварительной версии .NET 10, WASI SDK 25 и модуля WASM для CCK версии 0.0.86.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

При каждой сборке аватара, предмета или мира в CCK обработчик `WasmBuildProcessor` находит все компоненты `WasmBehaviour` и скрипты из `CCKWasmProjectDescriptor.includedScripts`, формирует `WasmModule.csproj` и запускает для этого проекта `dotnet publish`. Ссылку на полученный файл `Assets/WasmModule.wasm` хранит компонент `WasmVMAnchor` на корневом объекте. При первом использовании CCK скачивает инструменты сборки в папку `ChilloutVR/CVRBuildTools/` в каталоге локальных данных приложений. В комплект входят предварительная версия .NET 10 SDK, WASI SDK 25 и модуль WASM для CCK версии 0.0.86.

## Закреплённые версии инструментов [#pinned-tool-versions]

Номера версий инструментов CCK берёт из констант в `WasmBuildUtility`.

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

## Каталог установки инструментов [#tool-install-location]

CCK устанавливает инструменты в папку `ChilloutVR/CVRBuildTools/` в каталоге `Environment.SpecialFolder.LocalApplicationData`, которому в Windows соответствует `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Каждый из методов `EnsureDotnetInstalled`, `EnsureWasiInstalled` и `EnsureCCKWasmModuleInstalled` в `WasmBuildUtility` проверяет установленную версию своего инструмента и скачивает закреплённую версию, если они различаются. Для установки .NET SDK (x64) CCK запускает официальный скрипт `dotnet-install.ps1` или `dotnet-install.sh`. WASI SDK он берёт из выпусков `github.com/WebAssembly/wasi-sdk`, а модуль WASM для CCK загружает в виде архива `release-0.0.86.zip` с `files.chilloutvr.net/wasm_module/`. При включённой настройке редактора `UseDevWasmModule` загрузка модуля пропускается, а файл проекта импортирует `CCKWasmModule-dev`.

## Генерация файла проекта [#generated-csproj]

Если `externalProjectPath` не задан, `WasmBuildUtility.GenerateCsproj` создаёт файл проекта следующего вида.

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

Большинство настроек проект получает из `WasmModule.props`, где заданы целевая платформа .NET и RID для WASI/WASM, сборки-заглушки с типами Unity и доступным API CVR, параметры ILC и путь к выходному файлу `{WasmOutputPath}WasmModule.wasm`.

## Поиск скриптов [#script-discovery]

Метод `WasmBuildProcessor.BuildScripts` запускается на этапе `OnPreProcess{Avatar|Spawnable|World}` и автоматически собирает скрипты по следующему алгоритму.

1. Для каждого компонента `WasmBehaviour` в текущей иерархии внесите путь к исходному `MonoScript` в список файлов для компиляции. Добавьте на место исходного компонента `WasmRuntimeBehaviour` методом `CCKCommonTools.AddComponentInPlace`, скопировав `enabled` и сериализованные данные полей. Удалите исходный компонент после переназначения ссылок и событий UnityEvent.
2. Переберите записи в `CCKWasmProjectDescriptor.includedScripts` и добавьте путь к файлу каждого `MonoScript`, пропуская абстрактные типы и типы, которые не наследуются от `WasmBehaviour`.
3. Проверьте каждый найденный тип с помощью рефлексии. Метод `ScanForUnityEvents` ищет методы, имена которых совпадают с именами флагов перечисления `UnityEvents`, и выставляет соответствующие биты, а `ScanForGameEvents` делает то же для `GameEvents`. Сохраните результат в `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Отсортируйте классы по значению `WasmBuildUtility.GetHash` (хешу FNV-1a от имени класса) и пронумеруйте их начиная с 0. Полученный порядковый номер станет значением `behaviourId`.
5. Сформируйте `UnityEventRegister.cs` по данным из `UnityEventSerializationContext` и поместите его рядом с файлом проекта. Сгенерированный код регистрирует все постоянные обработчики событий, найденные в сцене.
6. Запустите `dotnet publish -c Release`, а при отладке или в режиме Play Mode используйте `-c Debug`. Для сгенерированного проекта добавьте аргумент `--source https://api.nuget.org/v3/index.json`. Обработчик построчно читает стандартный поток вывода и поток ошибок. Через `Debug.LogWarning` он записывает строки с `: warning `, через `Debug.LogError` записывает строки с `: error `, а остальные строки выводит через `Debug.Log`, если включён подробный журнал сборки. Если в выводе есть строка с ошибкой или процесс завершается с ненулевым кодом, сборка прерывается с исключением `WasmCompilationException`.
7. Импортируйте полученный файл `Assets/WasmModule.wasm`. Если файл отсутствует или его не удаётся импортировать, обработчик прерывает сборку с исключением `FileNotFoundException`. Добавьте на корневой объект компонент `WasmVMAnchor`, если его там ещё нет, и заполните `moduleAsset`, `behaviourInfos`, объединённый набор всех `definedGameEvents` и `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, текущее значение `1`).

Если список файлов скриптов пуст, обработчик завершает работу до компиляции, а готовый контент не содержит модуля.

## Каталог проекта [#project-directory]

Когда внешний проект не указан, CCK помещает сгенерированный проект в `Library/CCKWasmBuilds/{localEditorIdentifier}/` внутри проекта Unity. Файл проекта и `UnityEventRegister.cs` перезаписываются только при изменении их содержимого, поэтому повторная сборка без изменений остаётся инкрементальной.

## Модули предметов и аватаров [#prop-and-avatar-modules]

Сборка разных типов контента различается только символом условной компиляции `CVR_SCRIPTING_CONTEXT_*`. При загрузке игра подключает модули миров к компоновщику для миров, а для модулей предметов и аватаров использует компоновщик для предметов. Если модуль предмета или аватара обращается к API, доступному только в мирах, он всё равно собирается и загружается, однако такие вызовы не выполняют никаких действий. Это поведение объясняется в разделе [«Компоновщики для миров и предметов»](architecture.md#two-linkers-world-and-prop) на странице об архитектуре.

## Путь к внешнему проекту [#external-project-path]

Если указан `CCKWasmProjectDescriptor.externalProjectPath`, CCK запускает `dotnet publish` для внешнего проекта, полностью пропуская генерацию файла проекта. Используйте этот вариант, если нужны пакеты NuGet (добавьте строки `<PackageReference>` вручную), собственная структура каталогов или возможность работать с проектом модуля WASM в инструментах вне Unity. Для внешнего проекта CCK не передаёт аргумент `--source`, поэтому при восстановлении пакетов используются источники из конфигурации NuGet. Сгенерированный проект всегда восстанавливает пакеты с nuget.org.

Перед запуском `dotnet` CCK удаляет из унаследованного от редактора окружения переменную `MSBuildSDKsPath`, если она задана. Это позволяет сборке использовать нужный SDK, даже если на компьютере настроен другой путь.

## Конфигурации Debug и Release [#debug-vs-release]

| Конфигурация | Когда используется | Команда | Результат |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, вне Play Mode | `dotnet publish -c Release` | Меньший и более быстрый `.wasm` без отладочной информации. |
| Debug | `enableDebugging == true` или Play Mode | `dotnet publish -c Debug` | Более крупный `.wasm` с секциями DWARF. Вызов Wasmtime `WithDebugInfo(true)` в конфигурации `WasmManager` позволяет получать полезные трассировки стека. |

Если включена настройка `CCKEditorPrefs.WasmVerboseBuild`, CCK добавляет к команде публикации аргумент `-bl` для записи двоичного журнала и передаёт каждую строку вывода в `Debug.Log`.

## Рефлексия [#reflection]

По умолчанию в файле проекта задано свойство `<IlcDisableReflection>true</IlcDisableReflection>`, по которому ILC удаляет таблицы метаданных для рефлексии. Модуль занимает меньше места, однако код, использующий рефлексию для работы с типами, в таком модуле не работает. При включении `CCKWasmProjectDescriptor.enableReflection` CCK убирает это свойство и публикует модуль с полной поддержкой рефлексии, из-за чего файл становится гораздо больше.

## Перенастройка событий Unity [#unity-event-rewiring]

В ходе `BuildScripts` обработчик также просматривает все свойства `SerializedProperty` типа `PersistentCall`, в которых Unity хранит сериализованные данные обработчиков событий. Если вызов направлен на экземпляр `WasmBehaviour`, обработчик перенаправляет его на заменяющий компонент `WasmRuntimeBehaviour` и передаёт имя метода в виде строки. Порядок замены описан на странице [«Перенастройка событий Unity»](unity-events-rewiring.md).

## Результаты сборки [#output]

| Результат | Описание |
|--------|-------------|
| `Assets/WasmModule.wasm` | Двоичный файл модуля. Он создаётся заново при каждой сборке, поэтому не добавляйте его в коммиты и не правьте вручную. |
| `WasmVMAnchor` на корневом GameObject | Хранит ссылку на модуль для загрузки во время выполнения и метаданные компонентов поведения. |
| `{projectDirectory}/UnityEventRegister.cs` | Перезаписывается при изменении содержимого. Регистрирует постоянные обработчики событий UnityEvent. |
| `{projectDirectory}/WasmModule.csproj` | Перезаписывается при изменении содержимого. |

## Устранение неполадок [#common-issues]

Если индикатор сборки долго показывает 50 %, обычно CCK ещё устанавливает .NET SDK или WASI SDK в первый раз. Проверьте подпись у индикатора. Сообщение «Installing .NET SDK» означает, что загрузка ещё продолжается.

Ошибка `error CS0103` в классах `WasmModule` возникает из-за различий между компиляцией в редакторе Unity и сборкой проекта с `Microsoft.NET.Sdk`. При сборке проекта типы вроде `UnityEngine.Object` берутся из сборок-заглушек, подключённых через `WasmModule.props`. Поэтому скрипт, использующий пространства имён, которых нет в заглушках, может успешно компилироваться в Unity, но выдавать ошибку при сборке модуля.

Некоторые привязки по-прежнему выбрасывают исключение `NotImplementedException`, в том числе `Player.SetOriginPosition`. Список приведён на странице [«Функции хоста CVR»](api/cvr-bindings.md). Если вызов успешно компилируется, но в скрипте предмета или аватара не срабатывает, этот API доступен только в мирах. Доступность можно проверить в [каталоге привязок](api/bindings-surface.mdx).

## См. также [#related]

[«Создание скрипта WASM»](authoring.md) посвящено написанию скриптов. На странице о [жизненном цикле модуля](runtime-lifecycle.md) разбирается его работа после сборки, а на странице [«Ограничения»](limits.md) описано, как среда выполнения обрабатывает слишком долгие вызовы.
