---
title: API-er som ikke er tilgjengelige
description: Hvilke API-er WASM-skript i CVR mangler tilgang til i CCK 4.0.3-Preview.2-WASM, hva som skjer hvis du kaller dem likevel, og hva du kan bruke i stedet.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

Et WASM-skript har bare tilgang til Unity-typer med bindingsklasser, vertsfunksjonene i `CVR` og noen få WASI-stubber. Bruker du noe annet, stopper kompileringen mot gjestens kjøremiljø, eller kallet blir koblet til en tom stub som nullstiller resultatet. Her finner du de vanligste begrensningene og hva du kan bruke i stedet.

## Hva skjer når et API mangler?

Bindingene utgjør en tillatelsesliste. Et kall fungerer bare hvis importen er definert i lenkeren som innholdet ditt bruker. Definisjonene ligger i de genererte bindingsklassene for Unity i `WasmScripting.Bindings.*` (se [bindingsoversikten](bindings-surface.mdx)), i vertsfunksjonene i `CVR` (se [vertsfunksjoner i CVR](cvr-bindings.md)) og i stubbene for WASI og kjøremiljøet i `WasmStubs`.

Før modulen instansieres, får hver import som modulen trenger og lenkeren mangler, en tom stub (`WasmVM.FillNonLinkedWithEmptyStubs`). Stubben nullstiller resultatet, så kallet returnerer `0`, `false`, en nullstilt struktur eller en tom streng, uten å kaste unntak. For et objektresultat får du håndtaket `0`, som modulen pakker inn som et objekt som ikke er null. Siden bare `-1` betyr null, fanger en nullsjekk ikke opp dette. Det samme skjer når et avatar- eller rekvisittskript kaller en funksjon som bare er tilgjengelig i verdener, siden rekvisittlenkeren mangler definisjonen. Se [de to lenkerne i oversikten over UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application

Typen mangler bindinger.

| Medlem | Hva du kan bruke |
| --- | --- |
| `Application.platform`, `version`, `productName` | Utilgjengelige. Bruk de betingede kompileringssymbolene `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` og `_WORLD` for å skille mellom innholdstypene når du kompilerer. |
| `Application.Quit`, `OpenURL` | Utilgjengelige. CVR eier prosessen. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Utilgjengelige. Bruk [fillagring](../file-storage.md). |

## UnityEngine.Input i avatarer og rekvisitter

`Input` er bare bundet for verdener. I verdensskript kan du kalle `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` og de andre tilhørende medlemmene. Når CVR blokkerer inndata, for eksempel når en meny har fokus, returnerer alle `0`, `false` eller en tom streng.

Avatar- og rekvisittskript mangler bindingen for `Input`. Bruk CVRs API for inndata (se [Inndata i CVR](cvr-input.md)), eller bruk samhandlingskomponenter med UnityEvents der kallene er lagret i Inspector (se [omkobling av Unity-hendelser](../unity-events-rewiring.md)). `Input` gir heller ikke brukbare verdier for knappene på VR-kontrollere, så CVRs API for inndata egner seg bedre i verdener også.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

Ingen av disse typene har bindinger.

| Type | Merknader |
| --- | --- |
| `Screen` | Vinduet tilhører CVR. |
| `PlayerPrefs` | Bruk [fillagring](../file-storage.md) i verdener. Avatarer og rekvisitter har ingen varig lagring. |
| `Resources.Load`, `AssetBundle` | Innholdet kan bare laste ressurser som fulgte med i opplastingen. Referer til ressursene via serialiserte felt. |

## UnityEngine.SceneManagement

Denne delen av API-et mangler bindinger. Det gjelder også strukturen `Scene`, som var tilgjengelig i tidligere bygg. CVR laster verdensscenene selv.

## Lydmiksere og AudioListener

`AudioMixer`, `AudioMixerSnapshot` og `AudioListener` er ikke lenger bundet. `AudioMixerGroup` finnes bare som verdien til `AudioSource.outputAudioMixerGroup`. For å sette den må både lydkilden og gruppen være i ditt eget innhold. En `AudioSource` som legges til ved kjøretid eller spilles av via `AudioSource.PlayClipAtPoint`, rutes automatisk til verdens miksergruppe.

## Korutiner og yield-instruksjoner

`Coroutine`, `MonoBehaviour.StartCoroutine` og `WaitFor*`-typene mangler bindingsklasser. Bruk egne tidsur i `Update` for arbeid som skal skje på bestemte tidspunkter, eller bruk en liten tilstandsmaskin som du oppdaterer selv.

## Det meste av UnityEngine.Rendering

Bare ni Rendering-typer er bundet. Det er `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` og `SphericalHarmonicsL2`. Sammenlignet med tidligere bygg har blant annet `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` og strålesporingstypene fra `UnityEngine.Experimental.Rendering` falt bort. Du kan bare koble en kommandobuffer til et kamera i et verdensskript.

## API-er som bare er tilgjengelige i verdener

Disse API-ene finnes bare i verdenslenkeren. I avatarer og rekvisitter blir de koblet til tomme stubber.

| Gruppe | API-er |
| --- | --- |
| Objektoppretting | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktører for teksturer og renderteksturer, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Settere som endrer global tilstand | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skyggeinnstillingene i `QualitySettings`, NavMesh-data og -forbindelser |
| GPU og direkte gjengivelse | `Graphics.Blit` og alle overlastinger av `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktørene for `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Inndata og avatarer | `Input`, `AvatarBuilder` |
| CVRs verdens-API-er | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Den fullstendige listen står under [medlemmer som bare er tilgjengelige i verdener](unity-surface.md#world-only-members) i oversikten over UnityEngine.

## Finnes i modulen, men kan ikke kalles

Kode som bruker noen av navnene, kan kompilere selv om kallene ikke virker for noen innholdstype. Det skyldes at definisjonene i CCKs WASM-modul og spillets bindinger ikke samsvarer.

| API | Hva som skjer i gjeldende spillbygg |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` og resten) | Modulen deklarerer typen, men ingen av lenkerne definerer noen `CVRClone_*`-importer. Alle kall går til stubber i verdener, rekvisitter og avatarer. `Create` returnerer en klone med håndtaket `0` uten å klone noe. |
| `UnityEngine.PhysicsMaterial` og `PhysicMaterial` | Spillet binder `PhysicsMaterial`, men modulen har bare Unity 2022-navnet `PhysicMaterial`, så kode som bruker `PhysicsMaterial`, kompilerer ikke. Gjeldende spillbygg binder ikke lenger `PhysicMaterial`, så alle kall til `PhysicMaterial` går til stubber. Sett fysikkmaterialet på kollidereren i editoren. Skript kan verken opprette eller endre fysikkmaterialer. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Bundet, men kaster alltid `NotImplementedException`. Bruk `LocalPlayer.CharacterController.SetPosition` og `SetRotation`. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Bundet for verdener, men kaster alltid `NotImplementedException`. I rekvisitter og avatarer går kallene til stubber. |

## Unity 2022-navn som spillet ikke lenger binder

CCKs WASM-modul ble generert med utgangspunkt i spillets eldre bindinger for Unity 2022 og tilbyr fortsatt de samme navnene. Det gjeldende spillbygget har fjernet disse bindingene, så 125 av vertsfunksjonene mangler i begge lenkerne. Skript som bruker dem, kan fortsatt kompileres og lastes. I verdener, rekvisitter og avatarer går kallet til en tom stub som returnerer `0`, `false`, en nullvektor eller et objekt med håndtaket `0`, uten å melde feil. Unity 6-navnene som erstattet flere av dem (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`), mangler også bindinger. I [typereferansen](/wasm/api/types/) står det på siden for hvert medlem at kallet ikke gjør noe, og [validatoren](../validator.mdx) gir beskjed om det.

| Fjernet | Hva du kan bruke i stedet |
| --- | --- |
| `Rigidbody.velocity` | Les hastigheten med `rb.GetPointVelocity(rb.worldCenterOfMass)`. Endre den med `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` fungerer fortsatt. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Sett demping og masse i Inspector. Du kan også sette massen med `mass`, som fortsatt er bundet. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Bruk `AddForce` og `bodyType`. Sett dempingen i Inspector. |
| `ArticulationBody.velocity` | Ingen bundet erstatning. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Sammenlign objektene direkte, bruk `GetHashCode()` eller les `RaycastHit.collider`. |
| `PhysicMaterial` (alle medlemmer) | Sett materialet på kollidereren i editoren. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Ingen bundet erstatning. |
| `Physics2D`-metodene `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, og noen overlastinger av `RaycastNonAlloc` og `GetRayIntersectionNonAlloc` | Bruk kastemetoder som allokerer minne, for eksempel `Physics2D.Raycast` og `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter` samt egenskapene på `AreaEffector2D` og `PointEffector2D` som heter `drag` og `angularDrag` | Ingen bundet erstatning. |
| `Light.shape`, `Light.cookieSize` | Sett verdiene i Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Ingen bundet erstatning. |
| `OffMeshLink` (alle medlemmer), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | `NavMeshLink` fra `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Still inn linjebryting og tegnparjustering i Inspector. `SetText(string)` og `text` fungerer fortsatt. |
| `TMP_Asset`-medlemmene `hashCode`, `instanceID`, `materialHashCode`, samt `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, `TMP_CharacterInfo`-medlemmene `spriteAsset` og `spriteIndex`, `TMP_TextInfo.Clear` og `ClearLineInfo` | Ingen bundet erstatning. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` med en `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Bruk de andre overlastingene av samme medlem. |

## Bindinger med begrenset tilgang

Disse medlemmene har bindinger, men kontrollen av tilgangsområdet begrenser hva du kan gjøre med dem.

`GameObject.Find` er bundet for alle innholdstyper og kan returnere objekter fra annet innhold. De får tilgangsområdet `ExternalContent`, som gir deg lesetilgang. `Object.Destroy` og `DestroyImmediate` krever at målobjektet ligger i ditt eget innhold.

Prefab-ressurser har tilgangsområdet `None`. Alle kall på et håndtak til en prefab-ressurs avvises, også lesekall. Du kan bare bruke prefab-ressursen via `Instantiate` i et verdensskript.

## ScriptableObject

`ScriptableObject` støttes ikke. Typen finnes bare som en referert basistype og har ingen bindingsklasse. Et felt som inneholder en `ScriptableObject`, blir heller ikke med inn i modulen. Legg delte data i `[WasmSerialized]`-klasser på en `WasmBehaviour` eller i vanlige felt på en skriptkomponent for konfigurasjon. Se [serialisering](../serialization.md).

## System.IO

Skript har ikke noe filsystem. Tabellen viser hva WASI-stubbene i `WasmStubs` gjør.

| Import | Virkemåte |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Returnerer `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Returnerer `0` uten å levere data |
| `environ_get`, `environ_sizes_get` | Returnerer `0` med tomt resultat |
| `clock_time_get` | Leser faktiske klokker |
| `random_get`, `mono_wasm_browser_entropy` | Fyller bufferen med verdier fra `System.Random` |
| `sched_yield`, `poll_oneoff` | Returnerer `0` |

Bruk [fillagring](../file-storage.md) for å lagre data varig i verdener. `random_get` henter tilfeldige verdier fra `System.Random`, så de er ikke kryptografisk sikre.

## System.Net og sokler

Skript har ingen direkte tilgang til TCP, UDP eller HTTP. Bruk [nettverk](../networking.md) for å kommunisere med andre spillere i instansen. Verdenstillatelsene `HttpApiAllowed` og `HttpAllowedDomains` finnes, men dette bygget mangler en tilhørende HTTP-vertsfunksjon. Se [verdenstillatelser](../world-permissions.md).

## Prosesser, P/Invoke og Reflection.Emit

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Du kan ikke starte underprosesser. |
| `[DllImport]` | Modulen kan bare importere funksjoner som CVR-lenkeren definerer. Alt annet blir til tomme stubber. |
| `System.Reflection.Emit` | Inkompatibelt med NativeAOT-verktøykjeden. Det genererte prosjektet setter også `IlcDisableReflection` med mindre du aktiverer refleksjon på `CCKWasmProjectDescriptor`. Aktiverer du refleksjon, blir modulen mye større. |

## Tråder og async

WASM-tråder er deaktivert i Wasmtime-konfigurasjonen, og `System.Threading.Thread` kan ikke starte en egen tråd. `Task` og `async` kompilerer, men alt kjører på den ene VM-tråden under hendelseskallet som startet arbeidet. Alle Unity- og CVR-bindinger kaster dessuten `InvalidOperationException` hvis du kaller dem utenfor hovedtråden.

## Hendelser som ikke utløses

Verten utløser aldri `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eller `OnConnectedToServer`. Se [hendelser](../events.md).

## Oppsummering

| Du vil | Bruk |
| --- | --- |
| Lese eller skrive en fil | [Fillagring](../file-storage.md) (i verdener, krever tillatelse) |
| Sende data til andre spillere | [Nettverk](../networking.md) |
| Lese tastatur eller mus | `Input` i verdener, [Inndata i CVR](cvr-input.md) i alle innholdstyper |
| Sette ut objekter ved kjøretid | `Instantiate` i verdener. Avatarer og rekvisitter kan ikke gjøre dette. |
| Lese brukerens identitet | `Player.GetUserId()` med verdenstillatelsen `AccessUserIdentity` |
| Laste en ressurs ved kjøretid | Referer til ressursen ved bygging |
| Kjøre arbeid på en annen tråd | Ikke mulig |

## Se også

[Bindingsoversikten](bindings-surface.mdx) viser alt som er bundet. I [oversikten over UnityEngine](unity-surface.md) finner du medlemmer som bare er tilgjengelige i verdener, og hvilke kontroller de har. På siden om [tillatelser](../permissions.md) kan du lese hvorfor et bundet kall likevel kan kaste unntak.
