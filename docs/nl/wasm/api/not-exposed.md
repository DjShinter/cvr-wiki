---
title: Niet beschikbaar
description: API’s die CVR WASM-scripts in CCK 4.0.3-Preview.2-WASM niet kunnen gebruiken, het gedrag bij een aanroep en de beschikbare alternatieven.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Een WASM-script heeft uitsluitend toegang tot Unity-typen met een bindingklasse, de hostfuncties van `CVR` en enkele WASI-stubs. Bij een API buiten die selectie mislukt het compileren tegen de gastruntime of komt de aanroep uit bij een lege stub die nulwaarden teruggeeft. Hier staan de meest voorkomende beperkingen en de beschikbare alternatieven.

## Aanroepen van ontbrekende API’s [#how-a-missing-api-behaves]

De bindings vormen een toelatingslijst, zodat een aanroep alleen werkt als de linker voor het betreffende contenttype de import definieert. Die definities staan in de gegenereerde Unity-bindingklassen in `WasmScripting.Bindings.*` (zie [Beschikbare bindings](bindings-surface.mdx)), in de hostfuncties van `CVR` (zie [CVR-hostfuncties](cvr-bindings.md)) en in de WASI- en runtimestubs in `WasmStubs`.

Voordat het spel een instantie van de module maakt, koppelt `WasmVM.FillNonLinkedWithEmptyStubs` elke import zonder binding aan een lege stub. Die wist de retourwaarden, waardoor de aanroep zonder uitzondering `0`, `false`, een struct waarvan alle velden op nul staan of een lege tekenreeks teruggeeft. Bij een aanroep die een object hoort op te leveren, geeft de stub handle `0` terug. Omdat alleen `-1` voor null staat, verpakt de module die handle in een object en merkt een controle op null de ontbrekende binding niet op. Dat gebeurt ook wanneer een avatarscript of propscript een functie aanroept die alleen in werelden beschikbaar is, omdat de proplinker die import niet definieert. Zie [Wereldlinker en proplinker in Beschikbare UnityEngine-API](unity-surface.md#two-linkers).

## UnityEngine.Application [#unityengineapplication]

Voor deze API ontbreekt een binding.

| API-element | Alternatief |
| --- | --- |
| `Application.platform`, `version`, `productName` | Deze eigenschappen zijn niet beschikbaar. Selecteer bij het compileren het juiste codepad met de definitiesymbolen `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` en `_WORLD`. |
| `Application.Quit`, `OpenURL` | Deze methoden zijn niet beschikbaar omdat CVR het proces beheert. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Gebruik [Bestandsopslag](../file-storage.md), aangezien deze eigenschappen niet beschikbaar zijn. |

## UnityEngine.Input (avatars en props) [#unityengineinput-avatars-and-props]

Alleen wereldscripts hebben een binding voor `Input` en kunnen daarmee `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` en verwante API-elementen aanroepen. Wanneer CVR de invoer blokkeert, bijvoorbeeld zolang een menu de focus heeft, geven al deze aanroepen `0`, `false` of een lege tekenreeks terug.

Gebruik in avatarscripts en propscripts de API voor [CVR-invoer](cvr-input.md) of interactiecomponenten met persistente UnityEvents (zie [Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md)), omdat voor die scripts een binding voor `Input` ontbreekt. Ook voor wereldscripts is de CVR-invoer-API geschikter voor de knoppen van VR-controllers, omdat `Input` de invoer van die knoppen onvoldoende weergeeft.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Voor alle onderstaande typen ontbreken de bindings.

| Type | Gevolg of alternatief |
| --- | --- |
| `Screen` | CVR beheert het venster. |
| `PlayerPrefs` | Gebruik in werelden [Bestandsopslag](../file-storage.md). Avatars en props kunnen gegevens niet blijvend opslaan. |
| `Resources.Load`, `AssetBundle` | Verwijs via geserialiseerde velden naar de assets, want de content kan alleen assets laden die deel uitmaakten van de upload. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

CVR laadt de wereldscènes zelf. De bindings voor deze API ontbreken, ook voor de struct `Scene` die in eerdere builds beschikbaar was.

## Audiomixers en AudioListener [#audio-mixers-and-audiolistener]

De bindings voor `AudioMixer`, `AudioMixerSnapshot` en `AudioListener` zijn vervallen. `AudioMixerGroup` komt alleen voor als waarde van `AudioSource.outputAudioMixerGroup`. Een script kan die eigenschap alleen instellen als de audiobron en de mixergroep allebei deel uitmaken van de content waarin het script draait. Bij een `AudioSource` die tijdens het uitvoeren wordt toegevoegd, gaat het geluid automatisch naar de mixergroep van de wereld. Hetzelfde geldt voor geluid dat via `AudioSource.PlayClipAtPoint` wordt afgespeeld.

## Coroutines en yield-instructies [#coroutines-and-yield-instructions]

Voor `Coroutine`, `MonoBehaviour.StartCoroutine` en de `WaitFor*`-typen ontbreken de bindingklassen. Gebruik daarom voor tijdgestuurde acties eigen timers in `Update` of een kleine toestandsmachine die het script zelf bijwerkt.

## Beperkte ondersteuning voor UnityEngine.Rendering [#most-of-unityenginerendering]

Deze naamruimte telt slechts negen typen met een binding, namelijk `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` en `SphericalHarmonicsL2`. Vergeleken met eerdere builds zijn onder meer `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` en de raytracingtypen uit `UnityEngine.Experimental.Rendering` verdwenen. Alleen wereldscripts kunnen een commandobuffer aan een camera koppelen.

## API’s voor wereldscripts [#world-only-apis]

Omdat deze API’s alleen in de wereldlinker zijn gedefinieerd, komen aanroepen vanuit avatars of props uit bij lege stubs.

| Groep | API’s |
| --- | --- |
| Aanmaken van objecten | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, constructors voor texturen en rendertexturen, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Wijzigen van de globale toestand | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, schaduwinstellingen van `QualitySettings`, NavMesh-gegevens en -links |
| GPU-bewerkingen en rechtstreeks renderen | `Graphics.Blit` en alle overloads van `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, de constructors van `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Invoer en avatars | `Input`, `AvatarBuilder` |
| CVR-API’s voor werelden | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

De volledige lijst staat onder [API-elementen die alleen in werelden beschikbaar zijn](unity-surface.md#world-only-members) op de pagina Beschikbare UnityEngine-API.

## Niet-werkende API’s in de module [#in-the-module-but-not-callable]

Voor enkele API’s verschillen de definities van de CCK WASM-module en de build van het spel. Daardoor compileren aanroepen van die API’s wel, maar werken ze in geen enkel contenttype.

| API | Gedrag in de huidige build van het spel |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` en de overige API-elementen) | De module declareert deze API, terwijl de `CVRClone_*`-imports in beide linkers ontbreken. Daardoor handelt een stub elke aanroep af, zowel in werelden als in props en avatars. `Create` geeft een kloon met handle `0` terug zonder iets te klonen. |
| `UnityEngine.PhysicsMaterial` en `PhysicMaterial` | Het spel heeft een binding voor `PhysicsMaterial`, maar de module kent alleen de Unity 2022-naam `PhysicMaterial`. Daardoor compileert code met `PhysicsMaterial` niet. De huidige build heeft voor `PhysicMaterial` geen binding meer, zodat elke aanroep van `PhysicMaterial` uitkomt bij een stub. Scripts kunnen fysicamateriaal dus niet aanmaken of wijzigen. Stel het materiaal in de editor op de collider in. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Voor deze methoden bestaat een binding, maar elke aanroep leidt tot `NotImplementedException`. Gebruik `LocalPlayer.CharacterController.SetPosition` en `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | In werelden hebben deze API-elementen een binding die altijd tot `NotImplementedException` leidt. In props en avatars handelt een stub de aanroep af. |

## Vervallen bindings uit Unity 2022 [#unity-2022-names-the-game-no-longer-binds]

De CCK WASM-module is gegenereerd op basis van de oude Unity 2022-bindings van het spel en kent die namen nog steeds. Doordat die set in de huidige build is vervallen, ontbreken 125 van deze hostfuncties in beide linkers. Een script dat zo’n functie aanroept, compileert en laadt nog steeds, maar in werelden, props en avatars komt de aanroep uit bij een lege stub. Die voert niets uit en geeft zonder foutmelding `0`, `false`, een nulvector of een object met handle `0` terug. Ook de vervangende namen uit Unity 6 (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`) hebben geen binding. De pagina’s in het [typenoverzicht](/wasm/api/types/) geven per API-element aan dat het niets uitvoert, en de [scriptvalidator](../validator.mdx) geeft daarbij een melding.

| Vervallen API-element | Alternatief |
| --- | --- |
| `Rigidbody.velocity` | Lees de snelheid uit met `rb.GetPointVelocity(rb.worldCenterOfMass)` en wijzig die met `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` blijft beschikbaar. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Stel de demping en massa in via de Inspector, of gebruik `mass`, waarvoor nog een binding bestaat. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Gebruik `AddForce` en `bodyType` en stel de demping in via de Inspector. |
| `ArticulationBody.velocity` | Geen alternatief met een binding. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Vergelijk de objecten rechtstreeks, gebruik `GetHashCode()` of lees `RaycastHit.collider` uit. |
| `PhysicMaterial` (alle API-elementen) | Stel het materiaal in op de collider in de editor. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Geen alternatief met een binding. |
| `Physics2D` `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc` en enkele overloads van `RaycastNonAlloc` en `GetRayIntersectionNonAlloc` | Gebruik casts die geheugen toewijzen, bijvoorbeeld `Physics2D.Raycast` en `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `AreaEffector2D` en `PointEffector2D` `drag` en `angularDrag` | Geen alternatief met een binding. |
| `Light.shape`, `Light.cookieSize` | Stel de waarden in via de Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Geen alternatief met een binding. |
| `OffMeshLink` (alle API-elementen), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Gebruik `NavMeshLink` uit `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Stel de regelafbreking en kerning in via de Inspector. `SetText(string)` en `text` blijven beschikbaar. |
| `TMP_Asset` `hashCode`, `instanceID`, `materialHashCode`, `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo` `spriteAsset` en `spriteIndex`, `TMP_TextInfo.Clear`, `ClearLineInfo` | Geen alternatief met een binding. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` met een `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Gebruik een andere overload van hetzelfde API-element. |

## Bindings met beperkte toegang [#things-that-exist-but-are-restricted]

Deze API’s hebben een binding, maar de scopecontrole bepaalt welke objecten een script ermee kan uitlezen of wijzigen.

`GameObject.Find` heeft voor elk contenttype een binding en kan ook objecten uit andere content teruggeven. Omdat die objecten de scope `ExternalContent` krijgen, kan een script ze alleen uitlezen. Voor `Object.Destroy` en `DestroyImmediate` moet het doelobject deel uitmaken van de content waarin het script draait.

Prefabassets hebben de scope `None`, waardoor elke aanroep op een handle naar zo’n asset wordt geweigerd, ook bij uitlezen. Een prefabasset is alleen bruikbaar via `Instantiate`, dat is voorbehouden aan wereldscripts.

## ScriptableObject [#scriptableobject]

De module verwijst alleen naar `ScriptableObject` als basistype. Het type heeft geen bindingklasse en wordt niet ondersteund, waardoor de module velden met een `ScriptableObject` niet opneemt. Sla gedeelde gegevens op in `[WasmSerialized]`-klassen op een `WasmBehaviour` of in gewone velden op een scriptinstantie voor configuratie. Zie [Serialisatie](../serialization.md).

## System.IO [#systemio]

Een WASM-script heeft geen bestandssysteem. De WASI-imports worden afgehandeld door de stubs in `WasmStubs`.

| Import | Gedrag |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Geven de foutcode `8` (`EBADF`) terug |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Geven `0` terug zonder gegevens te leveren |
| `environ_get`, `environ_sizes_get` | Geven `0` terug en leveren lege uitvoer op |
| `clock_time_get` | Leest de werkelijke klokwaarden uit |
| `random_get`, `mono_wasm_browser_entropy` | Vullen de buffer met waarden die `System.Random` genereert |
| `sched_yield`, `poll_oneoff` | Retourwaarde `0` |

Gebruik [Bestandsopslag](../file-storage.md) voor gegevens die in een wereld bewaard moeten blijven. Omdat `random_get` zijn waarden uit `System.Random` haalt, zijn die waarden ongeschikt als bron van cryptografische entropie.

## System.Net en sockets [#systemnet-and-sockets]

Scripts hebben geen rechtstreekse toegang tot TCP, UDP of HTTP. Gebruik [Netwerkcommunicatie](../networking.md) om gegevens uit te wisselen met andere spelers in dezelfde instantie. De wereldrechten `HttpApiAllowed` en `HttpAllowedDomains` bestaan al, maar in deze build is er nog geen HTTP-hostfunctie die ze gebruikt. Zie [Wereldrechten](../world-permissions.md).

## Processen, P/Invoke en Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Subprocessen starten is niet mogelijk. |
| `[DllImport]` | De module kan uitsluitend functies importeren die de CVR-linker definieert. Voor andere imports wordt een lege stub gebruikt. |
| `System.Reflection.Emit` | Incompatibel met de NativeAOT-toolchain. Het gegenereerde project stelt ook `IlcDisableReflection` in, behalve als reflectie is ingeschakeld op `CCKWasmProjectDescriptor`. Reflectie inschakelen maakt de module aanzienlijk groter. |

## Threads en asynchrone code [#threads-and-async]

Threads zijn voor WASM uitgeschakeld in de Wasmtime-configuratie, waardoor `System.Threading.Thread` geen echte thread kan starten. Code met `Task` en `async` compileert wel, maar draait volledig op de enige VM-thread, tijdens de aanroep van de gebeurtenis die de uitvoering startte. Een aanroep van een Unity- of CVR-binding buiten de hoofdthread leidt altijd tot `InvalidOperationException`.

## Uitgesloten gebeurtenissen [#disallowed-events]

De host roept de afhandelingsfuncties `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` en `OnConnectedToServer` nooit aan. Zie [Gebeurtenissen](../events.md).

## Overzicht van alternatieven [#summary]

| Doel | Beschikbare mogelijkheid |
| --- | --- |
| Bestanden lezen of schrijven | [Bestandsopslag](../file-storage.md) in werelden, met het vereiste recht |
| Gegevens naar andere spelers sturen | [Netwerkcommunicatie](../networking.md) |
| Toetsenbord- of muisinvoer uitlezen | `Input` in werelden en [CVR-invoer](cvr-input.md) in alle contenttypen |
| Objecten spawnen tijdens het uitvoeren | `Instantiate` in werelden. Voor avatars en props is dit niet mogelijk |
| Identiteit van de gebruiker uitlezen | `Player.GetUserId()` met het wereldrecht `AccessUserIdentity` |
| Een asset laden tijdens het uitvoeren | Neem tijdens het bouwen een verwijzing naar de asset op |
| Code op een andere thread uitvoeren | Niet mogelijk |

## Verwante onderwerpen [#related]

De pagina [Beschikbare bindings](bindings-surface.mdx) bevat het overzicht van alle bindings. De pagina [Beschikbare UnityEngine-API](unity-surface.md) beschrijft de API-elementen die zijn voorbehouden aan wereldscripts en de bijbehorende controles. De pagina [Rechten](../permissions.md) legt uit waarom ook een aanroep met een binding tot een uitzondering kan leiden.
