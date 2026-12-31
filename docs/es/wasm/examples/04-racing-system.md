---
title: "04: Sistema de carreras por vueltas"
description: "Sistema de carreras para mundos con puntos de control en orden, contador de vueltas, registro del mejor tiempo de vuelta, HUD y reinicio."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Este ejemplo de una carrera por vueltas para mundos consta de dos scripts que trabajan juntos. En cada punto de control hay un `Checkpoint` en el volumen de activación que avisa cuando el jugador local lo atraviesa. Un único `RaceController` comprueba el orden de paso, cuenta las vueltas, las cronometra y actualiza un HUD de TextMeshPro. El ejemplo muestra cómo detectar jugadores en un activador y cómo llamar a un script desde otro.

## Configuración de la escena [#scene-setup]

1. Crear un GameObject llamado `Race` en el mundo y añadirle `RaceController`.
2. Crear un GameObject hijo por cada punto de control, por ejemplo `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. En cada uno, añadir un `BoxCollider` (u otro colisionador) con Is Trigger marcado y un tamaño que permita al jugador atravesarlo, y añadir el componente `Checkpoint`. El colisionador y el `Checkpoint` deben estar en el mismo GameObject.
3. En cada `Checkpoint`, asignar a `Race Controller` el objeto `Race` y ajustar `Index` a `0` para la línea de salida y meta, y a `1`, `2`, etc., según el orden en el que los jugadores cruzan los puntos de control.
4. Añadir un `Canvas` en el espacio del mundo cerca de la pista, con etiquetas `TextMeshProUGUI` para la vuelta, el tiempo y el mejor tiempo de vuelta, además de una línea de estado opcional. Arrastrar las etiquetas a los campos `Lap Label`, `Time Label`, `Best Label` y `Status Label` del `RaceController`.
5. Rellenar `Ordered Checkpoints` arrastrando los componentes de los puntos de control en el orden de la carrera, con la línea de salida y meta en primer lugar. Ajustar `Total Laps` (el valor predeterminado es `3`).

## Checkpoint [#checkpoint]

Este script es para mundos.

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

En un script de WASM, los colisionadores de los jugadores nunca llegan al evento `OnTriggerEnter(Collider)` de Unity. Cuando un jugador entra en un activador, el juego llama a `OnPlayerTriggerEnter(Player)` en los scripts de ese GameObject y les pasa el jugador que ha entrado. Cuando sale, llama a `OnPlayerTriggerExit` (las firmas figuran en [Eventos](../events.md)). Como el evento llega al propio script del punto de control, basta con `this.index` para indicar a `RaceController` qué punto se ha cruzado. Los jugadores remotos también generan el evento al atravesar el activador, por lo que el script solo tiene en cuenta el paso del jugador local.

`raceController.ReportCheckpoint(index)` es una llamada normal de C#. Todos los scripts de un mundo se compilan en el mismo módulo, por lo que pueden guardar referencias entre sí en sus campos y llamar directamente a los métodos de los otros scripts.

## RaceController [#racecontroller]

Este script es para mundos.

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

Ambos scripts también se pueden descargar desde [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) y [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

`Update` solo actualiza la etiqueta del cronómetro cuando cambian las centésimas que se muestran, lo que reduce las escrituras de texto.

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
| En carrera | El jugador cruza el punto de control que corresponde (del 1 al N-1) | En carrera | `expectedIndex` avanza al siguiente punto de control |
| En carrera | `expectedIndex` vale 0 y el jugador cruza el punto de control 0 | Vuelta completada | Se actualiza `bestLapTime` si la vuelta ha sido más rápida |
| Vuelta completada | `currentLap` es menor que `totalLaps` | En carrera | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Vuelta completada | `currentLap` es igual a `totalLaps` | Carrera terminada | `raceFinished = true`, `raceActive = false` |

Si el jugador cruza un punto de control fuera de orden, aparece el mensaje de estado (`"Missed checkpoint N -- go back!"`), pero la vuelta sigue en curso. Para aplicar reglas más estrictas, se puede modificar `ReportCheckpoint` de modo que reinicie la vuelta o invalide su tiempo.

## Ejecución local de la carrera [#why-this-is-client-local]

Cada cliente ejecuta su propia copia de los dos scripts, solo notifica el paso de su jugador por los puntos de control y lleva su propio cronómetro sin sincronizar datos. Es una decisión de diseño. El cliente del jugador que cruza un punto de control es el único que sabe con certeza cuándo lo ha hecho, por lo que así se evitan los problemas de orden y de autoridad.

Para crear una clasificación común, al terminar la última vuelta se puede enviar un mensaje que anuncie la llegada a meta mediante `Networking.SendMessage` y `SendType.Reliable`. Cada cliente recopila los mensajes y muestra la clasificación en otra etiqueta. En [Red](../networking.md) se explica el envío y la recepción, y [06: Contador sincronizado en red](06-networked-counter.md) ofrece un ejemplo sencillo.

## Compatibilidad por tipo de contenido [#where-it-works]

La carrera está pensada para mundos. Los eventos de activación también funcionan en un prop, pero solo se puede modificar el texto de las etiquetas del HUD que forman parte del mismo contenido que el script. Los cambios realizados mediante `LocalPlayer.CharacterController`, como en la propuesta de cuenta regresiva de más abajo, solo afectan al jugador de ese cliente.

## Pruebas [#test-it]

Se puede probar la carrera con Build & Test en la herramienta de compilación del CCK. Al atravesar la línea de salida en el juego, la etiqueta de vueltas cambia a `Lap 1 / 3` y comienza el cronometraje. Al cruzar los puntos de control en orden y pasar de nuevo por la línea de salida, se completa una vuelta. Si se omite deliberadamente un punto de control, aparece el mensaje «Missed checkpoint». Si no hay respuesta, conviene comprobar que cada colisionador tenga Is Trigger marcado y esté en el mismo GameObject que su `Checkpoint`, y buscar excepciones en el registro del juego ([Registros del juego](/logs/)).

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Implementación |
| --- | --- |
| Modo fantasma | Durante la mejor vuelta se registra `LocalPlayer.CharacterController.GetPosition()` en un búfer circular en cada `FixedUpdate`. En el siguiente intento se reproduce el recorrido mediante un GameObject translúcido que hace de fantasma. |
| Cuenta regresiva | Se añade una fase de cuenta regresiva con 3, 2, 1 y la señal de salida antes de que `raceActive` pase a verdadero, usando las diferencias de `Time.time`. Con `LocalPlayer.CharacterController.SetImmobilized(true)` se mantiene al jugador en la parrilla hasta la señal de salida. |
| Tiempos por sector | En cada punto de control se registra `Time.time - lapStartTime` y se muestra la diferencia `+/-` respecto al mejor tiempo de paso. |
| Botón de reinicio | Se añade un botón de la interfaz en el espacio del mundo cuyo evento On Click () llame a `RaceController.ResetRace()`. |

Para el botón de reinicio, el apartado sobre la [vinculación de un UnityEvent a un método de script](../events.md#calling-your-methods-from-unity-events) explica los requisitos del método.
