---
title: "06: Nettverkssynkronisert teller"
description: "En teller felles for alle i instansen: spilleren med lavest nettverks-ID har styringsrett og sender Reliable-oppdateringer pakket med BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Dette eksemplet bygger videre på klikktelleren og deler tellerverdien med alle i instansen. Én spiller har styringsrett og endrer `count` og sender verdien til alle. De andre klientene tar i bruk oppdateringene de mottar fra denne spilleren. Eksemplet bruker `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` og `BufferReader`, og overfører styringsretten når spilleren som har den, forlater instansen. Skriptet er skrevet for verdener.

## Sceneoppsett [#scene-setup]

Sett opp scenen som i [02: Klikkteller](02-click-counter.md), med et Canvas i verdenskoordinater, én eller to Button-komponenter og et `TextMeshProUGUI`-tekstfelt for tellerverdien. Bruk komponenten `NetworkedCounter` der klikktelleren bruker `ClickCounter`. Dra tekstfeltet inn i `Display` og koble knappene til `OnClicked` og `OnResetClicked`.

## Kode [#code]

Skriptet er beregnet på verdener. Det fungerer også i en prop.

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

Du kan også laste ned skriptet som [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Valg og overføring av styringsrett [#the-authority-pattern]

To vanlige feil i nettverksskript oppstår når alle kan endre samme tilstand, slik at oppdateringer kommer i konflikt og klientene ender med ulike verdier, eller når klienter uten styringsrett sender oppdateringer som andre klienter godtar.

Skriptet unngår begge problemene ved å la én spiller styre verdien. `Networking.GetInstanceOwner()` virker som et naturlig valg, men i gjeldende spillbuild returnerer metoden ingen faktisk spiller, så sammenligningen med `LocalPlayer.PlayerObject` blir aldri sann på noen klient. Hver klient avgjør derfor selv hvem som får styringsrett. `GetAuthority` går gjennom `Player.GetAllPlayers()` (alle andre spillere og den lokale spilleren) og returnerer spilleren med lavest nettverks-ID. Serveren tildeler nettverks-ID-ene, og de er like på alle klienter. Dermed velger alle klientene samme spiller uten å sende en melding. Rekkefølgen på listen varierer mellom klientene, så skriptet sammenligner ID-ene for å finne riktig spiller.

Fire deler av koden bygger på dette valget.

1. Begrens lokale endringer til klienten med styringsrett. `OnClicked` og `OnResetClicked` avsluttes straks hvis `IsAuthority()` er usann, slik at klikk på andre klienter ikke får noen virkning.
2. Kontroller innkommende meldinger. `HandleMessage` forkaster alle meldinger der `sender` ikke er spilleren som `GetAuthority()` returnerer. Spillet fyller ut `sender` selv, så en klient kan ikke utgi seg for å være en annen spiller.
3. Send verdien til nye spillere. `OnPlayerJoined` kjører på alle klienter når noen blir med (også på din egen klient når du blir med), og spilleren med styringsrett sender gjeldende tellerverdi slik at den nye spilleren får den.
4. Synkroniser på nytt når styringsretten overføres. `OnPlayerLeft` kaller `IsAuthority(player)` med spilleren som forlater instansen som `ignore`, siden denne spilleren fortsatt kan stå i listen mens hendelsen behandles. Klienten som overtar styringsretten, sender straks sin tellerverdi, slik at alle klienter får samme verdi.

## Pakking av meldingen [#packing-the-message]

Meldingen består av én byte med meldingskoden, fulgt av tellerverdien.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` skriver primitive verdier i en bytebuffer som den låner fra en felles bufferpool. Deklarasjonen `using var` sørger for at bufferen leveres tilbake når meldingen er sendt. `Networking.SendMessage(BufferWriter, ...)` sender bare de bytene som hittil er skrevet. Hos mottakeren leser `BufferReader` verdiene tilbake i samme rekkefølge fra `Span<byte>` som hendelsesbehandleren mottar. Lesing forbi slutten av bufferen kaster unntaket `IndexOutOfRangeException`. Siden om [bufferleser og bufferskriver](../api/buffer-reader-writer.md) beskriver formatet.

Meldingskoden på én byte gjør det mulig å utvide protokollen uten at eldre kode slutter å fungere. Nye meldingstyper kan for eksempel bruke `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` og så videre. Hendelsesbehandleren ignorerer ukjente meldingskoder.

## Valg av sendetype [#choosing-a-send-type]

Knappeklikk er enkelthendelser, så skriptet bruker `SendType.Reliable` for å sikre at alle klientene mottar hver oppdatering i riktig rekkefølge. Hvis du utelater argumentet, bruker `SendMessage` sendetypen `SendType.Unreliable`. Bruk `Unreliable` eller `UnreliableSequenced` for kontinuerlige datastrømmer, for eksempel en posisjon for hvert bilde.

## Grenser [#limits]

Alle skriptene i verdenen eller i én kopi av en prop som er satt ut, deler et felles budsjett for utgående trafikk på omtrent 8 KB per sekund, med korte puljer på opptil 32 KB. Spillet forkaster meldinger på over 8113 byte uten en feilmelding. Avsenderen mottar bare sin egen melding hvis du angir `loopback: true`. Siden om [nettverk](../networking.md) beskriver grensene og reglene for adressering.

## Støttede innholdstyper [#where-it-works]

Både verdener og propper kan bruke `Networking`. Hver kopi av den samme proppen som er satt ut, kommuniserer med de andre kopiene. På en avatar når meldingene fra spilleren som bruker avataren, aldri frem til de andre spillerne i gjeldende spillbuild (se [eksempler for avatarer](avatar/index.md)).

## Testing [#test-it]

Build & Test laster bare inn verdenen på din egen klient, så last opp verdenen og bli med i samme instans fra to klienter (en annen spiller eller en annen konto).

1. Klikk på begge klientene. Bare klienten med styringsrett endrer tallet, og begge tekstfeltene viser samme verdi.
2. La en tredje spiller bli med, eller gå inn i instansen igjen med den andre klienten. Tekstfeltet til den nye spilleren viser straks gjeldende tellerverdi.
3. La spilleren med styringsrett forlate instansen. Klienten som er igjen, overtar styringsretten, beholder tellerverdien og kan nå endre den med klikk.

Hvis tekstfeltene viser ulike verdier, se etter unntak i `HandleMessage` i [spilloggen](/logs/) til hver klient.

## Mulige utvidelser [#extending-it]

Hvis hver spiller har sin egen teller, trengs ingen felles styringsrett. Bytt til en `Dictionary<short, int>` med `Player.GetNetworkId()` som nøkkel, og la hver spiller sende sin egen verdi.

Skriptet sender til alle når en spiller blir med, noe som koster lite for ett heltall. Hvis tilstanden omfatter mer data, kan du la spilleren med styringsrett sende `MSG_COUNT` bare til `new short[] { player.GetNetworkId() }` i `OnPlayerJoined(Player player)`. Verdenen kan fortsatt være under innlasting på klienten til den nye spilleren, så en mer pålitelig variant er å la denne klienten be om verdien fra sin egen `Start`.

Hvis spillerne klikker raskt, kan du bruke `Time.time` til å begrense hvor ofte meldinger sendes, slik at raske klikk gir færre meldinger. Hvis alle skal kunne klikke, lar du de andre klientene sende en forespørsel om å registrere klikket til spilleren med styringsrett, som registrerer det og sender resultatet.

Siden om [hendelser](../events.md) beskriver `OnPlayerJoined`, `OnPlayerLeft` og delegaten `Networking.OnReceiveMessage`. Siden om [nettverk](../networking.md) forklarer mer om hvordan styringsretten fordeles.
