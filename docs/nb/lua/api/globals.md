---
title: "Globale verdier"
description: "Oversikt over alle globale verdier ChilloutVR registrerer for Lua-skript, fra require og hjelpefunksjoner til kontekstflagg, skriptets egne objekter og spill-API-er."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` gir alle skript det samme settet med skrivebeskyttede globale verdier ved oppstart. Skriptet har tilgang til `require`, `cast`, `typeof` og `IsValid`, kontekstflaggene `Running*`, `IsWornByMe` og `IsSpawnedByMe` og sine egne objekter `gameObject`, `transform`, `BoundObjects` og `Script`. I tillegg får skriptet `Storage` og seks API-objekter. Det du trenger utover dette, laster du inn med `require(...)`.

## Moduler [#modules]

Når du kaller `require(moduleName)`, registrerer funksjonen modulens innpakkede typer i Lua-tolken og returnerer modulobjektet. Senere kall med samme navn returnerer det samme objektet.

| Modulnavn | Innhold | Referanse |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindingsoversikt](./bindings#system) |
| `UnityEngine` | Grunnleggende Unity-typer og matematiske strukturer, samt typer for fysikk, gjengivelse, lyd og partikler | [Bindinger for UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` og beslektede typer | [Bindinger for UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponenter | [Bindinger for UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindingsoversikt](./bindings#cvr) |
| `CVR.CCK` | CCK-komponenter og tilhørende enum-typer | [Bindinger for CCK og RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindingsoversikt](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Bindinger for CCK og RCC](./bindings-cck#rcc-realistic-car-controller) |

Funksjonen returnerer `nil` for alle andre modulnavn, også `CVR.Network`. Spillet laster inn modulen automatisk hvis et objekt i `BoundObjects` trenger den, for eksempel en tilknyttet `AudioSource`. For å bruke modulens statiske medlemmer og konstruktører må du likevel kalle `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hjelpefunksjoner [#helper-functions]

| Funksjon | Beskrivelse |
| --- | --- |
| `IsValid(object) : bool` | Returnerer `false` for `nil`, for Unity-objekter som er ødelagt, og for ugyldige API-objekter, som et [Player-objekt](./player-api#player) for en spiller som har forlatt instansen. For Unity-objekter bruker funksjonen Unitys egen nullsjekk. |
| `typeof(object) : string` | Returnerer hele .NET-typenavnet til den innpakkede verdien, for eksempel `"UnityEngine.Transform"`. For Unity-objekter som er ødelagt, eller ugyldige API-objekter returnerer funksjonen `nil`. |
| `cast(wrapper, typeName) : value` | Pakker inn verdien som en annen type, for eksempel med `cast(component, "UnityEngine.Collider")`. Oppgi hele typenavnet i `typeName`. |
| `print(...)` | Skriver meldingen på formen `print: <text>` både i spilloggen og i skriptkonsollen. |

## Kontekstflagg [#context-flags]

| Global verdi | Beskrivelse |
| --- | --- |
| `RunningOnClient` | `true` for skript som kjører på en klient. I gjeldende spillbuild er verdien alltid `true`. |
| `RunningOnServer` | `true` for skript som kjører på en server. I gjeldende spillbuild er verdien alltid `false`. |
| `RunningInAvatar` | Angir om skriptet er knyttet til en avatar. |
| `RunningInProp` | Angir om skriptet er knyttet til en prop. |
| `RunningInWorld` | Angir om skriptet ligger i en verden. |
| `IsWornByMe` | For avatarskript er verdien `true` hos spilleren som bruker avataren, og `false` hos alle andre. For andre skript er verdien `nil`. |
| `IsSpawnedByMe` | For propskript er verdien `true` hos spilleren som satte ut proppen, og `false` hos alle andre. For andre skript er verdien `nil`. |

## Skriptets egne objekter [#the-scripts-own-objects]

| Global verdi | Beskrivelse |
| --- | --- |
| `gameObject` | GameObject-et som har `CVRLuaClientBehaviour`-komponenten (tilgangsområde `SELF`). |
| `transform` | Transform-komponenten på det samme GameObject-et. |
| `name` | Skriptkomponentens navn. |
| `Hash` | Skripttekstens SHA-512-hashverdi i Base64-format. |
| `BoundObjects` | Skrivebeskyttet tabell med objektene du legger til under Bound Objects på komponenten i Inspector, med navnene du gir dem som nøkler. Se avsnittet nedenfor. |
| [`Script`](./lua-behaviour) | Den kjørende `CVRLuaClientBehaviour`-instansen, som du for eksempel kan bruke i kallet `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal og varig lagring for skriptets eget innhold. |

### Bound Objects [#bound-objects]

Hver oppføring kan vise til et GameObject, en komponent eller et annet Unity-objekt, som et materiale eller en tekstur. Spillet hopper over oppføringer uten navn og skriver en advarsel. Skriptet får `nil` i fire tilfeller. Referansen er tom, den peker utenfor skriptets eget innhold (for eksempel utenfor avataren eller proppen), den viser til en prefab som skriptet ikke kan bruke fordi bare verdensskript kan binde prefaber, eller typen mangler Lua-bindinger. Skriptloggen viser hvilken av de fire årsakene som gjelder.

## Spill-API-er [#game-apis]

| Global verdi | Beskrivelse | Eksempel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Tilgang til spillerne i instansen. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Tilgang til den lokale avataren og avataren skriptet er knyttet til. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Tilgang til gjeldende instans. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Tilgang til proppene i instansen. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Tilgang til gjeldende verden. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Tegning av gizmoer under kjøring. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbiblioteket [#standard-library]

MoonSharp gjør grunnleggende funksjoner, globale konstanter, tabelliteratorer, metatabeller, `string`, `table`, `math`, `coroutine`, `bit32` og tidsfunksjonene i `os` tilgjengelige for skript. Kjøremiljøet utelater innlastingsfunksjonene (`load`, `loadstring`, `dofile`), funksjonene for feilhåndtering (`pcall`, `xpcall`, `error`), `io`, resten av `os`, `debug` og `json`. I ChilloutVR er standardfunksjonen `require` erstattet av modullasteren som er beskrevet ovenfor.
