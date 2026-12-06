---
title: Suorituskyky
description: "CVR:n WASM-skriptien suorituskyky paranee, kun isäntäkutsuja yhdistetään, haetut arvot otetaan talteen ja ruutukohtaisia muistivarauksia vältetään."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

CVR:n WASM-skripteissä eniten aikaa vievät yleensä vierasmoduulin ja isännän väliset kutsut, sillä sidontakerros muuntaa jokaisen Unity- tai CVR-kutsun tiedot rajapinnan yli siirrettävään muotoon. Vierasmoduulin sisäinen laskenta (`Mathf`, `Vector3` ja LINQ-kyselyt moduulin omiin kokoelmiin) on siihen verrattuna nopeaa. Ota haetut arvot talteen, käsittele useita arvoja samalla kutsulla, kun rajapinta sen sallii, ja vältä muistivarauksia jokaisella ruudulla suoritettavassa koodissa.

## Vierasmoduulin ja isännän välisen kutsun kustannus [#the-interop-cost-model]

Kun skripti kutsuu Unityn tai CVR:n rajapintaa, kutsu ja sen tulos kulkevat yleensä seuraavien vaiheiden kautta.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

Kutsuun ja tuloksen palauttamiseen kuluva aika vähennetään kokonaisuudessaan virtuaalikoneen laskentabudjetista. Propeissa ja avatareissa yksi kutsu saa kestää enintään 50 ms, ja aikavaranto täydentyy 50 ms sekunnissa. Maailmoissa vastaavat rajat ovat 200 ms kutsua kohti ja 200 ms sekunnissa. Jos skripti kuluttaa aikaa nopeammin kuin sitä kertyy, aikavaranto tyhjenee ja kutsua kohti jää käytettäväksi vain vähimmäisaika (2 ms tai 10 ms). Laskentabudjetti kuvataan tarkemmin sivulla [Rajoitukset](limits.md#compute-budget).

## Haettujen arvojen uudelleenkäyttö [#cache-what-you-fetched]

Ominaisuuden lukeminen isännältä ylittää virtuaalikoneen rajan kahdesti, sillä sekä kutsu että tulos kulkevat rajan yli. Lue arvo kerran paikalliseen muuttujaan ja käytä samaa arvoa uudelleen.

### Transform-viitteen toistuva haku [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Sama Transform-viite ja yksi kirjoituskutsu [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Säilytä haettu viite tai arvo niin pitkään kuin se pysyy käyttökelpoisena ja siitä on hyötyä.

| Milloin | Mitä kannattaa säilyttää |
|-------|---------------|
| Kerran Start-metodissa | Viitteet skriptin omistamiin komponentteihin (`Rigidbody`, `Animator`, `TextMeshProUGUI`), oman juuriobjektin `transform` ja aloitussijainti. |
| Kerran tapahtumaa kohti | Vain kyseisessä tapahtumankäsittelijässä tarvittavat viitteet, kuten törmäyttimen `gameObject` ja pelaajan avatarin kahva. |
| Vältä hakuja Update-metodissa | Siirrä `GameObject.Find`-tyyppiset haut pois ruutukohtaisesta päivityksestä. |

## Usean arvon käsittely yhdellä rajapintakutsulla [#use-batched-apis]

Kun kaikki arvot välitetään yhdellä kutsulla, aikaa kuluu vähemmän, koska virtuaalikoneen rajaa ei tarvitse ylittää erikseen kutakin arvoa varten.

| Erilliset kutsut | Yhteinen kutsu |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Toistuvat `Material.SetFloat`-, `SetColor`- ja `SetVector`-kutsut | Luo yksi `MaterialPropertyBlock` ja ota se käyttöön yhdellä `Renderer.SetPropertyBlock`-kutsulla. |
| Suuren taulukon alkioiden lukeminen tai kirjoittaminen yksitellen | Yksi `ReadBlock`- tai `WriteBlock`-kutsu ja `Span<T>`-näkymä |
| `a.position.x`, `a.position.y`, `a.position.z` | Lue `a.position` kerran paikalliseen `Vector3`-muuttujaan. |

Tarkista [rajapintaviitteestä](/wasm/api/), voiko useita arvoja käsitellä yhdellä kutsulla, ennen kuin käytät yksittäisiä ominaisuuksia.

## Laskenta vierasmoduulissa [#push-computation-into-the-guest]

Pelkkä C#-koodi toimii kokonaan WASM-moduulissa ilman isäntäkutsuja ja yhtä nopeasti kuin AOT-käännetty .NET-koodi. Tämä koskee esimerkiksi laskentaa, merkkijonojen käsittelyä, lajittelua ja jäsentämistä sekä vierasmoduulin omiin kokoelmiin kohdistuvia LINQ-kyselyjä. Lue tarvittavat arvot kerran, käsittele ne vierasmoduulissa ja kirjoita tulos kerralla takaisin isännälle.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Vertaa tätä seuraavaan versioon, jossa kukin vektorin komponentti haetaan erillisellä isäntäkutsulla.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Ruutukohtaiset muistivaraukset [#watch-per-frame-allocations]

Taulukon luonti lausekkeella `new T[]`, `string`-merkkijonon interpolointi ja LINQ-kutsu `.ToArray()` varaavat kukin muistia. Koska roskienkeruu toimii vierasmoduulin ainoassa säikeessä, pitkä keruukierros voi viedä kutsun määräaikaan asti ja aiheuttaa epookkikeskeytyksen.

### Vältettävät muistivaraukset metodeissa `Update` ja `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Koodi | Kustannus |
|------|------|
| `$"{a} / {b}"` | Merkkijonon interpolointi varaa muistia. Rajoita HUD-näytön päivitystaajuus noin 10 hertsiin. Katso [04: Kierroskilpailu](examples/04-racing-system.md). |
| `list.ToArray()` / `list.ToList()` | Varaa muistia. |
| Viitetyypin `new` | Varaa muistia. Suosi arvotyyppisiä tietuerakenteita. |
| Paikallisia muuttujia kaappaava sulkeuma (`() => localVar`) | Varaa muistia sulkeumainstanssille. |

Jos jokaisella ruudulla tarvitaan tilapäistä työmuistia, varaa sille puskuri kerran ja säilytä puskuri käyttäytymiskomponentissa.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Tapahtumatilausten kustannus [#dont-subscribe-what-you-dont-need]

Koontivaiheen tarkistin asettaa bittilipun kullekin löytämälleen tapahtumametodin nimelle, ja isäntä välittää virtuaalikoneelle kaikki tapahtumat, joiden lippu on asetettu. Jos käyttäytymiskomponentti määrittelee metodin `OnPlayerTriggerEnter(Player)`, isäntä välittää tapahtuman aina, kun kuka tahansa pelaaja saapuu mille tahansa sisällön juuriobjektin alla olevalle laukaisualueelle, vaikka komponentti ei käyttäisi laukaisimia lainkaan. Poista tyhjät ja tarpeettomiksi jääneet tapahtumametodit, sillä pelkkä tapahtuman välittäminenkin vie suoritusaikaa.

## Päivitysvaiheen valinta [#sample-at-the-right-phase]

| Vaihe | Käyttö |
|-------|---------|
| `PostLateUpdate` | Pelaajan lopullisen asennon lukeminen Avatar IK:n ja Network IK:n jälkeen. `Update` ja `LateUpdate` ovat tähän liian aikaisia. |
| `FixedUpdate` | Fysiikkaan sidottu työ. CVR:ssä `Time.fixedDeltaTime` seuraa näytön virkistystaajuutta (30 Hz:stä 144 Hz:iin), joten älä oleta taajuudeksi 50 Hz. |
| `Update` | Ulkoasun päivitys, syötteiden käsittely ja reagointi muutoksiin, jotka eivät riipu fysiikasta. |

Kun 20 yksinkertaista käyttäytymiskomponenttia tekee kukin kaksi isäntäkutsua `Update`-vaiheessa 60 hertsin taajuudella, kutsuja kertyy sekunnissa 2 400. Tämä määrä ei vielä kuormita järjestelmää merkittävästi. Jos samalla taajuudella toimii 200 komponenttia, joista kukin tekee 20 isäntäkutsua `Update`-vaiheessa, kutsuja kertyy sekunnissa 240 000, mikä näkyy jo mittauksissa.

## Profilointi [#profiling]

Vierasmoduulille ei vielä ole omaa profilointityökalua, joten suoritusaika mitataan kellon avulla. Lue `Time.realtimeSinceStartup` mitattavan koodilohkon alussa ja lopussa. Kumpikin lukukerta edellyttää yhtä isäntäkutsua, jonka osuus mitattavasta ajasta on käytännössä mitätön. Vierasmoduulissa yksittäisen kutsun sisäiseen ajanottoon sopii myös `System.Diagnostics.Stopwatch`, koska se lukee WASI-kelloa funktiolla `clock_time_get`, joka on määritetty luokassa `WasmStubs`. Käytä profiloinnin aikana `Debug.Log`-kutsuja säästeliäästi, sillä myös lokiin kirjoittaminen edellyttää isäntäkutsua.

## CVR-tiimin esimerkki [#worked-example-official-pattern]

CVR-tiimin omissa ohjeissa kamerasta luetut sijainti ja kierto asetetaan kohteelle seuraavasti.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

Kun kameran Transform-viite haetaan kerran ja sijainti ja kierto asetetaan yhdessä, isäntäkutsuja kertyy neljä. Erikseen tehtävistä hauista ja kirjoituksista kertyisi vähintään kuusi kutsua, ja koodi olisi vaikeampi lukea.

## Aiheeseen liittyvät sivut [#related]

Laskentabudjetti ja sen ylittämiseen johtavat tilanteet kuvataan sivulla [Rajoitukset](limits.md). Tapahtumien välitysvaiheet käydään läpi sivulla [Ajonaikainen elinkaari](runtime-lifecycle.md), ja jälkivaiheen tapahtumat ja suoritusjärjestys esitellään sivulla [Tapahtumat](events.md).
