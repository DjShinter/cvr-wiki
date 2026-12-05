---
title: "Globale værdier"
description: "Alle globale værdier, som ChilloutVR registrerer for et Lua-script, fra require og hjælpefunktioner til kontekstflag, scriptets egne objekter og spillets API'er."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` giver hvert script det samme sæt skrivebeskyttede globale værdier. Du får `require`, `cast`, `typeof` og `IsValid`, kontekstflagene `Running*`, `IsWornByMe` og `IsSpawnedByMe`, scriptets egne `gameObject`, `transform`, `BoundObjects` og `Script` samt `Storage` og seks API-objekter. Alt derudover indlæser du med `require(...)`.

## Moduler

`require(moduleName)` returnerer et modulobjekt og registrerer modulets typer med wrappere i fortolkeren. Hvis du kalder funktionen igen med samme modulnavn, får du det samme objekt.

| Modulnavn | Indhold | Reference |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindingskatalog](./bindings#system) |
| `UnityEngine` | Grundlæggende Unity-typer, structs til matematik, fysik, rendering, lyd og partikler | [UnityEngine-bindinger](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` og beslægtede typer | [UnityEngine-bindinger](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponenter | [UnityEngine-bindinger](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindingskatalog](./bindings#cvr) |
| `CVR.CCK` | CCK-komponenter og deres enumtyper | [Bindinger til CCK og RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindingskatalog](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Bindinger til CCK og RCC](./bindings-cck#rcc-realistic-car-controller) |

Alle andre navne giver `nil`, også `CVR.Network`. Hvis en post i `BoundObjects` kræver et modul, f.eks. fordi du har bundet en `AudioSource`, indlæser spillet modulet for dig. Du skal stadig bruge `require` for at få adgang til modulets statiske medlemmer og konstruktører.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hjælpefunktioner [#helper-functions]

| Funktion | Beskrivelse |
| --- | --- |
| `IsValid(object) : bool` | Returnerer `false` for `nil`, destruerede Unity-objekter og API-objekter, der ikke længere er gyldige, f.eks. en [spiller](./player-api#player), der har forladt instansen. Bruger Unitys egen kontrol for null på Unity-objekter. |
| `typeof(object) : string` | Det fulde .NET-typenavn på værdien i wrapperen, f.eks. `"UnityEngine.Transform"`. Returnerer `nil` for destruerede Unity-objekter og ugyldige API-objekter. |
| `cast(wrapper, typeName) : value` | Pakker værdien ind i en wrapper for en anden type, f.eks. `cast(component, "UnityEngine.Collider")`. `typeName` er det fulde typenavn. |
| `print(...)` | Skriver `print: <text>` til spillets log og scriptkonsollen. |

## Kontekstflag

| Global værdi | Beskrivelse |
| --- | --- |
| `RunningOnClient` | `true` når scriptet kører på en klient. Altid `true` i den nuværende version. |
| `RunningOnServer` | `true` når scriptet kører på en server. Altid `false` i den nuværende version. |
| `RunningInAvatar` | Scriptet sidder på en avatar. |
| `RunningInProp` | Scriptet sidder på en prop. |
| `RunningInWorld` | Scriptet ligger i en verden. |
| `IsWornByMe` | På avatarer får spilleren, der bærer avataren, `true`, og alle andre får `false`. Uden for avatarer er værdien `nil`. |
| `IsSpawnedByMe` | På props får spilleren, der spawnede proppen, `true`, og alle andre får `false`. Uden for props er værdien `nil`. |

## Scriptets egne objekter

| Global værdi | Beskrivelse |
| --- | --- |
| `gameObject` | Det GameObject, som `CVRLuaClientBehaviour` sidder på (adgangsområdet `SELF`). |
| `transform` | Det pågældende GameObjects transform. |
| `name` | Komponentens navn. |
| `Hash` | Scripttekstens SHA-512-hashværdi, kodet i Base64. |
| `BoundObjects` | Skrivebeskyttet tabel over de objekter, du har angivet i feltet Bound Objects på komponenten i Unity. Brug de navne, du selv har givet objekterne, som nøgler. Se nedenfor. |
| [`Script`](./lua-behaviour) | Den kørende `CVRLuaClientBehaviour`. F.eks. `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal lagring for dette indhold. |

### Bound Objects

En post kan være et GameObject, en komponent eller et andet Unity-objekt, f.eks. et materiale eller en tekstur. Spillet springer poster uden navn over og skriver en advarsel. En post får værdien `nil` i fire tilfælde. Referencen kan være tom, pege uden for scriptets eget indhold (f.eks. noget uden for din avatar eller prop), pege på en prefab, selv om scriptet ikke ligger i en verden (kun scripts i verdener kan binde prefabs), eller pege på et objekt af en type uden Lua-bindinger. Du kan se årsagen i scriptloggen.

## Spillets API'er

| Global værdi | Beskrivelse | Eksempel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spillere i instansen. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Den lokale avatar og scriptets egen avatar. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Den aktuelle instans. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props i instansen. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Den aktuelle verden. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmoer under kørsel. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbibliotek [#standard-library]

MoonSharps grundmoduler giver dit script basisfunktioner, globale konstanter, iteratorer til tabeller, metatabeller, `string`, `table`, `math`, `coroutine`, `bit32` og tidsfunktionerne i `os`. Indlæsningsfunktionerne (`load`, `loadstring`, `dofile`), fejlhåndteringsfunktionerne (`pcall`, `xpcall`, `error`), `io`, resten af `os`, `debug` og `json` bliver ikke indlæst. Spillet bruger sin egen modulindlæser, der er beskrevet ovenfor, i stedet for standardfunktionen `require`.
