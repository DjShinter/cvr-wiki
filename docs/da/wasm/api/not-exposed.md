---
title: API'er uden bindinger
description: De API'er, som CVR's WASM-scripts ikke kan bruge med CCK 4.0.3-Preview.2-WASM, virkningen af kald til dem og de alternativer, der findes.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Et WASM-script kan kun bruge Unity-typer med en bindingsklasse, værtsfunktionerne i `CVR` og nogle få WASI-stubbe. Kald til andre API'er giver enten fejl, når scriptet kompileres mod gæstens kørselsmiljø, eller ender i en tom stub, der nulstiller returværdierne. Her er de begrænsninger, der oftest gør en forskel i scripts, og de alternativer, der findes.

## Kald til API'er uden bindinger [#how-a-missing-api-behaves]

API-grænsefladen fungerer som en tilladelsesliste, hvor et kald kun virker, hvis linkeren for scriptets indholdstype definerer den tilhørende import. Importerne er defineret i de genererede Unity-bindingsklasser under `WasmScripting.Bindings.*` (se [bindingskataloget](bindings-surface.mdx)), i værtsfunktionerne i `CVR` (se [CVR-værtsfunktioner](cvr-bindings.md)) og i de stubbe, som `WasmStubs` indeholder for WASI og kørselsmiljøet.

Hvis linkeren mangler en import, som modulet skal bruge, indsætter spillet en tom stub med `WasmVM.FillNonLinkedWithEmptyStubs`, før det opretter modulinstansen. Stubben nulstiller returværdierne, så kaldet returnerer `0`, `false`, en nulstillet struct eller en tom streng uden at kaste en undtagelse. Ved kald med en objektreturværdi får modulet referencen `0`, som det pakker ind som et objekt. Kun `-1` er en nullreference, så en kontrol for null afslører ikke problemet. Det samme sker, når et avatar- eller propscript kalder en funktion, der er forbeholdt verdener, fordi proplinkeren ikke definerer funktionen. Se [afsnittet om de to linkere på siden om UnityEngine-grænsefladen](unity-surface.md#two-linkers).

## UnityEngine.Application [#unityengineapplication]

Der er ingen bindinger til medlemmer af denne type.

| Medlem | Brug i stedet |
| --- | --- |
| `Application.platform`, `version`, `productName` | Medlemmerne er utilgængelige. Brug symbolerne `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` og `_WORLD` til at vælge kode på kompileringstidspunktet. |
| `Application.Quit`, `OpenURL` | Medlemmerne er utilgængelige, da CVR har kontrol over processen. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Medlemmerne er utilgængelige. Brug [fillageret](../file-storage.md). |

## UnityEngine.Input (avatarer og props) [#unityengineinput-avatars-and-props]

`Input` er kun bundet for verdensscripts, som kan kalde `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` og de øvrige medlemmer i samme gruppe. Hvis CVR blokerer input, f.eks. fordi en menu har fokus, returnerer alle disse medlemmer `0`, `false` eller en tom streng.

Avatar- og propscripts kan bruge [CVR-input](cvr-input.md) eller interaktionskomponenter med faste hændelseslyttere på UnityEvents (se [Omlægning af Unity-hændelser](../unity-events-rewiring.md)), da de ikke har adgang til `Input`. Når et script skal aflæse knapper på VR-controllere, er CVR's input-API også det bedste valg i verdener, fordi `Input` ikke giver brugbare værdier for de knapper.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Alle fire typer mangler bindinger.

| Type | Bemærkninger |
| --- | --- |
| `Screen` | CVR ejer vinduet. |
| `PlayerPrefs` | Verdener kan bruge [fillageret](../file-storage.md), mens avatarer og props ikke har adgang til vedvarende lagring. |
| `Resources.Load`, `AssetBundle` | Indhold kan kun indlæse de assets, der fulgte med, da det blev uploadet. Brug serialiserede felter til at referere til dem. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

Navnerummet har ingen bindinger. Det gælder også structen `Scene`, som var tilgængelig i tidligere builds. CVR indlæser selv scenerne for verdener.

## Lydmixere og AudioListener [#audio-mixers-and-audiolistener]

Bindingerne til `AudioMixer`, `AudioMixerSnapshot` og `AudioListener` er fjernet. `AudioMixerGroup` optræder kun som værdi for `AudioSource.outputAudioMixerGroup`, og scriptet kan kun sætte værdien, hvis både lydkilden og mixergruppen hører til scriptets eget indhold. Spillet fører automatisk lyden til verdenens mixergruppe, når en `AudioSource` tilføjes under kørsel, eller når lyd afspilles via `AudioSource.PlayClipAtPoint`.

## Korutiner og yield-instruktioner [#coroutines-and-yield-instructions]

Der er ingen bindingsklasser til `Coroutine`, `MonoBehaviour.StartCoroutine` eller `WaitFor*`-typerne. Hvis en handling skal udføres efter en bestemt tid, kan scriptet styre forløbet med sine egne timere i `Update` eller med en lille tilstandsmaskine, som scriptet selv opdaterer.

## Begrænsninger i UnityEngine.Rendering [#most-of-unityenginerendering]

De eneste ni renderingstyper med bindinger er `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` og `SphericalHarmonicsL2`. Bindinger, der fandtes i tidligere builds, er fjernet for bl.a. `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` og raytracing-typerne i `UnityEngine.Experimental.Rendering`. Kun verdensscripts kan knytte en kommandobuffer til et kamera.

## API'er forbeholdt verdener [#world-only-apis]

Disse API'er findes kun i verdenslinkeren, så kald fra avatar- og propscripts ender i tomme stubbe.

| Gruppe | API'er |
| --- | --- |
| Oprettelse af objekter | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktører til teksturer og renderteksturer, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Ændring af global tilstand | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skyggeindstillinger i `QualitySettings`, NavMesh-data og -forbindelser |
| GPU og direkte rendering | `Graphics.Blit` og alle overbelastninger af `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktørerne for `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Input og avatarer | `Input`, `AvatarBuilder` |
| CVR-API'er til verdener | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Siden om UnityEngine-grænsefladen har den fulde liste over [medlemmer forbeholdt verdener](unity-surface.md#world-only-members).

## Modulmedlemmer uden fungerende kald [#in-the-module-but-not-callable]

For nogle få API'er stemmer CCK's WASM-modul og klientbuildets bindinger ikke overens. Kald til dem kan derfor kompileres, selv om de ikke virker på nogen indholdstype.

| API | Virkning i det aktuelle klientbuild |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` og de øvrige medlemmer) | Modulet deklarerer typen, men ingen af de to linkere definerer importer på formen `CVRClone_*`, så alle kald ender i stubbe i verdener, på props og på avatarer. `Create` returnerer et klonobjekt med referencen `0` uden at klone noget. |
| `UnityEngine.PhysicsMaterial` og `PhysicMaterial` | Spillet binder `PhysicsMaterial`, men modulet kender kun typen under dens navn i Unity 2022, `PhysicMaterial`, så kode med `PhysicsMaterial` kan ikke kompileres. Det aktuelle klientbuild binder ikke længere `PhysicMaterial`, og derfor ender alle kald til `PhysicMaterial` i en stub. Angiv fysikmaterialet på collideren i Unity-editoren, da scripts hverken kan oprette eller ændre fysikmaterialer. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Begge metoder er bundet, men kaster altid `NotImplementedException`. Brug `LocalPlayer.CharacterController.SetPosition` og `SetRotation` i stedet. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Medlemmerne er bundet for verdensscripts, men kaster altid `NotImplementedException`. Kald fra props og avatarer ender i stubbe. |

## Fjernede bindinger fra Unity 2022 [#unity-2022-names-the-game-no-longer-binds]

CCK's WASM-modul er genereret ud fra spillets tidligere bindinger til Unity 2022 og indeholder stadig navnene derfra. Det aktuelle klientbuild har fjernet de bindinger, så 125 af de tilhørende værtsfunktioner mangler i begge linkere. Spillet kan stadig indlæse et script, der er kompileret med en af funktionerne. I verdener, på props og på avatarer ender kaldet dog i en tom stub, som ikke har nogen virkning og returnerer `0`, `false`, en nulvektor eller et objekt med referencen `0` uden at give en fejl. De navne, der afløste flere af dem i Unity 6 (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`), har heller ingen bindinger. [Typereferencen](/wasm/api/types/) angiver ved hvert medlem, at kaldet er uden virkning, og [validatoren](../validator.mdx) markerer de pågældende kald.

| Fjernet | Brug i stedet |
| --- | --- |
| `Rigidbody.velocity` | Brug `rb.GetPointVelocity(rb.worldCenterOfMass)` til at aflæse hastigheden og `rb.AddForce(target - current, ForceMode.VelocityChange)` til at ændre den. Egenskaben `angularVelocity` virker stadig. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Sæt dæmpning og masse i Inspector. Massen kan også sættes med `mass`, som stadig er bundet. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Brug `AddForce` og `bodyType` i scriptet, og indstil dæmpningen i Inspector. |
| `ArticulationBody.velocity` | Intet alternativ med en binding. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Sammenlign objekterne direkte, eller brug `GetHashCode()` eller værdien af `RaycastHit.collider`. |
| `PhysicMaterial` (alle medlemmer) | Angiv fysikmaterialet på collideren i Unity-editoren. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Intet alternativ med en binding. |
| `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` samt nogle af overbelastningerne af `RaycastNonAlloc` og `GetRayIntersectionNonAlloc` | Brug de metoder, der allokerer hukommelse, f.eks. `Physics2D.Raycast` og `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` og `PointEffector2D` `drag` og `angularDrag` | Intet alternativ med en binding. |
| `Light.shape`, `Light.cookieSize` | Angiv værdierne i Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Intet alternativ med en binding. |
| `OffMeshLink` (alle medlemmer), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | `NavMeshLink` fra `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Styr ombrydning og knibning i Inspector. Til selve teksten virker `SetText(string)` og `text` stadig. |
| `TMP_Asset` `hashCode`, `instanceID`, `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` `spriteAsset` og `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | Intet alternativ med en binding. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` med en `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Brug en af de andre overbelastninger af samme medlem. |

## Bindinger med begrænset adgang [#things-that-exist-but-are-restricted]

Bindingerne findes, men målobjektets adgangsområde afgør, hvilke kald der er tilladt.

`GameObject.Find` er bundet for alle indholdstyper og kan også finde objekter uden for scriptets eget indhold. De fundne objekter fra andet indhold får adgangsområdet `ExternalContent`, så scriptet kan læse deres værdier, men ikke ændre dem. `Object.Destroy` og `DestroyImmediate` kræver, at målobjektet hører til scriptets eget indhold.

Prefab-assets har adgangsområdet `None`, så adgangskontrollen afviser alle kald på en reference til et prefab-asset, også læsekald. Prefabben kan kun bruges via `Instantiate`, som er forbeholdt verdener.

## ScriptableObject [#scriptableobject]

Modulet understøtter ikke typen `ScriptableObject`, som kun nævnes som basistype og ikke har en bindingsklasse. Felter, der indeholder et `ScriptableObject`, overføres derfor ikke til modulet. Læg fælles data i `[WasmSerialized]`-klasser på en `WasmBehaviour` eller i almindelige felter på en scriptkomponent til konfiguration. Se [Serialisering](../serialization.md).

## System.IO [#systemio]

Kørselsmiljøet har intet filsystem, og WASI-importerne håndteres af stubbe i `WasmStubs`.

| Import | Resultat |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Returnerer `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Returnerer `0`, men leverer ingen data |
| `environ_get`, `environ_sizes_get` | Returnerer `0` og efterlader outputtet tomt |
| `clock_time_get` | Aflæser de faktiske ure |
| `random_get`, `mono_wasm_browser_entropy` | Fylder bufferen med tal fra `System.Random` |
| `sched_yield`, `poll_oneoff` | Returnerer `0` |

Verdensscripts kan bruge [fillageret](../file-storage.md) til vedvarende lagring. De tilfældige værdier fra `random_get` er ikke kryptografisk sikre, da de kommer fra `System.Random`.

## System.Net og sockets [#systemnet-and-sockets]

Scripts har ingen direkte adgang til TCP, UDP eller HTTP og kan i stedet bruge [netværks-API'et](../networking.md) til at kommunikere med andre spillere i instansen. Verdenstilladelserne `HttpApiAllowed` og `HttpAllowedDomains` findes, men i dette build mangler den HTTP-værtsfunktion, som skulle bruge dem. Se [Verdenstilladelser](../world-permissions.md).

## Processer, P/Invoke og Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Scripts kan ikke starte underprocesser. |
| `[DllImport]` | Modulet kan kun bruge funktioner, som CVR-linkeren definerer, for alle andre importer ender i tomme stubbe. |
| `System.Reflection.Emit` | API'et er inkompatibelt med NativeAOT-værktøjskæden. Det genererede projekt sætter desuden `IlcDisableReflection`, medmindre du aktiverer refleksion på `CCKWasmProjectDescriptor`. Hvis du aktiverer refleksion, bliver modulet betydeligt større. |

## Tråde og asynkron kode [#threads-and-async]

Wasmtime er konfigureret uden WASM-tråde, så `System.Threading.Thread` ikke kan starte en egentlig tråd. Kode med `Task` og `async` kan godt kompileres, men den kører på VM'ens eneste tråd under det hændelseskald, der satte den i gang. Hvis et kald til en Unity- eller CVR-binding kommer fra en anden tråd end hovedtråden, kaster bindingen `InvalidOperationException`.

## Udeladte hændelser [#disallowed-events]

Værten udløser aldrig `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eller `OnConnectedToServer`. Se [Hændelser](../events.md).

## Oversigt [#summary]

| Opgave | API eller fremgangsmåde |
| --- | --- |
| Læsning eller skrivning af en fil | [Fillager](../file-storage.md) i verdener med den nødvendige tilladelse |
| Overførsel af data til andre spillere | [Netværk](../networking.md) |
| Input fra tastatur eller mus | `Input` i verdener og [CVR-input](cvr-input.md) på alle indholdstyper |
| Oprettelse af objekter under kørsel | `Instantiate` i verdener. Avatar- og propscripts kan ikke spawne objekter |
| Aflæsning af brugerens identitet | `Player.GetUserId()` med verdenstilladelsen `AccessUserIdentity` |
| Indlæsning af et asset under kørsel | Referér til assetet under build |
| Kørsel af kode på en anden tråd | Understøttes ikke |

## Relaterede sider [#related]

[Bindingskataloget](bindings-surface.mdx) viser alle bindinger, og [UnityEngine-grænsefladen](unity-surface.md) gennemgår de medlemmer, der er forbeholdt verdener, samt de ekstra kontroller. Siden om [tilladelser](../permissions.md) forklarer, hvorfor et kald stadig kan kaste en undtagelse, selv om der findes en binding.
