---
title: Beschikbare UnityEngine-API
description: De generatie en naamgeving van Unity- en TMPro-bindings, de extra mogelijkheden voor wereldscripts en de grenzen die toegangscontroles en beveiligingsklassen stellen.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Een aanroep op een Unity-type loopt via een gegenereerde bindingklasse. Voor elk type met bindings is er één klasse `<Type>Links` met de methoden `BindWorld` en `BindProp`, die de bindings in twee afzonderlijke linkers registreren. Wereldscripts beschikken over ongeveer 6.970 Unity-functies, tegenover ongeveer 6.640 voor avatar- en propscripts. Het verschil zit in het aanmaken van objecten, het wijzigen van de globale toestand, GPU-berekeningen en rechtstreeks renderen. Die mogelijkheden zijn voorbehouden aan wereldscripts. Bij elke aanroep controleert de binding de scope. Aanroepen met een hoger risico lopen bovendien via beveiligingsklassen die waarden begrenzen of weigeren.

Het volledige typenoverzicht staat in [Beschikbare bindings](bindings-surface.mdx). Hieronder staat hoe die bindings werken.

## Bindingklassen in de CCK en het spel [#where-the-binders-live]

| Beschikbaar in | Naamruimte (in `Assembly-CSharp.dll`) | Inhoud |
| --- | --- | --- |
| CCK en spel | `WasmScripting.Bindings.<Namespace>` (bijvoorbeeld `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Eén automatisch gegenereerde bindingklasse per type |
| CCK en spel | `WasmScripting.Bindings.Manual` | De handgeschreven klassen `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK en spel | `WasmScripting` | Klassen voor beveiligingscontroles |
| Alleen in het spel op public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Imports voor compatibiliteit met Unity 2022 die de build op public-scripting niet registreert. |

`WasmScripting.Bindings.RegisterBindings` roept alle bindingklassen aan. Bovenaan het bestand staat dat het automatisch is gegenereerd. De kopie van de CCK maakt het mogelijk om scripts in de testmodus van de Unity-editor uit te voeren, terwijl de client de kopie uit het spel gebruikt.

## Importmodules en functienamen [#import-modules-and-names]

De definitie van elke Unity-binding staat in een WASM-importmodule die de naam van de bijbehorende .NET-naamruimte draagt.

| Importmodule | Aantal functies in de wereldlinker |
| --- | --- |
| `UnityEngine` | Ongeveer 5.110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

De aantallen slaan alleen op de gegenereerde functies in de build van het spel. Daarbovenop komen nog enkele functies uit handgeschreven bindingklassen (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, enzovoort).

De naam van een functie is opgebouwd als `<Type>_<kind>_<Member>_<overload>`.

| Soort | Voorbeeld | Betekenis |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Getter voor een eigenschap |
| `set` | `Transform_set_position_1` | Setter voor een eigenschap |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Methode waarvan het achtervoegsel de overload aangeeft |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Constructor |

Bij geneste typen staat er een underscore tussen de typenamen (`ParticleSystem_MainModule_get_duration_1`). De gastruntime die de CCK downloadt (module 0.0.86), biedt de functies aan via de gewone Unity-API. Daardoor komen deze importnamen niet rechtstreeks in scripts voor.

## Wereldlinker en proplinker [#two-linkers]

`BindingManager` stelt de twee linkers eenmaal per sessie samen.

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

`BindProp` beperkt zich tot `RegisterBindings.RegisterProp` en de gedeelde handgeschreven bindingklassen. Werelden gebruiken `WasmManager.WorldLinker`, terwijl avatars en props allebei `WasmManager.PropLinker` gebruiken. Die keuze wordt gemaakt in `WasmScriptingBridge`. Avatars hebben geen afzonderlijke set bindings, waardoor avatarscripts precies dezelfde API zien als propscripts.

Een functie zonder definitie in de linker veroorzaakt bij het laden geen fout, omdat `WasmVM` vóór het maken van een module-instantie voor elke import zonder binding een stub met nulwaarden invult. Roept een propscript een functie aan die alleen voor werelden beschikbaar is, dan volgt er geen uitzondering. Het script krijgt `0`, `false`, een struct met nulwaarden of een lege tekenreeks terug. Bij een objectresultaat geeft de stub handle `0` terug. Omdat alleen `-1` null betekent, verpakt de module de handle als een object dat niet null is, maar evenmin overeenkomt met het gevraagde object. Controleer het contenttype voordat gedeelde code die ook in props kan draaien, een aanroep gebruikt die alleen in werelden werkt.

## Typen voor wereldscripts [#world-only-types]

Voor zeven typen is `BindProp` leeg. Het gaat om `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` en `AvatarBuilder`. De handgeschreven methoden `GraphicsBuffer.SetData` en `GetData` zijn eveneens voorbehouden aan werelden. Via de bindingklasse voor compatibiliteit met Unity 2022 waren twee API-elementen in oudere builds nog wel beschikbaar voor props. Het ging om de overload van `Graphics.DrawMeshInstanced` met twaalf argumenten (de laatste drie zijn `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) en om `RenderParams.lightProbeProxyVolume`. Doordat de huidige build die bindingklasse niet meer registreert, hebben beide API-elementen voor props geen binding meer en komt elke `Graphics`-aanroep vanuit een prop bij een stub uit.

## API-elementen voor wereldscripts [#world-only-members]

Ook gedeelde bindingklassen bevatten API-elementen die buiten de proplinker blijven. Die dienen om objecten aan te maken, de globale toestand te wijzigen of rechtstreeks te renderen.

| Groep | API-elementen |
| --- | --- |
| Objecten aanmaken | `Object.Instantiate` (alle vier de overloads) en `GameObject.AddComponent` (handgeschreven bindings in `BindWorldOnly`) |
| Objecten aanmaken | Constructors voor `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overloads), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer` en `RenderParams`. De compatibiliteitsklasse maakte `new PhysicMaterial(...)` eerder beschikbaar voor props. In de huidige build heeft die aanroep in geen enkele context een binding. |
| Objecten aanmaken | Factorymethoden `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` en `ReleaseTemporary`, `Texture2D.PackTextures` en `Collider2D.CreateMesh` |
| Globale toestand | Alle setters van `RenderSettings` (voor mist, omgevingslicht, skybox, zon en reflecties) |
| Globale toestand | `Shader.SetGlobal*` |
| Globale toestand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Globale toestand | `Time.timeScale`, `Random.InitState` |
| Globale toestand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Globale toestand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Globale toestand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Globale toestand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Rechtstreeks renderen | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` en de groep methoden rond `AddCommandBuffer` en `RemoveCommandBuffer` |
| Rechtstreeks renderen | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Rechtstreeks renderen | `Texture2D.ReadPixels` |

Scripts kunnen deze eigenschappen, zoals `RenderSettings.fogColor` of `Time.timeScale`, vanuit elk contenttype nog steeds uitlezen. Alleen wereldscripts kunnen ze wijzigen.

## Toegangscontroles [#access-checks]

Voordat een gegenereerde functie Unity aanspreekt, zoekt die de objecten bij de handles op en roept die `CheckAccess` aan.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

De controle heeft geen argument voor het contenttype meer, omdat de linker al bepaalt welke functies het script kan aanroepen. De tabel geeft aan welke twee gegevens de controle gebruikt.

| Onderdeel van de controle | Mogelijke waarden |
| --- | --- |
| Scope van elke handle die bij de aanroep betrokken is | `Self` (binnen de eigen content van het script), `ExternalContent` (de rest van de scène, inclusief CVR-objecten) of `None` (prefabassets, die nooit toegankelijk zijn) |
| Eigenaarscontext van het actieve script | `Self` of `Other` voor props, `Any` voor werelden |

Welke scopemaskers de gegenereerde bindingklassen gebruiken, hangt af van het soort API-element.

| Soort API-element | Scopemasker | Effect |
| --- | --- | --- |
| Getters en methoden die alleen lezen | `Self` of `ExternalContent` | Het script kan alles in de scène uitlezen, inclusief spelers en objecten van het spel zelf. Prefabassets zijn uitgesloten. |
| Setters en methoden die de toestand wijzigen | `Self` | Het script kan alleen objecten binnen de eigen content wijzigen. De binding controleert ook objecten die als argument meekomen. |
| Statische API-elementen | `Self` of `Self` / `ExternalContent` | De binding geeft `Any` door als scope van het doelobject, waardoor de scopecontrole altijd slaagt en alleen de eigenaarscontrole van belang is. |

Elke gegenereerde bindingklasse gebruikt `Any` als eigenaarsmasker. Omdat `CVRScriptContext` in deze build alleen `CVRSpawnable` (prop) en `CVRWorld` (wereld) herkent, krijgt het hoofdobject van een avatar eigenaarscontext `None`. Die voldoet zelfs niet aan het masker `Any`, waardoor elke Unity-aanroep van een avatarscript die `CheckAccess` uitvoert, wordt geweigerd. Zie [Rechten](../permissions.md).

Een mislukte controle leidt in de gastmodule tot een `WasmAccessDeniedException` met een melding zoals `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Daarnaast leidt een aanroep buiten de hoofdthread bij elke binding tot een `InvalidOperationException`.

### Objecten uit raycasts en overlaptests [#objects-returned-by-raycasts-and-overlaps]

De fysicaquery’s `Physics.Raycast`, `OverlapSphere` en soortgelijke functies kunnen colliders teruggeven van spelers, avatars, andere props en objecten van het spel zelf. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` kent aan elk actief scèneobject scope `Self` toe als het binnen de eigen content valt en `ExternalContent` in alle andere gevallen, ook bij objecten met de tag `ABI_INTERNAL_OBJECT`. Daarom slaagt de controle in de huidige build bij het uitlezen van `transform`, `gameObject`, `parent` of `position` van zo’n collider. De enum van het spel bevat ook `GameInternal`, maar het spel kent die waarde nergens toe.

Een aanroep leidt tot een uitzondering als de handle scope `None` heeft (een prefabasset), als het object na uitgifte van de handle is vernietigd (`WasmInvalidHandleException`, omdat de handle niet meer geldig is) of als het script een setter op het object aanroept (daarvoor is scope `Self` vereist). Controleer de scope met `WasmUtils.GetScopeContext(obj)` voordat het script de hiërarchie van een geraakt object doorloopt. Daarmee zijn deze drie gevallen met weinig overhead af te vangen. Zie [Handleiding voor propscripts](../prop-scripting.md#raycasting-from-a-prop).

## Beveiligingscontroles [#guards]

Sommige bindings laten een beveiligingsklasse de aanroep afhandelen in plaats van Unity rechtstreeks aan te roepen. Het gaat om `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` en `WasmScripting.WasmInputGate`. Bijbehorende kopieën staan in de naamruimte `WasmScripting` van de CCK (Assembly-CSharp.dll).

| Beveiligingsklasse | Regels en gevolgen |
| --- | --- |
| `WasmTextureGuards` | Textuurconstructors en `RenderTexture.GetTemporary` weigeren texturen met een afmeting groter dan 16384 of een omvang van meer dan 1 GiB. Een aanroep die een textuur zonder initialisatie probeert aan te maken (`createUninitialized: true`), leidt tot een uitzondering. Tijdelijke texturen die een script niet vrijgeeft, worden vrijgegeven bij het ontladen van de wereld. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepteert alleen een door `Shader.PropertyToID` gegeven ID voor een naam die begint met `_CCK`, `_AudioTexture` of `_Udon`. Bij het ontladen van de wereld krijgen gewijzigde globale shadereigenschappen hun eerdere waarden terug. |
| `WasmGlobalStateGuards` | De zwaartekracht moet een eindige grootte hebben van maximaal 1000. De klasse begrenst de schaduwafstand tot het bereik 0 tot en met 10000 en de grenzen tussen schaduwcascades tot 0 tot en met 1. Indices voor lagen en gebieden moeten tussen 0 en 31 liggen, inclusief beide waarden. De klasse houdt bij welke NavMesh-gegevens, links en agentinstellingen scripts toevoegen, zodat `RemoveSettings` alleen instellingen verwijdert die de huidige wereld heeft aangemaakt. |
| `WasmEngineGuards` | Bij het instellen van `Light.cullingMask` verwijdert de klasse lagen 13 tot en met 15 uit de waarde (masker `57344`). Voor `AudioClip.Create` gelden 1 tot en met 8 kanalen, 1000 tot en met 192000 Hz en hoogstens 48.000.000 samples in totaal. `AudioSource.PlayClipAtPoint` en `GameObject.AddComponent<AudioSource>` leiden de audio naar de audiomixergroep van de wereld. `Destroy` haalt het object ook van de lijst met objecten die bij het opruimen van de content worden verwijderd. |
| `WasmInputGate` | Uitlezen via `Input` geeft `0`, `false` of een lege tekenreeks terug zolang CVR invoer blokkeert, bijvoorbeeld wanneer een menu de focus heeft. |

Bij het ontladen van de wereld herstelt `WasmGlobalStateGuards.RestoreAll` de globale toestand. Daarbij geldt `Time.timeScale = 1`, keert de zwaartekracht terug naar `(0, -9.81, 0)` en worden alle 2D-laagmaskers voor botsingen, de schaduwafstand en de schaduwcascades hersteld. Ook vindt de hierboven beschreven opruiming van shaders, texturen en NavMesh-gegevens plaats.

## Compatibiliteitsimports [#compatibility-imports]

Eerdere builds registreerden `Legacy2022Links.Register` aan het eind van zowel `RegisterWorld` als `RegisterProp`. De linker stond daarbij toe dat een nieuwe definitie een bestaande definitie met dezelfde naam overschreef. De klasse maakte ongeveer 130 importnamen uit de oude bindingklasse voor Unity 2022 beschikbaar om modules die tegen de vorige API waren gebouwd te blijven linken. Daaronder vielen de namen `PhysicMaterial_*` (het type heet in Unity 6 `PhysicsMaterial`), `OffMeshLink_*` en `NavMeshLinkInstance_*`, oudere API-elementen van `Physics2D` en `Rigidbody2D`, en enkele API-elementen van `TMP_Text`. Deze bindingklasse heeft alleen in het spel bestaan en maakte nooit deel uit van de CCK.

De build op public-scripting waarop deze wiki zich baseert, registreert de klasse niet meer. De build op public-nightly doet dat nog wel. Omdat de WASM-module van de CCK die namen nog importeert, vult het spel ontbrekende definities in met lege stubs. Een script dat zo’n import gebruikt, compileert en laadt, maar de aanroep heeft geen effect en geeft een standaardwaarde terug. [Niet beschikbaar](not-exposed.md#unity-2022-names-the-game-no-longer-binds) vermeldt de betreffende imports en hun vervangers.

## Verwante onderwerpen [#related]

[Beschikbare bindings](bindings-surface.mdx) geeft alle typen met bindings en markeert de typen die alleen voor werelden beschikbaar zijn. [Niet beschikbaar](not-exposed.md) behandelt de API zonder binding. Onder [Rechten](../permissions.md) staan de regels voor scope en eigenaarscontext. [CVR-hostfuncties](cvr-bindings.md) beschrijft de importmodule `CVR`.
