---
title: "Globala variabler och funktioner"
description: "Alla globala variabler och funktioner som spelet registrerar för ett Lua-skript i ChilloutVR, inklusive require, hjälpfunktioner, kontextflaggor, skriptets egna objekt och spelets API:er."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Alla skript börjar med samma uppsättning skrivskyddade globala variabler och funktioner som `LuaScriptFactory.ForLuaBehaviour` registrerar. Du får `require`, `cast`, `typeof` och `IsValid`, kontextflaggorna `Running*`, `IsWornByMe` och `IsSpawnedByMe`, skriptets egna `gameObject`, `transform`, `BoundObjects` och `Script`, samt `Storage` och sex API-objekt. Resten får du via `require(...)`.

## Moduler

`require(moduleName)` returnerar ett modulobjekt och registrerar modulens omslutna typer i tolken. Nästa gång du anropar funktionen för samma modul får du tillbaka samma objekt.

| Modulnamn | Innehåll | Referens |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindningskatalogen](./bindings#system) |
| `UnityEngine` | Grundläggande Unity-typer, matematiska strukturer, fysik, rendering, ljud och partiklar | [UnityEngine-bindningar](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` och närliggande typer | [UnityEngine-bindningar](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponenter | [UnityEngine-bindningar](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindningskatalogen](./bindings#cvr) |
| `CVR.CCK` | CCK-komponenter och deras uppräkningstyper | [CCK- och RCC-bindningar](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindningskatalogen](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- och RCC-bindningar](./bindings-cck#rcc-realistic-car-controller) |

Alla andra namn ger `nil`, även `CVR.Network`. Om en post i `BoundObjects` behöver en modul, till exempel en bunden `AudioSource`, laddar spelet den åt dig. För att komma åt modulens statiska medlemmar och konstruktorer behöver du ändå anropa `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hjälpfunktioner [#helper-functions]

| Funktion | Beskrivning |
| --- | --- |
| `IsValid(object) : bool` | Returnerar `false` för `nil`, förstörda Unity-objekt och API-objekt som inte längre är giltiga, till exempel ett [Player-objekt](./player-api#player) för en spelare som har lämnat instansen. Använder Unitys nullkontroll för Unity-objekt. |
| `typeof(object) : string` | Det fullständiga .NET-typnamnet för det omslutna värdet, till exempel `"UnityEngine.Transform"`. Returnerar `nil` för förstörda Unity-objekt och ogiltiga API-objekt. |
| `cast(wrapper, typeName) : value` | Lägger ett nytt omslag runt värdet som en annan typ, till exempel `cast(component, "UnityEngine.Collider")`. Ange det fullständiga typnamnet i `typeName`. |
| `print(...)` | Skriver `print: <text>` i spelloggen och skriptkonsolen. |

## Kontextflaggor

| Global variabel | Beskrivning |
| --- | --- |
| `RunningOnClient` | `true` när skriptet körs på en klient. Alltid `true` i dag. |
| `RunningOnServer` | `true` när skriptet körs på en server. Alltid `false` i dag. |
| `RunningInAvatar` | Skriptet sitter på en avatar. |
| `RunningInProp` | Skriptet sitter på en prop. |
| `RunningInWorld` | Skriptet finns i en värld. |
| `IsWornByMe` | På avatarer är värdet `true` för den som bär avataren och `false` för alla andra. Utanför avatarer är värdet `nil`. |
| `IsSpawnedByMe` | På props är värdet `true` för spelaren som spawnade propen och `false` för alla andra. Utanför props är värdet `nil`. |

## Skriptets egna objekt

| Global variabel | Beskrivning |
| --- | --- |
| `gameObject` | Det GameObject som `CVRLuaClientBehaviour` sitter på (åtkomstomfång `SELF`). |
| `transform` | Transform-komponenten på samma GameObject. |
| `name` | Skriptkomponentens namn. |
| `Hash` | Skripttextens SHA-512-hashvärde, Base64-kodat. |
| `BoundObjects` | Skrivskyddad tabell över objekten du anger under Bound Objects på komponenten i Unity. Använd namnen du gav objekten som nycklar. Se nedan. |
| [`Script`](./lua-behaviour) | Komponenten `CVRLuaClientBehaviour` som kör skriptet. Exempelvis `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal lagring mellan körningar för det här innehållet. |

### Bound Objects

En post kan vara ett GameObject, en komponent eller något annat Unity-objekt, till exempel ett material eller en textur. Spelet hoppar över poster utan namn och loggar en varning. En post blir `nil` i fyra fall. Referensen kan vara tom, peka utanför skriptets eget innehåll (till exempel utanför din avatar eller prop), peka på en prefab från ett skript som inte finns i en värld (bara världsskript kan binda prefabs) eller ha en typ som saknar Lua-bindningar. Skriptloggen visar vad som hände.

## Spel-API:er

| Global variabel | Beskrivning | Exempel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spelarna i instansen. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Den lokala avataren och skriptets egen avatar. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Den aktuella instansen. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props i instansen. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Den aktuella världen. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmos vid körtid. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbibliotek [#standard-library]

Skript får följande grundmoduler från MoonSharp. Här ingår basfunktioner, globala konstanter, tabelliteratorer, metatabeller, `string`, `table`, `math`, `coroutine`, `bit32` och tidsfunktionerna i `os`. Spelet laddar varken inläsningsfunktionerna (`load`, `loadstring`, `dofile`), felhanteringsfunktionerna (`pcall`, `xpcall`, `error`), `io`, resten av `os`, `debug` eller `json`. Standardversionen av `require` är ersatt med CVR:s modulladdare som beskrivs ovan.
