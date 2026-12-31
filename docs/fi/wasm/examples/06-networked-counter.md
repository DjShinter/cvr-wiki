---
title: "06: Verkossa synkronoitava laskuri"
description: "Instanssin yhteistä laskuria ohjaa pienimmän verkkotunnisteen saanut pelaaja, joka lähettää BufferWriterilla pakattuja Reliable-päivityksiä."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Tässä versiossa napsautuslaskurin arvo jaetaan kaikille instanssin pelaajille. Yksi pelaaja vastaa laskurista, muuttaa arvoa `count` ja lähettää sen kaikille. Muut peliasiakkaat päivittävät laskurinsa kyseiseltä pelaajalta saamiensa viestien perusteella. Esimerkissä käytetään jäseniä `Networking.SendMessage` ja `Networking.OnReceiveMessage` sekä tyyppejä `BufferWriter` ja `BufferReader`. Ohjausvastuu siirretään toiselle pelaajalle, kun laskurista vastaava pelaaja poistuu. Skripti on tarkoitettu maailmaan.

## Skenen valmistelu [#scene-setup]

Valmistele skene kuten esimerkissä [02: Napsautuslaskuri](02-click-counter.md). Lisää maailmakoordinaatistossa näkyvä Canvas, yksi tai kaksi Button-komponenttia sekä näyttöä varten `TextMeshProUGUI`. Lisää kuitenkin `NetworkedCounter`-komponentti `ClickCounter`-komponentin tilalle. Vedä tekstikomponentti `Display`-kenttään ja kytke painikkeet metodeihin `OnClicked` ja `OnResetClicked`.

## Koodi [#code]

Skripti on tarkoitettu maailmaan. Se toimii myös propissa.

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

Skripti on myös ladattavissa tiedostona [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Laskurin ohjausvastuu [#the-authority-pattern]

Verkossa toimivissa skripteissä on kaksi tyypillistä ongelmaa. Jos kaikki muuttavat yhteistä tilaa, päivitykset voivat olla ristiriidassa ja peliasiakkaiden arvot eriytyä. Ongelmia syntyy myös, jos muut peliasiakkaat hyväksyvät päivityksiä sellaiselta peliasiakkaalta, jolla ei ole ohjausvastuuta.

Skripti ehkäisee molemmat ongelmat antamalla vain yhdelle pelaajalle oikeuden muuttaa yhteistä tilaa. `Networking.GetInstanceOwner()` vaikuttaa luontevalta tavalta valita laskurista vastaava pelaaja, mutta pelin nykyisessä buildissa se ei palauta todellista pelaajaa, joten vertailu arvoon `LocalPlayer.PlayerObject` antaa kaikilla peliasiakkailla tulokseksi epätoden. Kukin peliasiakas määrittääkin laskurista vastaavan pelaajan itse. `GetAuthority` käy läpi metodin `Player.GetAllPlayers()` palauttamat pelaajat (muut pelaajat ja paikallinen pelaaja) ja palauttaa sen, jolla on pienin verkkotunniste. Palvelin antaa verkkotunnisteet, jotka ovat samat kaikilla peliasiakkailla, joten kaikki päätyvät samaan valintaan lähettämättä viestejä. Pelaajaluettelon järjestys vaihtelee peliasiakkaiden välillä, joten skripti vertailee tunnisteita sen sijaan, että valitsisi luettelon ensimmäisen pelaajan.

Ohjausvastuu määrää koodin toiminnan neljässä kohdassa.

1. Paikallisia muutoksia rajoitetaan. `OnClicked` ja `OnResetClicked` lopettavat heti, jos `IsAuthority()` palauttaa epätoden arvon, joten muiden peliasiakkaiden napsautuksilla ei ole vaikutusta.
2. Saapuvien viestien lähettäjä tarkistetaan. `HandleMessage` hylkää viestit, joissa `sender` ei ole metodin `GetAuthority()` palauttama pelaaja. Peli asettaa arvon `sender` itse, joten peliasiakas ei voi esiintyä toisena pelaajana.
3. Liittyneet pelaajat saavat laskurin arvon. `OnPlayerJoined` suoritetaan jokaisessa peliasiakkaassa, kun joku liittyy instanssiin (myös liittyvän pelaajan omassa peliasiakkaassa). Laskurista vastaava pelaaja lähettää nykyisen arvon, jotta uusi pelaaja saa sen.
4. Vastuun siirto synkronoi laskurin uudelleen. `OnPlayerLeft` kutsuu metodia `IsAuthority(player)` välittäen poistuvan pelaajan parametrina `ignore`, koska kyseinen pelaaja saattaa olla vielä luettelossa tapahtuman käsittelyn aikana. Vastuun saaneen pelaajan peliasiakas lähettää arvonsa heti kaikille, jotta laskurin arvo on taas sama kaikkialla.

## Viestin pakkaaminen [#packing-the-message]

Viestin alussa on tunnistetavu, jonka jälkeen tulee laskurin arvo.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` kirjoittaa perustyyppien arvoja yhteisestä varannosta lainaamaansa tavupuskuriin, ja `using var` -määrittely palauttaa puskurin viestin lähettämisen jälkeen. `Networking.SendMessage(BufferWriter, ...)` lähettää vain siihen mennessä kirjoitetut tavut. Vastaanottopäässä `BufferReader` lukee arvot samassa järjestyksessä tapahtumankäsittelijän saamasta `Span<byte>`-näkymästä. Puskurin lopun yli lukeminen aiheuttaa poikkeuksen `IndexOutOfRangeException`. Muoto kuvataan sivulla [BufferReader ja BufferWriter](../api/buffer-reader-writer.md).

Viestin tunnistetavun ansiosta protokollaan voi lisätä uusia viestityyppejä rikkomatta vanhempaa koodia. Uusien viestien tunnisteet voivat olla esimerkiksi `MSG_RESET = 2` ja `MSG_SNAPSHOT = 3`, sillä tapahtumankäsittelijä ohittaa tunnisteet, joita se ei tunne.

## Toimitustavan valinta [#choosing-a-send-type]

Painikkeen napsautukset ovat yksittäisiä tapahtumia, joten skripti käyttää toimitustapaa `SendType.Reliable`, jotta jokainen päivitys saapuu kaikille peliasiakkaille oikeassa järjestyksessä. Jos argumentti jätetään pois, `SendMessage` käyttää toimitustapaa `SendType.Unreliable`. Käytä jatkuvaan tietovirtaan, esimerkiksi joka ruudulla lähetettävään sijaintitietoon, toimitustapaa `Unreliable` tai `UnreliableSequenced`.

## Rajoitukset [#limits]

Maailman kaikki skriptit tai maailmaan tuodun propin yhden kopion kaikki skriptit jakavat saman lähtevän verkkoliikenteen budjetin, joka on noin 8 kilotavua sekunnissa. Lähetyspiikit voivat olla enintään 32 kilotavua, ja yli 8 113 tavun viesti hylätään ilman virheilmoitusta. Lähettäjä ei saa omaa viestiään, ellei kutsussa anneta argumenttia `loopback: true`. Rajoitukset ja viestien vastaanottajien määrityssäännöt luetellaan sivulla [Verkkoliikenne](../networking.md).

## Tuetut sisältötyypit [#where-it-works]

`Networking` on käytettävissä sekä maailmoissa että propeissa. Propissa saman maailmaan tuodun propin kopiot voivat lähettää viestejä toisilleen. Avatarissa käyttäjän lähettämät viestit eivät pelin nykyisessä buildissa koskaan saavu muille pelaajille ([Avatarin WASM-esimerkit](avatar/index.md)).

## Testaus [#test-it]

Build & Test lataa maailman vain paikalliseen peliasiakkaaseen. Lähetä siis maailma palvelimelle ja liity samaan instanssiin kahdella peliasiakkaalla (toisen pelaajan tai toisen tilin avulla).

1. Napsauta painiketta molemmissa peliasiakkaissa. Vain laskurista vastaavan pelaajan napsautukset muuttavat arvoa, ja kummassakin näytössä näkyy sama arvo.
2. Pyydä kolmatta pelaajaa liittymään tai liity uudelleen toisella peliasiakkaalla. Liittyneen pelaajan näytössä näkyy heti laskurin nykyinen arvo.
3. Järjestä testi niin, että laskurista vastaava pelaaja poistuu instanssista. Jäljelle jäävä peliasiakas ottaa vastuun laskurista, säilyttää sen arvon ja reagoi nyt napsautuksiin.

Jos näyttöjen arvot poikkeavat toisistaan, tarkista kummankin peliasiakkaan pelilokista ([Pelin lokit](/logs/)), onko metodissa `HandleMessage` tapahtunut poikkeuksia.

## Esimerkin laajentaminen [#extending-it]

Pelaajakohtaisiin laskureihin ei tarvita yhteistä ohjausvastuuta. Vaihda tietorakenteeksi `Dictionary<short, int>`, käytä avaimena metodin `Player.GetNetworkId()` palauttamaa verkkotunnistetta ja lähetä kunkin pelaajan oma laskuriarvo tämän peliasiakkaalta.

Kun instanssiin liittyy pelaaja, skripti lähettää arvon kaikille, sillä yhden kokonaisluvun lähetys kuluttaa vain vähän kaistaa. Jos jaettua tilaa on enemmän, lähetä laskurista vastaavan pelaajan peliasiakkaalta `MSG_COUNT` vain vastaanottajalle `new short[] { player.GetNetworkId() }` metodissa `OnPlayerJoined(Player player)`. Maailma saattaa kuitenkin vielä latautua liittyneen pelaajan peliasiakkaassa, joten varmempi tapa on pyytää arvoa liittyneen pelaajan skriptin omasta `Start`-metodista.

Jos pelaajat napsauttavat painikkeita tiheään, rajoita lähetystiheyttä arvon `Time.time` avulla niin, että nopeat napsautukset aiheuttavat vähemmän viestejä. Jos kaikkien pelaajien on tarkoitus voida muuttaa laskurin arvoa napsauttamalla, toteuta muille peliasiakkaille napsautuspyynnön lähetys laskurista vastaavalle peliasiakkaalle, joka päivittää arvon ja lähettää tuloksen kaikille.

Sivulla [Tapahtumat](../events.md) esitellään tapahtumat `OnPlayerJoined` ja `OnPlayerLeft` sekä delegaatti `Networking.OnReceiveMessage`. Ohjausvastuun toteutuksesta kerrotaan tarkemmin sivulla [Verkkoliikenne](../networking.md).
