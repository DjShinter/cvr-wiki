---
title: API-naslag
description: Beschikbare API-aanroepen in CVR WASM-scripts, de naamgeving van imports en de verschillen tussen bindings voor wereldscripts, propscripts en avatarscripts.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

Een C#-script kan API-elementen van Unity-typen en van een beperkt aantal CVR-typen aanroepen (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). De compiler zet elke aanroep om in een WASM-import, die het spel vervolgens opzoekt in de wereldlinker voor wereldscripts of in de proplinker voor propscripts en avatarscripts. De wereldlinker biedt alle bindings van de proplinker en daarnaast bindings voor het aanmaken van objecten, de globale toestand van rendering en fysica, compute-functies, `Input` en de API’s World, WorldSettings, WorldPermissions en FileStorage.

De naslag gaat uit van CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86) in combinatie met de spelbuild public-scripting van 2026-12-08 (build 27217775), de stabiele release 2026.4.0 met scripting.

## Naslagpagina’s [#pages-in-this-section]

| Pagina | Onderwerp |
| --- | --- |
| [Beschikbare bindings](bindings-surface.mdx) | Alle Unity-typen met een binding, geordend per naamruimte, met hun beschikbaarheid in werelden en props |
| [CVR-hostfuncties](cvr-bindings.md) | Alle imports uit de module `CVR` en hun toegangscontroles, geordend per API |
| [LocalPlayer.CharacterController](character-controller.md) | Besturing van de lokale speler, met beweging, zwaartekracht, springen en teleporteren |
| [Beschikbare UnityEngine-API](unity-surface.md) | Praktische gids voor de gangbare Unity-typen |
| [Niet beschikbaar](not-exposed.md) | Ontbrekende API’s in de sandbox en de beschikbare alternatieven |
| [Beschikbare attributen](available-attributes.md) | Attributen die met de WASM-toolchain werken |
| [BufferReader en BufferWriter](buffer-reader-writer.md) | Hulpfuncties om gegevens voor netwerkberichten en bestanden binair te verpakken |
| [CVR-invoer](cvr-input.md) | Invoer van de lokale speler uitlezen en overschrijven met `CVR.CVRInput` |
| [CVR-camera’s](cvr-camera.md) | De stubs van `CVR.CVRCamera` en hun werking in deze build |
| [Wereldinstellingen](world-settings.md) | Lokale zichtbaarheid van props en spelers via `CVR.WorldSettings` |

## Afhandeling van aanroepen door het spel [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Bij het compileren gebruikt de toolchain de shims uit de CCK WASM-module. Via die shims wordt een aanroep van een API-element van Unity of CVR een WASM-import, bijvoorbeeld uit de module `UnityEngine` met de naam `Transform_set_position_1`. Een hostdelegate in de wereldlinker of proplinker handelt de import af door eerst `WasmAccessManager.CheckAccess` uit te voeren (eigenaar, scope en scope van het doelobject) en daarna Unity of CVR aan te roepen.

De shims voor de gast zitten in de WASM-module die de CCK tijdens het bouwen downloadt. Voor de host worden per type klassen met de naam `WasmScripting.Bindings.<Namespace>.<Type>Links` gegenereerd, zoals `WasmScripting.Bindings.UnityEngine.TransformLinks`. Die staan in `Assembly-CSharp.dll`, waarvan zowel de CCK als het spel een kopie heeft. Enkele handgeschreven Unity-bindings staan in `WasmScripting.Bindings.Manual`. De CVR-API’s staan in bindingklassen zoals `WasmScripting.PlayerBindings`.

## Naamgeving van imports [#import-naming]

De imports staan in WASM-modules die de naam dragen van de C#-naamruimte van het bijbehorende type. Het gaat om `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` en, voor de CVR-API’s, `CVR`. De importnaam volgt het patroon voor het betreffende soort API-element.

| Patroon | Voorbeeld | Betekenis |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Methode met `<n>` als volgnummer van de overload |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Getter die een eigenschap uitleest |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Setter die een eigenschap instelt |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Constructor |

Bij geneste typen scheidt een laag streepje de typenamen (`ParticleSystem_MainModule`). De shims leveren de importnamen automatisch, zodat ze alleen zichtbaar zijn in het buildlog, in trapmeldingen en in de [bindingsgegevens](bindings-surface.mdx).

## Wereldlinker en proplinker [#world-linker-versus-prop-linker]

Bij het opstarten maakt `WasmManager` twee `Linker`-objecten aan die dezelfde `Engine` gebruiken. `BindingManager.BindWorld` registreert de bindings voor de wereldlinker en `BindingManager.BindProp` die voor de proplinker. Zodra de content wordt geladen, maakt `WasmScriptingBridge` met `WasmManager.WorldLinker` een instantie van de wereldmodule en met `WasmManager.PropLinker` een instantie van elke avatar- of propmodule.

| Bindings | Wereldscripts | Propscripts | Avatarscripts |
| --- | --- | --- | --- |
| Gegenereerde Unity-bindings (de meeste typen) | Ja | Ja, mits de toegangscontrole slaagt | Leidt tot een uitzondering (zie de toelichting) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, de constructors van `RenderParams` en alle aanroepen van `Graphics` behalve de overload van `DrawMeshInstanced` met twaalf argumenten | Ja | Nee (stub) | Nee (stub) |
| API-elementen van gedeelde typen die uitsluitend in werelden beschikbaar zijn (objectconstructors, globale setters en rechtstreeks renderen) | Ja | Nee (stub) | Nee (stub) |
| `Object.Instantiate`, `GameObject.AddComponent` (handgeschreven bindings) | Ja | Nee (stub) | Nee (stub) |
| Compatibiliteitsimports voor Unity 2022 (`Rigidbody.velocity`, `drag`, `PhysicMaterial`, `Object.GetInstanceID` en andere, zie [Compatibiliteitsimports](unity-surface.md#compatibility-imports)) | Ja | Ja, mits de toegangscontrole slaagt | Leidt tot een uitzondering |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (handgeschreven bindings zonder toegangscontrole) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (handgeschreven bindings) | Ja | Ja, mits de toegangscontrole slaagt | Leidt tot een uitzondering |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Ja | Ja | Ja (zie de toelichting) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Ja (elke aanroep van een API-element van `World` leidt tot `NotImplementedException`) | Nee (stub) | Nee (stub) |

Bij gedeelde Unity-typen zijn de API-elementen die objecten aanmaken of de globale toestand wijzigen voorbehouden aan wereldscripts. Dat geldt bijvoorbeeld voor `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()` (alle overloads op één na), `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, alle setters van `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, de setters voor schaduwinstellingen van `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` en de methoden voor commandobuffers. De pagina [Beschikbare bindings](bindings-surface.mdx) vermeldt deze per type.

Een prop- of avatarmodule wordt ook geladen als die een functie importeert die alleen in werelden beschikbaar is. Voordat het spel een instantie van de module maakt, koppelt `WasmVM.FillNonLinkedWithEmptyStubs` elke import zonder binding aan een lege stub. Die wist de retourwaarden, waardoor de aanroep niets uitvoert en zonder uitzondering `0`, `false`, een struct waarvan alle velden op nul staan of een lege tekenreeks teruggeeft. Hoort de aanroep een object op te leveren, dan geeft de stub handle `0` terug. Omdat alleen `-1` voor null staat, verpakt de module die handle in een object. Bij een controle op null lijkt het resultaat daardoor geldig, ook al ontbreekt het gevraagde object.

In deze build herkent `CVRScriptContext` alleen hoofdobjecten met `CVRSpawnable` (Prop) of `CVRWorld` (World). Het hoofdobject van een avatar krijgt daardoor `None` als objectcontext en als eigenaarscontext. Voor `CheckAccess` moet het eigenaarsmasker overlappen met de eigenaarscontext van het script. Omdat `None` met geen enkel masker overlapt, leidt elke aanroep die deze controle uitvoert in een avatarscript tot `WasmAccessDeniedException`, zelfs als de controle elk doelobject toestaat. Dat geldt voor alle API-elementen van Unity behalve `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` en `Object.ToString`, en ook voor alle CVR-elementen die de toestand wijzigen. De API-elementen zonder toegangscontrole blijven beschikbaar. Het gaat om de getters van `Player`, `Avatar`, `AvatarPoint`, `Prop` en `Portal`, de getters van `LocalPlayer.CharacterController`, `Networking.SendMessage` en de andere aanroepen van `Networking`, en `WasmUtils.GetOwnerContext`. Het [typenoverzicht](types/) markeert elk van de ongeveer 137 API-elementen met een binding die in avatarscripts werken. Code zonder hostaanroepen, zoals berekeningen met `Vector3`, `Quaternion` en `Mathf`, draait binnen de module en werkt daardoor in alle contenttypen.

## Toegangscontrole [#access-checks]

`CheckAccess` verwacht het vereiste eigenaarsmasker, het vereiste scopemasker en de scope van het doelobject. De objectcontext is al verwerkt in de keuze van de linker en vormt daarom geen afzonderlijk onderdeel van deze controle.

| Aspect | Waarden | Bepaling van de waarde |
| --- | --- | --- |
| Eigenaar | `Self`, `Other`, `Any` | Voor props geldt `Self` op de client van de speler die de prop heeft gespawnd en `Other` op alle overige clients. Voor werelden geldt `Any` en voor avatars `None` |
| Scope | `Self`, `ExternalContent`, `GameInternal`, `Any` | Per handle geldt `Self` voor objecten binnen de content waarin het script draait, `ExternalContent` voor objecten daarbuiten en `None` voor prefabassets |

Getters van Unity vereisen doorgaans de scope `Self | ExternalContent` en setters doorgaans `Self`. Een script kan daardoor ook objecten uit andere content uitlezen, terwijl het alleen objecten binnen de eigen content kan wijzigen. Statische API-elementen en API-elementen van waardetypen hebben meestal geen doelobject, zodat hun toegangscontrole alleen de eigenaarscontext toetst. Die controle slaagt voor elk wereldscript en propscript en leidt bij avatarscripts tot een uitzondering. Op de typepagina’s staat bij deze API-elementen het label ‘any target’. Zie [Rechten](../permissions.md).

## Toelichting bij de tabellen [#reading-the-tables]

| Kolom | Betekenis |
| --- | --- |
| Import | Naam van de import in de module `CVR`, zonder de modulenaam als voorvoegsel. |
| Eigenaar / Scope | Maskers die de binding aan `CheckAccess` doorgeeft. De aanduiding `none` betekent dat de binding `CheckAccess` overslaat. |

De signaturen gebruiken WASM-typen. `i32` is een 32-bits waarde, onder meer voor pointers naar het gastgeheugen en voor lengtes. `i64` is een 64-bits waarde voor objecthandles, terwijl `f32` / `f64` floats aangeven.

## Handles en geheugen [#handles-and-memory]

Wanneer de host een object doorgeeft aan een gastmodule, gebruikt die een 64-bits handle. De laagste 32 bits bevatten de index van het slot en de hoogste 32 bits het versienummer. De tabel die de handles aan objecten koppelt, staat in `WasmAccessManager`.

Een handle is een referentie zonder geheugenadres. Voer er daarom geen berekeningen mee uit en sla handles niet blijvend op. Zodra een slot vrijkomt, verandert het versienummer en leidt gebruik van de oude handle tot `WasmInvalidHandleException` (‘Handle ... is stale’). De waarde `-1` is gereserveerd voor de null-handle.

Bij resultaten van variabele lengte, zoals tekenreeksen en arrays, roept de host de gastexport `scripting_alloc(size)` aan, vult de ontvangen buffer en geeft de pointer en de lengte terug. Via `scripting_raise_exception` geeft de host uitzonderingen door aan de gastmodule, waar C#-code ze met `try`/`catch` kan afvangen.

## Bron [#source]

| Type | Relevante API-elementen |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Selectie van de linker per contenttype. |
| `CVRScriptContext` | Bepaling van de objectcontext en eigenaarscontext. |
| `WasmAccessManager` | Beheer van handles, bepaling van de scope en `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` en `RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Compatibiliteitsimports voor Unity 2022 die het spel in beide linkers registreert. |

## Verwante onderwerpen [#related]

Zie [Architectuur](../architecture.md), [Rechten](../permissions.md) en [Limieten](../limits.md).
