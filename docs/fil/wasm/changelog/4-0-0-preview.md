---
title: Mga preview build ng 4.0.0
description: Mga build ng WASM CCK mula 4.0.0 Preview.11.WASM.1 hanggang Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Ito ang mga preview build para sa closed testing, mula sa unang labas ng WASM hanggang sa huling build ng `Preview.27`. Nasa ibaba ang mga pinakabagong entry.

## 4.0.0-Preview.11.WASM.1

Unang build na ibinigay sa grupo para sa closed testing ng WASM.

**Post ng dev**

Idinagdag ang component na `CVRDataStore`. Wala itong binding at para lang ito sa mga modder. Idinagdag ang `TimeSinceAFK` sa `CVRParameterStream` at ang `DisplayGroupDetailPage` sa `CVRInteractable`. Nagkaroon ng preview ng panorama sa build panel at binago ang pag-capture ng portal para sa mga bagong panorama ng portal na may depth. Nilalaktawan ang validation ng paggamit ng VRAM para sa mga world.

Inayos ang autofix ng `CVRInteractable` para sa mga network ID na nagkakasalungat. Inayos ang proseso ng pag-upload. May status na sa server para sa bawat file at may bagong upload endpoint na tumatanggap ng mga update sa variable at partial upload. Binago ang test mode para mauna ang pagproseso ng content bago ang mga lifetime event. Inayos ang error ng LTCGI adapter kapag gamit ang pinakabagong LTCGI.

**WASM**

Inayos ang pag-test sa Play Mode. Puwede nang tumawag ang `CVRInteractable` ng method sa WASM. Tawagin ang `TriggerScriptEvent` sa `WasmBehaviour` mo at ipasa ang pangalan ng method. Dapat may `[ExternallyVisible]` ang method. Awtomatikong dina-download at ine-extract ang WASM module sa `%APPDATA%` (sa `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` sa mga sumunod na bersiyon).

**[nakumpirma]** Kasama ang Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`). May mga native library para sa Windows, Linux, macOS-x64 at macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Post ng dev**

Inayos ang pag-test ng mga world nang lokal o sa Play Mode. Dati, hindi ito gumagana dahil ina-unload ang mga orihinal na scene. **WASM.** Gumagawa ang isang `MenuItem` ng `WasmBehaviour` gamit ang simpleng template.

## 4.0.0-Preview.11-WASM.3

**Post ng dev**

**WASM.** In-update ang module para gumana ang Interactable.

## 4.0.0-Preview.11-WASM.4

WASM ang branch. **20022802** ang Build ID.

**Post ng dev**

Inantala ang `EnvConfig` para maiwasan ang crash kapag nagpapalit ng build target habang nagbubukas ang editor. **WASM.** Posibleng naayos na ang maling pag-initialize ng WASM sa mga world build, sa lokal na testing at sa karaniwang pag-upload.

**[nakumpirma]** Ibinalik ang pag-initialize ng `WasmScriptingBridge` na ginagamit ng code ng mga event sa mga sumunod na build.

## 4.0.0-Preview.11-WASM.5

WASM ang branch. **20023329** ang Build ID.

**Post ng dev**

Gumagana na ang `OnBecameVisible` at `OnBecameInvisible`. Idinagdag ang `LocalPlayer.GetPosition()` at `GetRotation()`.

## 4.0.0-Preview.11-WASM.6

**Post ng dev**

Inayos ang world build na nakakasira ng data ng lightmapping ng target na scene. **WASM.** Idinagdag ang project descriptor component. Posibleng gumana sa Linux, pero wala pang test.

## 4.0.0-Preview.12-WASM.8

Nilaktawan ang 7. Ayon sa archive, walang inilabas na pampublikong build.

**Post ng dev**

**WASM.** Inayos ang `CCKWasmProjectDescriptor`. Idagdag ito sa root ng content para magamit mo ang toggle ng debugging, sapilitang pagsama ng mga script, mga define ng project at pag-override ng external project directory. May mga karagdagang pag-aayos para sa Linux. Idinagdag ang option na "Verbose Wasm Build".

## 4.0.0-Preview.12-WASM.9

**Post ng dev**

**WASM.** Ginawa ulit ang mga link gamit ang inayos na `WasmBinder`. In-update ang bersiyon ng module.

## 4.0.0-Preview.12-WASM.10

NAK ang pansamantalang branch. **20249206** ang Build ID.

**Post ng dev**

Idinagdag ang `LocalPlayer.Get/SetVelocity` at ang mga property na `LocalPlayer.Get/Set` para sa posisyon, rotation at velocity.

Inayos ang source generator ng serializer. Gumagana na ang mga `WasmBehaviour` na nasa namespace at tama na ang paghawak ng serializer sa mga auto-property ng instance. Naayos din ang pagpalya ng AssetBundle build dahil sa "unserializable types" sa nabuong shadow class.

**[konteksto]** Pansamantalang inilabas ito sa branch na `NAK` dahil nagkaproblema ulit ang build configuration ng WASM branch.

## 4.0.0-Preview.12-WASM.12

Nilaktawan ang 11.

**Post ng dev**

Idinagdag ang mga event na `OnPortalCreated(Portal portal)` at `OnPortalDestroyed(Portal portal)`. Nilagyan ng mga binding ang `CustomRenderTexture`, `Texture2DArray` at `Texture3D`.

Binago ang pag-initialize at pag-deserialize ng WasmBehaviour at ang pagtawag sa mga method nito. **Hindi na kailangan ng reflection** sa panig ng module. Idinagdag ang toggle na `Enable Reflection` sa project descriptor kung kailangan mo pa rin ito.

## 4.0.0-Preview.12-WASM.13

WASM ang branch. **20599241** ang Build ID.

**Post ng dev**

Inayos ang pag-serialize ng `List<Object>` at `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14

WASM ang branch. Ginamit ulit ang Build ID na **20599241**.

**Post ng dev**

**Idinagdag ang sistema ng mga pahintulot.** May ilang dating gumagana na sadyang pinatigil, gaya ng `Instantiate` sa mga prop at avatar. Karamihan sa mga pumalya ay di-sinasadya dahil may mga binding pa na hindi tugma sa default na pahintulot.

Hindi na pinapatigil ang VM kapag nagta-throw ng exception ang isang binding. Ipinapasa ang exception sa guest at doon ito tina-throw. Idinagdag ang serialization ng struct na nakaligtaan dati. Inayos ang maling paggana ng attribute na `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15

**Post ng dev**

Inayos ang pagpalya ng serialization ng `sbyte`. Awtomatikong inaalis sa WASM module build ang mga attribute na para lang sa Unity Editor (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`). Gamitin ang define na `UNITY_EDITOR_ATTRIBUTES` kung gusto mong isama ang mga ito.

## 4.0.0-Preview.13-WASM.16

WASM ang branch. **20913710** ang Build ID.

**Post ng dev**

Inayos ang paghawak sa `WasmBehaviour` gamit ang `Instantiate`, `AddComponent` at `GetComponent`. Nagbabalik na ang `GetComponent` ng object na ang aktuwal na type ay katumbas ng type ng nakuhang component.

**Idinagdag ang API na `CVRInput`.** May sarili nang input module ang WASM. Puwedeng mag-set ng input ang mga script ng world at ng sarili mong avatar. Inayos din ang `FileStorage` para makagawa ito ng mga directory na ginagamit nito.

## 4.0.0-Preview.13-WASM.17

WASM ang branch. **20940079** ang Build ID.

**Post ng dev**

Inayos ang mga VR input na hindi gumagana sa WASM input module. Inayos ang `FileStorage` na nagbabalik ng file na may null na pointer.

## 4.0.0-Preview.13-WASM.18

WASM ang branch. **21097861** ang Build ID.

**Post ng dev**

Inayos ang mga binding ng `GraphicsBuffer` na kailangan ng mga compute shader. Idinagdag ang mga binding ng `GeometryUtility` at `CVRCamera`. Idinagdag ang mga define para tumakbo sa mga context na Avatar, Prop at World (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Post ng dev**

Inayos ang conflict ng `Newtonsoft.Json` assembly na kasama sa CCK sa ibang mga `Newtonsoft.Json` assembly.

## 4.0.0-Preview.16-WASM.18.1

**Post ng dev**

Inayos ang pag-upload sa mga bersiyon ng Unity 2022.

## 4.0.0-Preview.16-WASM.19

**Post ng dev**

Idinagdag ang `Unity.Mathematics` sa WASM module. Inayos ang pagkasira ng module kapag may mga type na puwedeng i-serialize na may higit sa isang partial definition. Inalis ang requirement na "reflection must be enabled" sa ilang bahagi ng runtime.

## 4.0.0-Preview.16-WASM.20

**Post ng dev**

Inayos ang mga behaviour na hindi gumagana kapag hindi direktang nagmamana sa `WasmBehaviour`. Inilapat din sa `Object.Instantiate` ang mga pag-aayos para gumana ito nang walang reflection.

## 4.0.0-Preview.16-WASM.20.1

**Post ng dev**

Inayos ang mga event sa laro na hindi gumagana.

## 4.0.0-Preview.16-WASM.20.2

**Post ng dev**

Inayos ang problema kaya gumagana na ulit ang mga event ng `WasmBehaviour`.

## 4.0.0-Preview.16-WASM.21

**Post ng dev**

Binago ang serialization at naglagay ng test framework para mahuli ang mga problemang bumabalik dahil sa pagbabago ng code. Idinagdag ang serialization ng `UnityEvent` sa mga `WasmBehaviour`. **Sa loob lang ng sarili mong code** ito magagamit. Para ito sa mga drag-and-drop na prefab na puwedeng ikonekta ng mga user na hindi gumagamit ng WASM. Inayos ang mga method ng `GetComponent` na hindi pa gumagana kapag naka-disable ang reflection.

## 4.0.0-Preview.22-WASM.22

WASM ang branch. **22346714** ang Build ID.

**Post ng dev**

Idinagdag ang mga event ng `ISerializableCallbackReceiver` (OnBeforeSerialize / OnAfterDeserialize).

**Idinagdag ang API na `WorldPermissions`.** Puwede mong tingnan ang kasalukuyang mga pahintulot at humiling ng pagbabago nang isang beses kada session. Idinagdag sa WasmBehaviour ang event na `OnWorldPermissionsChanged`. **Kailangan na ang pahintulot na User Identity para sa `UserId` at `Username`.** Kontrolado ang File Storage ng mga pahintulot na File Storage, Read Raw Files at File Storage Limit. Inilipat ang path ng storage ng file ng world sa `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Idinagdag ang UI ng World Permissions. Buksan ang World Details menu, tapos ang Permissions. Puwedeng humiling ang isang world nang isang beses kada session gamit ang `WorldPermissions.RequestPermissions(...)`.

DarkRift client ID na ang ginagamit para makilala ang mga manlalaro sa network. Dati, hash ng GUID ng manlalaro ang gamit. Binago ang pamamahala sa mga handle ng WASM access manager. **Gumagamit na ng epoch interruption ang VM para magpatupad ng limitasyon**, na mas mabilis kaysa Wasmtime fuel. Pinasimple ang code ng serialization at inalis ang mga magic number.

## 4.0.0-Preview.27-WASM.23

`feature_wasm` ang branch. **22724834** ang Build ID.

**Post ng dev**

Magagamit na ng mga world ang tatlong bagong API sa **Prop** na `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` at `ResetCollisionExcludeLayers()`. Ginawa rin ang mga ito para sa mga avatar, pero hindi pa maayos ang mga binding.

## 4.0.0-Preview.27-WASM.24

`feature_wasm` ang branch. **22727107** ang Build ID.

**Post ng dev**

Idinagdag ang **API na `WasmUtils`**.

| Signature |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Kapag nag-throw ng exception ang isang binding, kasama na ang pangalan ng binding class sa log ng Unity. Hindi mo na kailangang lagyan ng try/catch ang bawat tawag mula sa guest.

## 4.0.0-Preview.27-WASM.25

`feature_wasm` ang branch. **22791065** ang Build ID.

**Post ng dev**

May mga idinagdag sa **LocalPlayer** na para lang sa world.

| Miyembro | Mga tala |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Gumagamit ng `Physics.IgnoreCollision` para sa lahat ng collider ng manlalaro. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Itinatago ng head-hiding system ang ulo ng lokal na manlalaro kapag tumakbo ang `OnPreCull` ng camera na ipinasa mo. |
| `Respawn()` | Wala |

Idinagdag ang mga method na `SetPropVisibility(bool)` at `SetPlayerVisibility(bool)` sa bagong **WorldSettings** API na para lang sa world. Pareho ang epekto ng mga ito sa `CVRWorld.SetPlayerPropVisibility` at `SetPlayerRemotePlayerVisibility`. Inalis ang mga stub na `CanUseFileStorage` at `RequestUseFileStorage` na wala nang gamit sa `FileStorage`.

**[nakumpirma]** Wala na sa kasalukuyang `FileStorage` shim ng CCK ang mga helper na `CanUseFileStorage` at `RequestUseFileStorage`. Tawagin ang `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` at tingnan ang `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` sa `OnWorldPermissionsChanged` bago gumamit ng storage ng file.

## 4.0.0-Preview.27-WASM.26

`feature_wasm` ang branch. **22792582** ang Build ID.

**Post ng dev**

| API | Miyembro | Mga tala |
| --- | --- | --- |
| **LocalPlayer** (para lang sa world) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Mas mahusay at mas tiyak ang resulta kaysa sa magkasunod na tawag sa `SetPosition` at `SetRotation`. I-set ang `updateGround = true` para kalkulahin ulit ang pagkakakabit sa lupa o platform. |
| **LocalPlayer** (para lang sa world) | `SignalDiscontinuity()` | Tawagin ito pagkatapos mong ilipat ang manlalaro. Lalaktawan ng dynamics ng avatar at interpolation ng remote na manlalaro ang galaw sa pagitan ng dalawang posisyon. Diretso itong mag-snap sa bagong puwesto sa paningin ng mga lokal at remote na manlalaro. |
| **Networking** | `long GetServerStartTime()` | Unix timestamp (ms) ng pagsisimula ng server. |
| **Networking** | `long GetServerUptime()` | Tagal ng pagtakbo ng server (ms). |

## 4.0.0-Preview.27-WASM.27

`feature_wasm` ang branch. **22810120** ang Build ID.

> *"Maraming breaking change sa mga kasalukuyang API sa build na ito. Gaya ng nabanggit namin dati, nasa unang yugto pa tayo ng pagdisenyo at development. Madalas ang ganitong mga pagbabago, at karaniwan ay kailangan mong mag-compile ulit at ayusin ang code mo kapag nagbago ang mga API."*

**Breaking change. Naging mga method na `Get*()` ang mga property.** Ayon sa team, ginawa ito para mas halata ang gastos ng marshalling. Sa mga API lang na galing sa CVR ito ipinapatupad. Pinag-uusapan pa ang isa pang refactor. Posibleng lagyan ng suffix na `Api` ang lahat ng CVR API (gaya ng `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`) para maiwasan ang mga conflict sa pangalan ng `UnityEngine.Avatar` at ng `CVRAvatar` component.

**Refactor ng Prop**

| Dati | Ngayon |
| --- | --- |
| Property na `Spawner` | `GetSpawner()` |
| Property na `RootObject` | `GetRootObject()` |
| Property na `RootTransform` | `GetRootTransform()` |
| Property na `Name` | `GetName()` |
| Property na `ContentId` | `GetContentId()` |

**Refactor ng Player**

| Dati | Ngayon |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Refactor ng Avatar**

| Dati | Ngayon |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Idinagdag din sa **Avatar** ang `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` at `ResetCollisionExcludeLayers()`.

Gumagana na ang API na `CVR.Avatar` at mga binding nito (halimbawa, `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). Inayos ang mga lifetime check na pumapalya mula nang baguhin ang paghawak sa mga handle ng access manager. **Inalis ang `Username` sa mga sakop ng pahintulot na User Identity sa world.** Hindi na kailangan ng `GetUsername()` ang `AccessUserIdentity`, pero kailangan pa rin ito ng `GetUserId()`. Idinaan sa exception interop ang mga binding ng Avatar, Prop at Player. Kasama na rin ang pangalan ng binding class sa log kapag may exception mula sa binding.
