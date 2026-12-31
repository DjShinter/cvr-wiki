---
title: Ajustes del mundo
description: "CVR.WorldSettings permite que un script de mundo oculte props u otros jugadores al jugador local, por ejemplo durante un espectáculo o en una sala tranquila. Se describe lo que ve el jugador cuando esto ocurre."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "514182765e19"
---

`CVR.WorldSettings` permite que un script de mundo oculte props u otros jugadores al jugador local, por ejemplo, en una sala de cine, durante un espectáculo o en un rompecabezas que debe resolverse en solitario. Ambas llamadas modifican únicamente lo que ve el cliente en el que se ejecutan y solo funcionan en scripts de mundo.

## Miembros [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

La copia de la clase del CCK también contiene `SetPropUsability`, `SetPenVisibility` y `SetPenUsability`, pero están comentados y el script no puede usarlos.

En los scripts de props y avatares ambas llamadas se compilan, pero no tienen efecto. Ninguna dispone de un método de lectura ni de un evento, por lo que el script debe guardar los valores que establece en sus propios campos. Si se llama a cualquiera de los métodos con el valor que ya tiene establecido, no ocurre nada ni aparece ningún mensaje.

## Visibilidad de los props [#prop-visibility]

`SetPropVisibility(false)` produce cuatro cambios en el cliente. Si el jugador ha generado props, se eliminan para todos los jugadores y el HUD muestra «Your props were removed» junto con «This world hides props for you». Los props de los demás jugadores se desactivan, pero permanecen cargados para volver a aparecer de inmediato más adelante. Se impide generar props y el juego indica el motivo con «This world hides props for you». Los props que generen otros jugadores mientras estén ocultos no se descargan hasta que se vuelvan a mostrar.

`SetPropVisibility(true)` vuelve a activar los props y permite que los props pendientes de descarga aparezcan. El jugador debe volver a generar los props que se eliminaron.

## Visibilidad de los jugadores [#player-visibility]

`SetPlayerVisibility(false)` desactiva a todos los demás jugadores en el cliente, tanto sus avatares como sus voces. También quedan ocultos los jugadores que entren o cambien de avatar más tarde. El HUD muestra «Player visibility changed by world!» junto con «Other players are now hidden for you». `SetPlayerVisibility(true)` vuelve a mostrarlos con el mensaje «Other players are now visible for you».

Los demás jugadores pueden seguir viendo y oyendo al jugador local, ya que el ajuste solo afecta a este cliente. Los props no se ven afectados.

## Jugadores afectados [#who-it-affects]

Un script de mundo se ejecuta en todos los clientes. Por tanto, una llamada que se ejecute sin comprobar ninguna condición oculta los props o los jugadores a todos los integrantes de la instancia, cada uno en su propio equipo. Para afectar a un solo jugador, la condición se comprueba en el cliente de ese jugador, por ejemplo, cuando el jugador local entra en un volumen de activación.

Este script de mundo, situado en un colisionador de activación, oculta a los demás jugadores a quien se encuentre dentro de la zona y vuelve a mostrarlos cuando ese jugador sale.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## Uso sin scripts [#without-a-script]

El componente `CVRWorld` del mundo dispone de dos métodos públicos con el mismo efecto, `SetPlayerPropVisibility(bool)` y `SetPlayerRemotePlayerVisibility(bool)`. El juego admite ambos en los UnityEvents de los mundos, por lo que un botón o un objeto interactivo puede invocarlos sin código.

## Restablecimiento de los ajustes [#when-it-resets]

Al salir del mundo, ambos ajustes vuelven a permitir la visibilidad, de modo que no afectan al mundo siguiente. Dentro del mundo se mantienen los valores establecidos hasta que se modifican, por lo que siempre se debe restablecer la visibilidad al terminar la escena que lo requería, también en `OnDisable`, como en el ejemplo anterior.

## Pruebas [#testing]

Build & Test abre el mundo en una instancia de prueba local con un solo jugador, a la que no puede entrar un segundo cliente. Para hacer la prueba, se debe subir el mundo y entrar en la misma instancia desde un segundo cliente. Se comprueba que el mensaje del HUD aparezca una vez por cambio, que un prop generado en el segundo cliente desaparezca y vuelva a aparecer, y que el segundo cliente siga viendo al primero mientras este tiene ocultos a los jugadores. El modo Play Mode de Unity no muestra ninguno de estos efectos, ya que los props, los jugadores y el HUD solo existen en el juego.

## Temas relacionados [#related]

En la [API de CVR](cvr-bindings.md#worldsettings) se documenta el resto de la API de ChilloutVR y en [Eventos](../events.md), `OnPlayerTriggerEnter` y `OnPlayerTriggerExit`.
