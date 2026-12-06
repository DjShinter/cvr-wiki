---
title: Pikaopas
description: 'Ensimmäisen CVR:n WASM-skriptin kirjoittaminen, koonti ja suoritus. Esimerkki kirjoittaa lokiin viestin "Hello, world!".'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Tässä ohjeessa luodaan ensimmäinen CVR:n WASM-skripti ja suoritetaan se pelissä. Asenna CCK Wasm -paketti, lisää sisällön juuriobjektiin `CCKWasmProjectDescriptor` ja kirjoita `WasmBehaviour`-skripti, joka tulostaa lokiin viestin ”Hello, world!”. Kokoa ja lähetä sisältö lopuksi CCK:ssa. Unity-skriptejä aiemmin kirjoittaneelta tähän kuluu alle viisi minuuttia.

## Edellytykset [#what-you-need]

Projekti edellyttää CVR CCK:n kanssa yhteensopivaa Unity-versiota sekä projektiin tuotua `CVR.CCK.Wasm`-pakettia. Ensimmäinen koonti vaatii internetyhteyden, sillä koontiprosessi lataa .NET 10 SDK:n esiversion, WASI SDK 25:n ja CCK:n WASM-moduulin 0.0.86 paikallisten sovellustietojen alikansioon `ChilloutVR/CVRBuildTools/`.

## WASM-tuen saatavuus [#status]

Peli suorittaa WASM-skriptejä jo vakaata julkaisua seuraavassa public-scripting-haarassa sekä public-nightly-haarassa. Skriptien koontiin tarvittava WASM CCK on vielä suljetussa testauksessa, johon pääsee vain kutsusta. WASM-skriptauksen on määrä korvata CVR:n Lua-skriptaus pitkällä aikavälillä.

## Vaihe 1. Skriptin luominen [#step-1-create-the-script]

Valitse Unityssa `Assets > Create > CVR Wasm Behavior (C#)` ja nimeä tiedosto `HelloWorld.cs`. Unity luo skriptin seuraavasta mallista.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

WASM-skriptin kannalta mallissa on kolme olennaista kohtaa.

| Kohta | Merkitys |
| --- | --- |
| `using WasmScripting;` | Tuo nimiavaruuden, jossa `WasmBehaviour` ja serialisointiattribuutit on määritelty. |
| `: WasmBehaviour` | Peri WASM-skripti suoraan tästä luokasta. `MonoBehaviour` on sen välillinen kantaluokka. |
| `partial` | Pakollinen. Serialisointikoodin generaattori tuottaa luokan toisen osan koonnin aikana. |

## Vaihe 2. Lokiviestin lisääminen [#step-2-say-hello]

Lisää lokiviestin kirjoittava kutsu `Start()`-metodiin.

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

`Debug.Log(string)` käyttää CVR:n lokijärjestelmää, joten viesti näkyy Play Mode -tilassa Unityn Console-ikkunassa ja pelissä CVR:n lokissa.

## Vaihe 3. Skriptin liittäminen GameObjectiin [#step-3-attach-to-a-gameobject]

1. Luo skeneen kuutio valitsemalla `GameObject > 3D Object > Cube`.
2. Valitse luotu kuutio.
3. Napsauta Inspectorissa Add Component -painiketta, etsi `HelloWorld` ja lisää se kuutioon.

## Vaihe 4. Projektikuvaajan lisääminen [#step-4-wire-a-content-descriptor]

Avatarin, propin tai maailman juurena toimiva GameObject tarvitsee `CCKWasmProjectDescriptor`-komponentin. Käytä ensimmäiseen kokeiluun propia tai maailmaa, sillä nykyisessä peliasiakkaassa avatarin skripti saa poikkeuksen jokaisesta kutsusta, joka tarkistaa käyttöoikeuden. Käytännössä tämä koskee lähes kaikkia Unity-kutsuja (katso [Käyttöoikeudet](permissions.md#layer-2-the-script-context)). Esimerkin `Debug.Log` toimii myös avatarissa, koska se ei tarkista käyttöoikeutta. Seuraava avatarissa kokeiltava kutsu kuitenkin todennäköisesti aiheuttaa poikkeuksen.

1. Valitse sisällön juuriobjekti.
2. Valitse Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Säilytä oletusasetukset, sillä koontikäsittelijä löytää `WasmBehaviour`-komponentit automaattisesti.

Jos `HelloWorld`-skriptin sisältävä GameObject ei vielä ole sisällön juuriobjektin lapsiobjekti, siirrä se juuriobjektin alle.

## Vaihe 5. Sisällön koonti [#step-5-build]

Kokoa sisältö CCK:ssa tavalliseen tapaan. Valitse propin kohdalla `CVRSpawnable` ja napsauta Upload-painiketta. Käytä avatarin tai maailman kohdalla vastaavaa lähetyspainiketta. Ensimmäisellä kerralla työkalujen asennus vie muutaman minuutin, ja Unityn Console-ikkunassa näkyvät edistymispalkit `Installing .NET SDK` ja `Installing WASI SDK`. Seuraavilla kerroilla koonti hyödyntää välimuistia ja valmistuu muutamassa sekunnissa.

Koonti tallentaa moduulin tiedostoon `Assets/WasmModule.wasm` ja lisää sisällön juuriobjektiin `WasmVMAnchor`-komponentin, joka viittaa tähän tiedostoon.

## Vaihe 6. Lokin tarkistaminen [#step-6-see-the-log]

Liity instanssiin, jossa koottu sisältö on käytössä. CVR lataa silloin WASM-moduulin ja välittää sille `Start`-tapahtuman. Seuraavan viestin pitäisi näkyä peliasiakkaan lokissa tai Play Mode -kokeilussa Unityn Console-ikkunassa.

```text
Hello, world!
```

## Seuraavat aiheet [#what-to-read-next]

[WASM-skriptin kirjoittaminen](authoring.md) käsittelee koko työnkulkua, serialisointiattribuutteja ja projektikuvaajan kenttiä. [Tapahtumat](events.md) luettelee muut skriptin käsiteltävissä olevat tapahtumat, kuten `Update`, `OnPlayerJoined` ja laukaisutapahtumat. [Käyttöoikeudet](permissions.md) selittää, mistä kutsujen poikkeukset johtuvat ja miten koodi kannattaa jäsentää hiekkalaatikon rajoitusten mukaan.

[Esimerkit](/wasm/examples/) etenevät vaiheittain kokonaiseen kilpa-ajojärjestelmään. [Suorituskyky](performance.md) neuvoo, miten skripti pysyy nopeana koodin kasvaessa.

## Vianmääritys [#if-something-went-wrong]

[Vianmääritys](troubleshooting.md) käsittelee tavallisimpia aloitusongelmia. Ensimmäisen koonnin lataus voi jäädä kesken, jo tuodulta vaikuttava tyyppi voi aiheuttaa virheen `error CS0103` ja kutsu voi päättyä poikkeukseen `WasmAccessDeniedException`. Joskus skripti kääntyy, mutta ei tee mitään eikä anna virheilmoitusta.
