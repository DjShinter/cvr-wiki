---
title: "Scripts de Lua"
description: "ChilloutVR ejecuta scripts de Lua en avatares, objetos generables y mundos con un intérprete modificado de MoonSharp. Los scripts se añaden con el componente CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR ejecuta [Lua](https://lua.org/about.html) con una versión modificada del intérprete [MoonSharp](https://moonsharp.org). Usa el componente `CVRLuaClientBehaviour` para añadir un script a un avatar, un objeto generable o un mundo. Cada cliente que carga ese contenido ejecuta el script.

Los scripts solo se ejecutan para quienes eligen una de las ramas opcionales de Steam, public-scripting (que sigue la versión estable) o public-nightly. La rama predeterminada, public, no ejecuta scripts de Lua ni de WASM.

## Qué puede hacer un script

Un script recibe eventos de Unity (`Start`, `Update`, colisiones y otros) y eventos de CVR, como la llegada de jugadores, la carga de avatares y los cambios en la conexión a una instancia. También dispone de API globales (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), persistencia local con `Storage` y tipos expuestos de Unity y del CCK que puedes cargar con `require(...)`. El acceso a cada miembro de una clase envolvente depende del modelo de permisos de cuatro ejes que se describe en [Contexto y permisos](/lua/api/context-and-permissions/).

Los scripts solo se ejecutan en el cliente. Cada jugador ejecuta su propia copia y la versión actual del juego carece de un módulo de red para Lua.

El nombre se escribe *Lua*, la palabra portuguesa que significa «luna». La inicial va en mayúscula porque se escribe como nombre propio.

## Por dónde empezar

| Página | Qué encontrarás |
| --- | --- |
| [Primeros pasos con Lua](/lua/getting-started/) | Configura VSCode para un proyecto del CCK. |
| [Tu primer script](/lua/hello-world/) | Crea y sube un objeto generable que escriba «Hello, world!». |
| [Referencia de la API de Lua](/lua/api/) | Variables globales, eventos, enlaces de la API y permisos. |
| [Seguridad para creadores](/lua/security/) | Qué puedes proteger con un script que se ejecuta en el cliente y cuáles son sus límites. |
| [Escribir scripts con ayuda de la IA](/lua/ai-assisted-authoring/) | Haz que los scripts escritos por modelos de lenguaje usen las API que existen en el juego. |

## Ejemplos y recetas

En [Ejemplos](/lua/examples/) tienes scripts completos para tareas como lanzar rayos, guardar datos de forma persistente o generar mallas durante la ejecución. En [Recetas](/lua/recipes/) encontrarás fragmentos de código para tareas comunes. Consulta el [Historial de cambios](/lua/changelog/) para ver cómo cambia la API entre versiones del juego.
