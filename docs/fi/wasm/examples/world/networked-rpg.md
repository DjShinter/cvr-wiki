---
title: Verkossa pelattava roolipeli
description: Maailmassa pelattava monen pelaajan roolipeli, jossa ryhmää ohjaa pienimmän verkkotunnisteen saanut pelaaja. Ryhmän jäsenet saavat kokemuspisteitä, nousevat uusille tasoille ja näkevät toistensa hahmoarvot synkronoidusta tilannekuvasta.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

[Roolipelin](rpg.md) moninpeliversiossa maailmaan voi koota enintään 64 pelaajan ryhmän. Ohjaava pelaaja ylläpitää ryhmän yhteistä tilaa (`List<PartyMember>`) ja käsittelee kaikki toiminnot. Kun joku muista pelaajista lähettää pyynnön `MSG_ATTACK`, `MSG_REST` tai `MSG_JOIN_REQUEST`, ohjaava pelaaja tarkistaa pyynnön, toteuttaa hyväksytyn toiminnon ja lähettää koko tilannekuvan kaikille.

Ohjausvastuu kuuluu pelaajalle, jonka verkkotunniste on pienin. Kukin peliasiakas selvittää tämän itsenäisesti metodilla `Player.GetAllPlayers()`. Tila säilyy vain muistissa niin kauan kuin instanssissa on joku, jonka peliasiakkaalla on viimeisin tilannekuva. Tila häviää, kun kaikki poistuvat. Jos tilan on säilyttävä pidempään, lisää pysyvä tallennus `FileStorage`-rajapinnalla. Skripti käyttää `LocalPlayer.PlayerObject`-ominaisuutta, `Player.GetAllPlayers()`-metodia ja `Networking`-rajapintaa.

## Skenen asetukset [#scene-setup]

Lisää kaksi TMP-tekstikenttää, `partyLabel` kaikkien ryhmän jäsenten hahmoarvoille ja `statusLabel` toimintojen palautetekstille. Lisää Attack- ja Rest-painikkeet ja kytke ne vastaaviin `[ExternallyVisible]`-metodeihin `OnAttackClicked` ja `OnRestClicked`. Liitä `NetworkedRpg`-komponentti maailman juuriobjektiin.

## Ohjausvastuun valinta [#authority-model]

Instanssin omistajalle olisi luontevaa antaa ohjausvastuu, mutta pelin nykyisessä buildissa `Networking.GetInstanceOwner()` on paikkamerkki eikä palauta oikeaa pelaajaa. Ehto `GetInstanceOwner() == LocalPlayer.PlayerObject` ei siksi täyty millään peliasiakkaalla, joten skripti valitsee ohjaavan pelaajan itse. Metodi `GetAuthority()` hakee pelaajalistan kutsulla `Player.GetAllPlayers()` ja palauttaa pelaajan, jonka verkkotunniste on pienin. Palvelin antaa tunnisteet, ja ne näkyvät kaikille peliasiakkaille samoina, joten jokainen peliasiakas valitsee saman pelaajan. Jätä `GetAllPlayers()`-metodin palautusjärjestys huomiotta, sillä se vaihtelee peliasiakkaasta toiseen.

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

Viestissä kullekin jäsenelle varataan 18 tavua seuraavassa muodossa.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Neljän pelaajan tilannekuvan 77 tavusta yksi sisältää viestitunnisteen, neljä jäsenten lukumäärän ja 4 × 18 jäsenten tiedot. Kun skripti luo `BufferWriter`-objektin, se asettaa puskurin kapasiteetiksi juuri tarvittavan tavumäärän (`5 + party.Count * 18`). Puskuri kasvaa tarvittaessa.

## Toteutusperiaatteet [#design-notes]

Säilytä ryhmän tila tiiviissä tietuerakenteessa (`PartyMember`), johon kuuluvat vain synkronoitavat kentät. Jätä Unity-kahvat, kuten `Player` ja `Transform`, synkronoitavan tilan ulkopuolelle. Lähetä `netId` ja hae pelaaja tarvittaessa paikallisesti `Player.GetAllPlayers()`-metodilla. Käytä pelaajan tunnistamiseen `GetNetworkId()`-metodin istuntokohtaista tunnistetta tai `GetUserId()`-metodin pysyvää tunnistetta, joka edellyttää `AccessUserIdentity`-käyttöoikeutta. Käyttäjänimi voi muuttua, joten älä käytä tunnisteena `GetUsername()`-metodin palauttamaa arvoa.

Ryhmän tila säilyy, vaikka ohjausvastuu siirtyisi toiselle pelaajalle. Kun pelaaja poistuu, `OnPlayerLeft` välittää poistuvan pelaajan `IsAuthority(player)`-kutsuun, jotta tarkistus ohittaa hänet. Hän saattaa vielä näkyä pelaajalistalla tapahtuman käsittelyn aikana. Jos lähtijä oli ohjaava pelaaja, tarkistuksen läpäisee jäljelle jääneistä se, jonka verkkotunniste on pienin. Uusi ohjaava pelaaja jatkaa viimeksi saamastaan tilannekuvasta, lisää itsensä ryhmään, jos ei vielä kuulu siihen, poistaa lähteneen jäsenen ja lähettää päivitetyn tilannekuvan kaikille. Uusi tilannekuva saa korvata aiemman. Jos juuri liittyneen pelaajan `MSG_JOIN_REQUEST` lähtee, kun `MSG_STATE`-viesti on jo matkalla, pelaaja saa kaksi tilannekuvaa lähes peräkkäin, ja jälkimmäinen jää voimaan.

Hyväksy `MSG_STATE` vain senhetkiseltä ohjaavalta pelaajalta tarkistamalla ehto `sender == GetAuthority()` ennen tilan muuttamista. Tarkista viestiä lukiessa myös taulukon rajat. Koska haitallinen lähettäjä voi ilmoittaa jäsenmääräksi `count = 2147483647`, aseta jäsenmäärälle kohtuullinen yläraja ennen muistin varaamista. Tässä esimerkissä yläraja on 64.

Lähetä tilannekuva kaikille vain silloin, kun tila muuttuu, esimerkiksi hyökkäyksen osuessa, pelaajan liittyessä tai poistuessa tai ohjausvastuun siirtyessä. Älä lähetä tilannekuvaa joka ruudulla. Koko tilannekuva mahtuu tässä mittakaavassa pieneen viestiin ja on helpompi toteuttaa kuin erilliset muutosviestit jokaiselle hahmoarvolle. Muutosviesteistä alkaa olla hyötyä, kun jäseniä on satoja tai synkronointi kattaa tarkkoja sijaintitietoja.

Tallenna `party`-lista pysyvästi `FileStorage`-rajapinnalla vain, jos pelin suunnittelu sitä edellyttää. Ratkaise ensin, miten pysyvä tallennus toimii, kun ohjaava pelaaja poistuu ja tila on siirrettävä seuraavalle pelaajalle.

## Tarkistin [#validator]

Liitä `NetworkedRpg.cs` [skriptien tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skriptissä määritellään pelitapahtumat `OnPlayerJoined` ja `OnPlayerLeft`.

`PartyMember` on `[Serializable]`-tietuerakenne, jonka kentät ovat perustyyppisiä, joten `List<PartyMember>` voidaan merkitä `[WasmSerialized]`-attribuutilla. Tietuerakenne määritellään avainsanalla `partial`, jotta CCK:n lähdekoodigeneraattori voi täydentää sitä samalla tavoin kuin muitakin itse määriteltyjä serialisoitavia tyyppejä.

## Laajennusideat [#extending-it]

| Laajennus | Idea |
| --- | --- |
| Ryhmän säilyttäminen pelikertojen välillä | Ohjaava pelaaja kirjoittaa `party`-listan rajapinnalla `FileStorage` aina, kun hän lähettää tilannekuvan. Seuraava ohjaava pelaaja lataa tilan metodilla `Load()` ottaessaan vastuun. Päätä, kuuluuko tila maailmalle vai tietyille käyttäjille. |
| Vihollishahmot | Simuloi ei-pelattavia vihollishahmoja ohjaavan pelaajan peliasiakkaalla. Merkitse ne `party`-listassa arvon `netId` etumerkkibitillä niin, että tunniste on negatiivinen. Estä pelaajien toimintoja kohdistumasta niihin. |
| Esinevalikoima ja saalis | Säilytä kunkin jäsenen esineet omassa taulukossaan. Näin `PartyMember` pysyy tietuerakenteena, jonka kentät ovat perustyyppejä. Lähetä muutosviesti, kun saalista ilmestyy. |
| Ryhmäkeskustelu | Lisää viestitunniste `MSG_CHAT`. Kirjoita viestin merkkijono metodilla `BufferWriter.Write(string)`. Ohjaava pelaaja välittää viestin kaikille ja voi samalla suodattaa roskaviestit. |

## Koko lähdekoodi [#full-source]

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

[Verkkoliikenne](../../networking.md)-sivulla käsitellään SendType-tyyppiä, viestien osoittamista vastaanottajille ja MTU:ta. [Verkkotapahtumat](../../events.md#networking-events)-osiossa luetellaan muun muassa `OnPlayerJoined` ja `OnPlayerLeft`, joiden varaan ohjausvastuun siirto perustuu. Yksinkertaisempi esimerkki tilakoneesta, jossa ohjausvastuu on yhdellä pelaajalla, löytyy [vuoropelin](turn-based.md) toteutuksesta.
