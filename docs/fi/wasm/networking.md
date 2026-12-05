---
title: Verkkoliikenne
description: Miten CVR:n WASM-skriptit lähettävät tavumuotoisia viestejä muille pelaajille ja miten peli kokoaa viestejä eriin, rajoittaa liikennettä ja hylkää viestejä.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Skripti viestii muilla peliasiakkailla ajettavien kopioidensa kanssa metodilla `Networking.SendMessage`. Metodi lisää viestin tavut jonoon joko kaikille muille pelaajille tai annetuille pelaajien verkkotunnisteille. CVR kokoaa kunkin virtuaalikoneen jonosta modien verkkoviestejä joka verkkoaskeleella. Virtuaalikonetta kohti jatkuva lähetysnopeus on 8 kt/s, lähetyspiikin raja 32 kt ja jonon koko enintään 256 kt. Yhden viestin sisältö saa olla enintään 8113 tavua.

Rajapinta on molemmissa linkittäjissä, joten sitä voi käyttää maailmoissa, esineissä ja avatareissa. Nykyisessä peliversiossa avatarin käyttäjän kopion lähettämät viestit eivät koskaan saavu muille saman avatarin kopioille. Katso [Erälähetys ja jonon käsittely](#batching-and-flushing).

## Vierasmoduulin rajapinta

Vierasmoduulin rajapinta on `WasmScripting.Networking` (`WasmScripting.Networking`).

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

Viestin sisältö pakataan yleensä sivulla [BufferReader ja BufferWriter](api/buffer-reader-writer.md) kuvatuilla työkaluilla.

## Isännän tuonnit

Kaikki alla olevat tuonnit ovat moduulissa `CVR`, ja ne tulevat luokasta `NetworkingBindings`. Yksikään niistä ei kutsu metodia `CheckAccess`.

| Tuonti | Allekirjoitus | Huomautukset |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` on verkkotunnisteiden `short`-taulukko. Tyhjä taulukko lähettää viestin kaikille muille pelaajille. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Katso [Tavurajat](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Paikkamerkki, joka palauttaa tässä koontiversiossa kahvan `0` sellaisenaan. Vierasmoduuli saa `Player`-kääreen, joka ei viittaa oikeaan pelaajaan. Vaihtoehdot ovat kohdassa [Ohjausvastuun jakaminen](#authority-patterns). |
| `Networking_get_Ping_1` | `() -> i32` | Pelipalvelinyhteyden viive millisekunteina. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Palauttaa tässä koontiversiossa arvon 0. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Nykyinen Unix-aika millisekunteina vähennettynä käynnistysajalla. Tässä koontiversiossa tulos on siis nykyinen Unix-aika. |

Vierasmoduuli käsittelee `loopback`-lipun itse. Lippua ei välitetä isännälle.

## Toimitustavat

Toimitustavat määritellään luettelotyypissä `SendType`.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Isäntä erottaa vain luotettavan ja epäluotettavan toimituksen. `Reliable` käyttää luotettavaa toimitusta, ja molemmat muut arvot käyttävät epäluotettavaa toimitusta. Käytä `Reliable`-toimitustapaa yksittäisiin tapahtumiin, kuten kierroksen päättymiseen tai painikkeen painallukseen. Käytä `Unreliable`-toimitustapaa usein päivittyvään tilaan, josta vain uusin arvo merkitsee. Lisää oma järjestysnumero, jos epäluotettavasti lähetetyn datan järjestyksellä on väliä.

## Lähettäminen

`WasmNetworkManager.SendMessage` hylkää viestin ilmoittamatta siitä, jos peliasiakas ei voi juuri nyt lähettää (`TempNetworkManager.CanSendMessage()` palauttaa epätoden), viestin sisältö ja 15 tavua otsakkeita ylittävät yhteensä 8128 tavua tai virtuaalikoneen jono kasvaisi yli 262144 tavuun. Viesti hylätään myös, jos annoit vastaanottajaluettelon eikä yksikään sen tunnisteista kuulu peliasiakkaan tuntemalle toiselle pelaajalle.

Peliasiakkaasi oma tunniste poistetaan vastaanottajaluettelosta. Jos listalla on yli 28 pelaajaa, viesti jaetaan useaan kopioon ja kopiot lisätään jonoon.

## Erälähetys ja jonon käsittely

`FlushMessages` ajetaan Unityn päivityssilmukan `Initialization`-vaiheessa. Metodi käsittelee kunkin virtuaalikoneen näin.

1. Vähentää lähetettyjen tavujen laskurista 8192 tavua sekunnissa.
2. Odottaa seuraavaa lähetyshetkeä, joka on `1 / MetaPort.SystemTickRate` sekuntia edellisen lähetyshetken jälkeen.
3. Tyhjentää koko jonon, jos peliasiakas ei voi lähettää.
4. Kokoaa peräkkäiset jonossa olevat viestit samaan lähetyserään, jos niillä on sama toimitusluotettavuus ja samat vastaanottajat. Erä saa olla enintään 8128 tavua, ja siihen kuuluu 11 tavun eräotsake sekä 4 tavua viestiä kohti.
5. Jättää erän jonoon ja lopettaa käsittelyn tältä verkkoaskeleelta, jos erä nostaisi laskurin yli 32768 tavuun.

Jokainen lähetyserä sisältää virtuaalikoneen `NetworkId`-tunnisteen. Muilla peliasiakkailla erä toimitetaan vain virtuaalikoneelle, jolla on sama tunniste. Tunniste on sisällön juuriobjektin nimen tiiviste (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` DLL:ssä `Assembly-CSharp.dll`). Maailman ja esineen juuriobjektilla on sama nimi kaikilla peliasiakkailla, joten niiden kopioiden tunnisteet täsmäävät.

Avatarin kopioiden tunnisteet voivat erota nykyisessä peliversiossa. Avatarin juuri on pelaajaobjekti, jonka alla avatar on. Muilla peliasiakkailla objektin nimenä on avatarin käyttäjän käyttäjätunniste. Käyttäjän omalla peliasiakkaalla objektin nimi on `_PLAYERLOCAL`, ja kun avatar latautuu, objektin tagi on jo vaihtunut arvosta `Player` arvoon `LocalPlayer`. Käyttäjätunnisteen valitseva koodihaara jää siksi ajamatta. Käyttäjän kopio saa eri verkkotunnisteen kuin kaikki muut kopiot. Muut peliasiakkaat hylkäävät käyttäjän avatarin lähettämät viestit, tai viestit päätyvät vastaanottajan oman avatarin skriptille, jos sellainen on. Käyttäjän kopiolle osoitetut viestit eivät saavu perille. Kahden katsojan peliasiakkailla olevilla kopioilla on keskenään sama tunniste, joten ne voivat viestiä keskenään. Jos tarvitset avatarille verkkoliikennettä, sijoita sitä hoitava koodi avatariin kiinnitettävään esineeseen kuten esimerkissä [Asusteiden vaihto](/wasm/examples/avatar/accessory-toggle/).

## Vastaanottaminen

Vastaanottavalla peliasiakkaalla peli etsii virtuaalikoneen `NetworkId`-tunnisteen perusteella, hakee lähettäjän `Player`-objektin ja kutsuu vierasmoduulin vientiä `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` kerran viestiä kohti. Vienti laukaisee vierasmoduulissa tapahtuman `Networking.OnReceiveMessage`.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Peliasiakas ohittaa viestit pelaajilta, joita se ei vielä tunne.

## Tavurajat

Luokan `WasmNetworkManager` vakiot määrittävät seuraavat rajat.

| Vakio | Arvo | Merkitys |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Jatkuva lähetysnopeus virtuaalikonetta kohti. |
| `MaxBytesSendSpike` | 32768 | Lähetettyjen tavujen laskurin yläraja lähetyspiikissä. |
| `MaxBytesQueued` | 262144 | Jonon enimmäiskoko virtuaalikonetta kohti. |
| `MaxBatchBytes` | 8128 | Lähetyserän enimmäiskoko. Yhden viestin sisältö saa olla enintään 8113 tavua. |

`WillMessageBeDropped(size)` palauttaa toden, jos jono kasvaisi yli rajansa tai jos `size + 15 > 8128`. Lähetyspiikin tilanteen näet kutsulla `NetworkCloggedPercentage()`. Harvenna lähetyksiä niin kauan kuin arvo pysyy korkeana. Arvoa ei rajata yhteen, joten se voi ylittää sen.

Pidä usein toistuvat viestit pieninä ja käytä niille epäluotettavaa toimitusta. Jaa yli noin 8 kt:n viestit tunnisteilla merkittyihin osiin, jotka vastaanottaja kokoaa uudelleen. Jätä vähemmän tärkeät päivitykset väliin, kun `NetworkCloggedPercentage()` kasvaa.

## Vastaanottajien valinta

Osoita viesti pelaajalle metodin `Player.GetNetworkId()` palauttamalla `short`-verkkotunnisteella. Saat pelaajat lueteltua metodilla `Player.GetAllPlayers()` tai `Player.GetRemotePlayers()`. Kun tunnisteluettelo on tyhjä tai null, viesti lähetetään instanssin kaikille muille pelaajille. Lähettäjä saa oman viestinsä takaisin vain, jos annat argumentin `loopback: true`.

## Ohjausvastuun jakaminen

Yksinkertaisimmassa mallissa yksi pelaaja vastaa jaetun tilan kirjoittamisesta ja muut vain lukevat sitä. Maailmassa luonteva valinta olisi instanssin omistaja, mutta `Networking.GetInstanceOwner()` on nykyisessä peliversiossa pelkkä paikkamerkki. Isäntäfunktio luokassa `WasmScripting.NetworkingBindings` (DLL `Assembly-CSharp.dll`) palauttaa kahvan `0` sellaisenaan. Vierasmoduuli saa siten `Player`-kääreen, joka ei viittaa oikeaan pelaajaan, ja `GetInstanceOwner() == LocalPlayer.PlayerObject` on epätosi kaikilla peliasiakkailla. `OnInstanceOwnerChange` laukeaa vasta omistajan vaihtuessa, eikä skripti saa tietoa aiemmasta omistajasta.

Anna jokaisen peliasiakkaan valita sama ohjaava pelaaja itsenäisesti. `Player.GetAllPlayers()` luettelee muut pelaajat sekä paikallisen pelaajan. Palvelin antaa pelaajille verkkotunnisteet, joten ne ovat samat kaikilla peliasiakkailla. Valitse pelaaja, jonka verkkotunniste on pienin. Näin kaikki peliasiakkaat päätyvät samaan valintaan ilman viestejä.

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

Tarkista `IsAuthority()` ennen jokaista paikallista kirjoitusta ja hyväksy vastaanotettu tila vain, kun `sender == GetAuthority()`. Ohjaava pelaaja lähettää nykyisen tilan uudelle pelaajalle tapahtumassa `OnPlayerJoined`. Tapahtumassa `OnPlayerLeft` poistuva pelaaja voi vielä olla mukana `GetAllPlayers()`-luettelossa, joten anna poistuva pelaaja argumenttina `ignore`. Jos ohjaava pelaaja poistui, seuraavaksi pienimmän tunnisteen pelaaja läpäisee tarkistuksen heti ja lähettää hallussaan olevan tilan uudelleen. Näin kaikilla säilyy sama tila. `GetAllPlayers()` palauttaa pelaajat eri järjestyksessä eri peliasiakkailla. Kun jaat pelaajat joukkueisiin tai päätät vuorojärjestyksen, lajittele tai vertaa pelaajia verkkotunnisteen perusteella. Koko malli on käytössä esimerkeissä [Verkossa synkronoitava laskuri](examples/06-networked-counter.md), [Vuoropeli](examples/world/turn-based.md) ja [Verkossa pelattava roolipeli](examples/world/networked-rpg.md).

Esineessä ohjausvastuu kuuluu luontevasti pelaajalle, joka toi esineen maailmaan. Tunnista hänet tarkistuksella `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` ja vertaa vastaanottavassa päässä lähettäjää kutsun `Prop.GetCurrentProp().GetSpawner()` tulokseen.

Toisessa mallissa kukin pelaaja kirjoittaa vain omaa tilaansa. Malli on kevyt, mutta päivitykset voivat saapua väärässä järjestyksessä, joten lisää aikaleima tai järjestysnumero. Kolmannessa mallissa lähetät yksittäiset toiminnot luotettavasti ja annat kunkin peliasiakkaan toteuttaa ne itse.

Mallista riippumatta esineiden ja avatarien skriptit ajetaan jokaisella peliasiakkaalla, jolle sisältö on ladattu. Jos haluat, että vain esineen maailmaan tuonut pelaaja lähettää viestejä, tarkista esineessä `WasmUtils.GetOwnerContext()`. Avatarissa kutsu palauttaa nykyisessä peliversiossa arvon `None`, joten vertaa avatarissa kutsun `Avatar.GetCurrentAvatar().GetWearer()` tulosta arvoon `LocalPlayer.PlayerObject`.

## Esineet

Nykyisessä peliversiossa esineen verkkoliikenne kulkee samaa reittiä kuin maailman verkkoliikenne. Esineen virtuaalikone käyttää samaa `WasmScripting.WasmNetworkManager`-koodia ja samoja vakioita kuin maailman virtuaalikone. Koska tuonneissa ei tehdä käyttöoikeustarkistusta, sekä esineen maailmaan tuoneen pelaajan kopio että jokainen katsojan kopio voivat lähettää viestejä.

| Kysymys | Vastaus nykyisessä peliversiossa |
| --- | --- |
| Budjetti | Kutakin virtuaalikonetta eli ladattua esineinstanssia kohti jatkuvasti 8192 tavua sekunnissa, lähetyspiikissä 32768 tavua, jonossa 262144 tavua ja viestiä kohti 8113 tavua. |
| Kuka saa viestin | Saman esineinstanssin kopiot muilla peliasiakkailla. Lähetyserässä kulkee virtuaalikoneen `NetworkId`, joka on sisältöjuuren nimen tiiviste. |
| Myöhemmin liittyvät pelaajat | Isäntä ei tallenna viestihistoriaa, joten myöhemmin latautuva kopio saa vain latautumisen jälkeen lähetetyt viestit. Pyydä nykyinen tila esineen maailmaan tuoneelta pelaajalta metodissa `Start`. |
| Esineen siirtäminen | Pelin oma esineiden synkronointi toimii erillään luokasta `WasmNetworkManager` ja sen budjetista. Vielä ei ole varmistettu, synkronoiko peli juuriobjektin liikkeen, jos sitä siirretään pelkällä skriptillä. Sisällöntuottajien mukaan liike synkronoituu, kun esineessä on myös `CVRParameterStream` käytössä esineen maailmaan tuoneen pelaajan peliasiakkaalla. Testaa tämä ennen kuin luotat synkronointiin. |
| Hylkäys ilman ilmoitusta | `SendMessage` palaa ilman virhettä, jos peliasiakas ei voi lähettää, viesti ylittää 8113 tavua, jono kasvaisi yli 262144 tavuun tai vastaanottajaluettelossa on vain oma tunnisteesi tai tuntemattomia pelaajatunnisteita. Yhteyden katketessa jono tyhjennetään. |

Koska jokainen kopio voi lähettää, lähetä jaetun tilan päivitykset vain, kun `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Vertaa vastaanottavassa päässä lähettäjää kutsun `Prop.GetCurrentProp().GetSpawner()` tulokseen. Esimerkki [Nopanheitin](examples/prop/dice-roller.md) tekee molemmat.

## Lähde

| Lähde | Sisältö |
| --- | --- |
| `NetworkingBindings` | Isännän tuonnit |
| `WasmNetworkManager` | Jono, erälähetys, budjetit ja viestien vastaanotto |
| `SendType` | Toimitustavat |
| `WasmScripting.Networking` | Vierasmoduulin rajapinta |

## Aiheeseen liittyvää

[BufferReader ja BufferWriter](api/buffer-reader-writer.md) kertoo, miten pakkaat viestin sisällön. [Tapahtumat](events.md) luettelee ohjausvastuun siirrossa käytettävät tapahtumat `OnPlayerJoined` ja `OnPlayerLeft`. Kaikki budjetit löytyvät sivulta [Rajoitukset](limits.md).
