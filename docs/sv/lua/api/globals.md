---
title: "Globala variabler och funktioner"
description: "Skrivskyddade globala variabler och funktioner i ChilloutVR:s Lua-skript, från require och kontextflaggor till hjälpfunktioner, skriptets objekt och spelets API:er."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

När ett skript startar registrerar `LuaScriptFactory.ForLuaBehaviour` samma uppsättning skrivskyddade globala variabler och funktioner. Där ingår `require`, `cast`, `typeof` och `IsValid`, kontextflaggorna `Running*`, `IsWornByMe` och `IsSpawnedByMe`, skriptets egna `gameObject`, `transform`, `BoundObjects` och `Script` samt `Storage` och sex API-objekt. Allt som tillkommer utöver de här globala variablerna och funktionerna läses in via `require(...)`.

## Moduler [#modules]

Vid det första anropet till `require(moduleName)` registrerar funktionen modulens typer med bindningar i tolken och returnerar modulobjektet. Efterföljande anrop för samma modul returnerar samma objekt.

| Modulnamn | Innehåll | Referens |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindningskatalogen](./bindings#system) |
| `UnityEngine` | Unitys grundtyper, matematiska strukturer, fysik, rendering, ljud och partiklar | [UnityEngine-bindningar](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` och relaterade typer | [UnityEngine-bindningar](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponenter | [UnityEngine-bindningar](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindningskatalogen](./bindings#cvr) |
| `CVR.CCK` | CCK:s komponenter med tillhörande uppräkningstyper | [CCK- och RCC-bindningar](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindningskatalogen](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- och RCC-bindningar](./bindings-cck#rcc-realistic-car-controller) |

Funktionen returnerar `nil` för alla andra modulnamn, även `CVR.Network`. Spelet läser in modulen automatiskt om en post i `BoundObjects` kräver den, som när posten innehåller en bunden `AudioSource`. Åtkomst till modulens statiska medlemmar och konstruktorer kräver fortfarande ett anrop till `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hjälpfunktioner [#helper-functions]

| Funktion | Beskrivning |
| --- | --- |
| `IsValid(object) : bool` | Returnerar `false` för `nil`, förstörda Unity-objekt och API-objekt som har blivit ogiltiga, till exempel ett [Player-objekt](./player-api#player) för en spelare som lämnat instansen. För Unity-objekt används Unitys nullkontroll. |
| `typeof(object) : string` | Returnerar det fullständiga .NET-typnamnet för värdet i omslaget, till exempel `"UnityEngine.Transform"`, eller `nil` om värdet är ett förstört Unity-objekt eller ett ogiltigt API-objekt. |
| `cast(wrapper, typeName) : value` | Ger värdet ett nytt omslag med en annan typ, som i `cast(component, "UnityEngine.Collider")`. Parametern `typeName` anger det fullständiga typnamnet. |
| `print(...)` | Loggar `print: <text>` både i spelloggen och i skriptkonsolen. |

## Kontextflaggor [#context-flags]

| Global variabel | Beskrivning |
| --- | --- |
| `RunningOnClient` | Är `true` när skriptet körs på en klient. I den aktuella spelbuilden är värdet alltid `true`. |
| `RunningOnServer` | Är `true` när skriptet körs på en server. I den aktuella spelbuilden är värdet alltid `false`. |
| `RunningInAvatar` | Anger att skriptet tillhör en avatar. |
| `RunningInProp` | Anger att skriptet tillhör en prop. |
| `RunningInWorld` | Anger att skriptet tillhör en värld. |
| `IsWornByMe` | För avatarskript är värdet `true` för spelaren som bär avataren och `false` för övriga spelare. Utanför avatarer är värdet `nil`. |
| `IsSpawnedByMe` | För propskript är värdet `true` för spelaren som spawnade propen och `false` för övriga spelare. Utanför props är värdet `nil`. |

## Skriptets egna objekt [#the-scripts-own-objects]

| Global variabel | Beskrivning |
| --- | --- |
| `gameObject` | Det GameObject där komponenten `CVRLuaClientBehaviour` finns (åtkomstomfånget `SELF`). |
| `transform` | Objektets Transform-komponent. |
| `name` | Namnet på skriptkomponenten. |
| `Hash` | SHA-512-hashvärdet för skripttexten, kodat i Base64. |
| `BoundObjects` | Skrivskyddad tabell med objekten som angetts under Bound Objects på komponenten i Unity. Namnen som angetts där används som nycklar. Mer information finns i avsnittet nedan. |
| [`Script`](./lua-behaviour) | Instansen av `CVRLuaClientBehaviour` som kör skriptet. Det går till exempel att anropa `Script.Destroy("done")`. |
| [`Storage`](./storage) | Innehållets lokala lagring mellan körningar. |

### Bound Objects [#bound-objects]

En post kan innehålla ett GameObject, en komponent eller något annat Unity-objekt, till exempel ett material eller en textur. Spelet hoppar över poster som saknar namn och loggar då en varning. En post får värdet `nil` om referensen är tom, om den pekar utanför skriptets eget innehåll (till exempel utanför avataren eller propen som skriptet tillhör), om den pekar på en prefab när skriptet inte finns i en värld (bara världsskript kan binda prefabs) eller om objektets typ saknar Lua-bindningar. Skriptloggen anger vilken av orsakerna som gäller.

## Spel-API:er [#game-apis]

| Global variabel | Beskrivning | Exempel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spelarna i instansen. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Den lokala avataren och den avatar som skriptet tillhör. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Den aktuella instansen. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props i instansen. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Den aktuella världen. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmos vid körtid. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbibliotek [#standard-library]

MoonSharp tillhandahåller basfunktioner, globala konstanter, iteratorer för tabeller, metatabeller, `string`, `table`, `math`, `coroutine`, `bit32` och tidsfunktionerna i `os`. Spelet läser varken in laddningsfunktionerna (`load`, `loadstring`, `dofile`), felhanteringsfunktionerna (`pcall`, `xpcall`, `error`), `io`, resten av `os`, `debug` eller `json`. CVR:s modulladdare ovan ersätter standardbibliotekets `require`.
