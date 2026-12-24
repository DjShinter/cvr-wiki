---
title: API-conventies
description: De reden voor Get- en Set-methoden bij CVR-typen en eigenschappen bij Unity-typen, met een overzicht van verplaatste onderdelen van de WASM-API.
tags: [wasm, api, conventions]
sourceHash: "eef1bdecd454"
---

De CVR-API's gebruiken expliciete `Get*()`- en `Set*()`-methoden om duidelijk te maken dat elke aanroep tijd kost, omdat die gegevens tussen de gastmodule en de host omzet. Eigenschappen van UnityEngine en van bibliotheken blijven op de gebruikelijke manier toegankelijk. Tijdens de besloten tests verandert de beschikbare API nog, soms op een manier die bestaande code breekt. Raadpleeg deze pagina wanneer een bestaande eigenschap door een methode lijkt te zijn vervangen.

## Beschikbare API in CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Methoden op CVR-typen [#methods-not-properties-on-cvr-types]

Alle onderdelen die een hostobject via een wrapper teruggeven of de grens van de VM passeren, zijn methoden.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

Bij elke aanroep moeten gegevens tussen de host en de gastmodule worden omgezet. Aan de syntaxis van een methodeaanroep zijn die kosten beter te herkennen dan aan het uitlezen van een eigenschap. Bij herhaald uitlezen van `player.Username` in een lus is het anders gemakkelijk te missen dat elke leesactie een aanroep naar de host en een antwoord daarop vergt.

### Resterende eigenschappen op CVR-typen [#legacy-properties-that-remain]

Omdat de overstap nog niet voor alle CVR-typen is afgerond, biedt `CVR.Portal` nog enkele eigenschappen aan.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Ook `CVR.World` heeft nog twee eigenschappen, `Name` en `ContentId`, die in een latere preview door `Get*()`-methoden kunnen worden vervangen. In de spelbuild public-scripting van 2026-12-08 (build 27217775) leiden alle drie de hostfuncties van `World` tot een `NotImplementedException`.

### Eigenschappen van UnityEngine en TMPro [#unityengine--tmpro-unchanged]

De bindings nemen de eigenschappen uit Unity-code ongewijzigd over.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Bij setters van Unity-eigenschappen waarvoor de scope van belang is, controleert de bindingklasse of het script mag schrijven. Meestal is daarvoor `CVRScriptScopeContext.Self` vereist. De [vuistregels op de pagina Rechten](permissions.md#rules-of-thumb) lichten die controle toe.

## Statische typen in `WasmScripting` [#static-types-in-wasmscripting]

De CCK levert deze hulpfuncties als statische klassen in de naamruimte `WasmScripting`. De stubs worden gecompileerd in `Assembly-CSharp.dll`.

| Type | API-elementen |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (een placeholder die in de huidige spelbuild geen daadwerkelijke speler teruggeeft, zie [Netwerkcommunicatie](networking.md#authority-patterns)), `Ping` (eigenschap), `GetServerStartTime()`, `GetServerUptime()` en de delegate `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize` en `GetTotalCapacity`. Omdat de hulpfuncties `CanUseFileStorage` en `RequestUseFileStorage` ontbreken, is voor een aanvraag een rechtstreekse aanroep van `WorldPermissions.Request` nodig. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` en de statische eigenschap `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (de gastmodule geeft zelf antwoord, zonder hostimport), `GetScopeContext(UnityEngine.Object)` en `GetOwnerContext()` (beide gaan via de host). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Binaire codering van gegevens voor netwerkberichten. Zie [BufferReader en BufferWriter](api/buffer-reader-writer.md). |

De naamruimte `CVR` bevat daarnaast eigen statische typen.

| Type | API-elementen |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Regelt de beweging, zwaartekracht, sprongen, teleportatie en snelheid van de lokale speler. Methoden voor verplaatsing, zoals `TeleportTo`, `SetPosition` en `SetVelocity`, vallen nu onder dit type. Zie [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` en `SetPlayerVisibility(bool)`, alleen voor wereldscripts. |
| `CVR.CVRInput` | Invoerwaarden en methoden om die te overschrijven. Zie [CVRInput](api/cvr-input.md). |

## Kopieën van lijsten en arrays [#lists-and-arrays-are-copies]

Geeft een gebonden eigenschap of methode een lijst of array terug, zoals `Dropdown.options`, `Mesh.vertices` of `Renderer.materials`, dan ontvangt het script bij elke aanroep een nieuwe kopie. Wijzigingen aan die kopie (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) hebben geen effect in het spel, een verschil dat gemakkelijk te missen is als gewone Unity-code het uitgangspunt is. Sla de waarde op in een variabele, pas die aan en schrijf de gewijzigde waarde terug (`renderer.materials = mats;`), of gebruik een methode van het type zelf (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Objecten in de lijst zijn wel rechtstreeks te wijzigen. Zo blijft een afzonderlijke `Dropdown.OptionData` een referentie naar het oorspronkelijke object.

## Verwijderde en verplaatste API-onderdelen [#known-removed-surface]

Na het verdwijnen van `BufferReaderWriter` zijn er aparte typen voor schrijven en lezen. Gebruik daarvoor respectievelijk `BufferWriter` en `BufferReader`. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` en vergelijkbare methoden voor beweging vallen voortaan onder `LocalPlayer.CharacterController`.

Voor het opvragen van de gebruikersnaam is `AccessUserIdentity` niet vereist. Dat wereldrecht geldt alleen voor `GetUserId()`.

## Naslag voor verplaatste API-elementen [#how-to-tell-if-a-surface-has-moved]

Geeft een aanroep die eerder compileerde nu `error CS1061: 'Player' does not contain a definition for 'Username'`, doorloop dan de volgende stappen in deze volgorde.

1. Raadpleeg deze pagina voor de nieuwe naam (`GetUsername()`).
2. Raadpleeg de CCK-stubs (`CVR.Player`, `WasmScripting.Networking` en de andere stubklassen in `Assembly-CSharp.dll`). Die bepalen welke API de gastmodule kan gebruiken.
3. Zoek bij twijfel de hostimport op in de CVR-bindingklassen van het spel (`PlayerBindings`, `PropBindings`, enzovoort). Importnamen volgen de API van de gastmodule, zodat bij `player.GetUsername()` de import `Player_fn_GetUsername_1` hoort.

## Verwante onderwerpen [#related]

[CVR-hostfuncties](api/cvr-bindings.md) vermeldt de exacte bindingnamen die een WASM-module importeert. [Ontwikkeling van WASM-scripts](authoring.md) beschrijft de gebruikelijke werkwijze en [Rechten](permissions.md) legt uit waarom het uitlezen van een eigenschap tot een uitzondering kan leiden.
