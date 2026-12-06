---
title: "Lua Behaviour"
description: "Mga member ng global na Script (CVRLuaClientBehaviour) para sa pagkakakilanlan, paghinto ng script, pag-alis ng component at paggamit sa mga global ng ibang script."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Ang global na `Script` ang mismong tumatakbong `CVRLuaClientBehaviour`. Magagamit ito upang ihinto ang script (`Crash`, `Destroy`), matukoy kung saan ito tumatakbo (`GetPath`, `GetOwnerID`, `GetObjectID`), at basahin o tawagin ang mga global ng ibang script kung may reference sa script na iyon.

## Pagkuha ng reference sa behaviour [#getting-a-behaviour]

Ang `Script` ay tumutukoy sa behaviour ng script na gumagamit nito. Para makuha ang behaviour ng ibang script, maaaring i-bind ang component na `CVRLuaClientBehaviour` nito sa `BoundObjects` o hanapin ito gamit ang `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` sa isang GameObject na maaaring i-access ng tumatawag na script. Pareho ang mga member na magagamit sa dalawang paraan.

Mayroon ding mga karaniwang member ng component ang behaviour, kabilang ang `gameObject`, `transform`, `name`, `tag`, `enabled` (mababago lamang sa mga behaviour na nasa sariling content ng tumatawag na script), `isActiveAndEnabled`, `CompareTag` at ang mga method na kabilang sa `GetComponent*`.

## Mga property [#properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `Hash : string` | SHA-512 hash na kinuha mula sa teksto ng script at in-encode sa Base64. |
| `HashBytes : byte[]` | Ang parehong hash na kinakatawan ng mga byte. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Pangalan ng asset na naglalaman ng script. |
| `PathArray : string[]` | Mga bahagi ng path patungo sa behaviour sa hierarchy. |
| `IsScriptInitialized : bool` | Nagsasaad kung natapos nang mag-initialize ang script. |
| `Globals : Table` | Ang table na naglalaman ng mga global ng script. |

## Mga method [#methods]

| Method | Paglalarawan |
| --- | --- |
| `Crash(string message) : void` | Isinusulat ang `message` sa log bilang error, nagpapakita ng popup na may error, dini-disable ang component at inaalis ang interpreter. Nananatili sa GameObject ang component. |
| `Destroy(string message) : void` | Isinasagawa ang mga aksiyon ng `Crash` bago i-destroy ang component. |
| `GetPath() : string` | Ibinabalik ang `/` na sinusundan ng mga bahagi ng `PathArray` na pinagdugtong gamit ang `/`. |
| `GetOwnerID() : string` | User ID ng gumagamit ng avatar o ng nag-spawn ng prop. Para sa world, `"SYSTEM"` ang ibinabalik. |
| `GetObjectID() : string` | Asset ID ng avatar, prop o world na kinabibilangan ng script. |
| `CallGlobalFunction(string name, ...) : value` | Tinatawag ang global na function na `name` gamit ang anumang bilang ng argument at ibinabalik ang resulta. Naglalabas ng error kung pangalan ng function ng event ang ibinigay (`Start`, `Update`, `OnTriggerEnter` at iba pa). |
| `GetGlobalBoolean(string name) : bool?` | Ibinabalik ang value ng global bilang boolean, o `nil` kung hindi tumatakbo ang script. |
| `GetGlobalNumber(string name) : number?` | Ibinabalik ang value ng global bilang number. |
| `GetGlobalString(string name) : string?` | Ibinabalik ang value ng global bilang string. |
| `GetGlobalTable(string name) : table?` | Ibinabalik ang table ng global bilang read-only. |

Mga global lamang ang naa-access sa paraang ito. Kapag `local` ang deklarasyon ng isang function o variable, hindi ito maaaring tawagin o basahin mula sa ibang script, kaya ito ang pangunahing paraan upang manatiling pribado ang mga detalye sa loob ng script (tingnan ang [Gabay sa Seguridad para sa mga Creator](../security#rule-1-scope)).

## Halimbawa [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
