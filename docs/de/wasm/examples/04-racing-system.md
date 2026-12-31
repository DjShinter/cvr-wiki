---
title: "04: Rundenrennen"
description: "Ein Rennsystem für Welten mit Kontrollpunkten in fester Reihenfolge, Rundenzähler, Erfassung der besten Rundenzeit, HUD und Rücksetzfunktion."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Das Rundenrennen für eine Welt besteht aus zwei Skripten, die zusammenarbeiten. An jedem Kontrollpunkt meldet ein `Checkpoint` im jeweiligen Triggerbereich, wenn der lokale Spieler ihn passiert. Ein zentraler `RaceController` prüft die Reihenfolge der Kontrollpunkte, zählt und misst die Runden und aktualisiert ein HUD mit TextMeshPro. Das Beispiel zeigt, wie sich Spieler in einem Trigger erkennen lassen und wie ein Skript ein anderes aufruft.

## Einrichtung der Szene [#scene-setup]

1. In der Welt ein GameObject namens `Race` anlegen und `RaceController` hinzufügen.
2. Für jeden Kontrollpunkt ein untergeordnetes GameObject anlegen, beispielsweise `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Jedem einen `BoxCollider` (oder einen anderen Collider) mit aktivierter Einstellung Is Trigger hinzufügen. Den Collider so bemessen, dass der Spieler ihn auf der Strecke passiert, und die Komponente `Checkpoint` hinzufügen. Collider und `Checkpoint` müssen sich am selben GameObject befinden.
3. An jedem `Checkpoint` im Feld `Race Controller` das Objekt `Race` zuweisen. Für die Start- und Ziellinie `Index` auf `0` setzen, für die weiteren Kontrollpunkte entsprechend der Reihenfolge auf der Strecke `1`, `2` und so weiter vergeben.
4. Neben der Strecke einen `Canvas` im Weltkoordinatensystem mit `TextMeshProUGUI`-Anzeigen für die Runde, die Zeit und die beste Rundenzeit sowie bei Bedarf einer Statuszeile anlegen. Die Anzeigen in die Felder `Lap Label`, `Time Label`, `Best Label` und `Status Label` am `RaceController` ziehen.
5. Die Kontrollpunkt-Komponenten in Rennreihenfolge in `Ordered Checkpoints` ziehen und dabei mit der Start- und Ziellinie beginnen. Anschließend `Total Laps` festlegen (Standardwert `3`).

## Checkpoint [#checkpoint]

Dieses Skript ist für Welten vorgesehen.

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

Spieler-Collider lösen in WASM-Skripten Unitys `OnTriggerEnter(Collider)` grundsätzlich nicht aus. Betritt ein Spieler einen Triggerbereich, ruft das Spiel stattdessen `OnPlayerTriggerEnter(Player)` an den Skripten dieses GameObjects mit dem betreffenden Spieler auf. Beim Verlassen folgt `OnPlayerTriggerExit` (die Signaturen stehen unter [Ereignisse](../events.md)). Da das Ereignis am Skript des jeweiligen Kontrollpunkts eintrifft, genügt `this.index`, um dem `RaceController` den passierten Kontrollpunkt mitzuteilen. Auch andere Spieler lösen das Ereignis beim Passieren aus, daher berücksichtigt das Skript ausschließlich Durchfahrten des lokalen Spielers.

`raceController.ReportCheckpoint(index)` ist ein gewöhnlicher C#-Aufruf. Alle Skripte einer Welt werden zu einem gemeinsamen Modul kompiliert, sodass sie gegenseitige Referenzen in Feldern halten und ihre Methoden direkt aufrufen können.

## RaceController [#racecontroller]

Dieses Skript ist für Welten vorgesehen.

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

Beide Skripte stehen auch unter [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) und [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs) zum Download bereit.

`Update` aktualisiert die Zeitanzeige nur, wenn sich die angezeigten Hundertstelsekunden ändern. Dadurch fallen weniger Schreibzugriffe auf die Textanzeige an.

## Zustandsautomat [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Ausgangszustand | Auslöser | Folgezustand | Änderungen |
| --- | --- | --- | --- |
| Warten auf den Start (`raceActive` und `raceFinished` sind false) | Der Spieler passiert Kontrollpunkt 0 | Rennen läuft | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Rennen läuft | Der Spieler passiert den erwarteten Kontrollpunkt (1 bis N-1) | Rennen läuft | `expectedIndex` wechselt zum nächsten Kontrollpunkt |
| Rennen läuft | `expectedIndex` ist 0 und der Spieler passiert Kontrollpunkt 0 | Runde abgeschlossen | War diese Runde schneller, wird `bestLapTime` aktualisiert |
| Runde abgeschlossen | `currentLap` ist kleiner als `totalLaps` | Rennen läuft | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Runde abgeschlossen | `currentLap` entspricht `totalLaps` | Rennen beendet | `raceFinished = true`, `raceActive = false` |

Passiert der Spieler einen Kontrollpunkt außerhalb der vorgegebenen Reihenfolge, erscheint die Statusmeldung (`"Missed checkpoint N -- go back!"`), ohne dass die Runde zurückgesetzt wird. Für strengere Regeln lässt sich `ReportCheckpoint` so anpassen, dass die Runde zurückgesetzt oder die Rundenzeit für ungültig erklärt wird.

## Lokale Rennauswertung auf dem Client [#why-this-is-client-local]

Jeder Client führt eine eigene Kopie beider Skripte aus, meldet nur die Durchfahrten des lokalen Spielers und misst dessen Rennzeit selbst. Es werden bewusst keine Daten synchronisiert. Nur der eigene Client kann sicher feststellen, wann der Spieler einen Kontrollpunkt passiert hat. Dadurch entfallen Probleme bei der Reihenfolge der Ereignisse und der Zuständigkeit.

Für eine gemeinsame Bestenliste lässt sich bei Abschluss der letzten Runde eine Nachricht über die Zielankunft mit `Networking.SendMessage` und `SendType.Reliable` senden. Jeder Client sammelt die Nachrichten und gibt die Ergebnisse in einer weiteren Textanzeige aus. Das Senden und Empfangen von Nachrichten wird unter [Netzwerk](../networking.md) beschrieben. [06: Vernetzter Klickzähler](06-networked-counter.md) enthält ein kleines Beispiel.

## Unterstützte Inhaltstypen [#where-it-works]

Das Rennen ist für Welten vorgesehen. Die Triggerereignisse funktionieren auch in Props. Schreibzugriffe auf die HUD-Anzeigen sind jedoch nur möglich, wenn diese zum eigenen Inhalt gehören. Änderungen über `LocalPlayer.CharacterController`, wie beim vorgeschlagenen Countdown weiter unten, betreffen ausschließlich den Spieler am jeweiligen Client.

## Test [#test-it]

Für den Test die Funktion Build & Test im CCK-Builder verwenden und im Spiel die Startlinie passieren. Die Rundenanzeige wechselt zu `Lap 1 / 3` und die Zeitmessung beginnt. Die Kontrollpunkte in der vorgesehenen Reihenfolge passieren und anschließend erneut die Startlinie überqueren, um eine Runde abzuschließen. Einen Kontrollpunkt absichtlich auslassen, um die Meldung "Missed checkpoint" zu sehen. Bleibt jede Reaktion aus, lässt sich prüfen, ob an jedem Kontrollpunkt Is Trigger am Collider aktiviert ist und dieser sich am selben GameObject wie der zugehörige `Checkpoint` befindet. Aufgetretene Ausnahmen sind im Spiellog zu finden ([Spiellogs](/logs/)).

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Geistmodus | Während einer Bestzeitrunde die Position über `LocalPlayer.CharacterController.GetPosition()` bei jedem `FixedUpdate` in einem Ringpuffer aufzeichnen und beim nächsten Versuch die Aufzeichnung mit einem halbtransparenten GameObject als Geist wiedergeben. |
| Startcountdown | Vor dem Setzen von `raceActive` auf true eine Phase mit 3-2-1-GO ergänzen und die Zeit anhand der Differenz der mit `Time.time` ermittelten Zeitpunkte berechnen. `LocalPlayer.CharacterController.SetImmobilized(true)` hält den Spieler bis GO in der Startaufstellung. |
| Sektorzeiten | An jedem Kontrollpunkt `Time.time - lapStartTime` erfassen und die Abweichung vom besten Lauf mit `+/-` anzeigen. |
| Schaltfläche für den Neustart | Eine Schaltfläche im Weltkoordinatensystem einrichten, deren On Click () die Methode `RaceController.ResetRace()` aufruft. |

Welche Voraussetzungen die Methode für die Neustart-Schaltfläche erfüllen muss, ist unter [Verknüpfung eines UnityEvents mit einer Skriptmethode](../events.md#calling-your-methods-from-unity-events) beschrieben.
