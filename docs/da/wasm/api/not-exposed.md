---
title: API'er uden bindinger
description: Hvilke API'er et CVR WASM-script ikke kan bruge med CCK 4.0.3-Preview.2-WASM, hvad der sker, hvis du alligevel kalder dem, og hvad du kan bruge i stedet.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Et WASM-script har kun adgang til Unity-typer med en bindingsklasse, værtsfunktionerne i `CVR` og en håndfuld WASI-stubs. Forsøger du at kalde noget andet, får du enten en kompileringsfejl mod gæstens kørselsmiljø eller et kald til en tom stub, hvis returværdier er nulstillet. Her kan du se, hvilke begrænsninger du typisk støder på, og hvad du kan bruge i stedet.

## Når en API mangler

API-grænsefladen fungerer som en tilladelsesliste. Et kald virker kun, hvis importen er defineret i den linker, dit indhold bruger. Definitionerne ligger i de genererede Unity-bindingsklasser under `WasmScripting.Bindings.*` (se [Bindingskatalog](bindings-surface.mdx)), i værtsfunktionerne i `CVR` (se [CVR-værtsfunktioner](cvr-bindings.md)) og i stubbene til WASI og kørselsmiljøet i `WasmStubs`.

Hvis linkeren mangler en import, modulet skal bruge, indsætter spillet en tom stub, før det opretter modulinstansen (`WasmVM.FillNonLinkedWithEmptyStubs`). Stubben nulstiller resultatet, så kaldet returnerer `0`, `false`, en nulstillet struct eller en tom streng uden at kaste en undtagelse. En objektreturværdi får referencen `0`, som modulet pakker ind som et objekt. Kun `-1` betyder null, så en null-kontrol fanger det ikke. Det samme sker, hvis et avatar- eller prop-script kalder en funktion, der kun virker i verdener, for linkeren til props definerer den ikke. Se [De to linkere på siden om UnityEngine-grænsefladen](unity-surface.md#two-linkers).

## UnityEngine.Application

Typen har ingen bindinger.

| Medlem | Brug i stedet |
| --- | --- |
| `Application.platform`, `version`, `productName` | Utilgængelige. Vælg kode under kompilering med symbolerne `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` og `_WORLD`. |
| `Application.Quit`, `OpenURL` | Utilgængelige. CVR styrer processen. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Utilgængelige. Brug [Fillager](../file-storage.md). |

## UnityEngine.Input (avatarer og props)

`Input` er kun bundet i verdener. Verdensscripts kan kalde `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` og de øvrige relaterede medlemmer. Når CVR blokerer input, f.eks. mens en menu har fokus, returnerer de alle `0`, `false` eller en tom streng.

Avatar- og prop-scripts har ingen binding til `Input`. Brug CVR's input-API (se [CVR-input](cvr-input.md)) eller interaktionskomponenter med faste UnityEvent-lyttere (se [Omlægning af UnityEvents](../unity-events-rewiring.md)). CVR's input-API er også det bedste valg i verdener, hvis du vil aflæse knapperne på VR-controllere. `Input` giver dig ikke brugbare værdier for dem.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Ingen af typerne er bundet.

| Type | Bemærkninger |
| --- | --- |
| `Screen` | Vinduet tilhører CVR. |
| `PlayerPrefs` | Brug [Fillager](../file-storage.md) i verdener. Avatarer og props har ingen vedvarende lagring. |
| `Resources.Load`, `AssetBundle` | Indhold kan kun indlæse assets, der fulgte med det ved upload. Referér til dine assets gennem serialiserede felter. |

## UnityEngine.SceneManagement

Der er ingen bindinger, heller ikke til `Scene`-structen, som tidligere builds gav adgang til. CVR indlæser selv verdensscener.

## Lydmixere og AudioListener

`AudioMixer`, `AudioMixerSnapshot` og `AudioListener` er ikke længere bundet. `AudioMixerGroup` optræder kun som værdien af `AudioSource.outputAudioMixerGroup`. Du kan kun ændre værdien, hvis både lydkilden og gruppen hører til dit eget indhold. En `AudioSource`, som du tilføjer under kørsel eller afspiller via `AudioSource.PlayClipAtPoint`, sendes automatisk til verdens mixergruppe.

## Coroutines og yield-instruktioner

`Coroutine`, `MonoBehaviour.StartCoroutine` og `WaitFor*`-typerne har ingen bindingsklasser. Brug dine egne timere i `Update`, eller opdatér selv en lille tilstandsmaskine, hvis noget skal ske på bestemte tidspunkter.

## Det meste af UnityEngine.Rendering

Der er kun 9 bundne typer til rendering, nemlig `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` og `SphericalHarmonicsL2`. Sammenlignet med tidligere builds er `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters`, raytracing-typerne fra `UnityEngine.Experimental.Rendering` og flere andre typer væk. Du kan kun tilknytte en kommandobuffer til et kamera i verdener.

## API'er kun til verdener

Disse API'er findes kun i linkeren til verdener. På en avatar eller prop ender kald til dem i tomme stubs.

| Gruppe | API'er |
| --- | --- |
| Oprettelse af objekter | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktører til teksturer og renderteksturer, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Ændring af global tilstand | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skyggeindstillinger i `QualitySettings`, NavMesh-data og -forbindelser |
| GPU og direkte rendering | `Graphics.Blit` og alle overbelastninger af `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktørerne til `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Input og avatarer | `Input`, `AvatarBuilder` |
| CVR-API'er til verdener | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Du finder hele listen under [Medlemmer kun til verdener](unity-surface.md#world-only-members) på siden om UnityEngine-grænsefladen.

## Findes i modulet, men kan ikke kaldes

Kode med enkelte navne kan kompileres, selv om kaldene ikke virker nogen steder. Det skyldes, at CCK's WASM-modul og spilbuildet bruger forskellige bindinger.

| API | Hvad der sker i det aktuelle spilbuild |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` og de øvrige medlemmer) | Modulet deklarerer typen, men ingen af linkerne definerer importer på formen `CVRClone_*`. Alle kald ender i en stub i verdener, på props og på avatarer. `Create` returnerer en klon med referencen `0` uden at klone noget. |
| `UnityEngine.PhysicsMaterial` og `PhysicMaterial` | Spillet binder `PhysicsMaterial`, men modulet bruger kun Unity 2022-navnet `PhysicMaterial`. Kode med `PhysicsMaterial` kan derfor ikke kompileres. Det aktuelle spilbuild binder ikke længere `PhysicMaterial`, så alle kald til `PhysicMaterial` ender i en stub. Scripts kan hverken oprette eller ændre fysikmaterialer. Indstil dem på collideren i Unity-editoren. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Bundet. Begge kaster altid `NotImplementedException`. Brug `LocalPlayer.CharacterController.SetPosition` og `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Bundet i verdener, hvor de altid kaster `NotImplementedException`. På props og avatarer er de stubs. |

## Navne fra Unity 2022, som spillet ikke længere binder

CCK's WASM-modul blev genereret ud fra spillets gamle bindinger til Unity 2022 og indeholder stadig navnene derfra. I det aktuelle spilbuild er den samling bindinger fjernet, så 125 af de tilhørende værtsfunktioner mangler i begge linkere. Et script, der bruger en af funktionerne, kan stadig kompileres og indlæses. I verdener, på props og på avatarer ender kaldet i en tom stub uden virkning, som returnerer `0`, `false`, en nulvektor eller et objekt med referencen `0` uden at give en fejl. Navnene fra Unity 6, der erstattede flere af dem (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`), er heller ikke bundet. I [Typereferencen](/wasm/api/types/) står der ved hvert medlem, at kaldet er uden virkning, og [validatoren](../validator.mdx) markerer det.

| Fjernet | Brug i stedet |
| --- | --- |
| `Rigidbody.velocity` | Aflæs hastigheden med `rb.GetPointVelocity(rb.worldCenterOfMass)`. Ændr den med `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` virker stadig. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Indstil dæmpning og masse i Inspector, eller brug `mass`, som stadig er bundet. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Brug `AddForce` og `bodyType`. Indstil dæmpningen i Inspector. |
| `ArticulationBody.velocity` | Der er ingen bundet erstatning. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Sammenlign objekterne direkte, brug `GetHashCode()`, eller læs `RaycastHit.collider`. |
| `PhysicMaterial` (alle medlemmer) | Vælg materialet på collideren i Unity-editoren. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Der er ingen bundet erstatning. |
| `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` samt visse overbelastninger af `RaycastNonAlloc` og `GetRayIntersectionNonAlloc` | Brug varianter, der allokerer hukommelse, f.eks. `Physics2D.Raycast` og `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` og `PointEffector2D` `drag` og `angularDrag` | Der er ingen bundet erstatning. |
| `Light.shape`, `Light.cookieSize` | Indstil dem i Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Der er ingen bundet erstatning. |
| `OffMeshLink` (alle medlemmer), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | `NavMeshLink` fra `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Indstil ombrydning og knibning i Inspector. `SetText(string)` og `text` virker stadig. |
| `TMP_Asset` `hashCode`, `instanceID`, `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` `spriteAsset` og `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | Der er ingen bundet erstatning. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` med en `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Brug de øvrige overbelastninger af samme medlem. |

## Bindinger med begrænset adgang

Disse funktioner er bundet, men målobjektets adgangsområde afgør, hvordan du kan bruge dem.

`GameObject.Find` er bundet for alle indholdstyper og kan finde objekter i andet indhold. De får adgangsområdet `ExternalContent`, så du kan læse deres værdier, men ikke ændre dem. Med `Object.Destroy` og `DestroyImmediate` skal målet være i dit eget indhold.

Prefab-assets har adgangsområdet `None`. Alle kald på en reference til et prefab-asset afvises, også læsekald. Du kan kun bruge prefabben med `Instantiate`, som kun virker i verdener.

## ScriptableObject

Typen understøttes ikke. `ScriptableObject` optræder kun som basistype i referencer og har ingen bindingsklasse. Felter, der indeholder et `ScriptableObject`, kommer ikke med i modulet. Læg fælles data i `[WasmSerialized]`-klasser på en `WasmBehaviour` eller i almindelige felter på en scriptkomponent, du bruger til konfiguration. Se [Serialisering](../serialization.md).

## System.IO

Der er intet filsystem. WASI-importerne er stubs i `WasmStubs` og opfører sig som vist i tabellen.

| Import | Funktion |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Returnerer `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Returnerer `0` uden data |
| `environ_get`, `environ_sizes_get` | Returnerer `0` med tomt output |
| `clock_time_get` | Læser de faktiske ure |
| `random_get`, `mono_wasm_browser_entropy` | Fylder bufferen med værdier fra `System.Random` |
| `sched_yield`, `poll_oneoff` | Returnerer `0` |

Brug [Fillager](../file-storage.md) til vedvarende lagring af data i verdener. `random_get` henter værdier fra `System.Random`, så de tilfældige værdier er ikke kryptografisk sikre.

## System.Net og sockets

Du har ingen direkte adgang til TCP, UDP eller HTTP. Brug [Netværk](../networking.md) til at sende data til andre spillere i instansen. Verdenstilladelserne `HttpApiAllowed` og `HttpAllowedDomains` findes, men dette build har ingen HTTP-værtsfunktion til dem. Se [Verdenstilladelser](../world-permissions.md).

## Processer, P/Invoke og Reflection.Emit

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Du kan ikke starte underprocesser. |
| `[DllImport]` | Modulet kan kun importere funktioner, som CVR-linkeren definerer. Alt andet ender i en tom stub. |
| `System.Reflection.Emit` | Inkompatibelt med NativeAOT-værktøjskæden. Det genererede projekt sætter også `IlcDisableReflection`, medmindre du aktiverer refleksion på `CCKWasmProjectDescriptor`. Det gør modulet betydeligt større. |

## Tråde og async

WASM-tråde er slået fra i Wasmtime-konfigurationen, og `System.Threading.Thread` kan ikke starte en egentlig tråd. `Task` og `async` kan kompileres, men al koden kører på VM'ens eneste tråd under det hændelseskald, der startede den. Alle Unity- og CVR-bindinger kaster desuden `InvalidOperationException`, hvis du kalder dem fra en anden tråd end hovedtråden.

## Hændelser, som værten ikke kalder

Værten kalder aldrig `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eller `OnConnectedToServer`. Se [Hændelser](../events.md).

## Oversigt

| Hvis du vil | Brug |
| --- | --- |
| Læse eller skrive en fil | [Fillager](../file-storage.md) (i verdener, kræver tilladelse) |
| Sende data til andre spillere | [Netværk](../networking.md) |
| Aflæse tastatur eller mus | `Input` i verdener, [CVR-input](cvr-input.md) på alle indholdstyper |
| Spawne objekter under kørsel | `Instantiate` i verdener. Det er ikke muligt på avatarer og props |
| Læse brugerens identitet | `Player.GetUserId()` med verdenstilladelsen `AccessUserIdentity` |
| Indlæse et asset under kørsel | Referér til det, når du bygger |
| Køre kode på en anden tråd | Ikke muligt |

## Relaterede sider

[Bindingskatalog](bindings-surface.mdx) viser alle bindinger. [UnityEngine-grænsefladen](unity-surface.md) gennemgår medlemmer og kontroller, der kun gælder for verdener, og [Tilladelser](../permissions.md) forklarer, hvorfor et bundet kald stadig kan kaste en undtagelse.
