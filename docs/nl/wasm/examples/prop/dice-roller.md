---
title: "Prop: Dobbelsteen"
description: Met deze dobbelsteen gooit alleen de speler die de prop heeft gespawnd, terwijl iedereen in de instantie dezelfde uitkomst ziet.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Deze dobbelsteen met een instelbaar aantal zijden laat aan de hand van een kort script zien hoe een prop op elke client dezelfde toestand behoudt. Alleen de speler die de prop heeft gespawnd, kan gooien. Het script verstuurt de uitkomst met het verzendtype `Reliable`, en de ontvangende clients accepteren alleen berichten van die speler. Als een client de prop later laadt, vraagt die client de laatst geworpen waarde bij dezelfde speler op. Het script bepaalt met `WasmUtils.GetOwnerContext()` of de lokale speler de prop heeft gespawnd.

## Scèneconfiguratie (hoofdobject van de prop) [#scene-setup-prop-root]

Plaats de component `DiceRoller` op het GameObject dat als hoofdobject van de prop dient. Koppel een onderliggende `TextMeshProUGUI` aan `faceLabel` om de uitkomst te tonen. Wijs voor statusmeldingen desgewenst ook een TMP-tekstveld toe aan `statusLabel`.

Voeg een `Button` toe die via `OnClick ()` de methode `Roll()` aanroept, of laat een `CVRInteractable` de aanroep uitvoeren via een `MethodCall`-bewerking. Voor een aanroep vanuit een UnityEvent moet `Roll` zowel `public` zijn als het attribuut `[ExternallyVisible]` hebben. De reden voor die vereisten staat beschreven in [Omleiding van UnityEvent-aanroepen](../../unity-events-rewiring.md).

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

De code gebruikt de volledig gekwalificeerde naam `UnityEngine.Random`, omdat met `using System;` ook `System.Random` zichtbaar is.

## Berichtprotocol [#message-protocol]

| Tag | Naam | Afzender en ontvangers | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | De speler die de prop heeft gespawnd, stuurt de uitkomst naar iedereen of alleen naar de aanvrager | Geworpen getal als `int` |
| 2 | `MSG_REQUEST` | Een andere speler vraagt de uitkomst op bij de speler die de prop heeft gespawnd | Geen payload |

## Zeggenschap over de worp [#why-spawner-authoritative]

Hoewel de prop in de scène van elke speler aanwezig is, mag alleen de speler die de prop heeft gespawnd de toestand ervan wijzigen. Als elke client zelf zou gooien, zou het getal per speler kunnen verschillen. Daarom gooit alleen die ene speler en stuurt diens client de uitkomst naar iedereen. Zo toont de prop overal hetzelfde getal en voorkomt de afzendercontrole bij ontvangst dat andere spelers een worp vervalsen.

## Synchronisatie voor spelers die later aansluiten [#late-viewer-re-sync]

Wanneer een speler na een worp bij de instantie aansluit, is de uitkomst al verstuurd. Op het moment van verzending bestaat de VM van deze speler nog niet, omdat diens client de prop pas later laadt dan de client die de uitkomst verstuurt. De nieuwe client vraagt de uitkomst zelf op, zodat de afzender niet hoeft in te schatten wanneer die client klaar is. In `Start` stuurt de client van een andere speler `MSG_REQUEST` naar het netwerk-ID van de speler die de prop heeft gespawnd. Die stuurt `MSG_RESULT` alleen terug naar de aanvrager. Doordat de VM van de aanvrager zelf het verzoek verstuurt, kan het verzoek pas aankomen als die VM ook het antwoord kan ontvangen.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Gebruik `WasmUtils.GetOwnerContext()` om te bepalen of de lokale speler de prop heeft gespawnd en vergelijk bij elk ontvangen `MSG_RESULT` de afzender met `Prop.GetCurrentProp().GetSpawner()`. Zonder afzendercontrole op berichten die de toestand wijzigen, kunnen andere spelers de toestand van de prop veranderen. Valideer ook de payload, zoals de afhandelingsfunctie doet door waarden buiten `1..sides` te verwerpen. Voor afzonderlijke gebeurtenissen zoals worpen is `Reliable` het geschikte verzendtype. Verstuur de uitkomst één keer per worp op het moment dat een speler gooit, en stuur die uitkomst niet opnieuw bij elke aanroep van `Update`. Adresseer het antwoord op een verzoek met `new short[] { sender.GetNetworkId() }`, zodat alleen de aanvrager het ontvangt.

`prop.Destroy()` leidt op de client van een andere speler tot een uitzondering, omdat de methode eigenaarscontext `Self` vereist. Alleen de VM van de speler die de prop heeft gespawnd, mag de methode aanroepen.

Let bij `Random.Range` op de onder- en bovengrens. De overload voor gehele getallen telt `min` mee en laat `max` buiten het bereik, zodat `Random.Range(1, 7)` alleen waarden van 1 tot en met 6 teruggeeft. Daarom gebruikt het voorbeeld `sides + 1` als bovengrens.

## Scriptvalidator [#validator]

Plak `DiceRoller.cs` in de [scriptvalidator](../../validator.mdx) en selecteer **Prop** als context. Het script doorstaat de controle ook met **World**, omdat het geen functies gebruikt die alleen in werelden beschikbaar zijn.

## Mogelijke uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Meerdere dobbelstenen | Gooi met N dobbelstenen en verstuur de uitkomsten als een `byte[]`. Bij het schrijven van de array voegt `BufferWriter.Write(byte[])` automatisch de lengte toe aan het bericht. |
| Fysieke dobbelsteen | Vervang de worp per klik door een worp met een fysieke dobbelsteen en lees de waarde op de bovenzijde uit zodra de dobbelsteen stilligt. |
| Dobbelanimatie | Laat de getallen in het label 200 ms lang wisselen voordat de uitkomst verschijnt. |
| Eerdere worpen | Sla de laatste 10 uitkomsten op in een ringbuffer en geef ze weer in een tweede label. |

## Volledige broncode [#full-source]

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

Een overzicht van wat propscripts kunnen, staat bij [Voorbeelden voor props](/wasm/examples/prop/). De signaturen van propgebeurtenissen staan onder [Gebeurtenissen](../../events.md#prop-events). Meer over `SendType` en het adresseren van netwerkberichten staat in [Netwerkcommunicatie](../../networking.md).
