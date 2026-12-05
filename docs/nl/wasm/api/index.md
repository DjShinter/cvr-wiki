---
title: API-naslag
description: Wat je vanuit een CVR WASM-script kunt aanroepen, hoe imports heten en welke bindings beschikbaar zijn voor wereldscripts, propscripts en avatarscripts.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

Vanuit je C#-script kun je Unity-typen en een klein aantal CVR-typen gebruiken (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Elke aanroep wordt bij het compileren een WASM-import. Het spel koppelt die import aan een van twee linkers. Wereldscripts gebruiken de wereldlinker, props en avatars de proplinker. De wereldlinker bevat alle bindings van de proplinker. Daarnaast kun je er objecten mee aanmaken en heb je toegang tot de globale toestand van rendering en fysica, compute-functies, `Input` en de API’s World, WorldSettings, WorldPermissions en FileStorage.

Deze sectie gaat over CCK 4.0.3-Preview.2-WASM (WASM-module 0.0.86) met de spelbuild public-scripting 2026-11-28 (build 27001621).

## Pagina’s in deze sectie

| Pagina | Onderwerp |
| --- | --- |
| [Beschikbare bindings](bindings-surface.mdx) | Alle gebonden Unity-typen per naamruimte, met hun beschikbaarheid in werelden en props |
| [CVR-hostfuncties](cvr-bindings.md) | Alle imports in de module `CVR`, gegroepeerd per API, met hun toegangscontroles |
| [LocalPlayer.CharacterController](character-controller.md) | Bewegen, zwaartekracht, springen en teleporteren voor de lokale speler |
| [Beschikbare UnityEngine-API](unity-surface.md) | Praktische uitleg over de Unity-typen die je vaak gebruikt |
| [Niet beschikbaar](not-exposed.md) | Wat buiten de sandbox valt en wat je in plaats daarvan kunt gebruiken |
| [Beschikbare attributen](available-attributes.md) | Attributen die de WASM-toolchain ondersteunt |
| [BufferReader en BufferWriter](buffer-reader-writer.md) | Hulpmiddelen om gegevens binair te verpakken voor netwerkberichten en binaire bestandsgegevens |
| [CVR-invoer](cvr-input.md) | Met `CVR.CVRInput` de invoer van de lokale speler uitlezen en overschrijven |
| [CVR-camera’s](cvr-camera.md) | De stubs van `CVR.CVRCamera` en hun status in deze build |
| [Wereldinstellingen](world-settings.md) | Met `CVR.WorldSettings` de lokale zichtbaarheid van props en spelers instellen |

## Hoe een aanroep het spel bereikt

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Je compileert tegen de shims in de CCK WASM-module. Die zetten elk Unity- of CVR-lid om in een WASM-import, bijvoorbeeld met de module `UnityEngine` en de naam `Transform_set_position_1`. In het spel handelt een hostdelegate in de wereldlinker of proplinker de import af. Die voert `WasmAccessManager.CheckAccess` uit (eigenaar, scope en scope van het doelobject) en roept daarna Unity of CVR aan.

De shims voor de gast zitten in de CCK WASM-module, die de CCK tijdens het bouwen downloadt. Aan de hostkant worden per type klassen gegenereerd met namen als `WasmScripting.Bindings.<Namespace>.<Type>Links` (bijvoorbeeld `WasmScripting.Bindings.UnityEngine.TransformLinks`) in `Assembly-CSharp.dll`. De CCK en het spel hebben daar elk een kopie van. Een paar Unity-bindings zijn met de hand geschreven in `WasmScripting.Bindings.Manual`. De CVR-API’s staan in bindingklassen zoals `WasmScripting.PlayerBindings`.

## Namen van imports

Elke import zit in een WASM-module met de naam van de C#-naamruimte van het gebonden type. Dat zijn `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` en, voor de CVR-API’s, `CVR`. De namen van imports volgen dit patroon.

| Patroon | Voorbeeld | Betekenis |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Methode, waarbij `<n>` de overloads nummert |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Getter van een eigenschap |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Setter van een eigenschap |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Constructor |

Bij geneste typen staat er een liggend streepje tussen de typenamen (`ParticleSystem_MainModule`). De shims schrijven die namen voor je. Je komt ze alleen tegen in een buildlog, een trapmelding of de [bindingsgegevens](bindings-surface.mdx).

## Wereldlinker en proplinker

Bij het opstarten maakt `WasmManager` twee `Linker`-objecten aan op één gedeelde `Engine`. `BindingManager.BindWorld` vult de wereldlinker en `BindingManager.BindProp` vult de proplinker. Bij het laden van content maakt `WasmScriptingBridge` een instantie van de wereldmodule met `WasmManager.WorldLinker` en van elke avatar- of propmodule met `WasmManager.PropLinker`.

| Groep bindings | Wereldscripts | Propscripts | Avatarscripts |
| --- | --- | --- | --- |
| Gegenereerde Unity-bindings (de meeste typen) | Ja | Ja, afhankelijk van de toegangscontrole | Gooit een uitzondering (zie de toelichting) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, de constructors van `RenderParams` en alle `Graphics`-aanroepen | Ja | Nee (stub) | Nee (stub) |
| Leden van gedeelde typen die alleen in werelden beschikbaar zijn (objectconstructors, globale setters, directe rendering) | Ja | Nee (stub) | Nee (stub) |
| `Object.Instantiate`, `GameObject.AddComponent` (handgeschreven) | Ja | Nee (stub) | Nee (stub) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (handgeschreven, zonder toegangscontrole) | Ja | Ja | Ja |
| `Object.Destroy`, `GameObject.GetComponent*` (handgeschreven) | Ja | Ja, afhankelijk van de toegangscontrole | Gooit een uitzondering |
| `CVR`: Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils | Ja | Ja | Ja (zie de toelichting) |
| `CVR`: World, WorldSettings, WorldPermissions, FileStorage | Ja (elk lid van `World` gooit `NotImplementedException`) | Nee (stub) | Nee (stub) |

Van de gedeelde typen zijn de Unity-leden die objecten aanmaken of de globale toestand wijzigen alleen in werelden beschikbaar. Voorbeelden zijn `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, alle setters van `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, de schaduwsetters van `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` en de methoden voor commandobuffers. In [Beschikbare bindings](bindings-surface.mdx) staan ze per type.

Een prop- of avatarmodule die een functie importeert die alleen in werelden beschikbaar is, wordt gewoon geladen. Voordat de module wordt geïnstantieerd, vervangt `WasmVM.FillNonLinkedWithEmptyStubs` elke import zonder binding door een lege stub. Die wist de retourwaarden, zodat de aanroep niets doet en `0`, `false`, een struct waarvan alle velden op nul staan of een lege tekenreeks teruggeeft. Er volgt geen uitzondering. Let op bij aanroepen die een object teruggeven. Je krijgt handle `0`, die de module in een object verpakt (alleen `-1` staat voor null). Een controle op null ziet dus een geldig ogend object, terwijl de aanroep het gevraagde object niet heeft opgehaald.

In deze build herkent `CVRScriptContext` alleen hoofdobjecten met `CVRSpawnable` (Prop) en `CVRWorld` (World). Bij een avatar krijgen de objectcontext en de eigenaarscontext dus allebei de waarde `None`. Bij `CheckAccess` moet het eigenaarsmasker overlappen met de eigenaarscontext van het script. `None` overlapt met geen enkel masker. Daardoor gooit elke binding die een toegangscontrole uitvoert in een avatarscript een `WasmAccessDeniedException`, ook als de controle elk doelobject toestaat. Dat geldt voor alle Unity-leden behalve `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` en `Object.ToString`, en voor alle CVR-leden die iets wijzigen. Leden zonder toegangscontrole werken wel. Dat zijn de getters van `Player`, `Avatar`, `AvatarPoint`, `Prop` en `Portal`, de getters van `LocalPlayer.CharacterController`, `Networking.SendMessage` en de andere aanroepen van `Networking`, en `WasmUtils.GetOwnerContext`. Ongeveer 137 gebonden leden werken in een avatar. Het [typenoverzicht](types/) geeft voor elk lid aan of het werkt. Code zonder hostaanroepen, zoals berekeningen met `Vector3`, `Quaternion` en `Mathf`, draait binnen de module en werkt overal.

## Toegangscontroles

`CheckAccess` neemt drie argumenten aan. Je geeft het vereiste eigenaarsmasker, het vereiste scopemasker en de scope van het doelobject door. Welke objectcontext aan bod komt, ligt al vast door de keuze van de linker.

| Aspect | Waarden | Hoe de waarde wordt bepaald |
| --- | --- | --- |
| Eigenaar | `Self`, `Other`, `Any` | Bij props geldt `Self` op de client van de speler die de prop heeft gespawnd en `Other` op andere clients. Werelden krijgen `Any`. Avatars krijgen `None` |
| Scope | `Self`, `ExternalContent`, `GameInternal`, `Any` | Per handle geldt `Self` voor je eigen content, `ExternalContent` voor objecten daarbuiten en `None` voor prefabassets |

Unity-getters vereisen meestal scope `Self | ExternalContent` en setters meestal `Self`. Je kunt dus ook andere content uitlezen. Wijzigen kan alleen bij je eigen content. Statische leden en leden van waardetypen hebben doorgaans geen doelobject. Hun toegangscontrole toetst alleen de eigenaarscontext. Die slaagt in elk wereld- en propscript en gooit in avatarscripts een uitzondering. Op de typepagina’s staat bij die leden “any target”. Zie [Rechten](../permissions.md).

## De tabellen lezen

| Kolom | Betekenis |
| --- | --- |
| Import | De naam in de module `CVR`, zonder het voorvoegsel van de module. |
| Eigenaar / Scope | De maskers die naar `CheckAccess` gaan. Bij `none` roept de binding `CheckAccess` helemaal niet aan. |

De signaturen gebruiken WASM-typen. `i32` is een 32-bits waarde, ook voor pointers naar het gastgeheugen en voor lengtes. `i64` is een 64-bits waarde voor objecthandles. `f32` / `f64` zijn floats.

## Handles en geheugen

Objecten van de host worden als 64-bits handles doorgegeven. De onderste 32 bits bevatten de index van het slot, de bovenste 32 bits de versie. De bijbehorende tabel staat in `WasmAccessManager`.

Een handle is een tijdelijke referentie. Reken er niet mee en sla hem niet blijvend op. Zodra een slot vrijkomt, verandert de versie. Gebruik je de oude handle, dan gooit het spel `WasmInvalidHandleException` ("Handle ... is stale"). `-1` is de null-handle.

Bij resultaten van variabele lengte, zoals tekenreeksen en arrays, roept de host de gastexport `scripting_alloc(size)` aan. De host schrijft in de buffer die hij terugkrijgt en geeft een pointer en een lengte terug. De host geeft uitzonderingen via `scripting_raise_exception` door aan de gast, zodat je ze in C# kunt afvangen met `try`/`catch`.

## Bron

| Type | Relevante leden |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Bepaalt welke linker elk contenttype krijgt. |
| `CVRScriptContext` | Bepaalt de objectcontext en de eigenaarscontext. |
| `WasmAccessManager` | Handles, bepaling van de scope, `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` en `RegisterProp`. |

## Zie ook

Zie [Architectuur](../architecture.md), [Rechten](../permissions.md) en [Limieten](../limits.md).
