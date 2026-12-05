---
title: "04: Rennsystem mit Runden"
description: "Ein Rennsystem für Welten mit fester Reihenfolge der Kontrollpunkte, Rundenzähler, Bestzeit, HUD und einer Funktion zum Zurücksetzen."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Mit zwei Behaviours richtest du ein Rundenrennen in deiner Welt ein. An jedem Kontrollpunkt sitzt ein `Checkpoint` im Triggerbereich. Über das Spielereignis `OnPlayerTriggerEnter` meldet er einem zentralen `RaceController`, wenn der lokale Spieler den Kontrollpunkt passiert. Der Controller prüft die Reihenfolge, merkt sich die aktuelle Runde und die beste Rundenzeit und aktualisiert ein HUD mit TextMeshPro.

## Szene einrichten (Weltkontext)

1. Lege die Hierarchie der Strecke an. Erstelle irgendwo in der Welt ein GameObject namens `Race` als Wurzelobjekt der Strecke und füge `RaceController` hinzu. Lege darunter die GameObjects `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ... an, eines pro Kontrollpunkt auf der Strecke. Füge jedem dieser GameObjects einen `BoxCollider` (oder einen anderen einfachen Collider) mit `Is Trigger = true` sowie die Komponente `Checkpoint` hinzu. Dimensioniere den Collider so, dass der Spieler hindurchfährt. Weise in `Race Controller` das Wurzelobjekt zu. Setze `Index` für die Start- und Ziellinie auf `0` und für die folgenden Kontrollpunkte auf `1`, `2`, ... in der Reihenfolge, in der die Spieler sie in einer Runde passieren.

2. Richte das HUD ein. Platziere im Wurzelobjekt der Strecke oder auf einer Anzeigetafel neben der Strecke einen `Canvas` im Weltkoordinatensystem. Lege darunter `TextMeshProUGUI`-Objekte für Runde, Zeit und beste Rundenzeit an. Eine Statuszeile ist optional. Weise die Anzeigen in `lapLabel`, `timeLabel`, `bestLabel` und `statusLabel` am `RaceController` zu. Ziehe die Kontrollpunkt-Komponenten in Rennreihenfolge in `orderedCheckpoints`. Die Start- und Ziellinie steht an erster Stelle. Stelle anschließend `totalLaps` ein (Standardwert `3`).

3. Füge dem Wurzelobjekt der Welt einen `CCKWasmProjectDescriptor` hinzu.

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

In einem WASM-Behaviour erreichen Spieler-Collider Unitys `OnTriggerEnter(Collider)` nie. Betritt ein Collider mit dem Tag `LocalPlayer` oder `NetworkPlayer` den Triggerbereich, überspringt `WasmRuntimeBehaviour` das Unity-Ereignis und leitet den Aufruf an das Spielereignis `OnPlayerTriggerEnter(Player)` genau dieses Behaviours weiter. Die Signatur findest du unter [Ereignisse](../events.md). Da jedes Behaviour separat benachrichtigt wird, reicht `this.index` aus, um `RaceController` den passierten Kontrollpunkt zu melden. Das Skript wertet nur Durchfahrten des lokalen Spielers aus.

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

`Update` schreibt erst dann wieder in die Zeitanzeige, wenn sich die angezeigten Hundertstelsekunden ändern. So fallen weniger Schreibzugriffe auf den Text an.

## Zustandsautomat

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Ausgangszustand | Auslöser | Folgezustand | Änderung |
| --- | --- | --- | --- |
| Wartet (`raceActive` und `raceFinished` sind false) | Der Spieler passiert Kontrollpunkt 0 | Rennen läuft | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Rennen läuft | Der Spieler passiert den erwarteten Kontrollpunkt (1 bis N-1) | Rennen läuft | `expectedIndex` rückt weiter |
| Rennen läuft | `expectedIndex` ist 0 und der Spieler passiert Kontrollpunkt 0 | Runde abgeschlossen | `bestLapTime` wird aktualisiert, wenn diese Runde schneller war |
| Runde abgeschlossen | `currentLap` ist kleiner als `totalLaps` | Rennen läuft | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Runde abgeschlossen | `currentLap` entspricht `totalLaps` | Rennen beendet | `raceFinished = true`, `raceActive = false` |

Wenn der Spieler einen Kontrollpunkt in der falschen Reihenfolge passiert, erscheint die Statusmeldung `"Missed checkpoint N -- go back!"`. Die Runde läuft dabei weiter. Für strengere Regeln kannst du `ReportCheckpoint` so ändern, dass die Runde von vorn beginnt oder die Rundenzeit ungültig wird.

## Berechtigungsmodell

Der Host leitet `OnPlayerTriggerEnter` ohne Zugriffsprüfung direkt an das Behaviour am Trigger weiter. Auch `LocalPlayer.PlayerObject` kommt ohne Prüfung aus. In eine TextMeshPro-Anzeige kannst du nur schreiben, wenn sie zu deinem eigenen Inhalt gehört (Geltungsbereich `Self`). Die Anzeigen in deiner Welt erfüllen diese Bedingung.

## Warum das Rennen lokal auf dem Client läuft

`ReportCheckpoint` wird nur für den lokalen Spieler aufgerufen. Jeder Client misst seine eigene Rennzeit, und die Daten werden nicht synchronisiert. Ob ein Spieler einen Kontrollpunkt passiert hat, entscheidet allein dessen Client. Damit musst du weder eine Reihenfolge über mehrere Clients hinweg festlegen noch bestimmen, welcher Client entscheiden darf.

Für eine Bestenliste mit mehreren Spielern kannst du am Ende der letzten Runde eine `Reliable`-Nachricht mit `WasmScripting.Networking.SendMessage` senden, die deine Zielankunft meldet. Sammle die Nachrichten auf jedem Client und zeige die Ergebnisse in einer weiteren Textanzeige an. Unter [Netzwerk](../networking.md) steht, wie du Nachrichten sendest und empfängst.

## Erweiterungen

| Erweiterung | Umsetzung |
| --- | --- |
| Geistmodus | Zeichne bei einer Bestzeitrunde die Position mit `LocalPlayer.CharacterController.GetPosition()` in jedem `FixedUpdate` in einem Ringpuffer auf. Spiele die Aufzeichnung beim nächsten Versuch mit einem halbtransparenten GameObject als Geist ab. |
| Startcountdown | Zähle vor dem Start mit 3-2-1-GO herunter, bevor du `raceActive` auf true setzt. Miss die verstrichene Zeit mit `Time.time`. `LocalPlayer.CharacterController.SetImmobilized(true)` hält den Spieler bis GO in der Startaufstellung. |
| Sektorzeiten | Halte an jedem Kontrollpunkt `Time.time - lapStartTime` fest und zeige die Abweichung vom besten Lauf mit `+/-` an. |
| Neustart-Button | Verwende einen UI-Button im Weltkoordinatensystem, dessen `OnClick ()` die Methode `RaceController.ResetRace()` aufruft. |

Unter [UnityEvent mit einer Skriptmethode verbinden](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) steht, was der Build mit dem Eintrag `OnClick ()` des Neustart-Buttons macht.
