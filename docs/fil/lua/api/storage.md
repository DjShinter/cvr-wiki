---
title: "Storage"
description: "Ang global na Storage para sa public bin na nasa JSON at naka-encrypt na private bin ng bawat content sa computer ng lokal na manlalaro, at para sa read-only na access sa mga public bin ng ibang content."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

Sa `Storage` nakapagpapanatili ng data ang script mula sa isang session hanggang sa susunod. Ang `Storage.Public` at `Storage.Private` ay mga bin na nag-iimbak ng mga pares ng key at value para sa avatar, prop o world na kinabibilangan ng script. Naka-save ang mga bin sa computer ng lokal na manlalaro, at tanging may-ari ng content ang maaaring magsulat sa mga ito. Awtomatikong isinusulat ng laro sa disk ang mga pagbabago, kaya walang method na `Save()`.

## Sistema ng storage [#how-storage-works]

May sariling mga file ang bawat client. Nakatalaga ang bawat bin sa lokal na user at sa isang asset ID, kaya may sariling kopya ng data ng asset ang bawat manlalaro. Kapag tumatakbo ang script sa avatar ng ibang manlalaro, ang file para sa avatar na iyon sa computer ng lokal na manlalaro ang binabasa nito, sa halip na ang file ng gumagamit ng avatar.

Nasa persistent data folder ng laro ang mga file, sa ilalim ng `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`, kung saan nasa `public.json` ang public bin at nasa `private.dat` ang private bin.

| Uri ng content | Limitasyon sa laki ng bawat bin |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| World | 4 MiB (4194304 bytes) |

Ang laki lamang ng data ng content ang ibinibilang sa limitasyon. Hindi kasama ang mga header at ang dagdag na byte para sa encryption.

### Pag-save [#saving]

Nananatili sa memory ang mga pagbabago hanggang isulat ng laro ang mga ito sa disk. Kada 5 segundo, sinusuri ng laro kung may pagbabagong dapat isulat, pero hanggang isang beses kada 30 segundo lamang nito isinusulat ang bawat bin na nagbago. Nagsa-save din ang laro kapag wala na ang huling script na gumagamit ng bin at kapag nagsasara ang laro.

### Mga pahintulot sa storage [#who-can-do-what]

| Operasyon | Kailan pinapayagan |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Palagi. |
| `Set*`, `Clear()` | Kapag lokal ang may-ari ng script, gaya ng anumang world script o script sa sariling avatar o prop ng lokal na manlalaro. |
| `Storage.Private` | Tulad ng pagsusulat, kailangan dito ang lokal na may-ari. Maglalabas ng exception ang pagbasa ng private bin mula sa avatar o prop ng ibang manlalaro. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Kapag pag-aari ng mismong content na kinabibilangan ng script ang storage object. |

## Global na Storage [#storage-global]

| Member | Paglalarawan |
| --- | --- |
| `Storage.Public` | Ang [public bin](#public-bin). |
| `Storage.Private` | Ang [private bin](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Ang [read-only na public bin](#read-only-public-bin) ng ibang content. |

## Mga member ng bin [#bin-members]

Magkapareho ang mga member ng public bin at private bin.

### Mga property [#properties]

| Pangalan | Uri | Paglalarawan |
| --- | --- | --- |
| `HasData` | `bool` | Kung may file na nahanap at matagumpay na na-load. |
| `SizeAllowed` | `int` | Hangganan sa laki ng bin, sa byte (tingnan ang talahanayan sa itaas). |
| `CurrentSize` | `int` | Kasalukuyang laki ng data, sa byte. |
| `Path` | `string` | Buong path ng file. |
| `IsEncrypted` | `bool` | `true` sa private bin at `false` sa public bin. |

### Mga method [#methods]

| Pangalan | Paglalarawan |
| --- | --- |
| `GetBoolean(string key) : bool?` | Ibinabalik ang value bilang boolean, o `nil` kung wala ang value. |
| `GetNumber(string key) : number?` | Ibinabalik ang value bilang number, o `nil` kung wala ang value. |
| `GetString(string key) : string?` | Ibinabalik ang value bilang string, o `nil` kung wala ang value. |
| `GetTable(string key) : table?` | Ibinabalik ang value bilang table, o `nil` kung wala ang value. |
| `HasValue(string key) : bool` | Kung naroon ang key sa bin. |
| `SetBoolean(string key, bool? value) : void` | Nagtatakda ng value na boolean, o nag-aalis ng key kapag `nil` ang ipinasa. |
| `SetNumber(string key, number? value) : void` | Nagtatakda ng value na number, o nag-aalis ng key kapag `nil` ang ipinasa. |
| `SetString(string key, string? value) : void` | Nagtatakda ng value na string, o nag-aalis ng key kapag `nil` ang ipinasa. |
| `SetTable(string key, table? value) : void` | Nagtatakda ng value na table, o nag-aalis ng key kapag `nil` ang ipinasa. |
| `Clear() : void` | Tinatanggal ang lahat ng key. |

:::caution
Sa `SetTable`, inaalis nang walang abiso ang anumang value sa table o sa mga nested na table maliban sa `nil`, number, boolean, string at table. Hindi nase-save ang mga function, coroutine at userdata.
:::

## Public bin [#public-bin]

Naka-save sa JSON na walang encryption ang `Storage.Public`. Angkop ito para sa mga setting na maaaring naisin ng user na i-edit mismo at sa data na dapat mabasa ng ibang content.

## Private bin [#private-bin]

Naka-encrypt na binary data ang laman ng `Storage.Private`, na nakalaan para sa state na hindi dapat basta ma-edit ng user, gaya ng score o progreso. Nasa computer pa rin ng user ang file, kaya hindi garantisadong ligtas ito sa pakikialam. Tingnan ang [Seguridad](../security#persistence).

## Read-only na public bin [#read-only-public-bin]

Binubuksan ng `Storage.GetPublicStorage(contentType, assetGuid)` ang public bin ng ibang asset para sa pagbasa. `HasData`, `HasValue` at mga method na `Get*` lamang ang nasa ibinabalik na bin. Kung walang file, `false` ang value ng `HasData`. Kapag invalid ang GUID string, naglalabas ng error ang method.

Value ng `CVR.CVRContentType` ang kailangan para sa `contentType`, kaya i-load muna ang module na `CVR`.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Ang mga maaaring gamiting value ay `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` at `CVR.CVRContentType.World`.

Nasa halimbawang [Pagpapanatili ng Data sa Pagitan ng mga Session](../examples/persistence) ang buong script.
