---
title: Suorituskyky
description: "Pidä CVR:n WASM-skriptit nopeina vähentämällä virtuaalikoneen rajan ylittäviä kutsuja, käyttämällä luettuja arvoja uudelleen ja välttämällä muistivarauksia joka ruudulla."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

CVR:n WASM-skripteissä eniten aikaa kuluu yleensä vierasmoduulin ja isännän välisiin kutsuihin. Jokaisen Unity- tai CVR-kutsun tiedot pitää muuntaa rajapinnan yli sidontaluokissa. Vierasmoduulin oma laskenta (`Mathf`, `Vector3` ja LINQ moduulin omille kokoelmille) vie siihen verrattuna vähän aikaa. Säilytä kerran haetut arvot, käsittele useita arvoja yhdellä rajapintakutsulla aina kun voit ja vältä muistivarauksia joka ruudulla ajettavassa koodissa.

## Rajapintakutsun kustannus

Jokainen Unity- tai CVR-rajapintakutsu etenee suunnilleen näin.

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

Jokainen edestakainen kutsu käy nämä vaiheet läpi, ja koko siihen kulunut aika lasketaan virtuaalikoneen laskentabudjettiin. Esineillä ja avatareilla käytettävissä on enintään 50 ms kutsua kohti ja täydentymisnopeus on 50 ms sekunnissa. Maailmoissa vastaavat luvut ovat 200 ms kutsua kohti ja 200 ms sekunnissa. Jos skripti käyttää aikaa nopeammin kuin aikavaranto täydentyy, varanto tyhjenee ja kutsulle jää aikaa vain alarajan verran (2 ms tai 10 ms). Tarkemmat tiedot ovat sivulla [Rajoitukset](limits.md#compute-budget).

## Käytä haettuja arvoja uudelleen

Aina kun luet ominaisuuden isännältä, kutsu kulkee virtuaalikoneen rajan yli kumpaankin suuntaan. Lue arvo kerran paikalliseen muuttujaan ja käytä sitä uudelleen.

### Toistuvat haut

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Yhteinen viite ja yksi kirjoituskutsu

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Säilytä viite tai arvo niin pitkään kuin siitä on hyötyä ja se pysyy käyttökelpoisena.

| Milloin | Mitä kannattaa säilyttää |
|-------|---------------|
| Kerran Start-metodissa | Viitteet skriptin omistamiin komponentteihin (`Rigidbody`, `Animator`, `TextMeshProUGUI`), oman juuriobjektin `transform` ja aloitussijainti. |
| Kerran tapahtumaa kohti | Vain kyseisessä tapahtumankäsittelijässä tarvittavat viitteet, kuten törmäyttimen `gameObject` ja pelaajan avatarin kahva. |
| Vältä hakuja Update-metodissa | Siirrä `GameObject.Find`-tyyppiset haut pois ruutukohtaisesta päivityksestä. |

## Käsittele useita arvoja samalla rajapintakutsulla

Yksi kaikki tarvittavat tiedot välittävä kutsu vie vähemmän aikaa kuin monta kutsua, jotka kukin vievät yhden arvon virtuaalikoneen rajan yli.

| Erilliset kutsut | Yhteinen kutsu |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Toistuvat `Material.SetFloat`-, `SetColor`- ja `SetVector`-kutsut | Luo yksi `MaterialPropertyBlock` ja ota se käyttöön yhdellä `Renderer.SetPropertyBlock`-kutsulla. |
| Suuren taulukon alkioiden lukeminen tai kirjoittaminen yksitellen | Yksi `ReadBlock`- tai `WriteBlock`-kutsu ja `Span<T>`-näkymä |
| `a.position.x`, `a.position.y`, `a.position.z` | Lue `a.position` kerran paikalliseen `Vector3`-muuttujaan. |

Ennen kuin haet arvot yksitellen, tarkista [rajapintaviitteestä](/wasm/api/), saatko ne samalla kutsulla.

## Tee laskenta vierasmoduulissa

Laskenta, merkkijonojen käsittely, lajittelu, jäsentäminen ja LINQ-kyselyt vierasmoduulin omille kokoelmille tehdään pelkällä C#-koodilla WASM-moduulin sisällä. Isäntäkutsuja ei tarvita, ja suoritusnopeus vastaa AOT-käännetyn .NET-koodin nopeutta. Lue tarvitsemasi arvot kerran, käsittele ne vierasmoduulissa ja kirjoita tulos takaisin yhdellä kutsulla.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Seuraavassa versiossa jokaisen komponentin lukeminen vaatii oman isäntäkutsunsa.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Vältä ruutukohtaisia muistivarauksia

Jokainen `new T[]`, `string`-interpolointi tai LINQ-kutsu `.ToArray()` varaa muistia. Roskienkeruu ajetaan vierasmoduulin ainoassa säikeessä. Pitkä keruukierros voi kuluttaa kutsun ajan loppuun ja johtaa epookkikeskeytykseen.

### Muistia varaavat operaatiot, joita kannattaa välttää metodeissa `Update` ja `FixedUpdate`

| Koodi | Kustannus |
|------|------|
| `$"{a} / {b}"` | Merkkijonon interpolointi varaa muistia. Rajoita HUD-näytön päivitystaajuus noin 10 hertsiin. Katso [04: Kierroskilpailu](examples/04-racing-system.md). |
| `list.ToArray()` / `list.ToList()` | Varaa muistia. |
| Viitetyypin `new` | Varaa muistia. Suosi arvotyyppisiä tietuerakenteita. |
| Paikallisia muuttujia kaappaava sulkeuma (`() => localVar`) | Varaa muistia sulkeumainstanssille. |

Jos tarvitset tilapäistä työtilaa joka ruudulla, varaa puskuri kerran ja säilytä se käyttäytymiskomponentissa.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Tilaa vain tarvitsemasi tapahtumat

Koontivaiheen tarkistin asettaa lipun jokaista löytämäänsä tapahtumametodin nimeä kohti. Jokainen asetettu lippu saa isännän välittämään kyseisen tapahtuman virtuaalikoneellesi. Jos määrittelet metodin `OnPlayerTriggerEnter(Player)` käyttäytymiskomponentissa, joka ei tarvitse laukaisimia, tapahtuman välitys vie silti aikaa aina, kun pelaaja saapuu johonkin sisältöjuuresi laukaisualueeseen. Poista tyhjät ja tarpeettomat tapahtumametodit, sillä pelkällä tapahtuman välitykselläkin on ajonaikainen kustannus.

## Lue arvot oikeassa vaiheessa

| Vaihe | Käyttö |
|-------|---------|
| `PostLateUpdate` | Pelaajan lopullisen asennon lukeminen Avatar IK:n ja Network IK:n jälkeen. `Update` ja `LateUpdate` ovat tähän liian aikaisia. |
| `FixedUpdate` | Fysiikkaan sidottu työ. CVR:ssä `Time.fixedDeltaTime` seuraa näytön virkistystaajuutta (30 Hz:stä 144 Hz:iin), joten älä oleta taajuudeksi 50 Hz. |
| `Update` | Ulkoasun päivitys, syötteiden käsittely ja reagointi muutoksiin, jotka eivät riipu fysiikasta. |

Jos 20 yksinkertaista käyttäytymiskomponenttia tekee kukin kaksi isäntäkutsua `Update`-vaiheessa 60 hertsin taajuudella, tuloksena on 2400 isäntäkutsua sekunnissa. Se sujuu helposti. Jos 200 komponenttia tekee kukin 20 kutsua `Update`-vaiheessa samalla taajuudella, tuloksena on 240 000 isäntäkutsua sekunnissa. Tämä määrä näkyy jo mittauksissa.

## Profilointi

Vierasmoduulille ei vielä ole omaa profiloijaa, joten mittaa suoritusaika kellon avulla. Kun luet `Time.realtimeSinceStartup`-arvon mitattavan koodilohkon alussa ja lopussa, kumpikin lukukerta maksaa yhden isäntäkutsun. Sen osuus mitatusta ajasta on yleensä hyvin pieni. Myös `System.Diagnostics.Stopwatch` toimii vierasmoduulissa saman kutsun sisäiseen ajanottoon, sillä se lukee WASI-kelloa (`clock_time_get`, määritelty luokassa `WasmStubs`). Käytä `Debug.Log`-kutsuja säästeliäästi profiloinnin aikana, sillä myös lokiin kirjoittaminen on isäntäkutsu.

## Esimerkki CVR-tiimin käyttämästä mallista

Tämä esimerkki on CVR-tiimin omista ohjeista.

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

Tässä tarvitaan neljä isäntäkutsua. Jos haet kameran Transform-komponentin erikseen sijainnille ja kierrolle sekä kirjoitat arvot erikseen, kutsuja kertyy vähintään kuusi. Koodi on samalla helpompi lukea.

## Aiheeseen liittyvää

[Rajoitukset](limits.md) kuvaa laskentabudjetin ja sen ylittämisen seuraukset. [Ajonaikainen elinkaari](runtime-lifecycle.md) näyttää, missä vaiheessa tapahtumat välitetään. [Tapahtumat](events.md) käsittelee jälkivaiheen tapahtumia ja suoritusjärjestystä.
