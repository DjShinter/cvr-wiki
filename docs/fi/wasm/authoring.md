---
title: WASM-skriptin kirjoittaminen
description: "Kirjoita CVR:n WASM-skripti alusta asti luomalla C#-tiedosto ja WasmBehaviour-aliluokka, kytkemällä tapahtumat ja rekisteröimällä skripti projektikuvaajaan."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

WASM-skripti on C#-luokka, joka perii luokan `WasmBehaviour`. Luo se Unity-projektissa, jossa on CCK Wasm -paketti (`Assets > Create > CVR Wasm Behavior (C#)`), ja lisää `CCKWasmProjectDescriptor` avatarin, esineen tai maailman juuriobjektiin. Lisää sitten skriptikomponentti johonkin lapsiobjektiin tai lisää skripti projektikuvaajan `includedScripts`-luetteloon. Jos metodin nimi vastaa jotakin `UnityEvents`- tai `GameEvents`-luettelotyypin arvoa, metodi tunnistetaan automaattisesti ja sitä kutsutaan ajon aikana.

## Vaatimukset

Tarvitset CVR CCK:n kanssa yhteensopivan Unity-version sekä projektiin tuodun `CVR.CCK.Wasm`-paketin. Ensimmäinen koonti vaatii myös internetyhteyden. Koontiprosessi lataa .NET 10:n esiversion SDK:n, WASI SDK 25:n ja CCK:n WASM-moduulin 0.0.86 paikallisen sovellusdatakansion alikansioon `ChilloutVR/CVRBuildTools/`. Windowsissa sovellusdatakansio on `%LOCALAPPDATA%`.

## Luo käyttäytymiskomponentti

Valitse Unityssa Assets > Create > CVR Wasm Behavior (C#). Uusi tiedosto luodaan tästä mallista.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Luokan on perittävä `WasmBehaviour` suoraan tai toisen luokan kautta. Jos haluat lisätä luokan instansseja GameObject-objekteihin, luokan on oltava konkreettinen. `WasmBuildProcessor` ohittaa projektikuvaajan luettelon abstraktit tyypit.

Säilytä avainsana `partial`. Sekä `WasmBehaviour`-aliluokan että jokaisen `[WasmSerialized]`-attribuutilla merkityn oman luokan on oltava osittainen luokka. Koontiprosessi generoi luokan toisen osan, jonka kautta se liitetään serialisointiin. `WasmBehaviour`-luokka kääntyy ilman avainsanaa `partial`, mutta ei serialisoidu oikein, joten virhe jää helposti huomaamatta.

Voit käyttää tiedostokohtaista nimiavaruutta ja määrittää yhden ylätason tyypin tiedostoa kohti. CCK:n koontiprosessi kääntää vain keräämiensä tiedostopolkujen lähdekoodin. Kokonaista Unityn `asmdef`-kokoonpanoa ei käännetä.

## Kytke tapahtumat

Koontiprosessori tunnistaa tapahtumat metodien nimistä. Anna julkiselle tai yksityiselle metodille jommankumman luettelotyypin arvon nimi, niin metodia kutsutaan automaattisesti.

### Unityn tapahtumia

Tässä ovat yleisimmät tapahtumat. Koko luettelo on sivulla [Tapahtumat](./events.md).

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Pelin tapahtumat

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` laukeaa vain omistajan vaihtuessa, eikä `Networking.GetInstanceOwner()` palauta oikeaa pelaajaa pelin nykyisessä koontiversiossa. Skripti ei siis saa näillä selville, kuka omistaja on. Jos yhden pelaajan pitää päättää jaetun tilan arvosta, käytä pienimpään verkkotunnisteeseen perustuvaa mallia sivulta [Verkkotoiminnot](networking.md#authority-patterns).

### Estetyt Unityn tapahtumat

`WasmBehaviour` korvaa tapahtumat `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` ja `OnApplicationPause(bool)` tyngillä, joten niitä ei ajeta, vaikka määrittäisit ne. Tyngät ovat lohkossa `#if !CVR_SCRIPTING_ENVIRONMENT` luokassa `WasmScripting.WasmBehaviour`.

## Serialisoi tila

Julkiset kentät serialisoidaan oletusarvoisesti. Voit muuttaa käytäntöä kenttäkohtaisesti `WasmScripting`-nimiavaruuden attribuuteilla.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

Ilman attribuuttia serialisoidaan oletusarvoisesti C#:n primitiivityypit (`int`, `bool`, `string`, `float`, ...), `UnityEngine.Object`-viitteet, taulukot, `IList<T>` ja `IDictionary<K,V>` (lähde `WasmScripting.allow`). Kaikki säännöt ovat sivulla [Serialisointi](serialization.md).

## Liitä skripti sisältöjuureen

Avatarin, esineen tai maailman juuriobjektissa on oltava `CCKWasmProjectDescriptor`. Lisää se Inspectorissa valitsemalla `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Projektikuvaajan kentät määritellään luokassa `WasmScripting.CCKWasmProjectDescriptor`.

| Kenttä | Käyttötarkoitus |
| --- | --- |
| `enableDebugging` | Käyttää `Debug`-koontiasetusta, joka on hitaampi ja sisältää virheenkorjaussymbolit. Asetusta vaihdetaan myös automaattisesti Play Mode -tilassa. |
| `enableReflection` | Jättää asetuksen `<IlcDisableReflection>true</IlcDisableReflection>` pois generoidusta csproj-tiedostosta. Ottaa käyttöön ajonaikaisen reflektion, mikä kasvattaa `.wasm`-tiedostoa huomattavasti. |
| `includedScripts[]` | C#-skriptit, jotka käännetään moduuliin, vaikka hierarkiassa ei olisi niitä käyttävää komponenttia. Kussakin merkinnässä on `isActive` ja `MonoScript`-viite. |
| `projectDefines[]` | Omat esikääntäjän määrittelyt (`isActive` ja `define`). Nimet muunnetaan automaattisesti kelvollisiksi tunnisteiksi. |
| `externalProjectPath` | Oman `.csproj`-tiedostosi polku. Jos annat polun, koontiprosessi ajaa komennon `dotnet publish` suoraan kyseiselle tiedostolle, ohittaa csproj-tiedoston generoinnin ja käyttää komennon tulosta moduulina. |

Koontiprosessi löytää skriptin kahdella tavalla. Tavallisesti lisäät `WasmBehaviour`-aliluokkasi komponentiksi mihin tahansa sisältöjuuren alla olevaan GameObject-objektiin, sillä koontiprosessori käy hierarkian läpi. Voit myös lisätä `MonoScript`-viitteen `includedScripts`-luetteloon. Näin voit sisällyttää aputyypit ja dynaamisesti kutsuttavat takaisinkutsut, joita et lisää komponenteiksi.

## Käännösaikaiset määrittelyt

Generoitu csproj-tiedosto määrittelee koottavan sisältötyypin mukaan täsmälleen yhden tunnisteista `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` ja `CVR_SCRIPTING_CONTEXT_WORLD`. Mukaan tulevat myös kaikki omat `projectDefines`-määrittelyt.

Kontekstitunnisteella on nykyään aiempaa enemmän merkitystä. Versiosta CCK 4.0.2 Preview.3 alkaen maailman moduuli linkitetään maailman linkittäjällä ja esineiden ja avatarien moduulit esineen linkittäjällä. Esineen linkittäjästä puuttuvat objektien luominen, globaalit renderöinti- ja fysiikka-asetukset, `Input`, GPU-laskenta sekä `World`, `WorldSettings`, `WorldPermissions` ja `FileStorage`. Esineen tai avatarin skriptistä tehdyt kutsut kääntyvät, mutta niillä ei ole ajon aikana vaikutusta. Rajaa siis vain maailmoille tarkoitettu koodi ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD`. Ero selitetään [Käyttöoikeudet-sivun linkittäjiä käsittelevässä osiossa](permissions.md#layer-1-the-linker).

Skriptien ajoympäristössä on määritelty myös `CVR_SCRIPTING_ENVIRONMENT`. `WasmScripting.WasmBehaviour` käyttää sitä tiedoston alussa. Sen avulla voit erottaa Unityn editorissa käytettävät työkalut WASM-muotoon käännettävästä koodista. Voit esimerkiksi rajata vain editorissa käytettävät tyypit ehdolla `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Kutsu skriptin metodeja

Skriptin sisällä kutsut ovat tavallisia C#-metodikutsuja. Koontiprosessori käsittelee Unityn `UnityEvent`-järjestelmästä käyttäytymiskomponenttiin tulevat kutsut, kuten `Button.onClick`. Se kirjoittaa pysyvät kutsut uudelleen, jotta ne kulkevat metodin `TriggerScriptEvent(...)` kautta. Katso [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md).

## Nykyiset rajoitukset

Jokaisen `WasmBehaviour`-aliluokan ja jokaisen oman `[WasmSerialized]`-luokan on oltava `partial`, jotta serialisointigeneraattori voi täydentää luokan.

CCK ei sisällytä WASM-moduuliin pääskenen ulkopuolisten prefabien skriptejä. Lisää tarvitsemasi objektit pääskeneen, pidä ne pois käytöstä siihen asti kunnes tarvitset niitä ja instansoi ne sieltä. Myös skenen ulkopuolisten prefabien hierarkian läpikäynti aiheuttaa käyttöoikeusvirheitä. Käyttöalueen selvitys antaa prefabin sisällölle arvon `CVRScriptScopeContext.None`, jonka jokainen käyttöoikeustarkistus hylkää.

Avatarien skriptit eivät läpäise käyttöoikeustarkistuksia peliasiakkaan nykyisessä versiossa. Avatarin juuriobjektin omistajakontekstiksi tulee `None`, joten jokainen `CheckAccess`-metodia kutsuva sidonta aiheuttaa avatareille poikkeuksen. Katso [Käyttöoikeudet-sivun skriptin kontekstia käsittelevä osio](permissions.md#layer-2-the-script-context).

`ScriptableObject`-kenttiä ei tueta. Säilytä yhteiset tiedot `WasmBehaviour`-komponentin serialisoiduissa kentissä.

`[DefaultExecutionOrder]` ei muuta skriptiesi suoritusjärjestystä suhteessa Unityn tai CVR:n omiin järjestelmiin. Älä myöskään oleta, että saman virtuaalikoneen käyttäytymiskomponentit ajetaan tietyssä järjestyksessä. Kun koodin on ajettava kaiken muun jälkeen, käytä `PostUpdate`-, `PostLateUpdate`- tai `PostFixedUpdate`-tapahtumaa (katso [Tapahtumien suoritusjärjestys](events.md#execution-order)).

`Animator` ei voi animoida `WasmBehaviour`-komponentin kenttiä. Ohjaa tilaa skriptistä metodikutsuilla.

`StartCoroutine` ja asynkroniset toiminnot ajetaan WASMin ainoassa säikeessä. Ne eivät palauta suoritusta Unitylle odotusten välissä. Tee toistuvat tehtävät metodissa `Update` tai `FixedUpdate`.

## Tarkista ennen koontia

Tarkista, että juuriobjektissa on `CCKWasmProjectDescriptor` ja että jokainen viitattu `MonoScript`-tyyppi perii luokan `WasmBehaviour` ja on `partial`. Jätä skriptistä pois rajapinnat, joita ei ole käytettävissä, kuten `Application`, `System.IO` ja `System.Net`. Jätä esineen tai avatarin skriptistä pois myös vain maailmoille tarkoitetut rajapinnat (katso [Puuttuvat rajapinnat](api/not-exposed.md)). Varmista myös, ettei skripti nojaa edellä mainittuihin estettyihin Unity-tapahtumiin.

Tallenna pelin aikana tarvittava tila kenttiin, jotka noudattavat serialisoinnin oletussääntöjä tai joissa on attribuutti `[WasmSerialized]`. Jokaisen ajon aikana instansoitavan GameObject-objektin on oltava valmiiksi pääskenessä. Objekti saa olla pois käytöstä. `WasmBehaviour`-komponentissa ei saa olla `ScriptableObject`-kenttiä.

## Lähde

| Lähde | Sisältö |
| --- | --- |
| `WasmScripting.WasmBehaviour` | WASM-skriptien perimä `MonoBehaviour`-kantaluokka. Sisältää myös tyhjät tyngät tapahtumille `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ja `OnConnectedToServer`. |
| Nimiavaruus `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`) ja `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Projektikuvaajan kentät (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Valinnan `Assets > Create > CVR Wasm Behavior (C#)` käyttämä malli. |

## Aiheeseen liittyvää

[Tapahtumat](events.md) luettelee kaikki tapahtumat ja niiden allekirjoitukset. [Käyttöoikeudet](permissions.md) kertoo, miksi kutsu voi aiheuttaa `WasmAccessDeniedException`-poikkeuksen. [Koontiprosessi](build-pipeline.md) kuvaa, mitä tapahtuu, kun aloitat koonnin CCK:n painikkeella.
