---
title: Verkossa pelattava roolipeli
description: Maailmassa pelattava monen pelaajan roolipeli, jossa pienimmän verkkotunnisteen pelaaja ohjaa ryhmää ja synkronoi sen tilannekuvan. Ryhmän jäsenet kerryttävät kokemuspisteitä, nousevat tasolta toiselle ja näkevät toistensa hahmoarvot.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Tämä on [roolipelin](rpg.md) moninpeliversio, jossa samaan ryhmään voi kuulua enintään 64 pelaajaa. Ohjaava pelaaja ylläpitää ryhmän virallista tilaa (`List<PartyMember>`) ja käsittelee kaikki toiminnot. Muut pelaajat lähettävät pyyntöjä `MSG_ATTACK`, `MSG_REST` tai `MSG_JOIN_REQUEST`. Ohjaava pelaaja tarkistaa ja toteuttaa pyynnöt ja lähettää sitten koko tilannekuvan kaikille. Kukin peliasiakas etsii pienimmän verkkotunnisteen pelaajan metodilla `Player.GetAllPlayers()` ja valitsee hänet ohjaavaksi pelaajaksi. Tila säilyy vain muistissa. Se pysyy tallessa niin kauan kuin viimeisimmän tilannekuvan saanut pelaaja on instanssissa ja häviää, kun kaikki poistuvat. Jos haluat säilyttää tilan pidempään, lisää pysyvä tallennus rajapinnalla `FileStorage`. Skripti käyttää ominaisuutta `LocalPlayer.PlayerObject`, metodia `Player.GetAllPlayers()` ja rajapintaa `Networking`.

## Skenen asetukset

Lisää kaksi TMP-tekstikenttää. Näytä kentässä `partyLabel` ryhmän jäsenten hahmoarvot ja kentässä `statusLabel` palaute toiminnoista. Lisää painikkeet Attack ja Rest ja kytke ne vastaaviin `[ExternallyVisible]`-metodeihin `OnAttackClicked` ja `OnRestClicked`. Lisää `NetworkedRpg`-komponentti maailman juuriobjektiin.

## Ohjausvastuun valinta

Instanssin omistaja olisi luonteva valinta ohjaavaksi pelaajaksi. Pelin nykyisessä koontiversiossa `Networking.GetInstanceOwner()` on kuitenkin paikkamerkki, joka ei palauta oikeaa pelaajaa. Siksi ehto `GetInstanceOwner() == LocalPlayer.PlayerObject` jää epätodeksi kaikilla peliasiakkailla. Skripti valitsee ohjaavan pelaajan itse. `GetAuthority()` palauttaa metodin `Player.GetAllPlayers()` listaamista pelaajista sen, jolla on pienin verkkotunniste. Palvelin jakaa tunnisteet, joten kaikki peliasiakkaat näkevät samat tunnisteet ja päätyvät samaan pelaajaan. Jätä metodin `GetAllPlayers()` palautusjärjestys huomiotta, sillä se vaihtelee peliasiakkaasta toiseen.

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

## Viestiprotokolla

| Viestitunniste | Nimi | Lähettäjä → vastaanottaja | Viestin sisältö |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | kuka tahansa → ohjaava pelaaja | (tyhjä) |
| 2 | `MSG_STATE` | ohjaava pelaaja → kaikki | jäsenten määrä (`int`) + 18 tavua jäsentä kohti |
| 3 | `MSG_ATTACK` | kuka tahansa → ohjaava pelaaja | (tyhjä) |
| 4 | `MSG_REST` | kuka tahansa → ohjaava pelaaja | (tyhjä) |

Yhden jäsenen tiedot vievät 18 tavua alla olevassa muodossa.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Neljän pelaajan tilannekuva vie 77 tavua. Viestitunniste vie yhden tavun, jäsenten määrä neljä tavua ja jäsenten tiedot 4 × 18 tavua. `BufferWriter` luodaan juuri tämän kokoiseksi (`5 + party.Count * 18`), ja sen kapasiteetti kasvaa tarvittaessa.

## Toteutuksessa huomioitavaa

Säilytä ryhmän tila tiiviissä tietuerakenteessa (`PartyMember`), jossa on vain synkronoitavat kentät. Jätä Unity-kahvat, kuten `Player` ja `Transform`, pois synkronoitavasta tilasta. Lähetä `netId` ja etsi tarvittaessa pelaaja paikallisesti metodilla `Player.GetAllPlayers()`. Tunnista pelaaja metodilla `GetNetworkId()` (istuntokohtainen) tai `GetUserId()` (pysyvä, vaatii käyttöoikeuden `AccessUserIdentity`). Metodin `GetUsername()` palauttama käyttäjänimi voi muuttua.

Ryhmän tila säilyy ohjausvastuun siirtyessä. Kun pelaaja poistuu, `OnPlayerLeft` kutsuu metodia `IsAuthority(player)` ja antaa sille poistuvan pelaajan ohitettavaksi, sillä pelaaja voi vielä olla listalla tapahtuman käsittelyn aikana. Jos ohjaava pelaaja poistui, tarkistuksen läpäisee nyt pelaaja, jolla on jäljellä olevista pienin verkkotunniste. Hänellä on jo viimeksi vastaanottamansa tilannekuva. Hän lisää itsensä ryhmään tarvittaessa, poistaa lähteneen jäsenen ja lähettää uuden tilannekuvan kaikille. Uusi tilannekuva saa korvata aiemman. Jos uuden pelaajan `MSG_JOIN_REQUEST` kulkee ristiin matkalla olevan `MSG_STATE`-viestin kanssa, pelaaja saa kaksi tilannekuvaa pian peräkkäin ja jälkimmäinen jää voimaan.

Hyväksy `MSG_STATE` vain nykyiseltä ohjaavalta pelaajalta. Tarkista `sender == GetAuthority()` ennen muutoksia ja varmista viestiä lukiessasi, että pysyt taulukon rajojen sisällä. Haitallinen lähettäjä voi ilmoittaa määräksi `count = 2147483647`, joten aseta järkevä yläraja (tässä 64) ennen muistin varaamista.

Lähetä tilannekuva vain, kun tila muuttuu, esimerkiksi kun hyökkäys osuu, pelaaja liittyy tai poistuu tai ohjausvastuu siirtyy. Jätä ruutukohtaiset lähetykset pois. Yksi koko tilannekuva on yksinkertaisempi kuin erilliset hahmoarvojen muutosviestit ja tässä mittakaavassa riittävän pieni. Pelkkien muutosten lähettäminen alkaa kannattaa, kun jäseniä on satoja tai kun synkronoit tarkkoja sijaintitietoja.

Harkitse ennen kuin tallennat `party`-listan pysyvästi rajapinnalla `FileStorage`. Jos pelisi tarvitsee pysyvää tallennusta, suunnittele ensin, miten tallennus toimii, kun ohjaava pelaaja poistuu ja tila pitää siirtää seuraavalle pelaajalle.

## Tarkistin

Liitä `NetworkedRpg.cs` [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skripti määrittelee pelitapahtumat `OnPlayerJoined` ja `OnPlayerLeft`.

`PartyMember` on `[Serializable]`-tietuerakenne, jonka kentät ovat perustyyppejä. Siksi `List<PartyMember>` voidaan merkitä attribuutilla `[WasmSerialized]`. Kuten muutkin omat serialisoitavat tyypit, se on määritelty avainsanalla `partial`, jotta CCK:n lähdekoodigeneraattori voi täydentää sitä.

## Jatkoideoita

| Laajennus | Idea |
| --- | --- |
| Ryhmän säilyttäminen pelikertojen välillä | Ohjaava pelaaja kirjoittaa `party`-listan rajapinnalla `FileStorage` aina, kun hän lähettää tilannekuvan. Seuraava ohjaava pelaaja lataa tilan metodilla `Load()` ottaessaan vastuun. Päätä, kuuluuko tila maailmalle vai tietyille käyttäjille. |
| Vihollishahmot | Simuloi ei-pelattavia vihollishahmoja ohjaavan pelaajan peliasiakkaalla. Merkitse ne `party`-listassa arvon `netId` etumerkkibitillä niin, että tunniste on negatiivinen. Estä pelaajien toimintoja kohdistumasta niihin. |
| Esinevalikoima ja saalis | Säilytä kunkin jäsenen esineet omassa taulukossaan. Näin `PartyMember` pysyy tietuerakenteena, jonka kentät ovat perustyyppejä. Lähetä muutosviesti, kun saalista ilmestyy. |
| Ryhmäkeskustelu | Lisää viestitunniste `MSG_CHAT`. Kirjoita viestin merkkijono metodilla `BufferWriter.Write(string)`. Ohjaava pelaaja välittää viestin kaikille ja voi samalla suodattaa roskaviestit. |

## Koko lähdekoodi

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

## Katso myös

[Verkkoliikenne](../../networking.md) käsittelee SendType-tyyppiä, viestien osoittamista ja MTU:ta. Kohdassa [Verkkotapahtumat](../../events.md#networking-events) kuvataan ohjausvastuun siirtoon käytetyt tapahtumat `OnPlayerJoined` ja `OnPlayerLeft`. [Vuoropeli](turn-based.md) näyttää yksinkertaisemman tilakoneen, jossa ohjausvastuu on yhdellä pelaajalla.
