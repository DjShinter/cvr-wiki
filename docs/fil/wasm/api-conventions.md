---
title: Mga Convention ng API
description: "WASM API ng ChilloutVR: mga Get at Set method sa CVR type, property sa Unity type, mga namespace na dapat i-import at mga listahang kopya."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

Gumagamit ang mga type ng CVR sa WASM API ng mga method na `Get` at `Set`, habang pinananatili ng mga type ng Unity ang karaniwang mga property sa Unity. Inilalarawan dito ang mga anyong iyon, ang mga namespace na kailangang i-import, ilang pagkakaiba sa karaniwang Unity code at ang mga pangalang nagbago sa mga kamakailang release ng CCK. Nagbabago pa ang API habang nasa closed testing, kaya sangguniin ang pahinang ito kapag hindi na nako-compile ang isang tawag na gumagana dati.

## Mga method sa mga type ng CVR [#methods-on-cvr-types]

Halos lahat ng member sa mga type ng CVR (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` at iba pa) na nagbabalik ng data ng laro ay mga method, kaya makikita mismo sa code na humihingi ng sagot sa laro ang bawat tawag. Basahin ang isang value nang isang beses bawat frame at itago sa lokal na variable sa halip na paulit-ulit na tawagin ang parehong getter sa isang loop.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

Gumagana ito sa world at prop script. Sa avatar script, nagti-throw ng exception ang `GetUsername()` at `root.position` (tingnan ang [Mga script ng avatar](permissions.md#avatar-scripts)).

May ilang property pa ring natitira. Ang `LocalPlayer.PlayerObject` at `Networking.Ping` ay mga property na humihingi ng data sa laro sa bawat pagbasa. Sa `Portal`, mga property pa rin ang `Spawner`, `RootObject` at `RootTransform` bukod sa mga method nitong `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` at `IsAnchored()`. Sa `World`, may method na `World.GetCurrentWorld()` kasama ang mga property na `Name` at `ContentId`, pero sa kasalukuyang build ng laro, nabibigo ang tatlong tawag sa world script. Nagti-throw ang laro ng `NotImplementedException`, na natatanggap ng script bilang `WasmRemoteException` na may mensaheng `The method or operation is not implemented.`

## Mga property sa mga type ng Unity [#properties-on-unity-types]

Pinananatili ng mga naka-bind na type ng Unity ang kanilang mga property at method gaya ng `transform.position`, `rigidbody.mass`, `light.color` at `text.text` sa isang `TextMeshProUGUI`. Tawag pa rin sa laro ang bawat access, at sa mga object lamang sa sariling content gumagana ang mga setter (tingnan ang [Mga Pahintulot at Pagkontrol sa Access](permissions.md#reading-and-changing)). Hindi lahat ng member ng Unity ay naka-bind. Suriin ang [Reperensiya ng mga type](/wasm/api/types/) bago umasa sa isang member.

Ang mga value type gaya ng `Vector3`, `Quaternion`, `Color`, `Matrix4x4` at `Mathf` ay ganap na tumatakbo sa loob ng module, kaya hindi kailangan ng tawag sa laro para sa mga pagkukuwenta gamit ang mga ito.

## Mga namespace na kailangang i-import [#namespaces-to-import]

Simulan ang bawat script sa parehong `using CVR;` at `using WasmScripting;`, at tukuyin ang mga type ng API nang walang prefix ng namespace. May ilang type na nasa magkaibang namespace sa Unity Editor at sa module, halimbawa ang `Networking` at `SendType`, kaya maaaring ma-compile ang isang buong pangalan ng type sa isa pero hindi sa kabila.

| Uri | Gamit |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` at ang kaparehong method na gumagamit ng `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` at ang delegate na `OnReceiveMessage`. Sa kasalukuyang build ng laro, 0 ang ibinabalik ng `GetServerStartTime()`, kaya ang kasalukuyang Unix time lamang sa milliseconds ang ibinabalik ng `GetServerUptime()`, at walang aktuwal na manlalarong ibinabalik ang `GetInstanceOwner()`. Tingnan ang [Networking](networking.md). |
| `BufferWriter`, `BufferReader` | Pag-pack at pag-unpack ng mga mensahe sa network. Tingnan ang [BufferReader at BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Para lamang sa world script, matapos pahintulutan ng manlalaro. Tingnan ang [Storage ng file](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` at `CurrentPermissions`. Para lamang sa world script. Tingnan ang [Mga pahintulot sa world](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Para lamang sa world script. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)`, at `GetObjectContext()`, na nagbabalik ng uri ng content na pinag-buildan nang hindi humihingi ng data sa laro. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Paggalaw, gravity, pagtalon, pag-teleport at velocity ng lokal na manlalaro. Tingnan ang [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Input ng lokal na manlalaro at mga override ng input sa world. Tingnan ang [CVR Input](api/cvr-input.md). |

Umiiral ang `Avatar` bilang `CVR.Avatar` at bilang `UnityEngine.Avatar`, kaya kapag parehong naka-import ang dalawang namespace, hindi nako-compile ang simpleng `Avatar` (`CS0104`). Idagdag ang `using Avatar = CVR.Avatar;` gaya ng nasa halimbawa sa itaas.

## Mga kopya ng list at array [#lists-and-arrays-are-copies]

Sa tuwing tumatawag sa isang naka-bind na member na nagbabalik ng list o array, gaya ng `Dropdown.options`, `Mesh.vertices` o `Renderer.materials`, bagong kopya ang natatanggap ng script. Walang nababago sa laro kapag binago ang kopya, gaya ng sa `dropdown.options.Add(...)` o `mesh.vertices[0] = ...`. Basahin ang value sa isang variable, baguhin ito at i-assign muli (`renderer.materials = mats;`), o gamitin ang sariling method ng type para sa pagbabago (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Iba ang mga object sa loob ng ganitong list. Ang element gaya ng `Dropdown.OptionData` ay aktuwal na reference sa object, kaya may epekto ang direktang pagbabago rito.

## Mga tawag na nako-compile pero walang epekto [#calls-that-compile-but-do-nothing]

Nako-compile ang `Debug.DrawLine` at `Debug.DrawRay` pero walang iginuguhit. Nako-compile ang mga tawag na para lamang sa world sa prop at avatar script at nagbabalik ng mga default na value roon (tingnan ang [Pagpapatakbo ng mga script](architecture.md#what-only-world-scripts-can-call)). May mga member na naka-declare sa WASM module ng CCK pero hindi naka-bind sa laro, gaya ng lahat ng member ng `CVR.CVRClone`. Nakalista ang mga ito sa [Mga API na Hindi Available](api/not-exposed.md).

## Mga pangalang inilipat [#names-that-have-moved]

Wala na ang `BufferReaderWriter`. Gamitin ang `BufferWriter` sa pagsulat at ang `BufferReader` sa pagbasa. Inilipat ang `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` at iba pang tawag para sa paggalaw sa `LocalPlayer.CharacterController`. Ang data ng manlalaro na dating mga property, gaya ng `player.Username`, ay mga method na ngayon, gaya ng `player.GetUsername()`.

Hindi kailangan ng pahintulot para sa username. Ang `GetUserId()` lamang ang nakadepende sa pahintulot sa world na `AccessUserIdentity`, at puro zero ang ID na ibinabalik kung wala ang pahintulot na iyon.

Kapag hindi na nako-compile ang dating gumaganang tawag at may error gaya ng `error CS1061: 'Player' does not contain a definition for 'Username'`, hanapin muna ang katumbas na method (`GetUsername()`), pagkatapos ay suriin ang pahina ng type sa [Reperensiya ng mga type](/wasm/api/types/) o i-paste ang script sa [Validator ng Script](validator.mdx), na naglilista ng mga umiiral na member at nagmumungkahi ng pinakamalapit na katumbas.

## Mga kaugnay na pahina [#related]

Nakalista sa [CVR API](api/cvr-bindings.md) ang bawat tawag sa CVR at mga tuntunin nito, nasa [Paggawa ng WASM script](authoring.md) ang mga tuntunin para sa mga class ng script, at nasa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang mga dahilan kung bakit maaaring mag-throw ng exception ang isang tawag.
