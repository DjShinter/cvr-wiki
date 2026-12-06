---
title: Würfel-Prop
description: Den Würfel wirft der Spieler, der das Prop gespawnt hat. Das Ergebnis ist für alle Spieler in der Instanz gleich.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Dieser Würfel mit einstellbarer Seitenzahl zeigt, wie sich der Zustand eines Props für alle Spieler synchron halten lässt. Würfeln darf nur der Spieler, der das Prop gespawnt hat. Das Skript sendet das Ergebnis über `Reliable`, und die empfangenden Clients übernehmen es nur, wenn die Nachricht von diesem Spieler stammt. Lädt ein Client seine Kopie des Props erst später, fragt er beim selben Spieler die aktuelle Augenzahl ab. Ob der lokale Spieler das Prop gespawnt hat, ermittelt das Skript mit `WasmUtils.GetOwnerContext()`.

## Aufbau der Szene am Wurzelobjekt des Props [#scene-setup-prop-root]

Die Komponente `DiceRoller` sitzt am Wurzelobjekt des Props. Ein untergeordnetes GameObject trägt eine Textanzeige vom Typ `TextMeshProUGUI`, die als `faceLabel` die gewürfelte Augenzahl anzeigt. Für Rückmeldungen lässt sich eine zweite TMP-Textanzeige als `statusLabel` zuweisen.

Ein `Button` lässt sich so einrichten, dass sein Ereignis `OnClick ()` die Methode `Roll()` aufruft. Alternativ übernimmt das CVR Interactable (Typ `CVRInteractable`) den Aufruf mit der Operation Method Call (`MethodCall`). Damit `Roll` als Ziel eines UnityEvents zulässig ist, muss die Methode `public` sein und das Attribut `[ExternallyVisible]` tragen. Der Grund ist unter [Umleitung von Unity-Ereignissen](../../unity-events-rewiring.md) beschrieben.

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

Der Code verwendet den vollständigen Namen `UnityEngine.Random`, weil mit `using System;` auch `System.Random` im selben Geltungsbereich verfügbar wird.

## Nachrichtenprotokoll [#message-protocol]

| Tag | Name | Absender und Empfänger | Nutzdaten |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Vom Spieler, der das Prop gespawnt hat, an alle oder gezielt an den anfragenden Client | Augenzahl als `int` |
| 2 | `MSG_REQUEST` | Vom anfragenden Client an den Spieler, der das Prop gespawnt hat | Keine |

## Warum nur ein Spieler den Wurf bestimmt [#why-spawner-authoritative]

Das Prop existiert ilädt, hat eine Kopie davon in seiner Szene. Würde jeder Client selbst würfeln, könnten die angezeigten Ergebnisse voneinander abweichen. Deshalb darf nur der Spieler, der das Prop gespawnt hat, den Zustand ändern. Er würfelt und sendet das Ergebnis an alle. Die empfangenden Clients prüfen den Absender, damit andere Spieler keinen Wurf vortäuschen können.

## Synchronisierung für später beitretende Spieler [#late-viewer-re-sync]

Betritt ein Spieler die Instanz erst nach einem Wurf, lädt sein Client das Prop erst nach dem Versand des Ergebnisses. Die VM konnte die Nachricht deshalb noch nicht empfangen. Sie fragt die Augenzahl selbst ab, indem sie in `Start` eine Nachricht vom Typ `MSG_REQUEST` an die Netzwerk-ID des Spielers sendet, der das Prop gespawnt hat. Dessen Client schickt `MSG_RESULT` ausschließlich an den Absender der Anfrage. Weil die Anfrage aus der VM des neuen Clients kommt, ist diese für die Antwort bereits empfangsbereit.

## Hinweise und häufige Fehler [#tips-and-common-mistakes]

Mit `WasmUtils.GetOwnerContext()` lässt sich feststellen, ob der lokale Spieler das Prop gespawnt hat. Bei jedem eingehenden `MSG_RESULT` muss der Absender mit dem Ergebnis von `Prop.GetCurrentProp().GetSpawner()` abgeglichen werden, da andere Spieler sonst über zustandsändernde Nachrichten das Würfelergebnis manipulieren könnten. Auch die Nutzdaten werden geprüft. Der Ereignishandler verwirft Augenzahlen außerhalb von `1..sides`. Für einzelne Ereignisse wie einen Würfelwurf eignet sich der Versandtyp `Reliable`. Da jeder Wurf von einem Spieler ausgelöst wird, wird nur eine Nachricht pro Wurf gesendet. Ein Versand bei jedem `Update` würde hier zu unnötigen Nachrichten führen. Antworten auf Anfragen gehen mit `new short[] { sender.GetNetworkId() }` direkt an den Absender.

Der Aufruf von `prop.Destroy()` setzt den Besitzerkontext `Self` voraus und löst deshalb auf anderen Clients eine Ausnahme aus. Nur die VM des Spielers, der das Prop gespawnt hat, darf ihn ausführen.

Bei der Ganzzahlüberladung von `Random.Range` ist `min` eingeschlossen und `max` ausgeschlossen. Weil `Random.Range(1, 7)` damit Werte von 1 bis 6 liefert, verwendet das Beispiel als Obergrenze `sides + 1`.

## Validator [#validator]

Zur Prüfung von `DiceRoller.cs` dient im [Validator](../../validator.mdx) der Kontext **Prop**. Da das Skript keine Bindungen nutzt, die nur in Welten verfügbar sind, besteht es die Prüfung auch im Kontext **World**.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Mehrere Würfel | N Würfel werfen und die Ergebnisse als `byte[]` senden. `BufferWriter.Write(byte[])` schreibt die Länge des Arrays mit. |
| Physischer Würfel | Den Wurf per Klick durch einen Wurf mit einem Physikobjekt ersetzen. Sobald der Würfel stillliegt, die Augenzahl auf der Oberseite ablesen. |
| Würfelanimation | Die Augenzahl in der Textanzeige 200 ms lang wechseln lassen und anschließend das Ergebnis anzeigen. |
| Würfelverlauf | Die letzten 10 Ergebnisse in einem Ringpuffer speichern und in einer zweiten Textanzeige ausgeben. |

## Vollständiger Quellcode [#full-source]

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

Der [Prop-Kontext](/wasm/examples/prop/) gibt einen Überblick über die Möglichkeiten von Prop-Skripten. Die Signaturen der Prop-Ereignisse stehen unter [Ereignisse](../../events.md#prop-events), die Einzelheiten zur Adressierung und zu `SendType` unter [Netzwerk](../../networking.md).
