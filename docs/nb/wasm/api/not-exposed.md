---
title: Utilgjengelige API-er
description: "API-er WASM-skript i ChilloutVR ikke kan bruke, følgene av forsøk (byggefeil, kall uten virkning eller unntak) og alternativer."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

WASM-skript kan bare bruke Unity-typene som har binding, ChilloutVRs API og vanlig C#. Nedenfor finner du de vanligste begrensningene, hvordan de kommer til uttrykk og hvilke alternativer du har.

## Kall til utilgjengelige API-er [#how-a-missing-api-behaves]

Unity kompilerer skriptet mot hele Unity-API-et, så editoren godtar også kode som bruker funksjoner spillet mangler. Hva som skjer videre, avhenger av begrensningen.

| Begrensning | Utfall |
| --- | --- |
| Typen eller medlemmet finnes ikke i buildens API (`Application`, `StartCoroutine`, `FindObjectOfType` og de andre på denne siden) | Byggingen mislykkes med CS0103, CS0117, CS0246 eller CS1061, selv om Unity kompilerte skriptet |
| Medlemmet finnes, men fungerer bare i verdener, og skriptet ligger på en prop eller avatar | Koden kompilerer, men kallet gjør ingenting. Du får 0, `false`, en nullstilt struktur, `null` (også for strenger og tabeller fra Unity-medlemmer) eller et objekt som ikke representerer et reelt objekt |
| Medlemmet finnes, men spillet støtter det ikke | Kallet kaster unntak eller gjør ingenting i alle innholdstyper, se [API-er i modulen som ikke kan brukes](#in-the-module-but-not-callable) |

[API-referansen](index.md#when-a-call-does-not-work-where-you-are) forklarer hvert utfall og feilmeldingene.

## Application, Screen, PlayerPrefs og innlasting [#application-screen-playerprefs-and-loading]

Ingen av disse har binding, og kode som bruker navnene, fører til byggefeil.

| API | Alternativ |
| --- | --- |
| `Application.platform`, `version`, `productName` | Bruk betinget kompilering med `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` eller `_AVATAR`, eller kall `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | Ikke mulig. Spillet eier prosessen |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Fillagring](../file-storage.md) i verdener. Propper og avatarer har ingen lagringsmulighet |
| `Screen`, `Cursor` | Utilgjengelig. Vinduet tilhører spillet |
| `Resources.Load`, `AssetBundle` | Referer til ressursene i skriptets felt. Innhold kan bare laste inn ressurser som fulgte med ved opplasting |
| `SceneManager`, `Scene` | Utilgjengelig. Spillet laster selv inn scenene i verdenen |

## Objektsøk [#finding-objects]

`GameObject.Find(string)` fungerer i verdener og propper og søker blant aktive objekter i alle innlastede scener. Det kan derfor returnere objekter fra annet innhold, som skriptet kan lese, men ikke endre. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` og `DontDestroyOnLoad` finnes ikke i builden. Referer til objektene du trenger, i felter, eller søk under eget rotobjekt med `Transform.Find` og `GetComponentsInChildren<T>()`.

## Inndata i propper og avatarer [#input-in-props-and-avatars]

`UnityEngine.Input` fungerer bare i verdener. I propper og avatarer kompilerer alle lesekall og returnerer `0`, `false` eller `null` for `Input.inputString`. Les spillerens inndata med [Inndata i CVR](cvr-input.md), som fungerer i alle innholdstyper, eller bruk samhandlingskomponenter med UnityEvents (se [omkobling av Unity-hendelser](../unity-events-rewiring.md)).

## Lydmiksere og AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`, `AudioMixerSnapshot` og `AudioListener` har ingen binding. `AudioMixerGroup` forekommer bare som verdi for `AudioSource.outputAudioMixerGroup`. For å sette verdien må både lydkilden og miksergruppen tilhøre eget innhold. Lyd fra en `AudioSource` som et verdensskript legger til under kjøring, og fra lydkilden som brukes av `AudioSource.PlayClipAtPoint`, sendes til verdenens utgang for lydeffekter.

## Korutiner og Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` og `WaitFor*`-typene finnes ikke i builden. Bruk et eget tidsur i `Update` for å kjøre oppgaver til bestemte tider, eller oppdater en liten tilstandsmaskin der.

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

## Begrensninger i UnityEngine.Rendering [#most-of-unityenginerendering]

Ni typer i `UnityEngine.Rendering` har binding: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` og `SphericalHarmonicsL2`. `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` og strålesporingstypene mangler binding. Du kan bare knytte en kommandobuffer til et kamera fra et verdensskript.

## API-er som bare er tilgjengelige i verdener [#world-only-apis]

Disse API-ene finnes, men fungerer bare i verdensskript. I avatarer og propper kompilerer de, men gjør ingenting.

| Gruppe | API-er |
| --- | --- |
| Objektoppretting | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktører for renderteksturer, alle teksturkonstruktører unntatt varianten av `Texture2D` med åtte argumenter, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Delt tilstand | Setterne i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, setterne for skyggeinnstillinger i `QualitySettings`, NavMesh-data og -forbindelser |
| GPU og direkte gjengivelse | `Graphics` (unntatt én overlastet variant av `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktørene for `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Innstillinger for lydkilder | Setterne for `AudioSource.priority` og `AudioSource.spatialize` (lesing fungerer i propper) |
| Inndata og avatarer | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

[Medlemmer som bare er tilgjengelige i verdener](unity-surface.md#world-only-members) har den fullstendige listen.

## API-er i modulen som ikke kan brukes [#in-the-module-but-not-callable]

Disse navnene finnes bare i ett av de to miljøene skriptet kompileres i, eller de finnes i begge, men fungerer ikke i spillet.

| API | Virkemåte i gjeldende spillbuild |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` og de øvrige medlemmene) | Finnes i builden, men mangler i Unity, slik at skript som bruker typen, ikke kompilerer i Unity. Også i builden er alle kall uten virkning, og `Create` returnerer en klone som ikke representerer et reelt objekt |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Finnes i Unity, men mangler i builden, så byggingen mislykkes. Se [CVR-kameraer](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` og de øvrige medlemmene) | Finnes i builden, men mangler i Unity. Alle medlemmene er uten virkning og returnerer `null` eller `0` |
| `CVR.CVRUtils.CrashVM()` | Finnes i builden, men mangler i Unity, så legg kallet inne i `#if CVR_SCRIPTING_ENVIRONMENT`. I spillet fungerer kallet og stopper alle skript i verdenen din eller i den aktuelle kopien av proppen eller avataren din på denne klienten, frem til innholdet lastes inn på nytt (se [Grenser](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | Klassen finnes i Unity, men mangler under det navnet i builden, så byggingen mislykkes. Fang `Exception` |
| `UnityEngine.PhysicsMaterial` | Byggingen mislykkes. Bruk navnet fra Unity 2022, `PhysicMaterial`, som fungerer i verdener og propper (se [Navn fra Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Kaster alltid unntak. Spillet logger `NotImplementedException`, men skriptet mottar et unntak med meldingen `The method or operation is not implemented.` (en tilgangsfeil i en avatar). Fang derfor `Exception`. Bruk `LocalPlayer.CharacterController.SetPosition` og `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Tilgjengelige bare i verdensskript, der de alltid kaster samme unntak om manglende implementasjon. Fang derfor `Exception`. I en prop eller avatar returnerer `GetCurrentWorld` et objekt som ikke representerer et reelt objekt, og `Name` og `ContentId` kaster `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Returnerer et spillerobjekt som ikke representerer en faktisk spiller, se [Nettverks-API-et](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Gjør ingenting i noen innholdstype og returnerer `false`. `GetSpatializerFloat` kan fortsatt lese verdien. Tilpass 3D-lyden med `spatialBlend`, `spread`, `minDistance` og `maxDistance` |
| `GameObject.AddComponent<T>()` med en av dine egne `WasmBehaviour`-klasser | Kaster unntak i verdener og propper. Det fungerer i Play Mode i Unity, så feilen viser seg bare når du tester i spillet. Legg skriptkomponenten på objektet i Unity og aktiver den med `enabled` når du trenger den |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Se [Tilgjengelige attributter](available-attributes.md) |

## Navn fra Unity 2022 [#unity-2022-names]

CCKs WASM-modul er basert på Unity 2022 og bruker derfor de eldre navnene (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` og flere), mens spillet kjører Unity 6. Spillet videresender kallene til de tilsvarende medlemmene i Unity 6, slik at `velocity`, `drag` og `angularDrag` styrer `linearVelocity`, `linearDamping` og `angularDamping`. De fungerer i verdener og propper med de vanlige kravene til eget innhold. Avsnittet [Navn fra Unity 2022](unity-surface.md#unity-2022-names) i oversikten over UnityEngine har den fullstendige listen.

| Situasjon | Utfall |
| --- | --- |
| Du bruker et Unity 6-navn som `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` eller `PhysicsMaterial` | Byggingen mislykkes. Bruk navnet fra Unity 2022 |
| `TMP_TextInfo.Clear` eller `ClearLineInfo` | Kallet kjører, men tømmer ingenting |
| `Object.GetInstanceID` på et objekt fra annet innhold | Kaster unntak fordi objektet må tilhøre eget innhold. Sammenlign objektene med `==` eller bruk `GetHashCode()` |
| Et av disse navnene i et avatarskript | Kaster unntak, som alle medlemmer med tilgangskontroll |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` eller `PointEffector2D` i en prop | Medlemmene finnes, men spillet beholder disse komponentene bare i verdener, så en prop har ingen slike komponenter å bruke i kallene |

## Bindinger med begrenset tilgang [#bound-but-restricted]

Disse bindingene fungerer innenfor visse grenser. For `Object.Destroy` og `DestroyImmediate` må objektet tilhøre eget innhold. Kall på objekter fra annet innhold kan lese dem, men ikke endre dem. For en prefab-ressurs som ikke ligger i en scene, avviser spillet alle kall, også lesing og `Instantiate`. Hvis du vil sette ut kopier i en verden, behold et deaktivert malobjekt i verdenens scene og instansier det.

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

Kode med `ScriptableObject` kompilerer, men typen har ingen medlemmer med binding, så skriptet kan ikke lese dataene i en ScriptableObject-ressurs. Legg delte innstillinger i `[Serializable]` `partial`-klasser eller på en skriptkomponent for innstillinger (se [Serialisering](../serialization.md#your-own-classes-and-structs)). `Gizmos` finnes for at kode med `OnDrawGizmos` skal kompilere, men alle kall til `Gizmos` er uten virkning i spillet.

## Tilgang til filer, nettverk og system [#files-network-and-system-access]

Skript har ikke tilgang til et filsystem. `System.IO` kompilerer, men ingenting skrives til disk. Lagre data med [fillagring](../file-storage.md) i verdener. Det finnes heller ingen nettverkstilgang utover [nettverks-API-et](../networking.md) for kommunikasjon mellom kopier av skriptet. Sokler og HTTP er utilgjengelige. Verdenstillatelsene `HttpApiAllowed` og `HttpAllowedDomains` finnes, men gjeldende spillbuild har ennå ikke noe tilhørende HTTP-API.

`DateTime.UtcNow` og `Stopwatch` leser faktiske klokker. Tilfeldige verdier som kjøremiljøet ber systemet om, for eksempel til `Guid.NewGuid()`, `RandomNumberGenerator` og standardfrøverdier, kommer fra en generator som ikke er kryptografisk sikker, så unngå å bruke dem til hemmelige verdier. Skriv utdata med `Debug.Log`, som skriver til spilloggen.

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Ingen prosesstilgang |
| `[DllImport]` | Kompilerer, men kall til metoden kaster `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Det finnes ingen maskinkode å kalle |
| `System.Reflection.Emit` | Kompilatoren CCK bruker, støtter ikke dette. Vanlig refleksjon er deaktivert med mindre du aktiverer den på `CCKWasmProjectDescriptor`, noe som gjør modulen mye større |
| `System.Threading.Thread`, `Task`, `async` | Kompilerer, men skriptet har bare én tråd, så ingenting kjører parallelt. Alle Unity- og CVR-kall må komme fra hovedtråden |

## Hendelser som aldri kjøres [#events-that-never-run]

Spillet kaller aldri `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eller `OnConnectedToServer` på en `WasmBehaviour`. Se [Hendelser](../events.md) for dem spillet kaller.

## Tilgjengelige alternativer [#summary]

| Oppgave | Løsning |
| --- | --- |
| Lese fra eller skrive til en fil | [Fillagring](../file-storage.md) (i verdener, krever spillerens tillatelse) |
| Sende data til andre spillere | [Nettverks-API-et](../networking.md) |
| Lese inndata fra tastatur, mus eller kontrollere | [Inndata i CVR](cvr-input.md) i alle innholdstyper, `Input` i verdener |
| Sette ut objekter under kjøring | `Instantiate` av et malobjekt i scenen i verdener. Propper og avatarer har ingen slik mulighet |
| Vente før noe utføres | Et tidsur i `Update` |
| Lese spillerens identitet | `Player.GetUserId()` med verdenstillatelsen `AccessUserIdentity` |
| Laste inn en ressurs under kjøring | Referer til den i et felt før du bygger |
| Kjøre oppgaver på en annen tråd | Ikke mulig |

## Se også [#related]

[Bindingsoversikten](bindings-surface.mdx) viser alt som har binding. [Oversikten over UnityEngine](unity-surface.md) beskriver hvilke medlemmer som bare er tilgjengelige i verdener, og hvilke grenser som gjelder. Siden om [tillatelser](../permissions.md) forklarer hvorfor et kall kan kaste unntak selv om det har binding.
