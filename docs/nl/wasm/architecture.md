---
title: Architectuur
description: De opbouw van de WASM-runtime in CVR met een gedeelde Wasmtime-engine, afzonderlijke linkers voor hostbindings en één Store per hoofdobject van de content.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

CVR maakt per sessie één gedeelde Wasmtime-`Engine` en twee `Linker`-objecten aan. Modules van werelden krijgen een instantie via de wereldlinker. Voor props en avatars gebruikt CVR de proplinker, waarin alleen de imports ontbreken die zijn voorbehouden aan werelden. Elk hoofdobject van de content met een gecompileerde module krijgt een eigen `Store` en `Instance`. Overschrijdt een aanroep het rekenbudget in milliseconden, dan onderbreekt CVR de uitvoering via het epochmechanisme van Wasmtime. Die opbouw verklaart waarom sommige aanroepen in een prop anders werken dan in een wereld en welke rol handles spelen.

## Lagen van de runtime [#layers]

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
| WASM-module (gast) | De module importeert functies uit `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` en `wasi_snapshot_preview1` en exporteert `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` en de toegangspunten `scripting_call_*`. |
| Wasmtime-ABI | Waarden van de typen `i32`, `i64`, `f32` en `f64`, samen met het lineaire geheugen van de module. |
| `WasmVM` (host, één per hoofdobject van de content) | Een `Store`, `Module`, `Instance` en `VMData` voor één wereld, prop of avatar. |
| Wereldlinker en proplinker | `BindingManager.BindWorld` vult de linker voor werelden, terwijl `BindingManager.BindProp` de linker voor props en avatars vult. |
| `WasmManager` | De gedeelde `Config` en `Engine`, beschikbaar via de wrapper `CVR.Wasmtime`. |

## Gedeelde Wasmtime-objecten in WasmManager [#shared-objects-wasmmanager]

`WasmManager` beheert de Wasmtime-objecten die binnen het hele proces worden gedeeld.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` maakt de `Config` aan met ondersteuning voor onderbreking via epochs, referentietypen, meerdere retourwaarden, bulkgeheugenbewerkingen, debuginformatie, SIMD en WASM-uitzonderingen. WASM-threads blijven altijd uitgeschakeld. Vervolgens maakt de methode de `Engine` en beide linkers aan, registreert ze de tabel met uitzonderingen (`BindingManager.Initialize`), vult ze de linkers met bindings en start ze een achtergrondthread voor `WasmEpochTimer`. Onder Windows stelt de methode ook de resolutie van de systeemtimer in op 1 ms, zodat de timer het rekenbudget nauwkeurig kan bewaken.

CVR levert de Wasmtime-wrapper in de eigen assembly `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`). De native runtimes voor `win-x64` en `android-aarch64` staan onder `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Oudere CCK-versies gebruikten hiervoor het meegeleverde pakket `Wasmtime.Dotnet` 34.0.2.

## Wereldlinker en proplinker [#two-linkers-world-and-prop]

De klasse `WasmScripting.BindingManager` vult beide linkers en wordt ook met de CCK meegeleverd.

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

`BindProp` registreert dezelfde stubs en beperkt zich verder tot `RegisterBindings.RegisterProp` en `BindManualShared`. Via `BindManualShared` krijgen beide linkers toegang tot `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` en de gedeelde CVR-API’s Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal en Prop, plus de hulpfuncties van WasmUtils.

Welke linker de VM gebruikt, bepaalt `WasmScriptingBridge` aan de hand van het contenttype.

| Content | Laadmethode | Linker |
| --- | --- | --- |
| Wereld | `SetupWasmInScene`, nadat het spel de wereldscène heeft geladen | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject`, als onderdeel van het laden van de content | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject`, als onderdeel van het laden van de content | `WasmManager.PropLinker` |

Die klasse geeft de gekozen linker door aan `WasmVM.Setup`. In de testmodus van de CCK kiest de Unity-editor de linker op dezelfde manier, op basis van `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Bindings die alleen in de wereldlinker staan [#what-only-the-world-linker-has]

| Groep | API-elementen |
| --- | --- |
| Volledige bindingklassen | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` en `AvatarBuilder`. De compatibiliteitsimports voegen één overload van `Graphics.DrawMeshInstanced` en `RenderParams.lightProbeProxyVolume` toe aan de proplinker. |
| Objecten aanmaken | `Object.Instantiate*`, `GameObject.AddComponent`, constructors zoals `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (alle overloads op één na) en `new RenderTexture`, en factorymethoden zoals `RenderTexture.GetTemporary`, `Sprite.Create` en `AudioClip.Create`. |
| Globale toestand wijzigen | De setters van `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, de schaduwinstellingen in `QualitySettings`, `Random.InitState`, registratie van `NavMesh`-gegevens en links, en `NavMeshSurface.BuildNavMesh`. |
| Rechtstreeks renderen | `Camera.Render*`, commandobuffers voor camera’s, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` en `GetData`. |
| CVR-API’s | `World`, `WorldSettings`, `WorldPermissions` en `FileStorage`. |

De overzichten per type staan in [Beschikbare bindings](api/bindings-surface.mdx) en [Beschikbare UnityEngine-API](api/unity-surface.md).

Ook bij een import van een functie die alleen voor werelden beschikbaar is, kan een prop- of avatarmodule linken. `WasmVM.FillNonLinkedWithEmptyStubs` vult immers elke functie-import zonder binding in met een stub die nulwaarden teruggeeft. De aanroep heeft geen effect en geeft `0`, `false` of `default` terug. Als het resultaat een object hoort te zijn, geeft de stub handle `0` terug. Alleen `-1` betekent null, waardoor de module de handle verpakt als een object dat niet null is. Zo kan een propscript een object terugkrijgen waarbij de fout pas bij gebruik aan het licht komt.

## Gegenereerde en handgeschreven bindings [#generated-and-hand-written-bindings]

Per Unity-type staat er één gegenereerde bindingklasse in `WasmScripting.Bindings.<Namespace>`, in `Assembly-CSharp.dll` van zowel het spel als de CCK. Voorbeelden zijn `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` en `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Elke klasse biedt `BindWorld` en `BindProp`, waarvan `WasmScripting.Bindings.RegisterBindings` er per type één aanroept.

Bij aanroepen die een aparte omzetting van gegevens tussen gast en host of extra controles nodig hebben, staan de bindings in de handgeschreven klassen van `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Ook alle CVR-bindings zijn handgeschreven (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` enzovoort), met bijbehorende kopieën in de CCK.

Bij Unity-aanroepen met een hoger risico controleren en begrenzen beveiligingsklassen de argumenten (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`). De [beveiligingscontroles onder Limieten](limits.md#guards) geven de grenzen per klasse.

Het spel bevat ook de bindingklasse `WasmScripting.Bindings.Legacy2022.Legacy2022Links` voor compatibiliteit met Unity 2022. Zowel `RegisterWorld` als `RegisterProp` roept die klasse als laatste aan en staat toe dat nieuwe definities bestaande linkerdefinities met dezelfde naam overschrijven. De klasse koppelt de oude importnamen die de CCK-module nog gebruikt (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` en ongeveer 130 andere) in beide linkers op dezelfde manier aan API-elementen van Unity 6. De namen staan onder [Compatibiliteitsimports](api/unity-surface.md#compatibility-imports).

Het patroon voor importnamen is `<Type>_<kind>_<Member>_<overload>`, zoals in `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` en `GameObject_ctor_2`. CVR-API’s gebruiken de importmodule `CVR` (`Player_fn_GetUserId_1`), terwijl Unity-API’s een module gebruiken die de naam van hun naamruimte draagt (`UnityEngine`, `TMPro`, enzovoort).

## WasmVM per hoofdobject [#per-root-runtime-wasmvm]

Elk hoofdobject met een `WasmVMAnchor` krijgt één component van het type `WasmVM`. Die `WasmVM` beheert een `Module`, die uit de cache op schijf komt als de hash van de modulebytes overeenkomt, en een `Store`, die op de gedeelde `Engine` wordt aangemaakt. De VM beheert ook de `Instance` die `linker.Instantiate(store, module)` aanmaakt en de `VMData`, waarin de `WasmAccessManager`, het gastgeheugen `memory`, de gastexports `scripting_alloc` en `scripting_raise_exception` en een verwijzing naar de VM staan.

Vóór elke aanroep van de gastmodule stelt de VM `VMData.Current` in. Elke binding leest die statische variabele, die per thread een eigen waarde heeft. Een aanroep buiten de hoofdthread leidt tot een `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Onderbreking van aanroepen [#preemption]

`WasmVM.StartEpochTimer` berekent op basis van de tijdreserve van de VM een budget in milliseconden en roept `WasmManager.StartEpochTimer(store, budgetMs)` aan. Die methode zet de epochdeadline van de store op 1 en wekt de timerthread. Als de gastaanroep nog loopt wanneer het budget op is, roept de thread `Engine.IncrementEpoch()` aan en stopt de gastaanroep met een WASM-trap. Werelden hebben een grotere tijdreserve dan props en avatars. De waarden staan bij het [rekenbudget onder Limieten](limits.md#compute-budget).

## Objecthandles [#object-handles]

`WasmAccessManager` maakt 64-bits handles waarmee hostobjecten de ABI passeren. De laagste 32 bits geven de slotindex aan en de hoogste 32 bits het versienummer. De null-handle is `-1`. Elk slot bewaart ook de scope van het object (`Self`, `ExternalContent`, enzovoort) zoals die was bij het aanmaken van de wrapper. Een handle naar een vernietigd of vervangen object leidt bij gebruik tot een `WasmInvalidHandleException` (“Handle ... is stale”).

## Verwerking tijdens de build [#build-time-summary]

Bij een CCK-build verzamelt `WasmBuildProcessor` alle componenten van het type `WasmBehaviour` en de scripts die in `CCKWasmProjectDescriptor` staan. De processor genereert vervolgens `WasmModule.csproj`, voert `dotnet publish` uit en slaat `Assets/WasmModule.wasm` op in de `WasmVMAnchor` van het hoofdobject. Het [buildproces](build-pipeline.md) is per stap beschreven.

## Bron [#source]

| Type | Verantwoordelijkheid |
| --- | --- |
| `WasmManager` | Beheer van `Config`, `Engine`, de twee linkers en de timerthread voor epochs. |
| `BindingManager` | Definities van `BindWorld`, `BindProp` en `BindManualShared`. |
| `RegisterBindings` | Registratie via `BindWorld` of `BindProp` per type. |
| `WasmVM` | Beheer van de store, modulecache en tijdreserve, en aanvulling van ontbrekende imports met stubs. |
| `WasmAccessManager` | Beheer van de tabel met handles en bepaling van de scope. |
| `WasmScriptingBridge` | Selectie van de linker per contenttype. |

## Verwante onderwerpen [#related]

[Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) volgt de module vanaf het laden tot het opruimen. Onder [Rechten](permissions.md) staat hoe bindings de eigenaarscontext en scope controleren. [Limieten](limits.md) beschrijft het rekenbudget, de beveiligingscontroles en de quota.
