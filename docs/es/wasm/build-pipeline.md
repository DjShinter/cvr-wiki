---
title: Proceso de compilación
description: "Build & Test y Build & Upload en WASM: instalaciones de la primera compilación, lectura de errores y builds Debug y Release."
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

El CCK compila los scripts cada vez que se compila un mundo, un prop o un avatar, tanto al pulsar Build & Test como al pulsar Build & Upload en su panel de control. Esta página explica cómo se procesan los scripts, qué se instala en la primera compilación, cómo interpretar los errores y qué ajustes ofrece el componente CCK Wasm Project Descriptor.

## Fases de la compilación [#what-happens-when-you-build]

El CCK trabaja sobre una copia del contenido, por lo que los scripts y los ajustes de la escena original se conservan.

1. El CCK recopila todos los componentes de script del contenido, tanto en objetos activos como inactivos, además de los scripts que figuran en Included Scripts en el descriptor del proyecto.
2. Guarda los valores del Inspector de cada script (véase [Serialización](serialization.md)) y reconecta las llamadas de UnityEvent dirigidas a los scripts (véase [Llamadas a scripts desde eventos de Unity](unity-events-rewiring.md)).
3. Instala las herramientas de compilación si faltan o están desactualizadas.
4. Compila todos los archivos de script recopilados en un único módulo. La barra de progreso muestra «Compiling Wasm» y «Compiling Scripts».
5. Importa el resultado como `Assets/WasmModule.wasm` («Importing Compiled Wasm Module») y lo empaqueta con el contenido.

Si el contenido no lleva scripts, se omite la compilación de WASM. Una vez completada la compilación, Build & Test inicia ChilloutVR con el contenido de forma local, mientras que Build & Upload continúa con la subida.

## Primera compilación [#the-first-build]

En la primera compilación en un equipo se descargan tres herramientas en la carpeta CVRBuildTools. Las compilaciones posteriores las reutilizan:

| Carpeta | Contenido | Origen de la descarga |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, el compilador | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, las herramientas de compilación de WebAssembly | `github.com` |
| `CCKWasmModule` | Módulo WASM 0.0.86 del CCK, con las API de Unity y CVR que se usan para compilar los scripts | `files.chilloutvr.net` |

La carpeta está en `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` en Windows y en `~/.local/share/ChilloutVR/CVRBuildTools` en Linux. Durante la descarga, la barra de progreso muestra «Installing .NET SDK», «Installing WASI SDK» y «Installing CCK Wasm Module». En la primera compilación también se descargan los paquetes del compilador: el compilador de WebAssembly del origen `dotnet-experimental` de Microsoft en `pkgs.dev.azure.com` y el resto de `nuget.org`. Por eso, la primera compilación tarda unos minutos y requiere una conexión a Internet con acceso a ambos sitios. Cuando una actualización del CCK fija versiones más recientes, la siguiente compilación vuelve a descargarlas. El CCK solo instala las herramientas en editores de Windows y Linux.

Si falla una instalación, la ventana Console muestra `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` o `Failed to install latest CCK Wasm Module` junto con el motivo. Para volver a intentarlo, hay que comprobar que el editor tiene acceso a los servidores indicados, eliminar la carpeta de la herramienta afectada dentro de CVRBuildTools y compilar de nuevo. Si la primera compilación falla durante la restauración de paquetes, también hay que comprobar el acceso del editor a `pkgs.dev.azure.com` y `nuget.org`.

## Errores de compilación en la consola [#where-build-errors-appear]

Los errores del compilador aparecen en rojo en la ventana Console de Unity, con una línea por cada problema y el siguiente formato:

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

La parte anterior a `: error` indica el archivo, la línea y la columna. A continuación aparecen el identificador del error y su mensaje. La compilación se detiene con `WasmCompilationException`, que repite la salida del compilador, y se abre un cuadro de diálogo titulado «Script Compilation Failed» con el único mensaje «Check logs for more info». Por eso es importante desplazarse hacia arriba hasta las líneas rojas. Las advertencias en amarillo no detienen la compilación.

Unity también compila los scripts, pero utiliza la API completa de Unity. La compilación de WASM utiliza el módulo WASM del CCK, que ofrece una API más reducida, por lo que incluso el código que Unity acepta puede fallar aquí, normalmente con `CS0103` o `CS0246` por un tipo o miembro que no existe en el entorno aislado. Algunos errores apuntan a archivos que se generan durante la compilación, como `Door.WasmBehaviour.g.cs`. Esos errores se deben a las declaraciones del script, por ejemplo, a un campo `public readonly` (`CS0192`) o a un método de eventos declarado como `private` en una clase base (`CS0122`). [Errores de compilación y depuración](errors-and-debugging.md) explica los identificadores más comunes, y el [Validador de scripts](validator.mdx) informa de los mismos errores sin necesidad de compilar en Unity.

Si la compilación de WASM tiene éxito pero el módulo no se puede importar, el proceso se detiene con `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Configuraciones Debug y Release [#debug-and-release-builds]

| Configuración | Condición de uso | Resultado |
| --- | --- | --- |
| Release | Build & Test y Build & Upload, salvo si Enable Debugging está activado | Un módulo más pequeño y rápido. Los mensajes de excepción no incluyen trazas de pila. |
| Debug | Enable Debugging en el descriptor del proyecto y, siempre, en el modo de prueba del CCK dentro del editor | Un módulo más grande y lento. Cuando un script registra una excepción, se indican todos los métodos por los que pasó, con el archivo y el número de línea, y se muestra la instrucción que se estaba ejecutando en cada uno. |

Una compilación en Debug cambia un aspecto observable del comportamiento: cada excepción que se lanza dentro de un bloque `try` llega a las cláusulas `catch` envuelta en otra excepción, con la original en `InnerException`. Por tanto, una cláusula de un tipo concreto como `catch (FormatException)` nunca coincide en Debug, y el valor de `Message` de la excepción envolvente difiere del mensaje original. Se puede capturar `Exception` y consultar `e.GetBaseException()`, que devuelve la misma excepción en ambas configuraciones (véase [Ejecución de scripts](architecture.md#when-your-script-throws)).

Conviene activar Enable Debugging para investigar una excepción y volver a desactivarlo antes de subir el contenido.

## Reflexión [#reflection]

Para reducir el tamaño del módulo, se eliminan los metadatos de reflexión durante la compilación, por lo que las llamadas a `Type.GetType`, `GetMethod`, `Activator.CreateInstance` y otras similares no funcionan. La opción Enable Reflection del descriptor del proyecto conserva los metadatos, a costa de un módulo mucho más grande.

## Descriptor del proyecto [#project-descriptor]

El componente CCK Wasm Project Descriptor es opcional. Cuando se necesita alguno de sus ajustes, se añade a la raíz del contenido, en el objeto con el componente CVR World, CVR Spawnable o CVR Avatar, mediante Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor. Permanece en el editor y no se sube con el contenido.

| Campo | Función |
| --- | --- |
| Enable Debugging | Compila el módulo en Debug (véase el apartado anterior). |
| Enable Reflection | Conserva los metadatos de reflexión en el módulo. |
| Included Scripts | Archivos de script que se incorporan al módulo aunque no estén asociados a ningún objeto del contenido. Cada entrada tiene una casilla para desactivarla. |
| Project Defines | Símbolos adicionales del preprocesador para `#if`, cada uno con su casilla. |
| External Project Path | Carpeta con un proyecto de C# propio que se compila en lugar del generado por el CCK (véase el apartado siguiente). |

Included Scripts sirve para incluir clases auxiliares que no son componentes. En la versión actual del juego, añadir componentes de clases de script propias durante la ejecución con `AddComponent<T>()` lanza una excepción, por lo que esos scripts se deben añadir a los objetos en Unity. Para incorporar scripts rápidamente, se seleccionan en la ventana Project, se usa Assets > ChilloutVR > Add To Wasm Project Descriptor y se elige el contenido. El CCK añade el descriptor si no existe.

El CCK elimina de los símbolos de Project Defines todos los caracteres que no sean letras, dígitos o guiones bajos. Cada símbolo debe empezar por una letra o un guion bajo: cuando el CCK actual tiene que eliminar caracteres al principio, también elimina la misma cantidad de caracteres al final. Los símbolos de tipo de contenido que el proceso de compilación añade automáticamente se recogen en [Símbolos del preprocesador](authoring.md#compile-defines).

## Ruta del proyecto externo [#external-project-path]

External Project Path permite usar paquetes NuGet o una estructura de proyecto propia. En ese caso, el CCK ejecuta `dotnet publish` en la carpeta indicada sin generar un proyecto. El CCK no añade a ese proyecto los scripts de la escena. Para restaurar los paquetes, se usan los ajustes de NuGet del propio proyecto y los dos orígenes que añade `WasmModule.props`: `nuget.org` y el origen `dotnet-experimental` de `pkgs.dev.azure.com`. Antes de cada compilación, el CCK escribe `UnityEventRegister.cs` en esa carpeta y, al terminar, espera encontrar el módulo en `Assets/WasmModule.wasm` dentro del proyecto de Unity.

Por tanto, el proyecto externo debe importar `WasmModule.props` del módulo WASM del CCK, conservar el nombre de ensamblado `WasmModule`, asignar a `WasmOutputPath` la carpeta `Assets` del proyecto de Unity, definir el símbolo del tipo de contenido correspondiente y compilar `UnityEventRegister.cs` junto con las clases de script exactas que utiliza el contenido. El proceso de compilación numera las clases de script por nombre, de modo que una clase `WasmBehaviour` adicional que no se use en el contenido hace que el juego cree los scripts equivocados.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

El botón Generate Project solicita una carpeta y escribe en ella un archivo inicial `WasmModule.csproj` con la ruta de salida y la importación ya configuradas, la reflexión activada y sin símbolo de tipo de contenido ni lista de scripts. Un proyecto sin lista de scripts compila todos los archivos `.cs` de su carpeta, incluido `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

La pestaña Settings del panel de control del CCK tiene la opción Verbose Wasm Build. Al activarla, todas las líneas de salida del compilador aparecen en la ventana Console y el compilador escribe un registro binario de compilación (`msbuild.binlog`) en la carpeta del proyecto. El proyecto generado se guarda en `Library/CCKWasmBuilds/` dentro del proyecto de Unity, en una carpeta cuyo nombre es el identificador que el CCK asigna a cada contenido.

## Archivos generados [#build-output]

| Archivo | Observaciones |
| --- | --- |
| `Assets/WasmModule.wasm` | Módulo del último contenido compilado. Cada compilación lo sobrescribe, por lo que no se debe editar ni guardar en el control de versiones. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Proyecto generado. Solo se reescribe si cambia su contenido. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Se genera a partir de los campos UnityEvent de los scripts. Solo se reescribe si cambia. |

## Temas relacionados [#related]

[Creación de scripts de WASM](authoring.md) explica cómo escribir los scripts, [Errores de compilación y depuración](errors-and-debugging.md) recoge todos los identificadores de error y explica el registro del juego, y [Solución de problemas](troubleshooting.md) aborda los problemas habituales de la primera compilación.
