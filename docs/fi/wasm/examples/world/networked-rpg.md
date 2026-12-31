---
title: Verkossa pelattava roolipeli
description: "Maailman moninpeliroolipelissä pienimmän verkkotunnisteen pelaaja ohjaa ryhmää. Jäsenet saavat XP:tä, nousevat tasoilla ja näkevät toistensa hahmoarvot."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

[Roolipelin](rpg.md) moninpeliversiossa maailmassa voi pelata yhteisenä, enintään 64 pelaajan ryhmänä. Yksi pelaajista kantaa ohjausvastuun, ylläpitää ryhmän ensisijaista tilaa (`List<PartyMember>`) ja käsittelee jokaisen toiminnon. Muut pelaajat lähettävät pyyntöjä `MSG_ATTACK`, `MSG_REST` tai `MSG_JOIN_REQUEST`, ja ohjaava pelaaja tarkistaa ne, toteuttaa toiminnot ja lähettää koko tilannekuvan kaikille. Ohjausvastuu on pelaajalla, jonka verkkotunniste on pienin. Jokainen peliasiakas selvittää tämän itse metodilla `Player.GetAllPlayers()`. Tila säilyy vain muistissa niin kauan kuin instanssissa on joku, jolla on viimeisin tilannekuva, ja häviää kaikkien poistuessa. Lisää pysyvä tallennus `FileStorage`-rajapinnalla, jos tilan on säilyttävä pidempään. Skripti käyttää `LocalPlayer.PlayerObject`-ominaisuutta, `Player.GetAllPlayers()`-metodia ja `Networking`-rajapintaa, ja se on tarkoitettu maailmaan.

## Skenen asetukset [#scene-setup]

Lisää kaksi TMP-tekstikenttää, `partyLabel` ryhmän kaikkien jäsenten hahmoarvojen luettelolle ja `statusLabel` toimintojen palautetekstille. Lisää myös Attack- ja Rest-painikkeet ja kytke ne attribuutilla `[ExternallyVisible]` merkittyihin metodeihin `OnAttackClicked` ja `OnRestClicked`. Lisää `NetworkedRpg`-komponentti maailman GameObject-objektiin ja vedä kumpikin tekstikenttä komponentin vastaavaan kenttään.

## Ohjausvastuun valinta [#authority-model]

`Networking.GetInstanceOwner()` olisi luonteva tapa valita ohjaava pelaaja, mutta pelin nykyisessä buildissa se on paikkamerkki, joka ei palauta todellista pelaajaa. Siksi ehto `GetInstanceOwner() == LocalPlayer.PlayerObject` ei täyty millään peliasiakkaalla. Skripti valitsee ohjaavan pelaajan itse. `GetAuthority()` palauttaa metodin `Player.GetAllPlayers()` luettelosta sen pelaajan, jonka verkkotunniste on pienin. Palvelin jakaa verkkotunnisteet, jotka näkyvät kaikille peliasiakkaille samoina, joten kaikki peliasiakkaat valitsevat saman pelaajan. Älä käytä metodin `GetAllPlayers()` palautusjärjestystä valintaan, sillä järjestys vaihtelee peliasiakkaiden välillä.

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant E as Everyone else
  P->>O: MSG_ATTACK or MSG_REST
  Note over O: DoAttackLocally(sender) or DoRestLocally(sender)
  O->>E: BroadcastState()
  Note over O: The authority's own actions run DoAttackLocally(me), then BroadcastState()
  Note over E: Check sender == GetAuthority(),<br/>replace party[] with the payload, refresh the UI
```

## Viestiprotokolla [#message-protocol]

| Viestitunniste | Nimi | Lähettäjä → vastaanottaja | Viestin sisältö |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | kuka tahansa → ohjaava pelaaja | (tyhjä) |
| 2 | `MSG_STATE` | ohjaava pelaaja → kaikki | jäsenten määrä (`int`) + 18 tavua jäsentä kohti |
| 3 | `MSG_ATTACK` | kuka tahansa → ohjaava pelaaja | (tyhjä) |
| 4 | `MSG_REST` | kuka tahansa → ohjaava pelaaja | (tyhjä) |

Kunkin jäsenen tiedot vievät 18 tavua:

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Neljän pelaajan tilannekuva vie 77 tavua. Viestitunniste vie yhden tavun, jäsenten määrä neljä tavua ja jäsenten tiedot 4 × 18 tavua. `BufferWriter` luodaan täsmälleen tällä kapasiteetilla (`5 + party.Count * 18`), ja puskuri kasvaa tarvittaessa.

## Toteutusperiaatteet [#design-notes]

Säilytä ryhmän tila tiiviissä tietuerakenteessa (`PartyMember`), johon kuuluvat vain synkronoitavat kentät. Jätä objektiviitteet, kuten `Player` ja `Transform`, synkronoitavan tilan ulkopuolelle, sillä ne ovat merkityksellisiä vain sillä peliasiakkaalla, jolla viitteet ovat. Lähetä `netId` ja hae tarvittaessa pelaaja paikallisesti metodilla `Player.GetAllPlayers()`. Käytä pelaajan tunnistamiseen metodia `GetNetworkId()` (istuntokohtainen) tai `GetUserId()` (pysyvä, edellyttää oikeutta `AccessUserIdentity`). Älä käytä metodia `GetUsername()`, sillä käyttäjänimet voivat muuttua.

Ryhmän tila säilyy, vaikka ohjausvastuu vaihtuu. Pelaajan poistuessa `OnPlayerLeft` kutsuu metodia `IsAuthority(player)` niin, että tarkistus ohittaa poistuvan pelaajan, sillä tämä saattaa yhä näkyä pelaajalistalla tapahtuman aikana. Jos lähtijä oli ohjaava pelaaja, tarkistuksen läpäisee nyt pelaaja, jolla on seuraavaksi pienin verkkotunniste. Uudella ohjaavalla pelaajalla on jo viimeisin vastaanotettu tilannekuva, joten hän lisää itsensä ryhmään tarvittaessa, poistaa lähteneen jäsenen ja lähettää uuden tilannekuvan kaikille. Tilannekuvat saavat korvata toisiaan. Jos juuri liittyneen pelaajan `MSG_JOIN_REQUEST` risteää matkalla olevan `MSG_STATE`-viestin kanssa, pelaaja saa kaksi tilannekuvaa lyhyen ajan sisällä ja jälkimmäinen jää voimaan.

Hyväksy `MSG_STATE` vain senhetkiseltä ohjaavalta pelaajalta tarkistamalla ehto `sender == GetAuthority()` ennen muutoksia. Tarkista myös taulukon rajat viestiä vastaanotettaessa. Haitallinen lähettäjä voisi ilmoittaa jäsenmääräksi `count = 2147483647`, joten aseta määrälle järkevä yläraja (tässä 64) ennen muistin varaamista.

Lähetä tilannekuva kaikille vain, kun tila todella muuttuu (hyökkäys osuu, pelaaja liittyy tai poistuu tai ohjausvastuu siirtyy). Älä lähetä sitä joka ruudulla. Koko tilannekuva on tässä mittakaavassa riittävän pieni ja helpompi toteuttaa kuin erilliset muutosviestit jokaiselle hahmoarvolle. Muutosviesteistä alkaa olla hyötyä, kun jäseniä on satoja tai synkronoitava tila sisältää tarkkoja sijaintitietoja.

Harkitse tarkkaan ennen `party`-listan pysyvää tallentamista `FileStorage`-rajapinnalla. Pysyvä tallennus mutkistaa tilan siirtämistä uudelle ohjaavalle pelaajalle, kun edellinen poistuu. Lisää se vain, jos pelin suunnittelu sitä edellyttää, ja ratkaise ensin, miten tilan siirto silloin toimii.

## Testaus [#test-it]

Lähetä maailma ja liity samaan instanssiin vähintään kahdelta peliasiakkaalta (muita pelaajia tai toisia käyttäjätilejä). Build & Test lataa maailman vain paikalliselle peliasiakkaalle.

1. Jokaisen peliasiakkaan ryhmän tekstikentässä näkyvät kaikki jäsenet verkkotunnisteineen.
2. Paina Attack peliasiakkaalla, jonka pelaajalla ei ole ohjausvastuuta. Pelaajan kokemuspisteet kasvavat kaikilla peliasiakkailla, kun ohjaava pelaaja on toteuttanut toiminnon.
3. Pyydä uutta pelaajaa liittymään. Hän ilmestyy ryhmään tasolla 1.
4. Pyydä ohjaavaa pelaajaa poistumaan. Seuraavaksi pienimmän verkkotunnisteen saanut pelaaja ottaa ohjausvastuun, säilyttää ryhmän tilan ja poistaa lähteneen pelaajan.

## Tarkistin [#validator]

Liitä `NetworkedRpg.cs` [skriptien tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skripti määrittelee pelitapahtumat `OnPlayerJoined` ja `OnPlayerLeft`.

`PartyMember` on attribuutilla `[Serializable]` merkitty tietuerakenne, jonka kentät ovat perustyyppisiä, joten `List<PartyMember>` voidaan merkitä attribuutilla `[WasmSerialized]`. Muiden itse määriteltyjen serialisoitavien tyyppien tavoin se määritellään avainsanalla `partial`, jotta CCK voi luoda sen tallentamiseen tarvittavan koodin.

## Laajennusideoita [#extending-it]

| Laajennus | Idea |
| --- | --- |
| Ryhmän säilyttäminen pelikertojen välillä | Ohjaava pelaaja kirjoittaa `party`-listan rajapinnalla `FileStorage` aina, kun tilannekuva lähetetään kaikille. Seuraava ohjaava pelaaja lataa tilan metodilla `Load()` ottaessaan vastuun. Päätä, kuuluuko tila maailmalle vai tietyille käyttäjille. |
| Ei-pelattavat vihollishahmot | Simuloi niitä ohjaavan pelaajan peliasiakkaalla. Sisällytä hahmot `party`-listaan käyttämällä negatiivista arvoa ilmaisevaa `netId`-arvon etumerkkibittiä. Peliasiakkaiden toiminnot eivät voi kohdistua niihin. |
| Esinevalikoima ja saaliin ilmestyminen | Säilytä esineet jäsenkohtaisessa erillisessä taulukossa (taulukkokentän lisääminen estäisi `PartyMember`-tyyppiä olemasta pelkistetyistä arvoista koostuva tietuerakenne) ja lähetä muutosviesti, kun saalista ilmestyy. |
| Ryhmäkeskustelu | Lisää viestitunniste `MSG_CHAT`, jonka mukana kulkee metodilla `BufferWriter.Write(string)` kirjoitettu merkkijono. Ohjaava pelaaja välittää viestin kaikille, jolloin roskaviestit voi suodattaa. |

## Koko lähdekoodi [#full-source]

Lähdekoodin voi myös ladata osoitteesta [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class NetworkedRpg : WasmBehaviour
{
    [Serializable]
    public partial struct PartyMember
    {
        public short netId;
        public int hp;
        public int maxHp;
        public int level;
        public int xp;
    }

    public TextMeshProUGUI partyLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private List<PartyMember> party = new();

    private const byte MSG_JOIN_REQUEST = 1;
    private const byte MSG_STATE        = 2;
    private const byte MSG_ATTACK       = 3;
    private const byte MSG_REST         = 4;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        if (IsAuthority()) EnsureSelfInParty();
        else SendJoinRequest();
        Refresh();
    }
    void OnDestroy() { Networking.OnReceiveMessage -= HandleMessage; }

    public void OnPlayerJoined(Player player)
    {
        if (!IsAuthority()) return;
        BroadcastState();
    }
    public void OnPlayerLeft(Player player)
    {
        // If the authority left, the next lowest network id takes over here.
        if (player == null || !IsAuthority(player)) return;
        EnsureSelfInParty();
        RemoveMember(player.GetNetworkId());
        BroadcastState();
    }

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        if (IsAuthority())
        {
            DoAttackLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_ATTACK);
        }
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        if (IsAuthority())
        {
            DoRestLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_REST);
        }
    }

    // --- owner-side logic ---

    private void DoAttackLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        int xpGain = UnityEngine.Random.Range(10, 26);
        pm.xp += xpGain;
        while (pm.xp >= 100 + (pm.level - 1) * 50)
        {
            pm.xp -= 100 + (pm.level - 1) * 50;
            pm.level++;
            pm.maxHp += 10;
            pm.hp = pm.maxHp;
        }
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} +{xpGain} xp");
    }

    private void DoRestLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        pm.hp = pm.maxHp;
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} rested");
    }

    private void EnsureSelfInParty()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;
        EnsureMember(me.GetNetworkId());
    }

    private void EnsureMember(short netId)
    {
        if (FindIndex(netId) >= 0) return;
        party.Add(new PartyMember { netId = netId, hp = 100, maxHp = 100, level = 1, xp = 0 });
    }

    private void RemoveMember(short netId)
    {
        int idx = FindIndex(netId);
        if (idx >= 0) party.RemoveAt(idx);
    }

    private int FindIndex(short netId)
    {
        for (int i = 0; i < party.Count; i++) if (party[i].netId == netId) return i;
        return -1;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_JOIN_REQUEST:
                if (!IsAuthority()) return;
                EnsureMember(sender.GetNetworkId());
                BroadcastState();
                break;

            case MSG_ATTACK:
                if (!IsAuthority()) return;
                DoAttackLocally(sender);
                BroadcastState();
                break;

            case MSG_REST:
                if (!IsAuthority()) return;
                DoRestLocally(sender);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender != owner) return;
                r.Read(out int count);
                if (count < 0 || count > 64) return;
                party.Clear();
                for (int i = 0; i < count; i++)
                {
                    r.Read(out short nid);
                    r.Read(out int hp);
                    r.Read(out int maxHp);
                    r.Read(out int lvl);
                    r.Read(out int xp);
                    party.Add(new PartyMember { netId = nid, hp = hp, maxHp = maxHp, level = lvl, xp = xp });
                }
                Refresh();
                break;
        }
    }

    private void SendTag(byte tag)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(tag);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendJoinRequest() => SendTag(MSG_JOIN_REQUEST);

    private void BroadcastState()
    {
        using var w = new BufferWriter(5 + party.Count * 18);
        w.Write(MSG_STATE);
        w.Write(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            w.Write(pm.netId);
            w.Write(pm.hp);
            w.Write(pm.maxHp);
            w.Write(pm.level);
            w.Write(pm.xp);
        }
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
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

    // --- UI ---

    private void Refresh()
    {
        if (partyLabel == null) return;
        var sb = new System.Text.StringBuilder(party.Count * 48);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            sb.Append('#').Append(pm.netId)
              .Append("  Lvl ").Append(pm.level)
              .Append("  HP ").Append(pm.hp).Append('/').Append(pm.maxHp)
              .Append("  XP ").Append(pm.xp)
              .Append('\n');
        }
        partyLabel.text = sb.ToString();
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Aiheesta lisää [#related]

[Verkkoliikenne](../../networking.md)-sivulla käsitellään SendType-tyyppiä, viestien osoittamista ja viestikoon rajoja. [Pelaajatapahtumat](../../events.md#player-events)-osiossa luetellaan `OnPlayerJoined` ja `OnPlayerLeft`, joiden varaan ohjausvastuun siirto perustuu. Yksinkertaisempi esimerkki tilakoneesta, jossa ohjausvastuu on yhdellä pelaajalla, löytyy [vuoropelistä](turn-based.md).
