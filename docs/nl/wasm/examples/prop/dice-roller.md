---
title: "Prop: Dobbelsteen"
description: Een dobbelsteenprop waarmee de speler die de prop heeft gespawnd kan gooien en iedereen in de instantie dezelfde uitkomst ziet.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Deze dobbelsteenprop heeft een instelbaar aantal zijden en laat zien hoe je de toestand van een prop voor iedereen gelijk houdt. Alleen de speler die de prop heeft gespawnd, kan gooien. Het script verstuurt de uitkomst via `Reliable`. De andere clients accepteren alleen berichten van de speler die de prop heeft gespawnd. Laadt een client de prop later, dan vraagt die client welke zijde nu boven ligt. Het script gebruikt `WasmUtils.GetOwnerContext()` om te bepalen of de lokale speler de prop heeft gespawnd.

## De scène instellen (hoofdobject van de prop)

Je hebt een GameObject nodig dat als hoofdobject van de prop dient, met een `DiceRoller`-component en een onderliggende `TextMeshProUGUI` voor `faceLabel`. Die toont het gegooide getal. Voeg eventueel een TMP-tekstveld `statusLabel` toe voor feedback.

Voeg een `Button` toe waarvan `OnClick ()` de methode `Roll()` aanroept. Je kunt ook een `CVRInteractable` gebruiken en de aanroep via de `MethodCall`-bewerking instellen. `Roll` is `public` en heeft `[ExternallyVisible]`. Beide zijn vereist voor een methode die je via een UnityEvent aanroept (zie [Unity-gebeurtenissen omleiden](../../unity-events-rewiring.md)).

## Uitgelichte code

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

De code schrijft `UnityEngine.Random` voluit omdat `using System;` ook `System.Random` binnen bereik brengt.

## Berichtprotocol

| Tag | Naam | Van en naar | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Van de speler die de prop heeft gespawnd naar iedereen of naar één aanvrager | Zijde als `int` |
| 2 | `MSG_REQUEST` | Van een andere speler naar de speler die de prop heeft gespawnd | Geen |

## Waarom één speler de worp bepaalt

Elke speler ziet de prop in de eigen scène. Als elke client zelf zou gooien, zou iedereen een ander getal kunnen zien. Laat alleen de speler die de prop heeft gespawnd gooien en stuur de uitkomst naar iedereen. Controleer bij ontvangst de afzender, zodat andere spelers geen worp kunnen vervalsen.

## Synchroniseren voor spelers die later aansluiten

Een speler die na een worp bij de instantie komt, laadt de prop later. Het bericht met de uitkomst is dan al verstuurd voordat de VM van die speler bestaat. Laat de nieuwe client daarom zelf de uitkomst opvragen. In `Start` stuurt de client van een andere speler `MSG_REQUEST` naar het netwerk-ID van de speler die de prop heeft gespawnd. Die stuurt `MSG_RESULT` alleen terug naar de aanvrager. Omdat het verzoek uit de eigen VM van de aanvrager komt, staat die VM al klaar om het antwoord te ontvangen.

## Tips en veelgemaakte fouten

Gebruik `WasmUtils.GetOwnerContext()` om te bepalen of de lokale speler de prop heeft gespawnd. Vergelijk bij elk binnenkomend `MSG_RESULT` de afzender met `Prop.GetCurrentProp().GetSpawner()`. Sla je die controle over bij een bericht dat de toestand wijzigt, dan kunnen andere spelers de toestand veranderen. Controleer ook de payload. De afhandeling negeert worpen buiten `1..sides`. Gebruik het verzendtype `Reliable` voor losse gebeurtenissen zoals een worp. De speler bepaalt wanneer er wordt gegooid. Verstuur dus één bericht per worp en laat `Update` buiten die verzending. Adresseer een antwoord met `new short[] { sender.GetNetworkId() }`, zodat het alleen bij de aanvrager terechtkomt.

`prop.Destroy()` vereist de eigenaarscontext `Self` en geeft op de client van een andere speler een uitzondering. Alleen de VM van de speler die de prop heeft gespawnd, mag de methode aanroepen.

Let op de grenzen van `Random.Range`. Bij de overload voor gehele getallen telt `min` mee en valt `max` erbuiten. `Random.Range(1, 7)` geeft dus 1 tot en met 6 terug. Daarom gebruikt het voorbeeld `sides + 1`.

## Scriptvalidator

Plak `DiceRoller.cs` in de [scriptvalidator](../../validator.mdx) en kies de context **Prop**. Het script gebruikt geen functies die alleen in werelden werken, dus de controle slaagt ook onder **World**.

## Uitbreiden

| Uitbreiding | Aanpak |
| --- | --- |
| Meerdere dobbelstenen | Gooi met N dobbelstenen en verstuur de uitkomsten als een `byte[]`. `BufferWriter.Write(byte[])` voegt de lengte voor je toe. |
| Fysieke dobbelsteen | Vervang het gooien met een klik door een fysieke dobbelsteen en lees de bovenste zijde uit zodra die stilligt. |
| Dobbelanimatie | Toon 200 ms lang afwisselende getallen in het label en toon daarna de uitkomst. |
| Worpgeschiedenis | Bewaar de laatste 10 uitkomsten in een ringbuffer en toon ze in een tweede label. |

## Volledige broncode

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

## Zie ook

Bij [Voorbeelden voor props](/wasm/examples/prop/) lees je wat propscripts kunnen. In [Gebeurtenissen](../../events.md#prop-events) staan de signaturen van propgebeurtenissen. [Netwerkcommunicatie](../../networking.md) behandelt `SendType` en de keuze van de ontvangers.
