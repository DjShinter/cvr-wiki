---
title: "Scripts de Lua"
description: "ChilloutVR ejecuta Lua en avatares, props y mundos mediante un intérprete MoonSharp modificado y el componente CVR Lua Client Behaviour."
tags: [lua, overview]
sourceHash: "3cf935876c5e"
---

ChilloutVR ejecuta scripts de [Lua](https://lua.org/about.html) mediante una versión modificada del intérprete [MoonSharp](https://www.moonsharp.org/). Se escribe un archivo `.lua`, se añade a un avatar, prop o mundo mediante el componente `CVR Lua ClientBehaviour` y se sube el contenido con el CCK. Lua sirve para crear comportamientos sencillos que reaccionan a los jugadores y a los eventos, como una puerta que se abre para su propietario, un prop que sigue al jugador o un mundo que conserva un ajuste.

## Ejecución de los scripts [#where-scripts-run]

Los scripts solo se ejecutan para los jugadores que seleccionan una de las ramas opcionales de Steam, public-scripting, que sigue la versión estable, o public-nightly. La rama public predeterminada elimina los componentes de Lua de todo el contenido, por lo que conviene comprobar que el contenido sigue funcionando sin el script.

Cada jugador ejecuta una copia independiente del script en su equipo. La versión actual del juego no dispone de funciones de red para Lua, así que las copias de distintos equipos no pueden comunicarse entre sí. Los jugadores que ejecutan el script dependen del tipo de contenido.

| Contenido | Quién ejecuta el script |
| --- | --- |
| Avatar | De forma predeterminada, solo quien lleva el avatar. Al desmarcar «Run only for Avatar's Wearer» en el componente, se ejecuta en todos los clientes que cargan el avatar. |
| Prop | De forma predeterminada, solo quien generó el prop. Al desmarcar «Run only for Prop's Spawner», se ejecuta en todos los clientes que cargan el prop. |
| Mundo | Todos los jugadores del mundo. |

Los jugadores también pueden bloquear los scripts de avatares y props mediante el filtro Scripts de los ajustes del filtro de contenido. De forma predeterminada, solo permite ejecutar scripts de avatares que llevan los amigos o de props que estos generan, e incluye también el contenido propio. Este filtro no permite bloquear los scripts de mundo. La página [Contexto y permisos](/lua/api/context-and-permissions/) explica los detalles.

## Funciones y acceso de los scripts [#what-a-script-can-do]

Un script define funciones que el juego llama al producirse eventos de Unity, como `Start`, `Update` y las colisiones, o eventos del juego, como la entrada de un jugador, la carga de un avatar o un cambio en la conexión a la instancia. Dentro de estas funciones, el script dispone de las API globales del juego (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), de persistencia local mediante `Storage` y de tipos de Unity y del CCK que se cargan con `require(...)`.

Un script puede leer casi cualquier elemento de la escena. Solo puede modificar propiedades de objetos que pertenecen a su propio contenido, y la mayoría de los métodos que realizan cambios tienen la misma limitación. Sin embargo, algunos también funcionan en otros contenidos, como `AudioSource.Play`, `Rigidbody.AddForce`, la modificación de materiales mediante `renderer.material` y las llamadas a otros scripts. Algunas llamadas solo funcionan para el propietario del contenido o en un tipo de contenido determinado. Una llamada que no está permitida provoca un error que detiene el script. Los jugadores no reciben ningún aviso, pero el error aparece en el registro del juego o en la consola de Lua del menú principal.

Los scripts no pueden capturar errores porque `pcall` y `xpcall` no están disponibles, por lo que conviene comprobar los valores (por ejemplo, con `IsValid`) antes de utilizarlos. Un script que se detiene permanece así hasta que se vuelve a cargar el contenido. El intérprete se ajusta a Lua 5.2, por lo que se usa la biblioteca `bit32` en lugar de los operadores bit a bit de Lua 5.3. La página [Variables globales](/lua/api/globals#standard-library) recoge la biblioteca estándar disponible.

El nombre se escribe *Lua*, palabra portuguesa que significa «luna». No es una sigla.

## Primeros pasos [#start-here]

| Página | Contenido |
| --- | --- |
| [Primeros pasos con Lua](/lua/getting-started/) | Configuración de VSCode para un proyecto del CCK. |
| [Primer script de Lua](/lua/hello-world/) | Creación, subida y prueba de un prop que escribe «Hello, world!». |
| [Referencia de la API de Lua](/lua/api/) | Variables globales, eventos, API del juego, enlaces de la API y permisos. |
| [Seguridad para creadores](/lua/security/) | Alcance y límites de la protección que ofrece un script ejecutado en el cliente. |
| [Creación de scripts con ayuda de IA](/lua/ai-assisted-authoring/) | Uso exclusivo de las API disponibles al generar scripts con modelos de lenguaje. |

## Ejemplos y recetas [#examples-and-recipes]

Los [ejemplos](/lua/examples/) contienen scripts completos y su configuración, desde lanzamientos de rayos y persistencia de datos hasta generación de mallas durante la ejecución. Las [recetas](/lua/recipes/) ofrecen fragmentos breves de código para tareas habituales. El [historial de cambios](/lua/changelog/) recoge los cambios de la API entre versiones del juego.
