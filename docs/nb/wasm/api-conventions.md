---
title: API-konvensjoner
description: Hvorfor CVR-typer bruker Get- og Set-metoder mens Unity-typer beholder egenskapene sine, og hvilke deler av WASM-API-et som har flyttet.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR-API-ene bruker egne `Get*()`- og `Set*()`-metoder for å vise at hvert kall har en kostnad knyttet til klargjøring av data for overføring mellom verten og gjesten. API-ene i UnityEngine og bibliotekene beholder vanlig tilgang til egenskaper. API-et endres fortsatt under lukket testing, og det kommer av og til endringer som bryter kompatibiliteten. Hvis en egenskap du har brukt, plutselig er blitt en metode, kan du slå opp endringen her.

## API-et for skriptskriving i CCK 4.0.3-Preview.2-WASM

### Metodekall på CVR-typer

Alle kall som returnerer et innpakket vertsobjekt eller krysser grensen til den virtuelle maskinen, er metodekall.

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

Ved hvert kall må data klargjøres for overføring mellom verten og gjesten. Et metodekall gjør kostnaden tydeligere enn lesing av en egenskap. Det er lett å lese `player.Username` i en tett løkke uten å tenke på at hver lesing innebærer et kall til verten og et svar tilbake.

### Eldre egenskaper som fortsatt finnes

Noen CVR-typer er ennå ikke lagt om. `CVR.Portal` har for eksempel fortsatt noen egenskaper.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` har også fortsatt egenskapene `Name` og `ContentId`. De kan bli `Get*()`-metoder i en senere forhåndsversjon. I spillbygget public-scripting 2026-11-28 (bygg 27001621) kaster alle de tre vertsfunksjonene for `World` uansett `NotImplementedException`.

### Egenskaper i UnityEngine og TMPro

Unity-koden bruker egenskaper, og bindingene beholder dem som de er.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Bindingsklassen kontrollerer tilgangsområdet for settere på Unity-egenskaper med tilgangsbegrensninger. Skriving krever vanligvis `CVRScriptScopeContext.Self`. Se [tommelfingerreglene under Tillatelser](permissions.md#rules-of-thumb) for detaljer.

## Statiske typer i `WasmScripting`

Hjelpefunksjonene ligger i statiske klasser i navnerommet `WasmScripting`. Klassene er CCK-stubber og kompileres til `Assembly-CSharp.dll`.

| Type | Medlemmer |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (en plassholder som ikke returnerer en faktisk spiller i gjeldende spillbygg, se [Nettverk](networking.md#authority-patterns)), `Ping` (egenskap), `GetServerStartTime()`, `GetServerUptime()` og delegaten `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Hjelpemetodene `CanUseFileStorage` og `RequestUseFileStorage` finnes ikke, så kall `WorldPermissions.Request` direkte. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` og den statiske egenskapen `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (gjestemodulen svarer selv, uten vertsimport), `GetScopeContext(UnityEngine.Object)` og `GetOwnerContext()` (begge går til verten). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Pakking av binærdata til nettverksmeldinger. Se [BufferReader og BufferWriter](api/buffer-reader-writer.md). |

Navnerommet `CVR` har egne statiske typer.

| Type | Medlemmer |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Bevegelse, tyngdekraft, hopping, teleportering og hastighet for den lokale spilleren. Bevegelseskall som `TeleportTo`, `SetPosition` og `SetVelocity` ligger nå her. Se [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Bare for verdener. |
| `CVR.CVRInput` | Verdier og overstyringer for inndata. Se [CVRInput](api/cvr-input.md). |

## Lister og tabeller er kopier

En bundet egenskap eller metode som returnerer en liste eller tabell, for eksempel `Dropdown.options`, `Mesh.vertices` eller `Renderer.materials`, gir skriptet en ny kopi hver gang. Endringer i kopien (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) endrer ingenting i spillet. Dette er lett å overse hvis du er vant til vanlig Unity-kode. Les verdien inn i en variabel, endre den og tilordne den tilbake (`renderer.materials = mats;`), eller bruk typens egen metode for endringen (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). For objektene i listen gjelder andre regler. Et `Dropdown.OptionData`-element er et håndtak til selve objektet, så du kan endre det direkte.

## API-er som er fjernet eller flyttet

`BufferReaderWriter` er fjernet. Bruk `BufferWriter` til å skrive og `BufferReader` til å lese. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` og lignende bevegelseskall er flyttet til `LocalPlayer.CharacterController`.

Du kan lese brukernavnet uten `AccessUserIdentity`. Bare `GetUserId()` krever den verdenstillatelsen.

## Slik finner du API-er som har flyttet

Hvis et kall som før lot seg kompilere, nå gir `error CS1061: 'Player' does not contain a definition for 'Username'`, går du gjennom disse trinnene i rekkefølge.

1. Se etter det nye navnet på denne siden (`GetUsername()`).
2. Sjekk CCK-stubbene (`CVR.Player`, `WasmScripting.Networking` og de andre stubbklassene i `Assembly-CSharp.dll`). De viser hva gjesten har tilgang til.
3. Hvis det fortsatt er uklart, slå opp vertsimporten i spillets CVR-bindingsklasser (`PlayerBindings`, `PropBindings`, ...). Importnavnene følger gjestens API, så `player.GetUsername()` heter `Player_fn_GetUsername_1`.

## Relatert

[Vertsfunksjoner i CVR](api/cvr-bindings.md) lister navnene WASM-modulen importerer direkte. [Skriv et WASM-skript](authoring.md) går gjennom arbeidsflyten, og [Tillatelser](permissions.md) forklarer hvorfor lesing av en egenskap kan kaste et unntak.
