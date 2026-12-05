---
title: "Lua Behaviour"
description: "Mga miyembro ng global na Script (CVRLuaClientBehaviour) para sa pagkakakilanlan, paghinto o pag-destroy, at pagbasa o pagtawag sa mga global ng ibang script."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

Ang global na `Script` ay ang mismong tumatakbong `CVRLuaClientBehaviour`. Gamit ito, puwede mong ihinto ang script (`Crash`, `Destroy`), alamin kung saan ito tumatakbo (`GetPath`, `GetOwnerID`, `GetObjectID`), at basahin o tawagin ang mga global ng ibang script kung may reference ka rito.

## Pagkuha ng behaviour

Ang `Script` ay sarili mong behaviour. Para ma-access ang ibang script, i-bind ang `CVRLuaClientBehaviour` component nito sa `BoundObjects` o hanapin ito gamit ang `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` sa isang GameObject na may access ka. Pareho ang mga miyembrong makukuha mo sa dalawang paraan.

Kasama rin sa behaviour ang mga karaniwang miyembro ng component gaya ng `gameObject`, `transform`, `name`, `tag`, `enabled` (mababago lang para sa mga behaviour na nasa sarili mong content), `isActiveAndEnabled`, `CompareTag` at mga method na kabilang sa `GetComponent*`.

## Mga property

| Pangalan | Paglalarawan |
| --- | --- |
| `Hash : string` | SHA-512 hash ng text ng script, naka-encode sa Base64. |
| `HashBytes : byte[]` | Parehong hash bilang mga byte. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Pangalan ng script asset. |
| `PathArray : string[]` | Mga bahagi ng path ng behaviour sa hierarchy. |
| `IsScriptInitialized : bool` | Kung tapos nang mag-initialize ang script. |
| `Globals : Table` | Table ng mga global ng script. |

## Mga method

| Method | Paglalarawan |
| --- | --- |
| `Crash(string message) : void` | Nilo-log ang `message` bilang error, nagpapakita ng error popup, dini-disable ang component at inaalis ang interpreter. Mananatili ang component sa GameObject. |
| `Destroy(string message) : void` | Katulad ng `Crash`, pero dini-destroy din ang component pagkatapos. |
| `GetPath() : string` | `/` na sinusundan ng mga bahagi ng `PathArray` na pinagdugtong gamit ang `/`. |
| `GetOwnerID() : string` | User ID ng nagsusuot ng avatar o nag-spawn ng prop. `"SYSTEM"` para sa mga world. |
| `GetObjectID() : string` | Asset ID ng avatar, prop o world na kinalalagyan ng script. |
| `CallGlobalFunction(string name, ...) : value` | Tinatawag ang global function na `name` na may kahit ilang argument at ibinabalik ang resulta nito. Magkaka-error kung pangalan ito ng event function (`Start`, `Update`, `OnTriggerEnter` at iba pa). |
| `GetGlobalBoolean(string name) : bool?` | Value ng global bilang boolean, o `nil` kung hindi tumatakbo ang script. |
| `GetGlobalNumber(string name) : number?` | Value ng global bilang number. |
| `GetGlobalString(string name) : string?` | Value ng global bilang string. |
| `GetGlobalTable(string name) : table?` | Read-only na table ng global. |

Mga global lang ang maa-access mo sa paraang ito. Hindi mababasa o matatawag ng ibang script ang mga variable at function na dineklara bilang `local`. Ito ang pangunahing paraan para manatiling pribado ang mga detalye sa loob ng script mo (tingnan ang [Seguridad](../security#rule-1-scope)).

## Halimbawa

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
