---
title: Bindinger for UnityEngine og TMPro
description: Generering og navngiving av bindinger, API-er forbeholdt verdensskript og begrensninger fra tilgangskontroller og vaktklasser.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Når et skript kaller Unity-API-et, går kallet via bindingsklassen som er generert for typen. Hver type med bindinger har én `<Type>Links`-klasse, der metodene `BindWorld` og `BindProp` registrerer bindingene i hver sin lenker. Verdensskript har rundt 6 970 Unity-funksjoner til rådighet, mens avatar- og propskript har rundt 6 640, fordi bare verdensskript får bindingene for objektoppretting, global tilstand, GPU-beregninger og direkte gjengivelse. Bindingen kontrollerer tilgangsområdet ved hvert kall, og kall med større risiko går i tillegg via vaktklasser som justerer verdier til tillatte grenser eller avviser dem.

Denne siden beskriver hvordan bindingene fungerer. [Bindingsoversikten](bindings-surface.mdx) har den fullstendige listen over typer med bindinger.

## Plassering av bindingsklassene [#where-the-binders-live]

| Plassering | Navnerom (alle i `Assembly-CSharp.dll`) | Innhold |
| --- | --- | --- |
| CCK og spillet | `WasmScripting.Bindings.<Namespace>` (for eksempel `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Én generert bindingsklasse per type |
| CCK og spillet | `WasmScripting.Bindings.Manual` | De håndskrevne bindingsklassene `DebugLinks`, `ObjectLinks`, `GameObjectLinks` og `GraphicsBufferLinks` |
| CCK og spillet | `WasmScripting` | Vaktklasser |
| Bare i spillet, public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Importer for kompatibilitet med Unity 2022, som spillbuilden fra public-scripting ikke registrerer |

`WasmScripting.Bindings.RegisterBindings` kaller hver bindingsklasse og er merket som automatisk generert i filhodet. CCK har en egen kopi for å kunne kjøre skript i testmodus i Unity-editoren, mens klienten bruker kopien i spillet.

## Importmoduler og navn [#import-modules-and-names]

Hver WASM-importmodul for Unity-bindinger har samme navn som det tilsvarende .NET-navnerommet.

| Importmodul | Antall funksjoner i verdenslenkeren |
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

Tabellen teller de genererte funksjonene i spillbuilden. De håndskrevne bindingsklassene legger til noen få utover dette (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, ...).

Funksjonene får navn på formen `<Type>_<kind>_<Member>_<overload>`.

| Medlemstype | Eksempel | Betydning |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Lesemetode som henter verdien til en egenskap |
| `set` | `Transform_set_position_1` | Setter som endrer verdien til en egenskap |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Metode, med et tall til slutt som angir hvilken overlastet variant det er |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Konstruktør |

For nestede typer skiller en understrek typenavnene fra hverandre i typedelen av importnavnet (`ParticleSystem_MainModule_get_duration_1`). CCK laster ned gjestens kjøremiljø (modul 0.0.86), som gir tilgang til importene gjennom det vanlige Unity-API-et, så du slipper å skrive importnavnene selv.

## Verdenslenkeren og proplenkeren [#two-linkers]

`BindingManager` oppretter begge lenkerne én gang per økt.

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

`BindProp` kaller bare `RegisterBindings.RegisterProp` og de felles håndskrevne bindingsklassene. Verdener lenkes mot `WasmManager.WorldLinker`, mens både avatarer og propper lenkes mot `WasmManager.PropLinker` (`WasmScriptingBridge`). Avatarer har ingen egen lenker, så avatarskript får nøyaktig de samme bindingene som propskript.

Innlastingen går gjennom selv om lenkeren mangler en funksjon. Før instansiering gir `WasmVM` hver import uten binding en stub som nullstiller resultatet. Når et propskript kaller en funksjon som er forbeholdt verdener, får skriptet derfor `0`, `false`, en nullstilt struktur eller en tom streng uten at kallet kaster et unntak. For objektresultater får skriptet håndtaket `0`. Siden bare `-1` betyr null, pakker modulen inn håndtaket som et objekt, selv om det ikke er objektet skriptet ba om. Sjekk innholdstypen før du baserer felles kode på et kall som er forbeholdt verdener, hvis koden også kan kjøre i en prop.

## Typer forbeholdt verdensskript [#world-only-types]

Sju bindingsklasser har en tom `BindProp`-metode. Det er klassene for `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` og `AvatarBuilder`. De håndskrevne bindingene for `GraphicsBuffer.SetData` og `GetData` er også forbeholdt verdensskript. I eldre builds fikk propskript tilgang til to medlemmer gjennom kompatibilitetsklassen for Unity 2022. Det gjaldt varianten av `Graphics.DrawMeshInstanced` med tolv argumenter (der de tre siste er `Camera`, `LightProbeUsage` og `LightProbeProxyVolume`) og `RenderParams.lightProbeProxyVolume`. Siden gjeldende spillbuild ikke lenger registrerer kompatibilitetsklassen, mangler begge disse importene binding, og alle `Graphics`-kall fra propskript går til stubber.

## Medlemmer forbeholdt verdensskript [#world-only-members]

Proplenkeren utelater også enkelte medlemmer i de felles bindingsklassene. De gjelder objektoppretting, global tilstand og direkte gjengivelse.

| Gruppe | Medlemmer |
| --- | --- |
| Objektoppretting | `Object.Instantiate` (alle fire overlastede varianter) og `GameObject.AddComponent` (håndskrevet binding, `BindWorldOnly`) |
| Objektoppretting | Konstruktørene for `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overlastede varianter), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` og `RenderParams`. Propper kunne tidligere bruke `new PhysicMaterial(...)` gjennom kompatibilitetsklassen, men i gjeldende spillbuild har ingen innholdstyper denne bindingen. |
| Objektoppretting | Fabrikkmetodene `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` / `ReleaseTemporary`, `Texture2D.PackTextures` og `Collider2D.CreateMesh` |
| Global tilstand | Samtlige settere i `RenderSettings` (tåke, omgivelseslys, skyboks, sol og refleksjoner) |
| Global tilstand | `Shader.SetGlobal*` |
| Global tilstand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Global tilstand | `Time.timeScale`, `Random.InitState` |
| Global tilstand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Global tilstand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Global tilstand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Global tilstand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Direkte gjengivelse | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` og metodene i samme gruppe som `AddCommandBuffer` og `RemoveCommandBuffer` |
| Direkte gjengivelse | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Direkte gjengivelse | `Texture2D.ReadPixels` |

Skript for alle innholdstyper kan fortsatt lese disse egenskapene (for eksempel `RenderSettings.fogColor` eller `Time.timeScale`), mens bare verdensskript kan skrive til dem.

## Tilgangskontroller [#access-checks]

Før en generert funksjon gjør noe i Unity, slår den opp håndtakene den bruker, og kaller `CheckAccess`.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Siden lenkeren allerede har avgjort hvilke funksjoner skriptet kan kalle, trenger funksjonen ikke lenger å få innholdstypen som argument. Tilgangskontrollen vurderer tilgangsområde og eierskap.

| Kontroll | Verdier |
| --- | --- |
| Tilgangsområdet for hvert håndtak i kallet | `Self` (skriptets eget innhold), `ExternalContent` (alt annet i scenen, også CVR-objekter) eller `None` (prefab-ressurser, som aldri er tilgjengelige) |
| Eier av skriptet som gjør kallet | `Self` eller `Other` for propper, `Any` for verdener |

Masken for tilgangsområdet avhenger av hva slags medlem skriptet bruker.

| Medlemstype | Maske for tilgangsområde | Virkning |
| --- | --- | --- |
| Lesemetoder for egenskaper og andre metoder som bare leser | `Self` eller `ExternalContent` | Skriptet kan lese alt i scenen, også spillere og spillets egne objekter, med unntak av prefab-ressurser. |
| Settere og metoder som endrer tilstand | `Self` | Skriptet kan bare endre objekter i sitt eget innhold, og bindingen kontrollerer også objektene skriptet sender inn som argumenter. |
| Statiske medlemmer | `Self` eller `Self` / `ExternalContent` | Bindingen sender inn `Any` som målets tilgangsområde, slik at sjekken av tilgangsområdet alltid går gjennom og bare eierkontrollen avgjør om kallet får tilgang. |

Alle genererte bindingsklasser bruker eiermasken `Any`. I gjeldende spillbuild gjenkjenner `CVRScriptContext` imidlertid bare `CVRSpawnable` (prop) og `CVRWorld` (verden), så avatarens rotobjekt får eierkonteksten `None`. Selv med eiermasken `Any` fører den eierkonteksten til at alle Unity-kall fra avatarskript avvises når bindingen kjører `CheckAccess`. Se [Tillatelser](../permissions.md).

Når tilgangskontrollen avviser et kall, kaster bindingen `WasmAccessDeniedException` i gjesten med en melding som `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Kall utenfor hovedtråden får alle bindinger til å kaste `InvalidOperationException`.

### Objekter fra raycasts og overlappsøk [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` og andre fysikkspørringer kan returnere collidere som tilhører spillere, avatarer, andre propper eller selve spillet. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` gir hvert sceneobjekt som fortsatt finnes, tilgangsområdet `Self` (skriptets eget innhold) eller `ExternalContent` (alt annet, også objekter merket `ABI_INTERNAL_OBJECT`). I gjeldende spillbuild går tilgangskontrollen derfor gjennom når skriptet leser `transform`, `gameObject`, `parent` eller `position` på en slik collider. Spillets enum inneholder også `GameInternal`, men ingen objekter får den verdien.

Kallet kaster et unntak i tre tilfeller. Håndtaket kan ha tilgangsområdet `None` fordi det viser til en prefab-ressurs, objektet kan være destruert siden skriptet fikk håndtaket (`WasmInvalidHandleException`, håndtaket er ikke lenger gyldig), eller skriptet kan ha kalt en setter uten tilgangsområdet `Self`. Sjekk `WasmUtils.GetScopeContext(obj)` før du går gjennom hierarkiet til objektet som ble truffet. Det koster lite og kan spare skriptet for alle tre feilene. Se [Veiledning for propskript](../prop-scripting.md#raycasting-from-a-prop).

## Vaktklasser [#guards]

Noen bindinger går via vaktklassene `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` og `WasmScripting.WasmInputGate` før de kaller Unity. CCK har tilsvarende klasser i sitt eget navnerom `WasmScripting` (Assembly-CSharp.dll).

| Vaktklasse | Regler |
| --- | --- |
| `WasmTextureGuards` | Teksturkonstruktører og `RenderTexture.GetTemporary` avviser teksturer med en dimensjon over 16 384 eller en størrelse over 1 GiB. Et kall som prøver å opprette en tekstur uten å initialisere den (`createUninitialized: true`), kaster et unntak. Spillet frigjør gjenværende midlertidige teksturer når det laster ut verdenen. |
| `WasmShaderGuards` | `Shader.SetGlobal*` godtar bare en ID fra `Shader.PropertyToID` dersom navnet begynner med `_CCK`, `_AudioTexture` eller `_Udon`. Når spillet laster ut verdenen, tilbakestiller det de globale verdiene skriptene har satt. |
| `WasmGlobalStateGuards` | Størrelsen på tyngdekraften må være endelig og kan være høyst 1 000. Klassen begrenser skyggeavstanden til intervallet fra 0 til 10 000 og kaskadegrensene til intervallet fra 0 til 1. Lag- og områdeindekser må ligge fra 0 til 31. Klassen holder oversikt over NavMesh-data, forbindelser og agentinnstillinger som skriptene legger til, slik at `RemoveSettings` bare fjerner innstillinger som er opprettet i denne verdenen. |
| `WasmEngineGuards` | Når et skript skriver til `Light.cullingMask`, fjerner vaktklassen lag 13 til 15 fra masken (maske `57344`). `AudioClip.Create` krever 1 til 8 kanaler, en samplingsfrekvens fra 1 000 til 192 000 Hz og høyst 48 000 000 lydprøver til sammen. `AudioSource.PlayClipAtPoint` og `GameObject.AddComponent<AudioSource>` leder lyden til lydmiksergruppen for verdenen. `Destroy` fjerner i tillegg objektet fra innholdets oppryddingsliste. |
| `WasmInputGate` | Når CVR blokkerer inndata, for eksempel fordi en meny har fokus, returnerer lesekall mot `Input` verdien `0`, `false` eller en tom streng. |

Når spillet laster ut verdenen, tilbakestiller `WasmGlobalStateGuards.RestoreAll` den globale tilstanden. Metoden setter `Time.timeScale = 1` og gir tyngdekraften verdien `(0, -9.81, 0)` igjen. Den gjenoppretter også kollisjonsmaskene for alle 2D-lag, skyggeavstanden og kaskadegrensene og rydder opp i shadere, teksturer og NavMesh som beskrevet ovenfor.

## Kompatibilitetsimporter [#compatibility-imports]

Eldre spillbuilds registrerte `Legacy2022Links.Register` til slutt i både `RegisterWorld` og `RegisterProp`, slik at kompatibilitetsbindingene kunne overstyre eksisterende bindinger i lenkerne. Klassen definerte rundt 130 importnavn fra bindingsklassen for Unity 2022 for at moduler bygd mot de eldre bindingene fortsatt skulle kunne lenkes. Det omfattet navnene på formen `PhysicMaterial_*` (typen heter `PhysicsMaterial` i Unity 6), `OffMeshLink_*` og `NavMeshLinkInstance_*`, i tillegg til eldre medlemmer i `Physics2D` og `Rigidbody2D` og flere medlemmer i `TMP_Text`. Kompatibilitetsklassen fulgte bare med spillet.

Spillbuilden fra public-scripting som dokumenteres her, registrerer ikke lenger klassen, mens builden fra public-nightly fortsatt gjør det. CCKs WASM-modul importerer fremdeles disse navnene, så spillet setter inn tomme stubber. Et skript som bruker en slik import, kan derfor kompileres og lastes inn, men kallet returnerer bare en standardverdi uten å gjøre noe. [API-er som ikke er tilgjengelige](not-exposed.md#unity-2022-names-the-game-no-longer-binds) viser hvilke importer det gjelder, og hva du kan bruke i stedet.

## Relaterte sider [#related]

[Bindingsoversikten](bindings-surface.mdx) viser alle typer med bindinger og markerer dem som er forbeholdt verdener. [API-er som ikke er tilgjengelige](not-exposed.md) viser hvilke bindinger som mangler. [Tillatelser](../permissions.md) beskriver de fullstendige reglene for tilgangsområde og eierskap, og [Vertsfunksjoner i CVR](cvr-bindings.md) dokumenterer importmodulen `CVR`.
