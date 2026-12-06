---
title: Verkkoliikenne
description: CVR:n WASM-skriptien tavumuotoisten viestien lähetys muille pelaajille sekä viestien eräkäsittely, lähetysrajat ja hylkäysperusteet.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Skripti viestii metodilla `Networking.SendMessage` muilla peliasiakkailla toimivien kopioidensa kanssa. Metodi lisää viestin tavut lähetysjonoon joko kaikille muille pelaajille tai verkkotunnisteiden perusteella valituille vastaanottajille. CVR kokoaa jokaisen virtuaalikoneen jonossa olevat viestit modien verkkoviesteiksi kerran kullakin verkkoaskeleella. Virtuaalikonetta kohti jatkuva lähetysnopeus on 8 kt/s, lähetyspiikin raja 32 kt ja jonon enimmäiskoko 256 kt. Yhteen viestiin mahtuu enintään 8 113 tavua sisältöä.

Koska rajapinta on käytettävissä kummassakin linkittäjässä, sitä voivat kutsua niin maailman, propin kuin avatarinkin skriptit. Nykyisessä buildissa saman avatarin muut kopiot eivät kuitenkaan saa avatarin käyttäjän peliasiakkaalta lähetettyjä viestejä. Rajoitus selitetään kohdassa [Lähetysjonon käsittely ja viestien erälähetys](#batching-and-flushing).

## Vierasmoduulin rajapinta [#guest-api]

Vierasmoduuli käyttää verkkoliikenteeseen luokkaa `WasmScripting.Networking`. Seuraavassa ovat `WasmScripting.Networking`-luokan julkiset jäsenet.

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

Viestin sisältö pakataan yleensä sivulla [BufferWriter ja BufferReader](api/buffer-reader-writer.md) kuvatuilla tyypeillä.

## Isännän tuonnit [#host-imports]

Moduulin `CVR` seuraavat tuonnit tulevat luokasta `NetworkingBindings`, eikä yksikään niistä kutsu metodia `CheckAccess`.

| Tuonti | Allekirjoitus | Huomautukset |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` on verkkotunnisteiden `short`-taulukko. Tyhjä taulukko lähettää viestin kaikille muille pelaajille. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Katso [Tavurajat](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Paikkamerkki, joka palauttaa tässä koontiversiossa kahvan `0` sellaisenaan. Vierasmoduuli saa `Player`-kääreen, joka ei viittaa oikeaan pelaajaan. Vaihtoehdot ovat kohdassa [Ohjausvastuun jakaminen](#authority-patterns). |
| `Networking_get_Ping_1` | `() -> i32` | Pelipalvelinyhteyden viive millisekunteina. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Palauttaa tässä koontiversiossa arvon 0. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Nykyinen Unix-aika millisekunteina vähennettynä käynnistysajalla. Tässä koontiversiossa tulos on siis nykyinen Unix-aika. |

`loopback`-lippu käsitellään kokonaan vierasmoduulissa, joten se ei välity isännälle.

## Toimitustavat [#delivery-modes]

Viestin toimitustapa valitaan luettelotyypin `SendType` arvoista.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Isäntä käsittelee arvon `Reliable` luotettavana toimituksena ja molemmat muut arvot epäluotettavana toimituksena. Valitse `Reliable` yksittäisille tapahtumille, kuten kierroksen päättymiselle tai painikkeen painallukselle, ja `Unreliable` usein päivittyvälle tilalle, josta tarvitaan vain uusin arvo. Lisää viestiin oma järjestysnumero, jos käytössä on epäluotettava toimitustapa ja viestien järjestyksellä on merkitystä.

## Viestien lähetys [#sending]

`WasmNetworkManager.SendMessage` hylkää viestin ilman virheilmoitusta neljässä tilanteessa. Lähetys voi sillä hetkellä olla estynyt (`TempNetworkManager.CanSendMessage()` palauttaa epätoden), viestin sisältö ja 15 tavun otsakkeet voivat yhdessä ylittää 8 128 tavua tai viesti voi kasvattaa virtuaalikoneen jonon yli 262 144 tavuun. Viesti hylätään myös, jos vastaanottajaluettelo on annettu mutta yksikään sen tunnisteista ei vastaa peliasiakkaan tuntemaa toista pelaajaa.

Lähettävän peliasiakkaan tunniste poistetaan vastaanottajaluettelosta. Jos luettelossa on yli 28 pelaajaa, jonoon lisätään viestistä useita kopioita, joista kukin osoitetaan osalle vastaanottajista.

## Lähetysjonon käsittely ja viestien erälähetys [#batching-and-flushing]

Unity suorittaa metodin `FlushMessages` päivityssilmukan `Initialization`-vaiheessa. Metodi käy seuraavat vaiheet läpi kullekin virtuaalikoneelle.

1. Lähetettyjen tavujen laskurista vähennetään 8 192 tavua sekunnissa.
2. Jonon käsittely jatkuu aikaisintaan `1 / MetaPort.SystemTickRate` sekuntia edellisen käsittelykerran jälkeen.
3. Jos peliasiakas ei voi lähettää viestejä, metodi tyhjentää koko jonon.
4. Metodi kokoaa jonossa peräkkäin olevat viestit samaan lähetyserään, jos sekä vastaanottajat että toimitustavan luotettavuus ovat samat. Erän 8 128 tavun enimmäiskokoon lasketaan mukaan 11 tavua erän otsakkeesta ja 4 tavua kutakin viestiä kohti.
5. Jos erä nostaisi laskurin yli 32 768 tavuun, metodi jättää erän jonoon ja lopettaa käsittelyn tältä verkkoaskeleelta.

Lähetyserän mukana kulkee virtuaalikoneen `NetworkId`-tunniste, ja muilla peliasiakkailla peli toimittaa erän vain samalla tunnisteella toimivalle virtuaalikoneelle. Tunniste lasketaan tiivisteenä sisällön juuriobjektin nimestä (luokka `ABI_RC.Systems.WasmScripting.WasmScriptingBridge` tiedostossa `Assembly-CSharp.dll`). Koska saman maailman tai propin juuriobjektilla on kaikilla peliasiakkailla sama nimi, myös kopioiden tunnisteet täsmäävät.

Nykyisessä buildissa avatarin verkkotunniste on käyttäjän omalla peliasiakkaalla eri kuin muilla. Avatarin juuriobjektina toimii hierarkiassa sen yläpuolella oleva pelaajaobjekti, joka on muilla peliasiakkailla nimetty avataria käyttävän pelaajan käyttäjätunnisteen mukaan. Käyttäjän omalla peliasiakkaalla objektin nimi on `_PLAYERLOCAL`, ja avatarin latautuessa objektin tagi on jo vaihtunut arvosta `Player` arvoon `LocalPlayer`. Siksi verkkotunnistetta laskettaessa ei suoriteta koodihaaraa, joka käyttäisi pelaajan käyttäjätunnistetta. Muut peliasiakkaat joko hylkäävät avatarin käyttäjän kopion lähettämät viestit tai toimittavat ne vastaanottajan oman avatarin skriptille, jos sellainen on. Käyttäjän kopiolle osoitetut viestit eivät saavu perille. Kahden muun pelaajan peliasiakkailla olevat kopiot voivat viestiä keskenään, koska niillä on sama verkkotunniste. Jos avatarin toiminta edellyttää verkkoviestintää, sijoita siitä vastaava koodi avatariin kiinnitettyyn propiin esimerkin [Asusteen kytkeminen](/wasm/examples/avatar/accessory-toggle/) tapaan.

## Viestien vastaanotto [#receiving]

Vastaanottava peliasiakas etsii virtuaalikoneen `NetworkId`-tunnisteen perusteella ja hakee lähettäjää vastaavan `Player`-objektin. Sen jälkeen se kutsuu vierasmoduulin vientifunktiota `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` kerran kutakin viestiä kohti, jolloin vierasmoduulissa laukeaa tapahtuma `Networking.OnReceiveMessage`.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Vastaanottava peliasiakas sivuuttaa viestin, jos lähettäjä ei vielä ole sen tiedossa.

## Tavurajat [#size-budget]

Luokan `WasmNetworkManager` vakiot määrittävät lähetysnopeuden sekä jonon, lähetyserän ja yksittäisen viestin kokorajat.

| Vakio | Arvo | Merkitys |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Jatkuva lähetysnopeus virtuaalikonetta kohti. |
| `MaxBytesSendSpike` | 32768 | Lähetettyjen tavujen laskurin yläraja lähetyspiikissä. |
| `MaxBytesQueued` | 262144 | Jonon enimmäiskoko virtuaalikonetta kohti. |
| `MaxBatchBytes` | 8128 | Lähetyserän enimmäiskoko. Yhden viestin sisältö saa olla enintään 8113 tavua. |

`WillMessageBeDropped(size)` palauttaa toden, jos viesti kasvattaisi jonon yli enimmäiskoon tai jos `size + 15 > 8128`. Metodi ei tarkista lähetettyjen tavujen laskuria. Tarkista laskurin tilanne kutsulla `NetworkCloggedPercentage()` ja harvenna lähetyksiä niin kauan kuin arvo on korkea. Paluuarvo voi ylittää yhden, sillä sitä ei rajata arvoon 1.

Pidä usein lähetettävät viestit pieninä ja valitse niille epäluotettava toimitustapa. Jaa noin 8 kt:n rajan ylittävät viestit tunnisteilla merkittyihin osiin, jotta vastaanottaja voi koota viestin uudelleen. Jätä vähemmän tärkeät päivitykset lähettämättä, kun `NetworkCloggedPercentage()` kasvaa.

## Vastaanottajien valinta [#addressing]

Käytä viestin osoittamiseen metodin `Player.GetNetworkId()` palauttamaa `short`-tyyppistä verkkotunnistetta. Hae pelaajat kutsulla `Player.GetAllPlayers()` tai `Player.GetRemotePlayers()`. Tyhjä tai null-arvoinen tunnisteluettelo osoittaa viestin instanssin kaikille muille pelaajille. Anna argumentti `loopback: true`, jos myös lähettäjän kuuluu saada oma viestinsä. Muuten viestiä ei palauteta lähettäjälle.

## Vastuu jaetusta tilasta [#authority-patterns]

Yksinkertaisimmassa mallissa yksi pelaaja päivittää jaettua tilaa ja muut vain lukevat sitä. Maailmassa luontevin valinta olisi instanssin omistaja, mutta `Networking.GetInstanceOwner()` on nykyisessä buildissa vasta paikkamerkki. Luokassa `WasmScripting.NetworkingBindings` (tiedosto `Assembly-CSharp.dll`) oleva isäntäfunktio palauttaa sellaisenaan kahvan `0`, joten vierasmoduulin saama `Player`-kääre ei viittaa pelaajaan eikä `GetInstanceOwner() == LocalPlayer.PlayerObject` toteudu millään peliasiakkaalla. Tapahtuma `OnInstanceOwnerChange` laukeaa vasta omistajan vaihtuessa, eikä skripti saa sitä ennen tietoa omistajasta.

Kukin peliasiakas voi valita tilasta vastaavan pelaajan itsenäisesti, kun kaikki käyttävät samaa sääntöä. `Player.GetAllPlayers()` palauttaa sekä paikallisen pelaajan että muut pelaajat, ja palvelimen antamat verkkotunnisteet ovat samat kaikilla peliasiakkailla. Valitse tilasta vastaavaksi se pelaaja, jonka verkkotunniste on pienin. Näin kaikki peliasiakkaat päätyvät samaan tulokseen ilman viestinvaihtoa.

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

Salli paikallinen tilan päivitys vain, jos `IsAuthority()` palauttaa toden, ja hyväksy vastaanotettu tila vain, jos `sender == GetAuthority()`. Tilasta vastaavan pelaajan peliasiakas lähettää nykyisen tilan uudelle pelaajalle tapahtuman `OnPlayerJoined` yhteydessä. Kun `OnPlayerLeft` laukeaa, poistuva pelaaja saattaa vielä olla mukana kutsun `GetAllPlayers()` palauttamassa luettelossa, joten anna poistuva pelaaja argumenttina `ignore`. Jos poistuva pelaaja vastasi tilasta, seuraavaksi pienimmän verkkotunnisteen saaneen pelaajan peliasiakas läpäisee tarkistuksen heti ja lähettää hallussaan olevan tilan muille. Näin tila pysyy samana kaikilla peliasiakkailla. `GetAllPlayers()` palauttaa pelaajat eri järjestyksessä eri peliasiakkailla, joten älä perusta esimerkiksi joukkuejakoa tai vuorojärjestystä pelaajien paikkaan luettelossa. Lajittele pelaajat verkkotunnisteen mukaan tai vertaa heidän verkkotunnisteitaan suoraan. Koko malli on käytössä esimerkeissä [Verkossa synkronoitava laskuri](examples/06-networked-counter.md), [Vuoropeli](examples/world/turn-based.md) ja [Verkossa pelattava roolipeli](examples/world/networked-rpg.md).

Propissa tilasta vastaa luontevasti sen maailmaan tuonut pelaaja, joten erillistä valintaa ei tarvita. Tunnista kyseisen pelaajan peliasiakas ehdolla `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` ja vertaa vastaanotetun viestin lähettäjää kutsun `Prop.GetCurrentProp().GetSpawner()` paluuarvoon.

Toisessa mallissa peliasiakas päivittää vain paikallisen pelaajan tilaa. Malli on kevyt, mutta päivitysten käsittelyjärjestys voi vaihdella, joten liitä kuhunkin päivitykseen aikaleima tai järjestysnumero. Kolmannessa mallissa yksittäiset toiminnot lähetetään luotettavasti, ja kukin peliasiakas toteuttaa ne itse.

Valitusta mallista riippumatta propin tai avatarin skripti toimii kaikilla peliasiakkailla, joilla sisältö on ladattu. Jos vain propin maailmaan tuoneen pelaajan peliasiakas saa lähettää viestejä, tarkista propin omistajakonteksti kutsulla `WasmUtils.GetOwnerContext()`. Avatarissa kutsu palauttaa nykyisessä buildissa arvon `None`, joten tunnista avatarin käyttäjän peliasiakas vertaamalla kutsun `Avatar.GetCurrentAvatar().GetWearer()` paluuarvoa arvoon `LocalPlayer.PlayerObject`.

## Propit [#props]

Nykyisessä buildissa propin verkkoliikenne toimii samoin kuin maailman, sillä molempien virtuaalikoneet käyttävät samaa luokkaa `WasmScripting.WasmNetworkManager` ja samoja vakioita. Koska tuonneissa ei tarkisteta käyttöoikeuksia, viestejä voi lähettää sekä propin maailmaan tuoneen pelaajan kopio että mikä tahansa muilla peliasiakkailla toimiva kopio.

| Kysymys | Vastaus nykyisessä peliversiossa |
| --- | --- |
| Budjetti | Kutakin virtuaalikonetta eli ladattua esineinstanssia kohti jatkuvasti 8192 tavua sekunnissa, lähetyspiikissä 32768 tavua, jonossa 262144 tavua ja viestiä kohti 8113 tavua. |
| Kuka saa viestin | Saman esineinstanssin kopiot muilla peliasiakkailla. Lähetyserässä kulkee virtuaalikoneen `NetworkId`, joka on sisältöjuuren nimen tiiviste. |
| Myöhemmin liittyvät pelaajat | Isäntä ei tallenna viestihistoriaa, joten myöhemmin latautuva kopio saa vain latautumisen jälkeen lähetetyt viestit. Pyydä nykyinen tila esineen maailmaan tuoneelta pelaajalta metodissa `Start`. |
| Esineen siirtäminen | Pelin oma esineiden synkronointi toimii erillään luokasta `WasmNetworkManager` ja sen budjetista. Vielä ei ole varmistettu, synkronoiko peli juuriobjektin liikkeen, jos sitä siirretään pelkällä skriptillä. Sisällöntuottajien mukaan liike synkronoituu, kun esineessä on myös `CVRParameterStream` käytössä esineen maailmaan tuoneen pelaajan peliasiakkaalla. Testaa tämä ennen kuin luotat synkronointiin. |
| Hylkäys ilman ilmoitusta | `SendMessage` palaa ilman virhettä, jos peliasiakas ei voi lähettää, viesti ylittää 8113 tavua, jono kasvaisi yli 262144 tavuun tai vastaanottajaluettelossa on vain oma tunnisteesi tai tuntemattomia pelaajatunnisteita. Yhteyden katketessa jono tyhjennetään. |

Koska mikä tahansa kopio voi lähettää viestejä, salli jaetun tilan päivitysten lähetys vain, kun `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Tarkista vastaanotetun viestin lähettäjä vertaamalla sitä kutsun `Prop.GetCurrentProp().GetSpawner()` paluuarvoon. Esimerkki [Nopanheitin](examples/prop/dice-roller.md) sisältää molemmat tarkistukset.

## Lähde [#source]

| Lähde | Sisältö |
| --- | --- |
| `NetworkingBindings` | Isännän tuonnit |
| `WasmNetworkManager` | Jono, erälähetys, budjetit ja viestien vastaanotto |
| `SendType` | Toimitustavat |
| `WasmScripting.Networking` | Vierasmoduulin rajapinta |

## Aiheeseen liittyvät sivut [#related]

Viestin sisällön pakkaaminen kuvataan sivulla [BufferWriter ja BufferReader](api/buffer-reader-writer.md). Sivulla [Tapahtumat](events.md) luetellaan jaetusta tilasta vastaavan pelaajan valinnassa ja vastuun siirrossa käytettävät tapahtumat `OnPlayerJoined` ja `OnPlayerLeft`. Kaikki budjetit on koottu sivulle [Rajoitukset](limits.md).
