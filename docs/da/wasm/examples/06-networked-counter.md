---
title: "06: Netværkssynkroniseret tæller"
description: En fælles tæller for alle i en instans. Spilleren med det laveste netværks-id styrer tælleren og sender opdateringer med Reliable, BufferWriter og BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Dette eksempel bygger videre på kliktælleren og deler værdien med alle i instansen. Én spiller styrer tælleren ved at ændre `count` og sende værdien til alle, og de øvrige klienter bruger de `Reliable`-opdateringer, de får fra den spiller. Eksemplet bruger `Networking.SendMessage` og `Networking.OnReceiveMessage` til beskeder, `BufferWriter` / `BufferReader` til at pakke og læse data og `OnPlayerLeft` til at overdrage styringen.

## Opsætning af scenen (verdenskontekst)

Sæt scenen op som i [02: Kliktæller](02-click-counter.md) med et Canvas, en eller to Button-komponenter og en `TextMeshProUGUI` til at vise tallet. Knyt knapperne til `OnClicked` og `OnResetClicked`, og brug komponenten `NetworkedCounter` i stedet for `ClickCounter`.

## Kode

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

Kildefilen er `examples/06_NetworkedCounter.cs`.

## Sådan vælger klienterne, hvem der styrer tælleren

I netværksscripts er to fejl særligt svære at håndtere. Når alle ændrer den samme tilstand, kan klienterne ende med forskellige værdier, eller den skrivning, der tilfældigvis kommer sidst, kan overskrive de andre. Klienter kan også acceptere uvedkommende beskeder fra andre end den spiller, der styrer tilstanden.

Scriptet undgår begge fejl ved kun at lade én spiller skrive tilstanden. `Networking.GetInstanceOwner()` virker som det oplagte valg, men i det nuværende klientbuild er det en pladsholder, der aldrig returnerer en rigtig spiller. En sammenligning med `LocalPlayer.PlayerObject` giver derfor aldrig sand på nogen klient. Hver klient finder selv den styrende spiller. `GetAuthority` gennemgår `Player.GetAllPlayers()` (de andre spillere og dig) og returnerer spilleren med det laveste netværks-id. Serveren tildeler netværks-id'erne, og en spiller har samme id hos alle klienter. Derfor vælger klienterne samme spiller uden at sende beskeder. Rækkefølgen på listen kan variere mellem klienterne, så scriptet sammenligner id'erne for at finde spilleren.

Valget bruges fire steder i koden.

1. Kun den styrende spiller kan ændre tælleren lokalt. `OnClicked` og `OnResetClicked` afslutter straks kaldet, hvis `IsAuthority()` er falsk, så klik på andre klienter har ingen effekt.
2. Indgående beskeder kontrolleres. `HandleMessage` afviser beskeden, hvis `sender` er en anden spiller end den, `GetAuthority()` returnerer.
3. Nye spillere får værdien. I `OnPlayerJoined` sender den styrende spiller tællerens aktuelle værdi til alle, så den nye spiller også får den.
4. Klienterne synkroniserer igen, når styringen skifter. `OnPlayerLeft` kalder `IsAuthority(player)` med spilleren, der forlader instansen, som `ignore`, fordi spilleren stadig kan stå på listen, mens hændelsen kører. Den nye styrende spiller sender straks sin værdi til alle, så klienterne får samme værdi.

## Serialisering med BufferWriter og BufferReader

Sådan ser netværksformatet ud.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` låner det underliggende array fra den fælles arraypulje, og deklarationen med `using var` afleverer det igen, når beskeden er sendt. `Networking.SendMessage(BufferWriter, ...)` sender kun de bytes, der er skrevet indtil da (`writer.Span`). Hos modtageren læser `BufferReader`, som er en `ref struct`, direkte fra det `Span<byte>`, værten sender med, uden at kopiere data. [Bufferlæsning og -skrivning](../api/buffer-reader-writer.md) beskriver, hvordan data pakkes.

Typebyten gør det muligt at udvide protokollen, uden at eksisterende kode til at læse beskeder går i stykker. Du kan f.eks. definere `MSG_RESET = 2` og `MSG_SNAPSHOT = 3` for nye beskedtyper. Beskedhåndteringen ignorerer ukendte typer.

## Valg af SendType

Knapklik er enkelthændelser, så scriptet bruger `SendType.Reliable` for at sikre, at alle klienter får hver opdatering i rækkefølge. Brug `SendType.Unreliable` eller `SendType.UnreliableSequenced` til løbende opdateringer som en position pr. billede.

## Tilladelsesmodel

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` og `LocalPlayer.PlayerObject` kører uden adgangskontrol og har bindinger til verdener og props. Der er en grænse for udgående trafik pr. virtuel maskine. [Netværk](../networking.md) beskriver grænserne, afsendelsestyperne og valg af modtagere.

## Udvid eksemplet

Hvis hver spiller skal have sin egen tæller, kan du bruge en `Dictionary<short, int>` med `Player.GetNetworkId()` som nøgle og lade hver spiller sende sin egen værdi til alle. Så behøver du ingen fælles styring.

Scriptet sender værdien til alle, når nogen kommer ind i instansen. Det koster kun lidt trafik for ét heltal. Hvis tilstanden fylder mere, kan du lade den styrende spiller sende `MSG_COUNT` kun til `new short[] { player.GetNetworkId() }` i `OnPlayerJoined(Player player)`. Verden kan stadig være ved at indlæse hos den nye spiller, så det er mere pålideligt at lade spillerens klient anmode om værdien fra sit eget `Start`.

Hvis spillerne klikker hurtigt, kan du bruge `Time.time` til at samle flere klik i færre beskeder. Du kan også lade de andre klienter vise ændringen med det samme og sende en besked om klikket til den styrende spiller, som opdaterer tælleren og sender resultatet til alle.

[Hændelser](../events.md) beskriver `OnPlayerJoined`, `OnPlayerLeft` og delegaten `Networking.OnReceiveMessage`. [Netværk](../networking.md) forklarer nærmere, hvordan du lader én spiller styre den fælles tilstand.
