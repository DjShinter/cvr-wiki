---
title: "04: Rundenrennen"
description: "Ein Rundenrennen für Welten mit fester Reihenfolge der Kontrollpunkte, Rundenzähler, Erfassung der besten Rundenzeit, HUD und einer Funktion zum Zurücksetzen."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Für das Rundenrennen in einer Welt arbeiten zwei Behaviours zusammen. An jedem Triggerbereich wertet ein `Checkpoint` das Spielereignis `OnPlayerTriggerEnter` aus und meldet dem zentralen `RaceController`, wenn der lokale Spieler den Kontrollpunkt passiert. Der Controller prüft die Reihenfolge der Kontrollpunkte, erfasst die aktuelle Runde sowie die beste Rundenzeit und aktualisiert das HUD mit TextMeshPro.

## Einrichtung der Szene im Weltkontext [#scene-setup-world-context]

1. An einer beliebigen Stelle in der Welt ein GameObject namens `Race` als Wurzelobjekt der Strecke anlegen und `RaceController` hinzufügen. Darunter für jeden Kontrollpunkt der Strecke ein GameObject anlegen (`Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, …). An jedem dieser GameObjects einen `BoxCollider` (oder einen anderen Collider mit einfacher Form) mit `Is Trigger = true` sowie die Komponente `Checkpoint` hinzufügen. Den Collider so bemessen, dass der Spieler auf der Strecke durch den Triggerbereich fährt. Im Feld `Race Controller` das Wurzelobjekt der Strecke zuweisen. Den `Index` der Start- und Ziellinie auf `0` setzen und für die Kontrollpunkte `1`, `2`, … in der Reihenfolge vergeben, in der sie auf einer Runde passiert werden.

2. Für das HUD einen `Canvas` im Weltkoordinatensystem am Wurzelobjekt der Strecke oder auf einer Anzeigetafel neben der Strecke platzieren. Darunter `TextMeshProUGUI`-Objekte für die aktuelle Runde, die Zeit, die beste Rundenzeit und bei Bedarf eine Statuszeile anlegen. Die Anzeigen den Feldern `lapLabel`, `timeLabel`, `bestLabel` und `statusLabel` am `RaceController` zuweisen. Die Kontrollpunkt-Komponenten in Rennreihenfolge in `orderedCheckpoints` ziehen und mit der Start- und Ziellinie beginnen. Anschließend die Rundenzahl in `totalLaps` festlegen (Standardwert `3`).

3. Einen `CCKWasmProjectDescriptor` am Wurzelobjekt der Welt hinzufügen.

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

Bei einem WASM-Behaviour lösen Spieler-Collider Unitys `OnTriggerEnter(Collider)` nicht aus. Sobald ein Collider mit dem Tag `LocalPlayer` oder `NetworkPlayer` in den Triggerbereich gelangt, überspringt `WasmRuntimeBehaviour` das Unity-Ereignis und stellt dem Behaviour am betreffenden Trigger das Spielereignis `OnPlayerTriggerEnter(Player)` zu. Die Signatur ist unter [Ereignisse](../events.md) aufgeführt. Da das Spielereignis am jeweiligen Behaviour eintrifft, genügt `this.index`, um dem `RaceController` den passierten Kontrollpunkt zu melden. Das Skript berücksichtigt dabei nur Durchfahrten des lokalen Spielers.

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

Damit weniger Schreibzugriffe auf TextMeshPro anfallen, aktualisiert `Update` die Zeitanzeige nur, wenn die angezeigten Hundertstelsekunden wechseln.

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
| Rennen läuft | `expectedIndex` ist 0 und der Spieler passiert Kontrollpunkt 0 | Runde abgeschlossen | War die Runde schneller als die bisherige Bestzeit, wird `bestLapTime` aktualisiert |
| Runde abgeschlossen | `currentLap` ist kleiner als `totalLaps` | Rennen läuft | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Runde abgeschlossen | `currentLap` entspricht `totalLaps` | Rennen beendet | `raceFinished = true`, `raceActive = false` |

Passiert der Spieler einen Kontrollpunkt außerhalb der vorgegebenen Reihenfolge, erscheint die Statusmeldung `"Missed checkpoint N -- go back!"`, während die Runde weiterläuft. Für strengere Regeln lässt sich `ReportCheckpoint` so anpassen, dass die Runde in diesem Fall neu beginnt oder die Rundenzeit als ungültig gilt.

## Berechtigungsmodell [#permission-model]

Der Host stellt `OnPlayerTriggerEnter` ohne Zugriffsprüfung direkt dem Behaviour am Trigger zu. Auch bei `LocalPlayer.PlayerObject` entfällt die Prüfung. Schreibzugriffe auf eine TextMeshPro-Anzeige sind nur zulässig, wenn sie zum selben Inhalt gehört wie das Skript (Geltungsbereich `Self`). Die Anzeigen in derselben Welt erfüllen diese Bedingung.

## Lokale Rennauswertung auf dem Client [#why-this-is-client-local]

`ReportCheckpoint` wird ausschließlich für den lokalen Spieler aufgerufen. Jeder Client misst seine eigene Rennzeit, ohne Renndaten zu synchronisieren. Diese Aufteilung ist beabsichtigt, denn ob ein Spieler einen Kontrollpunkt passiert hat, entscheidet allein sein eigener Client. Damit erübrigt es sich, die Reihenfolge der Ereignisse zwischen Clients abzugleichen oder die Zuständigkeit zwischen ihnen auszuhandeln.

Für eine gemeinsame Bestenliste lässt sich die Zielankunft nach der letzten Runde als `Reliable`-Nachricht mit `WasmScripting.Networking.SendMessage` melden. Jeder Client sammelt die Nachrichten und gibt die Ergebnisse in einer weiteren Textanzeige aus. Das Senden und Empfangen von Nachrichten ist unter [Netzwerk](../networking.md) beschrieben.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Geistmodus | Für die Bestzeitrunde die Position mit `LocalPlayer.CharacterController.GetPosition()` bei jedem Aufruf von `FixedUpdate` in einem Ringpuffer aufzeichnen. Beim nächsten Versuch die Aufzeichnung mit einem halbtransparenten GameObject als Geist wiedergeben. |
| Startcountdown | Einen Countdown mit 3-2-1-GO vorsehen, bevor `raceActive` auf true gesetzt wird. Die verstrichene Zeit anhand der Differenz der mit `Time.time` ermittelten Zeitpunkte berechnen. `LocalPlayer.CharacterController.SetImmobilized(true)` hält den Spieler bis GO in der Startaufstellung. |
| Sektorzeiten | An jedem Kontrollpunkt `Time.time - lapStartTime` erfassen und die Abweichung vom besten Lauf mit `+/-` anzeigen. |
| Schaltfläche für den Neustart | Eine Schaltfläche im Weltkoordinatensystem einrichten, die über `OnClick ()` die Methode `RaceController.ResetRace()` aufruft. |

Der Abschnitt [Aufruf von Skriptmethoden über UnityEvents der Benutzeroberfläche](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) erläutert, wie der Build den Eintrag `OnClick ()` der Schaltfläche für den Neustart umleitet.
