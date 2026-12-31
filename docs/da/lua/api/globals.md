---
title: "Globale værdier og funktioner"
description: "Alle de globale værdier og funktioner, et Lua-script i ChilloutVR starter med: require, hjælpefunktioner, kontekstflag, scriptets egne objekter, Bound Objects, spillets API'er og standardbiblioteket."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Alle scripts starter med det samme sæt globale værdier og funktioner: `require`, hjælpefunktionerne `cast`, `typeof` og `IsValid`, flag, der fortæller, hvor scriptet kører, scriptets egne `gameObject`, `transform`, `BoundObjects` og `Script`, lokal vedvarende lagring i `Storage` og seks af spillets API-objekter. Undgå at genbruge navnene til dine egne variabler. Alt andet hentes med `require(...)`.

## Moduler [#modules]

`require(moduleName)` indlæser et modul og returnerer det. Ved gentagne kald returnerer funktionen det samme modul.

| Modulnavn | Indhold | Reference |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindingskatalog](./bindings#system) |
| `UnityEngine` | Unitys grundtyper, matematiske structs, fysik, rendering, lyd og partikler | [UnityEngine-bindinger](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` og tilhørende typer | [UnityEngine-bindinger](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponenter | [UnityEngine-bindinger](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Bindingskatalog](./bindings#cvr) |
| `CVR.CCK` | CCK-komponenter og deres enumtyper | [Bindinger til CCK og RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindingskatalog](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Bindinger til CCK og RCC](./bindings-cck#rcc-realistic-car-controller) |

Alle andre navne giver `nil`, herunder `CVR.Network` og alle Lua-standardbiblioteker, der ikke er indlæst. Hvis en post i `BoundObjects` kræver et modul, f.eks. en tilknyttet `AudioSource`, indlæser spillet automatisk modulet. Adgang til modulets statiske medlemmer, enumtyper og konstruktører kræver dog stadig `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hjælpefunktioner [#helper-functions]

| Funktion | Beskrivelse |
| --- | --- |
| `IsValid(object) : bool` | Returnerer `false` for `nil`, destruerede Unity-objekter og API-objekter, der ikke længere er gyldige (f.eks. en [spiller](./player-api#player), der har forladt instansen). Brug funktionen, før du tilgår noget, du tidligere har gemt. |
| `typeof(object) : string` | Værdiens fulde typenavn, f.eks. `"UnityEngine.Transform"`. Returnerer `nil` for destruerede Unity-objekter og ugyldige API-objekter. |
| `cast(object, typeName) : value` | Det samme objekt som en anden type, f.eks. `cast(component, "UnityEngine.Collider")`. Angiv det fulde typenavn i `typeName`. |
| `print(...)` | Skriver `print: <text>` i scriptloggen (se nedenfor). Funktionen fjerner linjeskift og andre kontroltegn, så hvert kald til `print` fylder én linje. |
| `error(message)`, `assert(value, message)` | Udløser en Lua-fejl. Scripts kan ikke opfange fejl, så hvis det sker i en hændelsesfunktion, stopper scriptet. Se [Hændelser](./events#when-something-goes-wrong). |

Output fra `print`, spillets advarsler og scriptets fejl vises to steder. I spillets `Player.log` begynder hver linje med `[Lua]`, efterfulgt af stien til det objekt, scriptet sidder på, og objektets navn. Lua-konsollen i spillets hovedmenu viser alle kørende scripts med deres scriptassets navn. [Spillets logfiler](/logs/) forklarer, hvor du finder `Player.log`.

## Kontekstflag [#context-flags]

| Global værdi | Beskrivelse |
| --- | --- |
| `RunningOnClient` | `true`, når scriptet kører på en klient. Altid `true` i den nuværende version. |
| `RunningOnServer` | `true`, når scriptet kører på en server. Altid `false` i den nuværende version. |
| `RunningInAvatar` | Scriptet sidder på en avatar. |
| `RunningInProp` | Scriptet sidder på en prop. |
| `RunningInWorld` | Scriptet befinder sig i en verden. |
| `IsWornByMe` | På avatarer er værdien `true` for spilleren, der bruger avataren, og `false` for alle andre. Uden for avatarer er den `nil`. |
| `IsSpawnedByMe` | På props er værdien `true` for spilleren, der spawnede proppen, og `false` for alle andre. Uden for props er den `nil`. |

Når komponentens indstilling for lokal kørsel er slået til (standardindstillingen), kører et avatar- eller propscript kun hos spilleren, der bruger avataren eller spawnede proppen. Derfor er `IsWornByMe` og `IsSpawnedByMe` altid `true` i de respektive tilfælde. Flagene får først betydning, når du slår indstillingen fra. Indstillingen er beskrevet under [Kontekst og tilladelser](./context-and-permissions#which-players-run-your-script).

## Scriptets egne objekter [#the-scripts-own-objects]

| Global værdi | Beskrivelse |
| --- | --- |
| `gameObject` | Det GameObject, som `CVR Lua ClientBehaviour` sidder på. Det er en del af dit eget indhold, så scriptet må ændre det. |
| `transform` | Transformen på samme GameObject. |
| `name` | GameObjectets navn. |
| `Hash` | SHA-512-hashværdien af scriptteksten, kodet i Base64. |
| `BoundObjects` | Skrivebeskyttet tabel over posterne i Bound Objects på komponenten. Tabellen bruger de navne, du har givet posterne, som nøgler. Se nedenfor. |
| [`Script`](./lua-behaviour) | Den kørende `CVRLuaClientBehaviour`. F.eks. `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal vedvarende lagring for dette indhold. |

### Bound Objects [#bound-objects]

Med Bound Objects får scriptet adgang til andre objekter i dit indhold. Tryk på Add Bound Object på komponenten, skriv et navn i venstre kolonne, og træk objektet ind i højre kolonne. Med knappen C ved siden af et GameObject kan du vælge en af dets komponenter i stedet for selve GameObject. I scriptet tilgår du posten som `BoundObjects.<name>`.

En post kan henvise til et GameObject, en komponent eller et andet Unity-objekt som et materiale, en tekstur eller et lydklip. En tilknyttet komponent er tilgængelig som komponentens egen type. Tilknyt derfor selve `MeshRenderer`, når du vil bruge rendererens medlemmer. Hvis to poster har samme navn, gælder den sidste.

Nogle poster giver `nil`. Scriptloggen fortæller, hvilket tilfælde der er tale om.

| Tilfælde | Meddelelse i loggen |
| --- | --- |
| Navnet er tomt eller består kun af mellemrum. | Spillet ignorerer posten og skriver en advarsel. |
| Referencen er tom. | `Found a null reference assigned to BoundObjects.<name>` |
| GameObject eller komponenten befinder sig uden for din avatar eller prop. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Posten henviser til en prefab, og scriptet befinder sig ikke i en verden. | Kun verdensscripts kan tilknytte prefabs. Spillets log angiver den prefab, der er sprunget over. |
| Lua understøtter ikke objektets type. | `There are currently no bindings for <type>.` |

Kontrollér en post, før du bruger den, f.eks. med `if not BoundObjects.Door then return end`, så en manglende binding ikke stopper scriptet med en fejl.

## Spillets API'er [#game-apis]

| Global værdi | Beskrivelse | Eksempel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spillere i instansen. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Den lokale avatar og scriptets egen avatar. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Den aktuelle instans. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props i instansen. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Den aktuelle verden. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmoer under kørsel. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbibliotek [#standard-library]

Scripts kører i MoonSharp, en Lua 5.2-fortolker, med adgang til følgende dele af standardbiblioteket.

| Tilgængelige dele | Funktioner |
| --- | --- |
| Grundfunktioner | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metatabeller | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Biblioteker | `string`, `table`, `math`, `coroutine`, `bit32` |
| Tid | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Konstanter | `_G`, `_VERSION` |

Følgende er ikke tilgængelige: `pcall` og `xpcall`, indlæsningsfunktionerne (`load`, `loadstring`, `loadfile`, `dofile`), `io`, resten af `os`, `debug` og `json`. Modulindlæseren beskrevet ovenfor erstatter standardfunktionen `require`. Uden `pcall` kan scriptet ikke opfange fejl. Kontrollér derfor værdierne med `IsValid` eller ved at teste for `nil`, før du bruger dem.
