---
title: Proceso de compilación
description: Cómo compila el CCK los scripts de C# en un módulo .wasm con NativeAOT de la versión preliminar de .NET 10, WASI SDK 25 y el módulo WASM 0.0.86 del CCK.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Cada vez que se compila un avatar, un prop o un mundo con el CCK, `WasmBuildProcessor` reúne todos los componentes `WasmBehaviour` y los scripts de `CCKWasmProjectDescriptor.includedScripts`, genera un `WasmModule.csproj` y ejecuta `dotnet publish` con ese archivo de proyecto. El módulo resultante, `Assets/WasmModule.wasm`, se guarda en el `WasmVMAnchor` de la raíz. La primera vez que hacen falta las herramientas de compilación (la versión preliminar del SDK de .NET 10, WASI SDK 25 y el módulo WASM 0.0.86 del CCK), se descargan en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta local de datos de aplicaciones.

## Versiones fijadas para las herramientas [#pinned-tool-versions]

`WasmBuildUtility` fija las versiones mediante constantes.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Herramienta | Función |
|------|------|
| .NET SDK 10.0.100-preview | Compilador NativeAOT (ILC) con WASI/WASM como destino. |
| WASI SDK 25.0 | Conjunto de herramientas de compilación formado por `clang` y `wasm-ld`. |
| Módulo WASM 0.0.86 del CCK (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` y los ensamblados adaptadores que sirven de referencia al compilar los scripts. |

## Ubicación de instalación de las herramientas [#tool-install-location]

Las herramientas se instalan en la subcarpeta `ChilloutVR/CVRBuildTools/` de `Environment.SpecialFolder.LocalApplicationData`, que en Windows corresponde a `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

Las funciones `EnsureDotnetInstalled`, `EnsureWasiInstalled` y `EnsureCCKWasmModuleInstalled` de `WasmBuildUtility` comprueban la versión instalada de cada herramienta y descargan la fijada si es distinta. Para obtener el SDK de .NET (x64) se usa uno de los scripts oficiales, `dotnet-install.ps1` o `dotnet-install.sh`. WASI SDK procede de las versiones publicadas en `github.com/WebAssembly/wasi-sdk`, y el módulo WASM del CCK se descarga como `release-0.0.86.zip` de `files.chilloutvr.net/wasm_module/`. Si el ajuste `UseDevWasmModule` está activado en el editor, se omite la descarga del módulo y el csproj importa `CCKWasmModule-dev`.

## Archivo csproj generado [#generated-csproj]

Si `externalProjectPath` está vacío, `WasmBuildUtility.GenerateCsproj` escribe el siguiente archivo de proyecto como parte del proceso habitual.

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

Al importar `WasmModule.props`, el proyecto recibe la mayor parte de su configuración, incluidos el framework y el RID de destino para WASI/WASM, los ensamblados adaptadores de los tipos de Unity y de la API disponible de CVR, las opciones de ILC y la ruta de salida `{WasmOutputPath}WasmModule.wasm`.

## Detección de scripts [#script-discovery]

El CCK ejecuta `WasmBuildProcessor.BuildScripts` en `OnPreProcess{Avatar|Spawnable|World}`. El procesador sigue esta secuencia.

1. El procesador recorre todos los componentes `WasmBehaviour` de la jerarquía actual. Para cada uno, incorpora la ruta del `MonoScript` de origen al conjunto de archivos que se van a compilar e inserta un `WasmRuntimeBehaviour` en la misma posición mediante `CCKCommonTools.AddComponentInPlace`, que copia `enabled` y los datos serializados de los campos. Una vez reasignadas las referencias y reconectados los eventos de Unity, destruye el componente original.
2. Al recorrer `CCKWasmProjectDescriptor.includedScripts`, el procesador incorpora la ruta del archivo de cada `MonoScript`, salvo si el tipo es abstracto o no deriva de `WasmBehaviour`.
3. El procesador examina por reflexión cada tipo del conjunto resultante. Para cada indicador de la enumeración `UnityEvents`, `ScanForUnityEvents` busca un método con el mismo nombre y, si lo encuentra, activa el bit correspondiente. `ScanForGameEvents` aplica el mismo criterio a `GameEvents`. El resultado queda en `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. El procesador ordena las clases por el valor de `WasmBuildUtility.GetHash`, que calcula el hash FNV-1a del nombre de cada clase, y las numera a partir de 0. El índice asignado a cada clase es su `behaviourId`.
5. El procesador genera `UnityEventRegister.cs` a partir de `UnityEventSerializationContext` y lo guarda junto al csproj. El archivo registra todas las escuchas persistentes de eventos detectadas en la escena.
6. El procesador ejecuta `dotnet publish -c Release`, salvo si está activada la depuración o si Unity está en Play Mode, en cuyo caso usa `-c Debug`. Si se trata del proyecto generado, añade `--source https://api.nuget.org/v3/index.json`. Lee línea por línea la salida estándar y la salida de error. Registra con `Debug.LogWarning` las líneas que contienen `: warning ` y con `Debug.LogError` las que contienen `: error `. Si está activado el registro detallado de compilación, las demás líneas se registran con `Debug.Log`. Si aparece una línea de error o el proceso devuelve un código distinto de cero, la compilación falla con una `WasmCompilationException`.
7. El procesador importa el archivo resultante, `Assets/WasmModule.wasm`. Si el archivo no existe o falla la importación, la compilación lanza una `FileNotFoundException`. Si el GameObject raíz aún no tiene un `WasmVMAnchor`, el procesador lo añade y, en cualquier caso, establece `moduleAsset`, `behaviourInfos`, la unión de todos los `definedGameEvents` y `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, actualmente `1`).

Si el procesador no ha recopilado ninguna ruta de script, se detiene antes de compilar y el contenido se distribuye sin módulo.

## Directorio del proyecto [#project-directory]

Cuando no se especifica un proyecto externo, el proyecto generado se guarda en `Library/CCKWasmBuilds/{localEditorIdentifier}/`, dentro del proyecto de Unity. Como el csproj y `UnityEventRegister.cs` solo se reescriben si cambia su contenido, las compilaciones siguen siendo incrementales cuando los archivos no cambian.

## Módulos de props y avatares [#prop-and-avatar-modules]

La compilación es igual para todos los tipos de contenido, salvo por el símbolo del preprocesador `CVR_SCRIPTING_CONTEXT_*`. La diferencia está en la carga, cuando los módulos de mundo se enlazan con el enlazador de mundos y los de props y avatares, con el enlazador de props. Aunque un módulo de prop o de avatar llame a una API exclusiva de mundos, el módulo se compila y se carga, pero la llamada no surte efecto. La [sección de Arquitectura sobre los dos enlazadores](architecture.md#two-linkers-world-and-prop) explica por qué.

## Ruta del proyecto externo [#external-project-path]

Cuando `CCKWasmProjectDescriptor.externalProjectPath` contiene una ruta, el CCK omite por completo la generación del csproj y ejecuta `dotnet publish` con el proyecto externo. Esta opción permite incorporar paquetes NuGet (para lo que hay que añadir las líneas de `<PackageReference>` al proyecto), definir otra estructura de carpetas o compartir el proyecto del módulo WASM con herramientas ajenas a Unity. Al publicar el proyecto externo, el CCK omite el argumento `--source`, de modo que NuGet restaura los paquetes desde los orígenes definidos en su configuración. Para el proyecto generado, la restauración siempre usa nuget.org.

Antes de iniciar `dotnet`, el CCK elimina cualquier variable `MSBuildSDKsPath` del entorno que el proceso hereda del editor para evitar que la compilación use una ruta al SDK configurada en otra parte del equipo.

## Configuraciones Debug y Release [#debug-vs-release]

| Configuración | Condición de uso | Comando | Resultado |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` y Unity fuera de Play Mode | `dotnet publish -c Release` | Módulo `.wasm` más pequeño y rápido, sin información de depuración. |
| Debug | `enableDebugging == true` o Unity en Play Mode | `dotnet publish -c Debug` | Módulo `.wasm` de mayor tamaño, con secciones DWARF. Con `WithDebugInfo(true)` de Wasmtime en la configuración de `WasmManager`, las trazas de pila se pueden interpretar. |

Al activar `CCKEditorPrefs.WasmVerboseBuild`, el CCK incorpora `-bl` al comando de publicación para generar un registro binario y escribe todas las líneas de salida mediante `Debug.Log`.

## Reflexión [#reflection]

El csproj incluye de forma predeterminada `<IlcDisableReflection>true</IlcDisableReflection>`, que indica a ILC que suprima las tablas de metadatos de reflexión. El módulo ocupa poco espacio, pero deja de funcionar cualquier parte del código que inspeccione tipos mediante reflexión. Si se activa `CCKWasmProjectDescriptor.enableReflection`, el CCK elimina esa propiedad para publicar un módulo con soporte completo de reflexión, a costa de un archivo mucho más grande.

## Reconexión de eventos de Unity [#unity-event-rewiring]

Durante `BuildScripts`, el procesador examina también todas las propiedades `SerializedProperty` de tipo `PersistentCall`, que contienen los datos serializados de los manejadores de eventos de Unity. Si alguna apunta a una instancia de `WasmBehaviour`, la modifica para que apunte al `WasmRuntimeBehaviour` que sustituye a esa instancia, con el nombre del método como cadena. El mecanismo se describe en [Reconexión de eventos de Unity](unity-events-rewiring.md).

## Archivos y datos generados [#output]

| Archivo o dato | Descripción |
|--------|-------------|
| `Assets/WasmModule.wasm` | Binario del módulo. Como se regenera en cada compilación, no se debe editar a mano ni incluir en commits. |
| `WasmVMAnchor` en el GameObject raíz | Hace referencia al módulo durante la ejecución y conserva los metadatos de los comportamientos. |
| `{projectDirectory}/UnityEventRegister.cs` | Registra las escuchas persistentes de UnityEvent y solo se reescribe si cambia su contenido. |
| `{projectDirectory}/WasmModule.csproj` | Solo se reescribe si cambia su contenido. |

## Solución de problemas [#common-issues]

Cuando el progreso de la compilación se queda en el 50 %, normalmente se debe a que el CCK está instalando el SDK de .NET o WASI SDK por primera vez. El texto «Installing .NET SDK» en la barra de progreso indica que la descarga sigue en curso.

El `error CS0103` en las clases de `WasmModule` se debe a que el csproj se compila con `Microsoft.NET.Sdk` en vez de usar el compilador de Unity, de modo que tipos como `UnityEngine.Object` proceden de los ensamblados adaptadores de `WasmModule.props`. Si los espacios de nombres del código difieren de los que expone el adaptador, la compilación del módulo falla aunque el código compile en el editor de Unity.

Algunos enlaces de la API aún lanzan una `NotImplementedException`. Es el caso de `Player.SetOriginPosition`, que figura en la lista de [funciones del anfitrión de CVR](api/cvr-bindings.md). Si una llamada compila pero no surte efecto en un prop o un avatar, es exclusiva de mundos, como se puede comprobar en los [enlaces de la API](api/bindings-surface.mdx).

## Páginas relacionadas [#related]

La guía de [creación de scripts](authoring.md) explica cómo escribirlos. El [ciclo de vida del entorno de ejecución](runtime-lifecycle.md) detalla qué hace el módulo una vez compilado, y la página de [límites](limits.md) describe qué ocurre cuando una llamada tarda demasiado.
