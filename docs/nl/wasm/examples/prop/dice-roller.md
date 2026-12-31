---
title: "Prop: Dobbelsteen"
description: Een dobbelsteenprop waarbij de speler die de prop heeft gespawnd gooit en iedereen in de instantie dezelfde uitkomst ziet.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Deze dobbelsteen met een instelbaar aantal zijden is een kort voorbeeld van hoe een prop voor iedereen dezelfde toestand kan behouden. Alleen de speler die de prop heeft gespawnd, kan gooien. Het script verstuurt de uitkomst als `Reliable`-bericht. Elke kopie accepteert alleen uitkomsten van die speler en als een client de prop later laadt, vraagt die client de huidige waarde bij dezelfde speler op.

## Scèneconfiguratie [#scene-setup]

1. Maak het hoofdobject van de prop met een `CVR Spawnable` en voeg de component `DiceRoller` toe.
2. Voeg onder het hoofdobject een `Canvas` in World Space toe met een `TextMeshProUGUI` voor de uitkomst en sleep deze naar `Face Label`. Een tweede label voor `Status Label` is optioneel.
3. Stel `Sides` in (standaard `6`).
4. Maak een bedieningselement om te gooien. Gebruik een `Button` op het canvas waarvan On Click () de methode `Roll()` aanroept, of een `CVR Interactable` op een collider met een actie waarvan de Method Call-bewerking `DiceRoller.Roll` aanroept. `Roll` moet zowel `public` zijn als het attribuut `[ExternallyVisible]` hebben (zie [Omleiding van UnityEvent-aanroepen](../../unity-events-rewiring.md) voor de reden).

## Kern van het script [#code-highlights]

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

De code gebruikt de volledig gekwalificeerde naam `UnityEngine.Random`, omdat `using System;` ook `System.Random` beschikbaar maakt.

## Berichtprotocol [#message-protocol]

| Tag | Naam | Afzender en ontvangers | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Van de speler die de prop heeft gespawnd naar iedereen of naar één aanvrager | Geworpen getal als `int` |
| 2 | `MSG_REQUEST` | Van een andere speler naar de speler die de prop heeft gespawnd | Geen |

## Zeggenschap over de worp [#why-the-spawner-decides]

De prop is in de scène van elke speler aanwezig, maar alleen de speler die de prop heeft gespawnd mag de toestand ervan wijzigen. Als elke client zelf zou gooien, zou iedereen een ander getal zien. Door alleen die ene speler te laten gooien en de uitkomst te versturen, ziet iedereen hetzelfde. Controle van de afzender bij ontvangst voorkomt dat andere spelers een worp vervalsen. Het spel vult de afzender van het bericht zelf in, onafhankelijk van de inhoud van het bericht. Daardoor is de afzender betrouwbaar.

## Synchronisatie voor spelers die later aansluiten [#late-viewers]

Als een speler na een worp bij de instantie aansluit, laadt die de prop later dan de speler die de prop heeft gespawnd. De uitkomst is dus verstuurd voordat de nieuwe kopie bestond. De nieuwe client vraagt zelf de uitkomst op, zodat de afzender niet hoeft in te schatten wanneer die client klaar is. In `Start` stuurt een kopie op een andere client `MSG_REQUEST` naar het netwerk-ID van de speler die de prop heeft gespawnd. Die stuurt `MSG_RESULT` alleen terug naar de aanvrager. Omdat de kopie van de aanvrager het verzoek zelf verstuurt, kan het verzoek pas aankomen zodra die kopie draait.

## Beschikbare contenttypen [#where-it-works]

Het script is geschreven voor een prop. Het gebruikt geen functies die uitsluitend in werelden beschikbaar zijn, zodat het ook in een wereld bouwt en draait. Daar geeft `WasmUtils.GetOwnerContext()` echter `Any` terug, is `IsSpawner()` op elke client onwaar en kan niemand gooien zolang de controle op de speler die de prop heeft gespawnd niet is vervangen door een eigen regeling die bepaalt welke speler de toestand mag wijzigen, zoals in [06: Gesynchroniseerde teller](../06-networked-counter.md). Op een avatar werkt het script niet in de huidige build van het spel ([Voorbeelden voor avatars](../avatar/index.md)). Op een prop draait het alleen voor spelers bij wie het contentfilter Scripts de scripts van de prop toestaat, standaard de speler die de prop heeft gespawnd en diens vrienden. Alle andere spelers zien de dobbelsteen zonder script en zien nooit een worp.

## Test [#test-it]

Build & Test spawnt in de huidige build van het spel geen props (ChilloutVR toont "Loading local test prop", maar er verschijnt niets). Upload de prop daarom. Om te controleren of het gooien werkt, is het voldoende om de prop op de eigen client te spawnen. Betreed voor de synchronisatietest dezelfde instantie met een tweede client waarvan de speler bevriend is met de eerste speler, of waarvan het filter Scripts voor props op Show staat. Anders heeft die client geen kopie van het script.

1. Spawn de dobbelsteen op de eerste client en gooi. Beide clients tonen hetzelfde getal.
2. Gooi vanaf de tweede client. De statusregel toont "only the spawner can roll" en er verandert niets.
3. Laat de tweede client opnieuw aansluiten. De kopie toont direct na het laden de laatst geworpen waarde.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Controleer met `WasmUtils.GetOwnerContext()` of de lokale speler de prop heeft gespawnd en vergelijk bij elk ontvangen `MSG_RESULT` de afzender met `Prop.GetCurrentProp().GetSpawner()`. Als deze controle ontbreekt bij een bericht dat de toestand wijzigt, kunnen andere spelers de toestand wijzigen. Valideer ook de payload. De afhandelingsfunctie verwerpt waarden buiten `1..sides`. Voor afzonderlijke gebeurtenissen zoals worpen is `Reliable` het juiste verzendtype. Een speler bepaalt wanneer er wordt gegooid, dus verstuur één bericht per worp en geen bericht bij elke `Update`. Adresseer het antwoord op een verzoek met `new short[] { sender.GetNetworkId() }`, zodat alleen de aanvrager het ontvangt.

`Prop.Destroy()` werkt alleen op de client van de speler die de prop heeft gespawnd. Op de client van een andere speler leidt de aanroep tot een uitzondering.

Let op de grenzen van `Random.Range`. De overload voor gehele getallen omvat `min` en sluit `max` uit, waardoor `Random.Range(1, 7)` waarden van 1 tot en met 6 teruggeeft. Daarom gebruikt het voorbeeld `sides + 1`.

## Scriptvalidator [#validator]

Plak het script in de [scriptvalidator](../../validator.mdx) en selecteer de context Prop. Het script gebruikt geen functies die uitsluitend in werelden beschikbaar zijn en doorstaat de controle dus ook met World.

## Mogelijke uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Meerdere dobbelstenen | Gooi met N dobbelstenen en verstuur de uitkomsten als een `byte[]`. `BufferWriter.Write(byte[])` voegt automatisch de lengte toe. |
| Fysieke dobbelsteen | Vervang de worp via een klik door een fysieke dobbelsteen en lees de waarde op de bovenzijde uit zodra deze stilligt. |
| Dobbelanimatie | Laat de getallen in het label 200 ms lang wisselen voordat de uitkomst verschijnt. |
| Eerdere worpen | Bewaar de laatste 10 uitkomsten in een ringbuffer en toon ze in een tweede label. |

## Volledige broncode [#full-source]

Het script is bedoeld voor een prop en is ook te downloaden als [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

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

## Verwante onderwerpen [#related]

[Voorbeelden voor props](/wasm/examples/prop/) biedt een overzicht van de mogelijkheden, [Gebeurtenissen](../../events.md#prop-events) bevat de signaturen van propgebeurtenissen en [Netwerkcommunicatie](../../networking.md) beschrijft `SendType` en het adresseren van berichten in detail.
