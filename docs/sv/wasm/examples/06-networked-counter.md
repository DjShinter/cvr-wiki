---
title: "06: Nätverkssynkroniserad räknare"
description: "Gemensam räknare för alla i en instans där spelaren med lägst nätverks-ID har skrivrätt och skickar Reliable-uppdateringar packade med BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Exemplet bygger vidare på klickräknaren genom att dela värdet med alla i instansen. En enda spelare har skrivrätt, ändrar `count` och skickar det till alla, medan övriga klienter tillämpar uppdateringarna från den spelaren. Exemplet använder `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` och `BufferReader` samt visar hur skrivrätten överlåts när spelaren med skrivrätt lämnar instansen. Skriptet är skrivet för världar.

## Scenkonfiguration [#scene-setup]

Konfigurera scenen som i [02: Klickräknare](02-click-counter.md), med en Canvas i världskoordinater, en eller två Button-komponenter och en `TextMeshProUGUI` som visar värdet. Lägg till komponenten `NetworkedCounter` i stället för `ClickCounter`. Dra textkomponenten till `Display` och koppla knapparna till `OnClicked` och `OnResetClicked`.

## Kod [#code]

Det här skriptet är avsett för världar. Det fungerar även på props.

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

Skriptet finns även att ladda ned som [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Tilldelning av skrivrätt [#the-authority-pattern]

Två vanliga fel i nätverksskript uppstår när alla ändrar tillståndet samtidigt, så att ändringarna krockar och klienternas tillstånd börjar skilja sig åt, och när klienter utan skrivrätt skickar uppdateringar som andra klienter accepterar.

Skriptet undviker båda felen genom att ge en enda spelare skrivrätt. `Networking.GetInstanceOwner()` kan verka som ett naturligt val, men i den aktuella spelbuilden returnerar metoden ingen verklig spelare. En jämförelse med `LocalPlayer.PlayerObject` är därför aldrig sann på någon klient. Varje klient avgör i stället själv vem som har skrivrätt. `GetAuthority` går igenom `Player.GetAllPlayers()` (alla andra spelare samt den lokala spelaren) och returnerar spelaren med lägst nätverks-ID. Servern tilldelar nätverks-ID:n som är desamma på alla klienter, så varje klient väljer samma spelare utan att något meddelande behöver skickas. Ordningen i listan skiljer sig mellan klienterna, vilket är anledningen till att skriptet jämför ID:n i stället för att välja den första posten.

Fyra delar av koden är beroende av skrivrätten.

1. Begränsa lokala skrivningar. `OnClicked` och `OnResetClicked` avslutas direkt om `IsAuthority()` är falskt, så klick på övriga klienter får ingen effekt.
2. Kontrollera inkommande meddelanden. `HandleMessage` kasserar alla meddelanden där `sender` skiljer sig från `GetAuthority()`. Spelet fyller självt i `sender`, så en klient kan inte utge sig för att vara en annan.
3. Skicka värdet till nya spelare. `OnPlayerJoined` körs på varje klient när någon ansluter (även på den anslutande spelarens egen klient), och spelaren med skrivrätt skickar räknarens aktuella värde så att den nya spelaren får det.
4. Synkronisera på nytt vid överlåtelse. `OnPlayerLeft` anropar `IsAuthority(player)` med spelaren som lämnar som `ignore`, eftersom den spelaren fortfarande kan finnas i listan medan händelsen hanteras. Klienten som tar över skrivrätten skickar genast sitt räknarvärde så att alla får samma värde.

## Paketering av meddelandet [#packing-the-message]

Meddelandet består av en byte som anger meddelandetypen, följd av räknarvärdet.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` skriver värden av primitiva typer till en bytebuffert som lånas från en gemensam pool, och deklarationen `using var` lämnar tillbaka bufferten när meddelandet har skickats. `Networking.SendMessage(BufferWriter, ...)` skickar bara de byte som hittills skrivits. Hos mottagaren läser `BufferReader` tillbaka värdena i samma ordning från den `Span<byte>` som händelsehanteraren tar emot. Läsning förbi slutet kastar `IndexOutOfRangeException`. [BufferReader och BufferWriter](../api/buffer-reader-writer.md) beskriver formatet.

Den byte som anger meddelandetypen gör att protokollet kan utökas utan att äldre kod slutar fungera. Senare meddelandetyper kan använda `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` och så vidare, eftersom händelsehanteraren ignorerar okända typvärden.

## Val av sändningstyp [#choosing-a-send-type]

Knapptryckningar är enskilda händelser, så skriptet anger `SendType.Reliable` för att alla klienter ska få varje uppdatering i rätt ordning. Om argumentet utelämnas använder `SendMessage` sändningstypen `SendType.Unreliable`. För kontinuerliga dataströmmar, till exempel en position per bildruta, passar `Unreliable` eller `UnreliableSequenced`.

## Gränser [#limits]

Alla skript i en värld, eller i ett och samma spawnade exemplar av en prop, delar en sändningsbudget på cirka 8 KB per sekund med sändningstoppar på upp till 32 KB. Meddelanden som är större än 8113 byte kasseras utan felmeddelande. Avsändaren får inte sitt eget meddelande om inte `loopback: true` anges. [Nätverk](../networking.md) beskriver gränserna och reglerna för hur mottagare anges.

## Innehållstyper [#where-it-works]

Både världar och props kan använda `Networking`. På en prop kommunicerar varje klients kopia av samma spawnade prop med de övriga kopiorna. På en avatar når meddelandena från spelaren som bär avataren aldrig de andra spelarna i den aktuella spelbuilden ([Exempel för avatarer](avatar/index.md)).

## Testning [#test-it]

Build & Test läser bara in världen på den lokala klienten. Ladda därför upp världen och anslut till samma instans från två klienter (med en annan spelare eller ett andra konto).

1. Klicka på båda klienterna. Bara den ena, den med skrivrätt, ändrar värdet, och båda textkomponenterna visar samma värde.
2. Låt en tredje spelare ansluta, eller anslut igen med den andra klienten. Den anslutande spelarens textkomponent visar genast det aktuella räknarvärdet.
3. Låt spelaren med skrivrätt lämna instansen. Den kvarvarande klienten tar över skrivrätten, behåller räknarvärdet och kan nu ändra det med sina klick.

Om textkomponenterna visar olika värden, leta efter undantag i `HandleMessage` i respektive klients spellogg ([Spelloggar](/logs/)).

## Utökningar [#extending-it]

Med en räknare per spelare behövs ingen särskild spelare med skrivrätt. Byt till en `Dictionary<short, int>` där `Player.GetNetworkId()` ger nyckeln och låt varje spelare skicka sitt eget värde.

Skriptet skickar till alla när någon ansluter, vilket kräver lite nätverkstrafik för ett enda heltal. Om tillståndet tar mer plats kan spelaren med skrivrätt skicka `MSG_COUNT` enbart till `new short[] { player.GetNetworkId() }` i `OnPlayerJoined(Player player)`. Den anslutande spelarens värld kan fortfarande hålla på att läsas in då, så en mer tillförlitlig variant är att låta den nya klienten begära värdet från sitt eget `Start`.

Om spelarna klickar snabbt kan ett tidsfilter med `Time.time` minska antalet meddelanden från täta klick. För att låta alla klicka kan övriga klienter skicka en begäran om att registrera ett klick till spelaren med skrivrätt, som räknar klicket och skickar resultatet.

[Händelser](../events.md) beskriver `OnPlayerJoined`, `OnPlayerLeft` och delegaten `Networking.OnReceiveMessage`, och [Nätverk](../networking.md) förklarar skrivrätten närmare.
