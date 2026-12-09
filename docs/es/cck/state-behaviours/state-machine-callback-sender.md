---
title: "StateMachineCallbackSender"
description: "Comportamiento de estado que notifica la entrada y la salida de un estado del Animator a un CVR Interactable o un script de Lua localizado mediante una ruta relativa al Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender permite que un estado del Animator ejecute lógica fuera del Animator. Al entrar en el estado o salir de él, llama a `OnStateMachineEnter` o `OnStateMachineExit` en un objeto receptor situado bajo el Animator. Sirve para ejecutar acciones de un objeto interactivo o código de Lua en un punto concreto de una animación, por ejemplo cuando una puerta termina de abrirse o finaliza un estado de temporización.

## Campos [#fields]

| Campo | Tipo | Valor predeterminado | Descripción |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Omite la llamada en copias remotas del avatar y en props que no haya generado el jugador local. Véase [Reglas de sincronización](#sync-rules). |
| `receiverPath` | `string` | vacío | Ruta desde el GameObject del Animator hasta el receptor, que se busca con `Transform.Find`. |

El Inspector ofrece un campo de objeto junto a la ruta. Al arrastrar el objeto receptor a ese campo, el CCK rellena la ruta relativa. Como la ruta es relativa, conserva su validez cuando se comparte el controlador entre objetos.

## Receptores [#receivers]

Puede actuar como receptor cualquier componente que implemente `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

Dos componentes implementan la interfaz.

| Receptor | Comportamiento |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Ejecuta las acciones con los activadores On State Machine Enter u On State Machine Exit. El campo State Tag de la acción filtra por la etiqueta del estado. Si queda vacío, acepta cualquier estado. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Llama a la función de evento `OnStateMachineEnter(animator, stateInfo, layerIndex)` o `OnStateMachineExit(...)` del script. Véase [Eventos de Lua](/lua/api/events). |

El emisor usa el primer componente receptor que encuentra en el objeto de destino.

## Entrada y salida [#enter-and-exit]

El emisor busca el receptor una sola vez, la primera vez que se entra en el estado o se sale de él. Si en ese momento no hay ningún componente que implemente la interfaz en `receiverPath`, deja de emitir llamadas para ese Animator y no vuelve a buscarlo. Por eso, el receptor debe existir antes de la primera ejecución del estado, aunque puede estar inactivo. Una vez localizado, cada entrada llama a `OnStateMachineEnter` y cada salida a `OnStateMachineExit` en el mismo receptor.

## Reglas de sincronización [#sync-rules]

El emisor reenvía las llamadas en cada cliente por separado y no envía datos por la red. El reenvío depende del tipo de Animator (véase [Comportamientos de estado](/cck/state-behaviours/)) y de Local Only.

| Animator | Local Only activado (predeterminado) | Local Only desactivado |
| --- | --- | --- |
| Animator principal del avatar local | Reenvía | Reenvía |
| Animator principal de un avatar remoto | Omite | Reenvía |
| Animator de prop en el cliente que lo generó | Reenvía | Reenvía |
| Animator de prop en los demás clientes | Omite | Reenvía |
| Animators de mundos y animators secundarios de avatares | Reenvía | Reenvía |

El receptor se encarga de sincronizar todo lo que deba llegar a los demás jugadores. Las acciones de CVR Interactable en props siempre se ejecutan de forma local. Para que todos vean el resultado en un prop, la acción debe controlar un valor sincronizado. Los objetos interactivos de mundos pueden usar los tipos de ejecución en red descritos en la página de CVR Interactable.

## Avatares, props y mundos [#avatars-props-and-worlds]

| Contenido | Compatibilidad |
| --- | --- |
| Avatares | Con un script de Lua como receptor. CVR Interactable no está permitido en avatares y el juego lo elimina. |
| Props | Sí, con cualquiera de los dos receptores. Las acciones de CVR Interactable se ejecutan de forma local. |
| Mundos | Sí, con cualquiera de los dos receptores. Local Only no afecta a los animators de mundos. |
