---
title: "04: Sistema de carreras por vueltas"
description: "Un sistema de carreras para mundos con puntos de control ordenados, contador de vueltas, registro de la vuelta más rápida, un HUD y una opción de reinicio."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Este ejemplo crea una carrera por vueltas en un mundo con dos comportamientos que trabajan juntos. Cada volumen de activación lleva un `Checkpoint` que usa el evento del juego `OnPlayerTriggerEnter` para avisar a un único `RaceController` cuando pasa el jugador local. El controlador comprueba el orden de paso, registra la vuelta actual y el mejor tiempo, y actualiza un HUD hecho con TMP.

## Configuración de la escena (contexto de mundo)

1. Crea la jerarquía de la pista. Pon un GameObject raíz llamado `Race` en el mundo y agrega `RaceController`. Luego crea los GameObjects hijos `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, etc., uno por cada punto de control de la pista. Agrega a cada uno un `BoxCollider` (u otro colisionador de forma simple) con `Is Trigger = true` y dale un tamaño que permita al jugador atravesarlo. Agrega también el componente `Checkpoint`. Asigna la raíz a `Race Controller` y pon `Index` en `0` para la línea de salida y meta. Usa `1`, `2`, etc., en el orden en que los jugadores pasan por cada punto durante una vuelta.

2. Agrega el HUD. Coloca un `Canvas` en el espacio del mundo, en la raíz de la pista o en un cartel cerca de ella. Agrega hijos `TextMeshProUGUI` para la vuelta, el tiempo, el mejor tiempo de vuelta y, si quieres, los mensajes de estado. Asígnalos a `lapLabel`, `timeLabel`, `bestLabel` y `statusLabel` en `RaceController`. Arrastra los componentes de los puntos de control a `orderedCheckpoints` en el orden de la carrera, con la línea de salida y meta en la primera posición, y ajusta `totalLaps` (el valor predeterminado es `3`).

3. Agrega un `CCKWasmProjectDescriptor` a la raíz del mundo.

## Checkpoint

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Checkpoint : WasmBehaviour
{
    public RaceController raceController;
    public int index;

    // Game event: fires on this behaviour when a player enters this trigger.
    // Player colliders never reach Unity's OnTriggerEnter(Collider).
    public void OnPlayerTriggerEnter(Player player)
    {
        if (raceController == null || player == null) return;
        Player me = LocalPlayer.PlayerObject;
        if (me == null || player != me) return;
        raceController.ReportCheckpoint(index);
    }
}
```

En un comportamiento de WASM, los colisionadores de jugadores nunca llegan a `OnTriggerEnter(Collider)` de Unity. Cuando un colisionador con la etiqueta `LocalPlayer` o `NetworkPlayer` entra en el activador, `WasmRuntimeBehaviour` envía el evento del juego `OnPlayerTriggerEnter(Player)` al comportamiento de ese punto de control. Consulta la firma en [Eventos](../events.md). Como el evento llega a ese comportamiento, basta con pasar `this.index` a `RaceController` para identificar el punto de control. El script solo registra el paso del jugador local.

## RaceController

```csharp
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class RaceController : WasmBehaviour
{
    public Checkpoint[] orderedCheckpoints;
    public int totalLaps = 3;

    public TextMeshProUGUI lapLabel;
    public TextMeshProUGUI timeLabel;
    public TextMeshProUGUI bestLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private int currentLap;
    [WasmSerialized] private int expectedIndex;
    [WasmSerialized] private float lapStartTime;
    [WasmSerialized] private float bestLapTime = float.MaxValue;
    [WasmSerialized] private bool raceActive;
    [WasmSerialized] private bool raceFinished;

    [WasmSerialized] private int lastRenderedHundredthsSecond;

    void Start()
    {
        ResetState();
        RefreshHud();
    }

    void Update()
    {
        if (!raceActive || raceFinished || timeLabel == null) return;

        float t = Time.time - lapStartTime;
        int hundredths = (int)(t * 100f);
        if (hundredths == lastRenderedHundredthsSecond) return;
        lastRenderedHundredthsSecond = hundredths;

        timeLabel.text = FormatTime(t);
    }

    [ExternallyVisible]
    public void ReportCheckpoint(int checkpointIndex)
    {
        if (raceFinished) return;
        if (orderedCheckpoints == null || orderedCheckpoints.Length == 0) return;

        bool atStartLine = (checkpointIndex == 0);

        if (!raceActive)
        {
            if (atStartLine)
            {
                StartRace();
                RefreshHud();
            }
            return;
        }

        if (checkpointIndex == expectedIndex)
        {
            if (atStartLine)
            {
                CompleteLap();
            }
            else
            {
                AdvanceExpectedIndex();
            }
            RefreshHud();
            return;
        }

        SetStatus($"Missed checkpoint {expectedIndex} -- go back!");
    }

    private void StartRace()
    {
        currentLap = 1;
        expectedIndex = 1;
        lapStartTime = Time.time;
        raceActive = true;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"GO! Lap 1 of {totalLaps}");
    }

    private void CompleteLap()
    {
        float lapTime = Time.time - lapStartTime;
        if (lapTime < bestLapTime) bestLapTime = lapTime;

        if (currentLap >= totalLaps)
        {
            raceActive = false;
            raceFinished = true;
            if (timeLabel != null) timeLabel.text = FormatTime(lapTime);
            SetStatus($"Finished! Best lap: {FormatTime(bestLapTime)}");
            return;
        }

        currentLap++;
        expectedIndex = 1;
        lapStartTime = Time.time;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"Lap {currentLap} of {totalLaps}");
    }

    private void AdvanceExpectedIndex()
    {
        expectedIndex++;
        if (expectedIndex >= orderedCheckpoints.Length) expectedIndex = 0;
    }

    [ExternallyVisible]
    public void ResetRace()
    {
        ResetState();
        RefreshHud();
        SetStatus("Cross the start line to begin.");
    }

    private void ResetState()
    {
        currentLap = 0;
        expectedIndex = 0;
        lapStartTime = 0f;
        bestLapTime = float.MaxValue;
        raceActive = false;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
    }

    private void RefreshHud()
    {
        if (lapLabel != null)
        {
            lapLabel.text = raceActive
                ? $"Lap {currentLap} / {totalLaps}"
                : (raceFinished ? "Finished" : "Ready");
        }
        if (bestLabel != null)
        {
            bestLabel.text = bestLapTime < float.MaxValue
                ? $"Best: {FormatTime(bestLapTime)}"
                : "Best: --:--.---";
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }

    private static string FormatTime(float t)
    {
        if (t < 0f) t = 0f;
        int minutes = (int)(t / 60f);
        float secondsAndMs = t - (minutes * 60f);
        int seconds = (int)secondsAndMs;
        int millis = (int)((secondsAndMs - seconds) * 1000f);
        return $"{minutes:D2}:{seconds:D2}.{millis:D3}";
    }
}
```

`Update` solo actualiza la etiqueta del tiempo cuando cambian las centésimas que muestra, para reducir las escrituras de texto en TMP.

## Máquina de estados

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Estado inicial | Condición | Estado resultante | Qué cambia |
| --- | --- | --- | --- |
| En espera (`raceActive` y `raceFinished` en falso) | El jugador cruza el punto de control 0 | En carrera | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| En carrera | El jugador cruza el punto de control esperado (del 1 al N-1) | En carrera | Avanza `expectedIndex` |
| En carrera | `expectedIndex` vale 0 y el jugador cruza el punto de control 0 | Vuelta completada | Se actualiza `bestLapTime` si esta vuelta fue más rápida |
| Vuelta completada | `currentLap` es menor que `totalLaps` | En carrera | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Vuelta completada | `currentLap` es igual a `totalLaps` | Carrera terminada | `raceFinished = true`, `raceActive = false` |

Si el jugador cruza un punto de control fuera de orden, aparece el mensaje de estado `"Missed checkpoint N -- go back!"` y la vuelta sigue en curso. Si quieres reglas más estrictas, modifica `ReportCheckpoint` para reiniciar la vuelta o invalidar el tiempo.

## Modelo de permisos

El anfitrión despacha `OnPlayerTriggerEnter` directamente al comportamiento del activador. Tanto el despacho como la lectura de `LocalPlayer.PlayerObject` se hacen sin comprobar el acceso. Para escribir texto con TMP, la etiqueta debe estar dentro de tu propio contenido (alcance `Self`), como ocurre con las etiquetas del mundo.

## Por qué la carrera se ejecuta en el cliente local

`ReportCheckpoint` solo se llama para el jugador local y cada cliente lleva su propio cronómetro sin sincronizar datos. El cliente del jugador decide si cruzó el punto de control, así que no hay que resolver conflictos de orden ni de autoridad entre clientes.

Si quieres una clasificación multijugador, envía un mensaje `Reliable` con `WasmScripting.Networking.SendMessage` al terminar la última vuelta para anunciar que el jugador llegó a la meta. Recoge los mensajes en cada cliente y muestra los resultados en otra etiqueta. Consulta [Red](../networking.md) para ver cómo enviar y recibir mensajes.

## Cómo ampliar el ejemplo

| Ampliación | Cómo hacerlo |
| --- | --- |
| Modo fantasma | Durante la vuelta más rápida, guarda `LocalPlayer.CharacterController.GetPosition()` en un búfer circular en cada `FixedUpdate`. En el siguiente intento, reproduce el recorrido con un GameObject translúcido que haga de fantasma. |
| Cuenta regresiva | Añade una cuenta regresiva antes de que `raceActive` pase a verdadero. Muestra 3, 2, 1 y la señal de salida según el tiempo transcurrido en `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` mantiene al jugador en la parrilla hasta la salida. |
| Tiempos por sector | Registra `Time.time - lapStartTime` en cada punto de control y muestra la diferencia `+/-` con respecto al mejor tiempo en ese punto. |
| Botón de reinicio | Coloca un botón de la interfaz en el espacio del mundo y haz que su `OnClick ()` llame a `RaceController.ResetRace()`. |

Para saber cómo procesa el CCK la entrada `OnClick ()` del botón de reinicio, consulta cómo [vincular un UnityEvent a un método de script](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).
