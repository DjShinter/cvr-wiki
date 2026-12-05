---
title: Mga Pahintulot ng World
description: Mga karagdagang pahintulot na puwedeng hingin ng CVR world script sa user, gaya ng access sa pagkakakilanlan ng user, storage ng file, quota at mga HTTP domain.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

May mga bagay na magagawa lang ng world script kapag pumayag ang user. Gamit ang `WorldPermissions.Request(...)`, humihingi ang script ng access sa totoong user ID, storage ng file at quota nito, pagbasa ng mga raw file, o pagpayag sa isang listahan ng mga HTTPS domain. Sinusuri ng user ang request sa page ng mga pahintulot. Sine-save ang mga desisyon para sa bawat world sa `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` sa loob ng lokal na folder ng application data. Sa world linker lang available ang API, kaya pang-world lang ito.

## Ang set ng mga pahintulot

Sa guest, ang set ay `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`). Sa host, `WasmWorldPermissions` ito.

| Field | Default na value sa guest | Epekto |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Kapag wala ang pahintulot, ibinabalik ng `Player.GetUserId()` ang `Guid.Empty` bilang string. Puwedeng tawagin ang `GetUsername()` kahit walang pahintulot na ito. |
| `FileStorageApiAllowed` | `false` | Kapag wala ang pahintulot, nagto-throw ng exception ang bawat tawag sa `FileStorage`. |
| `FileStorageReadRawFiles` | `false` | Kapag walang mahanap na naka-save na data, puwedeng basahin ang mga ordinaryong file na inilagay ng user sa folder na `LocalStorage` ng world. Sa kasalukuyang build ng laro, kailangan din ito para makagawa ng bagong file. Tingnan ang [Storage ng File](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Quota sa bilang ng byte. |
| `HttpApiAllowed` | `false` | Sine-save at bina-broadcast. Wala pang HTTP host binding sa build na ito. |
| `HttpAllowedDomains` | wala | Dapat magsimula ang bawat entry sa `https://`. Kapag may entry na hindi pasok dito, magto-throw ng exception ang request na may mensaheng "only https protocol is allowed in http api". |

Iba ang panimulang value sa host. Para sa world na wala pang naka-save na file, gumagamit ang host ng bagong `WasmWorldPermissions` na naka-off ang lahat ng flag at may limit sa storage na 0 hanggang sa i-apply ng user ang request.

## Daloy ng request

1. Sa pag-load ng world na ginawa ng user, nagfi-fire ang `CVRGameEventSystem.World.OnWorldLoad`. Dito nilo-load ng `WorldPermissionsManager` ang `WasmPermissions.json` o ang bakanteng default. Tina-trigger nito ang `OnPermissionsChanged` at nire-reset ang flag na naglilimita sa prompt sa isang beses kada session. Natatanggap ng mga world VM na may `OnWorldPermissionsChanged` ang kasalukuyang state.
2. Para mag-request, tinatawag ng script ang `WorldPermissions.Request(permissions)`. Ito ang host function na `WorldPermissions_fn_Request_1(structPtr)` sa module na `CVR`, na may binding lang sa world linker. Binabasa at kino-convert nito ang `WorldPermissionsMarshalStruct` mula sa guest memory.
3. Binubuksan lang ng `RequestNewPermissions` ang page kung wala pang naipakitang prompt para sa pahintulot sa session at naiiba ang request sa kasalukuyang set ayon sa `IsContentsSame`. Kaya hanggang isang prompt lang ang maipapakita ng world sa bawat pag-load.
4. Para masuri mo ang request, ipinapakita ng `WasmPermissionsPage` ang isang toggle para sa bawat flag, slider para sa storage, read-only na text para sa mga hinihinging domain, button para buksan ang folder ng storage, at Apply.
5. Kapag pinindot mo ang Apply, isinusulat ng `AcceptPermissions` ang `WasmPermissions.json`. Kung ang sine-save ay para sa kasalukuyang world, pinapaandar nito ang `OnPermissionsChanged` at pinapalitan ang `CurrentPermissions`.
6. Para i-broadcast ang pagbabago, tinatawag ng VM ang guest export na `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. Idi-dispatch ito ng guest sa bawat behaviour na may `OnWorldPermissionsChanged`. Mga world VM lang ang nagsa-subscribe.

## Slider ng storage

May 46 na nakatakdang value ang slider sa `WasmPermissionsPage`, mula 1 KB hanggang 16 GB (`17179869184` byte).

## Mga file sa disk

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

Ang `{worldId}` ay ang ID ng na-publish na world. Makikita sa [Storage ng File](file-storage.md) kung paano nakaayos ang storage.

## Kaugnayan sa mga pagsusuri ng access

Karagdagan ang mga pahintulot ng world sa paghihiwalay ng mga linker at sa mga pagsusuri ng may-ari at saklaw na ipinaliwanag sa [Mga Pahintulot](permissions.md). Para lang sa world ang storage ng file dahil walang function ng `FileStorage` sa prop linker.

## Pagbasa ng kasalukuyang state

Mababasa mo ang kasalukuyang set sa guest API na `WorldPermissions.CurrentPermissions`. Karaniwan, isang beses ka lang magre-request at hahawakan mo ang pagbabago sa `OnWorldPermissionsChanged`. Tinatawag din ito nang isang beses sa pag-load at ginagamit ang naka-save na state.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Source

| Type | Gamit |
|------|------|
| `WasmWorldPermissions` | Set ng mga pahintulot sa host. |
| `WorldPermissionsManager` | Pag-load, pag-save at pagpapakita ng prompt nang isang beses kada session. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struct na ginagamit ng guest at host, kasama ang pagsusuri para sa `https://`. |
| `WasmPermissionsPage` | UI at mga nakatakdang value ng slider. |
| `WasmScripting.WorldPermissions` | API ng guest. |

## Kaugnay na mga page

Nasa [Mga Pahintulot](permissions.md) ang mga pagsusuring laging ginagawa, at nasa [Storage ng File](file-storage.md) ang API na nagagamit sa mga pahintulot na ito. Puwede ang [Networking](networking.md) sa loob ng instance kahit walang pahintulot ng world.
