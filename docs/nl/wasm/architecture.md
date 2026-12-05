---
title: Architectuur
description: Hoe CVR Wasmtime gebruikt, de hostbindings verdeelt over een wereldlinker en een proplinker en één Store per hoofdobject van de content gebruikt.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

CVR maakt per sessie één gedeelde Wasmtime-`Engine` en twee `Linker`-objecten aan. Bij het instantiëren gebruiken werelden de wereldlinker. Props en avatars gebruiken de proplinker, die dezelfde imports biedt behalve de imports die alleen voor werelden beschikbaar zijn. Elk hoofdobject van content met een gecompileerde module krijgt een eigen `Store` en `Instance`. Duurt een aanroep langer dan het rekenbudget in milliseconden toelaat, dan stopt Wasmtime die via zijn epoch-mechanisme. Op deze pagina lees je waarom een aanroep in een prop anders werkt dan in een wereld en wat een handle is.

## Lagen

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Laag | Inhoud |
| --- | --- |
| Je WASM-module (gast) | Imports uit `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` en `wasi_snapshot_preview1`. Exporteert `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` en de toegangspunten `scripting_call_*`. |
| Wasmtime-ABI | Waarden van het type `i32`, `i64`, `f32` en `f64`, plus het lineaire geheugen van de module. |
| `WasmVM` (host, één per hoofdobject van de content) | De `Store`, `Module`, `Instance` en `VMData` van één wereld, prop of avatar. |
| Wereldlinker en proplinker | `BindingManager.BindWorld` en `BindingManager.BindProp` vullen de twee linkers. Werelden gebruiken de eerste, props en avatars de tweede. |
| `WasmManager` | De gedeelde `Config` en `Engine`, via de wrapper `CVR.Wasmtime`. |

## Gedeelde objecten in WasmManager

`WasmManager` beheert de Wasmtime-objecten die het hele proces deelt.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` maakt de `Config` aan en schakelt onderbreking via epochs, referentietypen, meerdere retourwaarden, bulkgeheugenbewerkingen, debuginformatie, SIMD en WASM-uitzonderingen in. WASM-threads blijven altijd uitgeschakeld. Daarna maakt de methode de `Engine` en beide linkers aan, registreert ze de tabel met uitzonderingen (`BindingManager.Initialize`), vult ze elke linker met bindings en start ze een `WasmEpochTimer`-thread op de achtergrond. Op Windows stelt de methode ook de resolutie van de systeemtimer in op 1 ms, zodat de timer het rekenbudget nauwkeurig bewaakt.

De Wasmtime-wrapper is CVR's eigen assembly `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), met native runtimes voor `win-x64` en `android-aarch64` onder `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Oudere versies van de CCK leverden het pakket `Wasmtime.Dotnet` 34.0.2 mee.

## De wereldlinker en de proplinker

`WasmScripting.BindingManager` vult de linkers. Dezelfde klasse zit ook in de CCK.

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

`BindProp` registreert dezelfde stubs en roept verder alleen `RegisterBindings.RegisterProp` en `BindManualShared` aan. `BindManualShared` voegt `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` en de CVR-API's toe die beide linkers aanbieden. Dat zijn Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop en de hulpfuncties van WasmUtils.

`WasmScriptingBridge` bepaalt welke linker een VM gebruikt.

| Content | Geladen door | Linker |
| --- | --- | --- |
| Wereld | `SetupWasmInScene` nadat de wereldscène is geladen | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (laadtaak voor content) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (laadtaak voor content) | `WasmManager.PropLinker` |

De testmodus van de CCK in de Unity-editor maakt diezelfde keuze op basis van `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Wat alleen de wereldlinker biedt

| Groep | Leden |
| --- | --- |
| Volledige bindingklassen | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Objecten aanmaken | `Object.Instantiate*`, `GameObject.AddComponent` en constructors zoals `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Globale toestand wijzigen | Setters van `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, schaduwinstellingen van `QualitySettings`, `Random.InitState`, registratie van `NavMesh`-gegevens en links, `NavMeshSurface.BuildNavMesh`. |
| Rechtstreeks renderen | `Camera.Render*`, commandobuffers voor camera's, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` en `GetData`. |
| CVR-API's | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

De lijsten per type staan in [Beschikbare bindings](api/bindings-surface.mdx) en [Beschikbare UnityEngine-API](api/unity-surface.md).

Ook een prop- of avatarmodule die een functie importeert die alleen voor werelden beschikbaar is, kan linken. `WasmVM.FillNonLinkedWithEmptyStubs` vult namelijk elke ontbrekende functie-import in met een stub die het resultaat op nul zet. De aanroep heeft geen effect en geeft `0`, `false` of `default` terug. Voor een object geeft de stub handle `0` terug. Alleen `-1` betekent null, dus de module maakt er een objectwrapper van die niet null is. Daardoor kan een aanroep vanuit een prop je een object opleveren waarbij de fout pas bij later gebruik optreedt.

## Gegenereerde en handgeschreven bindings

De gegenereerde Unity-bindings staan per type in een klasse in `WasmScripting.Bindings.<Namespace>`, in `Assembly-CSharp.dll` van zowel het spel als de CCK. Voorbeelden zijn `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` en `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Elke klasse heeft een methode `BindWorld` en een methode `BindProp`. `WasmScripting.Bindings.RegisterBindings` roept voor elk type een van die methoden aan.

Aanroepen waarvoor gegevens op een bijzondere manier moeten worden overgedragen of waarvoor extra controles nodig zijn, hebben handgeschreven bindings in de klassen van `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Alle CVR-bindings zijn handgeschreven (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` enzovoort). De CCK bevat dezelfde bindings.

Unity-aanroepen met extra risico lopen via beveiligingsklassen (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) die argumenten controleren en begrenzen. Je vindt ze bij de [beveiligingscontroles onder Limieten](limits.md#guards).

Eerdere builds registreerden ook `Legacy2022Links`, een bindingklasse voor compatibiliteit met Unity 2022, in beide linkers. De huidige build doet dat niet meer, waardoor de oudere importnamen nu op lege stubs uitkomen. Zie [Niet beschikbaar](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds) voor de lijst.

Importnamen volgen het patroon `<Type>_<kind>_<Member>_<overload>`, zoals `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` en `GameObject_ctor_2`. CVR-API's gebruiken de importmodule `CVR` (`Player_fn_GetUserId_1`). De importmodules van Unity-API's zijn vernoemd naar hun naamruimte (`UnityEngine`, `TMPro`, enzovoort).

## WasmVM per hoofdobject

Elk hoofdobject met een `WasmVMAnchor` krijgt één `WasmVM`-component (`WasmVM`). De VM beheert een `Module` en een `Store`. Ze laadt de module uit de cache op schijf als de hash van de modulebytes overeenkomt en maakt de store aan op de gedeelde `Engine`. Ze beheert ook de `Instance` die `linker.Instantiate(store, module)` aanmaakt en de `VMData`. Die bevat de `WasmAccessManager`, het gastgeheugen `memory`, de gastexports `scripting_alloc` en `scripting_raise_exception` en een verwijzing terug naar de VM.

`VMData.Current` is een statische variabele met een eigen waarde per thread. Elke binding leest die variabele en de VM stelt die in vóór elke aanroep naar de gast. Een binding die buiten de hoofdthread draait, gooit een `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Aanroepen onderbreken

`WasmVM.StartEpochTimer` berekent een budget in milliseconden uit het beschikbare rekenbudget van de VM en roept `WasmManager.StartEpochTimer(store, budgetMs)` aan. Die methode stelt de epochdeadline van de store in op 1 en maakt de timerthread wakker. Loopt de gastaanroep nog als het budget op is, dan roept de thread `Engine.IncrementEpoch()` aan en stopt de gast met een WASM-trap. Werelden krijgen meer rekentijd dan props en avatars. De waarden staan bij het [rekenbudget onder Limieten](limits.md#compute-budget).

## Objecthandles

Hostobjecten gaan als 64-bits handles over de ABI. `WasmAccessManager` maakt die handles aan. De laagste 32 bits bevatten de index van een slot, de hoogste 32 bits een versienummer. De null-handle is `-1`. Elk slot legt ook de scope van het object vast (`Self`, `ExternalContent`, enzovoort) op het moment dat de wrapper wordt aangemaakt. Gebruik je een handle naar een vernietigd of vervangen object, dan krijg je een `WasmInvalidHandleException` ("Handle ... is stale").

## Wat er tijdens de build gebeurt

Als je met de CCK bouwt, verzamelt `WasmBuildProcessor` alle `WasmBehaviour`-componenten en de scripts die op `CCKWasmProjectDescriptor` staan. Daarna genereert de processor `WasmModule.csproj`, voert hij `dotnet publish` uit en slaat hij `Assets/WasmModule.wasm` op in de `WasmVMAnchor` van het hoofdobject. [Buildproces](build-pipeline.md) loopt alle stappen door.

## Bron

| Type | Inhoud |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, beide linkers en de thread voor de epochtimer. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registratie per type via `BindWorld` of `BindProp`. |
| `WasmVM` | Store, modulecache, beschikbaar rekenbudget en het invullen van ontbrekende imports met stubs. |
| `WasmAccessManager` | Handletabel en het bepalen van de scope. |
| `WasmScriptingBridge` | Keuze van de linker per contenttype. |

## Zie ook

[Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) volgt een module vanaf het laden tot het opruimen. [Rechten](permissions.md) legt uit hoe elke binding de eigenaar en de scope controleert. [Limieten](limits.md) behandelt het rekenbudget, de beveiligingscontroles en de quota.
