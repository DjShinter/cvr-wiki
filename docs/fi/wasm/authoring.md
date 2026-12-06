---
title: WASM-skriptin kirjoittaminen
description: "CVR:n WASM-skriptin kirjoittaminen alusta asti, C#-tiedoston luomisesta ja WasmBehaviour-aliluokasta tapahtumien kytkentään ja skriptin rekisteröintiin projektikuvaajassa."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

WASM-skripti on C#-luokka, joka perii `WasmBehaviour`-luokan. Luo skripti CCK Wasm -paketin sisältävässä Unity-projektissa valitsemalla `Assets > Create > CVR Wasm Behavior (C#)` ja lisää `CCKWasmProjectDescriptor` avatarin, propin tai maailman juuriobjektiin. Liitä sitten skripti komponentiksi johonkin lapsiobjektiin tai lisää se projektikuvaajan `includedScripts`-luetteloon. Kun metodin nimi vastaa `UnityEvents`- tai `GameEvents`-luettelotyypin arvoa, CCK tunnistaa metodin automaattisesti ja peli kutsuu sitä ajon aikana.

## Koontivaatimukset [#prerequisites]

WASM-skriptien koonti edellyttää CVR CCK:n kanssa yhteensopivaa Unity-versiota ja projektiin tuotua `CVR.CCK.Wasm`-pakettia. Ensimmäinen koonti vaatii internetyhteyden, sillä CCK lataa .NET 10:n SDK:n esiversion, WASI SDK 25:n ja CCK:n WASM-moduulin 0.0.86 paikallisten sovellustietojen alikansioon `ChilloutVR/CVRBuildTools/`. Windowsissa paikallisten sovellustietojen kansion polku on ympäristömuuttujassa `%LOCALAPPDATA%`.

## Käyttäytymiskomponentin luominen [#create-a-behaviour]

Valitse Unityssa Assets > Create > CVR Wasm Behavior (C#), niin editori luo C#-tiedoston seuraavan mallin pohjalta.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Luokan on perittävä `WasmBehaviour` joko suoraan tai toisen luokan kautta. GameObjectiin voi lisätä komponentiksi vain konkreettisen luokan instanssin, ja `WasmBuildProcessor` ohittaa projektikuvaajan luettelossa olevat abstraktit tyypit.

Säilytä avainsana `partial`, sillä sekä `WasmBehaviour`-aliluokan että jokaisen oman `[WasmSerialized]`-attribuutilla merkityn luokan on oltava osittainen. CCK generoi koonnissa luokan toisen osan, joka kytkee luokan serialisointiin. `WasmBehaviour`-aliluokka kääntyy myös ilman avainsanaa `partial`, joten virhe jää helposti huomaamatta, vaikka serialisointi ei toimi oikein.

Tiedostokohtainen nimiavaruus ja yksi ylätason tyyppi tiedostoa kohti toimivat sellaisinaan. CCK kääntää vain keräämänsä lähdetiedostot, joten Unityn `asmdef`-kokoonpano ei siirry mukaan kokonaisuutena.

## Tapahtumien kytkentä [#hook-events]

Anna julkiselle tai yksityiselle metodille sama nimi kuin jommankumman luettelotyypin arvolle. Koontikäsittelijä tunnistaa tapahtuman nimen perusteella, jolloin peli kutsuu metodia automaattisesti.

### Yleisimmät Unity-tapahtumat [#unity-events-subset]

Alla ovat tavallisimmat Unityn tapahtumametodit. Kaikki tapahtumat on lueteltu sivulla [Tapahtumat](./events.md).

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

### Pelin tapahtumat [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

Koska `OnInstanceOwnerChange` laukeaa vain omistajan vaihtuessa eikä `Networking.GetInstanceOwner()` palauta pelin nykyisessä buildissa todellista pelaajaa, skripti ei voi selvittää kummallakaan, kuka on instanssin omistaja. Jos jaetun tilan ohjausvastuu kuuluu yhdelle pelaajalle, käytä [verkkoliikenteen ohjeessa](networking.md#authority-patterns) kuvattua mallia, jossa pelaaja valitaan pienimmän verkkotunnisteen perusteella.

### Estetyt Unityn tapahtumat [#disallowed-unity-events]

`WasmBehaviour` sisältää tyngät tapahtumille `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` ja `OnApplicationPause(bool)`, joten peli ei kutsu näitä metodeja, vaikka ne olisi määritelty skriptissä. Tyngät sijaitsevat `#if !CVR_SCRIPTING_ENVIRONMENT` -lohkossa luokassa `WasmScripting.WasmBehaviour`.

## Tilan serialisointi [#serialize-state]

Julkiset kentät serialisoidaan oletusarvoisesti, ja oletusta voi muuttaa yksittäiselle kentälle `WasmScripting`-nimiavaruuden attribuuteilla.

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

`int`, `bool`, `string`, `float` ja muut C#:n primitiivityypit sekä `UnityEngine.Object`-viitteet, taulukot, `IList<T>` ja `IDictionary<K,V>` serialisoidaan oletusarvoisesti ilman attribuuttia (lähde `WasmScripting.allow`). Tarkemmat säännöt on koottu sivulle [Serialisointi](serialization.md).

## Skriptin liittäminen sisältöön [#attach-to-a-content-root]

Avatarin, propin tai maailman juurena toimiva GameObject tarvitsee `CCKWasmProjectDescriptor`-komponentin. Lisää komponentti Inspector-ikkunassa valitsemalla `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Alla ovat projektikuvaajan kentät, jotka määritellään luokassa `WasmScripting.CCKWasmProjectDescriptor`.

| Kenttä | Käyttötarkoitus |
| --- | --- |
| `enableDebugging` | Käyttää `Debug`-koontiasetusta, joka on hitaampi ja sisältää virheenkorjaussymbolit. Asetusta vaihdetaan myös automaattisesti Play Mode -tilassa. |
| `enableReflection` | Jättää asetuksen `<IlcDisableReflection>true</IlcDisableReflection>` pois generoidusta csproj-tiedostosta. Ottaa käyttöön ajonaikaisen reflektion, mikä kasvattaa `.wasm`-tiedostoa huomattavasti. |
| `includedScripts[]` | C#-skriptit, jotka käännetään moduuliin, vaikka hierarkiassa ei olisi niitä käyttävää komponenttia. Kussakin merkinnässä on `isActive` ja `MonoScript`-viite. |
| `projectDefines[]` | Omat esikääntäjän määrittelyt (`isActive` ja `define`). Nimet muunnetaan automaattisesti kelvollisiksi tunnisteiksi. |
| `externalProjectPath` | Oman `.csproj`-tiedostosi polku. Jos annat polun, koontiprosessi ajaa komennon `dotnet publish` suoraan kyseiselle tiedostolle, ohittaa csproj-tiedoston generoinnin ja käyttää komennon tulosta moduulina. |

Skriptin voi sisällyttää koontiin kahdella tavalla. Lisää tavallisesti `WasmBehaviour`-aliluokka komponentiksi mihin tahansa juuren alla olevaan GameObjectiin, sillä koontikäsittelijä käy hierarkian läpi. Lisää aputyyppejä tai dynaamisesti kutsuttavia takaisinkutsuja varten sen sijaan `MonoScript`-viite `includedScripts`-luetteloon, jos skriptiä ei lisätä komponentiksi.

## Käännösaikaiset määrittelyt [#compile-defines]

CCK lisää generoituun csproj-tiedostoon sisältötyypin mukaan tasan yhden tunnisteista `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` ja `CVR_SCRIPTING_CONTEXT_WORLD` sekä kaikki `projectDefines`-luettelon omat määrittelyt.

Kontekstitunnisteen merkitys kasvoi versiossa CCK 4.0.2 Preview.3, josta alkaen maailmojen moduulit linkitetään maailman linkittäjällä ja propien sekä avatarien moduulit propin linkittäjällä. Propin linkittäjästä puuttuvat objektien luonnin, globaalien renderöinti- ja fysiikka-asetusten, `Input`-rajapinnan ja GPU-laskennan sidonnat sekä rajapinnat `World`, `WorldSettings`, `WorldPermissions` ja `FileStorage`. Näihin kohdistuvat kutsut kääntyvät propin ja avatarin skripteissä, mutta niillä ei ole vaikutusta ajon aikana. Rajaa siksi vain maailmoille tarkoitettu koodi ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD`. Linkittäjien ero kuvataan [käyttöoikeusohjeen linkittäjiä käsittelevässä osiossa](permissions.md#layer-1-the-linker).

Skriptien ajoympäristössä on määritelty myös `CVR_SCRIPTING_ENVIRONMENT`, jota `WasmScripting.WasmBehaviour` käyttää tiedoston alussa. Tunnisteella voi erottaa Unity-editorin työkalut WASM-muotoon käännettävästä koodista. Rajaa esimerkiksi vain editorissa käytettävät tyypit ehdolla `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Skriptin metodikutsut [#invoke-and-call]

Skriptin sisällä käytetään tavallisia C#-metodikutsuja. Kun käyttäytymiskomponenttia kutsutaan Unityn `UnityEvent`-järjestelmästä, esimerkiksi tapahtumasta `Button.onClick`, koontikäsittelijä kirjoittaa pysyvät kutsut automaattisesti uudelleen niin, että ne kulkevat metodin `TriggerScriptEvent(...)` kautta. Menettely kuvataan sivulla [Unity-tapahtumien uudelleenkytkentä](unity-events-rewiring.md).

## Nykyiset rajoitukset [#current-limitations]

Kuten edellä kuvattiin, jokaisen `WasmBehaviour`-aliluokan ja jokaisen oman `[WasmSerialized]`-attribuutilla merkityn luokan on oltava `partial`, jotta serialisointigeneraattori voi tuottaa luokalle toisen osan.

CCK jättää pääskenen ulkopuolisten prefabien skriptit WASM-moduulin ulkopuolelle. Lisää tarvittavat objektit pääskeneen, pidä ne poissa käytöstä, kunnes niitä tarvitaan, ja instansoi ne sieltä. Myös skenen ulkopuolisten prefabien hierarkian läpikäynti aiheuttaa käyttöoikeusvirheitä, koska prefabin sisältö saa käyttöalueen `CVRScriptScopeContext.None`, jonka kaikki käyttöoikeustarkistukset hylkäävät.

Avatarien skriptit eivät läpäise peliasiakkaan nykyisessä buildissa käyttöoikeustarkistuksia. Koska avatarin juuriobjekti saa omistajakontekstin `None`, jokainen `CheckAccess`-metodia kutsuva sidonta aiheuttaa poikkeuksen avatarin skriptissä. Syy on kuvattu [Käyttöoikeudet-sivun skriptikontekstia käsittelevässä osiossa](permissions.md#layer-2-the-script-context).

Koska `ScriptableObject`-kenttiä ei tueta, säilytä jaettu tieto `WasmBehaviour`-komponentin serialisoiduissa kentissä.

`[DefaultExecutionOrder]` ei vaikuta siihen, milloin skriptit suoritetaan suhteessa Unityn tai CVR:n omiin järjestelmiin. Älä myöskään tukeudu saman virtuaalikoneen käyttäytymiskomponenttien keskinäiseen suoritusjärjestykseen. Jos koodi on suoritettava vasta kaiken muun jälkeen, käytä `PostUpdate`-, `PostLateUpdate`- tai `PostFixedUpdate`-tapahtumaa. Niiden ajoitus kuvataan [tapahtumien suoritusjärjestyksen ohjeessa](events.md#execution-order).

Koska `Animator` ei voi animoida `WasmBehaviour`-komponentin kenttiä, muuta tilaa kutsumalla metodeja skriptistä.

`StartCoroutine` ja asynkroniset toiminnot suoritetaan WASM:n ainoassa säikeessä, eivätkä ne luovuta suoritusta takaisin Unitylle odotusten välissä. Käytä säännöllisesti toistuviin tehtäviin metodia `Update` tai `FixedUpdate`.

## Koontia edeltävät tarkistukset [#before-you-build]

Tarkista, että juuriobjektissa on `CCKWasmProjectDescriptor` ja että jokaisella `MonoScript`-viitteellä osoitettu tyyppi perii luokan `WasmBehaviour` ja on merkitty avainsanalla `partial`. Varmista, ettei skripti käytä puuttuvia rajapintoja, kuten `Application`, `System.IO` ja `System.Net`, ja ettei propin tai avatarin skripti käytä vain maailmoille tarkoitettuja rajapintoja. Luettelo on sivulla [Puuttuvat rajapinnat](api/not-exposed.md). Tarkista myös, ettei skripti ole riippuvainen edellä kuvatuista estetyistä Unity-tapahtumista.

Säilytä peliin siirrettävä tila kentissä, jotka serialisoidaan oletussääntöjen perusteella tai jotka on merkitty `[WasmSerialized]`-attribuutilla. Jokaisen ajon aikana instansoitavan GameObjectin on oltava valmiiksi pääskenessä, jossa se voi olla poissa käytöstä. Varmista myös, ettei `WasmBehaviour`-komponentissa ole `ScriptableObject`-kenttiä.

## Lähde [#source]

| Lähde | Sisältö |
| --- | --- |
| `WasmScripting.WasmBehaviour` | WASM-skriptien perimä `MonoBehaviour`-kantaluokka. Sisältää myös tyhjät tyngät tapahtumille `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` ja `OnConnectedToServer`. |
| Nimiavaruus `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`) ja `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Projektikuvaajan kentät (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Valinnan `Assets > Create > CVR Wasm Behavior (C#)` käyttämä malli. |

## Aiheesta lisää [#related]

Kaikki tapahtumat ja niiden allekirjoitukset löytyvät sivulta [Tapahtumat](events.md). Syyt kutsun aiheuttamaan `WasmAccessDeniedException`-poikkeukseen kuvataan sivulla [Käyttöoikeudet](permissions.md). Sivulla [Koontiprosessi](build-pipeline.md) käydään läpi vaiheet, jotka CCK suorittaa, kun koonti käynnistetään sen painikkeella.
