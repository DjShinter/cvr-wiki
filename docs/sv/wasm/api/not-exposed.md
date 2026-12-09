---
title: API:er som saknas
description: API:er som WASM-skript i CVR inte kan använda med CCK 4.0.3-Preview.2-WASM, vad som händer vid anrop och vilka alternativ som finns.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "44e37b56b9ce"
---

Ett WASM-skript har bara åtkomst till Unity-typer med bindningsklass, värdfunktionerna i `CVR` och ett fåtal WASI-stubbar. Övriga anrop ger antingen fel när skriptet kompileras mot modulens körmiljö eller kopplas till tomma stubbar som nollställer returvärdena. Referensen beskriver de vanligaste begränsningarna och vilka alternativ som finns.

## Anrop till API:er som saknas [#how-a-missing-api-behaves]

Listan över tillåtna anrop bestäms av vilken länkare innehållet använder. Ett anrop fungerar bara om importen är definierad där. Definitionerna kommer från de genererade Unity-bindningsklasserna i `WasmScripting.Bindings.*` (se [Bindningsöversikten](bindings-surface.mdx)), värdfunktionerna i `CVR` (se [CVR:s värdfunktioner](cvr-bindings.md)) och stubbarna för WASI och körmiljön i `WasmStubs`.

Innan modulen instansieras kopplas varje import som modulen behöver men länkaren saknar till en tom stubb (`WasmVM.FillNonLinkedWithEmptyStubs`). Stubben nollställer returvärdet, så anropet returnerar `0`, `false`, en nollställd struktur eller en tom sträng utan att kasta något undantag. Om anropet ska returnera ett objekt får modulen handtaget `0` och kapslar in det i ett objekt, eftersom endast `-1` betyder null. En nullkontroll avslöjar därför inte att det begärda objektet saknas. Samma sak händer när ett avatar- eller propskript anropar en funktion som bara stöds i världar, eftersom proplänkaren saknar en definition för funktionen. Skillnaden beskrivs under [Världslänkaren och proplänkaren i guiden till UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application [#unityengineapplication]

Typen saknar bindning.

| Medlem | Begränsning och alternativ |
| --- | --- |
| `Application.platform`, `version`, `productName` | Medlemmarna är inte tillgängliga. De villkorliga kompileringssymbolerna `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` och `_WORLD` kan i stället styra vilken kod som tas med vid kompileringen. |
| `Application.Quit`, `OpenURL` | Medlemmarna är inte tillgängliga eftersom CVR äger processen. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Medlemmarna är inte tillgängliga. Alternativet är [Fillagring](../file-storage.md). |

## UnityEngine.Input (avatarer och props) [#unityengineinput-avatars-and-props]

Bindningen för `Input` finns bara för världar, där skripten kan anropa `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` och närliggande medlemmar. När CVR blockerar insignalerna, till exempel medan en meny har fokus, returnerar samtliga anrop `0`, `false` eller en tom sträng.

Eftersom avatar- och propskript saknar bindning för `Input` används i stället [CVR:s API för insignaler](cvr-input.md) eller interaktionskomponenter med beständiga lyssnare för Unity-händelser (se [Omkoppling av Unity-händelser](../unity-events-rewiring.md)). CVR:s API för insignaler är också ett bättre val i världar, eftersom `Input` inte återger knappläget på VR-handkontroller på ett användbart sätt.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Ingen av typerna har en bindning.

| Typ | Kommentar |
| --- | --- |
| `Screen` | CVR äger fönstret. |
| `PlayerPrefs` | Världar kan använda [Fillagring](../file-storage.md), medan avatarer och props saknar beständig lagring. |
| `Resources.Load`, `AssetBundle` | Innehållet kan bara läsa in resurser som ingick i uppladdningen. Referenser till resurserna anges i serialiserade fält. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

Det finns inga bindningar i namnrymden, inte heller för strukturen `Scene`, som gick att använda i tidigare spelbuilds. CVR läser själv in världarnas scener.

## Ljudmixrar och AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` och `AudioListener` saknar numera bindning. `AudioMixerGroup` förekommer bara som värde för `AudioSource.outputAudioMixerGroup`, och ett skript får bara ändra värdet om både ljudkällan och mixergruppen finns i skriptets eget innehåll. När en ljudkälla av typen `AudioSource` läggs till vid körning eller när ett klipp spelas upp via `AudioSource.PlayClipAtPoint` kopplas ljudkällan automatiskt till världens mixergrupp.

## Korutiner och yield-instruktioner [#coroutines-and-yield-instructions]

Eftersom `Coroutine`, `MonoBehaviour.StartCoroutine` och `WaitFor*`-typerna saknar bindningsklasser måste tidsstyrda åtgärder skötas i `Update` med egna tidtagare eller med en liten tillståndsmaskin som skriptet självt stegar fram.

## Begränsat stöd för UnityEngine.Rendering [#most-of-unityenginerendering]

De nio renderingstyper som har bindning är `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` och `SphericalHarmonicsL2`. Jämfört med tidigare spelbuilds saknas bindningar för bland annat `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` och typerna för strålspårning i `UnityEngine.Experimental.Rendering`. En kommandobuffert kan bara kopplas till en kamera i ett världsskript.

## API:er som bara fungerar i världar [#world-only-apis]

Bindningarna i tabellen finns bara i världslänkaren, så motsvarande anrop från avatar- och propskript går till tomma stubbar.

| Grupp | API:er |
| --- | --- |
| Skapande av objekt | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktorer för renderingstexturer och alla texturkonstruktorer utom den med åtta argument för `Texture2D`, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Ändringar av globalt tillstånd | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skugginställningar i `QualitySettings`, NavMesh-data och NavMesh-länkar |
| GPU och direkt rendering | `Graphics.Blit` och alla överlagringar av `Graphics.DrawMeshInstanced` utom den med tolv argument där den sista parametern är `LightProbeProxyVolume`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktorerna för `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Insignaler och avatarer | `Input`, `AvatarBuilder` |
| CVR:s världs-API:er | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Guiden till UnityEngine har en fullständig lista över [medlemmar som bara fungerar i världar](unity-surface.md#world-only-members).

## Deklarerade API:er utan fungerande anrop [#in-the-module-but-not-callable]

Skillnader mellan CCK:s WASM-modul och spelbuilden gör att vissa API-namn saknar fungerande anrop oavsett innehållstyp.

| API | Beteende i den aktuella spelbuilden |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` med flera) | Typen är deklarerad i modulen, men varken världslänkaren eller proplänkaren definierar någon `CVRClone_*`-import. Alla anrop går därför till stubbar, oavsett innehållstyp. `Create` returnerar ett klonobjekt med handtaget `0` utan att något klonas. |
| `UnityEngine.PhysicsMaterial` | Spelet binder Unity 6-namnet `PhysicsMaterial`, men modulen innehåller bara Unity 2022-namnet `PhysicMaterial`. Kod som använder `PhysicsMaterial` går därför inte att kompilera. Med `PhysicMaterial` leder spelets kompatibilitetsimporter anropen vidare till `PhysicsMaterial`. I världar och props går det därmed att använda `new PhysicMaterial()`, läsa och ändra materialets friktions- och studsegenskaper och tilldela materialet till en collider i det egna innehållet. Se [Namn från Unity 2022](#unity-2022-names). |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Metoderna har bindningar men kastar alltid `NotImplementedException`. Alternativen är `LocalPlayer.CharacterController.SetPosition` och `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Medlemmarna har bindningar för världar, där de alltid kastar `NotImplementedException`. Från props och avatarer går anropen till stubbar. |

## Namn från Unity 2022 [#unity-2022-names]

CCK:s WASM-modul genererades för Unity 2022 och har därför kvar de äldre namnen (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` med flera), medan spelet körs med Unity 6. Spelet kopplar ihop versionerna genom kompatibilitetsimporter som `WasmScripting.Bindings.Legacy2022.Legacy2022Links` i `Assembly-CSharp.dll` registrerar i både världslänkaren och proplänkaren. De äldre namnen fungerar därför i världar och props med de vanliga åtkomstkontrollerna. Anrop till `velocity`, `drag` och `angularDrag` går vidare till `linearVelocity`, `linearDamping` respektive `angularDamping` i Unity 6. I [Kompatibilitetsimporter](unity-surface.md#compatibility-imports) på sidan om UnityEngine-bindningarna finns alla namn och deras motsvarigheter.

Vissa anrop har särskilda begränsningar.

| Situation | Beteende |
| --- | --- |
| Skriptet använder ett namn från Unity 6, exempelvis `Rigidbody.linearVelocity`, `Rigidbody.linearDamping`, `Rigidbody.angularDamping`, `TMP_Text.textWrappingMode` eller `PhysicsMaterial` | Skriptet går inte att kompilera eftersom medlemmen saknas i modulen. Koden behöver använda namnet från Unity 2022. |
| `TMP_TextInfo.Clear` eller `ClearLineInfo` | Båda har bindningar, men spelet kör bara åtkomstkontrollen utan att rensa något. |
| `Object.GetInstanceID` på ett objekt som tillhör annat innehåll | Anropet kastar `WasmAccessDeniedException` eftersom det kräver åtkomstomfånget `Self`. För objekt som tillhör annat innehåll kan skriptet jämföra objekten direkt eller använda `GetHashCode()`. |
| Något av namnen i ett avatarskript | Anropet kastar undantag, precis som alla anrop med åtkomstkontroll. Se [Behörigheter](../permissions.md). |
| Medlemmar i `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` eller `PointEffector2D` i en prop | Anropen har bindningar, men spelet behåller komponenterna bara i världar. I props finns det därför inga sådana komponenter att anropa medlemmarna på. |

## Bindningar med begränsad åtkomst [#things-that-exist-but-are-restricted]

För de här bindningarna avgör åtkomstomfånget vilka anrop som tillåts.

`GameObject.Find` har en bindning för alla innehållstyper och kan returnera objekt från annat innehåll. Sådana objekt får åtkomstomfånget `ExternalContent`, så skriptet kan läsa från dem men kan inte ändra dem. `Object.Destroy` och `DestroyImmediate` kräver att målobjektet finns i skriptets eget innehåll.

Prefabresurser har åtkomstomfånget `None`, vilket gör att alla anrop via handtag till sådana resurser nekas, även rena läsanrop. Det enda sättet att använda resursen är att anropa `Instantiate`, som bara fungerar i världar.

## ScriptableObject [#scriptableobject]

Typen stöds inte. `ScriptableObject` förekommer bara som refererad bastyp och saknar bindningsklass, och fält som innehåller ett `ScriptableObject` förs inte över till modulen. Delade data kan i stället lagras i klasser märkta med `[WasmSerialized]` på en `WasmBehaviour` eller i vanliga fält på en skriptkomponent som används för konfiguration. Se [Serialisering](../serialization.md).

## System.IO [#systemio]

Modulen har inget filsystem. WASI-importerna hanteras av stubbar i `WasmStubs` enligt tabellen.

| Import | Beteende |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Returnerar felkoden `8` (`EBADF`). |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Returnerar `0` utan att lämna några data. |
| `environ_get`, `environ_sizes_get` | Returnerar `0` och lämnar resultatet tomt. |
| `clock_time_get` | Hämtar tiden från värdens klockor. |
| `random_get`, `mono_wasm_browser_entropy` | Fyller bufferten med slumptal från `System.Random`. |
| `sched_yield`, `poll_oneoff` | Returvärdet är `0`. |

Världar kan spara data mellan körningar med [Fillagring](../file-storage.md). Värdena från `random_get` är inte kryptografiskt säkra eftersom stubben hämtar dem från `System.Random`.

## System.Net och nätverkssocklar [#systemnet-and-sockets]

Skript saknar direkt åtkomst till TCP, UDP och HTTP. Kommunikation med andra spelare i samma instans går via [nätverks-API:et](../networking.md). Världsbehörigheterna `HttpApiAllowed` och `HttpAllowedDomains` finns, men i den här spelbuilden finns ingen HTTP-värdfunktion för dem. Se [Världsbehörigheter](../world-permissions.md).

## Processer, P/Invoke och Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Det går inte att starta underprocesser. |
| `[DllImport]` | Bara funktioner som CVR:s länkare definierar kan importeras. Övriga importer kopplas till tomma stubbar. |
| `System.Reflection.Emit` | Fungerar inte med NativeAOT-verktygskedjan. Det genererade projektet sätter dessutom `IlcDisableReflection` om reflektion inte har aktiverats på `CCKWasmProjectDescriptor`. När reflektion är aktiverad blir modulen betydligt större. |

## Trådar och asynkron kod [#threads-and-async]

WASM-trådar är avstängda i Wasmtimes konfiguration och `System.Threading.Thread` kan inte starta en riktig tråd. Även om kod med `Task` och `async` går att kompilera körs all kod på den virtuella maskinens enda tråd, inom det händelseanrop som startade körningen. Alla Unity- och CVR-bindningar kastar dessutom `InvalidOperationException` vid anrop från andra trådar än huvudtråden.

## Händelser utan stöd [#disallowed-events]

Värden utlöser aldrig `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eller `OnConnectedToServer`. Mer om händelser i WASM finns på sidan [Händelser](../events.md).

## Sammanfattning [#summary]

| Uppgift | API eller arbetssätt |
| --- | --- |
| Läsa eller skriva en fil | [Fillagring](../file-storage.md) i världar med rätt behörighet |
| Skicka data till andra spelare | API:et som beskrivs under [Nätverk](../networking.md) |
| Läsa av tangentbord eller mus | `Input` i världar och [CVR:s API för insignaler](cvr-input.md) för alla innehållstyper |
| Spawna objekt vid körning | `Instantiate` i världar. Funktionen stöds inte i avatarer eller props. |
| Läsa användarens identitet | `Player.GetUserId()` kräver världsbehörigheten `AccessUserIdentity`. |
| Läsa in en resurs vid körning | Referensen till resursen måste finnas när innehållet byggs. |
| Köra kod på en annan tråd | Stöds inte. |

## Vidare läsning [#related]

Alla bindningar finns i [bindningsöversikten](bindings-surface.mdx). Guiden till [tillgängliga delar av UnityEngine](unity-surface.md) beskriver vilka medlemmar som bara fungerar i världar och vilka åtkomstkontroller som görs. Under [Behörigheter](../permissions.md) förklaras varför ett anrop kan kasta ett undantag även när det har en bindning.
