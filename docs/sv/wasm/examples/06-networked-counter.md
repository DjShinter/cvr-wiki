---
title: "06: Nätverkssynkroniserad räknare"
description: En gemensam räknare för alla i instansen, där spelaren med lägst nätverks-ID har skrivrätt och skickar Reliable-uppdateringar som packas med BufferWriter och läses med BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Det här exemplet bygger vidare på klickräknaren genom att synkronisera värdet för alla i instansen. En enda spelare har skrivrätt och kan ändra `count` och sända ut det nya värdet. De andra klienterna uppdaterar sina räknare när de får ett meddelande av typen `Reliable` från den spelaren. Skriptet skickar och tar emot meddelanden via `Networking.SendMessage` och `Networking.OnReceiveMessage`, använder `BufferWriter` och `BufferReader` för att packa och läsa meddelandedata och överlåter skrivrätten via `OnPlayerLeft`.

## Scenkonfiguration (världskontext) [#scene-setup-world-context]

Utgå från scenen i [02: Klickräknare](02-click-counter.md) med en Canvas-komponent, en eller två Button-komponenter och en komponent av typen `TextMeshProUGUI` som visar värdet. Koppla knapparna till `OnClicked` och `OnResetClicked` och lägg till komponenten `NetworkedCounter` där det tidigare exemplet använder `ClickCounter`.

## Kod [#code]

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

Källkoden finns i `examples/06_NetworkedCounter.cs`.

## Tilldelning och överlåtelse av skrivrätt [#the-authority-pattern]

Två av de svåraste felen i nätverksskript gäller vem som får ändra det gemensamma tillståndet. Om alla skriver till samma tillstånd kan ändringarna krocka, klienterna hamna i olika tillstånd eller utfallet bero på vilken skrivning som råkar komma sist. Ett annat fel uppstår när klienter utan skrivrätt sänder ut ovidkommande meddelanden som andra klienter godtar.

Skriptet undviker båda felen genom att ge en enda spelare skrivrätt. `Networking.GetInstanceOwner()` kan verka som ett naturligt sätt att välja den spelaren, men i den aktuella spelbuilden fungerar metoden som en platshållare och returnerar ingen verklig spelare. Därför är jämförelsen med `LocalPlayer.PlayerObject` falsk på alla klienter. Varje klient avgör själv vem som har skrivrätt genom att låta `GetAuthority` gå igenom `Player.GetAllPlayers()`, som omfattar både den lokala spelaren och alla andra, och returnera spelaren med lägst nätverks-ID. Eftersom servern tilldelar varje spelare ett ID som är detsamma på alla klienter kommer alla fram till samma val utan att något meddelande behöver skickas. Listordningen kan skilja sig mellan klienterna, så skriptet jämför ID:n i stället för att välja den första posten.

Skrivrätten styr fyra delar av skriptet.

1. Både `OnClicked` och `OnResetClicked` avslutas direkt om `IsAuthority()` är falskt, så klick på klienter utan skrivrätt får ingen effekt.
2. För varje inkommande meddelande kontrollerar `HandleMessage` avsändaren och kasserar meddelandet om `sender` skiljer sig från `GetAuthority()`.
3. När en spelare ansluter sänder klienten med skrivrätt ut räknarens aktuella värde i `OnPlayerJoined`, så att även den nya klienten får det.
4. Vid en överlåtelse synkroniseras räknaren på nytt. Eftersom spelaren som lämnar fortfarande kan finnas kvar i listan när händelsen hanteras anropar `OnPlayerLeft` metoden `IsAuthority(player)` med den spelaren som `ignore`. Den klient som tar över skrivrätten sänder genast ut sitt räknarvärde så att alla får samma värde.

## Serialisering med BufferWriter och BufferReader [#serialization-with-bufferwriter-and-bufferreader]

Meddelandets byte skickas i den här ordningen.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` lånar sin underliggande array ur den gemensamma arraypoolen, och med deklarationen `using var` lämnas arrayen tillbaka när meddelandet har skickats. `Networking.SendMessage(BufferWriter, ...)` skickar bara de byte som har skrivits till bufferten (`writer.Span`). Hos mottagaren läser `BufferReader`, som är en `ref struct`, direkt från den `Span<byte>` som värden lämnar över, så att inga data behöver kopieras. Överföringsformatet beskrivs i [BufferReader och BufferWriter](../api/buffer-reader-writer.md).

Den byte som anger meddelandetypen gör att protokollet kan utökas utan att befintliga läsare slutar fungera. Nya meddelandetyper kan till exempel definieras som `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` och så vidare, eftersom händelsehanteraren ignorerar okända typvärden.

## Val av sändningstyp [#sendtype-choice]

Eftersom varje knapptryckning är en enskild händelse använder skriptet `SendType.Reliable`, så att alla klienter får varje uppdatering i rätt ordning. För en kontinuerlig dataström, till exempel en position som skickas varje bildruta, passar `SendType.Unreliable` eller `SendType.UnreliableSequenced`.

## Behörighetsmodell [#permission-model]

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` och `LocalPlayer.PlayerObject` har bindningar för både världar och props och gör inga åtkomstkontroller. Sändningstakten begränsas per virtuell maskin (VM). Gränserna, sändningstyperna och sätten att ange mottagare beskrivs i [Nätverk](../networking.md).

## Utbyggnad av räknaren [#extending-it]

Med en räknare per spelare behövs ingen särskild spelare med skrivrätt. Värdena kan lagras i en `Dictionary<short, int>` där `Player.GetNetworkId()` ger nyckeln och varje spelare sänder ut sitt eget värde.

När en spelare ansluter sänder skriptet till alla. Eftersom meddelandet bara innehåller ett heltal blir det lite trafik. Om tillståndet tar mer plats kan klienten med skrivrätt skicka `MSG_COUNT` enbart till `new short[] { player.GetNetworkId() }` i `OnPlayerJoined(Player player)`. Den nya klienten kan fortfarande hålla på att läsa in världen då, så det är mer tillförlitligt att låta den begära värdet från sitt eget `Start`.

Om spelarna klickar snabbt kan skriptet använda `Time.time` för att slå ihop klick som ligger tätt och därmed skicka färre meddelanden. Om gränssnittet ska visa ändringen direkt kan övriga klienter skicka en begäran om att registrera klicket till klienten med skrivrätt, som räknar klicket och sänder ut resultatet.

`OnPlayerJoined`, `OnPlayerLeft` och delegaten `Networking.OnReceiveMessage` beskrivs i [Händelser](../events.md). I [Nätverk](../networking.md) finns en närmare förklaring av hur skrivrätten fungerar.
