---
title: cvr.wiki
description: Guía de referencia no oficial para crear contenido de ChilloutVR, desde componentes del CCK y avatares hasta scripts de WASM y Lua.
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki es una guía de referencia no oficial para quienes crean contenido de ChilloutVR, ya sean avatares, objetos generables, mundos o scripts. Las páginas se comprueban con el CCK actual (4.0.3) y con la versión actual del juego. Elige la sección que corresponda a lo que quieres crear.

## Secciones

| Sección | Qué encontrarás |
|---------|--------|
| [ChilloutVR en Linux](/linux/) | Soluciones para jugar y crear contenido con Proton. Incluye los reproductores de video, los videos que dejan de funcionar tras actualizar yt-dlp, la realidad virtual y el CCK. |
| [Registros del juego](/logs/) | Dónde guarda el juego `Player.log`, cómo abrirlo y qué buscar en él. También explica cómo consultar el registro del editor de Unity al compilar con el CCK. |
| [Avatares](/avatars/) | Parámetros de Animator, gestos de las manos, ranuras de sustitución, seguimiento facial por OSC, flujos de parámetros y sincronización de Advanced Avatar Settings. |
| [Componentes del CCK](/cck/) | Los componentes del CCK, sus propiedades, su comportamiento durante la ejecución y los casos menos habituales. |
| [Scripts de Lua](/lua/) | El entorno de ejecución de Lua de MoonSharp, con sus variables globales, eventos, enlaces y permisos, además de ejemplos y el historial de cambios. |
| [Scripts de WASM](/wasm/) | El entorno aislado de ejecución de WASM, con la referencia de la API, ejemplos, adaptaciones de UdonSharp y el validador. |

## Fuentes

Las páginas se comprueban con los paquetes del CCK y del CCK de WASM tal como se distribuyen y con la versión actual del juego. Cuando sirve de referencia, el campo `source:` indica qué clase documenta la página, por ejemplo `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, para que puedas consultarla.

Este sitio no está afiliado a Alpha Blend Interactive.
