---
title: API-konvensjoner
description: Forskjellen på Get- og Set-metodene i CVR og egenskapene i Unity, med en oversikt over endringer i WASM-API-et.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR-API-ene bruker egne `Get*()`- og `Set*()`-metoder for å gjøre det tydelig at hvert kall medfører ekstra arbeid med å klargjøre data for overføring. API-ene i UnityEngine og bibliotekene beholder den vanlige tilgangen via egenskaper. WASM-API-et er fortsatt under lukket testing og får iblant endringer som bryter kompatibiliteten. Hvis en egenskap du har brukt, er blitt erstattet av en metode, kan du finne det nye navnet her.

## Tilgjengelig API i CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Metoder på CVR-typer [#methods-not-properties-on-cvr-types]

CVR-typene bruker metoder for alle kall som returnerer et innpakket vertsobjekt eller går over grensen til den virtuelle maskinen.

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

Et metodekall gir et tydeligere signal om at det krever arbeid å hente verdien. Det er lett å lese en egenskap som `player.Username` i en løkke uten å tenke over at hvert oppslag går til verten og tilbake, og at dataene må klargjøres for overføring hver gang.

### Gjenværende egenskaper på CVR-typer [#legacy-properties-that-remain]

Omleggingen omfatter foreløpig ikke alle CVR-typene, og `CVR.Portal` har fortsatt noen egenskaper.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` har også beholdt egenskapene `Name` og `ContentId`, som kan bli `Get*()`-metoder i en senere forhåndsversjon. I spillbuilden fra public-scripting 2026-11-28 (build-ID 27001621) kaster alle tre vertsfunksjonene for `World` uansett `NotImplementedException`.

### Egenskaper i UnityEngine og TMPro [#unityengine--tmpro-unchanged]

Unity-bindingene beholder egenskapene slik de brukes i vanlig Unity-kode.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Når en setter på en Unity-egenskap har tilgangsbegrensninger, kontrollerer bindingsklassen tilgangsområdet. Skrivetilgang krever som regel `CVRScriptScopeContext.Self`. [Tommelfingerreglene under Tillatelser](permissions.md#rules-of-thumb) forklarer vilkårene nærmere.

## Statiske typer i `WasmScripting` [#static-types-in-wasmscripting]

Hjelpesystemene ligger i statiske klasser i navnerommet `WasmScripting`. CCK leverer klassene som stubber, og de kompileres til `Assembly-CSharp.dll`.

| Type | Medlemmer |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (en plassholder som ikke returnerer noen faktisk spiller i gjeldende spillbuild, se [Nettverk](networking.md#authority-patterns)), egenskapen `Ping`, `GetServerStartTime()`, `GetServerUptime()` og delegaten `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Det finnes ingen hjelpemetoder med navnene `CanUseFileStorage` og `RequestUseFileStorage`, så kall `WorldPermissions.Request` direkte. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` og den statiske egenskapen `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (gjestemodulen svarer uten en vertsimport), `GetScopeContext(UnityEngine.Object)` og `GetOwnerContext()` (begge gjør et kall til verten). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Pakking av data i binærformat for nettverksmeldinger. Se [BufferReader og BufferWriter](api/buffer-reader-writer.md). |

Det finnes også statiske typer i navnerommet `CVR`.

| Type | Medlemmer |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Den lokale spillerens bevegelse, tyngdekraft, hopp, teleportering og hastighet. Metoder som `TeleportTo`, `SetPosition` og `SetVelocity` ligger nå her. Se [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)`, begge bare tilgjengelige for verdensskript. |
| `CVR.CVRInput` | Tilgang til og overstyring av inndataverdier. Se [CVRInput](api/cvr-input.md). |

## Kopier av lister og tabeller [#lists-and-arrays-are-copies]

Når en egenskap eller metode med binding returnerer en liste eller tabell, får skriptet en ny kopi hver gang. Det gjelder for eksempel `Dropdown.options`, `Mesh.vertices` og `Renderer.materials`. Endringer i kopien (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) får ingen virkning i spillet, noe det er lett å overse når du er vant til vanlig Unity-kode. Hent verdien til en variabel, gjør endringen og tilordne den endrede verdien til egenskapen (`renderer.materials = mats;`), eller bruk en metode på selve typen (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Elementer i listen kan fortsatt vise til de opprinnelige objektene. Et `Dropdown.OptionData`-element er for eksempel et håndtak til selve objektet, som du derfor kan endre direkte.

## API-er som er fjernet eller flyttet [#known-removed-surface]

`BufferReaderWriter` er fjernet, så bruk `BufferWriter` til skriving og `BufferReader` til lesing. Metodene `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` og de andre bevegelsesmetodene ligger nå i `LocalPlayer.CharacterController`.

Skriptet kan lese brukernavnet uten verdenstillatelsen `AccessUserIdentity`, som bare kreves for `GetUserId()`.

## Oppslag av API-er som har flyttet [#how-to-tell-if-a-surface-has-moved]

Følg trinnene i rekkefølge hvis et kall som tidligere lot seg kompilere, nå gir feilen `error CS1061: 'Player' does not contain a definition for 'Username'`.

1. Se etter det nye metodenavnet på denne siden (`GetUsername()`).
2. Slå opp i CCK-stubbene (`CVR.Player`, `WasmScripting.Networking` og de andre stubbklassene i `Assembly-CSharp.dll`) for å se hvilke API-er som er tilgjengelige for gjesten.
3. Slå opp vertsimporten i spillets CVR-bindingsklasser (`PlayerBindings`, `PropBindings`, ...) hvis navnet fortsatt er uklart. Importnavnene følger gjestens API, så `player.GetUsername()` heter `Player_fn_GetUsername_1` på vertssiden.

## Relaterte sider [#related]

[Vertsfunksjoner i CVR](api/cvr-bindings.md) viser navnene WASM-modulen importerer direkte. [WASM-skript fra bunnen av](authoring.md) beskriver arbeidsflyten, og [Tillatelser](permissions.md) forklarer hvorfor lesing av en egenskap kan kaste et unntak.
