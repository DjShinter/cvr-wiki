---
title: WASM-ajoympäristön arkkitehtuuri
description: Wasmtime CVR:ssä, isäntäsidontojen jako maailman ja propin linkittäjiin sekä sisällön juuriobjektien omat Store-instanssit.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

CVR luo jokaiseen istuntoon yhden yhteisen Wasmtimen `Engine`-instanssin ja kaksi `Linker`-instanssia. Maailman moduuli instansoidaan maailman linkittäjällä. Propien ja avatarien moduulit instansoidaan propin linkittäjällä, jossa on samat tuonnit maailmoille varattuja tuonteja lukuun ottamatta. Jokaiselle sisällön juuriobjektille, jolla on käännetty moduuli, luodaan omat `Store`- ja `Instance`-instanssit. Jos kutsu ylittää millisekunteina mitattavan laskentabudjetin, Wasmtime keskeyttää sen epookkien avulla. Sivulla kuvataan, miksi sama kutsu voi käyttäytyä propissa toisin kuin maailmassa ja miten kahva edustaa isännän objektia.

## Ajoympäristön kerrokset [#layers]

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Kerros | Sisältö |
| --- | --- |
| WASM-moduulisi (vieras) | Tuonnit moduuleista `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` ja `wasi_snapshot_preview1`. Viennit `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` ja `scripting_call_*`-aloituspisteet. |
| Wasmtimen ABI | Arvot `i32`, `i64`, `f32` ja `f64` sekä moduulin lineaarinen muisti. |
| `WasmVM` (isäntä, yksi sisältöjuurta kohti) | Yhden maailman, esineen tai avatarin `Store`, `Module`, `Instance` ja `VMData`. |
| Maailman ja esineen linkittäjät | `BindingManager.BindWorld` ja `BindingManager.BindProp` täyttävät linkittäjät. Maailmat linkitetään ensimmäisellä, esineet ja avatarit jälkimmäisellä. |
| `WasmManager` | Yhteiset `Config` ja `Engine` kääreen `CVR.Wasmtime` kautta. |

## WasmManager ja yhteiset Wasmtime-objektit [#shared-objects-wasmmanager]

Koko prosessin yhteiset Wasmtime-objektit ovat `WasmManager`-luokan hallinnassa.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` luo `Config`-asetukset, joissa ovat käytössä epookkikeskeytys, viitetyypit, useat paluuarvot, muistialueoperaatiot, virheenkorjaustiedot, SIMD ja WASM-poikkeukset. WASM-säikeet ovat aina poissa käytöstä. Asetusten pohjalta metodi luo `Engine`-instanssin ja molemmat linkittäjät, minkä jälkeen se rekisteröi poikkeustaulukon (`BindingManager.Initialize`) ja kummankin linkittäjän sidonnat sekä käynnistää `WasmEpochTimer`-taustasäikeen. Windowsissa metodi säätää lisäksi järjestelmäajastimen erottelukyvyksi yhden millisekunnin, jotta laskentabudjetin ajastin mittaa ajan tarkasti.

CVR käyttää Wasmtimen kääreenä omaa `CVR.Wasmtime`-kokoonpanoaan (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), jonka alustakohtaiset ajoympäristöt kohteille `win-x64` ja `android-aarch64` ovat kansiossa `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Vanhempien CCK-versioiden mukana toimitettiin `Wasmtime.Dotnet`-paketin versio 34.0.2.

## Maailman ja propin linkittäjät [#two-linkers-world-and-prop]

Linkittäjien sidonnat rekisteröi `WasmScripting.BindingManager`, joka sisältyy myös CCK:hon.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

`BindProp` rekisteröi samat tyngät ja kutsuu niiden lisäksi vain metodeja `RegisterBindings.RegisterProp` ja `BindManualShared`. `BindManualShared` lisää kummallekin linkittäjälle sidonnat kutsuihin `Debug.Log*`, `Object.Destroy*` ja `GameObject.GetComponent*` sekä yhteiset CVR-rajapinnat. Niihin kuuluvat Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal ja Prop sekä WasmUtils-apumetodit.

`WasmScriptingBridge` valitsee virtuaalikoneelle linkittäjän sisältötyypin perusteella.

| Sisältö | Lataava metodi | Linkittäjä |
| --- | --- | --- |
| Maailma | `SetupWasmInScene`, kun maailman skene on ladattu | `WasmManager.WorldLinker` |
| Esine | `SetupWasmOnGameObject` (sisällön lataustehtävä) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (sisällön lataustehtävä) | `WasmManager.PropLinker` |

Siltaluokka välittää valitun linkittäjän metodille `WasmVM.Setup`. CCK:n testitilassa linkittäjä valitaan editorissa samoin arvon `CVRAssetInfo.type` perusteella (`WasmScripting.WasmVM`).

### Vain maailman linkittäjään rekisteröitävät sidonnat [#what-only-the-world-linker-has]

| Ryhmä | Jäsenet |
| --- | --- |
| Kokonaiset sidontaluokat | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` ja `AvatarBuilder`. Yhteensopivuustuonnit lisäävät propin linkittäjään yhden `Graphics.DrawMeshInstanced`-ylikuormituksen ja ominaisuuden `RenderParams.lightProbeProxyVolume`. |
| Objektien luominen | `Object.Instantiate*`, `GameObject.AddComponent` sekä konstruktorit ja tehdasmetodit, kuten `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (kaikki ylikuormitukset yhtä lukuun ottamatta), `new RenderTexture`, `RenderTexture.GetTemporary`, `Sprite.Create` ja `AudioClip.Create`. |
| Globaalin tilan kirjoitusmetodit | `RenderSettings.*`-kirjoitusmetodit, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, `QualitySettings`-varjoasetukset, `Random.InitState`, `NavMesh`-tietojen ja linkkien rekisteröinti sekä `NavMeshSurface.BuildNavMesh`. |
| Suora renderöinti | `Camera.Render*`, kameran komentopuskurit, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` ja `GraphicsBuffer.SetData` / `GetData`. |
| CVR-rajapinnat | `World`, `WorldSettings`, `WorldPermissions` ja `FileStorage`. |

Sidonnat on eritelty tyypeittäin sivuilla [Rajapinnan sidonnat](api/bindings-surface.mdx) ja [UnityEngine-rajapinta](api/unity-surface.md).

Propin tai avatarin moduuli linkittyy, vaikka se toisi vain maailmoille tarkoitetun funktion, sillä `WasmVM.FillNonLinkedWithEmptyStubs` lisää jokaiselle ilman sidontaa jääneelle funktiotuonnille tuloksen nollaavan tyngän. Tyngän kutsu palauttaa arvon `0`, `false` tai `default` ilman muuta vaikutusta. Jos paluuarvon pitäisi olla objekti, moduuli saa kahvan `0` ja luo sille kääreen, sillä vain `-1` tarkoittaa null-arvoa. Kun propin skripti kutsuu vain maailmoille tarkoitettua funktiota, näin saatu objekti voi näyttää kelvolliselta, kunnes sitä yritetään käyttää.

## Generoidut ja käsin kirjoitetut sidonnat [#generated-and-hand-written-bindings]

Kutakin sidottua Unity-tyyppiä varten generoidaan yksi luokka nimiavaruuteen `WasmScripting.Bindings.<Namespace>` sekä pelin että CCK:n `Assembly-CSharp.dll`-kokoonpanoon. Tällaisia luokkia ovat esimerkiksi `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` ja `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Jokaisessa luokassa on metodit `BindWorld` ja `BindProp`, joista `WasmScripting.Bindings.RegisterBindings` kutsuu kullekin tyypille sitä, joka vastaa linkittäjää.

Jos kutsu edellyttää erityistä tietojen muuntamista tai pääsyn rajaamista, sen sidonta on kirjoitettu käsin johonkin nimiavaruuden `WasmScripting.Bindings.Manual` luokista (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Kaikki CVR-sidonnat on kirjoitettu käsin, ja CCK:ssa on vastaavat luokat, kuten `WasmScripting.PlayerBindings`, `PropBindings` ja `WorldBindings`.

Suojaluokat tarkistavat riskialttiiden Unity-kutsujen argumentit ja rajaavat tarvittaessa niiden arvoja. Luokat `WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards` ja `WasmInputGate` on lueteltu [Rajoitukset-sivun suojausosiossa](limits.md#guards).

Pelissä on myös Unity 2022:n yhteensopivuussidontaluokka `WasmScripting.Bindings.Legacy2022.Legacy2022Links`. Sekä `RegisterWorld` että `RegisterProp` kutsuvat sidontaluokkaa viimeiseksi. Tällöin luokka voi korvata linkittäjään aiemmin rekisteröityjä sidontoja. Luokka ohjaa CCK-moduulin yhä käyttämät vanhat tuonnit (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` ja noin 130 muuta) vastaaville Unity 6:n jäsenille samalla tavalla kummassakin linkittäjässä. Nimet on lueteltu kohdassa [Yhteensopivuustuonnit](api/unity-surface.md#compatibility-imports).

Tuonnin nimi muodostuu kaavan `<Type>_<kind>_<Member>_<overload>` mukaan. Esimerkkejä ovat `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` ja `GameObject_ctor_2`. CVR-rajapintojen tuonnit tulevat moduulista `CVR` (esimerkiksi `Player_fn_GetUserId_1`), kun taas Unity-rajapintojen tuontimoduulit noudattavat nimiavaruuksien nimiä, kuten `UnityEngine` ja `TMPro`.

## WasmVM sisällön juuriobjektissa [#per-root-runtime-wasmvm]

Peli lisää kunkin `WasmVMAnchor`-komponentin sisältävään juuriobjektiin yhden `WasmVM`-komponentin. Jos moduulin tavujen tiiviste täsmää, `WasmVM` lataa `Module`-instanssin levyvälimuistista. Virtuaalikoneella on oma `Store`-instanssi, joka luodaan yhteisen `Engine`-instanssin avulla, sekä `Instance`-instanssi, jonka palauttaa kutsu `linker.Instantiate(store, module)`. Virtuaalikoneen `VMData` sisältää `WasmAccessManager`-instanssin, vierasmoduulin muistin (`memory`), sen viennit `scripting_alloc` ja `scripting_raise_exception` sekä viitteen takaisin virtuaalikoneeseen.

Virtuaalikone asettaa ennen jokaista vierasmoduulin kutsua säiekohtaisen staattisen kentän `VMData.Current`, jota jokainen sidonta lukee. Jos sidontaa kutsutaan muussa kuin pääsäikeessä, se aiheuttaa `InvalidOperationException`-poikkeuksen (`WasmBindingUtils.ThrowIfNotMainThread`).

## Suorituksen keskeytys [#preemption]

`WasmVM.StartEpochTimer` laskee kutsun budjetin millisekunteina virtuaalikoneen täydentyvästä aikavarannosta ja kutsuu `WasmManager.StartEpochTimer(store, budgetMs)`-metodia, joka asettaa Store-instanssin epookkirajaksi 1 ja herättää ajastinsäikeen. Jos laskenta-aika loppuu kesken vierasmoduulin kutsun, säie kutsuu `Engine.IncrementEpoch()`-metodia, jolloin vierasmoduulin suoritus päättyy WASM-suoritusvirheeseen. Maailmojen aikavaranto on suurempi kuin propien ja avatarien. Tarkat arvot ovat [Rajoitukset-sivun laskentabudjettia käsittelevässä osiossa](limits.md#compute-budget).

## Objektikahvat [#object-handles]

ABI:n kautta isännän objekteihin viitataan 64-bittisillä kahvoilla, jotka `WasmAccessManager` luo. Kahvan 32 vähiten merkitsevää bittiä ilmaisevat paikan indeksin ja 32 eniten merkitsevää bittiä version. Arvo `-1` tarkoittaa tyhjää kahvaa. Kuhunkin paikkaan tallennetaan myös se käyttöalue (`Self`, `ExternalContent`, ...), joka objektilla oli kahvan luontihetkellä. Jos objekti on tuhottu tai korvattu, kahvan käyttö aiheuttaa `WasmInvalidHandleException`-poikkeuksen ja ilmoituksen "Handle ... is stale".

## Koontivaihe [#build-time-summary]

CCK:n koonnissa `WasmBuildProcessor` kerää kaikki `WasmBehaviour`-komponentit sekä `CCKWasmProjectDescriptor`-komponentissa luetellut skriptit. Niiden pohjalta se luo `WasmModule.csproj`-tiedoston, ajaa komennon `dotnet publish` ja tallentaa `Assets/WasmModule.wasm`-tiedoston juuriobjektin `WasmVMAnchor`-komponenttiin. Kaikki vaiheet kuvataan sivulla [Koontiprosessi](build-pipeline.md).

## Lähde [#source]

| Tyyppi | Vastuu |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, molemmat linkittäjät ja epookkiajastimen säie. |
| `BindingManager` | `BindWorld`, `BindProp` ja `BindManualShared`. |
| `RegisterBindings` | `BindWorld`- ja `BindProp`-sidontojen rekisteröinti kullekin tyypille. |
| `WasmVM` | Store, moduulivälimuisti, käytettävissä oleva laskenta-aika ja puuttuvien tuontien korvaaminen tyngillä. |
| `WasmAccessManager` | Kahvataulukko ja käyttöalueen selvittäminen. |
| `WasmScriptingBridge` | Linkittäjän valinta sisältötyypin mukaan. |

## Aiheesta lisää [#related]

Moduulin vaiheet latauksesta purkamiseen on kuvattu sivulla [Ajonaikainen elinkaari](runtime-lifecycle.md). Sidontojen omistajuus- ja käyttöaluetarkistukset esitellään sivulla [Käyttöoikeudet](permissions.md), ja laskentabudjetti, suojaukset ja kiintiöt sivulla [Rajoitukset](limits.md).
