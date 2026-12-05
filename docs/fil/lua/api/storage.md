---
title: "Storage"
description: "Ang global na Storage na may public JSON bin at naka-encrypt na private bin para sa bawat content sa computer ng lokal na manlalaro, at read-only na access sa public bin ng ibang content."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Gamitin ang `Storage` para makapagpanatili ng data ang script mo sa pagitan ng mga session. Ang `Storage.Public` at `Storage.Private` ay mga bin ng mga pares ng key at value para sa avatar, prop o world na ito. Naka-save ang mga ito sa computer ng lokal na manlalaro. May-ari lang ng content ang puwedeng magsulat sa mga bin. Awtomatikong isinusulat ng laro sa disk ang mga pagbabago, kaya walang `Save()` na tatawagin.

## Paano gumagana ang storage

Sariling file ang gamit ng bawat client. Nakatalaga ang bawat bin sa lokal na user at sa isang asset ID, kaya may sariling kopya ng data mo ang bawat manlalaro. Tandaan ito kapag gumagawa ka ng avatar script. Kapag nasa avatar ng ibang tao ang script, ang file na binabasa ay ang kopya ng lokal na manlalaro para sa avatar na iyon, sa halip na kopya ng nakasuot nito.

Nasa persistent data folder ng laro ang mga file, sa ilalim ng `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Nasa `public.json` ang public bin at nasa `private.dat` ang private bin.

| Content | Limitasyon sa laki ng bawat bin |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| World | 4 MiB (4194304 bytes) |

Data mo lang ang binibilang sa limitasyon. Hindi kasama ang mga header at dagdag na bytes para sa encryption.

### Pag-save

Nananatili sa memory ang mga pagbabago hanggang maisulat ng laro sa disk. Kada 5 segundo nitong tinitingnan kung may mga pagbabagong kailangang isulat. Hanggang isang beses kada 30 segundo nito isinusulat ang isang bin na nagbago. Nagsa-save din ito kapag nawala na ang huling script na gumagamit ng bin at kapag isinara ang laro.

### Mga pahintulot sa storage

| Operasyon | Kailan pinapayagan |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Palagi. |
| `Set*`, `Clear()` | Kapag lokal ang may-ari ng script (anumang world script, sarili mong avatar o sarili mong prop). |
| `Storage.Private` | Pareho ang tuntunin sa pagsusulat. Magti-throw ng exception kung babasahin mo ang private bin mula sa avatar o prop ng ibang tao. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Kapag ang storage object ay sa mismong content ng script. |

## Global na Storage

| Miyembro | Paglalarawan |
| --- | --- |
| `Storage.Public` | Ang [public bin](#public-bin). |
| `Storage.Private` | Ang [private bin](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Isang [read-only na public bin](#read-only-public-bin) ng ibang content. |

## Bin members

Pareho ang mga miyembro ng dalawang bin.

### Mga property

| Pangalan | Type | Paglalarawan |
| --- | --- | --- |
| `HasData` | `bool` | Kung may nahanap at na-load na file. |
| `SizeAllowed` | `int` | Bilang ng bytes na puwedeng gamitin ng bin na ito (tingnan ang table sa itaas). |
| `CurrentSize` | `int` | Bilang ng bytes na ginagamit ngayon. |
| `Path` | `string` | Buong path ng file. |
| `IsEncrypted` | `bool` | `true` para sa private bin, `false` para sa public bin. |

### Mga method

| Pangalan | Paglalarawan |
| --- | --- |
| `GetBoolean(string key) : bool?` | Ang value bilang boolean, o `nil` kung wala ito. |
| `GetNumber(string key) : number?` | Ang value bilang number, o `nil` kung wala ito. |
| `GetString(string key) : string?` | Ang value bilang string, o `nil` kung wala ito. |
| `GetTable(string key) : table?` | Ang value bilang table, o `nil` kung wala ito. |
| `HasValue(string key) : bool` | Kung nasa bin ang key. |
| `SetBoolean(string key, bool? value) : void` | Nagtatakda ng boolean. Ipasa ang `nil` para alisin ang key. |
| `SetNumber(string key, number? value) : void` | Nagtatakda ng number. Ipasa ang `nil` para alisin ang key. |
| `SetString(string key, string? value) : void` | Nagtatakda ng string. Ipasa ang `nil` para alisin ang key. |
| `SetTable(string key, table? value) : void` | Nagtatakda ng table. Ipasa ang `nil` para alisin ang key. |
| `Clear() : void` | Inaalis ang lahat ng key. |

:::caution
Sa `SetTable`, `nil`, number, boolean, string at table lang ang tinatanggap na value, pati sa mga nested na table. Inaalis ang iba pang value nang walang abiso. Hindi nase-save ang mga function, coroutine at userdata.
:::

## Public bin

Naka-save ang `Storage.Public` bilang JSON na walang encryption. Dito mo ilagay ang mga setting na baka gustong direktang i-edit ng user at ang data na gusto mong mabasa ng ibang content.

## Private bin

Naka-save ang `Storage.Private` bilang naka-encrypt na binary data. Gamitin ito para sa state na ayaw mong madaling ma-edit ng user, gaya ng score o progreso. Nasa computer pa rin ng user ang file, kaya posible pa rin itong pakialaman (tingnan ang [Seguridad](../security#persistence)).

## Read-only public bin

Binubuksan ng `Storage.GetPublicStorage(contentType, assetGuid)` ang public bin ng ibang asset para mabasa mo ito. `HasData`, `HasValue` at mga method na `Get*` lang ang nasa ibinabalik na bin. Kung walang file, `false` ang `HasData`. Magkaka-error kung invalid ang GUID string.

Dahil `CVR.CVRContentType` na value ang `contentType`, i-load muna ang module na `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Ang mga value ay `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` at `CVR.CVRContentType.World`.

Para sa buong script, tingnan ang [halimbawa ng pagpapanatili ng data sa pagitan ng mga session](../examples/persistence).
