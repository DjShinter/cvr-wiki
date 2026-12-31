---
title: "Storage"
description: "Ang global na Storage para sa public bin na JSON at naka-encrypt na private bin ng bawat content sa computer ng lokal na manlalaro, kasama ang read-only na access sa mga public bin ng ibang content."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

Gamit ang `Storage`, makapagpapanatili ng data ang script sa pagitan ng mga session, gaya ng mga setting, pinakamataas na score o progreso sa isang world. Ang `Storage.Public` at `Storage.Private` ay mga bin ng mga pares ng key at value na naka-save sa computer ng lokal na manlalaro para sa avatar, prop o world na iyon. Tanging may-ari ng content ang maaaring magsulat sa mga ito. Walang kailangang tawaging `Save()` (walang ganitong method) dahil awtomatikong isinusulat ng laro sa disk ang mga pagbabago.

## Sistema ng storage [#how-storage-works]

May sariling mga file ang computer ng bawat manlalaro at walang data na ibinabahagi sa network. Nakatalaga ang isang bin sa lokal na user at sa isang asset ID, kaya may sariling kopya ng data ng content ang bawat manlalaro. Mahalagang isaalang-alang ito sa mga avatar at prop na naka-off ang toggle para sa pagpapatakbo ng script. Kapag tumatakbo ang script ng avatar ng ibang manlalaro, ang file ng lokal na manlalaro para sa avatar na iyon ang binabasa nito, sa halip na ang file ng gumagamit ng avatar.

Nasa data folder ng laro ang mga file. Sa Windows, ito ay `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`, sa loob ng `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. Nasa `public.json` ang public bin at nasa `private.dat` ang private bin. Makukuha ng script ang buong path mula sa `Storage.Public.Path`.

| Uri ng content | Limitasyon sa laki ng bawat bin |
| --- | --- |
| Avatar | 100 KiB (102400 bytes) |
| Prop | 100 KiB (102400 bytes) |
| World | 4 MiB (4194304 bytes) |

Data lamang ng content ang ibinibilang sa limitasyon. Hindi kasama ang mga header at ang dagdag na laki dahil sa encryption.

### Pag-save [#saving]

Nananatili sa memory ang mga pagbabago hanggang isulat ng laro ang mga ito sa disk. Kada 5 segundo, sinusuri ng laro kung may pagbabago, at isinusulat nito ang bin na nagbago nang hindi lalampas sa isang beses kada 30 segundo. Nagsa-save din ang laro kapag wala na ang huling script na gumagamit ng bin (na-delete ang prop o na-unload ang avatar o world) at kapag nagsasara ang laro. Kapag nag-crash ang laro, nawawala ang mga pagbabagong ginawa mula noong huling pagsulat sa disk.

### Mga pahintulot sa storage [#who-can-do-what]

| Operasyon | Kailan pinapayagan |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` sa `Storage.Public` | Palagi. |
| `Set*` at `Clear()` sa alinmang bin | Kapag pag-aari ng lokal na manlalaro ang content, gaya ng anumang world script o script sa sariling avatar o prop. |
| Anumang operasyon sa `Storage.Private`, kabilang ang pagbasa | Pareho ang tuntunin, para lamang sa may-ari. Sa avatar o prop ng ibang manlalaro, kahit ang pagbasa ng `Storage.Private` ay naglalabas ng error. |
| `Storage.GetPublicStorage(...)` | Palagi. |

Kapag naka-on ang toggle para sa pagpapatakbo ng script, sa may-ari lamang tumatakbo ang script ng avatar o prop, kaya nagiging mahalaga lamang ang mga tuntuning ito kapag naka-off ang toggle. Ipinaliliwanag ang toggle sa [Context at mga Pahintulot](./context-and-permissions).

## Global na Storage [#storage-global]

| Member | Paglalarawan |
| --- | --- |
| `Storage.Public` | Ang [public bin](#public-bin). |
| `Storage.Private` | Ang [private bin](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Isang [read-only na public bin](#read-only-public-bin) ng ibang content. |

## Mga member ng bin [#bin-members]

Magkapareho ang mga member ng dalawang bin.

### Mga property [#properties]

| Pangalan | Uri | Paglalarawan |
| --- | --- | --- |
| `HasData` | `bool` | Kung may file na nahanap at na-load. |
| `SizeAllowed` | `int` | Bilang ng byte na pinapayagan para sa bin na ito (tingnan ang talahanayan sa itaas). |
| `CurrentSize` | `int` | Laki ng data ng bin noong huling na-save ito ng laro. Itinatakda rin ito para sa public bin kapag na-load ang file nito. Sa private bin, `0` ang value hanggang sa unang pag-save. Hindi ito nagbabago sa pagtawag sa `Set*`. |
| `Path` | `string` | Buong path ng file. |
| `IsEncrypted` | `bool` | `true` para sa private bin, `false` para sa public bin. |

### Mga method [#methods]

| Pangalan | Paglalarawan |
| --- | --- |
| `GetBoolean(string key) : bool?` | Ibinabalik ang value bilang boolean, o `nil` kung wala ito. |
| `GetNumber(string key) : number?` | Ibinabalik ang value bilang number, o `nil` kung wala ito. |
| `GetString(string key) : string?` | Ibinabalik ang value bilang string, o `nil` kung wala ito. |
| `GetTable(string key) : table?` | Ibinabalik ang value bilang table, o `nil` kung wala ito. |
| `HasValue(string key) : bool` | Kung naroon ang key. |
| `SetBoolean(string key, bool? value) : void` | Itinatakda ang value na boolean, o inaalis ang key gamit ang `nil`. |
| `SetNumber(string key, number? value) : void` | Itinatakda ang value na number, o inaalis ang key gamit ang `nil`. |
| `SetString(string key, string? value) : void` | Itinatakda ang value na string, o inaalis ang key gamit ang `nil`. |
| `SetTable(string key, table? value) : void` | Nag-iimbak ng kopya ng table, o nag-aalis ng key gamit ang `nil`. |
| `Clear() : void` | Inaalis ang lahat ng key. |

:::caution
Inaalis ng `SetTable` nang walang abiso ang anumang value sa table (o sa mga nested na table) na hindi `nil`, number, boolean, string o table. Hindi nase-save ang mga function, coroutine at userdata gaya ng mga vector o GameObject, kaya i-save ang `x`, `y` at `z` bilang mga number sa halip na isang `Vector3`.

Kung may entry ang table sa index na `1`, ang listahan lamang ang pinananatili ng `SetTable` (`[1]`, `[2]` at iba pa, hanggang sa unang puwang na walang entry) at inaalis ang lahat ng iba pang key sa table na iyon, kabilang ang mga key na may pangalan. Pareho ang tuntunin sa mga nested na table. Ilagay sa magkahiwalay na table ang mga listahan at field na may pangalan, halimbawa `{ items = {1, 2, 3}, count = 3 }`.
:::

Kopya ng table ang iniimbak ng `SetTable`, kaya hindi maaapektuhan ang naka-save na data kapag binago ang orihinal na table. Tawagin ulit ang `SetTable` matapos itong baguhin.

## Public bin [#public-bin]

Naka-save ang `Storage.Public` bilang JSON na walang encryption. Angkop ito para sa mga setting na maaaring i-edit mismo ng user at para sa data na kailangang mabasa ng ibang content.

## Private bin [#private-bin]

Naka-save ang `Storage.Private` bilang naka-encrypt na binary data para sa state na hindi dapat basta ma-edit ng user, gaya ng mga score o progreso. Nasa computer pa rin ng user ang file, kaya huwag ipalagay na hindi ito maaaring pakialaman (tingnan ang [Seguridad](../security#persistence)).

## Read-only na public bin [#read-only-public-bin]

Binubuksan ng `Storage.GetPublicStorage(contentType, assetGuid)` ang public bin ng ibang asset para sa pagbasa, halimbawa para mabasa ng prop ang mga setting na na-save ng world para sa parehong manlalaro. Ang ibinabalik na bin ay mayroon lamang `HasData`, `HasValue` at mga method na `Get*`. Kung walang file, `false` ang value ng `HasData`. Kapag hindi valid na GUID ang string, naglalabas ng error at humihinto ang script, kaya huwag direktang ipasa ang input ng user.

Dahil value ng `CVR.CVRContentType` ang `contentType`, i-load muna ang module na `CVR`:

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Ang mga value ay `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` at `CVR.CVRContentType.World`.

## Mga problema sa pag-save [#when-saving-goes-wrong]

Sa halip na maglabas ng error sa script kapag may problema sa pag-save, nagsusulat ang laro sa `Player.log`. Kung lampas sa limitasyon ang laki ng bin kapag sinusubukang i-save ito ng laro, nilalaktawan ang pag-save, nananatili ang dating laman ng file sa disk, at nadaragdagan ang log ng linyang nagsisimula sa `Failed to save the persistence file`. Nagbabago lamang ang `CurrentSize` kapag sine-save ng laro ang bin, kaya hindi agad nasasalamin dito ang mga pagbabago. Matapos mabigo ang pag-save, nananatili ang huling matagumpay na laki, at hindi muling susubukang mag-save ng laro hangga't hindi binabago ang bin. Magtakda ng limitasyon sa paglaki ng mga listahan, halimbawa sa bilang ng mga entry.

Kung hindi mabasa ang file kapag nag-load ang content, magsisimula ang laro sa bin na walang laman, itatabi ang nasirang file sa parehong folder na may dagdag na `.broken.load` sa pangalan, at itatala ang `Failed to load the persistence file ... The file has been Reset...`. `false` ang makikita ng script sa `HasData`, gaya ng sa unang pagpapatakbo.

## Pag-test [#testing]

Para muling subukan ang unang pagpapatakbo, i-delete ang folder ng asset sa loob ng `Persistence` habang hindi naka-load ang content, halimbawa habang nakasara ang laro. Kung naka-load pa ang content, muling isusulat ng laro ang mga hindi pa nase-save na pagbabago kapag na-unload ito. Ang pagbukas sa `public.json` gamit ang text editor ang pinakamabilis na paraan para suriin ang na-save ng script.

Para sa kumpletong script, tingnan ang halimbawang [Pagpapanatili ng Data sa Pagitan ng mga Session](../examples/persistence).
