---
title: "06: Verkossa synkronoitava laskuri"
description: Pienimmän verkkotunnisteen saanut pelaaja ohjaa instanssin yhteistä laskuria ja lähettää sen arvon Reliable-viesteissä, jotka pakataan BufferWriterilla ja luetaan BufferReaderilla.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Tässä versiossa napsautuslaskurin arvo jaetaan kaikille instanssin pelaajille. Laskuria ohjaava pelaaja muuttaa arvoa `count` ja lähettää sen kaikille, minkä jälkeen muut peliasiakkaat päivittävät laskurinsa saamansa `Reliable`-viestin perusteella. Skripti käyttää viestintään jäseniä `Networking.SendMessage` ja `Networking.OnReceiveMessage`, tietojen pakkaamiseen ja purkamiseen tyyppejä `BufferWriter` ja `BufferReader` sekä ohjausvastuun siirtämiseen tapahtumaa `OnPlayerLeft`.

## Maailman skenen valmistelu [#scene-setup-world-context]

Valmistele skene kuten esimerkissä [02: Napsautuslaskuri](02-click-counter.md). Lisää Canvas, yksi tai kaksi Button-komponenttia sekä `TextMeshProUGUI`, joka näyttää laskurin arvon. Kytke painikkeet metodeihin `OnClicked` ja `OnResetClicked` ja lisää `NetworkedCounter`-komponentti `ClickCounter`-komponentin tilalle.

## Koodi [#code]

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

Skriptin lähdekoodi on tiedostossa `examples/06_NetworkedCounter.cs`.

## Laskurin ohjausvastuu [#the-authority-pattern]

Verkossa toimivissa skripteissä yhteisen tilan päivittäminen voi aiheuttaa kaksi erityisen hankalaa ongelmaa. Jos kaikki muuttavat tilaa yhtä aikaa, päivitykset voivat olla ristiriidassa, peliasiakkaiden arvot voivat eriytyä tai viimeisenä kirjoittava peliasiakas voi ylikirjoittaa muiden muutokset. Toinen ongelma syntyy, jos peliasiakkaat hyväksyvät perusteettomia päivityksiä pelaajilta, joilla ei ole ohjausvastuuta.

Skripti ehkäisee molemmat ongelmat antamalla ohjausvastuun yhdelle pelaajalle, joka yksin voi muuttaa yhteistä tilaa. `Networking.GetInstanceOwner()` vaikuttaa luontevalta tavalta valita ohjaava pelaaja, mutta pelin nykyisessä buildissa metodi on vasta paikkamerkki. Koska se ei palauta todellista pelaajaa, vertailu arvoon `LocalPlayer.PlayerObject` antaa kaikilla peliasiakkailla tulokseksi epätoden. Kukin peliasiakas määrittääkin ohjaavan pelaajan itse. `GetAuthority` käy läpi kaikki metodin `Player.GetAllPlayers()` palauttamat pelaajat, myös paikallisen pelaajan, ja palauttaa sen, jolla on pienin verkkotunniste. Palvelin antaa kullekin pelaajalle verkkotunnisteen, joka on sama kaikilla peliasiakkailla, joten kaikki päätyvät samaan valintaan ilman viestejä. Pelaajalistan järjestys voi vaihdella peliasiakkaiden välillä, joten skripti vertailee tunnisteita sen sijaan, että valitsisi listan ensimmäisen pelaajan.

Ohjausvastuu määrää skriptin toiää kaikkialla samaa arvoa.
1. Vain laskuria ohjaava pelaaja voi muuttaa arvoa painikkeilla. `OnClicked` ja `OnResetClicked` lopettavat heti, jos `IsAuthority()` palauttaa epätoden arvon, joten muiden pelaajien napsautuksilla ei ole vaikutusta.
2. `HandleMessage` tarkistaa saapuvan viestin lähettäjän ja hylkää viestin, jos `sender` ei ole metodin `GetAuthority()` palauttama pelaaja.
3. Kun `OnPlayerJoined` laukeaa, ohjaava pelaaja lähettää laskurin senhetkisen arvon kaikille, jolloin myös juuri liittynyt pelaaja saa sen.
4. Kun ohjausvastuu siirtyy, laskuri synkronoituu uudelleen. `OnPlayerLeft` kutsuu metodia `IsAuthority(player)` ja välittää poistuvan pelaajan parametrissa `ignore`, koska pelaaja saattaa yhä olla listalla tapahtuman käsittelyn aikana. Ohjausvastuun saaneen pelaajan peliasiakas lähettää arvonsa heti kaikille, jotta laskurin arvo on taas sama kaikkialla.

## Serialisointi BufferWriterilla ja BufferReaderilla [#serialization-with-bufferwriter-and-bufferreader]

Viestin tavumuoto on seuraava.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` lainaa taulukon yhteisestä taulukkovarannosta, ja `using var` -määrittely huolehtii sen palauttamisesta viestin lähetyksen jälkeen. `Networking.SendMessage(BufferWriter, ...)` lähettää taulukosta vain siihen mennessä kirjoitetut tavut (`writer.Span`). Vastaanottopäässä `BufferReader` on `ref struct`, joka lukee tavut suoraan isännän välittämästä `Span<byte>`-näkymästä ilman kopiointia. Sivulla [BufferReader ja BufferWriter](../api/buffer-reader-writer.md) kuvataan, miten tiedot pakataan tavuiksi.

Viestin alussa olevan tunnistetavun ansiosta protokollaan voi lisätä uusia viestityyppejä rikkomatta nykyistä viestien käsittelyä. Uusia tunnisteita voivat olla esimerkiksi `MSG_RESET = 2` ja `MSG_SNAPSHOT = 3`, sillä käsittelijä ohittaa tunnisteet, joita se ei tunne.

## Toimitustavan valinta [#sendtype-choice]

Koska painikkeen napsautukset ovat yksittäisiä tapahtumia, skripti käyttää toimitustapaa `SendType.Reliable`, jotta kaikki päivitykset saapuvat jokaiselle peliasiakkaalle oikeassa järjestyksessä. Käytä jatkuvaan tietovirtaan, esimerkiksi joka ruudulla lähetettävään sijaintitietoon, toimitustapaa `SendType.Unreliable` tai `SendType.UnreliableSequenced`.

## Käyttöoikeusmalli [#permission-model]

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` ja `LocalPlayer.PlayerObject` on sidottu sekä maailmoille että propeille, eikä niitä käytettäessä tarkisteta käyttöoikeuksia. Lähtevän verkkoliikenteen määrää rajoitetaan virtuaalikonekohtaisesti. Sivulla [Verkkoliikenne](../networking.md) esitellään rajoitukset ja toimitustavat sekä kerrotaan, miten viestien vastaanottajat määritetään.

## Esimerkin laajentaminen [#extending-it]

Pelaajakohtaisiin laskureihin ei tarvita yhteistä ohjausvastuuta. Vaihda tietorakenteeksi `Dictionary<short, int>`, käytä avaimena metodin `Player.GetNetworkId()` palauttamaa verkkotunnistetta ja lähetä kunkin pelaajan oma laskuriarvo tämän peliasiakkaalta kaikille.

Kun instanssiin liittyy pelaaja, skripti lähettää arvon kaikille, sillä yhden kokonaisluvun lähetys kuluttaa vain vähän kaistaa. Jos synkronoitavaa tilaa on enemmän, lähetä `MSG_COUNT` ohjaavan pelaajan peliasiakkaalta tapahtumassa `OnPlayerJoined(Player player)` vain liittyneelle pelaajalle määrittämällä vastaanottajaksi `new short[] { player.GetNetworkId() }`. Maailma saattaa kuitenkin vielä latautua liittyneen pelaajan peliasiakkaalla, joten varmempi tapa on lähettää arvopyyntö kyseisellä peliasiakkaalla skriptin omasta `Start`-metodista.

Jos pelaajat napsauttavat painikkeita tiheään, ajoita lähetykset arvon `Time.time` avulla niin, että usean peräkkäisen napsautuksen päivitykset mahtuvat samaan viestiin. Jos käyttöliittymän on tarkoitus reagoida jo ennen vahvistusta, anna muiden peliasiakkaiden lähettää napsautuspyyntö laskuria ohjaavalle peliasiakkaalle, joka päivittää laskurin ja lähettää tuloksen kaikille.

Sivulla [Tapahtumat](../events.md) esitellään tapahtumat `OnPlayerJoined` ja `OnPlayerLeft` sekä delegaatti `Networking.OnReceiveMessage`. Ohjausvastuun toteutuksesta kerrotaan tarkemmin sivulla [Verkkoliikenne](../networking.md).
