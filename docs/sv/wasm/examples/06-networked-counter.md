---
title: "06: Nätverkssynkroniserad räknare"
description: En räknare som delas av alla i instansen. Spelaren med lägst nätverks-ID bestämmer värdet och skickar Reliable-uppdateringar som packas med BufferWriter och läses med BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Det här exemplet bygger vidare på klickräknaren och delar värdet med alla i instansen. En enda spelare har skrivrätt. Den spelaren ändrar `count` och sänder ut värdet, och de andra klienterna använder de `Reliable`-uppdateringar de får från spelaren. Skriptet använder `Networking.SendMessage` och `Networking.OnReceiveMessage`, packar och läser data med `BufferWriter` / `BufferReader` och överlåter skrivrätten med `OnPlayerLeft`.

## Förbered scenen (världskontext)

Förbered scenen som i [02: Klickräknare](02-click-counter.md), med en Canvas, en eller två Button-komponenter och en `TextMeshProUGUI` som visar värdet. Koppla knapparna till `OnClicked` och `OnResetClicked` och lägg till komponenten `NetworkedCounter` i stället för `ClickCounter`.

## Kod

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

Källfilen är `examples/06_NetworkedCounter.cs`.

## Så fungerar skrivrätten

Två särskilt besvärliga fel kan uppstå i nätverksskript. Om alla ändrar tillståndet kan ändringarna krocka, klienterna få olika värden eller den sista skrivningen vinna av ren slump. Klienter utan skrivrätt kan också sända ovidkommande uppdateringar som andra klienter godtar.

Skriptet undviker båda problemen genom att bara låta en spelare skriva. `Networking.GetInstanceOwner()` verkar vara ett naturligt val, men i det aktuella spelbygget är metoden en platshållare som aldrig returnerar en verklig spelare. Jämförelsen med `LocalPlayer.PlayerObject` blir därför aldrig sann. Varje klient räknar i stället själv ut vem som har skrivrätt. `GetAuthority` går igenom `Player.GetAllPlayers()` (fjärrspelarna och du) och returnerar spelaren med lägst nätverks-ID. Servern tilldelar samma nätverks-ID på alla klienter, så alla väljer samma spelare utan att skicka ett meddelande. Ordningen i listan kan däremot skilja sig mellan klienter, så skriptet jämför ID:n.

Fyra delar av koden använder skrivrätten.

1. Lokala skrivningar kontrolleras. `OnClicked` och `OnResetClicked` avslutas direkt om `IsAuthority()` är falskt, så klick på andra klienter får ingen effekt.
2. Inkommande meddelanden kontrolleras. `HandleMessage` ignorerar alla meddelanden där `sender` skiljer sig från `GetAuthority()`.
3. Spelare som ansluter får värdet. I `OnPlayerJoined` sänder spelaren med skrivrätt ut räknarens aktuella värde så att den som precis anslöt får det.
4. Vid ett byte synkroniseras värdet på nytt. `OnPlayerLeft` anropar `IsAuthority(player)` med spelaren som lämnar som `ignore`, eftersom spelaren fortfarande kan finnas i listan medan händelsen körs. Klienten som tar över skrivrätten sänder genast ut sitt värde så att alla får samma värde.

## Serialisering med BufferWriter och BufferReader

Meddelandet har följande överföringsformat.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` lånar sin underliggande array ur den gemensamma arraypoolen. Deklarationen `using var` gör att arrayen lämnas tillbaka efter att meddelandet har skickats. `Networking.SendMessage(BufferWriter, ...)` skickar bara de byte som har skrivits (`writer.Span`). Hos mottagaren läser `BufferReader`, en `ref struct`, direkt från den `Span<byte>` som värden lämnar över, utan att kopiera data. [Läsa och skriva buffertar](../api/buffer-reader-writer.md) beskriver hur data packas.

Den byte som anger meddelandetypen gör att du kan utöka protokollet utan att äldre kod slutar kunna läsa det. Nya meddelanden kan använda `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` och så vidare. Händelsehanteraren ignorerar okända typvärden.

## Välj sändningstyp

Varje knapptryckning är en enskild händelse. Med `SendType.Reliable` får alla klienter alla uppdateringar i ordning. För kontinuerliga strömmar, som en position per bildruta, använder du i stället `SendType.Unreliable` eller `SendType.UnreliableSequenced`.

## Behörighetsmodell

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` och `LocalPlayer.PlayerObject` gör ingen åtkomstkontroll och har bindningar för världar och props. Mängden utgående trafik begränsas per VM. [Nätverk](../networking.md) beskriver gränserna, sändningstyperna och hur du anger mottagare.

## Bygg vidare

Med en räknare per spelare behövs ingen gemensam skrivrätt. Byt till en `Dictionary<short, int>` med `Player.GetNetworkId()` som nyckel och låt varje spelare sända ut sitt eget värde.

Skriptet sänder till alla när någon ansluter. Det kostar lite för ett enda heltal. Om tillståndet tar mer plats kan du låta spelaren med skrivrätt skicka `MSG_COUNT` enbart till `new short[] { player.GetNetworkId() }` i `OnPlayerJoined(Player player)`. Världen kan fortfarande hålla på att laddas hos den som ansluter. En säkrare lösning är att låta den klienten begära värdet från sitt eget `Start`.

Om spelarna klickar snabbt kan du använda `Time.time` för att slå ihop täta klick och skicka färre meddelanden. För ett gränssnitt som visar ändringen direkt kan du låta andra klienter skicka en begäran om att räkna deras klick. Spelaren med skrivrätt räknar klicket och sänder ut resultatet.

[Händelser](../events.md) beskriver `OnPlayerJoined`, `OnPlayerLeft` och delegaten `Networking.OnReceiveMessage`. [Nätverk](../networking.md) går närmare in på hur skrivrätten fungerar.
