---
title: Arkkitehtuuri
description: Miten CVR käyttää Wasmtimea, jakaa isäntäsidonnat maailman ja esineen linkittäjiin ja käyttää yhtä Store-instanssia sisältöjuurta kohti.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

CVR luo joka istunnossa yhden yhteisen Wasmtime-`Engine`-instanssin ja kaksi `Linker`-instanssia, yhden maailmoille ja toisen esineille. Maailmat instansoidaan maailman linkittäjällä. Esineet ja avatarit instansoidaan esineen linkittäjällä, josta puuttuvat vain maailmoille tarkoitetut tuonnit. Jokainen käännetyn moduulin sisältävä sisältöjuuri saa oman `Store`- ja `Instance`-instanssinsa. Jos kutsu ylittää millisekunteina mitattavan laskentabudjettinsa, se keskeytetään Wasmtimen epookkien avulla. Tässä kuvataan, miksi kutsu voi toimia esineessä eri tavalla kuin maailmassa ja mihin kahvoja käytetään.

## Kerrokset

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

## Yhteiset objektit ja WasmManager

`WasmManager` hallinnoi koko prosessin yhteisiä Wasmtime-objekteja.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` luo `Config`-asetukset ja ottaa käyttöön epookkeihin perustuvan keskeytyksen, viitetyypit, useat paluuarvot, muistialueoperaatiot, virheenkorjaustiedot, SIMD:n ja WASM-poikkeukset. WASM-säikeet ovat aina pois käytöstä. Sen jälkeen metodi luo `Engine`-instanssin ja molemmat linkittäjät, rekisteröi poikkeustaulukon (`BindingManager.Initialize`), rekisteröi kummankin linkittäjän sidonnat ja käynnistää `WasmEpochTimer`-taustasäikeen. Windowsissa metodi asettaa myös järjestelmäajastimen tarkkuudeksi 1 ms, jotta laskentabudjetin ajastin toimii tarkasti.

Wasmtimen kääre on CVR:n oma `CVR.Wasmtime`-kokoonpano (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). Alustojen `win-x64` ja `android-aarch64` natiivit ajoympäristöt ovat kansiossa `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Vanhemmissa CCK-versioissa käytettiin pakettia `Wasmtime.Dotnet` 34.0.2.

## Maailman ja esineen linkittäjät

`WasmScripting.BindingManager` täyttää linkittäjät. Sama luokka on mukana CCK:ssa.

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

`BindProp` rekisteröi vain samat tyngät ja kutsuu metodeja `RegisterBindings.RegisterProp` ja `BindManualShared`. `BindManualShared` lisää sidonnat `Debug.Log*`, `Object.Destroy*` ja `GameObject.GetComponent*` sekä molempien linkittäjien yhteiset CVR-rajapinnat. Nämä ovat Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop ja WasmUtils-apumetodit.

`WasmScriptingBridge` valitsee, mitä linkittäjää virtuaalikone käyttää.

| Sisältö | Lataava metodi | Linkittäjä |
| --- | --- | --- |
| Maailma | `SetupWasmInScene`, kun maailman skene on ladattu | `WasmManager.WorldLinker` |
| Esine | `SetupWasmOnGameObject` (sisällön lataustehtävä) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (sisällön lataustehtävä) | `WasmManager.PropLinker` |

CCK:n editorin testitilassa valinta tehdään samalla tavalla arvon `CVRAssetInfo.type` perusteella (`WasmScripting.WasmVM`).

### Vain maailman linkittäjän tarjoamat jäsenet

| Ryhmä | Jäsenet |
| --- | --- |
| Kokonaiset sidontaluokat | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` ja `AvatarBuilder`. |
| Objektien luominen | `Object.Instantiate*`, `GameObject.AddComponent` sekä konstruktorit ja tehdasmetodit, kuten `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`, `RenderTexture.GetTemporary`, `Sprite.Create` ja `AudioClip.Create`. |
| Globaalin tilan kirjoitusmetodit | `RenderSettings.*`-kirjoitusmetodit, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, `QualitySettings`-varjoasetukset, `Random.InitState`, `NavMesh`-tietojen ja linkkien rekisteröinti sekä `NavMeshSurface.BuildNavMesh`. |
| Suora renderöinti | `Camera.Render*`, kameran komentopuskurit, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` ja `GraphicsBuffer.SetData` / `GetData`. |
| CVR-rajapinnat | `World`, `WorldSettings`, `WorldPermissions` ja `FileStorage`. |

Tyyppikohtaiset luettelot ovat sivuilla [Rajapinnan sidonnat](api/bindings-surface.mdx) ja [UnityEngine-rajapinta](api/unity-surface.md).

Esineen tai avatarin moduuli linkittyy, vaikka se toisi vain maailmoille tarkoitetun funktion. `WasmVM.FillNonLinkedWithEmptyStubs` määrittää jokaiselle ilman sidontaa jääneelle funktiotuonnille tyngän, joka nollaa tulokset. Kutsulla ei ole vaikutusta, ja se palauttaa `0`, `false` tai `default`. Jos paluuarvon pitäisi olla objekti, moduuli saa kahvan `0` ja käärii sen objektiksi, sillä vain `-1` tarkoittaa null-arvoa. Esineestä tehty vain maailmoille tarkoitettu kutsu voi siis palauttaa objektin, jonka käyttäminen epäonnistuu vasta myöhemmin.

## Generoidut ja käsin kirjoitetut sidonnat

Unitylle generoidaan yksi sidontaluokka tyyppiä kohti nimiavaruuteen `WasmScripting.Bindings.<Namespace>`, sekä pelin että CCK:n DLL:ään `Assembly-CSharp.dll`. Esimerkkejä ovat `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` ja `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Jokaisessa on metodit `BindWorld` ja `BindProp`. `WasmScripting.Bindings.RegisterBindings` kutsuu jompaakumpaa jokaiselle tyypille.

Erityistä tiedonmuunnosta tai käyttörajoituksia tarvitseville kutsuille on käsin kirjoitetut sidonnat nimiavaruuden `WasmScripting.Bindings.Manual` luokissa (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Kaikki CVR-sidonnat on kirjoitettu käsin (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` ja niin edelleen). CCK:ssa on niistä vastaavat kopiot.

Riskialttiit Unity-kutsut kulkevat argumentteja tarkistavien ja rajaavien suojaluokkien kautta (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`). Ne luetellaan [Rajoitukset-sivun suojauksia käsittelevässä osiossa](limits.md#guards).

Aiemmat koontiversiot rekisteröivät myös Unity 2022:n yhteensopivuussidontaluokan `Legacy2022Links` molempiin linkittäjiin. Nykyisessä pelin koontiversiossa nämä vanhat tuontinimet johtavat tyhjiin tynkiin. Nimet luetellaan sivulla [Puuttuvat rajapinnat](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds).

Tuontinimet noudattavat kaavaa `<Type>_<kind>_<Member>_<overload>`, kuten `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` ja `GameObject_ctor_2`. CVR-rajapinnat käyttävät tuontimoduulia `CVR` (`Player_fn_GetUserId_1`). Unity-rajapinnat käyttävät nimiavaruutensa mukaan nimettyä moduulia (`UnityEngine`, `TMPro`, ...).

## Sisältöjuuren ajoympäristö ja WasmVM

Jokainen juuriobjekti, jolla on `WasmVMAnchor`, saa yhden `WasmVM`-komponentin (`WasmVM`). Virtuaalikoneella on oma `Module`, joka ladataan levyllä olevasta välimuistista, jos moduulin tavujen tiiviste täsmää, sekä oma `Store`, joka luodaan yhteisellä `Engine`-instanssilla. Virtuaalikoneella on myös `Instance`, jonka luo kutsu `linker.Instantiate(store, module)`, sekä `VMData`, joka sisältää `WasmAccessManager`-instanssin, vierasmoduulin `memory`-muistin, vierasmoduulin viennit `scripting_alloc` ja `scripting_raise_exception` sekä viitteen takaisin virtuaalikoneeseen.

`VMData.Current` on säiekohtainen staattinen kenttä, jota kaikki sidonnat lukevat. Virtuaalikone asettaa sen ennen jokaista kutsua vierasmoduuliin. Pääsäikeen ulkopuolella ajettava sidonta aiheuttaa `InvalidOperationException`-poikkeuksen (`WasmBindingUtils.ThrowIfNotMainThread`).

## Suorituksen keskeytys

`WasmVM.StartEpochTimer` laskee virtuaalikoneen jäljellä olevasta laskenta-ajasta millisekunteina ilmaistun budjetin. Se kutsuu `WasmManager.StartEpochTimer(store, budgetMs)`, joka asettaa Storen epookkirajaksi 1 ja herättää ajastinsäikeen. Jos vierasmoduulin kutsu on yhä käynnissä budjetin loputtua, säie kutsuu `Engine.IncrementEpoch()` ja vierasmoduulin suoritus keskeytyy. Maailmat saavat enemmän laskenta-aikaa kuin esineet ja avatarit. Tarkat arvot ovat [Rajoitukset-sivun laskentabudjettia käsittelevässä osiossa](limits.md#compute-budget).

## Objektikahvat

Isännän objektit kulkevat ABI:n yli 64-bittisinä kahvoina, jotka `WasmAccessManager` luo. Alimmat 32 bittiä ilmoittavat paikan indeksin ja ylimmät 32 bittiä version. `-1` on null-kahva. Kuhunkin paikkaan tallennetaan myös objektin käyttöalue (`Self`, `ExternalContent`, ...) sellaisena kuin se oli, kun objekti käärittiin. Tuhotun tai korvatun objektin kahvan käyttö aiheuttaa `WasmInvalidHandleException`-poikkeuksen ("Handle ... is stale").

## Koontivaihe

Kun kokoat CCK:lla, `WasmBuildProcessor` kerää kaikki `WasmBehaviour`-komponentit ja `CCKWasmProjectDescriptor`-luettelossa mainitut skriptit, luo tiedoston `WasmModule.csproj`, ajaa komennon `dotnet publish` ja tallentaa tiedoston `Assets/WasmModule.wasm` juuriobjektin `WasmVMAnchor`-komponenttiin. [Koontiprosessi](build-pipeline.md) käy läpi jokaisen vaiheen.

## Lähde

| Tyyppi | Vastuu |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, molemmat linkittäjät ja epookkiajastimen säie. |
| `BindingManager` | `BindWorld`, `BindProp` ja `BindManualShared`. |
| `RegisterBindings` | `BindWorld`- ja `BindProp`-sidontojen rekisteröinti kullekin tyypille. |
| `WasmVM` | Store, moduulivälimuisti, käytettävissä oleva laskenta-aika ja puuttuvien tuontien korvaaminen tyngillä. |
| `WasmAccessManager` | Kahvataulukko ja käyttöalueen selvittäminen. |
| `WasmScriptingBridge` | Linkittäjän valinta sisältötyypin mukaan. |

## Aiheeseen liittyvää

[Ajonaikainen elinkaari](runtime-lifecycle.md) seuraa moduulia lataamisesta purkamiseen. [Käyttöoikeudet](permissions.md) kertoo, miten kukin sidonta tarkistaa omistajuuden ja käyttöalueen. [Rajoitukset](limits.md) käsittelee laskentabudjettia, suojauksia ja kiintiöitä.
