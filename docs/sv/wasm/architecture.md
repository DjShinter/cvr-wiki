---
title: Arkitektur
description: Hur CVR bäddar in Wasmtime, delar upp värdbindningarna mellan en världslänkare och en prop-länkare och använder en Store per innehållsrot.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

Vid varje session skapar CVR en gemensam `Engine` från Wasmtime och två `Linker`-instanser, en världslänkare och en prop-länkare. Världsmoduler instansieras med världslänkaren. Moduler för props och avatarer instansieras med prop-länkaren, som saknar de importer som bara används i världar. Varje rotobjekt för innehåll med en kompilerad modul får en egen `Store` och `Instance`. Anrop som går över beräkningsbudgeten i millisekunder avbryts med hjälp av Wasmtimes epoker. Här kan du se varför ett anrop beter sig annorlunda i en prop än i en värld och hur objekthandtag fungerar.

## Lager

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
| Din WASM-modul (gäst) | Importer från `CVR`, `UnityEngine`, `UnityEngine.UI`, `TMPro`, `env` och `wasi_snapshot_preview1`. Exporterar `_initialize`, `scripting_initialize`, `scripting_create_instance`, `scripting_alloc`, `scripting_raise_exception` och ingångspunkterna `scripting_call_*`. |
| Wasmtimes ABI | Värden av typerna `i32`, `i64`, `f32` och `f64` samt modulens linjära minne. |
| `WasmVM` (värd, en per innehållsrot) | `Store`, `Module`, `Instance` och `VMData` för en värld, prop eller avatar. |
| Världslänkare och prop-länkare | Fylls av `BindingManager.BindWorld` och `BindingManager.BindProp`. Världar länkas mot den första, props och avatarer mot den andra. |
| `WasmManager` | Gemensam `Config` och `Engine` via omslaget `CVR.Wasmtime`. |

## Gemensamma objekt i WasmManager

`WasmManager` äger de Wasmtime-objekt som hela processen delar.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` bygger `Config` med epokstyrda avbrott, referenstyper, flera returvärden, bulkminnesoperationer, felsökningsinformation, SIMD och WASM-undantag aktiverade. Stöd för WASM-trådar är alltid avstängt. Metoden skapar sedan `Engine` och båda länkarna, registrerar undantagstabellen (`BindingManager.Initialize`), lägger in bindningarna i båda länkarna och startar `WasmEpochTimer` i en bakgrundstråd. I Windows ställer den också in systemtimerns upplösning på 1 ms så att tidtagningen för beräkningsbudgeten blir tillräckligt exakt.

Omslaget kring Wasmtime är CVR:s egen assembly `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`), med plattformsspecifika körmiljöer för `win-x64` och `android-aarch64` under `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. Äldre versioner av CCK levererades med paketet `Wasmtime.Dotnet` 34.0.2.

## Länkare för världar och props

`WasmScripting.BindingManager` fyller länkarna. Samma klass ingår i CCK.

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

`BindProp` kör bara de gemensamma stubbarna, `RegisterBindings.RegisterProp` och `BindManualShared`. `BindManualShared` lägger till `Debug.Log*`, `Object.Destroy*`, `GameObject.GetComponent*` och de CVR-API:er som båda länkarna har. De API:erna är Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop och hjälpfunktionerna i WasmUtils.

`WasmScriptingBridge` avgör vilken länkare en virtuell maskin använder.

| Innehåll | Läses in av | Länkare |
| --- | --- | --- |
| Värld | `SetupWasmInScene` efter att världens scen har lästs in | `WasmManager.WorldLinker` |
| Prop | `SetupWasmOnGameObject` (uppgift för innehållsinläsning) | `WasmManager.PropLinker` |
| Avatar | `SetupWasmOnGameObject` (uppgift för innehållsinläsning) | `WasmManager.PropLinker` |

I CCK:s testläge i redigeraren görs samma val utifrån `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### Bindningar som bara finns i världslänkaren

| Grupp | Medlemmar |
| --- | --- |
| Hela bindningsklasser | `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Skapande av objekt | `Object.Instantiate*`, `GameObject.AddComponent` och konstruktorer som `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture` samt fabriksmetoderna `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Ändringar av globalt tillstånd | Sättmetoder i `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, skugginställningar i `QualitySettings`, `Random.InitState`, registrering av data och länkar i `NavMesh`, `NavMeshSurface.BuildNavMesh`. |
| Direkt rendering | `Camera.Render*`, kamerans kommandobuffertar, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` och `GetData`. |
| CVR-API:er | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Listorna för de enskilda typerna finns i [Bindningsöversikten](api/bindings-surface.mdx) och [Tillgängliga delar av UnityEngine](api/unity-surface.md).

En prop- eller avatarmodul som importerar en funktion som bara fungerar i världar kan ändå länkas. `WasmVM.FillNonLinkedWithEmptyStubs` ersätter varje olöst funktionsimport med en stubb som nollställer resultatet. Anropet får ingen effekt och returnerar `0`, `false` eller `default`. Om anropet ska returnera ett objekt får modulen handtaget `0`. Bara `-1` betyder null, så modulen skapar ett omslag runt handtaget som om det vore ett giltigt objekt. Felet kan därför märkas först när du försöker använda objektet i propskriptet.

## Genererade och handskrivna bindningar

De genererade Unity-bindningarna har en klass per typ i `WasmScripting.Bindings.<Namespace>` i `Assembly-CSharp.dll`, både i spelet och i CCK. Exempel är `WasmScripting.Bindings.UnityEngine.TransformLinks`, `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`, `WasmScripting.Bindings.TMPro.TMP_TextLinks` och `WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. Varje klass har metoderna `BindWorld` och `BindProp`. `WasmScripting.Bindings.RegisterBindings` anropar en av dem för varje typ.

Anrop som kräver särskild dataöverföring eller särskilda åtkomstvillkor har handskrivna bindningar i klasserna i `WasmScripting.Bindings.Manual` (`DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks`). Alla CVR-bindningar är handskrivna (`WasmScripting.PlayerBindings`, `PropBindings`, `WorldBindings` med flera) och har motsvarande kopior i CCK.

Unity-anrop som innebär större risk går genom skyddsklasser (`WasmEngineGuards`, `WasmGlobalStateGuards`, `WasmShaderGuards`, `WasmTextureGuards`, `WasmInputGate`) som begränsar och validerar argumenten. Se [skyddsklasserna i Begränsningar](limits.md#guards).

Äldre byggen registrerade även kompatibilitetsklassen `Legacy2022Links` för Unity 2022 i båda länkarna. I det aktuella spelbygget går de gamla importnamnen till tomma stubbar. Du hittar dem i [API:er som saknas](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds).

Importnamnen följer mönstret `<Type>_<kind>_<Member>_<overload>`, till exempel `Transform_get_position_1`, `Transform_set_position_1`, `Transform_fn_Find_1` och `GameObject_ctor_2`. CVR:s API:er använder importmodulen `CVR` (`Player_fn_GetUserId_1`). Unitys API:er använder en modul med samma namn som sin namnrymd (`UnityEngine`, `TMPro`, ...).

## En WasmVM per innehållsrot

Varje rotobjekt med en `WasmVMAnchor` får en `WasmVM`-komponent (`WasmVM`). Den virtuella maskinen äger en `Module`, som läses från diskcachen om hashvärdet för modulens byte stämmer, och en `Store` som skapas på den gemensamma `Engine`. Den äger också den `Instance` som `linker.Instantiate(store, module)` skapar. Dess `VMData` innehåller `WasmAccessManager`, modulens `memory`, modulens exporter `scripting_alloc` och `scripting_raise_exception` samt en referens tillbaka till den virtuella maskinen.

`VMData.Current` är en trådlokal statisk variabel som varje bindning läser. Den virtuella maskinen sätter den inför varje anrop till WASM-modulen. Om en bindning körs på en annan tråd än huvudtråden kastar den `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## Avbrott när tidsbudgeten tar slut

`WasmVM.StartEpochTimer` räknar fram en budget i millisekunder utifrån den virtuella maskinens pott för beräkningstid och anropar `WasmManager.StartEpochTimer(store, budgetMs)`. Det sätter lagrets epokgräns till 1 och väcker timertråden. Om anropet till WASM-modulen fortfarande körs när budgeten tar slut anropar timertråden `Engine.IncrementEpoch()`, vilket avbryter körningen med en WASM-trap. Världar har en större pott än props och avatarer. Tiderna finns i [avsnittet om beräkningsbudgeten i Begränsningar](limits.md#compute-budget).

## Objekthandtag

Värdobjekt passerar ABI-gränsen som 64-bitars handtag skapade av `WasmAccessManager`. De lägsta 32 bitarna anger platsens index och de högsta 32 bitarna anger versionen. Värdet `-1` är nullhandtaget. Varje plats lagrar också det åtkomstomfång objektet hade när omslaget skapades (`Self`, `ExternalContent`, ...). Om du använder ett handtag till ett objekt som har förstörts eller ersatts får du `WasmInvalidHandleException` ("Handle ... is stale").

## Vad som händer vid bygget

När du bygger med CCK samlar `WasmBuildProcessor` in alla `WasmBehaviour` och de skript som listas i `CCKWasmProjectDescriptor`. Den genererar `WasmModule.csproj`, kör `dotnet publish` och sparar `Assets/WasmModule.wasm` på rotobjektets `WasmVMAnchor`. [Byggprocessen](build-pipeline.md) går igenom varje steg.

## Källa

| Typ | Ansvar |
| --- | --- |
| `WasmManager` | `Config`, `Engine`, båda länkarna och epoktimerns tråd. |
| `BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `RegisterBindings` | Registrering via `BindWorld` eller `BindProp` för varje typ. |
| `WasmVM` | Store, modulcache, pott för beräkningstid och stubbar för olösta importer. |
| `WasmAccessManager` | Handtagstabell och fastställande av åtkomstomfång. |
| `WasmScriptingBridge` | Val av länkare utifrån innehållstyp. |

## Relaterat

[Modulens livscykel](runtime-lifecycle.md) följer en modul från inläsning till avveckling. [Behörigheter](permissions.md) förklarar hur varje bindning kontrollerar ägare och åtkomstomfång. [Begränsningar](limits.md) beskriver beräkningsbudgeten, skyddsklasserna och kvoterna.
