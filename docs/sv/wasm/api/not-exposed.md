---
title: API:er som saknas
description: "API:er som WASM-skript i ChilloutVR inte kan använda, följderna (byggfel, anrop utan effekt eller undantag) och alternativ."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

Ett WASM-skript kan enbart använda Unity-typer med bindning, ChilloutVR:s API och vanlig C#. Här beskrivs de vanligaste begränsningarna, följderna av dem och vilka alternativ som finns.

## Beteende när ett API saknas [#how-a-missing-api-behaves]

Unity kompilerar skriptet mot hela Unitys API, så redigeraren godtar även sådant som saknas i spelet. Vad som händer därefter beror på begränsningens art.

| Begränsning | Beteende |
| --- | --- |
| Typen eller medlemmen saknas i buildens API (`Application`, `StartCoroutine`, `FindObjectOfType` och övriga exempel på sidan) | Byggprocessen misslyckas med CS0103, CS0117, CS0246 eller CS1061 trots att Unity kompilerade skriptet |
| Medlemmen finns men fungerar bara i världar, och skriptet finns på en prop eller avatar | Anropet kompileras och får ingen effekt. Returvärdet är 0, `false`, en nollställd struktur, `null` (även för strängar och arrayer från Unity-medlemmar) eller ett objekt som inte motsvarar något verkligt objekt |
| Medlemmen finns men stöds inte av spelet | Anropet kastar ett undantag eller får ingen effekt i någon innehållstyp, se [Deklarerade API:er utan fungerande anrop](#in-the-module-but-not-callable) |

[API-referensen](index.md#when-a-call-does-not-work-where-you-are) förklarar varje utfall och felmeddelandena.

## Application, Screen, PlayerPrefs och inläsning [#application-screen-playerprefs-and-loading]

Ingen av dessa har bindning, och kod som använder dem går inte att bygga.

| API | Alternativ |
| --- | --- |
| `Application.platform`, `version`, `productName` | Välj kod vid kompilering med `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` eller `_AVATAR`, eller anropa `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Stöds inte. Spelet äger processen |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Fillagring](../file-storage.md) i världar. Props och avatarer saknar lagring |
| `Screen`, `Cursor` | Inte tillgängliga. Fönstret tillhör spelet |
| `Resources.Load`, `AssetBundle` | Referera till resurser i skriptets fält. Innehållet kan bara läsa in resurser som ingick i uppladdningen |
| `SceneManager`, `Scene` | Inte tillgängliga. Spelet läser självt in världarnas scener |

## Sökning efter objekt [#finding-objects]

`GameObject.Find(string)` fungerar i världar och props och söker bland aktiva objekt i alla inlästa scener. Metoden kan därför returnera objekt från annat innehåll, som skriptet får läsa från men inte ändra. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` och `DontDestroyOnLoad` saknas i builden. Referera till de objekt som behövs i fält, eller sök under det egna rotobjektet med `Transform.Find` och `GetComponentsInChildren<T>()`.

## Insignaler i props och avatarer [#input-in-props-and-avatars]

`UnityEngine.Input` fungerar bara i världar. I props och avatarer går alla läsanrop att kompilera, men de returnerar `0`, `false` eller `null` för `Input.inputString`. Spelarens kontroller kan läsas av med [CVR:s insignaler](cvr-input.md), som fungerar i alla innehållstyper, eller hanteras via interaktionskomponenter med Unity-händelser (se [Omkoppling av Unity-händelser](../unity-events-rewiring.md)).

## Ljudmixrar och AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` och `AudioListener` saknar bindning. `AudioMixerGroup` förekommer bara som värde för `AudioSource.outputAudioMixerGroup`. För att ändra värdet måste såväl ljudkällan som mixergruppen tillhöra skriptets eget innehåll. En `AudioSource` som ett världsskript lägger till under körning och den ljudkälla som används av `AudioSource.PlayClipAtPoint` kopplas till världens utgång för ljudeffekter.

## Korutiner och Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` och `WaitFor*`-typerna saknas i builden. Tidsstyrda åtgärder kan utföras i `Update` med en egen tidtagare eller en liten tillståndsmaskin som stegas fram där.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Begränsat stöd för UnityEngine.Rendering [#most-of-unityenginerendering]

Nio typer i `UnityEngine.Rendering` har bindning: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` och `SphericalHarmonicsL2`. `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` och typerna för strålspårning saknar bindning. En kommandobuffert kan bara kopplas till en kamera i världsskript.

## API:er som bara fungerar i världar [#world-only-apis]

Dessa API:er är tillgängliga för världsskript. I avatarer och props kompileras anropen men får ingen effekt.

| Grupp | API:er |
| --- | --- |
| Skapande av objekt | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktorer för renderingstexturer, alla texturkonstruktorer utom den med åtta argument för `Texture2D`, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Delat tillstånd | Skrivmetoder för `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skrivmetoder för skugginställningar i `QualitySettings`, NavMesh-data och NavMesh-länkar |
| GPU och direkt rendering | `Graphics` (utom en överlagring av `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktorerna för `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Inställningar för ljudkällor | Skrivmetoderna för `AudioSource.priority` och `AudioSource.spatialize` (värdena kan läsas i props) |
| Insignaler och avatarer | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

En fullständig lista finns under [Medlemmar som bara fungerar i världar](unity-surface.md#world-only-members).

## Deklarerade API:er utan fungerande anrop [#in-the-module-but-not-callable]

Följande namn finns bara i en av de två miljöer där skriptet kompileras, eller finns i båda men fungerar inte i spelet.

| API | Beteende i den aktuella spelbuilden |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` med flera) | Finns i builden men saknas i Unity, så skript som använder typen kan inte kompileras i Unity. Inte heller i builden har anropen någon effekt, och `Create` returnerar en klonreferens utan någon verklig klon |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Finns i Unity men saknas i builden, så byggprocessen misslyckas. Se [CVR-kameror](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` med flera) | Finns i builden men saknas i Unity. Ingen medlem har någon effekt, och returvärdet är `null` eller `0` |
| `CVR.CVRUtils.CrashVM()` | Finns i builden men saknas i Unity, så anropet måste ligga inuti `#if CVR_SCRIPTING_ENVIRONMENT`. Anropet fungerar i spelet och stoppar alla skript i den egna världen eller den aktuella kopian av den egna propen eller avataren på klienten tills innehållet läses in igen (se [Begränsningar](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | Klassen finns i Unity men saknas under det namnet i builden, så byggprocessen misslyckas. Fånga `Exception` |
| `UnityEngine.PhysicsMaterial` | Byggprocessen misslyckas. Namnet `PhysicMaterial` från Unity 2022 fungerar i världar och props (se [Namn från Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Kastar alltid undantag. Spelet loggar `NotImplementedException`, men skriptet får ett undantag med meddelandet `The method or operation is not implemented.` (ett åtkomstfel i avatarer), så fånga `Exception`. Använd `LocalPlayer.CharacterController.SetPosition` och `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Bara tillgängliga för världsskript, där de alltid kastar samma undantag om att metoden inte är implementerad, så fånga `Exception`. I props och avatarer returnerar `GetCurrentWorld` en referens utan verkligt objekt, medan `Name` och `ContentId` kastar `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Returnerar ett spelarobjekt som inte motsvarar någon verklig spelare, se [Nätverk](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Får ingen effekt i någon innehållstyp och returnerar `false`. Värdet kan fortfarande läsas med `GetSpatializerFloat`. 3D-ljud kan anpassas med `spatialBlend`, `spread`, `minDistance` och `maxDistance` |
| `GameObject.AddComponent<T>()` med en egen `WasmBehaviour`-klass | Kastar undantag i världar och props. Anropet fungerar i Unitys Play Mode, så felet märks först vid ett test i spelet. Lägg skriptkomponenten på objektet i Unity och aktivera den vid behov med `enabled` |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Se [Tillgängliga attribut](available-attributes.md) |

## Namn från Unity 2022 [#unity-2022-names]

CCK:s WASM-modul bygger på Unity 2022 och erbjuder därför de äldre namnen (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` med flera), medan spelet körs med Unity 6. Spelet vidarebefordrar anropen till motsvarande medlemmar i Unity 6, så `velocity`, `drag` och `angularDrag` styr `linearVelocity`, `linearDamping` respektive `angularDamping`. Namnen fungerar i världar och props enligt de vanliga reglerna för åtkomst till eget innehåll. En fullständig lista finns under [Namn från Unity 2022](unity-surface.md#unity-2022-names) på sidan om tillgängliga delar av UnityEngine.

| Situation | Beteende |
| --- | --- |
| Skriptet använder ett namn från Unity 6, exempelvis `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` eller `PhysicsMaterial` | Byggprocessen misslyckas. Använd namnet från Unity 2022 |
| `TMP_TextInfo.Clear` eller `ClearLineInfo` | Anropet körs utan att något rensas |
| `Object.GetInstanceID` på ett objekt från annat innehåll | Kastar undantag eftersom objektet måste tillhöra det egna innehållet. Objekten kan jämföras med `==` eller `GetHashCode()` kan användas |
| Något av dessa namn i ett avatarskript | Kastar undantag, precis som varje medlem med åtkomstkontroll |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` eller `PointEffector2D` i en prop | Medlemmarna finns, men spelet behåller bara dessa komponenter i världar. En prop saknar därför komponenterna som anropen gäller |

## Bindningar med begränsad åtkomst [#bound-but-restricted]

Dessa anrop fungerar inom vissa gränser. `Object.Destroy` och `DestroyImmediate` kräver att objektet tillhör skriptets eget innehåll. Anrop på objekt från annat innehåll får läsa från objekten men inte ändra dem. Alla anrop på en prefabresurs utanför en scen nekas, inklusive läsanrop och `Instantiate`. För att spawna kopior i en värld kan skriptet instansiera ett inaktivt mallobjekt i världens scen.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject och Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` går att kompilera men har inga medlemmar med bindning. Ett skript kan därför inte läsa data från en ScriptableObject-resurs. Delade inställningar kan i stället lagras i `[Serializable]` `partial`-klasser eller i en skriptkomponent för inställningar (se [Serialisering](../serialization.md#your-own-classes-and-structs)). `Gizmos` finns för att kod i `OnDrawGizmos` ska gå att bygga, men inget anrop till `Gizmos` har någon effekt i spelet.

## Filer, nätverk och systemåtkomst [#files-network-and-system-access]

Det finns inget filsystem. `System.IO` kompileras, men inga data når disken. I världar kan data sparas med [Fillagring](../file-storage.md). Nätverksåtkomst saknas också, bortsett från [Nätverk](../networking.md) för kommunikation mellan kopior av skriptet. Varken nätverkssocklar eller HTTP finns tillgängliga. Världsbehörigheterna `HttpApiAllowed` och `HttpAllowedDomains` finns, men den aktuella spelbuilden saknar motsvarande HTTP-API.

`DateTime.UtcNow` och `Stopwatch` läser av riktiga klockor. Slumpvärden som körmiljön begär från systemet, exempelvis via `Guid.NewGuid()`, `RandomNumberGenerator` och slumpfrön som används som standard, kommer från en generator som saknar kryptografisk säkerhet. Värdena lämpar sig därför inte för hemligheter. Utdata skrivs med `Debug.Log` till spelloggen.

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Inga processer |
| `[DllImport]` | Går att kompilera, men metodanrop kastar `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Det finns ingen nativ kod att anropa |
| `System.Reflection.Emit` | Stöds inte av kompilatorn som CCK använder. Vanlig reflektion är avstängd om funktionen inte har aktiverats på `CCKWasmProjectDescriptor`, vilket gör modulen betydligt större |
| `System.Threading.Thread`, `Task`, `async` | Går att kompilera, men skriptet har en enda tråd så inget körs parallellt. Alla anrop till Unity och CVR måste göras från huvudtråden |

## Händelser utan stöd [#events-that-never-run]

Spelet anropar aldrig `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eller `OnConnectedToServer` på en `WasmBehaviour`. De händelser som stöds beskrivs under [Händelser](../events.md).

## Sammanfattning [#summary]

| Uppgift | API eller arbetssätt |
| --- | --- |
| Läsa eller skriva en fil | [Fillagring](../file-storage.md) (värld, kräver spelarens tillstånd) |
| Skicka data till andra spelare | [Nätverk](../networking.md) |
| Läsa av tangentbord, mus eller handkontroller | [CVR:s insignaler](cvr-input.md) i alla innehållstyper, `Input` i världar |
| Spawna objekt under körning | `Instantiate` med ett mallobjekt i världens scen. Stöds inte i props och avatarer |
| Vänta innan en åtgärd utförs | En tidtagare i `Update` |
| Läsa spelarens identitet | `Player.GetUserId()` med världsbehörigheten `AccessUserIdentity` |
| Läsa in en resurs under körning | Referera till resursen i ett fält innan innehållet byggs |
| Köra kod på en annan tråd | Stöds inte |

## Vidare läsning [#related]

[Bindningsöversikten](bindings-surface.mdx) visar alla bindningar. [Tillgängliga delar av UnityEngine](unity-surface.md) beskriver medlemmar som bara fungerar i världar och vilka gränser som gäller. [Behörigheter](../permissions.md) förklarar varför även ett anrop med bindning kan kasta ett undantag.
