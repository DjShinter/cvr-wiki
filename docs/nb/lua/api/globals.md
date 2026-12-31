---
title: "Globale verdier"
description: "Alle globale verdier et Lua-skript i ChilloutVR har ved oppstart: require, hjelpefunksjoner, kontekstflagg, skriptets egne objekter, Bound Objects, spill-API-er og standardbiblioteket."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Alle skript starter med det samme settet av globale verdier: `require`, hjelpefunksjonene `cast`, `typeof` og `IsValid`, flagg som angir hvor skriptet kjører, skriptets egne objekter `gameObject`, `transform`, `BoundObjects` og `Script`, lokal og varig lagring i `Storage` og seks spill-API-objekter. Unngå å bruke disse navnene på egne variabler. Resten laster du inn med `require(...)`.

## Moduler [#modules]

`require(moduleName)` laster inn en modul og returnerer den. Gjentatte kall med samme navn returnerer den samme modulen.

| Modulnavn | Innhold | Referanse |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindingsoversikt](./bindings#system) |
| `UnityEngine` | Grunnleggende Unity-typer, matematiske strukturer, fysikk, gjengivelse, lyd og partikler | [Bindinger for UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` og beslektede typer | [Bindinger for UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponenter | [Bindinger for UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Bindingsoversikt](./bindings#cvr) |
| `CVR.CCK` | CCK-komponenter og tilhørende enum-typer | [Bindinger for CCK og RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindingsoversikt](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Bindinger for CCK og RCC](./bindings-cck#rcc-realistic-car-controller) |

Alle andre navn gir `nil`, også `CVR.Network` og standardbiblioteker i Lua som ikke er lastet inn. Spillet laster inn modulen automatisk hvis en oppføring i `BoundObjects` trenger den, for eksempel en bundet `AudioSource`. Du må likevel bruke `require` for å få tilgang til modulens statiske medlemmer, enum-typer og konstruktører.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hjelpefunksjoner [#helper-functions]

| Funksjon | Beskrivelse |
| --- | --- |
| `IsValid(object) : bool` | `false` for `nil`, destruerte Unity-objekter og API-objekter som ikke lenger er gyldige (for eksempel et [Player-objekt](./player-api#player) for en spiller som har forlatt instansen). Bruk funksjonen før du bruker et objekt du har lagret tidligere. |
| `typeof(object) : string` | Verdiens fullstendige typenavn, for eksempel `"UnityEngine.Transform"`. `nil` for destruerte Unity-objekter og ugyldige API-objekter. |
| `cast(object, typeName) : value` | Samme objekt som en annen type, for eksempel `cast(component, "UnityEngine.Collider")`. `typeName` er det fullstendige typenavnet. |
| `print(...)` | Skriver `print: <text>` i skriptloggen (se nedenfor). Funksjonen fjerner linjeskift og andre kontrolltegn, slik at hvert `print`-kall gir én linje. |
| `error(message)`, `assert(value, message)` | Utløser en Lua-feil. Skript kan ikke fange opp feil, så et slikt kall inne i en hendelsesfunksjon stopper skriptet. Se [Hendelser](./events#when-something-goes-wrong). |

Utdata fra `print`, advarsler fra spillet og feil i skriptet vises både i spillets `Player.log` og i Lua-konsollen i spillets hovedmeny. I spilloggen begynner hver linje med `[Lua]`, stien til objektet som har skriptet, og objektets navn. Lua-konsollen viser alle skript som kjører, med navnet på hver skriptressurs. Under [Spillogger](/logs/) finner du plasseringen til `Player.log`.

## Kontekstflagg [#context-flags]

| Global verdi | Beskrivelse |
| --- | --- |
| `RunningOnClient` | `true` når skriptet kjører på en klient. Alltid `true` i gjeldende spillbuild. |
| `RunningOnServer` | `true` når skriptet kjører på en server. Alltid `false` i gjeldende spillbuild. |
| `RunningInAvatar` | Skriptet ligger på en avatar. |
| `RunningInProp` | Skriptet ligger på en prop. |
| `RunningInWorld` | Skriptet ligger i en verden. |
| `IsWornByMe` | På avatarer er verdien `true` hos spilleren som bruker avataren og `false` hos alle andre. `nil` utenfor avatarer. |
| `IsSpawnedByMe` | På propper er verdien `true` hos spilleren som satte ut proppen og `false` hos alle andre. `nil` utenfor propper. |

Når komponentens valg for kjøring er på (standardinnstillingen), kjører et avatar- eller propskript bare hos spilleren som bruker avataren eller satte ut proppen. Da er `IsWornByMe` og `IsSpawnedByMe` alltid `true` i de respektive skriptene. Flaggene får betydning når du slår av valget. Se [Kontekst og tillatelser](./context-and-permissions#which-players-run-your-script) for en beskrivelse av innstillingen.

## Skriptets egne objekter [#the-scripts-own-objects]

| Global verdi | Beskrivelse |
| --- | --- |
| `gameObject` | GameObject-et som har `CVR Lua ClientBehaviour`-komponenten. Det tilhører ditt eget innhold, så du kan endre det. |
| `transform` | Transform-komponenten på samme GameObject. |
| `name` | Navnet på GameObject-et. |
| `Hash` | SHA-512-hashverdien for skriptteksten, kodet i Base64. |
| `BoundObjects` | Skrivebeskyttet tabell med oppføringene du har lagt til under Bound Objects på komponenten, med navnene du ga dem som nøkler. Se nedenfor. |
| [`Script`](./lua-behaviour) | Instansen av `CVRLuaClientBehaviour` som kjører skriptet. Eksempel: `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal og varig lagring for dette innholdet. |

### Bound Objects [#bound-objects]

Med Bound Objects får skriptet tilgang til andre objekter i innholdet ditt. Trykk på Add Bound Object på komponenten, skriv et navn i venstre kolonne og dra objektet inn i høyre kolonne. Med C-knappen ved siden av et GameObject kan du velge en av komponentene på objektet i stedet for selve GameObject-et. I skriptet bruker du oppføringen som `BoundObjects.<name>`.

En oppføring kan vise til et GameObject, en komponent eller et annet Unity-objekt, som et materiale, en tekstur eller et lydklipp. En bundet komponent får den aktuelle komponenttypen i Lua. Bind derfor selve `MeshRenderer` når du vil bruke medlemmer på gjengivelseskomponenten. Hvis to oppføringer har samme navn, gjelder den siste.

Enkelte oppføringer gir `nil`. Skriptloggen viser hvilken av årsakene som gjelder.

| Tilfelle | Melding i loggen |
| --- | --- |
| Navnet er tomt eller inneholder bare mellomrom. | Spillet hopper over oppføringen og logger en advarsel. |
| Referansen er tom. | `Found a null reference assigned to BoundObjects.<name>` |
| GameObject-et eller komponenten befinner seg utenfor avataren eller proppen din. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Objektet er en prefab, og skriptet ligger utenfor en verden. | Bare verdensskript kan binde prefaber. Spilloggen angir hvilken prefab som ble hoppet over. |
| Lua har ikke støtte for objekttypen. | `There are currently no bindings for <type>.` |

Sjekk en oppføring før du bruker den, for eksempel med `if not BoundObjects.Door then return end`, slik at en manglende binding ikke stopper skriptet med en feil.

## Spill-API-er [#game-apis]

| Global verdi | Beskrivelse | Eksempel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spillere i instansen. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Den lokale avataren og avataren skriptet tilhører. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Gjeldende instans. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Propper i instansen. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Gjeldende verden. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmoer under kjøring. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbiblioteket [#standard-library]

Skriptene kjører i MoonSharp, en Lua 5.2-tolk med deler av standardbiblioteket tilgjengelig.

| Tilgjengelig | Funksjoner |
| --- | --- |
| Grunnleggende funksjoner | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metatabeller | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Biblioteker | `string`, `table`, `math`, `coroutine`, `bit32` |
| Tid | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Konstanter | `_G`, `_VERSION` |

Følgende er utilgjengelig: `pcall` og `xpcall`, innlastingsfunksjonene (`load`, `loadstring`, `loadfile`, `dofile`), `io`, resten av `os`, `debug` og `json`. Modullasteren beskrevet ovenfor erstatter standardfunksjonen `require`. Uten `pcall` kan du ikke fange opp feil. Sjekk derfor verdiene med `IsValid` eller en sjekk mot `nil` før du bruker dem.
