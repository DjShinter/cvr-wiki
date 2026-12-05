---
title: API-konventioner
description: Hvorfor CVR-typer bruger Get- og Set-metoder, mens Unity-typer beholder deres egenskaber, og hvilke dele af WASM-API'et der er flyttet.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR's API'er bruger metoder som `Get*()` og `Set*()` for at gøre det tydeligt, at hvert kald tager tid, fordi data skal konverteres og overføres mellem gæst og vært. UnityEngine og de øvrige biblioteker beholder deres sædvanlige adgang via egenskaber. API-grænsefladen ændrer sig stadig under den lukkede test, og nogle ændringer bryder kompatibiliteten. Brug denne side, hvis en egenskab, du plejer at bruge, pludselig er blevet til en metode.

## API'et til scripts i CCK 4.0.3-Preview.2-WASM

### Metoder på CVR-typer

API'et bruger metoder til alle kald, der returnerer et indpakket værtsobjekt eller går på tværs af VM-grænsen.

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

Hvert kald skal overføre data mellem vært og gæst. Et metodekald gør omkostningen tydeligere end en egenskabslæsning. Hvis du f.eks. læser `player.Username` i en løkke med mange gentagelser, kan du nemt overse, at hver læsning kræver et kald til værten og et svar tilbage.

### Egenskaber fra tidligere versioner

Nogle typer er stadig ved at blive lagt om. `CVR.Portal` har f.eks. stadig nogle få egenskaber.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` har også stadig `Name` og `ContentId` som egenskaber. De kan blive til `Get*()`-metoder i en kommende preview-version. I spillets public-scripting-build fra 2026-11-28 (build 27001621) kaster alle tre værtsfunktioner til `World` dog `NotImplementedException`.

### Egenskaber i UnityEngine og TMPro

Bindingerne bevarer de egenskaber, du bruger i almindelig Unity-kode.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Bindingsklassen kontrollerer målets adgangsområde ved skrivning til de Unity-egenskaber, der er omfattet. Du skal som regel have `CVRScriptScopeContext.Self` for at ændre værdien. Se [tommelfingerreglerne i Tilladelser](permissions.md#rules-of-thumb).

## Statiske typer i `WasmScripting`

Hjælpefunktionerne er samlet i statiske klasser i navnerummet `WasmScripting`. Det er stubs fra CCK, der kompileres til `Assembly-CSharp.dll`.

| Type | Medlemmer |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (en pladsholder, der i det aktuelle spilbuild ikke returnerer en rigtig spiller, se [Netværk](networking.md#authority-patterns)), `Ping` (egenskab), `GetServerStartTime()`, `GetServerUptime()` og delegaten `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Hjælpefunktionerne `CanUseFileStorage` og `RequestUseFileStorage` mangler. Kald `WorldPermissions.Request` direkte. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` og den statiske egenskab `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (gæstemodulet leverer selv svaret uden en værtsimport), `GetScopeContext(UnityEngine.Object)` og `GetOwnerContext()` (begge kalder værten). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Pakker netværksbeskeder i binært format. Se [BufferReader og BufferWriter](api/buffer-reader-writer.md). |

Navnerummet `CVR` har sine egne statiske typer.

| Type | Medlemmer |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Styrer den lokale spillers bevægelse, tyngdekraft, hop, teleportering og hastighed. Bevægelseskald som `TeleportTo`, `SetPosition` og `SetVelocity` ligger nu her. Se [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Kun til verdener. |
| `CVR.CVRInput` | Inputværdier og tilsidesættelser. Se [CVR-input](api/cvr-input.md). |

## Lister og arrays er kopier

Når du læser en bundet egenskab eller kalder en bundet metode, der returnerer en liste eller et array, får dit script en ny kopi hver gang. Det gælder f.eks. `Dropdown.options`, `Mesh.vertices` og `Renderer.materials`. Hvis du er vant til almindelig Unity-kode, kan det overraske, at ændringer i kopien (`dropdown.options.Add(...)` eller `mesh.vertices[0] = ...`) ikke slår igennem i spillet. Læs værdien ind i en variabel, ret den, og tildel den igen (`renderer.materials = mats;`), eller brug typens egen metode til at foretage ændringen (`dropdown.AddOptions(...)` eller `mesh.SetVertices(...)`). Objekterne i listen fungerer anderledes. En `Dropdown.OptionData` er en reference til det faktiske objekt, så du kan redigere det direkte.

## Fjernede og flyttede API'er

`BufferReaderWriter` er fjernet. Brug `BufferWriter` til at skrive og `BufferReader` til at læse. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` og lignende bevægelseskald er flyttet til `LocalPlayer.CharacterController`.

Du kan læse brugernavnet uden `AccessUserIdentity`. Det er kun `GetUserId()`, der kræver den verdenstilladelse.

## Sådan finder du et API, der er flyttet

Hvis et kald, der før kunne kompileres, nu giver `error CS1061: 'Player' does not contain a definition for 'Username'`, så følg disse trin i rækkefølge.

1. Slå det nye navn op på denne side (`GetUsername()`).
2. Se i CCK's stubs (`CVR.Player`, `WasmScripting.Networking` og de øvrige stubklasser i `Assembly-CSharp.dll`). De viser, hvad gæsten faktisk har adgang til.
3. Hvis du stadig er i tvivl, så slå værtsimporten op i spillets CVR-bindingsklasser (`PlayerBindings`, `PropBindings` osv.). Importnavnene følger gæstens API, så `player.GetUsername()` hedder `Player_fn_GetUsername_1`.

## Se også

[CVR-værtsfunktioner](api/cvr-bindings.md) viser de bindingsnavne, WASM-modulet importerer. [Skriv et WASM-script](authoring.md) gennemgår arbejdsgangen, og [Tilladelser](permissions.md) forklarer, hvorfor læsning af en egenskab kan kaste en undtagelse.
