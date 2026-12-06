---
title: "Globale værdier og funktioner"
description: "De globale værdier og funktioner, som ChilloutVR registrerer for Lua-scripts, herunder require, hjælpefunktioner, kontekstflag, scriptets egne objekter og spillets API'er."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Når et Lua-script starter, registrerer `LuaScriptFactory.ForLuaBehaviour` et fast sæt skrivebeskyttede globale værdier og funktioner. Det gælder funktionerne `require`, `cast`, `typeof` og `IsValid`, kontekstflagene `Running*` samt `IsWornByMe` og `IsSpawnedByMe`. Scriptet har også sine egne `gameObject`, `transform`, `BoundObjects` og `Script` samt adgang til `Storage` og seks API-objekter. Øvrige moduler indlæses med `require(...)`.

## Moduler [#modules]

`require(moduleName)` registrerer modulets typer i fortolkeren via deres wrappere og returnerer et modulobjekt, som funktionen genbruger ved senere kald med samme modulnavn.

| Modulnavn | Indhold | Reference |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindingskatalog](./bindings#system) |
| `UnityEngine` | Unitys grundtyper, matematiske structs og typer til fysik, rendering, lyd og partikler | [UnityEngine-bindinger](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` og tilhørende typer | [UnityEngine-bindinger](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponenter | [UnityEngine-bindinger](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindingskatalog](./bindings#cvr) |
| `CVR.CCK` | CCK-komponenter og deres enumtyper | [Bindinger til CCK og RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindingskatalog](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Bindinger til CCK og RCC](./bindings-cck#rcc-realistic-car-controller) |

Funktionen returnerer `nil` for alle andre modulnavne, herunder `CVR.Network`. Spillet indlæser automatisk et modul, hvis en post i `BoundObjects` kræver det, f.eks. når posten henviser til en `AudioSource`. Adgang til modulets statiske medlemmer og konstruktører kræver stadig et kald til `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hjælpefunktioner [#helper-functions]

| Funktion | Beskrivelse |
| --- | --- |
| `IsValid(object) : bool` | Returnerer `false` for `nil`, destruerede Unity-objekter og ugyldige API-objekter, f.eks. for en [spiller](./player-api#player), der har forladt instansen. For Unity-objekter bruger funktionen Unitys egen nullkontrol. |
| `typeof(object) : string` | Returnerer det fulde .NET-typenavn for værdien i wrapperen, f.eks. `"UnityEngine.Transform"`, eller `nil`, hvis Unity-objektet er destrueret, eller API-objektet er ugyldigt. |
| `cast(wrapper, typeName) : value` | Giver værdien en ny wrapper med en anden type, f.eks. `cast(component, "UnityEngine.Collider")`, hvor `typeName` angiver det fulde typenavn. |
| `print(...)` | Skriver `print: <text>` både i spillets log og i scriptkonsollen. |

## Kontekstflag [#context-flags]

| Flag | Betydning |
| --- | --- |
| `RunningOnClient` | Er `true`, når scriptet kører på en klient, og har altid værdien `true` i den nuværende version. |
| `RunningOnServer` | Er `true`, når scriptet kører på en server, men har altid værdien `false` i den nuværende version. |
| `RunningInAvatar` | Angiver, om scriptet kører på en avatar. |
| `RunningInProp` | Angiver, om scriptet kører på en prop. |
| `RunningInWorld` | Angiver, om scriptet kører i en verden. |
| `IsWornByMe` | For avatarscripts er værdien `true` hos spilleren, der bruger avataren, og `false` hos alle andre. For øvrige scripts er den `nil`. |
| `IsSpawnedByMe` | For propscripts er værdien `true` hos spilleren, der spawnede proppen, og `false` hos alle andre. For øvrige scripts er den `nil`. |

## Scriptets egne objekter [#the-scripts-own-objects]

| Global værdi | Beskrivelse |
| --- | --- |
| `gameObject` | Det GameObject, som `CVRLuaClientBehaviour` er knyttet til (adgangsområdet `SELF`). |
| `transform` | Transform på samme GameObject. |
| `name` | Navnet på scriptkomponenten. |
| `Hash` | SHA-512-hashværdien for scriptets tekst i Base64-format. |
| `BoundObjects` | Skrivebeskyttet tabel over posterne i komponentens felt Bound Objects. Tabellen bruger de navne, du angav i editoren, som nøgler. Se afsnittet nedenfor. |
| [`Script`](./lua-behaviour) | Den instans af `CVRLuaClientBehaviour`, der kører. Et eksempel på et kald er `Script.Destroy("done")`. |
| [`Storage`](./storage) | Vedvarende lagring lokalt for det indhold, scriptet tilhører. |

### Bound Objects [#bound-objects]

En post kan henvise til et GameObject, en komponent eller et andet Unity-objekt som et materiale eller en tekstur. Hvis posten mangler et navn, springer spillet den over og skriver en advarsel. Posten får værdien `nil`, hvis referencen er tom, hvis den peger uden for scriptets eget indhold (f.eks. uden for den avatar eller prop, som scriptet sidder på), hvis et script uden for en verden henviser til en prefab, eller hvis objektets type mangler Lua-bindinger. Kun verdensscripts kan binde prefabs. Scriptloggen angiver, hvilket af de fire tilfælde der gælder.

## Spillets API'er [#game-apis]

| Global værdi | Beskrivelse | Eksempel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spillere i instansen. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Den lokale avatar og den avatar, som scriptet sidder på. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Den aktuelle instans. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props i instansen. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Den aktuelle verden. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmoer under kørsel. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbibliotek [#standard-library]

Via MoonSharps grundmoduler har scripts adgang til basisfunktioner, globale konstanter, tabeliteratorer, metatabeller, `string`, `table`, `math`, `coroutine`, `bit32` og tidsfunktionerne i `os`. Spillet udelader indlæsningsfunktionerne (`load`, `loadstring`, `dofile`), fejlhåndteringsfunktionerne (`pcall`, `xpcall`, `error`), `io`, resten af `os`, `debug` og `json`. CVR's modulindlæser, som er beskrevet ovenfor, erstatter standardfunktionen `require`.
