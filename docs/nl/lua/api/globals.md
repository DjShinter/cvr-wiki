---
title: "Globale variabelen"
description: "De globale variabelen die ChilloutVR voor Lua-scripts registreert, van require en andere hulpfuncties tot contextvlaggen, scriptobjecten en API's van het spel."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` stelt voor elk script dezelfde set globale variabelen in, die alleen-lezen zijn. Daaronder vallen `require`, `cast`, `typeof` en `IsValid`, de contextvlaggen `Running*`, `IsWornByMe` en `IsSpawnedByMe`, de eigen objecten `gameObject`, `transform`, `BoundObjects` en `Script`, naast `Storage` en zes API-objecten. Voor alles daarbuiten is `require(...)` nodig.

## Modules [#modules]

`require(moduleName)` registreert de typen van de module bij de interpreter als wrappers en geeft het moduleobject terug. Een volgende aanroep voor dezelfde module geeft hetzelfde object terug.

| Modulenaam | Inhoud | Naslag |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindingsoverzicht](./bindings#system) |
| `UnityEngine` | Kerntypen van Unity, structs voor wiskundige bewerkingen, fysica, rendering, audio en deeltjes | [UnityEngine-bindings](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` en bijbehorende typen | [UnityEngine-bindings](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-componenten | [UnityEngine-bindings](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindingsoverzicht](./bindings#cvr) |
| `CVR.CCK` | CCK-componenten en bijbehorende enums | [CCK- en RCC-bindings](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindingsoverzicht](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- en RCC-bindings](./bindings-cck#rcc-realistic-car-controller) |

De modulelader geeft voor alle overige namen `nil` terug, ook voor `CVR.Network`. Heeft een vermelding in `BoundObjects` een module nodig, bijvoorbeeld voor een gekoppelde `AudioSource`, dan laadt het spel die module automatisch. Voor toegang tot de statische API-elementen en constructors blijft `require` nodig.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hulpfuncties [#helper-functions]

| Functie | Beschrijving |
| --- | --- |
| `IsValid(object) : bool` | Geeft `false` terug voor `nil`, vernietigde Unity-objecten en ongeldige API-objecten, zoals een [speler](./player-api#player) die de instantie heeft verlaten. Bij Unity-objecten volgt de functie de uitkomst van Unity's nullcontrole. |
| `typeof(object) : string` | Geeft de volledig gekwalificeerde .NET-typenaam van de waarde in de wrapper terug, bijvoorbeeld `"UnityEngine.Transform"`. Voor vernietigde Unity-objecten en ongeldige API-objecten is de retourwaarde `nil`. |
| `cast(wrapper, typeName) : value` | Verpakt dezelfde waarde opnieuw als een ander type, bijvoorbeeld met `cast(component, "UnityEngine.Collider")`. Geef de volledig gekwalificeerde typenaam op als `typeName`. |
| `print(...)` | Schrijft naar het logbestand van het spel en de scriptconsole in de vorm `print: <text>`. |

## Contextvlaggen [#context-flags]

| Globale variabele | Beschrijving |
| --- | --- |
| `RunningOnClient` | De waarde is `true` als het script op de client draait. In de huidige build is die altijd `true`. |
| `RunningOnServer` | Voor een script dat op de server draait is de waarde `true`. In de huidige build is die altijd `false`. |
| `RunningInAvatar` | Geeft aan dat het script op een avatar draait. |
| `RunningInProp` | Geeft aan dat het script op een prop draait. |
| `RunningInWorld` | Geeft aan dat het script in een wereld draait. |
| `IsWornByMe` | Bij een avatar is de waarde `true` voor de speler die de avatar draagt en `false` voor alle andere spelers. Buiten een avatar is de waarde `nil`. |
| `IsSpawnedByMe` | Bij een prop is de waarde `true` voor de speler die de prop heeft gespawnd en `false` voor alle andere spelers. Buiten een prop is de waarde `nil`. |

## Objecten van het script [#the-scripts-own-objects]

| Globale variabele | Beschrijving |
| --- | --- |
| `gameObject` | Het GameObject waaraan de component `CVRLuaClientBehaviour` is toegevoegd (scope `SELF`). |
| `transform` | De Transform die bij dat GameObject hoort. |
| `name` | De componentnaam. |
| `Hash` | De in Base64 gecodeerde SHA-512-hash van de scripttekst. |
| `BoundObjects` | Een alleen-lezen tabel met de objecten die in de editor bij de component onder Bound Objects zijn ingesteld. Hun opgegeven namen dienen als sleutels, zoals hieronder beschreven. |
| [`Script`](./lua-behaviour) | De actieve scriptinstantie van het type `CVRLuaClientBehaviour`, bijvoorbeeld aan te spreken met `Script.Destroy("done")`. |
| [`Storage`](./storage) | Permanente lokale opslag die bij de content hoort. |

### Bound Objects [#bound-objects]

Een vermelding kan verwijzen naar een GameObject, een component of een ander Unity-object, zoals een materiaal of textuur. Ontbreekt de naam, dan slaat het spel de vermelding over en geeft het een waarschuwing. De waarde wordt `nil` als de referentie leeg is, als die naar een object buiten de eigen content van het script verwijst (bijvoorbeeld buiten de avatar of prop), als die naar een prefab verwijst terwijl het script buiten een wereld draait (alleen wereldscripts kunnen prefabs koppelen), of als het objecttype geen Lua-bindings heeft. Het logbestand van het script vermeldt welke oorzaak van toepassing is.

## API's van het spel [#game-apis]

| Globale variabele | Beschrijving | Voorbeeld |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | De spelers in de instantie. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | De lokale avatar en de avatar waarop het script draait. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Gegevens over de huidige instantie. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | De props in de instantie. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Gegevens over de huidige wereld. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Runtimegizmo's in het spel. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standaardbibliotheek [#standard-library]

De basismodules van MoonSharp die het spel laadt, omvatten basisfuncties, globale constanten, tabeliterators, metatabellen, `string`, `table`, `math`, `coroutine`, `bit32` en de tijdfuncties van `os`. Het spel laadt de laadfuncties (`load`, `loadstring`, `dofile`), de functies voor foutafhandeling (`pcall`, `xpcall`, `error`), `io`, de overige functies van `os`, `debug` en `json` niet. Voor `require` gebruikt CVR de hierboven beschreven modulelader in plaats van de standaardfunctie.
