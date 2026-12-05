---
title: Niet beschikbaar
description: Welke API’s ontbreken voor CVR WASM-scripts in CCK 4.0.3-Preview.2-WASM, wat er gebeurt als je ze aanroept en wat je in plaats daarvan kunt gebruiken.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Vanuit een WASM-script heb je alleen toegang tot Unity-typen met een binding, de hostfuncties van `CVR` en een handvol WASI-stubs. Voor alles daarbuiten mislukt het compileren tegen de gastruntime of krijg je een lege stub die nulwaarden teruggeeft. Hieronder staan de beperkingen die je het vaakst tegenkomt en wat je in plaats daarvan kunt gebruiken.

## Wat gebeurt er als een API ontbreekt?

De beschikbare bindings vormen een toelatingslijst. Een aanroep werkt alleen als de import is gedefinieerd in de linker die je content gebruikt. De definities komen uit de gegenereerde Unity-bindingklassen in `WasmScripting.Bindings.*` (zie [Beschikbare bindings](bindings-surface.mdx)), de hostfuncties van `CVR` (zie [CVR-hostfuncties](cvr-bindings.md)) en de WASI- en runtimestubs in `WasmStubs`.

Voor elke import die de module nodig heeft en die in de linker ontbreekt, vult `WasmVM.FillNonLinkedWithEmptyStubs` vóór het instantiëren een lege stub in. De stub wist de retourwaarden. Daardoor geeft de aanroep `0`, `false`, een struct waarvan alle velden op nul staan of een lege tekenreeks terug, zonder uitzondering. Als de aanroep een object teruggeeft, krijg je handle `0`. De module verpakt die in een object omdat alleen `-1` null betekent. Een controle op null merkt dit dus niet. Hetzelfde gebeurt als een avatar- of propscript een functie aanroept die alleen in werelden beschikbaar is. De proplinker definieert die functie immers niet. Zie [De twee linkers in Beschikbare UnityEngine-API](unity-surface.md#two-linkers).

## UnityEngine.Application

Er zijn geen bindings.

| Lid | Wat je kunt gebruiken |
| --- | --- |
| `Application.platform`, `version`, `productName` | Niet beschikbaar. Gebruik de definitiesymbolen `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` en `_WORLD` om bij het compileren te bepalen welke code je gebruikt. |
| `Application.Quit`, `OpenURL` | Niet beschikbaar. CVR beheert het proces. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Niet beschikbaar. Gebruik [Bestandsopslag](../file-storage.md). |

## UnityEngine.Input (avatars en props)

`Input` heeft alleen bindings voor werelden. In een wereldscript kun je `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` en verwante leden aanroepen. Zolang CVR de invoer blokkeert, bijvoorbeeld als een menu focus heeft, geven ze allemaal `0`, `false` of een lege tekenreeks terug.

Avatarscripts en propscripts hebben geen binding voor `Input`. Gebruik de API voor [CVR-invoer](cvr-input.md) of interactiecomponenten met persistente UnityEvents (zie [Unity-gebeurtenissen omleiden](../unity-events-rewiring.md)). Voor de knoppen van VR-controllers heeft `Input` weinig nut. Ook in werelden kun je daarvoor beter de CVR-invoer-API gebruiken.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Voor deze typen zijn er geen bindings.

| Type | Toelichting |
| --- | --- |
| `Screen` | Het venster wordt beheerd door CVR. |
| `PlayerPrefs` | Gebruik [Bestandsopslag](../file-storage.md) in werelden. Avatars en props hebben geen permanente opslag. |
| `Resources.Load`, `AssetBundle` | Je content kan alleen assets laden die bij de upload zaten. Verwijs naar die assets via geserialiseerde velden. |

## UnityEngine.SceneManagement

Er zijn geen bindings, ook voor de struct `Scene` die in eerdere builds beschikbaar was. CVR laadt de scènes van werelden zelf.

## Audiomixers en AudioListener

Voor `AudioMixer`, `AudioMixerSnapshot` en `AudioListener` zijn er geen bindings meer. `AudioMixerGroup` kom je alleen tegen als de waarde van `AudioSource.outputAudioMixerGroup`. Je kunt die waarde alleen instellen als zowel de bron als de groep in je eigen content zit. Geluid van een `AudioSource` die je tijdens het uitvoeren toevoegt, gaat automatisch naar de mixergroep van de wereld. Dat geldt ook voor geluid dat je afspeelt via `AudioSource.PlayClipAtPoint`.

## Coroutines en yield-instructies

Voor `Coroutine`, `MonoBehaviour.StartCoroutine` en de `WaitFor*`-typen zijn er geen bindings. Gebruik voor acties met een wachttijd eigen timers in `Update` of een kleine toestandsmachine die je zelf bijwerkt.

## Het grootste deel van UnityEngine.Rendering

Er zijn bindings voor slechts negen Rendering-typen. Dat zijn `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` en `SphericalHarmonicsL2`. Ten opzichte van eerdere builds zijn onder meer `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` en de raytracingtypen uit `UnityEngine.Experimental.Rendering` verdwenen. Alleen in werelden kun je een commandobuffer aan een camera koppelen.

## API’s die alleen in werelden werken

Deze API’s zijn alleen beschikbaar via de wereldlinker. Vanuit een avatar of prop krijg je lege stubs.

| Groep | API’s |
| --- | --- |
| Objecten aanmaken | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, constructors voor texturen en rendertexturen, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Setters voor globale toestand | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, schaduwinstellingen van `QualitySettings`, NavMesh-gegevens en -links |
| GPU en directe rendering | `Graphics.Blit` en elke overload van `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, de constructors van `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Invoer en avatars | `Input`, `AvatarBuilder` |
| CVR-API’s voor werelden | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

De volledige lijst staat onder [Leden die alleen in werelden beschikbaar zijn](unity-surface.md#world-only-members) op de pagina Beschikbare UnityEngine-API.

## In de module, maar niet aanroepbaar

Een paar namen worden bij het compileren geaccepteerd, maar werken nergens doordat de CCK WASM-module en de spelbuild verschillende definities gebruiken.

| API | Gedrag in de huidige build van het spel |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` en de overige leden) | De module declareert deze API, maar in beide linkers ontbreken de `CVRClone_*`-imports. Elke aanroep is een stub in werelden, props en avatars. `Create` geeft een kloon met handle `0` terug, zonder iets te klonen. |
| `UnityEngine.PhysicsMaterial` en `PhysicMaterial` | Het spel heeft een binding voor `PhysicsMaterial`, maar de module kent alleen de Unity 2022-naam `PhysicMaterial`. Code met `PhysicsMaterial` compileert dus niet. De huidige build heeft geen binding meer voor `PhysicMaterial`. Elke aanroep van `PhysicMaterial` komt daardoor bij een stub uit. Stel het fysicamateriaal in de editor op de collider in. Vanuit scripts kun je dit materiaal niet aanmaken of wijzigen. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Gebonden, maar gooien altijd `NotImplementedException`. Gebruik `LocalPlayer.CharacterController.SetPosition` en `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Gebonden voor werelden, maar gooien altijd `NotImplementedException`. In props en avatars zijn het stubs. |

## Unity 2022-namen waarvoor het spel geen bindings meer heeft

De CCK WASM-module is gegenereerd op basis van de oude Unity 2022-bindings van het spel en biedt die namen nog steeds aan. In de huidige build is die set geschrapt. Daardoor ontbreken 125 van deze hostfuncties in beide linkers. Een script dat er een gebruikt, compileert en laadt nog steeds. In werelden, props en avatars handelt een lege stub de aanroep af. Die doet niets en geeft zonder foutmelding `0`, `false`, een nulvector of een object met handle `0` terug. Ook voor de Unity 6-namen die sommige ervan hebben vervangen (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`) zijn er geen bindings. In het [typenoverzicht](/wasm/api/types/) staat bij elk van deze leden dat het niets doet. De [Scriptvalidator](../validator.mdx) geeft er een melding over.

| Verwijderd | Wat je kunt gebruiken |
| --- | --- |
| `Rigidbody.velocity` | Lees de waarde uit met `rb.GetPointVelocity(rb.worldCenterOfMass)`. Wijzig de waarde met `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` werkt nog. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Stel de demping en massa in de Inspector in. Je kunt ook `mass` gebruiken, waarvoor nog wel een binding bestaat. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Gebruik `AddForce` en `bodyType`. Stel de demping in de Inspector in. |
| `ArticulationBody.velocity` | Geen vervangende binding. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Vergelijk objecten rechtstreeks, gebruik `GetHashCode()` of lees `RaycastHit.collider` uit. |
| `PhysicMaterial` (alle leden) | Stel het materiaal in de editor op de collider in. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Geen vervangende binding. |
| `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` en enkele overloads van `RaycastNonAlloc` en `GetRayIntersectionNonAlloc` | Gebruik casts die geheugen toewijzen, zoals `Physics2D.Raycast` en `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` en `PointEffector2D` `drag` en `angularDrag` | Geen vervangende binding. |
| `Light.shape`, `Light.cookieSize` | Stel beide in de Inspector in. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Geen vervangende binding. |
| `OffMeshLink` (alle leden), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | `NavMeshLink` uit `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Stel regelafbreking en kerning in de Inspector in. `SetText(string)` en `text` werken nog. |
| `TMP_Asset` `hashCode`, `instanceID`, `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` `spriteAsset` en `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | Geen vervangende binding. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` met een `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | De andere overloads van hetzelfde lid. |

## Bindings met beperkte toegang

Voor deze API’s zijn er bindings. De scopecontrole bepaalt wat je ermee kunt doen.

`GameObject.Find` heeft een binding voor elk contenttype en kan objecten uit andere content teruggeven. Die hebben scope `ExternalContent`, waarmee je ze alleen kunt uitlezen. Bij `Object.Destroy` en `DestroyImmediate` moet het doelobject in je eigen content zitten.

Prefabassets hebben scope `None`. Elke aanroep op een handle naar zo’n asset wordt geweigerd, ook als je alleen iets wilt uitlezen. Je kunt een prefabasset alleen gebruiken met `Instantiate`, dat alleen beschikbaar is in werelden.

## ScriptableObject

Wordt niet ondersteund. `ScriptableObject` komt alleen voor als basistype waarnaar wordt verwezen en heeft geen bindingklasse. Velden met een `ScriptableObject` worden niet meegenomen in de module. Zet gedeelde gegevens in `[WasmSerialized]`-klassen op een `WasmBehaviour` of in gewone velden op een behaviour voor configuratie. Zie [Serialisatie](../serialization.md).

## System.IO

Er is geen bestandssysteem. De WASI-imports zijn stubs in `WasmStubs` met het volgende gedrag.

| Import | Gedrag |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Geven `8` (`EBADF`) terug |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Geven `0` terug zonder gegevens op te leveren |
| `environ_get`, `environ_sizes_get` | Geven `0` terug met lege uitvoer |
| `clock_time_get` | Leest de werkelijke klokken uit |
| `random_get`, `mono_wasm_browser_entropy` | Vullen de buffer met waarden uit `System.Random` |
| `sched_yield`, `poll_oneoff` | Geven `0` terug |

Gebruik [Bestandsopslag](../file-storage.md) om in werelden gegevens blijvend op te slaan. Omdat `random_get` waarden uit `System.Random` haalt, is de entropie cryptografisch onveilig.

## System.Net en sockets

Je hebt geen rechtstreekse toegang tot TCP, UDP of HTTP. Gebruik [Netwerkcommunicatie](../networking.md) om gegevens uit te wisselen met andere spelers in de instantie. De wereldrechten `HttpApiAllowed` en `HttpAllowedDomains` bestaan al. In deze build hoort daar nog geen HTTP-hostfunctie bij. Zie [Wereldrechten](../world-permissions.md).

## Processen, P/Invoke en Reflection.Emit

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Je kunt geen subprocessen starten. |
| `[DllImport]` | De module kan alleen functies importeren die in de CVR-linker zijn gedefinieerd. Voor de rest krijg je een lege stub. |
| `System.Reflection.Emit` | Werkt niet met de NativeAOT-toolchain. Het gegenereerde project stelt ook `IlcDisableReflection` in, tenzij je reflectie inschakelt op `CCKWasmProjectDescriptor`. Reflectie maakt de module een stuk groter. |

## Threads en async

In de Wasmtime-configuratie zijn WASM-threads uitgeschakeld. Met `System.Threading.Thread` kun je geen echte thread starten. Code met `Task` en `async` compileert, maar alles draait op de enige VM-thread tijdens de aanroep van de gebeurtenis die het werk startte. Elke Unity- en CVR-binding gooit bovendien `InvalidOperationException` als je die buiten de hoofdthread aanroept.

## Gebeurtenissen die de host overslaat

De host roept `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` en `OnConnectedToServer` nooit aan. Zie [Gebeurtenissen](../events.md).

## Overzicht

| Wat je wilt doen | Wat je kunt gebruiken |
| --- | --- |
| Een bestand lezen of schrijven | [Bestandsopslag](../file-storage.md) (in werelden, met het vereiste recht) |
| Gegevens naar andere spelers sturen | [Netwerkcommunicatie](../networking.md) |
| Toetsenbord of muis uitlezen | `Input` in werelden. [CVR-invoer](cvr-input.md) werkt overal |
| Tijdens het uitvoeren objecten spawnen | `Instantiate` in werelden. In avatars en props kan dit niet |
| De identiteit van de gebruiker uitlezen | `Player.GetUserId()` met het wereldrecht `AccessUserIdentity` |
| Tijdens het uitvoeren een asset laden | Leg tijdens het bouwen een verwijzing naar de asset vast |
| Werk op een andere thread uitvoeren | Niet mogelijk |

## Zie ook

[Beschikbare bindings](bindings-surface.mdx) geeft een overzicht van alle bindings. [Beschikbare UnityEngine-API](unity-surface.md) beschrijft welke leden alleen in werelden werken en welke controles er gelden. [Rechten](../permissions.md) legt uit waarom een aanroep met een binding toch een uitzondering kan gooien.
