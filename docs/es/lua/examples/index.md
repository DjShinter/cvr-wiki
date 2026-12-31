---
title: "Ejemplos de scripts en Lua"
description: "Scripts completos en Lua para ChilloutVR, con el tipo de contenido al que se destinan, su configuración y cómo probarlos."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Cada ejemplo contiene un script completo para un componente `CVR Lua ClientBehaviour`, los ajustes necesarios y el comportamiento que se debe observar durante las pruebas. Los scripts están diseñados para un tipo de contenido concreto, ya que las operaciones permitidas dependen de si están en un avatar, un prop o un mundo (en [Contexto y permisos](/lua/api/context-and-permissions/) se explica el motivo). Conviene consultar las indicaciones antes de reutilizar un script en otro tipo de contenido.

| Ejemplo | Contenido | Función |
|---------|---------|--------------|
| [Cubo inquieto](/lua/examples/funny-cube/) | Prop | Desplaza un prop y lo hace girar en torno a un eje aleatorio. |
| [Desactivación de un GameObject en la instancia de inicio](/lua/examples/instances-disable-go-in-home/) | Cualquiera | Oculta un objeto mientras el jugador está en su instancia de inicio. |
| [Salir del agua por teletransporte](/lua/examples/player-teleport-away-from-water/) | Mundo | Teletransporta al jugador cuando está totalmente sumergido. |
| [Impulso con los dos pulgares arriba](/lua/examples/player-thumbs-up-launch/) | Mundo | Impulsa al jugador hacia arriba cuando levanta ambos pulgares. |
| [Lanzamiento de un rayo desde el punto de vista](/lua/examples/viewpoint-raycast/) | Avatar | Lanza un rayo desde el punto de vista de quien lleva el avatar. |
| [Perfil de jugador e imagen de avatar](/lua/examples/player-profile-picture/) | Cualquiera | Muestra las imágenes de perfil y de avatar del jugador en dos planos. |
| [Persistencia](/lua/examples/persistence/) | Mundo | Guarda y carga ajustes y progreso en el equipo del jugador. |
| [Generación de una malla durante la ejecución (cubo tambaleante)](/lua/examples/runtime-mesh-gen/) | Mundo | Construye y anima una malla mediante código. |
| [Envío de eventos personalizados a un script](/lua/examples/sending-events-to-a-script/) | Cualquiera | Llama a una función de otro script. |

Para probar cualquiera de los ejemplos, se sube el contenido mediante el CCK y se carga en el juego desde la rama public-scripting o public-nightly. Los mensajes de `print` del script y los errores aparecen en la consola de Lua del menú principal y en `Player.log`. Si un error detiene el script, este permanece detenido hasta que se vuelve a generar el prop, se recarga el avatar o se vuelve a entrar al mundo.
