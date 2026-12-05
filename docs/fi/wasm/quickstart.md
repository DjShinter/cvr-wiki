---
title: Pikaopas
description: 'Kirjoita, kokoa ja aja ensimmäinen CVR:n WASM-skriptisi. Se kirjoittaa lokiin viestin "Hello, world!".'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Tämän ohjeen avulla saat ensimmäisen CVR:n WASM-skriptisi toimimaan. Asenna CCK Wasm -paketti, lisää `CCKWasmProjectDescriptor` sisältöjuureen ja kirjoita `WasmBehaviour`, joka tulostaa lokiin "Hello, world!". Kokoa ja lähetä sisältö lopuksi. Jos olet kirjoittanut Unity-skriptin aiemmin, tähän menee alle viisi minuuttia.

## Vaatimukset

Tarvitset CVR CCK:n kanssa yhteensopivan Unity-version ja projektiin tuodun `CVR.CCK.Wasm`-paketin. Ensimmäinen koonti vaatii myös internetyhteyden. Koontiprosessi lataa .NET 10:n esiversion SDK:n, WASI SDK 25:n ja CCK:n WASM-moduulin 0.0.86 paikallisen sovellusdatakansion alikansioon `ChilloutVR/CVRBuildTools/`.

## Nykyinen tila

WASM-skriptit toimivat jo pelin vakaata julkaisua seuraavassa public-scripting-haarassa sekä public-nightly-haarassa, mutta niiden kokoamiseen tarvittavaa WASM CCK:ta testataan vielä suljetusti kutsusta. Pitkällä aikavälillä WASM-skriptauksella on tarkoitus korvata CVR:n Lua-skriptaus.

## Vaihe 1. Luo skripti

Valitse Unityssa `Assets > Create > CVR Wasm Behavior (C#)` ja anna tiedostolle nimeksi `HelloWorld.cs`. Unity luo tiedoston tästä mallista.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Mallissa on kolme skriptin kannalta olennaista kohtaa.

| Kohta | Merkitys |
| --- | --- |
| `using WasmScripting;` | Tuo nimiavaruuden, jossa `WasmBehaviour` ja serialisointiattribuutit on määritelty. |
| `: WasmBehaviour` | Peri WASM-skripti suoraan tästä luokasta. `MonoBehaviour` on sen välillinen kantaluokka. |
| `partial` | Pakollinen. Serialisointikoodin generaattori tuottaa luokan toisen osan koonnin aikana. |

## Vaihe 2. Kirjoita tervehdys lokiin

Lisää lokikutsu metodiin `Start()`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)` on sidottu CVR:n lokijärjestelmään. Viesti näkyy Play Mode -tilassa Unityn konsolissa ja pelissä CVR:n lokissa.

## Vaihe 3. Lisää skripti GameObjectiin

1. Lisää skeneen kuutio valitsemalla `GameObject > 3D Object > Cube`.
2. Valitse kuutio.
3. Napsauta Inspectorissa Add Component, hae `HelloWorld` ja lisää se.

## Vaihe 4. Lisää projektikuvaaja

Sisällön juuriobjekti eli avatarin, esineen tai maailman GameObject tarvitsee `CCKWasmProjectDescriptor`-komponentin. Kokeile ensimmäistä skriptiä esineessä tai maailmassa. Nykyisessä peliasiakkaassa kaikki avatar-skriptin käyttöoikeustarkistuksen sisältävät kutsut aiheuttavat poikkeuksen. Tämä koskee lähes kaikkia Unity-kutsuja (katso [Käyttöoikeudet](permissions.md#layer-2-the-script-context)). Tässä esimerkissä käytetty `Debug.Log` toimii myös avatarissa, koska kutsussa ei ole käyttöoikeustarkistusta. Jos jatkat avatarilla, seuraava kokeilemasi kutsu todennäköisesti aiheuttaa poikkeuksen.

1. Valitse sisältöjuuri.
2. Valitse Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Jätä oletusasetukset voimaan. Koontiprosessi löytää `WasmBehaviour`-komponentit automaattisesti.

Siirrä `HelloWorld`-GameObject tarvittaessa sisältöjuuren lapsiobjektiksi.

## Vaihe 5. Kokoa sisältö

Kokoa sisältö CCK:ssa tavalliseen tapaan. Jos kokoat esineen, valitse `CVRSpawnable` ja napsauta Upload. Käytä avatarin tai maailman vastaavaa lähetyspainiketta. Ensimmäisen koonnin aikana Unityn konsolissa näkyvät edistymispalkit `Installing .NET SDK` ja `Installing WASI SDK`. Kertaluonteinen asennus kestää muutaman minuutin. Sen jälkeen työkalut löytyvät välimuistista ja koonti valmistuu muutamassa sekunnissa.

Koonti tuottaa tiedoston `Assets/WasmModule.wasm` ja lisää sisältöjuureen siihen viittaavan `WasmVMAnchor`-komponentin.

## Vaihe 6. Tarkista loki

Kun liityt instanssiin, jossa kokoamasi sisältö on käytössä, CVR lataa WASM-moduulin ja välittää sille `Start`-tapahtuman. Peliasiakkaan lokiin tai Play Mode -tilassa Unityn konsoliin pitäisi ilmestyä tämä viesti.

```text
Hello, world!
```

## Mitä lukea seuraavaksi

[WASM-skriptin kirjoittaminen](authoring.md) käy läpi koko työnkulun, serialisointiattribuutit ja projektikuvaajan kentät. [Tapahtumat](events.md) kertoo, mitä muita tapahtumia voit käsitellä (`Update`, `OnPlayerJoined`, laukaisutapahtumat ja muut). [Käyttöoikeudet](permissions.md) selittää, miksi jotkin kutsut aiheuttavat poikkeuksen ja miten voit ottaa hiekkalaatikon rajoitukset huomioon koodissa.

[Esimerkit](/wasm/examples/) näyttävät vaihe vaiheelta, miten rakennat kokonaisen kilpa-ajojärjestelmän. [Suorituskyky](performance.md) näyttää, miten pidät skriptin nopeana sen kasvaessa.

## Jos jokin meni pieleen

[Vianmääritys](troubleshooting.md) käsittelee tavallisimmat aloitusongelmat. Ensimmäisen koonnin lataus voi jumittua, näennäisesti tuotu tyyppi voi aiheuttaa virheen `error CS0103`, kutsu voi aiheuttaa poikkeuksen `WasmAccessDeniedException` tai skripti voi kääntyä mutta jäädä toimettomaksi ilman virheilmoitusta.
