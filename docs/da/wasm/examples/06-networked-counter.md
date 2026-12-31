---
title: "06: Netværkssynkroniseret tæller"
description: "Fælles tæller for alle i en instans: spilleren med laveste netværks-id styrer tælleren og sender Reliable-opdateringer pakket med BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Dette eksempel bygger videre på kliktælleren, så alle i instansen ser den samme værdi. Den styrende spiller ændrer `count` og sender værdien til alle, mens de øvrige klienter anvender de opdateringer, de modtager fra den spiller. Eksemplet bruger `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` og `BufferReader` og viser, hvordan styringen overdrages, når den styrende spiller forlader instansen. Scriptet er skrevet til verdener.

## Sceneopsætning [#scene-setup]

Brug samme sceneopsætning som i [02: Kliktæller](02-click-counter.md), med et Canvas i World Space, en eller to Button-komponenter og en `TextMeshProUGUI` til visning af tælleren. Tilføj dog komponenten `NetworkedCounter` i stedet for `ClickCounter`. Træk tekstfeltet ind i `Display`, og tilknyt knapperne til `OnClicked` og `OnResetClicked`.

## Kode [#code]

Dette script er til verdener. Det kører også i en prop.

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

Scriptet kan også hentes som [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Valg af den styrende spiller [#the-authority-pattern]

To fejl er typiske i scripts, der synkroniserer over netværket. Når alle klienter ændrer den fælles tilstand, opstår der konflikter, og klienterne ender med forskellige værdier. Det giver også problemer, hvis klienter uden styring sender opdateringer, som de øvrige klienter accepterer.

Scriptet undgår begge fejl ved kun at lade én spiller ændre tilstanden. `Networking.GetInstanceOwner()` virker som det oplagte valg, men i det aktuelle klientbuild returnerer metoden ingen reel spiller, så en sammenligning med `LocalPlayer.PlayerObject` er aldrig sand på nogen klient. I stedet finder hver klient selv den styrende spiller. `GetAuthority` gennemgår `Player.GetAllPlayers()` (de andre spillere og den lokale spiller) og returnerer spilleren med det laveste netværks-id. Serveren tildeler netværks-id'erne, og de er ens på alle klienter, så hver klient vælger samme spiller uden at sende en besked. Rækkefølgen på listen varierer mellem klienterne, så scriptet sammenligner id'erne frem for at vælge den første spiller på listen.

Fire dele af koden afhænger af, hvem der har styringen.

1. Lokale skrivninger begrænses. `OnClicked` og `OnResetClicked` afslutter straks, hvis `IsAuthority()` er falsk, så klik på enhver anden klient ingen virkning har.
2. Indgående beskeder kontrolleres. `HandleMessage` afviser alle beskeder, hvor `sender` ikke er den spiller, som `GetAuthority()` returnerer. Spillet udfylder selv `sender`, så en klient ikke kan udgive sig for at være en anden spiller.
3. Nye spillere får værdien. `OnPlayerJoined` kører på alle klienter, når en spiller kommer ind (også på din egen klient, når du kommer ind), og den styrende spiller sender den aktuelle tællerværdi, så den nye spiller får den.
4. Ved overdragelse af styringen synkroniseres værdien igen. `OnPlayerLeft` kalder `IsAuthority(player)` med spilleren, der forlader instansen, som `ignore`, fordi spilleren stadig kan stå på listen, mens hændelsen behandles. Den klient, der overtager styringen, sender straks sin tællerværdi, så alle klienterne får samme værdi.

## Pakning af beskeden [#packing-the-message]

Beskeden består af en mærkebyte efterfulgt af tællerværdien:

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` skriver primitive typer til en bytebuffer, som den låner fra en fælles pulje. Deklarationen med `using var` leverer bufferen tilbage, når beskeden er sendt. `Networking.SendMessage(BufferWriter, ...)` sender kun de byte, der er skrevet indtil da. På modtagersiden læser `BufferReader` værdierne tilbage i samme rækkefølge fra det `Span<byte>`, som hændelsesmetoden modtager. Forsøg på at læse ud over bufferens slutning kaster `IndexOutOfRangeException`. [Bufferlæsning og -skrivning](../api/buffer-reader-writer.md) gennemgår formatet.

Mærkebyten gør det muligt at udvide protokollen, uden at eksisterende kode holder op med at fungere. Nye beskeder kan f.eks. bruge `MSG_RESET = 2` og `MSG_SNAPSHOT = 3` osv., og hændelsesmetoden ignorerer mærker, den ikke kender.

## Valg af leveringsmåde [#choosing-a-send-type]

Hvert knapklik er en særskilt hændelse, så scriptet bruger `SendType.Reliable` for at sikre, at alle klienter modtager samtlige opdateringer i rækkefølge. Hvis du udelader argumentet, bruger `SendMessage` leveringsmåden `SendType.Unreliable`. Til løbende datastrømme, f.eks. en position pr. billede, passer `Unreliable` eller `UnreliableSequenced`.

## Grænser [#limits]

Alle scripts i verdenen eller i en enkelt spawnet kopi af en prop deler et budget for udgående trafik på omkring 8 KB pr. sekund med kortvarige spidsbelastninger på op til 32 KB. Spillet kasserer beskeder på over 8113 byte uden en fejlmeddelelse. Afsenderen modtager ikke sin egen besked, medmindre du angiver `loopback: true`. [Netværk](../networking.md) gennemgår grænserne og reglerne for adressering.

## Anvendelsesområder [#where-it-works]

Både verdener og props kan bruge `Networking`. For props kommunikerer hver kopi af den samme spawnede prop med de øvrige kopier. På en avatar når spillerens beskeder aldrig frem til de andre spillere i det aktuelle klientbuild ([Eksempler på avatarkontekst](avatar/index.md)).

## Afprøvning [#test-it]

Build & Test indlæser kun verdenen på din egen klient, så upload verdenen, og gå ind i samme instans fra to klienter (med hjælp fra en anden spiller eller en anden konto).

1. Klik på begge klienter. Kun den ene, den styrende spillers klient, ændrer tallet, og begge tekstfelter viser samme værdi.
2. Lad en tredje spiller komme ind, eller gå ind igen med den anden klient. Den nye spillers tekstfelt viser straks den aktuelle tællerværdi.
3. Lad den styrende spiller forlade instansen. Den tilbageværende klient overtager styringen, beholder tællerværdien og kan nu ændre den med sine klik.

Hvis tekstfelterne viser forskellige værdier, så se efter undtagelser i `HandleMessage` i spillets log på hver klient ([Spillets log](/logs/)).

## Udvidelser [#extending-it]

Med en tæller pr. spiller behøver scriptet ingen fælles styring. Skift til en `Dictionary<short, int>` med `Player.GetNetworkId()` som nøgle, og lad hver spiller sende sin egen værdi.

Scriptet sender til alle, når en spiller kommer ind i instansen, hvilket kun koster lidt trafik for ét heltal. Hvis der skal synkroniseres flere data, så lad den styrende spiller nøjes med at sende `MSG_COUNT` til `new short[] { player.GetNetworkId() }` i `OnPlayerJoined(Player player)`. Den nye spillers klient kan stadig være ved at indlæse verdenen på det tidspunkt, så det er mere pålideligt at lade den nye spillers klient anmode om værdien fra sit eget `Start`.

Hvis spillerne klikker hurtigt, så brug `Time.time` til at begrænse afsendelsen, så klik, der følger hurtigt efter hinanden, resulterer i færre beskeder. Hvis alle spillere skal kunne klikke, så lad de øvrige klienter sende en anmodning om at registrere klikket til den styrende spiller, som anvender ændringen og sender resultatet.

[Hændelser](../events.md) gennemgår `OnPlayerJoined`, `OnPlayerLeft` og delegaten `Networking.OnReceiveMessage`, mens [Netværk](../networking.md) uddyber, hvordan én spiller kan styre den fælles tilstand.
