---
title: "06: Nettverkssynkronisert teller"
description: En teller som alle i instansen deler. Spilleren med lavest nettverks-ID styrer telleren og sender Reliable-oppdateringer som pakkes med BufferWriter og leses med BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Dette eksemplet bygger videre på klikktelleren ved å dele tellerverdien med alle i instansen. Spilleren med styringsrett endrer `count` og sender verdien til alle, mens de andre klientene oppdaterer telleren med `Reliable`-meldingene de får fra den spilleren. Skriptet sender og mottar med `Networking.SendMessage` og `Networking.OnReceiveMessage`, pakker og leser data med `BufferWriter` og `BufferReader` og bruker `OnPlayerLeft` til å overføre styringsretten.

## Sceneoppsett i verdenskontekst [#scene-setup-world-context]

Sett opp scenen som i [02: Klikkteller](02-click-counter.md) med en Canvas-komponent, én eller to Button-komponenter og en `TextMeshProUGUI`-komponent som viser tellerverdien. Koble knappene til `OnClicked` og `OnResetClicked`, og bruk komponenten `NetworkedCounter` der klikktelleren bruker `ClickCounter`.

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

Kildefilen for eksemplet er `examples/06_NetworkedCounter.cs`.

## Valg og overføring av styringsrett [#the-authority-pattern]

To typer feil er særlig vanskelige å håndtere i nettverksskript. Hvis alle kan endre den samme tilstanden, kan oppdateringene komme i konflikt, klientene ende med ulike verdier eller resultatet avhenge av hvem som skriver sist. Det skaper også problemer hvis klienter uten styringsrett sender meldinger som de andre klientene godtar.

Skriptet unngår begge problemene ved å la én spiller styre telleren. `Networking.GetInstanceOwner()` virker som et naturlig valg, men i gjeldende spillbuild er metoden en plassholder som ikke returnerer noen faktisk spiller. Sammenligningen med `LocalPlayer.PlayerObject` blir derfor aldri sann på noen klient. Hver klient finner selv spilleren med styringsrett ved at `GetAuthority` går gjennom `Player.GetAllPlayers()`, som omfatter både den lokale spilleren og de andre spillerne, og returnerer spilleren med lavest nettverks-ID. Serveren tildeler ID-ene, som er de samme på alle klienter. Dermed kommer klientene frem til samme spiller uten å utveksle meldinger. Rekkefølgen på spillerne kan variere mellom klientene, så skriptet sammenligner ID-ene for å velge riktig spiller.

Fire deler av skriptet bygger på dette valget.

1. Bare klienten med styringsrett kan endre verdien lokalt. `OnClicked` og `OnResetClicked` avsluttes straks hvis `IsAuthority()` er usann, slik at klikk på andre klienter ikke får noen virkning.
2. Skriptet kontrollerer avsenderen av innkommende meldinger. `HandleMessage` forkaster meldingen hvis `sender` er en annen spiller enn den `GetAuthority()` returnerer.
3. Når en spiller blir med, sender spilleren med styringsrett den gjeldende tellerverdien til alle i `OnPlayerJoined`, slik at også den nye spilleren får verdien.
4. Når en annen spiller får styringsrett, synkroniserer skriptet telleren på nytt. `OnPlayerLeft` kaller `IsAuthority(player)`. Argumentet `ignore` utelater spilleren som forlater instansen, siden spilleren fortsatt kan stå i listen mens hendelsen behandles. Klienten som overtar styringen, sender straks sin verdi, slik at alle klientene får samme tellerverdi.

## Serialisering med BufferWriter og BufferReader [#serialization-with-bufferwriter-and-bufferreader]

Meldingen har følgende nettverksformat.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` låner tabellen den skriver til, fra en felles tabellpool. Deklarasjonen med `using var` sørger for at tabellen leveres tilbake når meldingen er sendt. `Networking.SendMessage(BufferWriter, ...)` sender bare den delen av bufferen som er skrevet så langt (`writer.Span`). Hos mottakeren leser `BufferReader`, som er en `ref struct`, direkte fra `Span<byte>` som verten gir den, uten å kopiere dataene. [Bufferleser og bufferskriver](../api/buffer-reader-writer.md) beskriver pakkeformatet.

Meldingskoden på én byte gjør det mulig å utvide protokollen uten å bryte kompatibiliteten med eldre mottakere. For nye meldingstyper kan du for eksempel definere `MSG_RESET = 2` og `MSG_SNAPSHOT = 3`, siden hendelsesbehandleren ignorerer ukjente meldingskoder.

## Valg av SendType [#sendtype-choice]

Knappeklikk er enkelthendelser, så skriptet bruker `SendType.Reliable` for å sikre at alle klientene mottar hver oppdatering i riktig rekkefølge. Bruk `SendType.Unreliable` eller `SendType.UnreliableSequenced` for kontinuerlige datastrømmer, for eksempel når en posisjon sendes for hvert bilde.

## Tillatelsesmodell [#permission-model]

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` og `LocalPlayer.PlayerObject` har bindinger for verdener og propper og kjører uten tilgangskontroll. Utgående trafikk begrenses per virtuell maskin. [Nettverk](../networking.md) beskriver grensene, sendetypene og hvordan meldinger adresseres.

## Utvidelser av eksemplet [#extending-it]

Hvis hver spiller har sin egen teller, trengs ingen felles styringsrett. Bruk en `Dictionary<short, int>` med `Player.GetNetworkId()` som nøkkel, og la hver spiller sende sin egen verdi til alle.

Skriptet sender tellerverdien til alle hver gang en spiller blir med, noe som koster lite når meldingen bare inneholder ett heltall. Hvis det er mer tilstand å synkronisere, kan spilleren med styringsrett sende `MSG_COUNT` bare til `new short[] { player.GetNetworkId() }` i `OnPlayerJoined(Player player)`. Verdenen kan fortsatt være under innlasting på klienten til den nye spilleren, så det er mer pålitelig å la den klienten be om verdien fra sin egen `Start`.

Hvis spillerne klikker raskt, kan du bruke `Time.time` til å samle klikk som kommer tett, i færre meldinger. Hvis brukergrensesnittet skal vise oppdateringen før den er bekreftet, kan de andre klientene sende klikket som en forespørsel til spilleren som styrer telleren. Denne spilleren oppdaterer så telleren og sender resultatet til alle.

[Hendelser](../events.md) beskriver `OnPlayerJoined`, `OnPlayerLeft` og delegaten `Networking.OnReceiveMessage`. I [Nettverk](../networking.md) finner du en nærmere forklaring på hvordan styringsretten fordeles.
