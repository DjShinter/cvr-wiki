---
title: "06: Gesynchroniseerde teller"
description: De tellerstand is voor iedereen in de instantie gelijk doordat de speler met het laagste netwerk-ID Reliable-updates verstuurt die de scripts met BufferWriter en BufferReader schrijven en uitlezen.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Deze variant op de klikteller deelt de tellerstand met alle spelers in de instantie. Eén speler bepaalt de stand door `count` te wijzigen en de nieuwe waarde rond te sturen, waarna de overige clients de `Reliable`-updates van die speler toepassen. Het voorbeeld gebruikt `Networking.SendMessage` en `Networking.OnReceiveMessage` om berichten te versturen en te ontvangen, `BufferWriter` en `BufferReader` om de berichtgegevens te schrijven en uit te lezen, en `OnPlayerLeft` om het beheer van de teller over te dragen.

## Scèneconfiguratie (wereldcontext) [#scene-setup-world-context]

Richt de scène in zoals in [02: Klikteller](02-click-counter.md), met een Canvas, een of twee Button-componenten en een `TextMeshProUGUI` voor de tellerweergave. Koppel de knoppen aan `OnClicked` en `OnResetClicked` en voeg de component `NetworkedCounter` toe in plaats van `ClickCounter`.

## Code [#code]

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

De code staat in `examples/06_NetworkedCounter.cs`.

## Beheer van de teller door één speler [#the-authority-pattern]

Twee problemen zijn bij netwerkscripts bijzonder lastig op te lossen. Als meerdere spelers de gedeelde toestand wijzigen, kunnen updates botsen, kunnen clients verschillende waarden krijgen of kan de laatste schrijfactie een eerdere wijziging overschrijven. Daarnaast kunnen clients die de toestand niet mogen bepalen toch berichten rondsturen die de ontvangers vervolgens overnemen.

Het script voorkomt beide problemen door slechts één speler de tellerstand te laten wijzigen. `Networking.GetInstanceOwner()` lijkt daarvoor een voor de hand liggende keuze, maar geeft in de huidige build als placeholder geen echte speler terug, zodat een vergelijking met `LocalPlayer.PlayerObject` op geen enkele client slaagt. Elke client bepaalt daarom zelf welke speler de teller beheert. Daarvoor doorloopt `GetAuthority` de lijst uit `Player.GetAllPlayers()`, met zowel de lokale speler als alle andere spelers, en kiest de speler met het laagste netwerk-ID. Omdat de server de netwerk-ID's toewijst en die overal gelijk zijn, komen alle clients zonder netwerkbericht bij dezelfde speler uit. De lijstvolgorde kan per client verschillen, dus het script vergelijkt de ID's in plaats van de eerste speler uit de lijst te nemen.

Op vier plaatsen in het script speelt die keuze een rol.

1. `OnClicked` en `OnResetClicked` breken de afhandeling direct af als `IsAuthority()` onwaar is, zodat een klik op een andere client de tellerstand niet wijzigt.
2. `HandleMessage` controleert binnenkomende berichten en negeert elk bericht waarvan de `sender` niet overeenkomt met `GetAuthority()`.
3. In `OnPlayerJoined` stuurt de speler die de teller beheert de huidige stand rond, zodat ook de speler die net is aangesloten de stand ontvangt.
4. Bij vertrek roept `OnPlayerLeft` de methode `IsAuthority(player)` aan met de vertrekkende speler als `ignore`, omdat die speler tijdens de afhandeling nog in de lijst kan staan. De client die het beheer overneemt, stuurt meteen zijn tellerstand rond, zodat alle clients weer dezelfde waarde hebben.

## Serialisatie met BufferWriter en BufferReader [#serialization-with-bufferwriter-and-bufferreader]

De byte-indeling van het netwerkbericht ziet er als volgt uit.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` haalt de onderliggende array uit de gedeelde arraypool. De declaratie met `using var` zorgt ervoor dat de array na het versturen teruggaat naar de pool. `Networking.SendMessage(BufferWriter, ...)` verstuurt alleen de bytes die tot dan toe zijn geschreven (`writer.Span`). Aan de ontvangende kant leest `BufferReader`, een `ref struct`, rechtstreeks uit de `Span<byte>` van de host zonder de bytes te kopiëren. De specificatie van die indeling staat in [BufferReader en BufferWriter](../api/buffer-reader-writer.md).

Met de tagbyte kan het protocol worden uitgebreid terwijl bestaande parsers blijven werken. Aan latere berichten kunnen tags als `MSG_RESET = 2` en `MSG_SNAPSHOT = 3` worden toegekend, want de afhandelingsfunctie negeert onbekende tags.

## Keuze van het verzendtype [#sendtype-choice]

Omdat elke druk op een knop een afzonderlijke gebeurtenis is, gebruikt het script `SendType.Reliable` om alle updates in de juiste volgorde bij elke client af te leveren. Gebruik voor een doorlopende gegevensstroom, zoals een positie die elk frame wordt verstuurd, `SendType.Unreliable` of `SendType.UnreliableSequenced`.

## Rechtenmodel [#permission-model]

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` en `LocalPlayer.PlayerObject` zijn beschikbaar via bindings voor werelden en props en voeren geen toegangscontrole uit. Voor uitgaand verkeer geldt een limiet per VM. [Netwerkcommunicatie](../networking.md) beschrijft de limieten, de verzendtypen en de manieren om ontvangers aan te wijzen.

## Mogelijke uitbreidingen [#extending-it]

Bij een aparte teller per speler hoeft niemand een gedeelde stand te beheren. Gebruik een `Dictionary<short, int>` met `Player.GetNetworkId()` als sleutel en laat elke speler de eigen tellerstand rondsturen.

Wanneer een speler aansluit, stuurt het script de tellerstand naar iedereen. Voor één geheel getal kost dat weinig. Laat bij een grotere hoeveelheid gegevens de speler die de teller beheert in `OnPlayerJoined(Player player)` het bericht `MSG_COUNT` alleen versturen naar `new short[] { player.GetNetworkId() }`. Omdat de wereld bij de nieuwe speler op dat moment nog aan het laden kan zijn, is het betrouwbaarder als diens client de waarde vanuit de eigen `Start` opvraagt.

Bundel bij snel opeenvolgende klikken de updates op basis van `Time.time`, zodat er minder berichten nodig zijn. Laat voor een optimistische UI andere clients meteen op een klik reageren en een verzoek sturen naar de speler die de teller beheert, zodat die de klik kan verwerken en het resultaat kan rondsturen.

In [Gebeurtenissen](../events.md) staan `OnPlayerJoined`, `OnPlayerLeft` en de delegate `Networking.OnReceiveMessage` beschreven. [Netwerkcommunicatie](../networking.md) gaat dieper in op het beheer van een gedeelde toestand door één speler.
