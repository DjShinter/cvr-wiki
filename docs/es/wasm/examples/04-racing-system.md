---
title: "04: Sistema de carreras por vueltas"
description: "Carrera por vueltas para mundos con puntos de control que se cruzan en orden, contador de vueltas, registro del mejor tiempo de vuelta, HUD y opción de reinicio."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

En este ejemplo, dos comportamientos coordinan una carrera por vueltas en un mundo. Cada volumen de activación lleva un `Checkpoint` que, al recibir el evento del juego `OnPlayerTriggerEnter`, avisa a un único `RaceController` de que el jugador local ha cruzado el punto de control. El controlador comprueba el orden de paso, lleva la cuenta de la vuelta en curso y del mejor tiempo de vuelta, y actualiza el HUD de TMP.

## Configuración de la escena (contexto de mundo) [#scene-setup-world-context]

1. Crear la jerarquía de la pista. Dentro del mundo, crear un GameObject raíz llamado `Race`, añadirle `RaceController` y crear los GameObject hijos `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, etc., uno por cada punto de control de la pista. En cada hijo, añadir un `BoxCollider` (u otro colisionador de forma simple) con `Is Trigger = true` y dimensionarlo para que el jugador lo atraviese. Añadir también el componente `Checkpoint`, asignar la raíz a `Race Controller` y ajustar `Index` a `0` en la línea de salida y meta y a `1`, `2`, etc., en los demás puntos, según el orden de paso en cada vuelta.

2. Configurar el HUD. Colocar un `Canvas` en el espacio del mundo, en la raíz de la pista o en un cartel cercano, con componentes `TextMeshProUGUI` en objetos hijos para indicar la vuelta en curso, el tiempo y el mejor tiempo de vuelta, además de una línea de estado opcional. Asignarlos a `lapLabel`, `timeLabel`, `bestLabel` y `statusLabel` en `RaceController`. Arrastrar los componentes de los puntos de control a `orderedCheckpoints` en el orden de paso, con la línea de salida y meta en la primera posición, y ajustar `totalLaps` (el valor predeterminado es `3`).

3. Añadir un componente `CCKWasmProjectDescriptor` a la raíz del mundo.

## Checkpoint [#checkpoint]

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

En un comportamiento de WASM, el evento `OnTriggerEnter(Collider)` de Unity nunca recibe los colisionadores de los jugadores. Cuando un colisionador con la etiqueta `LocalPlayer` o `NetworkPlayer` entra en el activador, `WasmRuntimeBehaviour` omite el evento de Unity y envía el evento del juego `OnPlayerTriggerEnter(Player)` al comportamiento de ese punto de control. La firma figura en [Eventos](../events.md). Como cada comportamiento recibe el evento de su propio activador, basta con pasar `this.index` a `RaceController` para identificar el punto de control. El script descarta el paso de cualquier jugador que no sea el local.

## RaceController [#racecontroller]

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

Para reducir las escrituras de texto en TMP, `Update` solo actualiza la etiqueta del cronómetro cuando cambian las centésimas que se muestran.

## Máquina de estados [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Estado inicial | Condición | Estado resultante | Cambios |
| --- | --- | --- | --- |
| En espera (`raceActive` y `raceFinished` en falso) | El jugador cruza el punto de control 0 | En carrera | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| En carrera | El jugador cruza el punto de control que corresponde (del 1 al N-1) | En carrera | `expectedIndex` pasa al siguiente punto de control |
| En carrera | El índice esperado, `expectedIndex`, es 0 y el jugador cruza el punto de control 0 | Vuelta completada | El tiempo de la vuelta sustituye a `bestLapTime` si mejora el registro anterior |
| Vuelta completada | Aún quedan vueltas (`currentLap` es menor que `totalLaps`) | En carrera | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Vuelta completada | Se ha completado la última vuelta (`currentLap` es igual a `totalLaps`) | Carrera terminada | `raceFinished = true`, `raceActive = false` |

Si el jugador cruza un punto de control fuera de orden, la vuelta sigue en curso y aparece el mensaje de estado `"Missed checkpoint N -- go back!"`. Para aplicar reglas más estrictas, se puede modificar `ReportCheckpoint` de modo que reinicie la vuelta o invalide su tiempo.

## Modelo de permisos [#permission-model]

El anfitrión envía `OnPlayerTriggerEnter` directamente al comportamiento del activador sin comprobar el acceso, y la lectura de `LocalPlayer.PlayerObject` tampoco requiere una comprobación. Para cambiar el texto mediante TMP, la etiqueta debe formar parte del mismo contenido que el script (alcance `Self`), como ocurre con las etiquetas del mundo.

## Ejecución local de la carrera [#why-this-is-client-local]

Solo se llama a `ReportCheckpoint` para el jugador local, y cada cliente lleva su propio cronómetro sin sincronizar datos. El diseño deja en manos de cada cliente determinar si su jugador cruzó el punto de control, lo que evita problemas de orden y de autoridad.

Para crear una clasificación multijugador, al terminar la última vuelta se envía un mensaje `Reliable` mediante `WasmScripting.Networking.SendMessage` para anunciar que el jugador ha llegado a la meta. Cada cliente recopila los mensajes y muestra la clasificación en otra etiqueta. El envío y la recepción de mensajes se explican en [Red](../networking.md).

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Modo fantasma | Durante la vuelta más rápida, se guarda `LocalPlayer.CharacterController.GetPosition()` en un búfer circular en cada `FixedUpdate` para reproducir después el recorrido, en el siguiente intento, con un GameObject translúcido que haga de fantasma. |
| Cuenta regresiva | Se añade una fase de cuenta regresiva con 3, 2, 1 y la señal de salida antes de que `raceActive` pase a verdadero. El tiempo transcurrido se calcula a partir de `Time.time` y se usa `LocalPlayer.CharacterController.SetImmobilized(true)` para mantener al jugador en la parrilla hasta la señal de salida. |
| Tiempos por sector | En cada punto de control se registra `Time.time - lapStartTime` y se muestra la diferencia `+/-` respecto al tiempo de paso en la mejor vuelta. |
| Botón de reinicio | Se añade un botón de la interfaz en el espacio del mundo cuyo evento `OnClick ()` invoque `RaceController.ResetRace()`. |

El apartado sobre la [vinculación de UnityEvent a métodos de script](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) explica cómo procesa el CCK la entrada `OnClick ()` del botón de reinicio durante la compilación.
