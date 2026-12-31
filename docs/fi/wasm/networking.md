---
title: Verkkoliikenne
description: "WASM-skriptikopioiden tavuviestit eri ChilloutVR-asiakkaissa: luotettava ja epäluotettava toimitus, rajat, ohjausvastuu ja myöhemmin liittyvät pelaajat."
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

Instanssin jokaisen pelaajan peliasiakas suorittaa omaa kopiota skriptistä, eivätkä skriptin tekemät muutokset välity muille automaattisesti. `Networking.SendMessage` lähettää tavuja paikalliselta kopiolta samalle skriptille muiden pelaajien peliasiakkailla, ja `Networking.OnReceiveMessage` välittää muiden lähettämät viestit paikalliselle kopiolle. Skriptissä on määritettävä, mitä lähetetään, kuka vastaa mistäkin tilan osasta ja miten myöhemmin liittyvä pelaaja saa nykyisen tilan. Verkkoliikenne toimii samalla tavalla maailmoissa, propeissa ja avatareissa ilman erillistä käyttöoikeutta. Avatareja koskeva poikkeus kuvataan kohdassa [Avatarien skriptit](#avatar-scripts).

## Rajapinta [#the-api]

Pelissä staattiset jäsenet kuuluvat luokkaan `CVR.Networking`, ja myös `SendType` kuuluu nimiavaruuteen `CVR`. CCK:n rajapintakopiossa, jota vasten Unity kääntää skriptit, molemmat kuuluvat nimiavaruuteen `WasmScripting`. Lisää siksi verkkoliikennettä käyttävän skriptin alkuun `using CVR;` ja `using WasmScripting;`. Älä kirjoita kumpaakaan nimiavaruutta tyyppien edelle.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| Jäsen | Toiminta |
| --- | --- |
| `SendMessage` | Lisää muille kopioille lähetettävät tavut jonoon. Tyyppiä `BufferWriter` käyttävä ylikuormitus lähettää siihen mennessä kirjoitetut tavut. Metodi ei palauta arvoa eikä viestin hylkäämisestä aiheudu poikkeusta. |
| `OnReceiveMessage` | Kutsutaan kerran kutakin saapunutta viestiä kohti. Mukana välitetään lähettänyt pelaaja. |
| `WillMessageBeDropped(size)` | Palauttaa arvon `true`, jos `size` tavun viesti on liian suuri tai ylittäisi jonon senhetkisen vapaan tilan. |
| `NetworkCloggedPercentage()` | Lähetysvarannosta käytetty osuus välillä 0 ja 1. |
| `Ping` | Paikallisen peliasiakkaan viive pelipalvelimeen millisekunteina. |
| `GetServerStartTime()` | Palauttaa nykyisessä peliversiossa arvon 0. |
| `GetServerUptime()` | Palauttaa nykyisessä peliversiossa Unix-ajan millisekunteina kunkin pelaajan omasta kellosta. Aika voi siis vaihdella pelaajittain. |
| `GetInstanceOwner()` | Nykyisessä peliversiossa paikkamerkki, joka palauttaa objektin, joka ei viittaa oikeaan pelaajaan. Katso [Vastuu jaetusta tilasta](#authority-patterns). |

Pakkaa ja pura viestien sisältö sivulla [BufferWriter ja BufferReader](api/buffer-reader-writer.md) kuvatuilla tyypeillä. `BufferWriter.Position` kertoo kirjoitettujen tavujen määrän. `Length` kertoo taustalla olevan puskurin koon, joka on yleensä suurempi. Mittaa siis viestin koko ominaisuudella `Position`.

## Viestien lähetys ja vastaanotto [#sending-and-receiving]

Tilaa tapahtuma metodissa `Start` ja peruuta tilaus metodissa `OnDestroy`. Aloita jokainen viesti tunnistetavulla, jotta vastaanottaja tietää, mitä sen jälkeen tulee.

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` muodostaa koko sisällölle yhteisen kanavan. Jokainen tapahtuman tilannut käyttäytymiskomponentti maailmassa saa kaikki maailmalle saapuvat viestit, joten tunnistetavu auttaa myös erottamaan niille tarkoitetut viestit. Propilla tai avatarilla on oma maailmasta erillinen kanavansa.

Viestin `message`-span-näkymä on voimassa vain tapahtumankäsittelijän suorituksen ajan, koska sen taustalla oleva muisti vapautetaan, kun käsittelijä palaa. Lue tarvittavat tiedot heti tai säilytä kopio kutsulla `message.ToArray()`. Jos käsittelijä aiheuttaa poikkeuksen, peli käsittelee sen ja kirjaa sen lokiin. Saman viestin muut käsittelijät ohitetaan. Jos lähettäjä ei vielä ole vastaanottavan peliasiakkaan tiedossa, peli hylkää viestin ennen kuin se saapuu skriptille.

## Viestin vastaanottajat [#who-receives-a-message]

Viesti menee instanssin muiden peliasiakkaiden samaan sisältöön. Maailman viesti menee maailman skriptille ja propin viesti kyseisen maailmaan tuodun propin kopioille. Samasta propista kahdesti maailmaan tuodut instanssit ovat erillisiä eivätkä saa toistensa viestejä.

| `playerIds` | Vastaanottajat |
| --- | --- |
| `null` tai tyhjä taulukko | Kaikki muut instanssin pelaajat, joiden peliasiakkaalla sisältö on ladattu ja sen skripti toimii. |
| Kutsun `Player.GetNetworkId()` palauttamat verkkotunnisteet | Vain kyseiset pelaajat. Lähettäjän oma tunniste ja instanssin ulkopuolisten pelaajien tunnisteet poistetaan ensin. Jos yhtään tunnistetta ei jää jäljelle, viesti hylätään. Yli 28 tunnisteen viesti lähetetään useana kopiona, joista jokainen kuluttaa budjettia. |

Jos Scripts-sisältösuodatin on poistanut avatarin tai propin skriptin peliasiakkaalta, viestille ei ole vastaanottavaa kopiota (katso [Skriptin suorittajat](runtime-lifecycle.md#who-runs-your-code)). Toteuta prop tai avatar niin, että sen ulkoasu ja toiminta ovat hyväksyttäviä myös ilman skriptiä.

Paikallinen kopio saa viestin vain, jos kutsussa annetaan argumentti `loopback: true`. Tällöin `SendMessage` kutsuu paikallista tapahtumankäsittelijää heti osana omaa suoritustaan ja välittää lähettäjäksi arvon `LocalPlayer.PlayerObject`. Näin tapahtuu myös silloin, kun viesti hylätään kaikkien muiden osalta.

## Luotettava ja epäluotettava toimitus [#reliable-or-unreliable]

| `SendType` | Toimitustapa nykyisessä peliversiossa |
| --- | --- |
| `Reliable` | Pelin luotettava toimitus. Käytä tapahtumiin ja tilaan, joiden on saavuttava perille, kuten painikkeen painallukseen, kierroksen tulokseen ja uuden pelaajan tilapäivitykseen. |
| `Unreliable` | Epäluotettava toimitus, jossa viesti voi kadota. Käytä usein lähetettäviin päivityksiin, joissa seuraava arvo korvaa edellisen, esimerkiksi useita kertoja sekunnissa lähetettävään sijaintiin. |
| `UnreliableSequenced` | Lähetetään aivan kuten `Unreliable`. Peli ei huolehdi viestien järjestyksestä. |

Jos epäluotettavasti lähetettävien tietojen järjestyksellä on merkitystä, lisää jokaiseen viestiin järjestysnumero ja sivuuta hallussa olevaa tietoa vanhemmat viestit.

## Koko- ja lähetysnopeusrajat [#size-and-rate-limits]

Sisällön jokaisella ladatulla kopiolla on oma budjettinsa. Maailmalla, kullakin maailmaan tuodulla propilla ja kullakin avatarilla on siis erillinen budjetti.

| Rajoitus | Arvo | Seuraukset rajan ylittyessä |
| --- | --- | --- |
| Viestin koko | 8 113 tavua sisältöä | Viesti hylätään kutsun `SendMessage` yhteydessä ilman virhettä tai lokiriviä. |
| Jatkuva lähetysnopeus | 8 kt sekunnissa | Viestit odottavat jonossa, kunnes tilaa vapautuu. |
| Lähetyspiikki | 32 kt | Lähetys keskeytyy, kunnes lähetysvaranto täydentyy. |
| Jono | 256 kt | Uudet viestit hylätään kutsun `SendMessage` yhteydessä ilman ilmoitusta. |

Jonossa odottavien viestien järjestys säilyy, joten usein lähetettävien päivitysten ruuhka viivästyttää myös niiden perään jonotettua luotettavaa tapahtumaa. `WillMessageBeDropped(size)` kertoo etukäteen, ylittyykö taulukon ensimmäisen tai viimeisen rivin raja, mutta ei lähetyspiikin rajaa. Seuraa sitä kutsulla `NetworkCloggedPercentage()` ja jätä vähemmän tärkeät päivitykset lähettämättä, kun arvo on korkea. Jono tyhjenee myös yhteyden katketessa ja sisällön latauksen purkautuessa.

Pidä usein lähetettävät viestit pieninä ja käytä niille epäluotettavaa toimitustapaa. Lähetä tila sen muuttuessa joka ruudun sijaan. Jaa noin 8 kt:n rajan ylittävät viestit numeroituihin osiin, joista vastaanottaja kokoaa viestin.

## Erälähetys ja lähetysjonon käsittely [#batching-and-flushing]

`SendMessage` vain lisää viestin jonoon. Peli lähettää jonossa olevat viestit kerran verkkoaskeleella (40 kertaa sekunnissa, ellei instanssin taajuus poikkea siitä). Jonossa peräkkäin olevat viestit, joilla on sama toimitustapa ja samat vastaanottajat, kootaan enintään noin 8 kt:n lähetyseriksi. Jokainen viesti lisää otsaketietoihin 4 tavua ja jokainen lähetyserä 11 tavua. Nämä tavut lasketaan budjettiin.

Jokainen lähetyserä osoitetaan muiden peliasiakkaiden samaan sisältöön sisällön juuriobjektin nimen perusteella. Maailmoilla ja propeilla juuriobjektin nimi on sama kaikilla peliasiakkailla, joten kopiot löytävät toisensa.

### Avatarien skriptit [#avatar-scripts]

Nykyisessä peliversiossa avatarin kopiot eivät löydä toisiaan tällä tavalla. Avatar on hierarkiassa käyttäjänsä pelaajaobjektin alla. Muut peliasiakkaat nimeävät pelaajaobjektin avatarin käyttäjän käyttäjätunnisteen mukaan, mutta käyttäjän oma peliasiakas antaa sille nimen `_PLAYERLOCAL`. Käyttäjän kopiolla on siksi eri osoite kuin muilla kopioilla. Käyttäjän avatarin lähettämät viestit eivät saavu muihin saman avatarin kopioihin, eivätkä käyttäjän kopiolle osoitetut viestit saavu perille. Kahden muun pelaajan peliasiakkailla olevilla kopioilla on sama osoite, joten ne voivat viestiä keskenään.

Jokainen peliasiakas antaa omalle pelaajaobjektilleen saman nimen, joten avatarin käyttäjän kopion lähettämät viestit päätyvät kullakin muulla peliasiakkaalla sen paikallisen pelaajan avatariin, jos siinä on skriptejä, vaikka avatar olisi eri. Tapahtuman `OnReceiveMessage` tilannut avatarin skripti voi siis saada muiden pelaajien avatarien viestejä. Aloita jokainen avatarin viesti vain kyseisen avatarin käyttämällä tunnisteella, tarkista pituus ja sivuuta tunnistamattomat viestit. Jos avatarin toiminta edellyttää verkkoliikennettä, sijoita siitä vastaava koodi avatarin maailmaan tuomaan propiin, kuten esimerkissä [Asusteen kytkeminen](/wasm/examples/avatar/accessory-toggle/).

## Vastuu jaetusta tilasta [#authority-patterns]

Jaettua tilaa on helpointa hallita, kun yksi tilasta vastaava pelaaja päivittää sitä ja muut vain lukevat. Maailmassa luonteva valinta olisi instanssin omistaja, mutta `Networking.GetInstanceOwner()` palauttaa nykyisessä peliversiossa objektin, joka ei viittaa oikeaan pelaajaan. Siksi ehto `GetInstanceOwner() == LocalPlayer.PlayerObject` ei toteudu millään peliasiakkaalla. Myöskään `OnInstanceOwnerChange` ei ratkaise ongelmaa, sillä tapahtuma laukeaa vasta omistajan vaihtuessa, eikä skripti saa sitä ennen tietoa omistajasta.

Toimiva ratkaisu on antaa jokaisen peliasiakkaan valita sama tilasta vastaava pelaaja itsenäisesti. `Player.GetAllPlayers()` palauttaa kaikki muut pelaajat ja paikallisen pelaajan. Palvelin antaa verkkotunnisteet, joten ne ovat samat kaikilla peliasiakkailla. Valitse pelaaja, jonka verkkotunniste on pienin, jolloin kaikki peliasiakkaat päätyvät samaan tulokseen ilman viestinvaihtoa.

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Salli jokainen tilan päivitys vain, jos `IsAuthority()` palauttaa toden. Hyväksy vastaanotettu tila vain, jos `sender == GetAuthority()`. Tapahtumassa `OnPlayerLeft` poistuva pelaaja saattaa vielä olla luettelossa, joten anna pelaaja argumenttina `ignore`. Jos poistuva pelaaja vastasi tilasta, seuraavaksi pienimmän verkkotunnisteen saaneen pelaajan peliasiakas läpäisee tarkistuksen heti ja lähettää hallussaan olevan tilan muille. Näin tila pysyy kaikilla samana. Kutsun `GetAllPlayers()` palauttamien pelaajien järjestys vaihtelee peliasiakkaittain. Älä siis jaa pelaajille rooleja, joukkueita tai vuoroja luettelopaikan perusteella. Lajittele tai vertaa pelaajia verkkotunnisteen perusteella.

| Sisältö | Tilasta vastaava pelaaja | Tarkistustapa |
| --- | --- | --- |
| Maailma | Pelaaja, jonka verkkotunniste on pienin | Edellä esitetyt apumetodit. |
| Prop | Propin maailmaan tuonut pelaaja | Kyseisen pelaajan peliasiakkaalla `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Vertaa vastaanotetun viestin lähettäjää `sender` kutsun `Prop.GetCurrentProp().GetSpawner()` paluuarvoon. |
| Avatar | Avatarin käyttäjä, huomioiden edellä kuvattu avatarien rajoitus | `WasmUtils.GetOwnerContext()` palauttaa avatareissa nykyisessä peliversiossa arvon `None`. Vertaa siksi kutsun `Avatar.GetCurrentAvatar().GetWearer()` paluuarvoa arvoon `LocalPlayer.PlayerObject`. |

Joillekin tilatiedoille sopii paremmin kaksi muuta mallia. Kun kukin pelaaja päivittää vain omaa tietoaan (esimerkiksi pistemäärää tai istumapaikkaa), yhteisestä tilasta vastaavaa pelaajaa ei tarvita. Kukin pelaaja lähettää oman arvonsa, ja vastaanottajat hyväksyvät tiedon vain kyseiseltä pelaajalta. Kun pelaajat lähettävät yksittäisiä toimintoja (esimerkiksi pyynnön lisätä piste), lähetä ne luotettavasti tilasta vastaavalle pelaajalle. Anna tämän peliasiakkaan toteuttaa toiminnot saapumisjärjestyksessä ja lähettää tulos muille. Sivun lopussa oleva esimerkki käyttää tätä mallia.

## Myöhemmin liittyvät pelaajat [#late-joiners]

Aiemmin lähetettyjä viestejä ei lähetetä uudelleen. Instanssiin liittyvä peliasiakas tai myöhemmin latautuva propin kopio saa vain latautumisensa jälkeen lähetetyt viestit. Viesti hylätään, jos sisältöä ei ole vielä ladattu vastaanottavalle peliasiakkaalle. Siksi nykyinen tila on lähetettävä uudelle pelaajalle.

Maailmassa tilasta vastaavan pelaajan skripti lähettää tilan tapahtuman `OnPlayerJoined` yhteydessä. Tapahtuma laukeaa kaikilla instanssissa jo olevilla peliasiakkailla, kun uusi pelaaja liittyy, kuten yllä oleva apumetodi havainnollistaa. Propin kopio latautuu uuden pelaajan peliasiakkaalle usein vasta hetken kuluttua liittymisestä, jolloin tapahtuma on jo ohi. Anna siksi myöhemmin latautuvan kopion pyytää tila. Lähetä metodista `Start` pyyntö propin maailmaan tuoneelle pelaajalle ja anna tämän skriptin vastata pyynnön lähettäjälle. Alla oleva propiesimerkki toimii näin.

## Vastaanotettujen viestien tarkistus [#checking-what-you-receive]

Kuka tahansa instanssin pelaaja, jonka peliasiakkaalla sisältö on ladattu, voi lähettää sille mitä tahansa tavuja. Tarkista siksi jokainen viesti kuten muukin syöte.

| Tarkistettava asia | Syy |
| --- | --- |
| Lähettäjä | Hyväksy jaettu tila vain tilasta vastaavalta pelaajalta tai propin maailmaan tuoneelta pelaajalta. Hyväksy pelaajan oma tilatieto vain kyseiseltä pelaajalta. |
| Pituus ja tunniste | `BufferReader` aiheuttaa poikkeuksen `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain."), kun viesti on odotettua lyhyempi. Tarkista `Remaining` ennen lukemista tai käsittele lukukutsujen poikkeukset rakenteella `try`/`catch (Exception)`. |
| Jokainen arvo | Rajaa luvut käytetylle arvoalueelle ja hylkää taulukoiden rajojen ulkopuoliset indeksit. Älä varaa taulukoita tai merkkijonoja viestissä ilmoitetun määrän perusteella ilman ylärajaa. |
| Viestille sallittu toiminta | Älä anna viestin kautta lähettäjälle mitään, mitä lähettäjälle ei muutenkaan annettaisi. |

## Testaus [#testing]

Build & Test -maailma toimii ilman verkkoyhteyttä. Peli katkaisee yhteyden ennen maailman lataamista ja siirtää pelaajan paikalliseen testi-instanssiin (instanssin tietosivulla lukee "You are currently in a local test instance."). Muut pelaajat eivät voi liittyä siihen, eivätkä lähetetyt viestit poistu peliasiakkaalta. Testaa verkkoliikenne peliin lähetetyssä maailmassa.

Käytä kahta peliasiakasta samassa instanssissa ja toisessa asiakkaassa eri käyttäjätiliä. Kirjaa jokainen lähetys ja vastaanotto lokiin lähettäjän verkkotunnisteen (`sender.GetNetworkId()`) kanssa. Testaa sitten tilanteet, jotka aiheuttavat ongelmia verkkoliikennettä käyttävissä skripteissä. Testaa pelaajan liittyminen tilan muuttumisen jälkeen, tilasta vastaavan pelaajan poistuminen ja propin tuominen maailmaan ennen toisen peliasiakkaan saapumista. Tarkista avatarin skriptien tapauksessa myös, osallistuuko avatarin käyttäjän kopio viestintään lainkaan.

## Esimerkit [#examples]

Tämä maailmaskripti ylläpitää yhtä jaettua pistemäärää. Kuka tahansa pelaaja voi painaa painiketta. Tilasta vastaavan pelaajan skripti toteuttaa muutoksen ja lähettää uuden pistemäärän kaikille, lähettää nykyisen tilan myöhemmin liittyville pelaajille ja huolehtii vastuun siirrosta pelaajan poistuessa.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

Tämän propin skriptin avulla propin maailmaan tuonut pelaaja voi vaihtaa näkyvää lapsiobjektia. Vain kyseisen pelaajan kopio muuttaa tilaa, ja myöhemmin latautuva kopio pyytää siltä nykyisen tilan.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

Esimerkeissä [Verkossa synkronoitava laskuri](examples/06-networked-counter.md), [Vuoropeli](examples/world/turn-based.md), [Verkossa pelattava roolipeli](examples/world/networked-rpg.md) ja [Nopanheitin](examples/prop/dice-roller.md) käytetään samoja malleja laajemmissa skripteissä.

## Aiheesta lisää [#related]

[BufferWriter ja BufferReader](api/buffer-reader-writer.md) käsittelee viestin sisällön pakkaamista, [Tapahtumat](events.md) luettelee tapahtumat `OnPlayerJoined` ja `OnPlayerLeft`, [Propin skriptausopas](prop-scripting.md) käsittelee propin maailmaan tuonutta pelaajaa ja muita propin kopioita, ja [Rajoitukset](limits.md) kokoaa kaikki budjetit yhteen.
