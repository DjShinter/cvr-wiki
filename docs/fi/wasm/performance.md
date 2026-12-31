---
title: Suorituskyky
description: "ChilloutVR:n WASM-skriptien suorituskyky: pelikutsujen kustannus, välimuisti, kutsujen yhdistely, ruutukohtaisten muistivarausten välttäminen ja mittaus."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

Skriptin sisäinen C#-koodi toimii nopeasti. Aikaa kuluu aina, kun skripti kutsuu Unityn tai CVR:n rajapintaa. Ota siis haetut arvot talteen, käytä useita asioita kerralla hoitavia kutsuja ja vältä muistivarauksia joka ruudulla suoritettavassa koodissa. Kaikki tämä kuluttaa sivulla [Rajoitukset](limits.md#compute-budget) kuvattua aikavarantoa.

## Pelin rajapintakutsun kustannus [#what-a-call-into-the-game-costs]

Skripti suoritetaan omassa hiekkalaatikossaan. Jokainen Unityn tai CVR:n jäsenen käyttö, myös ominaisuuden luku kuten `transform.position`, käy hiekkalaatikon ulkopuolella. Peli kopioi argumentit ulos, tarkistaa skriptin käyttöoikeuden kohdeobjektiin, suorittaa varsinaisen Unity-kutsun ja kopioi tuloksen takaisin. Laskenta tyypeillä `Vector3`, `Quaternion` ja `Mathf` sekä merkkijonojen, kokoelmien ja omiin tietoihin kohdistuvien LINQ-kyselyjen käsittely tapahtuu skriptin sisällä.

Propin tai avatarin skripti saa enintään 50 ms kutsua kohti ja noin 50 ms sekunnissa. Maailmaskriptillä vastaavat luvut ovat 200 ms kutsua kohti ja noin 200 ms sekunnissa. Jos skripti kuluttaa aikaa tätä nopeammin, aikavaranto tyhjenee ja yhden kutsun aikarajaksi jää 2 ms (maailmassa 10 ms), kunnes varanto täydentyy.

## Haettujen arvojen uudelleenkäyttö [#cache-what-you-fetched]

Ominaisuuden toistuva lukeminen pelistä maksaa yhden rajapintakutsun joka kerta. Lue arvo kerran paikalliseen muuttujaan ja käytä sitä uudelleen.

### Toistuvat kutsut [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Haetun viitteen uudelleenkäyttö [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Säilytä haetut arvot niin pitkään kuin niistä on hyötyä.

| Milloin | Mitä kannattaa säilyttää |
|-------|---------------|
| Kerran metodissa `Start` | Skriptin käyttämät komponentit (`Rigidbody`, `Animator`, `TextMeshProUGUI`), skriptin oman objektin `transform` ja muuttumattomat arvot. |
| Kerran tapahtumaa kohti | Tapahtumankäsittelijän toistuvasti tarvitsemat viitteet, kuten törmäyttimen `gameObject` tai pelaajan avatar. |
| Ei joka ruudulla | Haut `GameObject.Find` ja `GetComponent`. Tee haku kerran ja säilytä tulos. |

Välimuistiin tallennettu Unity-objekti voi tuhoutua. Tarkista objekti ennen käyttöä lausekkeella `== null` (tai metodilla `IsDestroyed()`) ja päivitä muuttuvat viitteet, kuten `Camera.main`, kun pelaaja siirtyy työpöytätilasta VR:ään tai takaisin.

## Usean arvon käsittely yhdellä rajapintakutsulla [#use-calls-that-do-more-at-once]

Yksi kaikki tiedot välittävä kutsu vie vähemmän aikaa kuin useat erilliset kutsut peliin.

| Erilliset kutsut | Suositeltu tapa |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Lue `a.position` kerran paikalliseen `Vector3`-muuttujaan. |
| Alkion `mesh.vertices[i]` muuttaminen silmukassa (jokainen `mesh.vertices`-luku kopioi koko taulukon) | Säilytä oma `Vector3[]` tai `List<Vector3>`, muuta sen sisältöä skriptissä ja välitä se kerran kutsulla `mesh.SetVertices(...)`. |
| `renderer.material.SetFloat(...)` useille renderöijille (jokainen `.material` luo materiaalista kopion) | Säilytä `MaterialPropertyBlock`, aseta sen arvot ja ota se käyttöön kutsulla `renderer.SetPropertyBlock(block)`. |

## Laskenta skriptin sisällä [#push-the-work-into-your-script]

Matemaattinen laskenta, merkkijonojen käsittely, lajittelu, jäsentäminen ja omiin kokoelmiin kohdistuvat LINQ-kyselyt tapahtuvat skriptin sisällä. Lue tarvittavat arvot kerran, käsittele ne ja kirjoita tulos takaisin yhdellä kutsulla.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

Seuraava versio puolestaan hakee pelistä jokaisen vektorin komponentin erikseen.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Ruutukohtaisten muistivarausten välttäminen [#keep-allocations-out-of-per-frame-code]

Jokainen `new T[]`, merkkijonojen yhdistäminen tai interpolointi ja LINQ-kutsu `.ToArray()` varaa muistia. Roskienkeruu tapahtuu skriptissä samalla ainoalla säikeellä. Pitkään kestävä roskienkeruu voi saada kutsun ylittämään aikarajansa. Skriptille varattua lisämuistia ei vapauteta sisällön ollessa ladattuna.

| Koodi metodissa `Update` tai `FixedUpdate` | Kustannus |
|------|------|
| `$"{a} / {b}"` | Varaa muistia merkkijonolle. Päivitä tekstiä muutaman kerran sekunnissa joka ruudun sijaan (katso [04: Kierroskilpailu](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Varaa muistia uudelle kokoelmalle. |
| Luokan ilmentymän luominen avainsanalla `new` | Varaa muistia. Suosi tietuerakenteita lyhytikäisille arvoille. |
| Paikallisia muuttujia sieppaavat lambda-lausekkeet (`() => localVar`) | Varaavat joka kerta muistia sulkeumalle. |

Varaa joka ruudulla tarvittava tilapäinen puskuri kerran ja säilytä se käyttäytymiskomponentin kentässä. Kyse on ajonaikaisesta tilasta, joten attribuuttia `[WasmSerialized]` ei tarvita.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Joka ruudulla käsiteltävät tapahtumat [#what-runs-every-frame-anyway]

Kun sisällössä on vähintään yksi käytössä oleva käyttäytymiskomponentti, peli kutsuu sen skriptiä joka ruudulla tapahtumille `Update`, `PostUpdate`, `LateUpdate` ja `PostLateUpdate` sekä joka fysiikka-askeleella tapahtumille `FixedUpdate` ja `PostFixedUpdate`. Jokainen kutsu käy läpi kaikki sisällön käytössä olevat käyttäytymiskomponentit riippumatta siitä, onko niissä määritelty kyseistä metodia. Yhden käyttäytymiskomponentin käsittely vie vain vähän aikaa, mutta satojen käsittely jo näkyy. Poista siis tarpeettomat käyttäytymiskomponentit (tai niiden objektit) käytöstä ja keskitä ruutukohtainen koodi muutamaan käyttäytymiskomponenttiin.

Muut tapahtumat välitetään vain käyttäytymiskomponenteille, joissa kyseinen metodi on määritelty. Näihin kuuluvat törmäys- ja laukaisutapahtumat (Stay-muodot joka fysiikka-askeleella kosketuksen jatkuessa), `OnWillRenderObject` ja `OnRenderObject` jokaista objektin renderöivää kameraa kohti sekä pelaaja- ja propitapahtumat. Tyhjäksikin jäänyttä metodia `OnTriggerStay` tai `OnCollisionStay` kutsutaan joka fysiikka-askeleella, joten poista tarpeettomat tapahtumametodit.

## Päivitysvaiheen valinta [#sample-at-the-right-phase]

| Vaihe | Käyttötarkoitus |
|-------|---------|
| `PostLateUpdate` | Pelaajan lopullisen asennon lukeminen avatarin IK:n ja verkko-IK:n jälkeen. `Update` ja `LateUpdate` lukevat asennon ennen niitä. |
| `FixedUpdate` | Fysiikan käsittely. Fysiikan päivitystaajuus seuraa kunkin pelaajan virkistystaajuutta (30:stä 144:ään askelta sekunnissa). Käytä `Time.fixedDeltaTime`-arvoa kiinteän 50 Hz:n oletuksen sijaan. |
| `Update` | Visuaaliset päivitykset, syöte ja muut fysiikasta riippumattomat toiminnot. |

Mittakaavasta kertoo se, että 20 yksinkertaista `Update`-käyttäytymiskomponenttia tekee kahdella pelikutsulla 60 Hz:n taajuudella 2 400 kutsua sekunnissa, mikä sujuu hyvin. Kaksisataa `Update`-käyttäytymiskomponenttia, joista jokainen tekee 20 kutsua, tuottaa jo 240 000 kutsua sekunnissa, ja sen vaikutuksen pystyy mittaamaan.

## Mittaaminen [#measuring]

Skripteille ei ole profilointityökalua, joten mittaa aikaa ajastimella. Arvon `Time.realtimeSinceStartup` lukeminen koodilohkon alussa ja lopussa maksaa yhden kutsun lukukertaa kohti, mikä on mitätön kustannus mitattavaan työhön nähden. Myös `System.Diagnostics.Stopwatch` toimii skriptin sisällä ilman Unity-kutsua. Käytä mittauksen aikana säästeliäästi metodia `Debug.Log`, sillä jokainen lokirivi aiheuttaa kutsun ja pelin on kirjoitettava se tiedostoon `Player.log`.

Mittaa pelissä Build & Test -toiminnolla niin, että komponentin `CCKWasmProjectDescriptor` Enable Debugging -asetus on pois käytöstä. CCK:n testitila Unityssa kokoaa aina Debug-moduulin, samoin Enable Debugging -asetus. Debug-moduulia ei optimoida, ja se kerää jokaisen lauseen yhteydessä lisätietoja virheraportteihin, joten se toimii hitaammin kuin julkaistavaksi lähetettävä moduuli.

## Käytännön esimerkki [#worked-example]

Seuraava toteutus perustuu CVR-tiimin omaan ohjeistukseen.

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

Tähän tarvitaan kuusi kutsua. Suoraviivainen versio, jossa on ensin `transform.position = Camera.current.transform.position;` ja sitten vastaava rivi ominaisuudelle `rotation`, tekee kymmenen kutsua. Toimintaa on myös helpompi lukea.

## Aiheesta lisää [#related]

[Rajoitukset](limits.md) kuvaa laskentabudjetin ja aikarajan ylityksen seuraukset, [Ajonaikainen elinkaari](runtime-lifecycle.md) kertoo kunkin tapahtuman ajankohdan ja [Tapahtumat](events.md) käsittelee päivitysvaiheiden jälkeisiä tapahtumia ja suoritusjärjestystä.
