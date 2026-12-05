---
title: Mga Convention ng API
description: Bakit Get at Set na mga method ang gamit ng mga type ng CVR habang property pa rin ang gamit ng mga type ng Unity, at kung aling bahagi ng WASM API ang lumipat.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

Gumagamit ng mga tahasang `Get*()` at `Set*()` na method ang mga API ng CVR para ipakitang may dagdag na trabaho sa marshalling ng data sa bawat tawag. Karaniwang property access pa rin ang gamit ng mga API ng UnityEngine at ng mga library. Nagbabago pa ang saklaw ng API habang nasa closed testing, at may breaking change paminsan-minsan. Kung biglang naging method ang API na ginagamit mo bilang property, dito mo puwedeng tingnan kung saan ito lumipat.

## Mga API para sa creator sa CCK 4.0.3-Preview.2-WASM

### Mga method ang gamit ng mga type ng CVR

Method ang anumang nagbabalik ng naka-wrap na host object o tumatawid sa hangganan ng VM.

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

May marshalling sa bawat tawag sa pagitan ng host at guest. Mas halata sa method call na may dagdag na trabaho kaysa sa pagbasa ng property. Halimbawa, madaling isulat ang `player.Username` sa loop na paulit-ulit tumatakbo nang hindi napapansing may tawag sa host at balik sa guest sa bawat pagbasa.

### Mga lumang property na ginagamit pa rin

May mga type pa ng CVR na hindi pa nalilipat sa mga method. Halimbawa, may ilang property pa rin ang `CVR.Portal`.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Mga property pa rin sa `CVR.World` ang `Name` at `ContentId`, at puwede silang maging mga `Get*()` na method sa susunod na preview. Sa public-scripting na build ng laro noong 2026-11-28 (build 27001621), nagti-throw ang tatlong host function ng `World` ng `NotImplementedException`.

### Pareho pa rin sa UnityEngine / TMPro

Gumagamit ng mga property ang Unity code, at ganoon pa rin ang mga ito sa mga binding.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Sinusuri ng binder ang saklaw bago magpatakbo ng setter para sa mga property ng Unity na may limitasyon sa saklaw. Kadalasang kailangan ng `CVRScriptScopeContext.Self` para makapagsulat. Tingnan ang [mga gabay sa Mga Pahintulot](permissions.md#rules-of-thumb) para sa mga detalye.

## Mga static na type sa `WasmScripting`

Mga static class sa namespace na `WasmScripting` ang mga helper nito. Mga stub sila ng CCK na kino-compile sa `Assembly-CSharp.dll`.

| Type | Mga miyembro |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (placeholder na walang ibinabalik na aktuwal na manlalaro sa kasalukuyang build ng laro, tingnan ang [Networking](networking.md#authority-patterns)), `Ping` (property), `GetServerStartTime()`, `GetServerUptime()`, delegate na `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Walang helper na `CanUseFileStorage` / `RequestUseFileStorage`. Direktang tawagin ang `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, static na property na `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (direktang sumasagot ang guest module, walang host import), `GetScopeContext(UnityEngine.Object)` at `GetOwnerContext()` (parehong tumatawag sa host). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Pag-pack ng binary data para sa mga mensahe sa network. Tingnan ang [BufferReader at BufferWriter](api/buffer-reader-writer.md). |

May sarili ring mga static na type ang namespace na `CVR`.

| Type | Mga miyembro |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Galaw, gravity, pagtalon, pag-teleport at velocity ng lokal na manlalaro. Nandito na ang mga tawag para sa paggalaw gaya ng `TeleportTo`, `SetPosition` at `SetVelocity`. Tingnan ang [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Para lang sa world. |
| `CVR.CVRInput` | Mga value ng input at mga override. Tingnan ang [CVRInput](api/cvr-input.md). |

## Mga kopya ang mga list at array

Kapag nagbalik ng list o array ang property o method na may binding, gaya ng `Dropdown.options`, `Mesh.vertices` o `Renderer.materials`, bagong kopya ang nakukuha ng script mo sa bawat tawag. Kapag binago mo ang kopya (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`), walang magbabago sa laro. Madali itong makaligtaan kung sanay ka sa karaniwang Unity code. Basahin ang value at ilagay ito sa variable, baguhin ito, tapos i-assign pabalik (`renderer.materials = mats;`). Puwede mo ring gamitin ang sariling method ng type para sa pagbabago (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Iba ang mga object sa loob ng list. Halimbawa, ang isang `Dropdown.OptionData` ay handle sa aktuwal na object, kaya puwede mo itong baguhin mismo.

## Mga API na tinanggal na

Wala na ang `BufferReaderWriter`. Gamitin ang `BufferWriter` sa pagsulat at ang `BufferReader` sa pagbasa. Inilipat ang `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` at mga katulad na tawag para sa paggalaw sa `LocalPlayer.CharacterController`.

Hindi kailangan ang `AccessUserIdentity` para mabasa ang username. Sa `GetUserId()` lang kailangan ang pahintulot na iyon ng world.

## Paano malalaman kung lumipat ang isang API

Kapag ang dati mong nako-compile na tawag ay nag-error na ngayon gamit ang `error CS1061: 'Player' does not contain a definition for 'Username'`, sundin ang mga hakbang na ito.

1. Hanapin sa pahinang ito ang bagong pangalan (`GetUsername()`).
2. Tingnan ang mga stub ng CCK (`CVR.Player`, `WasmScripting.Networking` at iba pang stub class sa `Assembly-CSharp.dll`). Dito mo makikita kung anong API ang available sa guest.
3. Kung hindi pa rin malinaw, hanapin ang host import sa mga CVR binder class ng laro (`PlayerBindings`, `PropBindings`, ...). Sumusunod ang mga pangalan ng import sa guest API, kaya `player.GetUsername()` ang katumbas ng import na `Player_fn_GetUsername_1`.

## Kaugnay na mga pahina

Nasa [Mga Host Function ng CVR](api/cvr-bindings.md) ang mga eksaktong pangalan sa binder na ini-import ng WASM module. Makikita sa [Pagsulat ng WASM Script](authoring.md) ang karaniwang proseso, at ipinapaliwanag sa [Mga Pahintulot](permissions.md) kung bakit puwedeng mag-throw ng exception ang pagbasa ng property.
