---
title: Mga Convention ng API
description: Mga Get at Set na method sa mga type ng CVR, paggamit ng property sa Unity, at mga pagbabagong naglipat ng bahagi ng WASM API.
tags: [wasm, api, conventions]
sourceHash: "eef1bdecd454"
---

Gumagamit ang mga API ng CVR ng mga method na `Get*()` at `Set*()` upang maging malinaw na may dagdag na gastos sa bawat tawag dahil sa marshalling na kailangan sa interop. Sa mga API ng UnityEngine at ng mga library, karaniwan pa rin ang pag-access sa mga property. Habang nagpapatuloy ang closed testing, nagbabago pa ang saklaw ng API at paminsan-minsan ay may pagbabagong nakasisira sa compatibility. Kapag naging method ang dating property, dito makikita kung saan ito inilipat.

## Mga API para sa mga creator sa CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Mga method sa mga type ng CVR [#methods-not-properties-on-cvr-types]

Method ang gamit sa bawat operasyong nagbabalik ng naka-wrap na host object o tumatawid sa hangganan ng VM.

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

Yamang tumatawid ang bawat tawag sa pagitan ng host at guest, kailangan munang i-marshal ang data. Mas lantad ang gawaing iyon sa tawag sa method kaysa sa pagbasa lamang ng property. Kung property ang `player.Username`, halimbawa, madaling basahin ito sa isang loop na sunod-sunod ang pag-ikot nang hindi napapansing kailangang tumawag sa host at bumalik sa guest sa bawat pagbasa.

### Mga dating property na nananatili [#legacy-properties-that-remain]

May mga type pa ng CVR na hindi pa naililipat sa mga method, gaya ng `CVR.Portal`, na mayroon pa ring ilang property.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Property pa rin sa `CVR.World` ang `Name` at `ContentId`, bagaman maaaring maging mga method na `Get*()` ang mga ito sa isa sa mga susunod na preview. Sa build ng public-scripting na may petsang 2026-12-08 (build 27217775), lahat ng tatlong host function ng `World` ay naglalabas ng `NotImplementedException`.

### Mga property sa UnityEngine at TMPro [#unityengine--tmpro-unchanged]

Pinananatili ng mga binding ang mga property na ginagamit sa Unity code.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Kapag may paghihigpit sa saklaw ang isang property ng Unity, sinusuri muna ng binder ang saklaw bago payagang tumakbo ang setter. Kadalasang kailangan ang `CVRScriptScopeContext.Self` para magsulat sa property. Nasa [mga gabay sa Mga Pahintulot](permissions.md#rules-of-thumb) ang detalye ng mga tuntuning ito.

## Mga static na type sa `WasmScripting` [#static-types-in-wasmscripting]

Nasa mga static class ng namespace na `WasmScripting` ang mga helper. Mga stub ng CCK ang mga class na ito at isinasama ang mga ito sa pag-compile ng `Assembly-CSharp.dll`.

| Uri | Mga member |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (placeholder na walang ibinabalik na aktuwal na manlalaro sa kasalukuyang build ng laro, ayon sa [Networking](networking.md#authority-patterns)), `Ping` (property), `GetServerStartTime()`, `GetServerUptime()` at delegate na `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize` at `GetTotalCapacity`. Dahil walang helper na `CanUseFileStorage` / `RequestUseFileStorage`, direktang tawagin ang `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, static na property na `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (sa loob mismo ng guest module kinukuha ang resulta, kaya walang host import), `GetScopeContext(UnityEngine.Object)` at `GetOwnerContext()` (parehong tumatawag sa host). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Pag-pack ng mga mensahe sa network bilang binary data. Nasa [BufferReader at BufferWriter](api/buffer-reader-writer.md) ang mga detalye. |

May mga static na type din sa namespace na `CVR`.

| Uri | Mga member |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Paggalaw, gravity, pagtalon, pag-teleport at velocity ng lokal na manlalaro. Dito na matatagpuan ang mga tawag para sa paggalaw, gaya ng `TeleportTo`, `SetPosition` at `SetVelocity`. Nasa [LocalPlayer.CharacterController](api/character-controller.md) ang mga detalye. |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Sa world lamang magagamit. |
| `CVR.CVRInput` | Mga value at override para sa input. Nasa [CVRInput](api/cvr-input.md) ang mga detalye. |

## Mga kopya ng list at array [#lists-and-arrays-are-copies]

Sa tuwing nagbabalik ng list o array ang isang property o method na may binding, gaya ng `Dropdown.options`, `Mesh.vertices` o `Renderer.materials`, bagong kopya ang natatanggap ng script. Kapag binago ang kopyang iyon (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`), walang nagbabago sa laro. Madaling makaligtaan ang kilos na ito kapag sanay sa karaniwang Unity code. Ilagay ang binasang value sa isang variable, baguhin ito at i-assign ito pabalik (`renderer.materials = mats;`). Maaari ring gamitin ang method ng mismong type para sa pagbabago (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Sa loob ng list, may mga handle sa mismong mga object. Halimbawa, handle sa aktuwal na object ang isang `Dropdown.OptionData`, kaya may epekto ang direktang pagbabago rito.

## Mga inalis na API [#known-removed-surface]

Inalis na ang `BufferReaderWriter`, kaya gamitin ang `BufferWriter` sa pagsulat at ang `BufferReader` sa pagbasa. Ang mga tawag para sa paggalaw, gaya ng `LocalPlayer.SetPosition`, `SetVelocity` at `SetRotation`, ay inilipat sa `LocalPlayer.CharacterController`.

Mababasa ang username kahit walang `AccessUserIdentity`. Kailangan lamang ang pahintulot na iyon ng world sa pagtawag sa `GetUserId()`.

## Pagtukoy sa bagong lokasyon ng API [#how-to-tell-if-a-surface-has-moved]

Kung hindi na nako-compile ang isang tawag na dating gumagana at lumalabas ang `error CS1061: 'Player' does not contain a definition for 'Username'`, sundin ang mga hakbang sa ibaba ayon sa pagkakasunod.

1. Hanapin sa pahinang ito ang pangalan ng API matapos itong ilipat (`GetUsername()`).
2. Suriin ang mga stub ng CCK (`CVR.Player`, `WasmScripting.Networking` at iba pang stub class sa `Assembly-CSharp.dll`). Ang mga stub na ito ang batayan kung aling API ang magagamit ng guest.
3. Kung hindi pa rin malinaw, hanapin ang host import sa mga binder class ng CVR sa laro (`PlayerBindings`, `PropBindings`, ...). Nakabatay sa guest API ang mga pangalan ng import, kaya ang import para sa `player.GetUsername()` ay `Player_fn_GetUsername_1`.

## Mga kaugnay na pahina [#related]

Nakalista sa [Mga Host Function ng CVR](api/cvr-bindings.md) ang mismong mga pangalan sa binder na ini-import ng WASM module. Inilalarawan sa [Pagsulat ng WASM Script](authoring.md) ang karaniwang proseso ng paggawa ng script, at ipinapaliwanag sa [Mga Pahintulot](permissions.md) kung bakit maaaring maglabas ng exception ang pagbasa sa isang property.
