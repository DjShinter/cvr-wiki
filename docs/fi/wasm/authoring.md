---
title: WASM-skriptin kirjoittaminen
description: "ChilloutVR:n WASM-skriptien kirjoittaminen: luokkien säännöt, skriptien keskinäiset kutsut, skriptien lisääminen ajon aikana ja puuttuvat C#-ominaisuudet."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

WASM-skripti on C#-luokka, joka perii luokan `WasmBehaviour` ja liitetään komponentiksi maailman, propin tai avatarin objektiin. Skripti kirjoitetaan pitkälti samoin kuin Unityn `MonoBehaviour`, mutta käännös hiekkalaatikossa toimivaksi moduuliksi asettaa omat vaatimuksensa. Tällä sivulla käsitellään näitä vaatimuksia ja skriptien yhteistoimintaa.

## Käyttäytymiskomponentin luominen [#create-a-behaviour]

Valitse Project-ikkunassa Create > CVR Wasm Behavior (C#). Unity luo tämän mallin mukaisen tiedoston `NewWasmBehavior.cs`, jossa luokan nimi vastaa tiedoston nimeä.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Lisää skripti komponentiksi mihin tahansa sisällön objektiin ja käynnistä koonti. CCK löytää kaikki sisällön skriptikomponentit automaattisesti, myös epäaktiivisista objekteista, joten muita asetuksia ei tarvita. CCK Wasm Project Descriptor on valinnainen ja sisältää vain koontiasetuksia (katso [Koontiprosessi](build-pipeline.md#project-descriptor)).

## Skriptiluokkien säännöt [#rules-for-script-classes]

| Sääntö | Seuraus, jos sääntö ei täyty |
| --- | --- |
| Peri `WasmBehaviour` suoraan tai oman kantaluokan kautta. | Luokan `MonoBehaviour` perivä luokka ei käänny moduuliin (virhe `CS7036`) eikä toimi pelissä. |
| Määritä luokka osittaiseksi avainsanalla `partial`. | Koonti lisää luokan toisen osan ja epäonnistuu virheeseen `CS0260`. |
| Käytä julkista parametritonta konstruktoria tai jätä konstruktori määrittämättä. | Parametrillinen konstruktori aiheuttaa virheen `CS7036` koonnin luomassa tiedostossa. Parametriton konstruktori, jonka näkyvyys on `private` tai `protected`, aiheuttaa virheen `WASM0001`. Tee alustukset metodissa `Awake` tai `Start`. |
| Sijoita kuhunkin tiedostoon yksi skriptiluokka, jonka nimi vastaa tiedoston nimeä. | Unity edellyttää komponenttiensa nimien vastaavuutta. Ylimääräinen skriptiluokka samassa tiedostossa voi myös johtaa siihen, että peli luo väärän skriptin, sillä koonti numeroi skriptiluokat niiden nimen perusteella. |
| Anna jokaiselle skriptiluokalle yksilöllinen nimi myös eri nimiavaruuksissa. | Koonti erottaa skriptiluokat toisistaan pelkän nimen perusteella. Kaksi samannimistä luokkaa aiheuttaa koontivirheen eri nimiavaruuksissakin. Varoitus `CS8785` kertoo, että luodun tiedoston nimen on oltava yksilöllinen. Sitä seuraa `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Määritä yhteisen kantaluokan tapahtumametodit näkyvyydeltään `protected`. | Kantaluokan `private`-tapahtumametodi aiheuttaa koontivirheen `CS0122`. |
| Älä määritä julkisia kenttiä vain luettaviksi avainsanalla `readonly`. | Koonti epäonnistuu virheeseen `CS0192` (katso [Serialisointi](serialization.md#which-fields-are-included)). |

Abstraktit kantaluokat ovat sallittuja, kunhan objekteihin liitettävät luokat ovat konkreettisia. Myös tiedostokohtainen nimiavaruus on tuettu.

## Skriptien yhteistoiminta [#how-scripts-work-together]

Kaikki saman sisällön skriptit toimivat samassa moduulissa, joten ne toimivat keskenään kuten Unityn skriptit. Kun kentän tyyppinä on toinen skriptiluokka, kenttä näkyy Inspectorissa ja sen arvona on pelissä kyseinen skriptiobjekti. `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` ja niiden useita komponentteja palauttavat versiot löytävät oman sisällön skriptit luokan perusteella. `static`-kentät ovat yhteisiä kaikille sisällön skripteille. Toisen skriptin metodin kutsu on tavallinen C#-kutsu, josta ei aiheudu lisäkustannuksia.

Seuraavat kaksi skriptiä toimivat maailmoissa ja propeissa.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

Attribuutin `[ExternallyVisible]` ansiosta käyttöliittymän painike tai CVR Interactable voi kutsua metodia `Hit` (katso [Skriptien kutsuminen Unity-tapahtumista](unity-events-rewiring.md)). Muiden sisältöjen skriptit eivät ole käytettävissä. Prop ei esimerkiksi voi löytää eikä kutsua maailmaskriptiä. Lähetä viesti [verkkorajapinnan](networking.md) kautta, jotta se tavoittaa saman sisällön kopiot muissa peliasiakkaissa.

## Skriptien lisääminen ajon aikana [#adding-scripts-at-run-time]

Kutsu `AddComponent<T>()` omalla skriptiluokalla kääntyy ja toimii editorin CCK-testitilassa, mutta nykyisessä peliversiossa se aiheuttaa poikkeuksen maailmaskripteissä ja propien skripteissä. Lisää skripti Unityssa objektiin valmiiksi ja poista komponentin valintaruudun valinta. Aseta kentät koodista ja ota komponentti käyttöön asettamalla `enabled = true`. `OnEnable` suoritetaan heti ja `Start` ennen seuraavaa `Update`-kutsua. Seuraavat kaksi skriptiä toimivat maailmoissa ja propeissa.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

Unity-komponentteja, kuten `Light`, voi lisätä vain maailmoissa (katso [Vain maailmaskripteille sallitut kutsut](architecture.md#what-only-world-scripts-can-call)). Avatarin skripti ei voi lisätä mitään komponentteja nykyisessä peliversiossa.

## Käännösaikaiset määrittelyt [#compile-defines]

Koonti määrittää tasan yhden sisältötyyppiä kuvaavan symbolin. Näin muille sisältötyypeille tarkoitettu koodi voidaan jättää käännöksen ulkopuolelle.

| Määrittely | Milloin käytössä |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | Maailman koonnissa |
| `CVR_SCRIPTING_CONTEXT_PROP` | Propin koonnissa |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | Avatarin koonnissa |
| `CVR_SCRIPTING_ENVIRONMENT` | Aina WASM-koonnissa, ei koskaan Unityn omassa käännöksessä |

Sijoita vain maailmoissa toimivat kutsut ehdon `#if CVR_SCRIPTING_CONTEXT_WORLD` sisään, sillä ne kääntyisivät propeissa ja avatareissakin, mutta niillä ei olisi vaikutusta. Käytä ehtoa `#if !CVR_SCRIPTING_ENVIRONMENT` pelkästään Unitylle tarkoitetulle koodille, kuten editorin apufunktioille ja attribuuteille, joita moduuli ei sisällä. Omat määrittelyt lisätään projektikuvaajan Project Defines -kenttään.

Seuraava esimerkki on tarkoitettu maailmaan tai propiin. Avatarissa `lamp.enabled = true` aiheuttaa nykyisessä peliversiossa poikkeuksen (katso [Avatarin skriptit](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## Ominaisuuksien rajoitukset [#what-is-not-available]

| Ei käytettävissä | Korvaava toimintatapa |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Kutsut eivät käänny. Laske kulunutta aikaa metodissa `Update`. |
| Säikeet ja odottava `async`-koodi | Moduulissa ei ole säikeitä, eikä odottavan metodin suoritus jatku (katso [Skriptien suoritus](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` ja muut hiekkalaatikon ulkopuoliset rajapinnat | [Rajapinnan ulkopuoliset toiminnot](api/not-exposed.md) luettelee korvaavat toiminnot, kuten maailmoissa käytettävän [tiedostotallennuksen](file-storage.md). |
| Reflektio (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Käytä `switch`-lausetta tai delegaatteja tai valitse Enable Reflection (katso [Koontiprosessi](build-pipeline.md#reflection)). |
| `OnMouseDown` ja muut hiiritapahtumat, `OnGUI` | Käytä käyttöliittymän painiketta, CVR Interactable -komponenttia tai `CVRInput`-rajapintaa (katso [Tapahtumat](events.md#mouse-events)). |
| `Debug.DrawLine` ja `Debug.DrawRay` | Kutsut kääntyvät, mutta eivät piirrä mitään. |
| Omien ScriptableObject-resurssien tiedot | Säilytä yhteiset tiedot skriptin kentissä. |
| Skenen ulkopuolisten prefab-resurssien skriptit | Sijoita objekti skeneen tai propiin, tarvittaessa epäaktiivisena, ja kopioi se metodilla `Instantiate` (vain maailmoissa). |
| Skriptin kenttien animointi `Animator`-komponentilla | Ohjaa arvoja koodista tai lue Animator-parametreja. |

## Koontia edeltävät tarkistukset [#before-you-build]

Tarkista, että jokainen objektiin liitetty skriptiluokka perii luokan `WasmBehaviour` ja on määritetty avainsanalla `partial`, että yhteisten skriptien vain maailmoissa toimivat kutsut ovat ehdon `#if CVR_SCRIPTING_CONTEXT_WORLD` sisällä ja että jokaisella painikkeen kutsumalla metodilla on attribuutti `[ExternallyVisible]`. [Skriptien tarkistin](validator.mdx) tarkistaa, täyttääkö skripti nämä säännöt, jo ennen Unityn koontia.

## Aiheesta lisää [#related]

[Tapahtumat](events.md) luettelee kaikki tapahtumat allekirjoituksineen. [Serialisointi](serialization.md) kertoo, mitkä kentät siirtyvät peliin, [Skriptin käyttöoikeudet](permissions.md) kuvaa, miksi kutsu saatetaan estää, ja [Koontiprosessi](build-pipeline.md) selittää, mitä koontia käynnistettäessä tapahtuu.
