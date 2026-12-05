---
title: API:er som saknas
description: Vilka API:er WASM-skript i CVR saknar åtkomst till i CCK 4.0.3-Preview.2-WASM, vad som händer om du anropar dem och vad du kan använda i stället.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Ett WASM-skript kan komma åt de Unity-typer som har en bindningsklass, värdfunktionerna i `CVR` och ett fåtal WASI-stubbar. Övriga anrop ger antingen kompileringsfel mot modulens körmiljö eller länkas till tomma stubbar som returnerar nollvärden. Här ser du vilka begränsningar du oftast stöter på och vad du kan använda i stället.

## Vad händer när ett API saknas?

Ett anrop fungerar bara om importen finns definierad i den länkare som innehållet använder. Definitionerna finns i de genererade Unity-bindningsklasserna i `WasmScripting.Bindings.*` (se [Bindningsöversikten](bindings-surface.mdx)), bland värdfunktionerna i `CVR` (se [CVR:s värdfunktioner](cvr-bindings.md)) och bland stubbarna för WASI och körmiljön i `WasmStubs`.

Innan modulen instansieras ersätts varje import som saknas i länkaren med en tom stubb (`WasmVM.FillNonLinkedWithEmptyStubs`). Stubben nollställer resultaten. Anropet returnerar därför `0`, `false`, en nollställd struktur eller en tom sträng utan att kasta något undantag. Ett objektresultat kommer tillbaka som handtaget `0`. Eftersom bara `-1` betyder null kapslar modulen in handtaget som ett objekt, och en nullkontroll fångar därför inte felet. Samma sak händer när ett avatar- eller propskript anropar en funktion som bara fungerar i världar, eftersom funktionen saknas i prop-länkaren. Se [Världs- och prop-länkaren i guiden till UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application

Saknar bindning.

| Medlem | Vad du kan använda i stället |
| --- | --- |
| `Application.platform`, `version`, `productName` | Saknar bindning. Välj kod vid kompileringen med hjälp av de villkorliga kompileringssymbolerna `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` och `_WORLD`. |
| `Application.Quit`, `OpenURL` | Saknar bindning. Det är CVR som äger processen. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Saknar bindning. Använd [Fillagring](../file-storage.md). |

## UnityEngine.Input (avatarer och props)

`Input` är bara bunden för världar. Världsskript kan anropa `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` och närliggande medlemmar. Medan CVR blockerar insignalerna, till exempel när en meny har fokus, returnerar alla dessa anrop `0`, `false` eller en tom sträng.

Avatar- och propskript saknar bindning för `Input`. Använd CVR:s API för insignaler (se [CVR:s insignaler](cvr-input.md)) eller interaktionskomponenter med beständiga UnityEvent-kopplingar (se [Omkoppling av Unity-händelser](../unity-events-rewiring.md)). `Input` återger inte knapptryckningar på VR-handkontroller på ett användbart sätt, så CVR:s API för insignaler passar bättre även i världar.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Alla de här typerna saknar bindning.

| Typ | Kommentar |
| --- | --- |
| `Screen` | Fönstret tillhör CVR. |
| `PlayerPrefs` | Använd [Fillagring](../file-storage.md) i världar. Avatarer och props saknar beständig lagring. |
| `Resources.Load`, `AssetBundle` | Innehåll kan bara ladda resurser som ingick i uppladdningen. Referera till resurserna via serialiserade fält. |

## UnityEngine.SceneManagement

Saknar bindning. Det gäller även strukturen `Scene`, som var tillgänglig i tidigare byggen. CVR laddar världarnas scener själv.

## Ljudmixrar och AudioListener

`AudioMixer`, `AudioMixerSnapshot` och `AudioListener` är inte längre bundna. `AudioMixerGroup` finns bara som värde för `AudioSource.outputAudioMixerGroup`. För att ändra värdet måste både ljudkällan och gruppen ligga i ditt eget innehåll. En `AudioSource` som läggs till vid körtid eller spelas upp via `AudioSource.PlayClipAtPoint` kopplas automatiskt till världens mixergrupp.

## Korutiner och yield-instruktioner

`Coroutine`, `MonoBehaviour.StartCoroutine` och `WaitFor*`-typerna saknar bindningsklasser. För tidsstyrda åtgärder kan du använda egna tidtagare i `Update` eller en liten tillståndsmaskin som du själv stegar fram.

## Större delen av UnityEngine.Rendering

Bara nio renderingstyper har bindningar. De är `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` och `SphericalHarmonicsL2`. Bland det som har försvunnit sedan tidigare byggen finns `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` och typerna för strålspårning från `UnityEngine.Experimental.Rendering`. Du kan bara koppla en kommandobuffert till en kamera i världar.

## API:er som bara fungerar i världar

De här API:erna finns bara i världslänkaren. Anrop från avatarer och props går därför till tomma stubbar.

| Grupp | API:er |
| --- | --- |
| Skapa objekt | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktorer för texturer och renderingstexturer, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Ändra globalt tillstånd | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skugginställningar i `QualitySettings`, NavMesh-data och länkar |
| GPU och direkt rendering | `Graphics.Blit` och alla överlagringar av `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktorerna för `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Insignaler och avatarer | `Input`, `AvatarBuilder` |
| CVR:s världs-API:er | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Den fullständiga listan finns under [Medlemmar som bara fungerar i världar](unity-surface.md#world-only-members) i guiden till UnityEngine.

## Finns i modulen men går inte att anropa

Kod som använder följande namn kan kompileras, men anropen fungerar inte i någon innehållstyp eftersom WASM-modulen i CCK och spelbygget skiljer sig åt.

| API | Vad som händer i det aktuella spelbygget |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` med flera) | Modulen deklarerar typen, men varken världslänkaren eller prop-länkaren definierar någon `CVRClone_*`-import. Alla anrop går till stubbar i världar, props och avatarer. `Create` returnerar ett klonobjekt med handtaget `0` utan att klona något. |
| `UnityEngine.PhysicsMaterial` och `PhysicMaterial` | Spelet binder `PhysicsMaterial`, men modulen har bara Unity 2022-namnet `PhysicMaterial`. Kod som använder `PhysicsMaterial` ger därför kompileringsfel. Det aktuella spelbygget binder inte längre `PhysicMaterial`, så varje anrop till `PhysicMaterial` går till en stubb. Skript kan varken skapa eller ändra fysikmaterial. Ställ in materialet på collidern i Unity. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Är bundna men kastar alltid `NotImplementedException`. Använd `LocalPlayer.CharacterController.SetPosition` och `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Är bundna för världar men kastar alltid `NotImplementedException`. I props och avatarer går anropen till stubbar. |

## Namn från Unity 2022 som spelet inte längre binder

WASM-modulen i CCK genererades mot spelets äldre Unity 2022-bindningar och har kvar de gamla namnen. Det aktuella spelbygget har tagit bort den uppsättningen, så 125 av värdfunktionerna saknas nu i både världs- och prop-länkaren. Ett skript som använder en sådan funktion går fortfarande att kompilera och ladda. Anropet går till en tom stubb i världar, props och avatarer och returnerar `0`, `false`, en nollvektor eller ett objekt med handtaget `0` utan att ge något fel. De Unity 6-namn som ersatt flera av dem (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`) saknar också bindningar. På respektive medlems sida i [Typreferensen](/wasm/api/types/) står det att anropet saknar effekt, och [valideraren](../validator.mdx) flaggar det.

| Borttaget | Vad du kan använda i stället |
| --- | --- |
| `Rigidbody.velocity` | Läs värdet med `rb.GetPointVelocity(rb.worldCenterOfMass)`. Ändra det med `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` fungerar fortfarande. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Ställ in dämpning och massa i Inspector eller använd `mass`, som fortfarande är bunden. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Använd `AddForce` och `bodyType`. Ställ in dämpningen i Inspector. |
| `ArticulationBody.velocity` | Saknar ersättare med bindning. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Jämför objekten direkt, använd `GetHashCode()` eller läs `RaycastHit.collider`. |
| `PhysicMaterial` (alla medlemmar) | Ställ in materialet på collidern i Unity. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Saknar ersättare med bindning. |
| `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` och vissa överlagringar av `RaycastNonAlloc` och `GetRayIntersectionNonAlloc` | Använd testanropen som allokerar minne, till exempel `Physics2D.Raycast` och `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` och `PointEffector2D` (`drag` och `angularDrag`) | Saknar ersättare med bindning. |
| `Light.shape`, `Light.cookieSize` | Ställ in värdena i Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Saknar ersättare med bindning. |
| `OffMeshLink` (alla medlemmar), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Använd `NavMeshLink` från `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Ställ in radbrytning vid ordgränser och kerning i Inspector. `SetText(string)` och `text` fungerar fortfarande. |
| `TMP_Asset` (`hashCode`, `instanceID`, `materialHashCode`), `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` (`spriteAsset` och `spriteIndex`), `TMP_TextInfo.Clear`, `ClearLineInfo` | Saknar ersättare med bindning. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` med en `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Använd de andra överlagringarna av samma medlem. |

## Bindningar med begränsad åtkomst

Bindningarna finns, men kontrollen av åtkomstomfånget begränsar vad du kan göra med dem.

`GameObject.Find` är bunden för alla innehållstyper och kan returnera objekt från annat innehåll. Du får dem med åtkomstomfånget `ExternalContent`, vilket ger dig läsåtkomst. `Object.Destroy` och `DestroyImmediate` kräver att målet finns i ditt eget innehåll.

Prefabresurser har åtkomstomfånget `None`. Alla anrop via ett handtag till en prefabresurs nekas, även läsning. För att använda resursen måste du anropa `Instantiate`, som bara fungerar i världar.

## ScriptableObject

Stöds inte. `ScriptableObject` förekommer bara som refererad bastyp och saknar bindningsklass. Fält som innehåller ett `ScriptableObject` följer inte med in i modulen. Lägg delade data i `[WasmSerialized]`-klasser på en `WasmBehaviour` eller i vanliga fält på en skriptkomponent för konfiguration. Se [Serialisering](../serialization.md).

## System.IO

Det finns inget filsystem. WASI-importerna är stubbar i `WasmStubs` med följande beteende.

| Import | Beteende |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | returnerar `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | returnerar `0` utan att ge några data |
| `environ_get`, `environ_sizes_get` | returnerar `0` med tomt resultat |
| `clock_time_get` | läser av riktiga klockor |
| `random_get`, `mono_wasm_browser_entropy` | fyller bufferten med värden från `System.Random` |
| `sched_yield`, `poll_oneoff` | returnerar `0` |

Använd [Fillagring](../file-storage.md) för beständiga data i världar. Slumpvärdena från `random_get` är inte kryptografiskt säkra eftersom de hämtas från `System.Random`.

## System.Net och nätverkssocklar

Direkt åtkomst till TCP, UDP och HTTP saknas. Använd [Nätverk](../networking.md) för att kommunicera med andra spelare i instansen. Världsbehörigheterna `HttpApiAllowed` och `HttpAllowedDomains` finns, men det här bygget saknar en värdfunktion för HTTP. Se [Världsbehörigheter](../world-permissions.md).

## Processer, P/Invoke och Reflection.Emit

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Underprocesser stöds inte. |
| `[DllImport]` | Modulen kan bara importera funktioner som CVR:s länkare definierar. Övriga importer går till tomma stubbar. |
| `System.Reflection.Emit` | Oförenlig med NativeAOT-verktygskedjan. Det genererade projektet sätter också `IlcDisableReflection` om du inte aktiverar reflektion på `CCKWasmProjectDescriptor`. Reflektion gör modulen betydligt större. |

## Trådar och asynkron kod

WASM-trådar är avstängda i Wasmtimes konfiguration, och `System.Threading.Thread` kan inte starta en riktig tråd. Kod med `Task` och `async` går att kompilera, men allt körs på den virtuella maskinens enda tråd under det händelseanrop som startade körningen. Alla Unity- och CVR-bindningar kastar dessutom `InvalidOperationException` om de anropas från någon annan tråd än huvudtråden.

## Händelser som inte anropas

Värden anropar aldrig `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eller `OnConnectedToServer`. Se [Händelser](../events.md).

## Sammanfattning

| Du vill | Använd |
| --- | --- |
| Läsa eller skriva en fil | [Fillagring](../file-storage.md) (i världar, kräver behörighet) |
| Skicka data till andra spelare | [Nätverk](../networking.md) |
| Läsa av tangentbord eller mus | `Input` i världar. [CVR:s insignaler](cvr-input.md) fungerar överallt. |
| Spawna objekt vid körtid | `Instantiate` i världar. Avatarer och props saknar stöd för detta. |
| Läsa användarens identitet | `Player.GetUserId()` med världsbehörigheten `AccessUserIdentity` |
| Ladda en resurs vid körtid | Lägg till en referens till resursen när du bygger. |
| Köra kod på en annan tråd | Går inte. |

## Relaterat

[Bindningsöversikten](bindings-surface.mdx) listar alla bindningar. [Tillgängliga delar av UnityEngine](unity-surface.md) går igenom medlemmar som bara fungerar i världar och de kontroller som görs. [Behörigheter](../permissions.md) förklarar varför ett bundet anrop ändå kan kasta ett undantag.
