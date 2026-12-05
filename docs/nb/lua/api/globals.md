---
title: "Globale verdier"
description: "Alle de globale verdiene spillet registrerer for et Lua-skript i ChilloutVR, inkludert require, hjelpefunksjoner, kontekstflagg, skriptets egne objekter og spill-API-ene."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Alle skript starter med det samme settet med skrivebeskyttede globale verdier, som `LuaScriptFactory.ForLuaBehaviour` setter opp. Du får `require`, `cast`, `typeof` og `IsValid`, kontekstflaggene `Running*`, `IsWornByMe` og `IsSpawnedByMe`, skriptets egne `gameObject`, `transform`, `BoundObjects` og `Script`, i tillegg til `Storage` og seks API-objekter. Resten laster du inn med `require(...)`.

## Moduler

`require(moduleName)` returnerer et modulobjekt og registrerer de innpakkede typene i modulen hos tolken. Hvis du kaller funksjonen på nytt med samme modulnavn, får du tilbake samme objekt.

| Modulnavn | Innhold | Referanse |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindingsoversikt](./bindings#system) |
| `UnityEngine` | Grunnleggende Unity-typer, matematiske strukturer, fysikk, gjengivelse, lyd og partikler | [Bindinger for UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` og beslektede typer | [Bindinger for UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponenter | [Bindinger for UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindingsoversikt](./bindings#cvr) |
| `CVR.CCK` | CCK-komponenter og tilhørende enum-typer | [Bindinger for CCK og RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindingsoversikt](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Bindinger for CCK og RCC](./bindings-cck#rcc-realistic-car-controller) |

Alle andre navn gir `nil`, også `CVR.Network`. Når en oppføring i `BoundObjects` trenger en modul (for eksempel en bundet `AudioSource`), laster spillet inn modulen for deg. Du trenger fortsatt `require` for å bruke modulens statiske medlemmer og konstruktører.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hjelpefunksjoner [#helper-functions]

| Funksjon | Beskrivelse |
| --- | --- |
| `IsValid(object) : bool` | Gir `false` for `nil`, destruerte Unity-objekter, og API-objekter som ikke lenger er gyldige (for eksempel en [Player-objekt](./player-api#player) for en spiller som har forlatt instansen). Bruker Unitys nullsjekk for Unity-objekter. |
| `typeof(object) : string` | Det fullstendige .NET-typenavnet til den innpakkede verdien, for eksempel `"UnityEngine.Transform"`. Returnerer `nil` for destruerte Unity-objekter, og ugyldige API-objekter. |
| `cast(wrapper, typeName) : value` | Pakker inn en verdi på nytt med en annen type, for eksempel `cast(component, "UnityEngine.Collider")`. Bruk det fullstendige typenavnet som `typeName`. |
| `print(...)` | Skriver `print: <text>` til spilloggen og skriptkonsollen. |

## Kontekstflagg

| Global verdi | Beskrivelse |
| --- | --- |
| `RunningOnClient` | `true` når skriptet kjører på en klient. I dag alltid `true`. |
| `RunningOnServer` | `true` når skriptet kjører på en server. I dag alltid `false`. |
| `RunningInAvatar` | Skriptet er på en avatar. |
| `RunningInProp` | Skriptet er på en rekvisitt. |
| `RunningInWorld` | Skriptet er i en verden. |
| `IsWornByMe` | På en avatar får spilleren som har den på seg, `true`. Alle andre får `false`. Utenfor avatarer er verdien `nil`. |
| `IsSpawnedByMe` | På en rekvisitt får spilleren som satte den ut, `true`. Alle andre får `false`. Utenfor rekvisitter er verdien `nil`. |

## Skriptets egne objekter

| Global verdi | Beskrivelse |
| --- | --- |
| `gameObject` | GameObject-objektet der `CVRLuaClientBehaviour` ligger (tilgangsområde `SELF`). |
| `transform` | Transformen til det samme GameObject-objektet. |
| `name` | Navnet på skriptkomponenten. |
| `Hash` | SHA-512-hashverdien til skriptteksten, kodet med Base64. |
| `BoundObjects` | Skrivebeskyttet tabell over objektene du la inn under Bound Objects på komponenten i editoren. Navnene du ga dem, brukes som nøkler. Se nedenfor. |
| [`Script`](./lua-behaviour) | Instansen av `CVRLuaClientBehaviour` som kjører skriptet. For eksempel `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal, vedvarende lagring for dette innholdet. |

### Bound Objects

En oppføring kan være et GameObject, en komponent eller et annet Unity-objekt, for eksempel et materiale eller en tekstur. Oppføringer uten navn hoppes over med en advarsel. En oppføring blir `nil` i fire tilfeller. Referansen kan være tom eller peke utenfor skriptets eget innhold, for eksempel på noe utenfor avataren eller rekvisitten din. Den kan også peke på en prefab når skriptet kjører utenfor en verden (bare verdensskript kan binde prefaber), eller på et objekt av en type som mangler Lua-bindinger. Skriptloggen forteller deg hvilket tilfelle som gjelder.

## Spill-API-er

| Global verdi | Beskrivelse | Eksempel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spillere i instansen. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Den lokale spillerens avatar og avataren skriptet kjører på. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Gjeldende instans. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Rekvisitter i instansen. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Gjeldende verden. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmoer som tegnes mens spillet kjører. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbiblioteket [#standard-library]

Kjernemodulene skript får fra MoonSharp, omfatter grunnleggende funksjoner, globale konstanter, tabelliteratorer, metatabeller, `string`, `table`, `math`, `coroutine`, `bit32` og tidsfunksjonene i `os`. Innlastingsfunksjonene (`load`, `loadstring`, `dofile`), funksjonene for feilhåndtering (`pcall`, `xpcall`, `error`), `io`, resten av `os`, `debug` og `json` lastes ikke inn. Standardfunksjonen `require` er erstattet med CVRs modullaster, som er beskrevet ovenfor.
