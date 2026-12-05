---
title: API-conventies
description: Waarom CVR-typen Get- en Set-methoden gebruiken, waarom Unity-typen hun eigenschappen behouden en welke delen van de WASM-API zijn verplaatst.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

De API's van CVR gebruiken expliciete methoden met `Get*()` en `Set*()`. Zo zie je aan de aanroep dat het tijd kost om gegevens tussen de host en de gast over te dragen. In de API's van UnityEngine en de bibliotheken lees en schrijf je eigenschappen op de gebruikelijke manier. De API verandert nog tijdens de besloten tests. Af en toe zit daar een niet-compatibele wijziging bij. Is een eigenschap die je gebruikte ineens een methode, kijk dan op deze pagina.

## API voor makers vanaf CCK 4.0.3-Preview.2-WASM

### Methoden op CVR-typen

Je gebruikt een methode voor alles wat een hostobject in een wrapper teruggeeft of de grens van de VM overgaat.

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

Elke aanroep moet namelijk gegevens tussen de host en de gast overdragen. Bij een methode valt het eerder op dat de aanroep werk kost. Zo voorkom je dat je in een lus die vaak wordt uitgevoerd steeds `player.Username` leest zonder te beseffen dat elke leesactie heen en terug gaat via de host.

### Eigenschappen die nog bestaan

De overstap is nog niet voor alle CVR-typen afgerond. Zo stelt `CVR.Portal` nog een paar eigenschappen beschikbaar.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Ook `CVR.World` heeft nog de eigenschappen `Name` en `ContentId`. Die kunnen in een toekomstige preview `Get*()`-methoden worden. In public-scripting 2026-11-28 (build 27001621) gooien alle drie de hostfuncties van `World` een `NotImplementedException`.

### UnityEngine en TMPro blijven gelijk

Unity-code gebruikt eigenschappen. De bindings nemen ze over zoals ze zijn.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

De bindingklasse controleert bij bepaalde setters van Unity-eigenschappen de scope. Om zo'n eigenschap te schrijven heb je meestal `CVRScriptScopeContext.Self` nodig. De [vuistregels bij Rechten](permissions.md#rules-of-thumb) leggen uit hoe dit werkt.

## Statische typen in `WasmScripting`

De hulpsystemen zijn statische klassen in de naamruimte `WasmScripting`. Het zijn CCK-stubs die in `Assembly-CSharp.dll` worden gecompileerd.

| Type | Leden |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (een tijdelijke invulling die in de huidige build geen echte speler teruggeeft, zie [Netwerkcommunicatie](networking.md#authority-patterns)), `Ping` (eigenschap), `GetServerStartTime()`, `GetServerUptime()`, de delegate `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. De hulpfuncties `CanUseFileStorage` en `RequestUseFileStorage` ontbreken. Roep `WorldPermissions.Request` rechtstreeks aan. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` en de statische eigenschap `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (de gastmodule handelt dit zelf af, zonder hostimport), `GetScopeContext(UnityEngine.Object)` en `GetOwnerContext()` (beide spreken de host aan). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Gegevens binair verpakken voor netwerkberichten. Zie [BufferReader en BufferWriter](api/buffer-reader-writer.md). |

De naamruimte `CVR` heeft eigen statische typen.

| Type | Leden |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Beweging, zwaartekracht, springen, teleporteren en snelheid van de lokale speler. Aanroepen voor beweging zoals `TeleportTo`, `SetPosition` en `SetVelocity` horen nu bij dit type. Zie [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Alleen voor werelden. |
| `CVR.CVRInput` | Invoerwaarden en manieren om die te overschrijven. Zie [CVRInput](api/cvr-input.md). |

## Lijsten en arrays zijn kopieën

Een gebonden eigenschap of methode die een lijst of array teruggeeft, zoals `Dropdown.options`, `Mesh.vertices` of `Renderer.materials`, geeft je script elke keer een nieuwe kopie. Als je die kopie wijzigt (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`), verandert er niets in het spel. Dat is makkelijk over het hoofd te zien als je gewone Unity-code gewend bent. Lees de waarde in een variabele, pas die aan en wijs de waarde weer toe (`renderer.materials = mats;`). Je kunt ook de methode van het type zelf gebruiken (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). De objecten in de lijst kun je wel rechtstreeks aanpassen. Een `Dropdown.OptionData` is bijvoorbeeld een referentie naar het oorspronkelijke object.

## Verwijderde en verplaatste API-onderdelen

`BufferReaderWriter` is verwijderd. Gebruik `BufferWriter` om te schrijven en `BufferReader` om te lezen. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` en soortgelijke aanroepen voor beweging zijn verplaatst naar `LocalPlayer.CharacterController`.

Je kunt de gebruikersnaam opvragen zonder `AccessUserIdentity`. Alleen `GetUserId()` heeft dat wereldrecht nodig.

## Zo spoor je een verplaatst API-lid op

Krijg je bij een aanroep die eerder compileerde nu `error CS1061: 'Player' does not contain a definition for 'Username'`, volg dan deze stappen.

1. Zoek op deze pagina de nieuwe naam op (`GetUsername()`).
2. Bekijk de CCK-stubs (`CVR.Player`, `WasmScripting.Networking` en de andere stubklassen in `Assembly-CSharp.dll`). Daar staat wat de gast kan gebruiken.
3. Is het nog onduidelijk, zoek de hostimport dan op in de CVR-bindingklassen van het spel (`PlayerBindings`, `PropBindings`, enzovoort). De importnamen volgen de gast-API. Zo hoort bij `player.GetUsername()` de import `Player_fn_GetUsername_1`.

## Zie ook

[CVR-hostfuncties](api/cvr-bindings.md) geeft de exacte namen die de WASM-module importeert. [Een WASM-script schrijven](authoring.md) loopt de gebruikelijke werkwijze door. [Rechten](permissions.md) legt uit waarom het lezen van een eigenschap een uitzondering kan opleveren.
