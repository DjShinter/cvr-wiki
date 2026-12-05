---
title: "06: Nettverkssynkronisert teller"
description: En felles teller for alle i instansen. Spilleren med lavest nettverks-ID styrer telleren og sender Reliable-oppdateringer som pakkes med BufferWriter og leses med BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Her deler du verdien fra klikktelleren med alle i instansen. Én spiller har autoritet til å endre `count` og sende verdien til alle. De andre klientene bruker `Reliable`-oppdateringene de får fra den spilleren. Eksemplet bruker `Networking.SendMessage`, `Networking.OnReceiveMessage` og `BufferWriter` / `BufferReader` til å pakke og sende data, og `OnPlayerLeft` til å overføre autoriteten.

## Sceneoppsett (verdenskontekst)

Sett opp scenen som i [02: Klikkteller](02-click-counter.md), med en Canvas, én eller to Button-komponenter og en `TextMeshProUGUI` som viser verdien. Koble knappene til `OnClicked` og `OnResetClicked`, og bruk `NetworkedCounter` som komponent i stedet for `ClickCounter`.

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

Kildefila er `examples/06_NetworkedCounter.cs`.

## Slik velges spilleren med autoritet

To feil er spesielt vanskelige å håndtere i nettverksskript. Når alle kan endre tilstanden, kan klientene ende opp med ulike verdier, eller den siste skrivingen kan overskrive de andre. Klienter uten autoritet kan også sende meldinger som de andre klientene godtar.

Her får bare én spiller skrive til tilstanden. `Networking.GetInstanceOwner()` er foreløpig en plassholder som ikke returnerer en faktisk spiller, så en sammenligning med `LocalPlayer.PlayerObject` blir aldri sann. Hver klient finner selv ut hvem som har autoritet. `GetAuthority` går gjennom `Player.GetAllPlayers()` (de andre spillerne og deg) og returnerer spilleren med lavest nettverks-ID. Tjeneren tildeler nettverks-ID-ene, og de er like på alle klienter. Alle kommer dermed fram til samme spiller uten å sende meldinger. Rekkefølgen i lista kan variere, så skriptet sammenligner ID-er framfor å velge den første oppføringen.

Fire deler av koden bruker dette valget.

1. Bare spilleren med autoritet får skrive lokalt. `OnClicked` og `OnResetClicked` avsluttes med en gang hvis `IsAuthority()` er usann. Klikk på andre klienter har derfor ingen effekt.
2. Skriptet sjekker innkommende meldinger. `HandleMessage` forkaster meldinger der `sender` er en annen spiller enn den `GetAuthority()` returnerer.
3. Nye spillere får gjeldende verdi. I `OnPlayerJoined` sender spilleren med autoritet tellerverdien til alle, slik at den nye spilleren får den.
4. Når autoriteten overføres, synkroniseres telleren på nytt. `OnPlayerLeft` kaller `IsAuthority(player)` med spilleren som er på vei ut av instansen. Argumentet `ignore` utelater spilleren, som fortsatt kan stå i lista mens hendelsen behandles. Klienten som overtar autoriteten, sender straks sin verdi til alle.

## Serialisering med BufferWriter og BufferReader

Meldingen bruker dette nettverksformatet.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` låner tabellen den skriver til, fra en felles tabellpool. Deklarasjonen med `using var` leverer den tilbake når meldingen er sendt. `Networking.SendMessage(BufferWriter, ...)` sender bare bytene som hittil er skrevet (`writer.Span`). Hos mottakeren leser `BufferReader`, som er en `ref struct`, direkte fra `Span<byte>` som verten sender inn, uten å kopiere dataene. [Bufferleser og bufferskriver](../api/buffer-reader-writer.md) beskriver hvordan dataene pakkes.

En byte som angir meldingstypen, lar deg utvide protokollen uten at eldre mottakere slutter å virke. Du kan for eksempel definere `MSG_RESET = 2` og `MSG_SNAPSHOT = 3` for nye meldinger. Hendelsesbehandleren hopper over ukjente meldingstyper.

## Valg av SendType

Knappeklikk er enkelthendelser. Bruk `SendType.Reliable` for å sikre at alle klienter mottar hver oppdatering i riktig rekkefølge. For en kontinuerlig strøm, som en posisjon for hvert bilde, bruker du `SendType.Unreliable` eller `SendType.UnreliableSequenced`.

## Tillatelsesmodell

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` og `LocalPlayer.PlayerObject` kjører uten tilgangskontroll og har bindinger for verdener og rekvisitter. Utgående trafikk har en grense per virtuell maskin. [Nettverk](../networking.md) beskriver grensene, sendetypene og hvordan du velger mottakere.

## Bygg videre

For tellere per spiller trenger du ingen felles autoritet. Bruk en `Dictionary<short, int>` med `Player.GetNetworkId()` som nøkkel, og la hver spiller sende sin egen verdi til alle.

Når noen blir med, sender skriptet verdien til alle. Det koster lite for ett heltall. Hvis du har mer tilstand å synkronisere, kan du la spilleren med autoritet sende `MSG_COUNT` bare til `new short[] { player.GetNetworkId() }` i `OnPlayerJoined(Player player)`. Verdenen kan fortsatt være under innlasting hos den nye spilleren. Det er mer pålitelig å la den nye spillerens klient be om verdien fra sin egen `Start`.

Hvis spillerne klikker fort, kan du bruke `Time.time` til å samle raske klikk i færre meldinger. Vil du vise klikket med én gang i brukergrensesnittet, kan du la de andre klientene sende en forespørsel om å telle klikket. Spilleren med autoritet oppdaterer telleren og sender resultatet til alle.

[Hendelser](../events.md) beskriver `OnPlayerJoined`, `OnPlayerLeft` og delegaten `Networking.OnReceiveMessage`, og [Nettverk](../networking.md) forklarer hvordan du velger hvem som har autoritet.
