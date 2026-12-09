---
title: API-konventioner
description: Formålet med CVR-typernes Get- og Set-metoder, Unity-typernes fortsatte brug af egenskaber og placeringen af flyttede medlemmer i WASM-API'et.
tags: [wasm, api, conventions]
sourceHash: "eef1bdecd454"
---

CVR's API'er bruger eksplicitte metoder som `Get*()` og `Set*()`, så det er synligt i koden, at hvert kald koster tid til at konvertere og overføre data mellem gæst og vært. I UnityEngine og bibliotekernes API'er fungerer adgangen via egenskaber som sædvanlig. API'et ændrer sig fortsat under den lukkede test, og ændringerne bryder af og til kompatibiliteten. Slå op her, hvis en egenskab, du har brugt, er blevet til en metode.

## Script-API'et i CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Metoder på CVR-typer [#methods-not-properties-on-cvr-types]

Når et kald returnerer et værtsobjekt i en wrapper eller går på tværs af grænsen mellem den virtuelle maskine (VM) og værten, bruger CVR-typen en metode.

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

Ved hvert kald konverteres og overføres data mellem vært og gæst. Det er lettere at se den omkostning ved et metodekald end ved læsning af en egenskab. Det er f.eks. let at overse, at hver læsning af `player.Username` i en løkke med mange gentagelser kræver et kald til værten og et svar derfra.

### Tilbageværende egenskaber i CVR-typer [#legacy-properties-that-remain]

Omlægningen er endnu ikke gennemført for alle CVR-typer, så `CVR.Portal` har stadig enkelte egenskaber.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

I `CVR.World` er `Name` og `ContentId` stadig egenskaber, men de kan blive til `Get*()`-metoder i en senere preview-version. I klientbuildet public-scripting fra 2026-12-08 (build 27217775) kaster alle tre værtsfunktioner til `World` dog undtagelsen `NotImplementedException`.

### Egenskaber i UnityEngine og TMPro [#unityengine--tmpro-unchanged]

Unity-kode bruger egenskaber, og Unity-bindingerne bevarer den måde at få adgang til værdierne på.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Når et script skriver til en Unity-egenskab, der er underlagt adgangskontrol, kontrollerer bindingsklassen målets adgangsområde. En ændring kræver som regel `CVRScriptScopeContext.Self`. Se [tommelfingerreglerne under Tilladelser](permissions.md#rules-of-thumb).

## Statiske typer i `WasmScripting` [#static-types-in-wasmscripting]

Hjælpefunktionerne ligger i statiske klasser i navnerummet `WasmScripting`, hvor CCK leverer dem som stubbe, der kompileres til `Assembly-CSharp.dll`.

| Type | Medlemmer |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (pladsholder, der ikke returnerer en spiller i det aktuelle klientbuild, se [Netværk](networking.md#authority-patterns)), `Ping` (egenskab), `GetServerStartTime()`, `GetServerUptime()` og delegaten `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Der er ingen hjælpefunktioner med navnene `CanUseFileStorage` og `RequestUseFileStorage`, så kald `WorldPermissions.Request` direkte. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` og den statiske egenskab `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (gæstemodulet svarer selv uden en værtsimport), `GetScopeContext(UnityEngine.Object)` og `GetOwnerContext()` (begge går via værten). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Pakker data til netværksbeskeder i binært format. Se [BufferReader og BufferWriter](api/buffer-reader-writer.md). |

Der findes også statiske typer i navnerummet `CVR`.

| Type | Medlemmer |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Omfatter den lokale spillers bevægelse, tyngdekraft, hop, teleportering og hastighed. Det er her, bevægelseskald som `TeleportTo`, `SetPosition` og `SetVelocity` nu hører til. Se [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)`, begge forbeholdt verdener. |
| `CVR.CVRInput` | Inputværdier og mulighed for at tilsidesætte dem. Se [CVRInput](api/cvr-input.md). |

## Kopier af lister og arrays [#lists-and-arrays-are-copies]

En bundet egenskab eller metode, der returnerer en liste eller et array, giver scriptet en ny kopi hver gang. Det gælder f.eks. `Dropdown.options`, `Mesh.vertices` og `Renderer.materials`. Ændringer i kopien (`dropdown.options.Add(...)` eller `mesh.vertices[0] = ...`) slår derfor ikke igennem i spillet, hvilket er let at overse, hvis du er vant til at arbejde direkte med Unitys API. Gem værdien i en variabel, ret den, og tildel den ændrede værdi (`renderer.materials = mats;`), eller foretag ændringen med typens egen metode (`dropdown.AddOptions(...)` eller `mesh.SetVertices(...)`). Selve objekterne i listen kan stadig ændres direkte. Et element af typen `Dropdown.OptionData` er f.eks. en reference til det faktiske objekt.

## Fjernede og flyttede API'er [#known-removed-surface]

Efter at `BufferReaderWriter` er fjernet, bruges `BufferWriter` til at skrive og `BufferReader` til at læse. Bevægelseskald som `LocalPlayer.SetPosition`, `SetVelocity` og `SetRotation` ligger nu i `LocalPlayer.CharacterController`.

Brugernavnet kan læses uden `AccessUserIdentity`, da verdenstilladelsen kun kræves ved kald til `GetUserId()`.

## Opslag af flyttede API-medlemmer [#how-to-tell-if-a-surface-has-moved]

Hvis et kald, der tidligere kunne kompileres, nu giver `error CS1061: 'Player' does not contain a definition for 'Username'`, så slå medlemmet op i denne rækkefølge.

1. Find det nye navn på denne side (`GetUsername()`).
2. Undersøg CCK's stubbe (`CVR.Player`, `WasmScripting.Networking` og de øvrige stubklasser i `Assembly-CSharp.dll`), som angiver præcis, hvad der er tilgængeligt for gæsten.
3. Slå værtsimporten op i spillets CVR-bindingsklasser (`PlayerBindings`, `PropBindings` osv.), hvis placeringen stadig er uklar. Importnavnene følger gæstens API, så `player.GetUsername()` svarer til `Player_fn_GetUsername_1`.

## Relaterede sider [#related]

I [CVR-værtsfunktioner](api/cvr-bindings.md) står de nøjagtige navne på de bindinger, WASM-modulet importerer. [Udvikling af et WASM-script](authoring.md) gennemgår arbejdsgangen, mens [Tilladelser](permissions.md) forklarer, hvorfor læsning af en egenskab kan udløse en undtagelse.
