---
title: Beschikbare UnityEngine-API
description: Hoe het spel Unity- en TMPro-bindings genereert en benoemt, welke bindings alleen voor wereldscripts beschikbaar zijn en hoe toegangscontroles en beveiligingsklassen ze begrenzen.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

Als je script een Unity-type gebruikt, loopt de aanroep via een gegenereerde bindingklasse. Elk gebonden type heeft één klasse `<Type>Links` met de methoden `BindWorld` en `BindProp` voor registratie in twee aparte linkers. Wereldscripts krijgen ongeveer 6.970 Unity-functies en avatar- en propscripts ongeveer 6.640. Alleen wereldscripts kunnen objecten aanmaken, de globale toestand wijzigen, berekeningen op de GPU uitvoeren en rechtstreeks renderen. Bij elke aanroep wordt de scope gecontroleerd. Aanroepen met extra risico lopen ook via beveiligingsklassen die waarden begrenzen of weigeren.

In [Beschikbare bindings](bindings-surface.mdx) staan alle gebonden typen. Op deze pagina lees je hoe de bindings werken.

## Waar de bindingklassen staan

| Waar | Naamruimte (allemaal in `Assembly-CSharp.dll`) | Inhoud |
| --- | --- | --- |
| CCK en spel | `WasmScripting.Bindings.<Namespace>` (bijvoorbeeld `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | Eén gegenereerde bindingklasse per type |
| CCK en spel | `WasmScripting.Bindings.Manual` | Handgeschreven klassen `DebugLinks`, `ObjectLinks`, `GameObjectLinks`, `GraphicsBufferLinks` |
| CCK en spel | `WasmScripting` | Beveiligingsklassen |
| Alleen in het spel, op public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Imports voor compatibiliteit met Unity 2022. De build van public-scripting registreert ze niet. |

`WasmScripting.Bindings.RegisterBindings` roept elke bindingklasse aan. Bovenaan het bestand staat dat het automatisch is gegenereerd. De CCK heeft een eigen kopie om scripts in de testmodus van de Unity-editor uit te voeren. De client gebruikt de kopie van het spel.

## Importmodules en namen

Unity-bindings zijn gedefinieerd in WASM-importmodules die naar hun .NET-naamruimte zijn vernoemd.

| Importmodule | Functies (wereldlinker) |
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

Deze aantallen gaan over de gegenereerde functies in de build van het spel. De handgeschreven bindingklassen voegen er nog een paar toe (`Debug_fn_Log_1`, `Object_fn_Instantiate_1`, enzovoort).

Functienamen volgen het patroon `<Type>_<kind>_<Member>_<overload>`.

| Soort | Voorbeeld | Betekenis |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | Getter van een eigenschap |
| `set` | `Transform_set_position_1` | Setter van een eigenschap |
| `fn` | `Transform_fn_Find_1`, `RenderTexture_fn_GetTemporary_3` | Methode. Het achtervoegsel geeft het nummer van de overload aan. |
| `ctor` | `GameObject_ctor_1`, `Material_ctor_2` | Constructor |

Geneste typen krijgen een underscore in het typedeel (`ParticleSystem_MainModule_get_duration_1`). Je hoeft deze namen nooit zelf te schrijven. De gastruntime die de CCK downloadt (module 0.0.86) verpakt de functies in de gebruikelijke Unity-API.

## Twee linkers

`BindingManager` maakt de linkers één keer per sessie aan.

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

`BindProp` roept alleen `RegisterBindings.RegisterProp` en de gedeelde handgeschreven bindingklassen aan. Wereldcontent gebruikt `WasmManager.WorldLinker`. Avatars en props gebruiken allebei `WasmManager.PropLinker` (`WasmScriptingBridge`). Daardoor heeft een avatarscript precies dezelfde bindings tot zijn beschikking als een propscript.

Een functie die in de linker ontbreekt levert tijdens het laden geen fout op. Voordat `WasmVM` de module instantieert, vult die elke ontbrekende import in met een stub die nullen teruggeeft. Als een propscript een functie aanroept die alleen voor werelden beschikbaar is, krijgt het `0`, `false`, een struct met nulwaarden of een lege tekenreeks terug. De aanroep gooit geen uitzondering. Voor een object geeft de stub handle `0` terug. Omdat alleen `-1` null betekent, maakt de module daar een objectwrapper van die niet null is, maar ook niet het gevraagde object oplevert. Kan gedeelde code ook in een prop draaien, controleer dan het contenttype voordat je vertrouwt op een aanroep die alleen in werelden werkt.

## Typen die alleen voor werelden beschikbaar zijn

De zeven bindingklassen met een lege `BindProp` zijn die van `Input`, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams` en `AvatarBuilder`. Ook de handgeschreven methoden `GraphicsBuffer.SetData` en `GetData` zijn alleen voor werelden beschikbaar. Oudere builds maakten twee leden alsnog beschikbaar voor props via de bindingklasse voor compatibiliteit met Unity 2022. Het ging om de overload van `Graphics.DrawMeshInstanced` met twaalf argumenten (die eindigt op `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`) en om `RenderParams.lightProbeProxyVolume`. De huidige build registreert die bindingklasse niet meer. Beide leden hebben nu geen binding en elke `Graphics`-aanroep in een prop komt uit op een stub.

## Leden die alleen voor werelden beschikbaar zijn

Ook in gedeelde bindingklassen ontbreken sommige leden in de proplinker. Het gaat om het aanmaken van objecten, de globale toestand en rechtstreeks renderen.

| Groep | Leden |
| --- | --- |
| Objecten aanmaken | `Object.Instantiate` (alle vier overloads) en `GameObject.AddComponent` (handgeschreven, `BindWorldOnly`) |
| Objecten aanmaken | Constructors van `GameObject`, `Material`, `Mesh`, `Texture2D` (alle overloads), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`. `new PhysicMaterial(...)` had voor props een binding via de compatibiliteitsklasse. In de huidige build heeft dit lid nergens meer een binding. |
| Objecten aanmaken | Factorymethoden zoals `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` en `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| Globale toestand | Alle setters van `RenderSettings` (mist, omgevingslicht, skybox, zon, reflecties) |
| Globale toestand | `Shader.SetGlobal*` |
| Globale toestand | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| Globale toestand | `Time.timeScale`, `Random.InitState` |
| Globale toestand | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| Globale toestand | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation`, `avoidancePredictionTime` |
| Globale toestand | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| Globale toestand | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| Rechtstreeks renderen | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom` en de methoden rond `AddCommandBuffer` en `RemoveCommandBuffer` |
| Rechtstreeks renderen | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| Rechtstreeks renderen | `Texture2D.ReadPixels` |

Je kunt deze eigenschappen (bijvoorbeeld `RenderSettings.fogColor` of `Time.timeScale`) vanuit elk contenttype lezen. Alleen wereldscripts kunnen ze wijzigen.

## Toegangscontroles

Elke gegenereerde functie zoekt de objecten op die bij de handles horen en roept `CheckAccess` aan voordat ze Unity aanspreekt. Dat gaat als volgt.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

Het argument voor het contenttype is vervallen omdat de linker al heeft bepaald wat het script kan aanroepen. De toegangscontrole kijkt naar twee dingen.

| Controle | Waarden |
| --- | --- |
| Scope van elke handle die de aanroep gebruikt | `Self` (binnen je eigen content), `ExternalContent` (de rest van de scène, inclusief CVR-objecten) of `None` (prefab-assets, nooit toegankelijk) |
| Eigenaar van het actieve script | `Self` of `Other` voor props, `Any` voor werelden |

De gegenereerde bindingklassen gebruiken deze maskers.

| Soort lid | Scopemasker | Effect |
| --- | --- | --- |
| Getters en alleen-lezenmethoden | `Self` of `ExternalContent` | Je kunt alles in de scène lezen behalve prefab-assets. Dat geldt ook voor spelers en de eigen objecten van het spel. |
| Setters en methoden die iets wijzigen | `Self` | Je kunt alleen objecten binnen je eigen content wijzigen. De controle geldt ook voor objecten die je als argument meegeeft. |
| Statische leden | `Self` of `Self` / `ExternalContent` | De scope van het doelobject wordt doorgegeven als `Any`. Daardoor slaagt de scopecontrole altijd en geldt alleen de controle op de eigenaar. |

Elke gegenereerde bindingklasse geeft `Any` door als eigenaarsmasker. In deze build herkent `CVRScriptContext` alleen `CVRSpawnable` (prop) en `CVRWorld` (wereld). Het hoofdobject van een avatar krijgt daarom de eigenaarscontext `None`, die zelfs bij eigenaarsmasker `Any` wordt geweigerd. Avatarscripts worden dus geweigerd bij elke Unity-aanroep die `CheckAccess` uitvoert. Zie [Rechten](../permissions.md).

Als de controle faalt, krijgt de gast een `WasmAccessDeniedException` met bijvoorbeeld het bericht `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Elke binding gooit ook een `InvalidOperationException` bij een aanroep buiten de hoofdthread.

### Objecten uit raycasts en overlaptests

`Physics.Raycast`, `OverlapSphere` en andere zoekfuncties kunnen colliders teruggeven van spelers, avatars, andere props en het spel zelf. `WasmScripting.WasmAccessManager.GetWrappedObjectScope` geeft elk bestaand object in de scène scope `Self` (binnen je content) of `ExternalContent` (alle andere objecten, ook die met de tag `ABI_INTERNAL_OBJECT`). In de huidige build kom je dus door de controle als je van zo'n collider `transform`, `gameObject`, `parent` of `position` leest. De enum van het spel bevat ook `GameInternal`, maar het spel kent die waarde nergens toe.

Een aanroep gooit in drie gevallen wel een uitzondering. Dat gebeurt als de handle scope `None` heeft (een prefab-asset), als het object is vernietigd nadat je de handle kreeg (`WasmInvalidHandleException`, de handle is verouderd) of als je een setter op het object aanroept (scope `Self` vereist). Controleer met `WasmUtils.GetScopeContext(obj)` de scope voordat je de hiërarchie van een geraakt object doorloopt. Daarmee kun je alle drie de gevallen met weinig overhead afvangen. Zie [Scripts voor props](../prop-scripting.md#raycasting-from-a-prop).

## Beveiligingscontroles

Sommige bindings gaan via een beveiligingsklasse voordat ze Unity aanroepen. Het gaat om `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmTextureGuards` en `WasmScripting.WasmInputGate`. De CCK heeft kopieën in de eigen naamruimte `WasmScripting` (Assembly-CSharp.dll).

| Beveiligingsklasse | Wat de klasse afdwingt |
| --- | --- |
| `WasmTextureGuards` | Textuurconstructors en `RenderTexture.GetTemporary` weigeren elke dimensie boven 16384 en elke textuur groter dan 1 GiB. Bij het aanmaken van een textuur zonder initialisatie (`createUninitialized: true`) krijg je een uitzondering. Tijdelijke texturen die een script niet heeft vrijgegeven, worden vrijgegeven wanneer de wereld wordt ontladen. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepteert alleen een ID van `Shader.PropertyToID` voor een naam die begint met `_CCK`, `_AudioTexture` of `_Udon`. Gewijzigde globale shadereigenschappen worden teruggezet wanneer de wereld wordt ontladen. |
| `WasmGlobalStateGuards` | De sterkte van de zwaartekracht moet eindig zijn en mag hoogstens 1000 bedragen. De schaduwafstand wordt begrensd op 0 tot en met 10000 en de grenzen tussen schaduwcascades op 0 tot en met 1. Laag- en gebiedsindices moeten tussen 0 en 31 liggen. De klasse houdt bij welke NavMesh-gegevens, links en agentinstellingen scripts toevoegen. `RemoveSettings` verwijdert alleen instellingen die deze wereld heeft aangemaakt. |
| `WasmEngineGuards` | Bij schrijven naar `Light.cullingMask` vallen lagen 13 tot en met 15 weg (masker `57344`). `AudioClip.Create` vereist 1 tot en met 8 kanalen, 1000 tot en met 192000 Hz en in totaal hoogstens 48.000.000 samples. `AudioSource.PlayClipAtPoint` en `GameObject.AddComponent<AudioSource>` sturen audio naar de audiomixergroep van de wereld. `Destroy` haalt het object ook van de lijst met op te ruimen objecten van de content. |
| `WasmInputGate` | Als CVR invoer blokkeert, bijvoorbeeld zolang een menu focus heeft, geeft het lezen van `Input` de waarde `0`, `false` of een lege tekenreeks terug. |

Wanneer de wereld wordt ontladen, herstelt `WasmGlobalStateGuards.RestoreAll` de globale toestand. De methode zet `Time.timeScale = 1`, herstelt de zwaartekracht naar `(0, -9.81, 0)` en zet alle 2D-botsingsmaskers voor lagen, de schaduwafstand en de schaduwcascades terug. Ook voert ze de hierboven beschreven opruiming voor shaders, texturen en NavMesh uit.

## Imports voor compatibiliteit

Eerdere builds registreerden `Legacy2022Links.Register` aan het einde van zowel `RegisterWorld` als `RegisterProp`. Daarbij mochten definities in de linker eerdere definities met dezelfde naam overschrijven. Deze klasse definieerde ongeveer 130 importnamen uit de oude bindingklasse voor Unity 2022, zodat modules die voor de vorige API waren gebouwd konden blijven linken. Het ging om de namen `PhysicMaterial_*` (in Unity 6 heet het type `PhysicsMaterial`), `OffMeshLink_*`, `NavMeshLinkInstance_*`, oudere leden van `Physics2D` en `Rigidbody2D` en enkele leden van `TMP_Text`. De bindingklasse heeft alleen in het spel bestaan.

De build van public-scripting die deze site volgt registreert de klasse niet meer. Op public-nightly gebeurt dat nog wel. De WASM-module van de CCK importeert die namen nog steeds, dus vult het spel ze in met lege stubs. Een script dat zo'n import gebruikt, compileert en laadt gewoon. De aanroep heeft geen effect en geeft een standaardwaarde terug. [Niet beschikbaar](not-exposed.md#unity-2022-names-the-game-no-longer-binds) geeft de lijst met vervangers.

## Zie ook

[Beschikbare bindings](bindings-surface.mdx) toont elk gebonden type en markeert de typen die alleen voor werelden beschikbaar zijn. [Niet beschikbaar](not-exposed.md) behandelt wat geen binding heeft. [Rechten](../permissions.md) bevat alle regels voor scope en eigenaar. [CVR-hostfuncties](cvr-bindings.md) beschrijft de importmodule `CVR`.
