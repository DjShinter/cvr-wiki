---
title: cvr.wiki
description: Referencia no oficial para la creación de contenido en ChilloutVR, con documentación sobre los componentes del CCK, los avatares y los scripts de WASM y Lua.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki es una referencia no oficial para la creación de avatares, props, mundos y scripts de ChilloutVR. Las páginas se contrastan con la versión actual del CCK (4.0.3) y con la del juego. La tabla reúne las secciones de la guía para facilitar la consulta según el tipo de contenido o la tarea.

## Secciones de la guía [#sections]

| Sección | Temas |
|---------|--------|
| [ChilloutVR en Linux](/linux/) | Soluciones para jugar y crear contenido con Proton, con apartados sobre los reproductores de video, los fallos de reproducción tras actualizar yt-dlp, la VR y el CCK. |
| [Registros del juego](/logs/) | Ubicación de `Player.log`, formas de abrirlo y mensajes que conviene buscar, además del registro del editor de Unity para las compilaciones con el CCK. |
| [Avatares](/avatars/) | Parámetros del Animator, gestos de la mano, ranuras de sustitución, seguimiento facial por OSC, flujos de parámetros y sincronización de la función Advanced Avatar Settings. |
| [Componentes del CCK](/cck/) | Referencia de todos los componentes del CCK, con sus propiedades, su comportamiento durante la ejecución y los casos límite. |
| [Scripts de Lua](/lua/) | Variables globales, eventos, enlaces de la API y permisos del entorno de ejecución de Lua basado en MoonSharp, con ejemplos y un historial de cambios. |
| [Scripts de WASM](/wasm/) | Entorno de ejecución aislado de WASM, con la referencia de la API, ejemplos, adaptaciones de scripts de UdonSharp y el validador. |

## Fuentes de referencia [#sources]

El contenido se coteja con los paquetes del CCK y del CCK de WASM tal como se distribuyen, así como con la versión actual del juego. Cuando conviene consultar la clase documentada, la página indica su nombre en el campo `source:`, por ejemplo `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, para que se pueda localizar directamente.

cvr.wiki no está afiliada a Disconeering LLC, la empresa responsable de ChilloutVR, ni al ChilloutVR Team.
