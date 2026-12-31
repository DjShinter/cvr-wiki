---
title: API'er uden bindinger
description: De API'er, som WASM-scripts i ChilloutVR ikke kan bruge med CCK 4.0.3-Preview.2-WASM, hvad der sker ved forsøg på at bruge dem (en buildfejl, et kald uden virkning eller en undtagelse), og hvad du kan bruge i stedet.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "90d3c14866fb"
---

Et WASM-script har kun adgang til de bundne Unity-typer, ChilloutVR's API og almindelig C#. Her gennemgås de begrænsninger, du oftest vil støde på, hvad der sker ved forsøg på at bruge et utilgængeligt API, og hvilke alternativer der findes.

## Kald til utilgængelige API'er [#how-a-missing-api-behaves]

Unity kompilerer dit script mod hele Unitys API, så editoren accepterer også kode, der bruger funktioner, spillet ikke har. Hvad der derefter sker, afhænger af typen af begrænsning.

| Begrænsning | Virkning |
| --- | --- |
| Typen eller medlemmet findes ikke i buildets API (`Application`, `StartCoroutine`, `FindObjectOfType` og de øvrige eksempler på denne side) | Buildet fejler med CS0103, CS0117, CS0246 eller CS1061, selv om Unity kompilerede scriptet |
| Medlemmet findes, men er forbeholdt verdener, og scriptet er på en prop eller avatar | Kaldet kompileres og gør ingenting. Det returnerer 0, `false`, en nulstillet struct, `null` (også for strenge og arrays fra Unity-medlemmer) eller et objekt, der ikke svarer til et reelt objekt |
| Medlemmet findes, men spillet understøtter det ikke | Kaldet kaster en undtagelse eller har ingen virkning på nogen indholdstype, se [Medlemmer i modulet uden fungerende kald](#in-the-module-but-not-callable) |

[API-referencen](index.md#when-a-call-does-not-work-where-you-are) forklarer de enkelte udfald og fejlmeddelelserne.

## Application, Screen, PlayerPrefs og indlæsning [#application-screen-playerprefs-and-loading]

Ingen af disse API'er har bindinger, og kode, der bruger deres navne, giver fejl under build.

| API | Brug i stedet |
| --- | --- |
| `Application.platform`, `version`, `productName` | Vælg kode under build med `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` eller `_AVATAR`, eller kald `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Ikke muligt. Spillet har kontrol over processen |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Fillager](../file-storage.md) i verdener. Props og avatarer har intet lager |
| `Screen`, `Cursor` | Ikke tilgængelige. Vinduet tilhører spillet |
| `Resources.Load`, `AssetBundle` | Referér til assets i scriptets felter. Indhold kan ikke indlæse assets, der ikke fulgte med ved upload |
| `SceneManager`, `Scene` | Ikke tilgængelige. Spillet indlæser selv scenerne for verdener |

## Søgning efter objekter [#finding-objects]

`GameObject.Find(string)` virker i verdener og på props og søger blandt de aktive objekter i alle indlæste scener. Metoden kan derfor returnere objekter fra andet indhold, som scriptet kan læse, men ikke ændre. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` og `DontDestroyOnLoad` findes ikke i buildet. Referér til de objekter, scriptet skal bruge, i felter, eller søg under dit eget rodobjekt med `Transform.Find` og `GetComponentsInChildren<T>()`.

## Input på props og avatarer [#input-in-props-and-avatars]

`UnityEngine.Input` er forbeholdt verdener. På props og avatarer kompileres alle læsekald og returnerer `0`, `false` eller `null` for `Input.inputString`. Aflæs spillerens input med [CVR-input](cvr-input.md), som virker på alle indholdstyper, eller brug interaktionskomponenter med UnityEvents (se [Omlægning af Unity-hændelser](../unity-events-rewiring.md)).

## Lydmixere og AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` og `AudioListener` har ingen bindinger. `AudioMixerGroup` optræder kun som værdien af `AudioSource.outputAudioMixerGroup`. Scriptet kan kun sætte værdien, hvis både lydkilden og mixergruppen hører til dit eget indhold. Spillet fører lyden til verdenens lydeffektudgang, når et verdensscript tilføjer en `AudioSource` under kørsel, og når en lydkilde bruges af `AudioSource.PlayClipAtPoint`.

## Korutiner og Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` og `WaitFor*`-typerne findes ikke i buildet. Styr tidsbestemte handlinger fra `Update` med en timer, eller opdatér en lille tilstandsmaskine dér.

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

## Begrænsninger i UnityEngine.Rendering [#most-of-unityenginerendering]

Ni typer i `UnityEngine.Rendering` har bindinger, nemlig `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` og `SphericalHarmonicsL2`. `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` og raytracing-typerne har ingen bindinger. Kun verdensscripts kan knytte en kommandobuffer til et kamera.

## API'er forbeholdt verdener [#world-only-apis]

Disse API'er findes, men de virker kun i verdensscripts. På avatarer og props kompileres kaldene uden at have nogen virkning.

| Gruppe | API'er |
| --- | --- |
| Oprettelse af objekter | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktører til renderteksturer, alle teksturkonstruktører bortset fra `Texture2D`-konstruktøren med otte argumenter, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Fælles tilstand | Skrivemetoderne i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skrivemetoderne til skyggeindstillinger i `QualitySettings`, NavMesh-data og -forbindelser |
| GPU og direkte rendering | `Graphics` (bortset fra én overbelastning af `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktørerne til `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Indstillinger for lydkilder | Skrivemetoderne til `AudioSource.priority` og `AudioSource.spatialize` (læsning virker på props) |
| Input og avatarer | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Se den fulde liste over [medlemmer forbeholdt verdener](unity-surface.md#world-only-members).

## Medlemmer i modulet uden fungerende kald [#in-the-module-but-not-callable]

Disse navne findes kun ét af de to steder, hvor scriptet kompileres, eller findes begge steder uden at virke i spillet.

| API | Virkning i det aktuelle klientbuild |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` og de øvrige medlemmer) | Findes i buildet, men ikke i Unity, så Unity kan ikke kompilere et script, der bruger typen. Heller ikke i buildet har typen nogen funktion. Alle kald gør ingenting, og `Create` returnerer et klonobjekt, der ikke svarer til en reel klon |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Findes i Unity, men ikke i buildet, så buildet fejler. Se [CVR-kameraer](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` og de øvrige medlemmer) | Findes i buildet, men ikke i Unity. Alle medlemmer er uden virkning og returnerer `null` eller `0` |
| `CVR.CVRUtils.CrashVM()` | Findes i buildet, men ikke i Unity, så placér kaldet inden for `#if CVR_SCRIPTING_ENVIRONMENT`. I spillet virker kaldet og stopper alle scripts i din verden eller i den pågældende kopi af din prop eller avatar på den lokale klient, indtil indholdet indlæses igen (se [Grænser](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | Klassen findes i Unity, men ikke under det navn i buildet, så buildet fejler. Fang `Exception` |
| `UnityEngine.PhysicsMaterial` | Buildet fejler. Skriv navnet fra Unity 2022, `PhysicMaterial`, som virker i verdener og på props (se [Navne fra Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Kaster altid en undtagelse. Spillet skriver `NotImplementedException` til loggen, men scriptet modtager en undtagelse med meddelelsen `The method or operation is not implemented.` (en adgangsfejl på en avatar), så fang `Exception`. Brug `LocalPlayer.CharacterController.SetPosition` og `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Forbeholdt verdensscripts, hvor de altid kaster den samme undtagelse om manglende implementering, så fang `Exception`. På en prop eller avatar returnerer `GetCurrentWorld` et objekt, der ikke svarer til et reelt objekt, og `Name` og `ContentId` kaster `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Returnerer et spillerobjekt, der ikke svarer til en reel spiller, se [Netværk](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Har ingen virkning på nogen indholdstype og returnerer `false`. `GetSpatializerFloat` kan stadig læse værdierne. Tilpas 3D-lyden med `spatialBlend`, `spread`, `minDistance` og `maxDistance` |
| `GameObject.AddComponent<T>()` med en af dine egne `WasmBehaviour`-klasser | Kaster en undtagelse i verdener og på props. Kaldet virker i Unitys Play Mode, så fejlen viser sig først ved en test i spillet. Placér scriptkomponenten på objektet i Unity, og aktivér den med `enabled`, når den skal bruges |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Se [Tilgængelige attributter](available-attributes.md) |

## Navne fra Unity 2022 [#unity-2022-names]

CCK's WASM-modul er lavet ud fra Unity 2022 og bruger derfor de ældre navne (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` og andre), mens spillet kører på Unity 6. Spillet videresender kald med disse navne til medlemmerne i Unity 6, så `velocity`, `drag` og `angularDrag` styrer henholdsvis `linearVelocity`, `linearDamping` og `angularDamping`. De virker i verdener og på props med de sædvanlige regler for eget indhold. Den fulde liste findes under [Navne fra Unity 2022](unity-surface.md#unity-2022-names) på siden om UnityEngine-grænsefladen.

| Situation | Virkning |
| --- | --- |
| Scriptet bruger et navn fra Unity 6 som `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` eller `PhysicsMaterial` | Buildet fejler. Brug navnet fra Unity 2022 |
| `TMP_TextInfo.Clear` eller `ClearLineInfo` | Kaldet udføres, men rydder ingen data |
| `Object.GetInstanceID` på et objekt fra andet indhold | Kaster en undtagelse, fordi metoden kræver eget indhold. Sammenlign objekterne med `==`, eller brug `GetHashCode()` |
| Et af disse navne i et avatarscript | Kaster en undtagelse ligesom alle medlemmer med adgangskontrol |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` eller `PointEffector2D` på en prop | Medlemmerne findes, men spillet beholder kun disse komponenter i verdener, så en prop har ingen af dem at foretage kaldene på |

## Bindinger med begrænset adgang [#bound-but-restricted]

Disse API'er virker med visse begrænsninger. `Object.Destroy` og `DestroyImmediate` kræver, at objektet hører til dit eget indhold. Kald på objekter fra andet indhold kan kun læse deres værdier. Alle kald på et prefabasset, der ikke befinder sig i en scene, bliver afvist, også læsekald og `Instantiate`. Hvis du vil spawne kopier i en verden, skal du beholde et deaktiveret skabelonobjekt i verdenens scene og instansiere det.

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

## ScriptableObject og Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` kan bruges i kode, der kompileres, men typen har ingen bundne medlemmer, så scriptet kan ikke læse data i et ScriptableObject-asset. Opbevar i stedet fælles indstillinger i `[Serializable]` `partial`-klasser eller på en scriptkomponent til konfiguration (se [Serialisering](../serialization.md#your-own-classes-and-structs)). `Gizmos` findes, så kode med `OnDrawGizmos` kan kompileres, men alle `Gizmos`-kald er uden virkning i spillet.

## Fil-, netværks- og systemadgang [#files-network-and-system-access]

Der er intet filsystem. `System.IO` kan kompileres, men ingen data når frem til disken. Gem data med [fillageret](../file-storage.md) i verdener. Der er heller ingen netværksadgang ud over [netværks-API'et](../networking.md), som kopier af dit script kan bruge til at kommunikere. Der er hverken sockets eller HTTP. Verdenstilladelserne `HttpApiAllowed` og `HttpAllowedDomains` findes, men det aktuelle klientbuild har intet tilhørende HTTP-API.

`DateTime.UtcNow` og `Stopwatch` aflæser reelle ure. Når kørselsmiljøet beder systemet om tilfældige værdier, f.eks. til `Guid.NewGuid()`, `RandomNumberGenerator` og standardseedværdier, kommer de fra en generator, der ikke er kryptografisk sikker. Brug dem derfor ikke til hemmelige oplysninger. Skriv output med `Debug.Log`, som skriver til spillets log.

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Scripts kan ikke starte processer |
| `[DllImport]` | Kompileres, men kald af metoden kaster `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Der er ingen maskinkode at kalde |
| `System.Reflection.Emit` | Understøttes ikke af CCK's kompilator. Almindelig refleksion er slået fra, medmindre du slår den til i `CCKWasmProjectDescriptor`, hvilket gør modulet betydeligt større |
| `System.Threading.Thread`, `Task`, `async` | Kompileres, men scriptet har kun én tråd, så intet kører parallelt. Alle Unity- og CVR-kald skal komme fra hovedtråden |

## Hændelser, spillet aldrig udløser [#events-that-never-run]

Spillet kalder aldrig `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eller `OnConnectedToServer` på en `WasmBehaviour`. Se [Hændelser](../events.md) for de metoder, spillet kalder.

## Oversigt [#summary]

| Opgave | Fremgangsmåde |
| --- | --- |
| Læse eller skrive en fil | [Fillager](../file-storage.md) i verdener (kræver spillerens tilladelse) |
| Sende data til andre spillere | [Netværk](../networking.md) |
| Aflæse input fra tastatur, mus eller controllere | [CVR-input](cvr-input.md) på alle indholdstyper, `Input` i verdener |
| Spawne objekter under kørsel | `Instantiate` af et skabelonobjekt i scenen i verdener. Props og avatarer kan ikke spawne objekter |
| Vente, før scriptet udfører en handling | En timer i `Update` |
| Aflæse spillerens identitet | `Player.GetUserId()` med verdenstilladelsen `AccessUserIdentity` |
| Indlæse et asset under kørsel | Referér til assetet i et felt før build |
| Køre kode på en anden tråd | Ikke muligt |

## Relaterede sider [#related]

[Bindingskataloget](bindings-surface.mdx) viser alle bindinger. [UnityEngine-grænsefladen](unity-surface.md) gennemgår medlemmer forbeholdt verdener og grænserne, og [Tilladelser](../permissions.md) forklarer, hvorfor et bundet kald stadig kan kaste en undtagelse.
