---
title: "StateMachineCallbackSender"
description: "Comportamiento de estado que reenvía la entrada y la salida de un estado del Animator a un CVR Interactable o a un script de Lua localizado mediante una ruta relativa al Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

StateMachineCallbackSender permite que un estado del Animator active lógica externa al Animator. Cuando se entra en el estado o se sale de él, avisa a un receptor situado bajo el Animator, ya sea un [CVR Interactable](/cck/components/cvr-interactable) o un script de Lua. Sirve para ejecutar acciones de un objeto interactivo o código de Lua en un momento concreto de una animación, como cuando termina de abrirse una puerta o finaliza un estado de temporización.

## Campos [#fields]

| Campo | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Omite la llamada en las copias remotas de un avatar y en los props que no haya generado el jugador local. Véase [Reglas de sincronización](#sync-rules). |
| `receiverPath` | `string` | vacío | Ruta desde el GameObject del Animator hasta el receptor, que se localiza mediante `Transform.Find`. |

Junto a la ruta, el Inspector incluye un campo de objeto. Basta con arrastrar el objeto receptor a ese campo para que el CCK complete la ruta relativa. Al ser relativa, la ruta sigue funcionando aunque el controlador se comparta entre distintos objetos.

## Receptores [#receivers]

El receptor debe ser uno de estos dos componentes del CCK. El juego elimina cualquier `MonoBehaviour` personalizado al cargar el contenido, y los scripts de WASM en la versión con soporte para scripts no reciben eventos de máquina de estados. Para reaccionar a un estado desde un script de mundo o prop, se puede consultar el estado en `Update` mediante `Animator.GetCurrentAnimatorStateInfo` o utilizar un [Animator Driver](/cck/state-behaviours/animator-driver) para establecer un parámetro que el script lea con `GetBool` o `GetFloat`.

| Receptor | Comportamiento |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Se ejecutan las acciones cuyo activador es On State Machine Enter u On State Machine Exit. El campo State Tag de la acción permite filtrar por la etiqueta del estado. Si se deja vacío, se reacciona a cualquier estado. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Se llama a la función de evento `OnStateMachineEnter(animator, stateInfo, layerIndex)` o `OnStateMachineExit(...)` del script. Véase [Eventos de Lua](/lua/api/events). |

El emisor utiliza el primer componente receptor que encuentra en el objeto de destino.

## Entrada y salida [#enter-and-exit]

El emisor localiza el receptor una sola vez, la primera vez que se entra en el estado o se sale de él. Si en ese momento no existe un CVR Interactable o CVR Lua Client Behaviour en `receiverPath`, deja de emitir llamadas para ese Animator y no repite la búsqueda. Por eso, el receptor debe existir antes de la primera ejecución del estado, aunque puede estar inactivo. Tras localizarlo, el emisor notifica todas las entradas y salidas al mismo receptor.

## Reglas de sincronización [#sync-rules]

El emisor reenvía las llamadas de forma independiente en cada cliente y no transmite datos por la red. El reenvío en cada cliente depende del tipo de Animator (véase [Comportamientos de estado](/cck/state-behaviours/)) y de la opción Local Only.

| Animator | Local Only activado (predeterminado) | Local Only desactivado |
| --- | --- | --- |
| Animator principal del avatar local | Reenvía | Reenvía |
| Animator principal del avatar de otro jugador | Omite | Reenvía |
| Animator de prop en el cliente de quien lo generó | Reenvía | Reenvía |
| Animator de prop en los demás clientes | Omite | Reenvía |
| Componentes Animator de mundos y secundarios de avatares | Reenvía | Reenvía |

El receptor debe sincronizar por la red cualquier cambio que deba llegar a los demás jugadores. Las acciones de CVR Interactable en props siempre se ejecutan localmente, por lo que para que todos vean el resultado en un prop es necesario controlar un valor sincronizado. Los objetos interactivos de mundos pueden utilizar los tipos de ejecución en red que se enumeran en la página de CVR Interactable.

## Avatares, props y mundos [#avatars-props-and-worlds]

| Contenido | Compatibilidad |
| --- | --- |
| Avatares | Con un script de Lua como receptor. CVR Interactable no está permitido en avatares y el juego lo elimina. |
| Props | Sí, con cualquiera de los dos receptores. Las acciones de CVR Interactable se ejecutan localmente. |
| Mundos | Sí, con cualquiera de los dos receptores. Local Only no tiene efecto en los componentes Animator de mundos. |
