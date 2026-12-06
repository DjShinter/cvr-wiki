---
title: Mga preview build ng CCK 4.0.0
description: Hanay ng mga preview build ng WASM CCK 4.0.0 mula Preview.11.WASM.1 hanggang Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Saklaw ng talaang ito ang mga preview build para sa saradong testing, mula sa unang labas ng WASM hanggang sa huling build ng `Preview.27`. Nasa ibaba ang pinakabagong mga entry.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

Ito ang unang build na ipinamahagi sa grupong nagsasagawa ng saradong testing ng WASM.

**Tala ng developer**

Idinagdag ang component na `CVRDataStore` para lamang sa mga modder, at wala itong anumang binding. Idinagdag din ang `TimeSinceAFK` sa `CVRParameterStream` at ang `DisplayGroupDetailPage` sa `CVRInteractable`. May preview na ng panorama sa build panel, at inangkop ang pag-capture ng portal sa mga bagong panorama ng portal na may depth. Nilalaktawan ang pagsusuri sa paggamit ng VRAM kapag world ang bina-build.

Inayos ang awtomatikong pagwawasto ng `CVRInteractable` sa magkakasalungat na network ID. Sa pag-upload, may status na sa server para sa bawat file at may bagong endpoint na sumusuporta sa pag-update ng mga variable at sa bahagyang pag-upload. Binago ang test mode upang maproseso muna ang content bago mangyari ang mga lifetime event. Inayos din ang error sa LTCGI adapter kapag ginagamit ang pinakabagong bersiyon ng LTCGI.

**WASM**

Inayos ang pag-test sa Play Mode. Makakatawag na ang `CVRInteractable` sa isang method sa WASM sa pamamagitan ng `TriggerScriptEvent` sa `WasmBehaviour`. Ipasa ang pangalan ng method sa tawag at tiyaking may attribute na `[ExternallyVisible]` ang method. Awtomatikong dina-download at ine-extract ang WASM module sa `%APPDATA%` (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` sa mga sumunod na bersiyon).

**[nakumpirma]** Kasama sa build ang Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`), pati ang mga native library para sa Windows, Linux, macOS-x64 at macOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Tala ng developer**

Naayos ang pag-test ng mga world nang lokal at sa Play Mode, na dating nabibigo dahil ina-unload ang mga orihinal na scene. **WASM.** May `MenuItem` na bumubuo ng `WasmBehaviour` mula sa isang payak na template.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Tala ng developer**

**WASM.** Gumagana na ang Interactable matapos i-update ang module.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

Branch na WASM, Build ID na **20022802**.

**Tala ng developer**

Ipinagpaliban ang pag-initialize ng `EnvConfig` upang maiwasan ang crash kapag nagpapalit ng build target habang nagbubukas ang editor. **WASM.** Posibleng naayos na ang problema sa pag-initialize ng WASM kapag nagbi-build ng world para sa lokal na testing o karaniwang pag-upload.

**[nakumpirma]** Muling gumagana ang pag-initialize ng `WasmScriptingBridge`, na tinutukoy ng code para sa mga event sa mga sumunod na build.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

Branch na WASM, Build ID na **20023329**.

**Tala ng developer**

Ikinonekta ang `OnBecameVisible` at `OnBecameInvisible`, at idinagdag ang `LocalPlayer.GetPosition()` at `GetRotation()`.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Tala ng developer**

Inayos ang problema sa pag-build ng world na sumisira sa lightmapping data ng target na scene. **WASM.** Idinagdag ang project descriptor component. Posibleng suportado na ang Linux, bagaman hindi pa ito nasubukan.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

Nilaktawan ang build 7 dahil, ayon sa archive, hindi ito inilabas sa publiko.

**Tala ng developer**

**WASM.** Inayos ang `CCKWasmProjectDescriptor`. Idagdag ito sa root ng content upang magamit ang toggle para sa debugging, matiyak na kasama ang mga tinukoy na script, magtakda ng mga define ng project o mag-override gamit ang folder ng external na project. May mga karagdagang pag-aayos para sa suporta sa Linux at idinagdag ang opsyong “Verbose Wasm Build”.

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Tala ng developer**

**WASM.** Muling binuo ang mga link gamit ang itinamang `WasmBinder` at in-update ang bersiyon ng module.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Pansamantalang branch na NAK, Build ID na **20249206**.

**Tala ng developer**

Idinagdag ang `LocalPlayer.Get/SetVelocity`, pati ang mga property na `LocalPlayer.Get/Set` para sa posisyon, rotation at velocity.

Sa pag-aayos ng source generator ng serializer, gumana na ang mga `WasmBehaviour` na nakapaloob sa namespace at tama na ang pagproseso sa mga auto-property ng instance. Naayos din ang problema sa pag-build ng AssetBundle na dulot ng mga type na hindi ma-serialize sa nabuong shadow class.

**[konteksto]** Sa branch na `NAK` pansamantalang inilabas ang build na ito dahil muling nagkaproblema sa configuration ng build sa branch na WASM.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

Nilaktawan sa talaan ang build 11.

**Tala ng developer**

Kasama sa mga idinagdag ang mga event na `OnPortalCreated(Portal portal)` at `OnPortalDestroyed(Portal portal)`, pati ang mga binding para sa `CustomRenderTexture`, `Texture2DArray` at `Texture3D`.

Matapos baguhin ang pag-initialize at pag-deserialize ng WasmBehaviour at ang pagtawag sa mga method nito, **hindi na kailangan ng reflection** sa module. Idinagdag ang toggle na `Enable Reflection` sa project descriptor para sa mga kasong kailangan pa rin ito.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

Branch na WASM, Build ID na **20599241**.

**Tala ng developer**

Naayos ang pag-serialize ng `List<Object>` at `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

Branch na WASM, muling ginamit ang Build ID na **20599241**.

**Tala ng developer**

**Bagong sistema ng mga pahintulot.** Sadyang pinatigil ang ilang dating gumagana, gaya ng `Instantiate` sa mga prop at avatar. Karamihan sa mga nasira ay hindi sinasadya dahil hindi pa angkop ang mga default na pahintulot sa lahat ng binding.

Kapag naglalabas ng exception ang isang binding, patuloy na tumatakbo ang VM dahil ipinapasa ang exception sa guest at doon ito inilalabas. Idinagdag ang suporta sa pag-serialize ng struct, na nakaligtaan dati, at inayos ang problema sa attribute na `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Tala ng developer**

Naayos ang pag-serialize ng `sbyte`. Hindi na kasama sa nabuong WASM module ang mga attribute na para lamang sa Unity Editor (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) maliban kung naka-enable ang define na `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

Branch na WASM, Build ID na **20913710**.

**Tala ng developer**

Inayos ang paghawak sa `WasmBehaviour` sa `Instantiate`, `AddComponent` at `GetComponent`. Nagbabalik na rin ang `GetComponent` ng object na ang aktuwal na type ay tugma sa type ng nakuhang component.

**Bagong API na `CVRInput`.** May sarili nang input module ang WASM, kaya makapagtatakda ng input ang mga script ng world at ng sariling avatar ng lokal na manlalaro. Inayos din ang `FileStorage` upang magawa nito ang mga folder na kailangan nito.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

Branch na WASM, Build ID na **20940079**.

**Tala ng developer**

Gumagana na ang mga VR input sa input module ng WASM, at inayos din ang problemang nagbabalik ang `FileStorage` ng file na may null na pointer.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

Branch na WASM, Build ID na **21097861**.

**Tala ng developer**

Naayos ang mga binding ng `GraphicsBuffer` na kailangan para sa mga compute shader. Idinagdag din ang mga binding para sa `GeometryUtility` at `CVRCamera`, pati ang mga define para sa pagpapatakbo sa mga context ng avatar, prop at world (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Tala ng developer**

Naayos ang pagsasalungatan ng `Newtonsoft.Json` assembly na kasama sa CCK at ng ibang `Newtonsoft.Json` assembly.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Tala ng developer**

Gumagana na ang pag-upload sa mga bersiyon ng Unity 2022.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Tala ng developer**

Isinama ang `Unity.Mathematics` sa WASM module at inayos ang problemang nasisira ang module kapag may mga type na puwedeng i-serialize at may higit sa isang partial definition. Hindi na rin kailangang i-enable ang reflection sa ilang bahagi ng code na tumatakbo sa runtime.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Tala ng developer**

Gumagana na ang mga behaviour na di-tuwirang nagmamana sa `WasmBehaviour`, at inilapat din sa `Object.Instantiate` ang mga pag-aayos para gumana ito kahit naka-disable ang reflection.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Tala ng developer**

Naibalik ang paggana ng mga event sa laro.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Tala ng developer**

Gumagana na muli ang lahat ng event ng `WasmBehaviour`.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Tala ng developer**

Binago ang serialization at nagdagdag ng test framework upang matukoy kung may nasirang dating gumagana. Maaari nang i-serialize ang `UnityEvent` sa mga `WasmBehaviour`, **sa sariling code lamang**. Para ito sa mga prefab na naidaragdag gamit ang drag and drop at maaaring ikonekta ng mga user na hindi gumagamit ng WASM. Inayos din ang mga method ng `GetComponent` na hindi pa gumagana kapag naka-disable ang reflection.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

Branch na WASM, Build ID na **22346714**.

**Tala ng developer**

Kasama na ang mga event ng `ISerializableCallbackReceiver` (OnBeforeSerialize at OnAfterDeserialize).

**Bagong API na `WorldPermissions`.** Maaaring tingnan ang kasalukuyang mga pahintulot at humiling ng pagbabago nang isang beses bawat session. Idinagdag din ang event na `OnWorldPermissionsChanged` sa WasmBehaviour. **Kailangan ang pahintulot na User Identity para magamit ang `UserId` at `Username`.** Nakasalalay naman ang paggamit ng File Storage sa mga pahintulot na File Storage, Read Raw Files at File Storage Limit. Inilipat ang path ng storage ng file ng world sa `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. May bago ring interface para sa mga pahintulot sa world sa ilalim ng Permissions sa World Details. Maaaring magpakita ang isang world ng prompt para sa pahintulot nang isang beses bawat session gamit ang `WorldPermissions.RequestPermissions(...)`.

DarkRift client ID na ang gamit upang tukuyin ang mga manlalaro sa network, na dati ay tinutukoy gamit ang hash ng GUID ng manlalaro. Muling binuo ang pamamahala ng mga handle sa WASM access manager. **Epoch interruption na ang ginagamit sa pagpapatupad ng mga limitasyon ng VM** dahil mas mahusay ang performance nito kaysa Wasmtime fuel. Pinasimple rin ang code ng serialization at inalis ang mga magic number.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Branch na `feature_wasm`, Build ID na **22724834**.

**Tala ng developer**

Magagamit na ng mga world ang tatlong bagong API ng **Prop** na `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` at `ResetCollisionExcludeLayers()`. Binuo rin ang mga ito para sa mga avatar, ngunit hindi pa maayos ang pagkaka-bind.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Branch na `feature_wasm`, Build ID na **22727107**.

**Tala ng developer**

Idinagdag ang **API na `WasmUtils`** na may sumusunod na mga method.

| Signature ng method |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Kapag naglabas ng exception ang isang binding, itinatala na sa log ng Unity kung aling binding class ang pinagmulan. Dahil dito, hindi na kailangang balutin ng try/catch ang bawat tawag mula sa guest.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Branch na `feature_wasm`, Build ID na **22791065**.

**Tala ng developer**

Idinagdag sa **LocalPlayer** ang sumusunod na mga member na para lamang sa world.

| Member | Paglalarawan |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Tinatawag ang `Physics.IgnoreCollision` para sa lahat ng collider ng manlalaro. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Kapag tinawag ang `OnPreCull` ng camera na ipinasa sa method, itinatago ng system ang ulo ng lokal na manlalaro. |
| `Respawn()` | Wala |

Kasama sa bagong API na **WorldSettings**, na para lamang sa world, ang `SetPropVisibility(bool)` at `SetPlayerVisibility(bool)`. Katumbas ng mga ito ang epekto ng `CVRWorld.SetPlayerPropVisibility` at `SetPlayerRemotePlayerVisibility`, ayon sa pagkakasunod. Ang mga stub na `CanUseFileStorage` at `RequestUseFileStorage` ay inalis sa `FileStorage` dahil wala nang gamit ang mga ito.

**[nakumpirma]** Sa kasalukuyang shim ng CCK para sa `FileStorage`, wala na ang mga helper na `CanUseFileStorage` at `RequestUseFileStorage`. Humiling ng pahintulot sa pamamagitan ng `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` at suriin ang `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` sa `OnWorldPermissionsChanged` upang magamit lamang ang storage ng file kapag pinapayagan ito.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Branch na `feature_wasm`, Build ID na **22792582**.

**Tala ng developer**

| API | Member | Paglalarawan |
| --- | --- | --- |
| **LocalPlayer** (para lamang sa world) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Mas episyente at mas madaling matukoy ang magiging resulta kaysa kapag magkasunod na tinatawag ang `SetPosition` at `SetRotation`. Itakda ang `updateGround = true` upang kalkulahin muli kung paano nakakabit ang manlalaro sa lupa o platform. |
| **LocalPlayer** (para lamang sa world) | `SignalDiscontinuity()` | Tawagin matapos ilipat ang manlalaro. Lalaktawan ng dynamics ng avatar at ng interpolation para sa remote na manlalaro ang galaw sa pagitan ng dalawang posisyon, kaya diretsong lilipat sa bagong posisyon ang avatar sa paningin ng lokal at remote na mga manlalaro. |
| **Networking** | `long GetServerStartTime()` | Unix timestamp ng pagsisimula ng server, sa ms. |
| **Networking** | `long GetServerUptime()` | Tagal nang tumatakbo ang server, sa ms. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Branch na `feature_wasm`, Build ID na **22810120**.

> *"Maraming breaking change sa mga kasalukuyang API sa build na ito. Gaya ng nabanggit na, nasa unang yugto pa ang pagdidisenyo at pagbuo, kaya madalas mangyayari ang ganitong mga pagbabago. Kapag nagbago ang mga API, karaniwang kailangang i-compile muli at bahagyang ayusin ang code."*

**Breaking change sa mga property na pinalitan ng mga method na `Get*()`.** Ayon sa team, mas madaling makita sa ganitong anyo ang kailangan pang pagproseso para sa marshalling. Sa mga API na ibinibigay ng CVR lamang ito ipinapatupad, kaya hindi saklaw ang mga API ng UnityEngine at ng mga library. Pinag-uusapan din ang isa pang pagbabago sa pagkakaayos ng code. Maaaring lagyan ng suffix na `Api` ang lahat ng CVR API (gaya ng `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi` at `CloneApi`) upang maiwasan ang salungatan ng pangalan sa `UnityEngine.Avatar` at sa component na `CVRAvatar`.

**Mga pagbabago sa Prop**

| Dating anyo | Bagong anyo |
| --- | --- |
| Property na `Spawner` | `GetSpawner()` |
| Property na `RootObject` | `GetRootObject()` |
| Property na `RootTransform` | `GetRootTransform()` |
| Property na `Name` | `GetName()` |
| Property na `ContentId` | `GetContentId()` |

**Mga pagbabago sa Player**

| Dating anyo | Bagong anyo |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Mga pagbabago sa Avatar**

| Dating anyo | Bagong anyo |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Kasama rin sa mga idinagdag sa **Avatar** ang `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` at `ResetCollisionExcludeLayers()`.

Naiugnay na ang API na `CVR.Avatar` at ang mga binding nito, kaya gumagana na ang mga tawag gaya ng `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Inayos ang mga pagsusuri sa lifetime na hindi gumagana nang tama mula nang baguhin ang pamamahala ng mga handle sa access manager. **Inalis ang `Username` sa saklaw ng pahintulot na User Identity sa world**, kaya hindi na kailangan ng `GetUsername()` ang `AccessUserIdentity`, bagaman kailangan pa rin ito ng `GetUserId()`. Binalot na sa exception interop ang mga binding ng Avatar, Prop at Player, at kapag may exception mula sa binding, kasama na sa log kung aling binding class ang pinagmulan.
