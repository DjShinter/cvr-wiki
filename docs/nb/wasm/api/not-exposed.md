---
title: Utilgjengelige API-er
description: Oversikt over hvilke API-er WASM-skript i CVR mangler tilgang til med CCK 4.0.3-Preview.2-WASM, hvordan kall til dem oppfører seg, og hva du kan bruke i stedet.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

WASM-skript har bare tilgang til Unity-typer med bindingsklasser, vertsfunksjonene i `CVR` og noen få WASI-stubber. Kall til andre API-er gir enten en feil når du kompilerer mot gjestens kjøremiljø eller går til en tom stub som nullstiller resultatet. Du finner de vanligste begrensningene og mulige alternativer nedenfor.

## Kall til API-er uten binding [#how-a-missing-api-behaves]

Bindingene utgjør en tillatelsesliste. For at et kall skal fungere, må lenkeren for skriptets innholdstype definere importen. Definisjonene kommer fra genererte bindingsklasser for Unity i `WasmScripting.Bindings.*` (se [bindingsoversikten](bindings-surface.mdx)), vertsfunksjoner i `CVR` (se [vertsfunksjoner i CVR](cvr-bindings.md)) og stubber for WASI og kjøremiljøet i `WasmStubs`.

Før spillet instansierer modulen, kobler det alle importene som modulen trenger og lenkeren mangler, til tomme stubber med `WasmVM.FillNonLinkedWithEmptyStubs`. Stubben nullstiller resultatet, slik at kallet returnerer `0`, `false`, en nullstilt struktur eller en tom streng uten å kaste unntak. Hvis kallet skal returnere et objekt, pakker modulen håndtaket `0` inn som et objekt som passerer nullsjekken, siden bare `-1` betyr null. Det samme skjer hvis et avatarskript eller propskript kaller en funksjon som bare er tilgjengelig i verdener, fordi proplenkeren ikke definerer importen. Se [avsnittet om de to lenkerne](unity-surface.md#two-linkers) i oversikten over UnityEngine.

## UnityEngine.Application [#unityengineapplication]

Det finnes ingen WASM-bindinger for denne typen.

| Medlem | Begrensning og alternativ |
| --- | --- |
| `Application.platform`, `version`, `productName` | Medlemmene er utilgjengelige. Bruk symbolene `CVR_SCRIPTING_CONTEXT_AVATAR`, `_PROP` og `_WORLD` til å kompilere ulike deler av koden avhengig av innholdstype. |
| `Application.Quit`, `OpenURL` | Medlemmene er utilgjengelige. Prosessen tilhører CVR. |
| `Application.persistentDataPath`, `streamingAssetsPath` | Medlemmene er utilgjengelige. Bruk [fillagring](../file-storage.md) i stedet. |

## UnityEngine.Input i avatarer og propper [#unityengineinput-avatars-and-props]

Bare verdensskript har bindinger for `Input` og kan dermed bruke `GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` og de tilhørende medlemmene. Så lenge CVR blokkerer inndata, for eksempel fordi en meny har fokus, returnerer alle disse medlemmene `0`, `false` eller en tom streng.

I avatarskript og propskript, der `Input` mangler binding, kan du bruke [CVRs API for inndata](cvr-input.md) eller samhandlingskomponenter med lagrede UnityEvent-lyttere (se [omkobling av Unity-hendelser](../unity-events-rewiring.md)). Siden `Input` heller ikke gir brukbare verdier for knappene på VR-kontrollere, egner CVRs API for inndata seg bedre også i verdener.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

Det finnes ingen bindinger for noen av disse typene.

| Type | Merknader |
| --- | --- |
| `Screen` | Det er CVR som eier vinduet. |
| `PlayerPrefs` | I verdener kan du bruke [fillagring](../file-storage.md), mens avatarer og propper mangler varig lagring. |
| `Resources.Load`, `AssetBundle` | Skriptet kan bare laste inn ressurser som fulgte med da innholdet ble lastet opp. Referer til ressursene gjennom serialiserte felt. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

API-et mangler bindinger, også for strukturen `Scene`, som var tilgjengelig i tidligere builds. CVR laster selv inn scenene i verdenen.

## Lydmiksere og AudioListener [#audio-mixers-and-audiolistener]

Bindingene for `AudioMixer`, `AudioMixerSnapshot` og `AudioListener` er fjernet. `AudioMixerGroup` forekommer bare som verdi for `AudioSource.outputAudioMixerGroup`. For å sette verdien må både lydkilden og miksergruppen ligge i ditt eget innhold. Hvis en `AudioSource` legges til under kjøring eller brukes til avspilling med `AudioSource.PlayClipAtPoint`, sender CVR automatisk lyden til verdenens miksergruppe.

## Korutiner og yield-instruksjoner [#coroutines-and-yield-instructions]

Det finnes ingen bindingsklasser for `Coroutine`, `MonoBehaviour.StartCoroutine` eller `WaitFor*`-typene. Bruk derfor egne tidsur i `Update` til å styre når oppgaver skal kjøre, eller bruk en liten tilstandsmaskin som du oppdaterer selv.

## Begrensninger i UnityEngine.Rendering [#most-of-unityenginerendering]

Bare ni typer har bindinger i Rendering, nemlig `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` og `SphericalHarmonicsL2`. Sammenlignet med tidligere builds har blant annet `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` og strålesporingstypene fra `UnityEngine.Experimental.Rendering` mistet bindingene sine. Du kan bare knytte en kommandobuffer til et kamera fra et verdensskript.

## API-er som bare er tilgjengelige i verdener [#world-only-apis]

Bare verdenslenkeren har disse API-ene, så kall fra avatarskript og propskript går til tomme stubber.

| Gruppe | API-er |
| --- | --- |
| Objektoppretting | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, konstruktører for teksturer og renderteksturer, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Settere for global tilstand | `RenderSettings.*`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, skyggeinnstillingene i `QualitySettings`, NavMesh-data og -forbindelser |
| GPU og direkte gjengivelse | `Graphics.Blit` og alle overlastede varianter av `Graphics.DrawMeshInstanced`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, konstruktørene for `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Inndata og avatarer | `Input`, `AvatarBuilder` |
| CVR-API-er for verdener | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

Oversikten over UnityEngine har en fullstendig liste over [medlemmer som bare er tilgjengelige i verdener](unity-surface.md#world-only-members).

## Avvik mellom WASM-modulen og spillets bindinger [#in-the-module-but-not-callable]

For noen API-er avviker deklarasjonene i CCKs WASM-modul fra spillbuildens bindinger. Dermed kan koden kompilere selv om kallene feiler eller er uten virkning for alle innholdstyper.

| API | Virkemåte i gjeldende spillbuild |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` og øvrige medlemmer) | Typen er deklarert i modulen, men begge lenkerne mangler importene med mønsteret `CVRClone_*`. Kallene går derfor til stubber i verdener, propper og avatarer. `Create` returnerer en klone med håndtaket `0` uten å klone noe. |
| `UnityEngine.PhysicsMaterial` og `PhysicMaterial` | Spillet har bindinger for `PhysicsMaterial`, mens modulen bare kjenner Unity 2022-navnet `PhysicMaterial`. Kode som bruker `PhysicsMaterial`, kompilerer derfor ikke. Siden gjeldende spillbuild ikke lenger binder `PhysicMaterial`, går alle kall til `PhysicMaterial` til stubber. Skript kan verken opprette eller endre fysikkmaterialer, så sett materialet på collideren i Unity-editoren. |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Begge har binding, men kaster alltid `NotImplementedException`. Bruk `LocalPlayer.CharacterController.SetPosition` og `SetRotation` i stedet. |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | I verdener har medlemmene bindinger som alltid kaster `NotImplementedException`. I propper og avatarer går kallene til stubber. |

## Unity 2022-navn uten binding i spillet [#unity-2022-names-the-game-no-longer-binds]

CCKs WASM-modul ble generert fra spillets eldre bindinger for Unity 2022 og bruker fortsatt navnene derfra. Gjeldende spillbuild har fjernet dette settet med bindinger, så begge lenkerne mangler 125 av vertsfunksjonene. Skript som bruker dem, kan fortsatt kompileres og lastes, men i verdener, propper og avatarer går kallene til tomme stubber som returnerer `0`, `false`, en nullvektor eller et objekt med håndtaket `0` uten å melde feil. Flere av navnene fikk erstatninger i Unity 6 (`linearVelocity`, `linearDamping`, `angularDamping`, `textWrappingMode`), som heller ikke har bindinger. Siden for hvert medlem i [typereferansen](/wasm/api/types/) viser at kallet er uten virkning, og [validatoren](../validator.mdx) melder fra om det.

| Fjernet binding | Alternativ |
| --- | --- |
| `Rigidbody.velocity` | Les hastigheten med `rb.GetPointVelocity(rb.worldCenterOfMass)` og endre den med `rb.AddForce(target - current, ForceMode.VelocityChange)`. `angularVelocity` kan fortsatt brukes. |
| `Rigidbody.drag`, `angularDrag`, `SetDensity` | Angi demping og masse i Inspector. Massen kan du også sette med `mass`, som fortsatt har binding. |
| `Rigidbody2D.velocity`, `drag`, `angularDrag`, `isKinematic` | Bruk `AddForce` og `bodyType`, og angi dempingen i Inspector. |
| `ArticulationBody.velocity` | Ingen erstatning med binding. |
| `Object.GetInstanceID`, `ColliderHit.instanceID`, `RaycastHit.colliderInstanceID` | Sammenlign objektene direkte, kall `GetHashCode()` eller hent verdien fra `RaycastHit.collider`. |
| `PhysicMaterial` (alle medlemmer) | Angi fysikkmaterialet på collideren i Unity-editoren. |
| `Physics.BakeMesh`, `Physics.autoSyncTransforms`, `Physics2D.autoSyncTransforms`, `Physics2D.velocityThreshold` | Ingen erstatning med binding. |
| `Physics2D`-metodene `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc` og `LinecastNonAlloc`, samt enkelte overlastede varianter av `RaycastNonAlloc` og `GetRayIntersectionNonAlloc` | Bruk varianter som tildeler minne, for eksempel `Physics2D.Raycast` og `Physics2D.BoxCast`. |
| `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter` og egenskapene til `AreaEffector2D` og `PointEffector2D` med navnene `drag` og `angularDrag` | Ingen erstatning med binding. |
| `Light.shape`, `Light.cookieSize` | Angi begge verdiene i Inspector. |
| `ParticleSystem.SetTrails`, `RenderParams.lightProbeProxyVolume`, `Sprite.GetPhysicsShapeCount`, `GetPhysicsShapePointCount` | Ingen erstatning med binding. |
| `OffMeshLink` (alle medlemmer), `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`, `valid` | Bruk `NavMeshLink` fra `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`, `enableKerning`, `SetText(string, bool)` | Angi linjebryting og tegnparjustering i Inspector. Du kan fortsatt bruke `SetText(string)` og `text`. |
| Medlemmene i `TMP_Asset` som heter `hashCode`, `instanceID` og `materialHashCode`, i tillegg til `TMP_FontAsset.version`, `TMP_SpriteAsset.version`, medlemmene i `TMP_CharacterInfo` som heter `spriteAsset` og `spriteIndex`, samt `TMP_TextInfo.Clear` og `ClearLineInfo` | Ingen erstatning med binding. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Graphics.DrawMeshInstanced` med en `LightProbeProxyVolume`, `BaseMeshEffect.ModifyMesh(Mesh)` | Velg en annen overlastet variant av samme medlem. |

## Bindinger med begrenset tilgang [#things-that-exist-but-are-restricted]

For disse bindingene avgjør målobjektets tilgangsområde hva skriptet får lov til å gjøre.

Alle innholdstyper har binding for `GameObject.Find`, som også kan returnere objekter fra annet innhold. Slike objekter får tilgangsområdet `ExternalContent`, så skriptet kan lese dem, men ikke endre dem. For `Object.Destroy` og `DestroyImmediate` må målobjektet ligge i skriptets eget innhold.

Prefab-ressurser får tilgangsområdet `None`, så tilgangskontrollen avviser alle kall som bruker håndtaket til en slik ressurs, også lesekall. Den eneste måten å bruke ressursen på er med `Instantiate`, som bare er tilgjengelig i verdensskript.

## ScriptableObject [#scriptableobject]

Skript kan ikke bruke `ScriptableObject`. Modulen refererer bare til typen som basistype og har ingen bindingsklasse for den. Felt som inneholder en `ScriptableObject`, blir heller ikke med i modulen. Legg delte data i `[WasmSerialized]`-klasser på en `WasmBehaviour` eller i vanlige felt på en skriptkomponent som brukes til konfigurasjon. Se [serialisering](../serialization.md).

## System.IO [#systemio]

Skript har ikke tilgang til et filsystem, og WASI-importene går til stubbene i `WasmStubs`. Tabellen viser hva stubbene gjør.

| Import | Resultat |
| --- | --- |
| `fd_read`, `fd_write`, `fd_seek`, `fd_close`, `fd_filestat_get`, `fd_fdstat_get`, `fd_prestat_get`, ... | Returnerer `8` (`EBADF`) |
| `path_open`, `path_filestat_get`, `path_readlink`, `path_unlink_file` | Returnerer `0`, men gir ingen data |
| `environ_get`, `environ_sizes_get` | Returnerer `0` og gir et tomt resultat |
| `clock_time_get` | Gir verdier fra faktiske klokker |
| `random_get`, `mono_wasm_browser_entropy` | Bruker `System.Random` til å fylle bufferen |
| `sched_yield`, `poll_oneoff` | Returnerer `0` |

Bruk [fillagring](../file-storage.md) til varig lagring i verdener. Verdiene fra `random_get` er ikke kryptografisk sikre, fordi stubben henter dem fra `System.Random`.

## System.Net og sokler [#systemnet-and-sockets]

Skript har ingen direkte tilgang til TCP, UDP eller HTTP, men kan bruke [nettverks-API-et](../networking.md) til å kommunisere med andre spillere i instansen. Verdenstillatelsene `HttpApiAllowed` og `HttpAllowedDomains` finnes, selv om denne spillbuilden mangler en HTTP-vertsfunksjon som bruker dem. Se [verdenstillatelser](../world-permissions.md).

## Prosesser, P/Invoke og Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Skript kan ikke starte underprosesser. |
| `[DllImport]` | Modulen kan bare importere funksjoner som CVR-lenkeren definerer. Andre importer går til tomme stubber. |
| `System.Reflection.Emit` | NativeAOT-verktøykjeden støtter ikke API-et. Det genererte prosjektet setter dessuten `IlcDisableReflection` med mindre du aktiverer refleksjon på `CCKWasmProjectDescriptor`. Med refleksjon aktivert blir modulen mye større. |

## Tråder og asynkron kjøring [#threads-and-async]

Wasmtime er konfigurert uten WASM-tråder, så `System.Threading.Thread` kan ikke starte en egen tråd. Kode med `Task` og `async` kompilerer, men alt arbeidet skjer på den ene VM-tråden mens hendelseskallet som startet det, pågår. Alle Unity- og CVR-bindinger kaster dessuten `InvalidOperationException` ved kall fra andre tråder enn hovedtråden.

## Hendelser som verten ikke utløser [#disallowed-events]

Verten sender aldri ut hendelsene `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` eller `OnConnectedToServer`. Se [hendelser](../events.md).

## Tilgjengelige alternativer [#summary]

| Oppgave | Løsning |
| --- | --- |
| Lese fra eller skrive til en fil | [Fillagring](../file-storage.md) i verdener, med tillatelse |
| Sende data til andre spillere | [Nettverks-API-et](../networking.md) |
| Inndata fra tastatur eller mus | `Input` i verdensskript eller [CVRs API for inndata](cvr-input.md) i alle skript |
| Sette ut objekter under kjøring | `Instantiate` i verdener. Avatarer og propper har ingen slik mulighet. |
| Hente brukerens identitet | `Player.GetUserId()` med verdenstillatelsen `AccessUserIdentity` |
| Laste inn en ressurs under kjøring | Legg inn en referanse til ressursen under bygging |
| Kjøre kode på en annen tråd | Ingen støtte |

## Se også [#related]

[Bindingsoversikten](bindings-surface.mdx) viser alle API-er som har bindinger. [Oversikten over UnityEngine](unity-surface.md) beskriver hvilke medlemmer som bare er tilgjengelige i verdener, og hvilke grensekontroller som gjelder. Siden om [tillatelser](../permissions.md) forklarer hvorfor et kall kan kaste unntak selv om det har en binding.
