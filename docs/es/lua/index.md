---
title: "Scripts de Lua"
description: "ChilloutVR ejecuta scripts de Lua en avatares, props y mundos mediante una versión modificada del intérprete MoonSharp. Los scripts se añaden con el componente CVR Lua Client Behaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR ejecuta [Lua](https://lua.org/about.html) mediante una versión modificada del intérprete [MoonSharp](https://moonsharp.org). El componente `CVRLuaClientBehaviour` permite añadir scripts a avatares, props y mundos. Cada cliente ejecuta los scripts del contenido que carga.

Los scripts solo se ejecutan para quienes seleccionan en Steam una de las dos ramas opcionales, public-scripting (que sigue la versión estable) o public-nightly. La rama pública predeterminada funciona sin ejecutar scripts de Lua ni de WASM.

## Funciones y acceso de los scripts [#what-a-script-can-do]

Un script recibe eventos del estilo de Unity (`Start`, `Update`, colisiones y otros), además de eventos de CVR como la entrada de jugadores, la carga de avatares y los cambios en la conexión a una instancia. Dispone de API globales (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), puede guardar datos de forma local y persistente con `Storage` y cargar con `require(...)` los tipos expuestos de Unity y del CCK. El modelo de permisos de cuatro ejes que se describe en [Contexto y permisos](/lua/api/context-and-permissions/) determina si el script puede acceder a cada miembro de esos tipos.

La ejecución tiene lugar únicamente en el cliente, con una copia independiente del script para cada jugador. La versión actual del juego carece de un módulo de red para Lua.

El nombre *Lua* se escribe con mayúscula inicial porque corresponde a una palabra completa en portugués, la que significa «luna».

## Primeros pasos y documentación [#start-here]

| Página | Contenido |
| --- | --- |
| [Primeros pasos con Lua](/lua/getting-started/) | Configuración de VSCode para un proyecto del CCK. |
| [Primer script de Lua](/lua/hello-world/) | Creación y subida de un prop que escribe «Hello, world!». |
| [Referencia de la API de Lua](/lua/api/) | Variables globales, eventos, enlaces de la API y permisos de acceso. |
| [Seguridad para creadores](/lua/security/) | Alcance y límites de la protección que ofrece un script ejecutado en el cliente. |
| [Creación de scripts con ayuda de IA](/lua/ai-assisted-authoring/) | Uso de las API disponibles en el juego al generar scripts con modelos de lenguaje. |

## Ejemplos y recetas [#examples-and-recipes]

La sección de [ejemplos](/lua/examples/) reúne scripts completos para tareas como lanzar rayos, guardar datos de forma persistente o generar mallas durante la ejecución. Las [recetas](/lua/recipes/) ofrecen fragmentos de código para tareas habituales, y el [historial de cambios](/lua/changelog/) recoge los cambios de la API entre versiones del juego.
