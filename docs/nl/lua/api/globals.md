---
title: "Globale variabelen"
description: "Alle globale variabelen die ChilloutVR voor een Lua-script registreert, waaronder require, hulpfuncties, contextvlaggen, eigen objecten van het script en de API's van het spel."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Elk script begint met dezelfde globale variabelen. Ze zijn alleen-lezen en worden ingesteld door `LuaScriptFactory.ForLuaBehaviour`. Je krijgt `require`, `cast`, `typeof` en `IsValid`, de contextvlaggen `Running*`, `IsWornByMe` en `IsSpawnedByMe`, de eigen objecten `gameObject`, `transform`, `BoundObjects` en `Script`, plus `Storage` en zes API-objecten. De rest laad je met `require(...)`.

## Modules

`require(moduleName)` geeft een moduleobject terug en registreert de typen uit die module bij de interpreter als wrappers. Bij een tweede aanroep krijg je hetzelfde object terug.

| Modulenaam | Inhoud | Naslag |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindingsoverzicht](./bindings#system) |
| `UnityEngine` | Basistypen van Unity, wiskundige structs, fysica, rendering, audio en deeltjes | [UnityEngine-bindings](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` en verwante typen | [UnityEngine-bindings](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-componenten | [UnityEngine-bindings](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindingsoverzicht](./bindings#cvr) |
| `CVR.CCK` | CCK-componenten en hun enums | [CCK- en RCC-bindings](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindingsoverzicht](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- en RCC-bindings](./bindings-cck#rcc-realistic-car-controller) |

Elke andere naam levert `nil` op. Dat geldt ook voor `CVR.Network`. Als een item in `BoundObjects` een module nodig heeft, bijvoorbeeld een gekoppelde `AudioSource`, laadt het spel die module voor je. Om de statische leden en constructors van de module te gebruiken heb je nog steeds `require` nodig.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hulpfuncties

| Functie | Beschrijving |
| --- | --- |
| `IsValid(object) : bool` | Geeft `false` terug voor `nil`, vernietigde Unity-objecten en API-objecten die niet meer geldig zijn, bijvoorbeeld een [Player](./player-api#player) die is weggegaan. Voor Unity-objecten gebruikt de functie de nullcontrole van Unity. |
| `typeof(object) : string` | De volledig gekwalificeerde .NET-typenaam van de waarde in de wrapper, bijvoorbeeld `"UnityEngine.Transform"`. Geeft `nil` terug voor vernietigde Unity-objecten en ongeldige API-objecten. |
| `cast(wrapper, typeName) : value` | Geeft dezelfde waarde terug in een wrapper van een ander type, bijvoorbeeld `cast(component, "UnityEngine.Collider")`. `typeName` is de volledig gekwalificeerde typenaam. |
| `print(...)` | Schrijft `print: <text>` naar het logbestand van het spel en de scriptconsole. |

## Contextvlaggen

| Globale variabele | Beschrijving |
| --- | --- |
| `RunningOnClient` | `true` als het script op een client draait. Momenteel altijd `true`. |
| `RunningOnServer` | `true` als het script op een server draait. Momenteel altijd `false`. |
| `RunningInAvatar` | Het script staat op een avatar. |
| `RunningInProp` | Het script staat op een prop. |
| `RunningInWorld` | Het script staat in een wereld. |
| `IsWornByMe` | Op avatars `true` voor de speler die de avatar draagt en `false` voor alle anderen. Buiten avatars is de waarde `nil`. |
| `IsSpawnedByMe` | Op props `true` voor de speler die de prop heeft gespawnd en `false` voor alle anderen. Buiten props is de waarde `nil`. |

## Eigen objecten van het script

| Globale variabele | Beschrijving |
| --- | --- |
| `gameObject` | Het GameObject waarop de `CVRLuaClientBehaviour` staat (scope `SELF`). |
| `transform` | De Transform van dat GameObject. |
| `name` | De naam van de component. |
| `Hash` | De SHA-512-hash van de scripttekst, gecodeerd in Base64. |
| `BoundObjects` | Alleen-lezen tabel met de objecten die je in de editor bij Bound Objects op de component hebt ingesteld. De namen die je ze gaf, zijn de sleutels van de tabel. Zie hieronder. |
| [`Script`](./lua-behaviour) | De actieve `CVRLuaClientBehaviour`. Een voorbeeld is `Script.Destroy("done")`. |
| [`Storage`](./storage) | Permanente lokale opslag voor deze content. |

### Bound Objects

Een item kan een GameObject zijn, een component of een ander Unity-object, zoals een materiaal of textuur. Het spel slaat items zonder naam over en geeft daarbij een waarschuwing. In vier gevallen wordt een item `nil`. Dat gebeurt als de referentie leeg is, als die naar iets buiten de eigen content van het script verwijst (bijvoorbeeld naar iets buiten je avatar of prop), als het een prefab is en het script niet in een wereld staat (alleen wereldscripts kunnen prefabs koppelen), of als er geen Lua-bindings voor het type zijn. In het logbestand van het script staat welke reden van toepassing is.

## API's van het spel

| Globale variabele | Beschrijving | Voorbeeld |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spelers in de instantie. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | De lokale avatar en de eigen avatar van het script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | De huidige instantie. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props in de instantie. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | De huidige wereld. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Runtimegizmo's. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standaardbibliotheek

Scripts krijgen de basismodules van MoonSharp voor basisfuncties, globale constanten, tabeliterators en metatabellen. Ook `string`, `table`, `math`, `coroutine`, `bit32` en de tijdfuncties uit `os` zijn beschikbaar. De laadfuncties (`load`, `loadstring`, `dofile`), de functies voor foutafhandeling (`pcall`, `xpcall`, `error`), `io`, de rest van `os`, `debug` en `json` worden niet geladen. CVR vervangt de standaardfunctie `require` door de modulelader die hierboven staat beschreven.
