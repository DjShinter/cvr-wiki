---
title: "Lua Behaviour"
description: "Mga member ng global na Script (CVRLuaClientBehaviour) para sa pagkakakilanlan, paghinto ng script at pagbasa o pagtawag sa mga global ng ibang script."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

Ang global na `Script` ang mismong tumatakbong component na `CVR Lua ClientBehaviour`. Magagamit ito sa paghinto ng script (`Crash`, `Destroy`), pagtukoy kung saan ito tumatakbo (`GetPath`, `GetOwnerID`, `GetObjectID`) at pagbasa o pagtawag sa mga global ng ibang script kung may reference sa script na iyon. Sa huling paraang ito nagkakausap ang mga script sa isa't isa, dahil walang sariling sistema ng pagpapadala ng mensahe ang Lua.

## Pagkuha ng reference sa behaviour [#getting-a-behaviour]

Tumutukoy ang `Script` sa mismong behaviour na nagpapatakbo ng script. Para ma-access ang ibang script, i-bind ang component na `CVR Lua ClientBehaviour` nito sa [Bound Objects](./globals#bound-objects) (gamitin ang button na C para piliin ang mismong component sa halip na ang GameObject), o hanapin ito gamit ang `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` sa isang GameObject. Pareho ang mga member na magagamit sa dalawang paraan.

Bukod sa mga member sa ibaba, mayroon ding karaniwang mga member ng component ang behaviour na `gameObject`, `transform`, `name`, `tag`, `enabled` (maitatakda lamang sa mga behaviour sa loob ng content na kinabibilangan ng tumatawag na script), `isActiveAndEnabled`, `CompareTag` at mga kaugnay na method ng `GetComponent`.

## Mga property [#properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `Hash : string` | SHA-512 hash ng teksto ng script, na naka-encode sa Base64. |
| `HashBytes : byte[]` | Ang parehong hash sa anyong mga byte. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Pangalan ng script asset na ipinapakita sa console ng Lua. |
| `PathArray : string[]` | Mga pangalan ng GameObject mula sa ibaba mismo ng top-level na object ng scene hanggang sa GameObject ng behaviour. Hindi kasama ang mismong top-level na object. Nagsisimula ang path ng prop sa root object ng prop (ang may `CVR Spawnable`). Nagsisimula naman ang path ng avatar sa mga object mismo ng laro sa itaas ng root ng avatar (`[PlayerAvatar]` para sa mga remote na manlalaro), saka ang root ng avatar. Pangalan lamang ng mismong GameObject ang laman nito kapag nasa top-level na object ang behaviour. |
| `IsScriptInitialized : bool` | Kung natapos nang mag-load ang script. |
| `Globals : Table` | Table ng mga global ng script. |

## Mga method [#methods]

| Method | Paglalarawan |
| --- | --- |
| `Crash(string message) : void` | Isinusulat ang `message` sa log bilang error at inihihinto ang script. Dini-disable ang component at wala nang tinatawag na event dito. Nananatili ang component sa GameObject. Walang mensaheng nakikita ang mga manlalaro. Nasa log at console ng Lua ang error. |
| `Destroy(string message) : void` | Kapareho ng `Crash`, na sinusundan ng pag-alis sa component. |
| `GetPath() : string` | Ang `/` na sinusundan ng mga bahagi ng `PathArray` na pinagdugtong gamit ang `/`. |
| `GetOwnerID() : string` | User ID ng gumagamit ng avatar o ng nag-spawn ng prop. `"SYSTEM"` para sa mga world. |
| `GetObjectID() : string` | Asset ID ng avatar, prop o world na kinabibilangan ng script. |
| `CallGlobalFunction(string name, ...) : value` | Tinatawag ang global na function na `name` sa script na iyon gamit ang anumang bilang ng argument at ibinabalik ang resulta. Nasa ibaba ang mga detalye. |
| `GetGlobalBoolean(string name) : bool?` | Value ng global bilang boolean, o `nil` kung hindi tumatakbo ang script. |
| `GetGlobalNumber(string name) : number?` | Value ng global bilang number, o `nil` kung hindi tumatakbo ang script. |
| `GetGlobalString(string name) : string?` | Value ng global bilang string, o `nil` kung hindi tumatakbo ang script. |
| `GetGlobalTable(string name) : table?` | Read-only na table ng global, o `nil` kung hindi tumatakbo ang script. |

Kapaki-pakinabang ang `Crash` at `Destroy` kapag natukoy ng script na hindi nito magagawa ang tungkulin nito, halimbawa dahil may nawawalang Bound Object o nasa maling uri ito ng content. Kung walang mensaheng ibinigay, isinusulat ng `Crash` ang `The Lua Script called the Crash(msg) function.` sa log, at ng `Destroy` ang `The Lua Script called the $Destroy`. Mananatiling nakahinto ang script hanggang sa muling mag-load ang content.

## Pagtawag sa ibang script [#calling-another-script]

Agad na pinapatakbo ng `CallGlobalFunction` ang function sa kabilang script at ibinabalik ang value na ibinalik nito. Parehong tumatakbo sa iisang client ang dalawang script at walang ipinapadala sa ibang manlalaro. May ilang tuntunin sa pagtawag.

| Sitwasyon | Nangyayari |
| --- | --- |
| Walang global na function na ganoon ang pangalan sa kabilang script | Walang tumatakbo at `nil` ang ibinabalik. |
| Nakahinto ang kabilang script | Walang tumatakbo at `nil` ang ibinabalik. |
| Naglabas ng error ang function o lumampas sa 1 segundo ang pagpapatakbo | Humihinto ang kabilang script na parang nabigo ang isa sa mga event nito. Patuloy na tumatakbo ang tumawag na script at `nil` ang natatanggap nito. |
| Ang `name` ay isa sa mga function ng event ng kabilang script (`Start`, `Update`, `OnTriggerEnter` at iba pa) | Tinatanggihan ang tawag at humihinto ang kabilang script na may error na `... is a Game Event function, and can't be manually called!` |

Mga global lamang ang naa-access sa ganitong paraan. Hindi puwedeng tawagin o basahin ng ibang script ang mga function at variable na idineklarang `local`, kaya ito ang pangunahing paraan para manatiling pribado ang mga detalye sa loob ng script. Ang anumang script na makakuha ng reference sa behaviour, kasama ang mga script sa ibang avatar, prop o sa world, ay puwedeng tumawag sa mga global na function nito, bumasa sa mga global nito gamit ang `Globals`, magpatigil sa script gamit ang `Crash` at mag-alis sa component gamit ang `Destroy`. Walang limitasyon sa mga tawag na ito batay sa content na kinabibilangan ng tumatawag na script, kaya suriin ang mga natatanggap na argument at ilagay sa mga variable na `local` ang state na kailangang manatiling pribado (tingnan ang [Gabay sa Seguridad para sa mga Creator](../security#rule-1-scope)).

## Halimbawa [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

Isa-isang ipinapakita ang mga hakbang sa halimbawang [Mga custom event sa pagitan ng mga script](../examples/sending-events-to-a-script).
