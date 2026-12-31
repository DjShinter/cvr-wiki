---
title: Skriptin elinkaari
description: "ChilloutVR:n WASM-skriptin aloitus, konstruktorin, Awake-, OnEnable- ja Start-metodien järjestys, ruutukohtainen suoritus sekä poisto ja uudelleenlataus."
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "1db24a98b7f5"
---

WASM-skripti noudattaa Unitysta tuttua järjestystä (`Awake`, `OnEnable`, `Start` ja sitten ruututapahtumat), mutta sitä edeltää muutama vaihe, joissa asetetaan Inspectorin arvot. Maailmaskriptit suoritetaan jokaisessa peliasiakkaassa, avatarien ja propien skriptit vain niissä peliasiakkaissa, joiden Scripts-sisältösuodatin sallii ne. Sivulla käydään läpi skriptin elinkaari lataamisesta poistamiseen sekä elinkaaren testaus.

## Skriptien käynnistyminen [#when-your-scripts-start]

| Sisältö | Moduulin käynnistymisajankohta |
| --- | --- |
| Maailma | Maailman skenen latautuessa, ennen kuin yksikään skenen objekti suorittaa metodin `Awake`. |
| Prop | Propin latautuessa, ennen sen ilmestymistä. |
| Avatar | Avatarin latautuessa pelaajalle, ennen sen ilmestymistä. |

Kun peliasiakas lataa moduulin ensimmäisen kerran, se kääntää moduulin ja säilyttää käännetyn kopion välimuistissaan. Saman sisällön myöhemmät latauskerrat alkavat siksi nopeammin.

Moduulin käynnistyessä peli luo kerralla sisällön kaikki skriptit sekä aktiivisiin että epäaktiivisiin objekteihin. Tavalliset Unityn takaisinkutsut seuraavat objektien aktivoituessa.

1. Peli luo jokaisen skriptiobjektin operaattorilla `new`, jolloin suoritetaan konstruktori ja kenttien alustimet. Inspectorin arvoja ei ole vielä asetettu.
2. Peli asettaa koonnissa tallennetut Inspectorin arvot vuorotellen kuhunkin skriptiin ja kutsuu heti kunkin skriptin metodia `OnAfterDeserialize`, kun sen omat arvot on asetettu. Muiden skriptien arvot voivat siinä vaiheessa vielä puuttua, joten älä lue muiden skriptien kenttiä metodissa `OnAfterDeserialize`.
3. Jokaisessa aktiivisessa objektissa suoritetaan `Awake` ja sen jälkeen `OnEnable`, jos komponentti on käytössä.
4. Jos komponentti on käytössä, `Start` suoritetaan ennen skriptin ensimmäistä `Update`-kutsua.
5. Ruututapahtumat alkavat.

Koska vaiheet 1 ja 2 valmistuvat kaikissa skripteissä ennen yhtäkään `Awake`-kutsua, jokainen skripti voi turvallisesti käyttää viitteitä muihin skripteihin metodissa `Awake`. Niiden kentissä ovat jo Inspectorin arvot. Epäaktiivisessa objektissa olevan skriptin vaiheet 1 ja 2 toteutuvat latauksessa, mutta `Awake` suoritetaan vasta, kun objekti aktivoituu ensimmäisen kerran. Aktiivisessa objektissa olevan käytöstä poistetun komponentin `Awake` suoritetaan, mutta `OnEnable` ja `Start` odottavat komponentin käyttöönottoa. Kun komponentti poistetaan käytöstä ja otetaan uudelleen käyttöön, kutsutaan metodeja `OnDisable` ja `OnEnable`, mutta `Awake` tai `Start` ei toistu.

Konstruktori, kenttien alustimet ja `OnAfterDeserialize` ovat riskialttiita vaiheita, koska niissä syntyvä poikkeus pysäyttää koko moduulin (katso [Skriptien suoritus](architecture.md#when-your-script-throws)). Pidä ne yksinkertaisina ja tee varsinainen työ metodissa `Awake` tai `Start`.

Seuraava skripti kirjaa jokaisen vaiheen lokiin, joten suoritusjärjestystä voi seurata pelin lokista.

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Ruututapahtumat [#every-frame]

Jokainen aktiivisessa objektissa käyttöön otettu skripti saa ne ruututapahtumat, jotka se määrittelee.

| Tapahtuma | Ajankohta |
| --- | --- |
| `FixedUpdate` | Nolla kertaa tai useammin ruudussa, fysiikka-askeleen yhteydessä. Askeleen pituus riippuu pelaajan ruudunpäivitysnopeuden asetuksesta tai VR-lasien virkistystaajuudesta, joten lue `Time.fixedDeltaTime` äläkä oleta arvoksi 0,02 sekuntia. |
| `PostFixedUpdate` | Jokaisen fysiikka-askeleen jälkeen, kun peli ja kaikki muut skriptit ovat suorittaneet metodinsa `FixedUpdate`. |
| `Update` | Kerran ruudussa. |
| `PostUpdate` | Kun peli ja kaikki muut skriptit ovat suorittaneet metodin `Update`. |
| `LateUpdate` | Kerran ruudussa, animaation jälkeen. |
| `PostLateUpdate` | Metodin `LateUpdate` jälkeen, kun peli on asettanut kaikkien pelaajien asennot kyseistä ruutua varten. Lue luiden ja katselupisteiden lopulliset sijainnit tässä tapahtumassa. |
| `OnInputReady` | Kerran ruudussa, kun peli on kerännyt kyseisen ruudun syötteet. |

Pelitapahtumat, kuten `OnPlayerJoined`, `OnPropSpawned` tai verkkoviestin saapuminen, välitetään näiden tapahtumien välissä aina, kun peli laukaisee ne. Ruututapahtumat ja useimmat pelitapahtumat saavuttavat vain aktiivisissa objekteissa olevat käytössä olevat skriptit. `OnWorldPermissionsChanged` välitetään maailman kaikille skripteille, ja laukaisu- ja törmäystapahtumat välitetään myös käytöstä poistetuille skripteille, kuten Unityssa. Sivulla [Tapahtumat](events.md) luetellaan kaikki tapahtumat ja niiden ajankohdat.

Yhden tapahtuman aikana skriptejä ei suoriteta määrätyssä järjestyksessä. Attribuutti `[DefaultExecutionOrder]` kääntyy, mutta sillä ei ole vaikutusta nykyisessä CCK:ssa (katso [Suoritusjärjestys](events.md#execution-order)).

## Skriptien suorittajat [#who-runs-your-code]

Jokainen instanssin peliasiakas lataa maailman ja kaikki propit ja avatarit, joita pelaajan suodattimet eivät estä. Maailmaskriptit suoritetaan jokaisessa peliasiakkaassa. Avatarin ja propin skriptit suoritetaan vain, jos pelaajan Scripts-sisältösuodatin sallii ne. Pelaaja määrittää suodattimen Settings-asetusten Content Filters -välilehdellä erikseen avatareille ja propeille. Oletuksena suodatin sallii pelaajan oman ja hänen ystäviensä avatarien ja propien skriptit. Pelaajan peliasiakkaassa ei siis ole lainkaan kopiota skriptistä, jos avatarin käyttäjä tai propin maailmaan tuonut pelaaja ei ole hänen ystävänsä. Kun pelaaja pakottaa avatarin näkyviin omilla moderointivalinnoillaan, sen skriptit suoritetaan suodattimen asetuksesta riippumatta. Propin pakottaminen näkyviin ei vaikuta skriptien suoritukseen. Maailmoja ei suodateta koskaan.

Skriptin poistamisesta ei ilmoiteta sisällöntuottajalle eikä pelaajalle. Kyseisessä peliasiakkaassa avatar tai prop toimii ilman skriptiä eikä vastaanota tai lähetä sen verkkoviestejä. Suunnittele sisältö niin, että se näyttää ja toimii hyväksyttävästi myös ilman skriptiä. Kun Experimental-asetusten Content Filter -kohdassa on valittu Enable Verbose Logging, pelaajan lokissa näkyy esimerkiksi rivejä `Destroying WasmRuntimeBehaviour on <name>.` ja `Destroying WasmVMAnchor on <name>.`

Yhden peliasiakkaan kopiossa tehdyt muutokset eivät välity muille, ellei niitä lähetetä [verkkorajapinnan](networking.md) kautta. `WasmUtils.GetOwnerContext()` kertoo kopion omistajakontekstin.

| Sisältö | `GetOwnerContext()` omistajan peliasiakkaassa | Kaikissa muissa peliasiakkaissa |
| --- | --- | --- |
| Maailma | `Any` | `Any` |
| Prop | `Self` propin maailmaan tuoneen pelaajan peliasiakkaassa | `Other` |
| Avatar | `None` pelin nykyisessä buildissa, myös avatarin käyttäjällä | `None` |

Anna propin maailmaan tuoneen pelaajan peliasiakkaassa olevan kopion tehdä päätökset ja välittää ne muille. Maailmassa jokainen peliasiakas suorittaa samaa skriptiä, joten valitse itse tilasta vastaava pelaaja. Yleensä tähän valitaan pelaaja, jonka verkkotunniste on pienin, koska jokainen peliasiakas päätyy näin samaan tulokseen (katso [Ohjausvastuun jakaminen](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` ei palauta pelin nykyisessä buildissa todellista pelaajaa, joten älä perusta ratkaisua siihen.

Myöhemmin liittyvän pelaajan peliasiakas lataa sisällön alusta. Sen kopio aloittaa edellä kuvatusta vaiheesta 1 Inspectorin arvoilla eikä muiden peliasiakkaiden senhetkisestä tilasta, joten anna uusien pelaajien pyytää nykyinen tila siitä vastaavalta pelaajalta. Maailmassa `OnPlayerJoined` laukeaa myös jokaiselle instanssissa jo olevalle pelaajalle, koska peliasiakas lataa maailman ennen instanssiin yhdistämistä. Prop tai avatar latautuu vasta näiden pelaajien saavuttua, joten se ei saa heistä tapahtumaa `OnPlayerJoined`. Muodosta sen ensimmäinen pelaajaluettelo kutsulla `Player.GetAllPlayers()` metodissa `Start`. Ohita kummassakin tapauksessa luettelossa jo olevat pelaajat.

## Ajon aikana luodut skriptit [#scripts-created-while-running]

Maailmaskripti voi kopioida objekteja metodilla `Instantiate`. Kopion jokainen skripti luodaan ja sille asetetaan koonnissa tallennetut Inspectorin arvot alkuperäisen objektin nykyisten kenttäarvojen sijaan. Sen jälkeen suoritetaan `Awake`, `OnEnable` ja `Start` kuten muillakin skripteillä. Alkuperäisen on oltava sisältöön kuuluva objekti, ei projektin prefab-resurssi.

Kutsu `gameObject.AddComponent<MyScript>()` omalle skriptiluokalle aiheuttaa pelin nykyisessä buildissa poikkeuksen maailman ja propin skripteissä (se toimii vain CCK:n testitilassa editorissa). Lisää skripti objektiin Unityssa siten, että komponentti on poissa käytöstä, ja ota se käyttöön tarvittaessa. Tällöin suoritetaan `OnEnable`, ja `Start` suoritetaan ennen seuraavaa `Update`-kutsua.

## Skriptien pysähtyminen [#when-scripts-stop]

Objektiin kohdistuva kutsu `SetActive(false)` tai skriptille tehtävä asetus `enabled = false` kutsuu metodia `OnDisable`. Skripti lakkaa saamasta ruututapahtumia, kunnes se otetaan uudelleen käyttöön. Kun omaan sisältöön kuuluvalle objektille kutsutaan metodia `Destroy` (maailman ja propin skripteissä), sen skriptien `OnDisable` ja `OnDestroy` suoritetaan ruudun lopussa.

Koko sisältö poistetaan seuraavissa tapauksissa.

| Sisältö | Poistoajankohta |
| --- | --- |
| Prop | Propin maailmaan tuonut pelaaja, metodia `Prop.Destroy()` kutsuva skripti tai peli poistaa propin, tai paikallinen pelaaja poistuu instanssista. |
| Avatar | Avatarin käyttäjä vaihtaa avataria tai poistuu instanssista. Katsojan peliasiakkaassa avatar poistetaan myös, kun se on pysynyt piilossa etäisyyden tai katsojan näkyvien avatarien määrärajan vuoksi 60 sekuntia (oletusarvo). Kun avatar tulee uudelleen näkyviin, sen lataus alkaa vaiheesta 1. |
| Maailma | Pelaaja poistuu maailmasta, liittyy toiseen instanssiin tai lataa maailman uudelleen. |

Unity tuhoaa tällöin sisällön objektit, ja peli poistaa moduulin samassa vaiheessa. Käytä metodeja `OnDisable` ja `OnDestroy` silloin vain oman moduulin sisäiseen siivoukseen. Kun moduuli poistetaan, lähetysjonossa vielä odottavat viestit hylätään, joten ilmoita tärkeistä asioista muille pelaajille jo aiemmin. Kenttien arvot ja `static`-kentät katoavat moduulin mukana. Jos tietoja tarvitaan seuraavalla käynnillä, maailmaskriptin on tallennettava ne [tiedostotallennuksella](file-storage.md).

Maailman purkautuessa peli palauttaa myös maailmaskriptien mahdollisesti muuttamat globaalit asetukset, kuten `Time.timeScale`, painovoiman, varjoasetukset, varjostimien globaalit arvot ja NavMesh-tiedot (katso [Rajoitukset](limits.md#guards)). Kun maailma ladataan uudelleen, moduuli aloittaa vaiheesta 1 Inspectorin arvoilla kuten ensimmäiselläkin latauskerralla. Pelaajan maailman käyttöoikeuspyynnössä tekemät valinnat säilyvät käyntien välillä (katso [Maailman käyttöoikeudet](world-permissions.md)).

## Elinkaaren testaus [#testing-the-lifecycle]

Kokoa maailma tai avatar CCK:n ohjauspaneelin Build & Test -toiminnolla ja lataa se ChilloutVR:ään paikallisessa peliasiakkaassa, jossa suoritukseen pätevät pelin todelliset säännöt. Pelin nykyisessä buildissa Build & Test ei tuo propeja maailmaan, joten lähetä prop ja tuo se maailmaan skriptin testaamista varten. Myös CCK:n testitila Unity-editorissa suorittaa skriptit. Napsauta CCK:n ohjauspaneelin Builder-välilehdellä Selected Content -valikon oikealla puolella olevaa pientä nuolipainiketta ja valitse Test in PlayMode. Lopeta valitsemalla samasta valikosta Exit PlayMode. Skriptien `Debug.Log`-tulosteet näkyvät Unityn Console-ikkunassa, mutta siellä kaikki skriptit suoritetaan omistajina täydellä käyttöoikeudella. Pelissä ilmenevä käyttöoikeusvirhe tai avatarin skriptin aiheuttama poikkeus ei siis tule näkyviin editorissa.

Build & Test -sisältö on olemassa vain paikallisessa peliasiakkaassa. Testimaailma avataan paikalliseen testi-instanssiin, jossa on vain paikallinen pelaaja, eivätkä muut pelaajat koskaan saa testiavataria. Kun toiminta riippuu siitä, missä koodi suoritetaan, lähetä sisältö ja liity samaan instanssiin toisesta peliasiakkaasta esimerkiksi toisella tilillä tai ystävän avulla. Kun paikallinen pelaaja tuo propin maailmaan, se ilmoittaa hänen peliasiakkaassaan arvon `Self` ja toisessa peliasiakkaassa arvon `Other`. Vasta toisessa peliasiakkaassa näkyy, mitä myöhemmin liittyvä pelaaja näkee. Scripts-sisältösuodattimen oletusasetuksilla ystävän peliasiakas suorittaa avatarin ja propin skriptit, tuntemattoman pelaajan asiakas ei. Testaa muut kopiot peliasiakkaassa, jonka pelaaja on sisällön omistajan ystävä (tai jonka Scripts-suodattimen asetuksena on Show). Tarkista myös, miltä sisältö näyttää muille pelaajille, peliasiakkaassa, jonka pelaaja ei ole ystävä tai jonka Scripts-suodattimen asetuksena on Hide.

Ota pelin loki talteen ennen pelin uudelleenkäynnistystä, koska jokainen käynnistys korvaa sen. Sivulla [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md) kerrotaan lokin sijainti ja etsittävät rivit.

## Aiheesta lisää [#related]

[Tapahtumat](events.md) luettelee kaikki tapahtumat allekirjoituksineen, [Skriptien suoritus](architecture.md) kuvaa skriptien jakamat tiedot ja poikkeusten vaikutukset, [Serialisointi](serialization.md) kertoo, mitkä Inspectorin arvot välittyvät kenttiin, ja [Verkkoliikenne](networking.md) neuvoo pitämään peliasiakkaiden tilan synkronoituna.
