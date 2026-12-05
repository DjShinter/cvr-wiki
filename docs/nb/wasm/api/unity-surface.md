---
title: Oversikt over UnityEngine
description: Slik genererer og navngir spillet bindingene for Unity og TMPro, hvilke som bare er tilgjengelige for verdensskript, og hvordan tilgangskontroller og vaktklasser begrenser bruken.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Når skriptet ditt bruker en Unity-type, går kallet gjennom en generert bindingsklasse. Hver type med bindinger har én `<Type>Links`-klasse med metodene `BindWorld` og `BindProp`, som registrerer bindingene i hver sin lenker. Verdensskript får tilgang til rundt 6 970 Unity-funksjoner, mens avatar- og rekvisittskript får rundt 6 640. Forskjellen ligger i objektoppretting, global tilstand, GPU-beregninger og direkte gjengivelse, som bare er tilgjengelig for verdener. Tilgangsområdet kontrolleres for hvert kall. Kall som kan få større følger, går også gjennom vaktklasser som begrenser eller avviser verdier.

[Bindingsoversikten](bindings-surface.mdx) viser alle typene som har bindinger. Her ser du hvordan bindingene fungerer.

## Hvor bindingsklassene ligger

| Hvor | Navnerom (alle i `Assembly-CSharp.dll`) | Innhold |
| --- | --- | --- |
| CCK og spillet | `WasmScripting.Bindings.<Namespace>` (for eksempel `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Én generert bindingsklasse per type |
| CCK og spillet | `WasmScripting.Bindings.Manual` | Håndskrevne `DebugLinks`, `ObjectLinks`, `GameObjectLinks` og `GraphicsBufferLinks` |
| CCK og spillet | `WasmScripting` | Vaktklasser |
| Bare i spillet, public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Kompatibilitetsimporter for Unity 2022. Bygget på public-scripting registrerer dem ikke. |

`WasmScripting.Bindings.RegisterBindings` kaller hver bindingsklasse. Filhodet angir at klassen er generert automatisk. CCK har sin egen kopi slik at du kan kjøre skript i testmodus i editoren. Klienten bruker kopien som følger med spillet.

## Importmoduler og navn

Unity-bindingene er definert i WASM-importmoduler med samme navn som .NET-navnerommet.

| Importmodul | Funksjoner (verdenslenkeren) |
| --- | --- |
| `UnityEngine` | rundt 5 110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

Tallene gjelder de genererte funksjonene i spillbygget. De håndskrevne bindingsklassene legger til noen flere (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Funksjonsnavnene følger mønsteret `<Type>_<kind>_<Member>_<overload>`.

| Type | Eksempel | Betydning |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Lesemetode for en egenskap |
| `set` | `Transform_set_position_1` | Setter for en egenskap |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metode. Tallet til slutt angir overlastingen. |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktør |

Nestede typer bruker understrek i typedelen av navnet (`ParticleSystem_MainModule_get_duration_1`). Du slipper å skrive disse navnene selv. Gjestens kjøremiljø, som CCK laster ned (modul 0.0.86), pakker dem inn i det vanlige Unity-API-et.

## De to lenkerne

`BindingManager` oppretter lenkerne én gang per økt.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

`BindProp` kaller bare `RegisterBindings.RegisterProp` og de felles håndskrevne bindingsklassene. Verdensinnhold bruker `WasmManager.WorldLinker`. Både avatarer og rekvisitter bruker `WasmManager.PropLinker` (`WasmScriptingBridge`). Avatarskript har dermed tilgang til akkurat de samme bindingene som rekvisittskript.

En funksjon som mangler i lenkeren, gir ingen feil ved innlasting. Før instansiering gir `WasmVM` hver import uten binding en stub som nullstiller resultatet. Hvis et rekvisittskript kaller en funksjon som bare er for verdener, får du derfor `0`, `false`, en nullstilt struktur eller en tom streng, uten at det kastes et unntak. Hvis resultatet er et objekt, får du håndtaket `0`. Modulen pakker det inn som et objekt som ikke er null, siden bare `-1` betyr null. Det er likevel ikke objektet du ba om. Hvis felles kode kan kjøre i en rekvisitt, sjekk innholdstypen før du bruker et kall som bare er tilgjengelig i verdener.

## Typer som bare er tilgjengelige i verdener

Sju bindingsklasser har en tom `BindProp`-metode. Det gjelder `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` og `AvatarBuilder`. De håndskrevne `GraphicsBuffer.SetData` og `GetData` er også bare tilgjengelige i verdener. Eldre bygg ga rekvisitter tilgang til to av disse medlemmene gjennom bindingsklassen for kompatibilitet med Unity 2022. Det gjaldt overlastingen av `Graphics.DrawMeshInstanced` med tolv argumenter (den som slutter med `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) og `RenderParams.lightProbeProxyVolume`. Gjeldende spillbygg registrerer ikke lenger den bindingsklassen. Begge medlemmene mangler dermed bindinger, og alle `Graphics`-kall i rekvisitter går nå til stubber.

## Medlemmer som bare er tilgjengelige i verdener

Også de felles bindingsklassene har enkelte medlemmer som rekvisittlenkeren utelater. Det gjelder objektoppretting, global tilstand og direkte gjengivelse.

| Gruppe | Medlemmer |
| --- | --- |
| Objektoppretting | `Object.Instantiate` (alle fire overlastinger) og `GameObject.AddComponent` (håndskrevet, `BindWorldOnly`) |
| Objektoppretting | Konstruktørene for `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overlastinger), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` og `RenderParams`. `new PhysicMaterial(...)` hadde tidligere en binding for rekvisitter gjennom kompatibilitetsklassen. I gjeldende spillbygg har den ingen binding. |
| Objektoppretting | Fabrikkmetodene `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures` og `Collider2D.CreateMesh` |
| Global tilstand | Alle settere i `RenderSettings` (tåke, omgivelseslys, skyboks, sol og refleksjoner) |
| Global tilstand | `Shader.SetGlobal*` |
| Global tilstand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Global tilstand | `Time.timeScale`, `Random.InitState` |
| Global tilstand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Global tilstand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Global tilstand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Global tilstand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkte gjengivelse | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` og metodene i `AddCommandBuffer` / `RemoveCommandBuffer`-familien |
| Direkte gjengivelse | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkte gjengivelse | `Texture2D.ReadPixels` |

Alle innholdstyper kan fortsatt lese disse egenskapene (for eksempel `RenderSettings.fogColor` eller `Time.timeScale`). Bare verdensskript kan skrive til dem.

## Tilgangskontroller

Hver generert funksjon slår opp håndtakene sine og kaller `CheckAccess` før den gjør noe i Unity.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Lenkeren har allerede avgjort hva skriptet kan kalle, så funksjonen trenger ikke lenger et argument for innholdstype. Kontrollen sjekker to ting.

| Kontroll | Verdier |
| --- | --- |
| Tilgangsområdet til hvert håndtak kallet bruker | `Self` (i ditt eget innhold), `ExternalContent` (alt annet i scenen, inkludert CVR-objekter) eller `None` (prefab-ressurser, aldri tilgjengelige) |
| Eier av skriptet som kjører | `Self` eller `Other` for rekvisitter, `Any` for verdener |

De genererte bindingsklassene bruker disse maskene.

| Medlemstype | Maske for tilgangsområde | Virkning |
| --- | --- | --- |
| Lesemetoder og skrivebeskyttede metoder | `Self` eller `ExternalContent` | Du kan lese alt i scenen bortsett fra prefab-ressurser, også spillere og spillets egne objekter. |
| Settere og metoder som endrer tilstand | `Self` | Du kan bare endre objekter i ditt eget innhold. Objekter som sendes inn som argumenter, blir også sjekket. |
| Statiske medlemmer | `Self` eller `Self` / `ExternalContent` | Målets tilgangsområde sendes inn som `Any`. Kontrollen av tilgangsområdet går derfor alltid gjennom, og bare eierkontrollen avgjør tilgangen. |

Alle genererte bindingsklasser bruker eiermasken `Any`. I dette spillbygget gjenkjenner `CVRScriptContext` bare `CVRSpawnable` (rekvisitt) og `CVRWorld` (verden). Et rotobjekt på en avatar får dermed eierkonteksten `None`, som avvises selv med eiermasken `Any`. Avatarskript blir derfor avvist i alle Unity-kall som kjører `CheckAccess`. Se [Tillatelser](../permissions.md).

Hvis tilgangen avvises, kastes `WasmAccessDeniedException` i gjesten med en melding som `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Alle bindinger kaster også `InvalidOperationException` hvis du kaller dem utenfor hovedtråden.

### Objekter fra strålekast og overlappsøk

`Physics.Raycast`, `OverlapSphere` og de andre spørringene kan returnere kolliderere som tilhører spillere, avatarer, andre rekvisitter og selve spillet. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` gir alle sceneobjekter som fortsatt finnes tilgangsområdet `Self` (i ditt innhold) eller `ExternalContent` (alt annet, inkludert objekter merket `ABI_INTERNAL_OBJECT`). I gjeldende spillbygg kan du derfor lese `transform`, `gameObject`, `parent` og `position` på en slik kolliderer. Enumtypen i spillet deklarerer også `GameInternal`, men ingen objekter får den verdien.

Kallet kaster unntak i tre tilfeller. Det skjer hvis håndtaket har tilgangsområdet `None` (en prefab-ressurs), hvis objektet er ødelagt etter at du fikk håndtaket (`WasmInvalidHandleException`, ugyldig håndtak), eller hvis du kaller en setter på objektet (krever tilgangsområdet `Self`). Sjekk `WasmUtils.GetScopeContext(obj)` før du går gjennom hierarkiet til et objekt du har truffet. Det koster lite og hjelper deg å unngå alle tre tilfellene. Se [Veiledning for rekvisittskript](../prop-scripting.md#raycasting-from-a-prop).

## Vaktklasser

Noen bindinger går gjennom vaktklasser før de kaller Unity. Klassene er `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` og `WasmScripting.WasmInputGate`. CCK har tilsvarende kopier i sitt eget `WasmScripting`-navnerom (Assembly-CSharp.dll).

| Vaktklasse | Regler |
| --- | --- |
| `WasmTextureGuards` | Teksturkonstruktører og `RenderTexture.GetTemporary` avviser dimensjoner over 16 384 og teksturer som tar mer enn 1 GiB. Forsøk på å opprette en tekstur uten initialisering (`createUninitialized: true`) kaster et unntak. Midlertidige teksturer som skriptet ikke frigjør, frigjøres når verdenen lastes ut. |
| `WasmShaderGuards` | `Shader.SetGlobal*` godtar bare en ID fra `Shader.PropertyToID` for et navn som begynner med `_CCK`, `_AudioTexture` eller `_Udon`. Globale verdier som skriptet setter, tilbakestilles når verdenen lastes ut. |
| `WasmGlobalStateGuards` | Tyngdekraftens størrelse må være endelig og kan høyst være 1 000. Skyggeavstanden holdes mellom 0 og 10 000 og kaskadegrensene mellom 0 og 1. Lag- og områdeindekser må ligge mellom 0 og 31. Klassen holder oversikt over NavMesh-data, forbindelser og agentinnstillinger som skriptene legger til. `RemoveSettings` fjerner bare innstillinger som ble opprettet i denne verdenen. |
| `WasmEngineGuards` | Ved skriving til `Light.cullingMask` fjernes lag 13 til 15 (maske `57344`). `AudioClip.Create` krever 1 til 8 kanaler, 1 000 til 192 000 Hz og høyst 48 000 000 lydprøver totalt. `AudioSource.PlayClipAtPoint` og `GameObject.AddComponent<AudioSource>` sender lyden til verdens lydmiksergruppe. `Destroy` fjerner også objektet fra innholdets oppryddingsliste. |
| `WasmInputGate` | Lesing fra `Input` gir `0`, `false` eller en tom streng når CVR blokkerer inndata, for eksempel når en meny har fokus. |

Når verdenen lastes ut, tilbakestiller `WasmGlobalStateGuards.RestoreAll` den globale tilstanden. Den setter `Time.timeScale = 1` og tyngdekraften tilbake til `(0, -9.81, 0)`, gjenoppretter alle 2D-lagkollisjonsmasker, skyggeavstanden og kaskadegrensene og rydder opp i shadere, teksturer og NavMesh som beskrevet ovenfor.

## Kompatibilitetsimporter

Eldre spillbygg registrerte `Legacy2022Links.Register` på slutten av både `RegisterWorld` og `RegisterProp`, med tillatelse til å overstyre eksisterende bindinger i lenkeren. Klassen definerte rundt 130 importnavn fra den eldre bindingsklassen for Unity 2022, slik at moduler som var bygd mot de tidligere bindingene, fortsatt kunne lenkes. Det gjaldt `PhysicMaterial_*`-navnene (Unity 6 kaller typen `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, eldre medlemmer i `Physics2D` og `Rigidbody2D` og flere medlemmer i `TMP_Text`. Klassen fantes bare i spillet.

Bygget fra public-scripting som denne veiledningen følger, registrerer den ikke lenger. Bygget fra public-nightly gjør det fortsatt. WASM-modulen i CCK importerer fremdeles disse navnene, så spillet fyller inn tomme stubber. Skript som bruker en slik import, kompileres og lastes inn. Kallet gjør ingenting og returnerer en standardverdi. [API-er som ikke er tilgjengelige](not-exposed.md#unity-2022-names-the-game-no-longer-binds) viser importene og hva du kan bruke i stedet.

## Relatert

[Bindingsoversikten](bindings-surface.mdx) viser alle typer med bindinger og merker dem som bare er tilgjengelige i verdener. [API-er som ikke er tilgjengelige](not-exposed.md) dekker det som mangler bindinger. [Tillatelser](../permissions.md) forklarer reglene for tilgangsområde og eier, og [Vertsfunksjoner i CVR](cvr-bindings.md) dokumenterer importmodulen `CVR`.
