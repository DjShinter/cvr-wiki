---
title: "Globala variabler och funktioner"
description: "Alla globala variabler och funktioner som finns när ett Lua-skript i ChilloutVR startar: require, hjälpfunktioner, kontextflaggor, skriptets egna objekt, Bound Objects, spel-API:erna och standardbiblioteket."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Varje skript har från början samma uppsättning globala variabler och funktioner: `require`, hjälpfunktionerna `cast`, `typeof` och `IsValid`, flaggor som anger var skriptet körs, skriptets egna `gameObject`, `transform`, `BoundObjects` och `Script`, lokal lagring mellan körningar via `Storage` samt sex spel-API-objekt. Undvik att ge egna variabler samma namn. Allt annat blir tillgängligt via `require(...)`.

## Moduler [#modules]

`require(moduleName)` läser in en modul och returnerar den. Ytterligare anrop returnerar samma modul.

| Modulnamn | Innehåll | Referens |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindningskatalogen](./bindings#system) |
| `UnityEngine` | Unitys grundtyper, matematiska strukturer, fysik, rendering, ljud och partiklar | [UnityEngine-bindningar](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` och relaterade typer | [UnityEngine-bindningar](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-komponenter | [UnityEngine-bindningar](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Bindningskatalogen](./bindings#cvr) |
| `CVR.CCK` | CCK-komponenter och tillhörande uppräkningstyper | [CCK- och RCC-bindningar](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindningskatalogen](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- och RCC-bindningar](./bindings-cck#rcc-realistic-car-controller) |

Alla andra namn ger `nil`, inklusive `CVR.Network` och de Lua-standardbibliotek som inte är inlästa. Om en post i `BoundObjects` behöver en modul, till exempel när en `AudioSource` är bunden, läser spelet in modulen automatiskt. Skriptet behöver fortfarande anropa `require` för att komma åt modulens statiska medlemmar, uppräkningstyper och konstruktorer.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hjälpfunktioner [#helper-functions]

| Funktion | Beskrivning |
| --- | --- |
| `IsValid(object) : bool` | Returnerar `false` för `nil`, förstörda Unity-objekt och API-objekt som har blivit ogiltiga (till exempel ett [Player-objekt](./player-api#player) för en spelare som har lämnat instansen). Använd funktionen innan skriptet kommer åt ett tidigare sparat objekt. |
| `typeof(object) : string` | Värdets fullständiga typnamn, till exempel `"UnityEngine.Transform"`. Returnerar `nil` för förstörda Unity-objekt och ogiltiga API-objekt. |
| `cast(object, typeName) : value` | Returnerar samma objekt som en annan typ, till exempel `cast(component, "UnityEngine.Collider")`. `typeName` är det fullständiga typnamnet. |
| `print(...)` | Skriver `print: <text>` till skriptloggen (se nedan). Radbrytningar och andra styrtecken tas bort, så varje anrop till `print` ger en enda rad. |
| `error(message)`, `assert(value, message)` | Utlöser ett Lua-fel. Skript kan inte fånga fel, så om det sker inuti en händelse stoppas skriptet. Se [Händelser](./events#when-something-goes-wrong). |

Utdata från `print`, varningar från spelet och skriptets felmeddelanden skrivs på två ställen. I spelets `Player.log` börjar varje rad med `[Lua]`, följt av sökvägen till objektet där skriptet finns och objektets namn. I Lua-konsolen i spelets huvudmeny listas alla skript som körs efter skriptresursens namn. På sidan [Spelloggar](/logs/) framgår var `Player.log` finns.

## Kontextflaggor [#context-flags]

| Global variabel | Beskrivning |
| --- | --- |
| `RunningOnClient` | `true` när skriptet körs på en klient. I dag alltid `true`. |
| `RunningOnServer` | `true` när skriptet körs på en server. I dag alltid `false`. |
| `RunningInAvatar` | Skriptet finns på en avatar. |
| `RunningInProp` | Skriptet finns på en prop. |
| `RunningInWorld` | Skriptet finns i en värld. |
| `IsWornByMe` | För avatarer är värdet `true` för spelaren som bär avataren och `false` för övriga spelare. Utanför avatarer är värdet `nil`. |
| `IsSpawnedByMe` | För props är värdet `true` för spelaren som spawnade propen och `false` för övriga spelare. Utanför props är värdet `nil`. |

När komponentens kryssruta för skriptkörning är markerad (standardinställningen) körs ett avatarskript eller propskript bara av spelaren som bär avataren respektive spelaren som spawnade propen. Då är `IsWornByMe` respektive `IsSpawnedByMe` alltid `true`. Värdena får betydelse när kryssrutan avmarkeras. På sidan [Kontext och behörigheter](./context-and-permissions#which-players-run-your-script) beskrivs inställningen.

## Skriptets egna objekt [#the-scripts-own-objects]

| Global variabel | Beskrivning |
| --- | --- |
| `gameObject` | Det GameObject där `CVR Lua ClientBehaviour` finns. Objektet tillhör skriptets eget innehåll och går därför att ändra. |
| `transform` | Objektets Transform-komponent. |
| `name` | Namnet på objektet. |
| `Hash` | SHA-512-hashvärde för skripttexten, kodat i Base64. |
| `BoundObjects` | Skrivskyddad tabell över objekten som angetts under Bound Objects på komponenten, med de angivna namnen som nycklar. Se nedan. |
| [`Script`](./lua-behaviour) | Den `CVRLuaClientBehaviour` som kör skriptet. Till exempel `Script.Destroy("done")`. |
| [`Storage`](./storage) | Lokal lagring mellan körningar för innehållet. |

### Bound Objects [#bound-objects]

Med Bound Objects får skriptet åtkomst till andra objekt inom sitt eget innehåll. Klicka på Add Bound Object på komponenten, skriv ett namn i vänster kolumn och dra objektet till höger kolumn. Med knappen C bredvid ett GameObject går det att välja en av objektets komponenter i stället för hela objektet. I skriptet används `BoundObjects.<name>` för att komma åt posten.

En post kan vara ett GameObject, en komponent eller något annat Unity-objekt, till exempel ett material, en textur eller ett ljudklipp. En bunden komponent har sin egen komponenttyp i skriptet. Bind därför själva `MeshRenderer` för att komma åt renderarens medlemmar. Om två poster har samma namn används den sista.

Vissa poster får värdet `nil`. Skriptloggen anger vilket av följande fall som gäller.

| Fall | Loggmeddelande |
| --- | --- |
| Namnet är tomt eller består bara av blanksteg. | Posten ignoreras och en varning loggas. |
| Referensen är tom. | `Found a null reference assigned to BoundObjects.<name>` |
| Ett GameObject eller en komponent finns utanför den avatar eller prop som skriptet tillhör. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Posten avser en prefab och skriptet finns inte i en värld. | Bara världsskript kan binda prefabs. I spelloggen anges att prefaben har hoppats över. |
| Lua saknar stöd för objektets typ. | `There are currently no bindings for <type>.` |

Kontrollera posten innan den används, till exempel med `if not BoundObjects.Door then return end`, så att en saknad bindning inte stoppar skriptet med ett fel.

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

Skripten körs i MoonSharp, en tolk för Lua 5.2 med delar av standardbiblioteket.

| Tillgängliga delar | Funktioner |
| --- | --- |
| Grundfunktioner | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metatabeller | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Bibliotek | `string`, `table`, `math`, `coroutine`, `bit32` |
| Tid | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Konstanter | `_G`, `_VERSION` |

Funktionerna `pcall` och `xpcall`, laddningsfunktionerna (`load`, `loadstring`, `loadfile`, `dofile`), `io`, resten av `os`, `debug` och `json` är inte tillgängliga. Standardfunktionen `require` har ersatts av modulladdaren som beskrivs ovan. Utan `pcall` kan skriptet inte fånga fel. Kontrollera därför värdena med `IsValid` eller genom att testa om de är `nil` innan de används.
