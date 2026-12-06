---
title: "06: Netværkssynkroniseret tæller"
description: Spilleren med det laveste netværks-id styrer instansens fælles tæller og sender værdien med Reliable. Eksemplet pakker og læser opdateringerne med BufferWriter og BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Eksemplet bygger videre på kliktælleren, så alle i instansen ser den samme værdi. Kun den styrende spiller ændrer `count` og sender den nye værdi til alle. De øvrige klienter opdaterer deres tæller med de beskeder, de modtager fra spilleren via `Reliable`. Scriptet sender med `Networking.SendMessage` og modtager med `Networking.OnReceiveMessage`, bruger `BufferWriter` / `BufferReader` til at pakke og læse data og overdrager styringen ved `OnPlayerLeft`.

## Opsætning af scenen (verdenskontekst) [#scene-setup-world-context]

Brug samme sceneopsætning som i [02: Kliktæller](02-click-counter.md). Scenen skal have et Canvas, en eller to Button-komponenter og en komponent af typen `TextMeshProUGUI`, der viser tællerens værdi. Knyt knapperne til `OnClicked` og `OnResetClicked`, og sæt `NetworkedCounter` på objektet i stedet for `ClickCounter`.

## Kode [#code]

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

Koden ligger i `examples/06_NetworkedCounter.cs`.

## Valg af den styrende spiller [#the-authority-pattern]

To fejl er særligt svære at håndtere i scripts, der synkroniserer over netværket. Hvis alle klienter kan ændre den fælles tilstand, kan ændringerne komme i konflikt, klienterne kan ende med forskellige værdier, eller resultatet kan afhænge af, hvilken skrivning der tilfældigvis sker sidst. Det giver også problemer, hvis klienter uden styring sender uvedkommende beskeder, som de andre klienter accepterer.

Scriptet undgår begge fejl ved at give én spiller styringen over den fælles tilstand. `Networking.GetInstanceOwner()` virker som det oplagte valg, men metoden er en pladsholder i det nuværende klientbuild og returnerer ingen spiller, så resultatet er aldrig lig med `LocalPlayer.PlayerObject` på nogen klient. I stedet finder hver klient selv den styrende spiller. `GetAuthority` gennemgår listen fra `Player.GetAllPlayers()`, som omfatter både den lokale spiller og de andre spillere, og returnerer den spiller, der har det laveste netværks-id. Serveren tildeler id'erne, og de er ens på alle klienter, så klienterne kan blive enige uden at udveksle beskeder. Spillernes rækkefølge på listen kan derimod variere, så scriptet sammenligner id'erne frem for at vælge den første spiller på listen.

Fire dele af scriptet afhænger af, hvem der styrer tælleren.

1. `OnClicked` og `OnResetClicked` afslutter straks, hvis `IsAuthority()` er falsk, så kun klik på den styrende spillers klient ændrer tælleren.
2. `HandleMessage` afviser enhver indgående besked, hvor `sender` ikke er den spiller, som `GetAuthority()` returnerer.
3. I `OnPlayerJoined` sender den styrende spillers klient den aktuelle tællerværdi til alle, så den spiller, der netop er kommet ind, også får den.
4. Når en spiller forlader instansen, kalder `OnPlayerLeft` metoden `IsAuthority(player)` med den spiller som `ignore`, da spilleren stadig kan stå på listen, mens hændelsen behandles. Den klient, der overtager styringen, sender straks sin tællerværdi til alle, så klienterne igen har samme værdi.

## Serialisering med BufferWriter og BufferReader [#serialization-with-bufferwriter-and-bufferreader]

Netværksformatet angiver rækkefølgen af værdierne i beskeden.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` låner sit array fra den fælles pulje, og deklarationen med `using var` sørger for, at arrayet leveres tilbage, når beskeden er sendt. `Networking.SendMessage(BufferWriter, ...)` sender kun de byte, der er skrevet indtil da (`writer.Span`). På modtagersiden læser `BufferReader`, en `ref struct`, direkte fra det `Span<byte>`, som værten sender med, så dataene ikke skal kopieres. [Bufferlæsning og -skrivning](../api/buffer-reader-writer.md) gennemgår formatet for de pakkede data.

Mærkebyten gør det muligt at udvide protokollen, uden at den eksisterende læsekode skal ændres. Nye beskedtyper kan f.eks. få mærkerne `MSG_RESET = 2` og `MSG_SNAPSHOT = 3`, fordi scriptet ignorerer mærker, det ikke kender.

## Valg af SendType [#sendtype-choice]

Hvert knapklik er en særskilt hændelse, så scriptet bruger `SendType.Reliable` for at sikre, at alle klienter modtager samtlige opdateringer i den rigtige rækkefølge. Vælg `SendType.Unreliable` eller `SendType.UnreliableSequenced` til løbende data som en position, der sendes for hvert billede.

## Tilladelsesmodel [#permission-model]

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` og `LocalPlayer.PlayerObject` er tilgængelige uden adgangskontrol i både verdener og props. Hver virtuel maskine har en grænse for, hvor hurtigt den må sende data. [Netværk](../networking.md) gennemgår trafikgrænserne, leveringsmåderne og de måder, en besked kan adresseres på.

## Mulige udvidelser [#extending-it]

Med en tæller pr. spiller behøver scriptet ingen fælles styring. Brug en `Dictionary<short, int>` med `Player.GetNetworkId()` som nøgle, og lad hver spiller sende sin egen tællerværdi til alle.

Når en spiller kommer ind i instansen, sender scriptet tællerværdien til alle, hvilket kun koster lidt trafik for ét heltal. Hvis der skal synkroniseres flere data, kan den styrende spillers klient nøjes med at sende `MSG_COUNT` til `new short[] { player.GetNetworkId() }` i `OnPlayerJoined(Player player)`. Den nye spillers klient kan dog stadig være ved at indlæse verdenen, så det er mere pålideligt at lade den klient anmode om værdien fra sit eget `Start`.

Brug `Time.time` til at samle klik, der følger hurtigt efter hinanden, så scriptet sender færre beskeder. Hvis brugerfladen skal vise ændringen med det samme, kan de andre klienter vise den forventede værdi og sende klikket som en anmodning til den styrende spillers klient, som opdaterer tælleren og sender resultatet til alle.

[Hændelser](../events.md) gennemgår `OnPlayerJoined`, `OnPlayerLeft` og delegaten `Networking.OnReceiveMessage`, mens [Netværk](../networking.md) uddyber, hvordan én spiller kan styre den fælles tilstand.
