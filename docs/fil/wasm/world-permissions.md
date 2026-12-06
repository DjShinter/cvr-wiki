---
title: Mga pahintulot sa world
description: Mga karagdagang pahintulot na maaaring hingin ng CVR world script sa user, gaya ng access sa pagkakakilanlan at storage ng file, quota sa storage at pagpapahintulot sa mga HTTP domain.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Kailangan muna ang pahintulot ng user para sa ilang gawain ng world script. Sa `WorldPermissions.Request(...)`, maaaring hingin ng script ang aktuwal na user ID, ang access sa storage ng file at ang quota nito, ang pahintulot na basahin ang mga raw file, o ang access sa mga HTTPS domain na nakalista sa kahilingan. Sinusuri ng user ang kahilingan sa pahina ng mga pahintulot, at sine-save ng laro ang pasya para sa bawat world sa `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` sa lokal na folder ng application data. Sa world linker lamang kasama ang API, kaya hindi ito magagamit ng mga prop o avatar.

## Set ng mga pahintulot [#the-permission-set]

Sa guest, nasa `WasmScripting.WorldPermissions` ang set ng mga pahintulot. Ang katumbas ng `WasmScripting.WorldPermissions` sa host ay `WasmWorldPermissions`.

| Field | Default na value sa guest | Epekto |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Kung walang pahintulot, `Player.GetUserId()` ang nagbabalik ng `Guid.Empty` bilang string. Puwedeng tawagin ang `GetUsername()` kahit walang ganitong pahintulot. |
| `FileStorageApiAllowed` | `false` | Naglalabas ng exception ang bawat tawag sa `FileStorage` kapag walang pahintulot. |
| `FileStorageReadRawFiles` | `false` | Kung walang katugmang naka-save na data, puwedeng basahin ang mga ordinaryong file na inilagay ng user sa folder na `LocalStorage` ng world. Sa kasalukuyang build ng laro, kailangan din ang pahintulot na ito upang makagawa ng bagong file. Tingnan ang [Storage ng file](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Quota sa storage, sa byte. |
| `HttpApiAllowed` | `false` | Sine-save at bina-broadcast ang value, pero wala pang host binding para sa HTTP sa build na ito. |
| `HttpAllowedDomains` | wala | Kailangang magsimula sa `https://` ang bawat entry. Kung may entry na iba ang simula, naglalabas ng exception ang kahilingan na may mensaheng "only https protocol is allowed in http api". |

Iba ang mga panimulang value sa host. Kung wala pang naka-save na file para sa world, gumagamit ang host ng bagong `WasmWorldPermissions`, kung saan naka-off ang lahat ng flag at 0 ang limitasyon sa storage hanggang sa ilapat ng user ang kahilingan.

## Daloy ng kahilingan sa pahintulot [#request-flow]

1. Kapag nangyari ang `CVRGameEventSystem.World.OnWorldLoad` sa pag-load ng world na ginawa ng user, binabasa ng `WorldPermissionsManager` ang `WasmPermissions.json` o ginagamit ang default na set na walang laman. Tina-trigger nito ang `OnPermissionsChanged` at nire-reset ang flag na naglilimita sa prompt para sa pahintulot sa isang beses kada session. Natatanggap ng mga world VM na nagdedeklara ng `OnWorldPermissionsChanged` ang kasalukuyang state.
2. Humihingi ng pahintulot ang script sa pagtawag sa `WorldPermissions.Request(permissions)`. Sa host, ang tawag na ito ay dumaraan sa `WorldPermissions_fn_Request_1(structPtr)` sa module na `CVR`, na may binding lamang sa world linker. Binabasa ng function ang `WorldPermissionsMarshalStruct` mula sa guest memory at kino-convert ito.
3. Binubuksan lamang ng `RequestNewPermissions` ang pahina kung wala pang naipakitang prompt para sa pahintulot sa session at iba ang hinihinging set sa kasalukuyang set ayon sa paghahambing ng `IsContentsSame`. Kaya hanggang isang prompt lamang ang maaaring ipakita ng world sa bawat pag-load.
4. Upang masuri ng user ang kahilingan, ipinapakita ng `WasmPermissionsPage` ang isang toggle para sa bawat flag, ang slider para sa storage, ang mga domain na hinihinging payagan bilang read-only na teksto, ang button na nagbubukas sa folder ng storage, at ang Apply.
5. Kapag pinindot ang Apply, isinusulat ng `AcceptPermissions` ang `WasmPermissions.json`. Kung para sa kasalukuyang world ang file na isinulat, tini-trigger ng function ang `OnPermissionsChanged` at pinapalitan ang `CurrentPermissions`.
6. Bina-broadcast ng VM ang pagbabago sa pagtawag sa guest export na `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, at ipinapasa ng guest ang event sa bawat behaviour na nagdedeklara ng `OnWorldPermissionsChanged`. Mga world VM lamang ang nagsa-subscribe sa event na ito.

## Slider para sa storage [#storage-slider]

Sa slider ng `WasmPermissionsPage`, isa lamang sa 46 na nakatakdang value ang maaaring piliin, mula 1 KB hanggang 16 GB (`17179869184` byte).

## Mga file sa disk [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

Tinutukoy ng `{worldId}` ang ID ng na-publish na world. Inilalarawan sa [Storage ng file](file-storage.md) ang ayos ng mga file at folder sa storage.

## Kaugnayan sa mga pagsusuri ng access [#relation-to-access-checks]

Karagdagang kondisyon ang mga pahintulot sa world, bukod sa paghihiwalay ng mga linker at sa mga pagsusuri sa may-ari at saklaw na inilalarawan sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md). Kahit may ganitong pahintulot, hindi magkakaroon ng storage ng file ang prop o avatar dahil walang anumang function ng `FileStorage` sa prop linker.

## Pagbasa ng kasalukuyang state [#reading-the-current-state]

Nasa `WorldPermissions.CurrentPermissions` ng guest API ang kasalukuyang set ng mga pahintulot. Karaniwan, isang beses lamang humihingi ng pahintulot ang script at sa `OnWorldPermissionsChanged` ito tumutugon sa mga pagbabago. Tinatawag din ang handler nang isang beses sa pag-load, gamit ang naka-save na state.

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

## Pinagmulan [#source]

| Uri | Gamit |
|------|------|
| `WasmWorldPermissions` | Naglalaman ng set ng mga pahintulot sa host. |
| `WorldPermissionsManager` | Naglo-load at nagsa-save ng mga pahintulot at nagpapakita ng prompt nang hanggang isang beses kada session. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struct para sa palitan ng data ng guest at host, na may pagsusuri sa prefix na `https://`. |
| `WasmPermissionsPage` | Nagpapakita ng UI para sa mga pahintulot at nagtatakda ng mga value ng slider. |
| `WasmScripting.WorldPermissions` | Nagbibigay ng API sa guest. |

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang mga pagsusuring laging isinasagawa, at nasa [Storage ng file](file-storage.md) ang API na magagamit kapag ibinigay ang mga pahintulot na ito. Hindi kailangan ng pahintulot sa world para sa [Networking](networking.md) sa loob ng instance.
