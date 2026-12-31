---
title: "Globale variabelen"
description: "De globale variabelen die bij de start van elk Lua-script in ChilloutVR beschikbaar zijn, waaronder require, hulpfuncties, contextvlaggen, scriptobjecten, Bound Objects, API's van het spel en de standaardbibliotheek."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Elk script begint met dezelfde globale variabelen, waaronder `require`, de hulpfuncties `cast`, `typeof` en `IsValid`, vlaggen die aangeven waar het script draait, de eigen objecten `gameObject`, `transform`, `BoundObjects` en `Script`, permanente lokale opslag via `Storage` en zes API-objecten van het spel. Gebruik deze namen niet voor zelf gedefinieerde variabelen. Voor alles daarbuiten is `require(...)` nodig.

## Modules [#modules]

`require(moduleName)` laadt een module en geeft die terug. Een volgende aanroep voor dezelfde module geeft hetzelfde object terug.

| Modulenaam | Inhoud | Naslag |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindingsoverzicht](./bindings#system) |
| `UnityEngine` | Basistypen van Unity, wiskundige structs, fysica, rendering, audio en deeltjes | [UnityEngine-bindings](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` en bijbehorende typen | [UnityEngine-bindings](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-componenten | [UnityEngine-bindings](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Bindingsoverzicht](./bindings#cvr) |
| `CVR.CCK` | CCK-componenten en bijbehorende enums | [CCK- en RCC-bindings](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindingsoverzicht](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- en RCC-bindings](./bindings-cck#rcc-realistic-car-controller) |

Voor alle andere namen geeft de functie `nil` terug. Dat geldt ook voor `CVR.Network` en alle standaardbibliotheken van Lua die niet geladen zijn. Als een vermelding in `BoundObjects` een bepaalde module nodig heeft, bijvoorbeeld voor een gekoppelde `AudioSource`, laadt het spel die module automatisch. Voor toegang tot de statische API-elementen, enums en constructors van de module blijft `require` nodig.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hulpfuncties [#helper-functions]

| Functie | Beschrijving |
| --- | --- |
| `IsValid(object) : bool` | Geeft `false` terug voor `nil`, vernietigde Unity-objecten en API-objecten die niet meer geldig zijn, zoals een [speler](./player-api#player) die de instantie heeft verlaten. Controleer hiermee eerder opgeslagen objecten vóór gebruik. |
| `typeof(object) : string` | De volledige typenaam van de waarde, bijvoorbeeld `"UnityEngine.Transform"`. Geeft `nil` terug voor vernietigde Unity-objecten en ongeldige API-objecten. |
| `cast(object, typeName) : value` | Hetzelfde object als een ander type, bijvoorbeeld `cast(component, "UnityEngine.Collider")`. Geef de volledige typenaam op als `typeName`. |
| `print(...)` | Schrijft `print: <text>` naar het logbestand van het script (zie hieronder). Regeleinden en andere stuurtekens worden verwijderd, zodat elke `print` één regel oplevert. |
| `error(message)`, `assert(value, message)` | Veroorzaken een Lua-fout. Scripts kunnen fouten niet opvangen, dus binnen een gebeurtenisfunctie stopt het script hierdoor. Zie [Gebeurtenissen](./events#when-something-goes-wrong). |

De uitvoer van `print`, waarschuwingen van het spel en scriptfouten verschijnen op twee plaatsen. In `Player.log` begint elke regel met `[Lua]`, gevolgd door het pad en de naam van het object waarop het script staat. In de Lua-console in het hoofdmenu van het spel staan alle actieve scripts onder de naam van hun scriptasset. [Logbestanden](/logs/) legt uit waar `Player.log` staat.

## Contextvlaggen [#context-flags]

| Globale variabele | Beschrijving |
| --- | --- |
| `RunningOnClient` | `true` als het script op een client draait. Momenteel altijd `true`. |
| `RunningOnServer` | `true` als het script op een server draait. Momenteel altijd `false`. |
| `RunningInAvatar` | Het script staat op een avatar. |
| `RunningInProp` | Het script staat op een prop. |
| `RunningInWorld` | Het script staat in een wereld. |
| `IsWornByMe` | Bij avatars `true` voor de speler die de avatar draagt en `false` voor alle overige spelers. Buiten avatars `nil`. |
| `IsSpawnedByMe` | Bij props `true` voor de speler die de prop heeft gespawnd en `false` voor alle overige spelers. Buiten props `nil`. |

Standaard staat de schakelaar voor het uitvoeren van het script aan. Alleen de speler die de avatar draagt of de prop heeft gespawnd voert dan het avatar- of propscript uit, waardoor `IsWornByMe` en `IsSpawnedByMe` daar altijd `true` zijn. Zodra de schakelaar uitstaat, worden deze vlaggen relevant. Zie [Context en rechten](./context-and-permissions#which-players-run-your-script) voor de werking van de schakelaar.

## Objecten van het script [#the-scripts-own-objects]

| Globale variabele | Beschrijving |
| --- | --- |
| `gameObject` | Het GameObject waarop de component `CVR Lua ClientBehaviour` staat. Het behoort tot de eigen content van het script en kan dus worden gewijzigd. |
| `transform` | De Transform van dat GameObject. |
| `name` | De naam van het GameObject. |
| `Hash` | De SHA-512-hash van de scripttekst, gecodeerd in Base64. |
| `BoundObjects` | Alleen-lezen tabel met de Bound Objects die op de component zijn ingesteld. De opgegeven namen dienen als sleutels. Zie hieronder. |
| [`Script`](./lua-behaviour) | De actieve `CVRLuaClientBehaviour`. Bijvoorbeeld `Script.Destroy("done")`. |
| [`Storage`](./storage) | Permanente lokale opslag voor deze content. |

### Bound Objects [#bound-objects]

Via Bound Objects kan een script andere objecten binnen de eigen content bereiken. Klik op de component op Add Bound Object, voer in de linkerkolom een naam in en sleep het object naar de rechterkolom. Met de knop C naast een GameObject is een afzonderlijke component van dat GameObject te selecteren. In het script is de vermelding beschikbaar als `BoundObjects.<name>`.

Een vermelding kan een GameObject, een component of een ander Unity-object zijn, zoals een materiaal, textuur of audioclip. Een gekoppelde component is beschikbaar als het eigen componenttype. Koppel dus de `MeshRenderer` zelf om API-elementen van de renderer aan te roepen. Als twee vermeldingen dezelfde naam hebben, geldt de laatste.

Sommige vermeldingen krijgen de waarde `nil`. Het logbestand van het script geeft aan welke situatie van toepassing is.

| Situatie | Melding in het logbestand |
| --- | --- |
| De naam is leeg of bestaat alleen uit spaties. | Het spel slaat de vermelding over en geeft een waarschuwing. |
| De referentie is leeg. | `Found a null reference assigned to BoundObjects.<name>` |
| Het GameObject of de component bevindt zich buiten de eigen avatar of prop van het script. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Het gaat om een prefab en het script draait buiten een wereld. | Alleen wereldscripts kunnen prefabs koppelen. Het logbestand van het spel vermeldt de overgeslagen prefab. |
| Lua ondersteunt het objecttype niet. | `There are currently no bindings for <type>.` |

Controleer elke vermelding vóór gebruik, bijvoorbeeld met `if not BoundObjects.Door then return end`, zodat een ontbrekende binding geen fout veroorzaakt die het script stopt.

## API's van het spel [#game-apis]

| Globale variabele | Beschrijving | Voorbeeld |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spelers in de instantie. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | De lokale avatar en de avatar waarop het script draait. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | De huidige instantie. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props in de instantie. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | De huidige wereld. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Runtimegizmo's. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standaardbibliotheek [#standard-library]

Scripts draaien in MoonSharp, een Lua 5.2-interpreter, waarin een deel van de standaardbibliotheek beschikbaar is.

| Beschikbaar | Functies |
| --- | --- |
| Basisfuncties | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metatabellen | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Bibliotheken | `string`, `table`, `math`, `coroutine`, `bit32` |
| Tijd | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Constanten | `_G`, `_VERSION` |

Niet beschikbaar zijn `pcall` en `xpcall`, de laadfuncties (`load`, `loadstring`, `loadfile`, `dofile`), `io`, de overige functies van `os`, `debug` en `json`. De hierboven beschreven modulelader vervangt de standaardfunctie `require`. Zonder `pcall` kan een script fouten niet opvangen. Controleer waarden daarom vóór gebruik met `IsValid` of door te testen op `nil`.
