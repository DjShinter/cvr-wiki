---
title: Arkitektur
description: Hur CVR integrerar Wasmtime, delar upp värdbindningarna mellan världslänkaren och proplänkaren och använder en egen Store för varje rotobjekt.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

För varje session skapar CVR en gemensam `Engine` från Wasmtime och två instanser av `Linker`. Världslänkaren används när världsmoduler instansieras, medan prop- och avatarmoduler använder proplänkaren, som har samma bindningar förutom de importer som bara finns för världar. Varje rotobjekt med en kompilerad modul får en egen `Store` och `Instance`. När ett anrop överskrider beräkningsbudgeten, som anges i millisekunder, använder CVR Wasmtimes epoker för att avbryta det. Arkitekturen förklarar både varför ett anrop kan få olika resultat i en prop och i en värld och hur objekthandtagen fungerar.

## Arkitekturens lager [#layers]

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| Lager | Innehåll |
| --- | --- |
| WASM-modul | Importerar från `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` och `wasi_snapshot_preview1` samt exporterar `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` och ingångspunkterna `scripting_call_*`. |
| Wasmtimes ABI | Modulens linjära minne och värden av typerna `i32`, `i64`, `f32` och `f64`. |
| `WasmVM` (värd, en per rotobjekt) | Den enskilda världens, propens eller avatarens `Store`, `Module`, `Instance` och `VMData`. |
| Världslänkare och proplänkare | `BindingManager.BindWorld` registrerar bindningarna som världar länkas mot, medan `BindingManager.BindProp` registrerar dem som props och avatarer länkas mot. |
| `WasmManager` | Processens gemensamma instanser av `Config` och `Engine`, tillgängliga via omslaget `CVR.Wasmtime`. |

## Gemensamma objekt i WasmManager [#shared-objects-wasmmanager]

De Wasmtime-objekt som är gemensamma för hela processen tillhör `WasmManager`.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` skapar `Config` med stöd för epokavbrott, referenstyper, flera returvärden, bulkminnesoperationer, felsökningsinformation, SIMD och WASM-undantag. Stödet för WASM-trådar är alltid avstängt. Därefter skapar metoden `Engine`, världslänkaren och proplänkaren, registrerar undantagstabellen (`BindingManager.Initialize`), lägger in bindningarna i respektive länkare och startar bakgrundstråden `WasmEpochTimer`. I Windows höjer metoden också systemtimerns upplösning till 1 ms så att tidsbudgeten kan mätas med tillräcklig precision.

CVR:s egen assembly `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`) fungerar som omslag för Wasmtime och har plattformsspecifika körmiljöer för `win-x64` och `android-aarch64` under `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. I äldre versioner av CCK ingick i stället paketet `Wasmtime.Dotnet` 34.0.2.

## Världslänkaren och proplänkaren [#two-linkers-world-and-prop]

Bindningarna registreras i respektive länkare av `WasmScripting.BindingManager`, en klass som också ingår i CCK.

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

`BindProp` registrerar bara de gemensamma stubbarna och anropar `RegisterBindings.RegisterProp` och `BindManualShared`. Via `BindManualShared` registreras `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` och de gemensamma CVR-API:erna Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop samt hjälpfunktionerna i WasmUtils i respektive länkare.

`WasmScriptingBridge` väljer länkare för den virtuella maskinen utifrån innehållstypen.

| Innehåll | Läses in av | Länkare |
| --- | --- | --- |
| Värld | `SetupWasmInScene` när världens scen har lästs in | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` som en del av innehållsladdningen | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` som en del av innehållsladdningen | `WasmManager.PropLinker` |

Bryggan skickar den valda länkaren till `WasmVM.Setup`. I Unity-redigerarens testläge gör CCK motsvarande val utifrån `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Bindningar som bara finns i världslänkaren [#what-only-the-world-linker-has]

| Grupp | Medlemmar |
| --- | --- |
| Hela bindningsklasser | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. Kompatibilitetsimporterna lägger till en överlagring av `Graphics.DrawMeshInstanced` och `RenderParams.lightProbeProxyVolume` i proplänkaren. |
| Skapande av objekt | `Object.Instantiate*`, `GameObject.AddComponent`, konstruktorer som `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` (alla överlagringar utom en) och `new RenderTexture` samt fabriksmetoder som `RenderTexture.GetTemporary`, `Sprite.Create` och `AudioClip.Create`. |
| Ändringar av globalt tillstånd | Skrivmetoder för `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, skugginställningarna i `QualitySettings`, `Random.InitState`, registrering av data och länkar i `NavMesh` samt `NavMeshSurface.BuildNavMesh`. |
| Direkt rendering | `Camera.Render*`, kommandobuffertar för kameror, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` samt `GraphicsBuffer.SetData` och `GetData`. |
| CVR-API:er | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Medlemmarna för respektive typ finns i [Bindningsöversikten](api/bindings-surface.mdx) och [Tillgängliga delar av UnityEngine](api/unity-surface.md).

En prop- eller avatarmodul går att länka även om den importerar en funktion som bara finns i världar, eftersom `WasmVM.FillNonLinkedWithEmptyStubs` ersätter varje funktionsimport utan bindning med en stubb som nollställer resultatet. Anropet får då ingen effekt och returnerar `0`, `false` eller `default`. Om resultatet ska vara ett objekt får modulen i stället handtaget `0`. Eftersom bara `-1` betyder null behandlar modulen handtaget som en objektreferens och skapar ett omslag. I ett propskript kan felet därför märkas först när skriptet försöker använda objektet.

## Genererade och handskrivna bindningar [#generated-and-hand-written-bindings]

För varje Unity-typ som har bindningar genereras en klass i `WasmScripting.Bindings.<Namespace>` i `Assembly-CSharp.dll`, både i spelet och i CCK. Till de klasserna hör `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` och `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Varje klass har metoderna `BindWorld` och `BindProp`, och för varje typ anropar `WasmScripting.Bindings.RegisterBindings` den metod som hör till länkaren.

När ett anrop kräver särskild hantering av dataöverföringen eller särskilda åtkomstvillkor används handskrivna bindningar i `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Samtliga CVR-bindningar är handskrivna (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` med flera), och motsvarande bindningar finns även i CCK.

För Unity-anrop som innebär större risk begränsar och kontrollerar skyddsklasserna argumenten (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`). Klasserna listas i [avsnittet om skyddsklasser i Begränsningar](limits.md#guards).

Spelet har också en bindningsklass för kompatibilitet med Unity 2022, `WasmScripting.Bindings.Legacy2022.Legacy2022Links`. Både `RegisterWorld` och `RegisterProp` anropar klassen sist och låter dess bindningar skugga tidigare bindningar med samma namn. Klassen hanterar de äldre importnamn som CCK-modulen fortfarande använder (`Rigidbody_get_velocity_1`, `PhysicMaterial_*`, `Object_fn_GetInstanceID_1` och cirka 130 till) genom att anropa motsvarande medlemmar i Unity 6. Samma bindningar registreras i båda länkarna. Namnen finns i [Kompatibilitetsimporter](api/unity-surface.md#compatibility-imports).

Mönstret för importnamnen är `<Type>_<kind>_<Member>_<overload>`, vilket syns i `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` och `GameObject_ctor_2`. CVR:s API:er använder importmodulen `CVR` (`Player_fn_GetUserId_1`), medan Unitys API:er använder moduler som får namn efter respektive namnrymd (`UnityEngine`, `TMPro`, ...).

## WasmVM per rotobjekt [#per-root-runtime-wasmvm]

Varje rotobjekt med komponenten `WasmVMAnchor` får också en `WasmVM`-komponent. Till `WasmVM` hör en `Module`, som hämtas ur diskcachen om hashvärdet för modulens byte matchar en post i cachen, och en `Store` som skapas med den gemensamma instansen av `Engine`. Maskinen äger också den `Instance` som `linker.Instantiate(store, module)` skapar samt `VMData`, som innehåller `WasmAccessManager`, modulens `memory` och dess exporter `scripting_alloc` och `scripting_raise_exception`, liksom en referens tillbaka till den virtuella maskinen.

Inför varje anrop till WASM-modulen sätter den virtuella maskinen värdet på `VMData.Current`, en trådlokal statisk variabel som läses av varje bindning. En bindning som körs på någon annan tråd än huvudtråden kastar `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Epokavbrott vid överskriden beräkningsbudget [#preemption]

`WasmVM.StartEpochTimer` räknar fram en tidsbudget i millisekunder ur den virtuella maskinens pott för beräkningstid och skickar den till `WasmManager.StartEpochTimer(store, budgetMs)`, som sätter epokgränsen för den aktuella Store-instansen till 1 och väcker timertråden. Om modulen fortfarande kör anropet när tiden tar slut anropar timertråden `Engine.IncrementEpoch()`, så att körningen avbryts med en WASM-trap. Världar har en större pott än props och avatarer, och de exakta värdena anges i [avsnittet om beräkningsbudgeten i Begränsningar](limits.md#compute-budget).

## Objekthandtag [#object-handles]

Över ABI-gränsen representeras värdobjekten av 64-bitars handtag som `WasmAccessManager` skapar. De lägsta 32 bitarna anger indexet för platsen i handtagstabellen och de högsta 32 bitarna anger versionen, medan `-1` står för nullhandtaget. På varje plats sparas också objektets åtkomstomfång vid den tidpunkt då omslaget skapades (`Self`, `ExternalContent`, ...). Om ett handtag används efter att objektet har förstörts eller ersatts kastas `WasmInvalidHandleException` ("Handle ... is stale").

## Översikt över byggprocessen [#build-time-summary]

När CCK bygger innehållet samlar `WasmBuildProcessor` in samtliga skriptkomponenter av typen `WasmBehaviour` och de skript som anges i `CCKWasmProjectDescriptor`. Därefter genererar byggprocessorn `WasmModule.csproj`, kör `dotnet publish` och sparar `Assets/WasmModule.wasm` på rotobjektets `WasmVMAnchor`. Varje steg beskrivs i [Byggprocessen](build-pipeline.md).

## Källa [#source]

| Typ | Ansvar |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, världslänkaren, proplänkaren och epoktimerns bakgrundstråd. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Anrop till `BindWorld` eller `BindProp` för att registrera bindningarna för respektive typ. |
| `WasmVM` | Store, modulcache, pott för beräkningstid och stubbar för importer utan bindning. |
| `WasmAccessManager` | Handtagstabellen och reglerna för att avgöra objektens åtkomstomfång. |
| `WasmScriptingBridge` | Kopplingen mellan innehållstyp och länkare. |

## Vidare läsning [#related]

[Modulens livscykel](runtime-lifecycle.md) följer modulen från inläsning till avveckling, medan [Behörigheter](permissions.md) beskriver hur varje bindning kontrollerar ägarkontext och åtkomstomfång. Beräkningsbudgeten, skyddsklasserna och kvoterna beskrivs i [Begränsningar](limits.md).
