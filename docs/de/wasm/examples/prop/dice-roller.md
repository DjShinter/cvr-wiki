---
title: "Prop: Würfel"
description: Bei diesem Würfel-Prop würfelt der Spieler, der das Prop gespawnt hat. Alle Spieler in der Instanz sehen dasselbe Ergebnis.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Dieser Würfel mit einstellbarer Seitenzahl zeigt anhand eines kurzen Beispiels, wie sich der Zustand eines Props für alle Spieler synchronisieren lässt. Würfeln darf ausschließlich der Spieler, der das Prop gespawnt hat. Das Ergebnis wird als Nachricht vom Typ `Reliable` versandt. Jede Kopie des Props akzeptiert Ergebnisse nur von diesem Spieler. Wird das Prop auf einem Client erst später geladen, fragt dessen Kopie beim selben Spieler die aktuelle Augenzahl ab.

## Aufbau der Szene [#scene-setup]

1. Das Wurzelobjekt des Props mit der Komponente `CVR Spawnable` erstellen und ihm die Komponente `DiceRoller` hinzufügen.
2. Unter dem Wurzelobjekt ein `Canvas` im Weltkoordinatensystem mit einem `TextMeshProUGUI` für die Augenzahl hinzufügen und die Textanzeige per Drag-and-drop in `Face Label` eintragen. Eine zweite Textanzeige für `Status Label` ist optional.
3. `Sides` festlegen (Standardwert `6`).
4. Eine Interaktionsmöglichkeit zum Würfeln einrichten, entweder einen `Button` auf dem Canvas, dessen On Click () die Methode `Roll()` aufruft, oder ein `CVR Interactable` an einem Collider mit einer Aktion, deren Operation Method Call die Methode `DiceRoller.Roll` aufruft. `Roll` ist als `public` deklariert und mit `[ExternallyVisible]` versehen. Beides ist für die Aufrufe erforderlich (siehe [Skriptaufrufe über Unity-Ereignisse](../../unity-events-rewiring.md)).

## Auszug aus dem Skript [#code-highlights]

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

Der vollständige Name `UnityEngine.Random` ist erforderlich, weil `using System;` auch `System.Random` im selben Geltungsbereich verfügbar macht.

## Nachrichtenprotokoll [#message-protocol]

| Tag | Name | Absender und Empfänger | Nutzdaten |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Vom Spieler, der das Prop gespawnt hat, an alle oder an einen einzelnen Anfragenden | Augenzahl als `int` |
| 2 | `MSG_REQUEST` | Vom Betrachter an den Spieler, der das Prop gespawnt hat | Keine |

## Zuständigkeit für das Würfelergebnis [#why-the-spawner-decides]

Das Prop existiert in der Szene jedes Betrachters, sein Zustand sollte jedoch nur vom Spieler geändert werden, der es gespawnt hat. Würde jeder Client selbst würfeln, sähen alle Spieler unterschiedliche Zahlen. Würfelt ausschließlich der zuständige Spieler und versendet sein Ergebnis, erhalten alle dieselbe Anzeige. Durch die Prüfung des Absenders beim Empfang können andere Spieler keinen Wurf vortäuschen. Da das Spiel die Absenderangabe unabhängig von der Nachricht festlegt, ist diese Angabe vertrauenswürdig.

## Synchronisierung für später beitretende Spieler [#late-viewers]

Betritt ein Spieler die Instanz erst nach einem Wurf, lädt sein Client das Prop später als der zuständige Client. Das Ergebnis wurde bereits gesendet, bevor die lokale Kopie existierte. Die Kopie fragt ihren Zustand daher selbst ab, sobald sie bereit ist. In `Start` sendet jede Kopie außer der des zuständigen Spielers eine Nachricht vom Typ `MSG_REQUEST` an dessen Netzwerk-ID. Dieser antwortet mit `MSG_RESULT` gezielt an den Absender der Anfrage. Da die Kopie auf dem anfragenden Client die Nachricht selbst sendet, ist sie zu diesem Zeitpunkt bereits aktiv.

## Unterstützte Inhaltstypen [#where-it-works]

Das Skript ist für Props vorgesehen. Weil es keine ausschließlich in Welten verfügbaren Funktionen verwendet, lässt es sich auch in einer Welt erstellen und ausführen. Dort liefert `WasmUtils.GetOwnerContext()` allerdings `Any`, und `IsSpawner()` ist auf allen Clients false. Würfeln ist erst möglich, wenn die Prüfung des Spielers, der das Prop gespawnt hat, durch eine eigene Zuständigkeitsregelung ersetzt wird, wie in [06: Synchronisierter Zähler](../06-networked-counter.md). Auf einem Avatar funktioniert das Skript im aktuellen Spiel-Build nicht (siehe [Beispiele im Avatar-Kontext](../avatar/index.md)). Bei Props wird es nur auf den Clients ausgeführt, deren Inhaltsfilter Scripts die Skripte des Props zulässt. Standardmäßig sind dies der Spieler, der das Prop gespawnt hat, und seine Freunde. Alle anderen sehen den Würfel ohne Skript und daher keine Würfelergebnisse.

## Funktionstest [#test-it]

Im aktuellen Spiel-Build werden bei Build & Test keine Props gespawnt. ChilloutVR zeigt "Loading local test prop" an, aber das Prop erscheint nicht. Das Prop muss daher hochgeladen werden. Zum Prüfen der Würfelfunktion genügt das Spawnen auf dem eigenen Client. Für den Synchronisierungstest muss ein zweiter Client derselben Instanz beitreten, dessen Spieler mit dem ersten befreundet ist oder dessen Filter Scripts für Props auf Show steht. Andernfalls wird auf diesem Client keine Kopie des Skripts ausgeführt.

1. Den Würfel auf dem ersten Client spawnen und würfeln. Beide Clients zeigen dieselbe Augenzahl an.
2. Auf dem zweiten Client versuchen zu würfeln. Die Statuszeile zeigt "only the spawner can roll" an und das Ergebnis bleibt unverändert.
3. Die Instanz mit dem zweiten Client erneut betreten. Dessen Kopie zeigt unmittelbar nach dem Laden die letzte Augenzahl an.

## Hinweise und häufige Fehler [#tips-and-common-mistakes]

Mit `WasmUtils.GetOwnerContext()` lässt sich prüfen, ob der lokale Spieler das Prop gespawnt hat. Bei jedem eingehenden `MSG_RESULT` wird der Absender mit `Prop.GetCurrentProp().GetSpawner()` abgeglichen. Fehlt diese Prüfung bei einer zustandsändernden Nachricht, können andere Spieler den Zustand manipulieren. Auch die Nutzdaten müssen geprüft werden. Der Ereignishandler verwirft Augenzahlen außerhalb von `1..sides`. Für einzelne Ereignisse wie Würfelwürfe eignet sich der Sendetyp `Reliable`. Da jeder Wurf von einem Spieler ausgelöst wird, genügt eine Nachricht pro Wurf anstelle eines Versands bei jedem `Update`. Antworten auf Anfragen werden mit `new short[] { sender.GetNetworkId() }` gezielt an den Absender gesendet.

`Prop.Destroy()` funktioniert nur auf dem Client des Spielers, der das Prop gespawnt hat. Auf dem Client eines Betrachters löst der Aufruf eine Ausnahme aus.

Bei der Ganzzahlüberladung von `Random.Range` ist `min` eingeschlossen und `max` ausgeschlossen. Da `Random.Range(1, 7)` somit Zahlen von 1 bis 6 liefert, verwendet das Beispiel `sides + 1` als Obergrenze.

## Validator [#validator]

Zur Prüfung wird das Skript in den [Validator](../../validator.mdx) eingefügt und der Kontext Prop ausgewählt. Da das Skript keine ausschließlich in Welten verfügbaren Funktionen nutzt, besteht es auch die Prüfung im Kontext World.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Mehrere Würfel | N Würfel werfen und die Ergebnisse als `byte[]` senden. `BufferWriter.Write(byte[])` fügt die Länge des Arrays hinzu. |
| Physischer Würfel | Den Wurf per Klick durch einen physischen Würfel ersetzen und die Augenzahl auf der Oberseite ablesen, sobald er stillliegt. |
| Würfelanimation | Die Augenzahl in der Textanzeige 200 ms lang wechseln lassen und anschließend das Ergebnis anzeigen. |
| Würfelverlauf | Die letzten 10 Ergebnisse in einem Ringpuffer aufbewahren und in einer zweiten Textanzeige ausgeben. |

## Vollständiger Quellcode [#full-source]

Das Skript ist für Props vorgesehen. Es lässt sich auch unter [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs) herunterladen.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## Verwandte Themen [#related]

Eine Übersicht über die verfügbaren Funktionen steht unter [Prop-Kontext](/wasm/examples/prop/), die Signaturen der Prop-Ereignisse unter [Ereignisse](../../events.md#prop-events) und die Einzelheiten zur Adressierung und zu `SendType` unter [Netzwerk](../../networking.md).
