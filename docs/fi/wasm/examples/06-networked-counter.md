---
title: "06: Verkossa synkronoitava laskuri"
description: Instanssin yhteistä laskuria ohjaa pienimmän verkkotunnisteen pelaaja, joka lähettää Reliable-päivitykset BufferWriterin ja BufferReaderin tavumuodossa.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Tässä esimerkissä napsautuslaskurin arvo jaetaan kaikille instanssin pelaajille. Laskuria ohjaava pelaaja muuttaa arvoa `count` ja lähettää sen kaikille. Muut peliasiakkaat ottavat käyttöön tältä pelaajalta saamansa `Reliable`-päivitykset. Viestien lähetykseen ja vastaanottoon käytetään jäseniä `Networking.SendMessage` ja `Networking.OnReceiveMessage`, datan pakkaamiseen tyyppejä `BufferWriter` ja `BufferReader` sekä ohjausvastuun siirtoon tapahtumaa `OnPlayerLeft`.

## Skenen valmistelu (maailmakonteksti)

Valmistele skene kuten ohjeessa [02: Napsautuslaskuri](02-click-counter.md). Lisää Canvas, yksi tai kaksi Button-komponenttia ja arvon näyttävä `TextMeshProUGUI`. Kytke painikkeet metodeihin `OnClicked` ja `OnResetClicked` ja lisää komponentiksi `NetworkedCounter` komponentin `ClickCounter` tilalle.

## Koodi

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

Lähdetiedosto on `examples/06_NetworkedCounter.cs`.

## Ohjausvastuun jakaminen

Verkossa toimivissa skripteissä kaksi hankalaa virhetilannetta liittyy siihen, kuka saa päivittää tilaa. Jos kaikki muuttavat tilaa yhtä aikaa, arvot voivat eriytyä tai päivitykset voivat ylikirjoittaa toisensa satunnaisessa järjestyksessä. Virheellisiä päivityksiä voi levitä myös silloin, kun peliasiakkaat hyväksyvät viestejä pelaajilta, joilla ei ole ohjausvastuuta.

Tässä skriptissä tilaa voi muuttaa vain yksi pelaaja. Metodi `Networking.GetInstanceOwner()` vaikuttaa sopivalta, mutta nykyisessä koontiversiossa se on paikkamerkki, joka ei palauta todellista pelaajaa. Vertailu arvoon `LocalPlayer.PlayerObject` ei siksi koskaan toteudu millään peliasiakkaalla. Kukin peliasiakas selvittää ohjaajan itse. `GetAuthority` käy läpi metodin `Player.GetAllPlayers()` palauttaman listan (muut pelaajat ja sinä) ja valitsee pelaajan, jolla on pienin verkkotunniste. Palvelin antaa verkkotunnisteet, ja ne ovat kaikkialla samat, joten kaikki peliasiakkaat päätyvät samaan pelaajaan ilman viestien vaihtoa. Listan järjestys vaihtelee peliasiakkaiden välillä, joten skripti vertailee tunnisteita.

Valittua pelaajaa tarvitaan neljässä kohdassa.

1. Paikalliset kirjoitukset rajataan ohjaajalle. `OnClicked` ja `OnResetClicked` palaavat heti, jos `IsAuthority()` ei toteudu, joten muiden pelaajien napsautukset eivät muuta mitään.
2. Saapuvat viestit tarkistetaan. `HandleMessage` hylkää viestin, jos `sender` poikkeaa metodin `GetAuthority()` palauttamasta pelaajasta.
3. Liittyvä pelaaja saa laskurin arvon. Kun `OnPlayerJoined` laukeaa, laskuria ohjaava pelaaja lähettää nykyisen arvon kaikille, myös juuri liittyneelle pelaajalle.
4. Ohjausvastuun siirrossa laskuri synkronoidaan uudelleen. `OnPlayerLeft` kutsuu metodia `IsAuthority(player)` ja antaa poistuvan pelaajan argumentiksi `ignore`, sillä pelaaja voi vielä olla listalla tapahtuman käsittelyn aikana. Ohjausvastuun saavan pelaajan peliasiakas lähettää arvonsa heti kaikille, jotta laskuri näyttää kaikkialla samaa arvoa.

## Serialisointi BufferWriterilla ja BufferReaderilla

Viestin tavumuoto on seuraava.

```text
[1 byte tag][4 bytes int count]
```

`BufferWriter` lainaa taulukkonsa yhteisestä taulukkovarannosta. `using var` -määrittely huolehtii taulukon palautuksesta viestin lähettämisen jälkeen. `Networking.SendMessage(BufferWriter, ...)` lähettää vain siihen mennessä kirjoitetut tavut (`writer.Span`). Vastaanottajan `BufferReader` on `ref struct`, joka lukee tavut suoraan isännän antamasta `Span<byte>`-näkymästä kopioimatta niitä. Tavumuoto kuvataan sivulla [BufferReader ja BufferWriter](../api/buffer-reader-writer.md).

Viestityypin tunnistetavun ansiosta voit laajentaa protokollaa rikkomatta nykyistä viestien käsittelyä. Voit lisätä myöhemmin viestityypit `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` ja niin edelleen. Käsittelijä ohittaa tunnisteet, joita se ei tunne.

## SendTypen valinta

Painikkeen napsautukset ovat erillisiä tapahtumia, joten `SendType.Reliable` varmistaa, että kukin peliasiakas saa kaikki päivitykset järjestyksessä. Käytä jatkuvaan tietovirtaan, kuten joka ruudulla lähetettävään sijaintiin, tyyppiä `SendType.Unreliable` tai `SendType.UnreliableSequenced`.

## Käyttöoikeusmalli

`Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` ja `LocalPlayer.PlayerObject` ovat käytettävissä maailmoissa ja esineissä ilman käyttöoikeustarkistusta. Lähtevää liikennettä rajoitetaan virtuaalikonekohtaisesti. Sivulla [Verkkoliikenne](../networking.md) kuvataan rajoitukset, lähetystyypit ja vastaanottajien osoittaminen.

## Esimerkin laajentaminen

Jos jokaisella pelaajalla on oma laskurinsa, kukin voi lähettää oman arvonsa kaikille. Vaihda tietorakenteeksi `Dictionary<short, int>` ja käytä avaimena metodin `Player.GetNetworkId()` palauttamaa tunnistetta.

Uuden pelaajan liittyessä skripti lähettää arvon kaikille. Yhden kokonaisluvun lähettäminen vie vain vähän kaistaa. Jos synkronoit enemmän tietoa, lähetä `MSG_COUNT` tapahtumassa `OnPlayerJoined(Player player)` vain osoitteeseen `new short[] { player.GetNetworkId() }`. Liittyjän maailma voi silloin olla vielä latautumassa, joten varmempi tapa on antaa liittyjän pyytää arvoa omassa `Start`-metodissaan.

Jos pelaajat napsauttavat nopeasti, käytä arvoa `Time.time` ja yhdistä lähekkäiset napsautukset harvempiin viesteihin. Jos haluat käyttöliittymän reagoivan heti, anna muiden peliasiakkaiden lähettää ohjaajalle napsautuspyyntö. Ohjaaja käsittelee pyynnön ja lähettää tuloksen kaikille.

Sivulla [Tapahtumat](../events.md) kuvataan `OnPlayerJoined`, `OnPlayerLeft` ja delegaatti `Networking.OnReceiveMessage`. Sivulla [Verkkoliikenne](../networking.md) käsitellään ohjausvastuun jakamista tarkemmin.
