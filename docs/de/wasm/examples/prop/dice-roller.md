---
title: "Prop: Würfel"
description: Ein Würfel-Prop, bei dem der Spieler würfelt, der das Prop gespawnt hat. Alle in der Instanz sehen denselben Wurf.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Bei diesem Würfel-Prop kannst du die Anzahl der Seiten einstellen. Das Beispiel zeigt, wie du den Zustand eines Props für alle gleich hältst. Würfeln darf nur der Spieler, der das Prop gespawnt hat. Das Skript sendet das Ergebnis über `Reliable`. Die anderen Clients akzeptieren es nur, wenn es von diesem Spieler kommt. Lädt ein Client das Prop erst später, fragt er die aktuelle Augenzahl bei diesem Spieler ab. Das Skript erkennt ihn über `WasmUtils.GetOwnerContext()`.

## Szene einrichten (Wurzelobjekt des Props)

Du brauchst ein Wurzelobjekt für das Prop mit der Komponente `DiceRoller` und einem Kindobjekt mit `TextMeshProUGUI` für `faceLabel`. Dort erscheint die gewürfelte Zahl. Für Rückmeldungen kannst du eine weitere TMP-Anzeige als `statusLabel` zuweisen.

Füge einen `Button` hinzu, dessen `OnClick ()` die Methode `Roll()` aufruft. Du kannst auch ein `CVRInteractable` mit der Operation `MethodCall` dafür verwenden. `Roll` ist als `public` und `[ExternallyVisible]` deklariert, weil UnityEvents beides für ihre Zielmethoden brauchen. Unter [Umleitung von Unity-Ereignissen](../../unity-events-rewiring.md) steht, warum.

## Wichtige Stellen im Code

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

`UnityEngine.Random` ist im Code voll qualifiziert, weil `using System;` auch `System.Random` in den Geltungsbereich holt.

## Nachrichtenprotokoll

| Tag | Name | Absender und Empfänger | Nutzdaten |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Vom Spieler, der das Prop gespawnt hat, an alle oder an den anfragenden Client | Augenzahl als `int` |
| 2 | `MSG_REQUEST` | Vom anfragenden Client an den Spieler, der das Prop gespawnt hat | Keine |

## Warum nur ein Spieler den Wurf bestimmt

Das Prop existiert in der Szene jedes Clients, der es geladen hat. Würde jeder Client selbst würfeln, sähe jeder Spieler womöglich eine andere Zahl. Deshalb würfelt nur der Spieler, der das Prop gespawnt hat. Er sendet das Ergebnis an alle, damit alle dieselbe Zahl sehen. Die Prüfung des Absenders beim Empfang verhindert, dass andere Spieler einen Wurf vortäuschen.

## Zustand für später hinzukommende Spieler nachladen

Wenn ein Spieler nach einem Wurf in die Instanz kommt, lädt sein Client das Prop später als der Client, der es gespawnt hat. Die Nachricht mit dem Wurf ist dann schon verschickt, bevor seine VM läuft. Deshalb fragt der neue Client selbst nach. In `Start` sendet er `MSG_REQUEST` an die Netzwerk-ID des Spielers, der das Prop gespawnt hat. Dessen Client antwortet mit `MSG_RESULT` gezielt an den Absender. Da die Anfrage von dessen eigener VM kommt, ist sie beim Eintreffen der Antwort bereits empfangsbereit.

## Tipps und häufige Fehler

Ermittle mit `WasmUtils.GetOwnerContext()`, ob der lokale Spieler das Prop gespawnt hat. Vergleiche bei jedem eingehenden `MSG_RESULT` den Absender mit `Prop.GetCurrentProp().GetSpawner()`. Fehlt die Prüfung bei einer Nachricht, die den Zustand ändert, können andere Spieler den Zustand manipulieren. Prüfe auch die Nutzdaten. Der Ereignishandler verwirft Augenzahlen außerhalb von `1..sides`. Verwende `Reliable` für einzelne Ereignisse wie Würfe. Da der Spieler den Wurf auslöst, reicht eine Nachricht pro Wurf. Sende sie also nicht bei jedem `Update`. Adressiere die Antwort auf eine Anfrage mit `new short[] { sender.GetNetworkId() }` direkt an den Absender.

`prop.Destroy()` erfordert den Besitzerkontext `Self`. Der Aufruf löst auf anderen Clients eine Ausnahme aus. Nur die VM des Spielers, der das Prop gespawnt hat, darf ihn ausführen.

Achte auf die Grenzen von `Random.Range`. Die Überladung für Ganzzahlen schließt `min` ein und `max` aus. `Random.Range(1, 7)` liefert also Werte von 1 bis 6. Darum verwendet das Beispiel `sides + 1`.

## Validator

Füge `DiceRoller.cs` in den [Validator](../../validator.mdx) ein und wähle den Kontext **Prop**. Das Skript braucht keine Bindungen, die Welten vorbehalten sind. Es besteht die Prüfung auch mit **World**.

## Erweiterungen

| Erweiterung | Umsetzung |
| --- | --- |
| Mehrere Würfel | Würfle mit mehreren Würfeln und sende die Ergebnisse als `byte[]`. `BufferWriter.Write(byte[])` schreibt die Länge mit. |
| Physischer Würfel | Wirf beim Klick einen physischen Würfel und lies die oben liegende Seite ab, sobald er stillliegt. |
| Würfelanimation | Wechsle 200 ms lang die angezeigte Augenzahl durch, bevor du das Ergebnis zeigst. |
| Würfelverlauf | Halte die letzten 10 Ergebnisse in einem Ringpuffer fest und zeige sie in einer zweiten Textanzeige an. |

## Vollständiger Quellcode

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

## Siehe auch

Unter [Prop-Kontext](/wasm/examples/prop/) findest du die Möglichkeiten von Prop-Skripten, unter [Ereignisse](../../events.md#prop-events) die Signaturen der Prop-Ereignisse und unter [Netzwerk](../../networking.md) die Details zu `SendType` und zur Adressierung.
