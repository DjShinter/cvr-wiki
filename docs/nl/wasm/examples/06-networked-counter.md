---
title: "06: Gesynchroniseerde teller"
description: "Gedeelde teller voor een hele instantie: de speler met het laagste netwerk-ID bepaalt de stand en verstuurt met BufferWriter verpakte Reliable-updates."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Deze variant op de klikteller deelt de tellerstand met iedereen in de instantie. Eén speler bepaalt de stand door `count` te wijzigen en naar iedereen te versturen. Alle andere clients passen de updates van die speler toe. Het voorbeeld gebruikt `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` en `BufferReader`, en draagt het beheer van de teller over wanneer de verantwoordelijke speler vertrekt. Het script is geschreven voor een wereld.

## Scèneconfiguratie [#scene-setup]

Richt de scène in zoals in [02: Klikteller](02-click-counter.md), met een Canvas in het wereldcoördinatenstelsel, een of twee Button-componenten en een `TextMeshProUGUI` voor de tellerweergave. Voeg de component `NetworkedCounter` toe in plaats van `ClickCounter`. Sleep het label naar `Display` en koppel de knoppen aan `OnClicked` en `OnResetClicked`.

## Code [#code]

Dit script is bedoeld voor een wereld. Het werkt ook in een prop.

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

Het script is ook te downloaden als [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Beheer van de teller door één speler [#the-authority-pattern]

Twee veelvoorkomende fouten in netwerkscripts zijn dat iedereen de gedeelde toestand kan wijzigen, waardoor wijzigingen botsen en de toestand per client uiteen gaat lopen, en dat clients updates accepteren van spelers die de toestand niet mogen bepalen.

Het script voorkomt beide problemen door slechts één speler wijzigingen te laten aanbrengen. `Networking.GetInstanceOwner()` lijkt daarvoor een logische keuze, maar geeft in de huidige build geen echte speler terug. Een vergelijking met `LocalPlayer.PlayerObject` is daardoor op geen enkele client waar. Elke client bepaalt zelf welke speler de teller beheert. `GetAuthority` doorloopt de lijst van `Player.GetAllPlayers()` (alle andere spelers plus de lokale speler) en geeft de speler met het laagste netwerk-ID terug. De server wijst de netwerk-ID's toe en die zijn op elke client gelijk. Daardoor kiezen alle clients zonder netwerkbericht dezelfde speler. Omdat de lijstvolgorde per client verschilt, vergelijkt het script de ID's om de speler te kiezen.

Op vier plaatsen in het script speelt die keuze een rol.

1. Lokale schrijfbewerkingen worden gecontroleerd. `OnClicked` en `OnResetClicked` keren direct terug als `IsAuthority()` onwaar is, zodat een klik op een andere client niets doet.
2. Binnenkomende berichten worden gecontroleerd. `HandleMessage` negeert elk bericht waarvan de `sender` niet overeenkomt met `GetAuthority()`. Het spel vult `sender` zelf in, zodat een client zich niet als iemand anders kan voordoen.
3. Spelers die aansluiten ontvangen de waarde. `OnPlayerJoined` wordt op elke client uitgevoerd wanneer iemand aansluit (ook op de eigen client bij het aansluiten). De speler die de teller beheert stuurt de huidige stand rond, zodat de nieuwe speler die ontvangt.
4. Bij overdracht wordt opnieuw gesynchroniseerd. `OnPlayerLeft` roept `IsAuthority(player)` aan met de vertrekkende speler als `ignore`, omdat die speler tijdens de gebeurtenis nog in de lijst kan staan. De client die het beheer overneemt stuurt meteen zijn tellerstand rond, zodat alle clients die waarde krijgen.

## Samenstelling van het bericht [#packing-the-message]

Het bericht bestaat uit een tagbyte gevolgd door de tellerstand:

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` schrijft primitieve typen naar een bytebuffer die uit een gedeelde pool wordt geleend. De declaratie met `using var` geeft de buffer terug zodra het bericht is verstuurd. `Networking.SendMessage(BufferWriter, ...)` verstuurt alleen de bytes die tot dan toe zijn geschreven. Aan de ontvangende kant leest `BufferReader` de waarden in dezelfde volgorde terug uit de `Span<byte>` die de afhandelingsfunctie ontvangt. Bij lezen voorbij het einde treedt `IndexOutOfRangeException` op. [BufferReader en BufferWriter](../api/buffer-reader-writer.md) beschrijft de indeling.

Met de tagbyte kan het protocol worden uitgebreid terwijl bestaande code blijft werken. Latere berichten kunnen `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` enzovoort gebruiken, omdat de afhandelingsfunctie onbekende tags negeert.

## Keuze van het verzendtype [#choosing-a-send-type]

Elke druk op een knop is een afzonderlijke gebeurtenis. Daarom gebruikt het script `SendType.Reliable` om alle updates in de juiste volgorde bij elke client af te leveren. Zonder dat argument gebruikt `SendMessage` standaard `SendType.Unreliable`. Voor doorlopende gegevensstromen, zoals een positie elk frame, is `Unreliable` of `UnreliableSequenced` geschikt.

## Limieten [#limits]

Alle scripts in de wereld, of in één gespawnd exemplaar van een prop, delen een budget voor uitgaand verkeer van ongeveer 8 KB per seconde met pieken tot 32 KB. Berichten groter dan 8113 bytes worden zonder foutmelding genegeerd. De afzender ontvangt het eigen bericht alleen als `loopback: true` wordt meegegeven. [Netwerkcommunicatie](../networking.md) beschrijft de limieten en de regels voor het aanwijzen van ontvangers.

## Ondersteunde contenttypen [#where-it-works]

Werelden en props kunnen beide `Networking` gebruiken. Bij een prop communiceert elke kopie van dezelfde gespawnde prop met de andere kopieën. In een avatar bereiken berichten van de speler die de avatar draagt in de huidige build nooit de andere spelers ([Voorbeelden voor avatars](avatar/index.md)).

## Testprocedure [#test-it]

Build & Test laadt de wereld alleen op de lokale client. Upload daarom de wereld en sluit vanuit twee clients aan bij dezelfde instantie (met een andere speler of een tweede account).

1. Klik op beide clients. Alleen op de client van de speler die de teller beheert verandert het getal door de klik, en beide labels tonen dezelfde waarde.
2. Laat een derde speler aansluiten, of sluit opnieuw aan met de tweede client. Het label van de nieuwe speler toont meteen de huidige stand.
3. Laat de speler die de teller beheert vertrekken. De overblijvende client neemt het beheer over, behoudt de stand en reageert nu op klikken.

Als de labels verschillen, controleer dan op elke client het logbestand van het spel ([Logbestanden van het spel](/logs/)) op uitzonderingen in `HandleMessage`.

## Mogelijke uitbreidingen [#extending-it]

Bij afzonderlijke tellers per speler hoeft geen speler een gedeelde stand te beheren. Gebruik een `Dictionary<short, int>` met `Player.GetNetworkId()` als sleutel en laat elke speler de eigen tellerstand versturen.

Wanneer iemand aansluit, stuurt het script de waarde naar iedereen. Voor één geheel getal kost dat weinig. Laat bij een grotere hoeveelheid gedeelde gegevens de speler die de teller beheert `MSG_COUNT` in `OnPlayerJoined(Player player)` alleen versturen naar `new short[] { player.GetNetworkId() }`. De wereld kan op dat moment bij de nieuwe speler nog aan het laden zijn. Het is daarom betrouwbaarder als de nieuwe speler de waarde vanuit de eigen `Start` opvraagt.

Beperk bij snel opeenvolgende klikken met `Time.time` hoe vaak het script een update verstuurt, zodat er minder berichten nodig zijn. Laat andere clients een verzoek met de strekking "Ik heb geklikt" sturen naar de speler die de teller beheert. Die verwerkt de klik en stuurt het resultaat rond, zodat iedereen kan klikken.

[Gebeurtenissen](../events.md) beschrijft `OnPlayerJoined`, `OnPlayerLeft` en de delegate `Networking.OnReceiveMessage`. [Netwerkcommunicatie](../networking.md) gaat dieper in op het beheer van een gedeelde toestand door één speler.
