---
title: Proceso de compilación
description: Cómo convierte el CCK tus scripts de C# en un módulo .wasm con NativeAOT de la versión preliminar de .NET 10, WASI SDK 25 y el módulo WASM 0.0.86 del CCK.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

Cada vez que compilas un avatar, un objeto generable o un mundo con el CCK, `WasmBuildProcessor` reúne todos los `WasmBehaviour` y los scripts de `CCKWasmProjectDescriptor.includedScripts`, genera un `WasmModule.csproj` y ejecuta `dotnet publish` con ese proyecto. El archivo resultante, `Assets/WasmModule.wasm`, se guarda en el `WasmVMAnchor` de la raíz. La primera vez que hacen falta las herramientas de compilación (SDK preliminar de .NET 10, WASI SDK 25 y módulo WASM 0.0.86 del CCK), se descargan en `ChilloutVR/CVRBuildTools/`, dentro de la carpeta local de datos de aplicaciones.

## Versiones fijas de las herramientas

Las versiones se definen como constantes en `WasmBuildUtility`.

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| Herramienta | Función |
|------|------|
| .NET SDK 10.0.100-preview | Compilador NativeAOT (ILC) para WASI/WASM. |
| WASI SDK 25.0 | Herramientas de compilación `clang` y `wasm-ld`. |
| Módulo WASM 0.0.86 del CCK (CCK 4.0.3-Preview.2-WASM) | `WasmModule.props` y los ensamblados adaptadores que usas al compilar tus scripts. |

## Ubicación de las herramientas

Las herramientas se instalan en `ChilloutVR/CVRBuildTools/` dentro de `Environment.SpecialFolder.LocalApplicationData`, que en Windows corresponde a `%LOCALAPPDATA%`.

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`EnsureDotnetInstalled`, `EnsureWasiInstalled` y `EnsureCCKWasmModuleInstalled`, de `WasmBuildUtility`, comprueban la versión instalada de cada herramienta y descargan la versión fijada si difiere. El SDK de .NET se instala con el script oficial `dotnet-install.ps1` o `dotnet-install.sh` (x64), el WASI SDK se obtiene de las versiones publicadas en `github.com/WebAssembly/wasi-sdk` y el módulo WASM del CCK se descarga como `release-0.0.86.zip` desde `files.chilloutvr.net/wasm_module/`. Si activas `UseDevWasmModule` en los ajustes del editor, el CCK omite la descarga del módulo y el csproj importa `CCKWasmModule-dev`.

## Archivo csproj generado

En el proceso habitual, con `externalProjectPath` vacío, `WasmBuildUtility.GenerateCsproj` escribe este archivo de proyecto.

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

La mayor parte de la configuración viene de la importación de `WasmModule.props`. Ahí se definen el framework y el RID de destino para WASI/WASM, los ensamblados adaptadores para los tipos de Unity y la API disponible de CVR, las opciones de ILC y la ruta de salida `{WasmOutputPath}WasmModule.wasm`.

## Detección de scripts

`WasmBuildProcessor.BuildScripts` se ejecuta en `OnPreProcess{Avatar|Spawnable|World}` y sigue estos pasos.

1. Recorre todos los componentes `WasmBehaviour` de la jerarquía actual. Añade la ruta de su `MonoScript` de origen al conjunto de archivos que se van a compilar, coloca un `WasmRuntimeBehaviour` en la misma posición con `CCKCommonTools.AddComponentInPlace` (copia `enabled` y los datos serializados de los campos) y destruye el original cuando termina de reasignar las referencias y los UnityEvents.
2. Recorre `CCKWasmProjectDescriptor.includedScripts` y añade la ruta de cada `MonoScript`. Omite los tipos abstractos y los que no heredan de `WasmBehaviour`.
3. Examina cada tipo resultante mediante reflexión. Para cada indicador de la enumeración `UnityEvents`, `ScanForUnityEvents` busca un método con el mismo nombre y activa el bit correspondiente si lo encuentra. `ScanForGameEvents` hace lo mismo con `GameEvents`. El resultado se guarda en `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }`.
4. Ordena las clases por el valor de `WasmBuildUtility.GetHash` (hash FNV-1a del nombre de la clase) y las numera desde 0. Ese índice es el `behaviourId`.
5. Genera `UnityEventRegister.cs` a partir de `UnityEventSerializationContext` y lo guarda junto al csproj. El archivo registra todas las escuchas persistentes de eventos que se encontraron en la escena.
6. Ejecuta `dotnet publish -c Release` o usa `-c Debug` si está activada la depuración o estás en Play Mode. Para el proyecto generado añade `--source https://api.nuget.org/v3/index.json`. Lee la salida estándar y la salida de error línea por línea y las registra con `Debug.LogWarning` si contienen `: warning `, con `Debug.LogError` si contienen `: error ` o con `Debug.Log` si está activado el registro detallado de compilación. Una línea de error o un código de salida distinto de cero interrumpe la compilación con `WasmCompilationException`.
7. Importa el archivo resultante, `Assets/WasmModule.wasm`. Si el archivo falta o falla la importación, la compilación lanza la excepción `FileNotFoundException`. Añade un `WasmVMAnchor` a la raíz si todavía no tiene uno y asigna `moduleAsset`, `behaviourInfos`, la unión de todos los `definedGameEvents` y `bindingVersion` (`WasmBuildProcessor.CurrentBindingInterfaceVersion`, actualmente `1`).

Si no encuentra rutas de scripts, el procesador se detiene antes de compilar y el contenido se publica sin módulo.

## Carpeta del proyecto

Si no usas un proyecto externo, el proyecto generado se guarda en `Library/CCKWasmBuilds/{localEditorIdentifier}/` dentro de tu proyecto de Unity. El csproj y `UnityEventRegister.cs` solo se vuelven a escribir cuando cambia su contenido, lo que permite compilar de forma incremental si no hay cambios.

## Módulos de objetos generables y avatares

Salvo por el símbolo del preprocesador `CVR_SCRIPTING_CONTEXT_*`, la compilación es igual para todos los tipos de contenido. La diferencia aparece al cargar el módulo. Los mundos usan el enlazador de mundos y los objetos generables y avatares usan el enlazador de objetos generables. Si un módulo de un objeto generable o un avatar llama a una API exclusiva de mundos, el módulo se compila y se carga, pero esas llamadas no hacen nada. La [sección sobre los dos enlazadores en Arquitectura](architecture.md#two-linkers-world-and-prop) explica el motivo.

## Ruta del proyecto externo

Si indicas una ruta en `CCKWasmProjectDescriptor.externalProjectPath`, el proceso omite la generación del csproj y ejecuta `dotnet publish` con tu propio proyecto. Usa esta opción si quieres incorporar paquetes NuGet (añade tú las líneas de `<PackageReference>`), organizar las carpetas a tu manera o usar el proyecto del módulo WASM con herramientas externas a Unity. El CCK publica tu proyecto sin el argumento `--source`, así que NuGet restaura los paquetes desde los orígenes de tu configuración. El proyecto generado siempre los restaura desde nuget.org.

Antes de iniciar `dotnet`, el CCK elimina la variable `MSBuildSDKsPath` del entorno que el proceso hereda del editor. Así, una ruta al SDK configurada en otra parte de tu equipo no desvía la compilación.

## Configuraciones Debug y Release

| Configuración | Cuándo se usa | Comando | Resultado |
|---------------|------|---------|--------|
| Release | `enableDebugging == false`, fuera de Play Mode | `dotnet publish -c Release` | Archivo `.wasm` más pequeño y rápido, sin información de depuración. |
| Debug | `enableDebugging == true` o Play Mode | `dotnet publish -c Debug` | Archivo `.wasm` más grande, con secciones DWARF. La opción `WithDebugInfo(true)` de Wasmtime, en la configuración de `WasmManager`, permite interpretar las trazas de pila. |

`CCKEditorPrefs.WasmVerboseBuild` añade `-bl` (registro binario) al comando de publicación y registra cada línea de salida con `Debug.Log`.

## Reflexión

Por defecto, el csproj establece `<IlcDisableReflection>true</IlcDisableReflection>`, que indica a ILC que elimine las tablas de metadatos de reflexión. Esto reduce el tamaño del módulo, pero cualquier parte del código que inspeccione tipos mediante reflexión deja de funcionar. Si activas `CCKWasmProjectDescriptor.enableReflection`, el CCK quita esa propiedad y publica un módulo con soporte completo de reflexión. El archivo resultante es mucho más grande.

## Reconexión de eventos de Unity

Durante `BuildScripts`, el procesador también examina todas las `SerializedProperty` de tipo `PersistentCall`, que contienen los datos serializados de los manejadores de eventos de Unity. Si alguna apunta a una instancia de `WasmBehaviour`, el procesador la modifica para que apunte al `WasmRuntimeBehaviour` que la reemplaza y guarda el nombre del método como cadena. Consulta [Reconexión de eventos de Unity](unity-events-rewiring.md) para más detalles.

## Archivos y datos generados

| Salida | Descripción |
|--------|-------------|
| `Assets/WasmModule.wasm` | Binario del módulo. Se vuelve a generar con cada compilación. Evita editarlo a mano o incluirlo en commits. |
| `WasmVMAnchor` en el GameObject raíz | Apunta al módulo durante la ejecución y guarda los metadatos de los comportamientos. |
| `{projectDirectory}/UnityEventRegister.cs` | Registra las escuchas persistentes de UnityEvent. Se vuelve a escribir cuando cambia su contenido. |
| `{projectDirectory}/WasmModule.csproj` | Se vuelve a escribir cuando cambia su contenido. |

## Problemas frecuentes

Si la compilación se queda en el 50 %, normalmente es porque se está instalando por primera vez el SDK de .NET o el WASI SDK. Fíjate en la etiqueta de la barra de progreso. Si dice «Installing .NET SDK», la descarga sigue en curso.

El mensaje `error CS0103` en las clases de `WasmModule` se debe a que el csproj compila con `Microsoft.NET.Sdk` en lugar del compilador de Unity, y a que tipos como `UnityEngine.Object` proceden de los ensamblados adaptadores de `WasmModule.props`. Si los espacios de nombres del código no coinciden con los que expone el adaptador, la compilación falla aquí aunque funcione en el editor de Unity.

Algunos enlaces de la API todavía lanzan la excepción `NotImplementedException`, por ejemplo `Player.SetOriginPosition`. Puedes consultarlos en [Funciones del anfitrión de CVR](api/cvr-bindings.md). Si una llamada compila pero no hace nada en un objeto generable o avatar, es exclusiva de mundos. Puedes confirmarlo en [Enlaces de la API](api/bindings-surface.mdx).

## Páginas relacionadas

[Creación de scripts](authoring.md) explica cómo escribirlos, [Ciclo de vida del entorno de ejecución](runtime-lifecycle.md) describe qué hace el módulo después de compilarse y [Límites](limits.md) explica qué pasa cuando una llamada tarda demasiado.
