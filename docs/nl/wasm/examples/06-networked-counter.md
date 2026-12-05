---
title: "06: Gesynchroniseerde teller"
description: Een teller die iedereen in een instantie deelt. De speler met het laagste netwerk-ID beheert de teller en verstuurt Reliable-updates die met BufferWriter en BufferReader worden geschreven en gelezen.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Dit voorbeeld deelt de waarde van de klikteller met iedereen in de instantie. Eén speler beheert de teller, wijzigt `count` en stuurt de waarde rond. Alle andere clients nemen de `Reliable`-updates van die speler over. Het script gebruikt `Networking.SendMessage` en `Networking.OnReceiveMessage` voor de berichten, `BufferWriter` en `BufferReader` voor de byte-indeling en `OnPlayerLeft` om het beheer over te dragen.

## Scène instellen (wereldcontext)

Stel de scène in zoals bij [02: Klikteller](02-click-counter.md), met een Canvas, een of twee Button-componenten en een `TextMeshProUGUI` voor de weergave. Koppel de knoppen aan `OnClicked` en `OnResetClicked`. Voeg de component `NetworkedCounter` toe op de plek waar je in dat voorbeeld `ClickCounter` gebruikte.

## Code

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

Het bronbestand is `examples/06_NetworkedCounter.cs`.

## Eén speler beheert de teller

Als meerdere spelers tegelijk de teller wijzigen, kunnen updates botsen, kunnen clients uiteenlopende waarden krijgen of kan de laatste schrijfactie een eerdere wijziging overschrijven. Een ander lastig probleem ontstaat als andere clients zomaar updates kunnen versturen en ontvangers die ook overnemen.

Daarom mag in dit script maar één speler de teller wijzigen. In de huidige build is `Networking.GetInstanceOwner()` een placeholder die geen echte speler teruggeeft. Een vergelijking met `LocalPlayer.PlayerObject` is dus op elke client onwaar. Elke client bepaalt zelf wie de teller beheert. `GetAuthority` doorloopt `Player.GetAllPlayers()` (alle andere spelers plus jijzelf) en kiest de speler met het laagste netwerk-ID. De server wijst de netwerk-ID's toe en ze zijn op alle clients gelijk. Zo kiezen alle clients dezelfde speler zonder een bericht te versturen. De volgorde van de lijst kan per client verschillen, dus het script vergelijkt de ID's om de speler te kiezen.

Vier delen van het script gebruiken die keuze.

1. Alleen de beheerder kan lokaal schrijven. `OnClicked` en `OnResetClicked` stoppen meteen als `IsAuthority()` onwaar is. Op andere clients doet een klik dus niets.
2. De ontvanger controleert berichten. `HandleMessage` negeert elk bericht waarvan de `sender` verschilt van `GetAuthority()`.
3. Nieuwe spelers krijgen de waarde. In `OnPlayerJoined` stuurt de beheerder de huidige tellerstand rond, zodat ook de nieuwe speler die ontvangt.
4. Bij de overdracht synchroniseert de teller opnieuw. `OnPlayerLeft` roept `IsAuthority(player)` aan met de vertrekkende speler als `ignore`, omdat die tijdens de gebeurtenis nog in de lijst kan staan. De client die het beheer overneemt stuurt zijn waarde meteen rond, zodat alle clients weer dezelfde tellerstand hebben.

## Serialisatie met BufferWriter en BufferReader

Het bericht heeft deze byte-indeling.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` leent de onderliggende array uit de gedeelde arraypool. De declaratie met `using var` zorgt dat de array na het versturen teruggaat naar de pool. `Networking.SendMessage(BufferWriter, ...)` verstuurt alleen de bytes die al zijn geschreven (`writer.Span`). Bij de ontvanger leest `BufferReader`, een `ref struct`, rechtstreeks uit de `Span<byte>` die de host doorgeeft, zonder kopie. [BufferReader en BufferWriter](../api/buffer-reader-writer.md) beschrijft de byte-indeling.

Met de tagbyte kun je het protocol uitbreiden terwijl bestaande parsers blijven werken. Voor nieuwe berichten kun je bijvoorbeeld `MSG_RESET = 2` en `MSG_SNAPSHOT = 3` definiëren. De handler slaat onbekende tags over.

## Verzendtype kiezen

Knopklikken zijn afzonderlijke gebeurtenissen. Met `SendType.Reliable` ontvangt elke client alle updates in volgorde. Gebruik voor een doorlopende stroom, zoals de positie per frame, `SendType.Unreliable` of `SendType.UnreliableSequenced`.

## Rechtenmodel

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` en `LocalPlayer.PlayerObject` voeren geen toegangscontrole uit en hebben bindings voor werelden en props. Uitgaand verkeer heeft een snelheidslimiet per VM. In [Netwerkcommunicatie](../networking.md) vind je de limieten, verzendtypen en manieren om ontvangers te adresseren.

## Het voorbeeld uitbreiden

Met een teller per speler heb je geen beheerder nodig. Gebruik een `Dictionary<short, int>` met `Player.GetNetworkId()` als sleutel en laat elke speler zijn eigen waarde rondsturen.

Als iemand zich bij de instantie voegt, stuurt het script de stand naar iedereen. Voor één geheel getal kost dat weinig. Bij een grotere hoeveelheid gegevens kun je de beheerder in `OnPlayerJoined(Player player)` het bericht `MSG_COUNT` alleen naar `new short[] { player.GetNetworkId() }` laten sturen. De wereld kan bij de nieuwe speler dan nog aan het laden zijn. Het is betrouwbaarder om de nieuwe client de waarde vanuit zijn eigen `Start` te laten opvragen.

Als spelers snel achter elkaar klikken, gebruik dan `Time.time` om die klikken in minder berichten te bundelen. Voor een optimistische UI kun je andere clients hun klik meteen laten tonen en een verzoek naar de beheerder laten sturen. Die verwerkt de klik en stuurt het resultaat rond.

[Gebeurtenissen](../events.md) beschrijft `OnPlayerJoined`, `OnPlayerLeft` en de delegate `Networking.OnReceiveMessage`. [Netwerkcommunicatie](../networking.md) gaat dieper in op het beheer door één speler.
