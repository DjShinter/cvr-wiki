---
title: "Globale Variablen"
description: "Die von ChilloutVR vorab registrierten globalen Variablen und Funktionen für Lua-Skripte, darunter require, Hilfsfunktionen, Kontextflags, skripteigene Objekte und Spiel-APIs."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Beim Start stellt `LuaScriptFactory.ForLuaBehaviour` jedem Skript dieselben schreibgeschützten globalen Variablen und Funktionen bereit. Dazu zählen die Funktionen `require`, `cast`, `typeof` und `IsValid`, die Kontextflags `Running*`, `IsWornByMe` und `IsSpawnedByMe` sowie die skripteigenen Objekte `gameObject`, `transform`, `BoundObjects` und `Script`. Auch `Storage` und sechs API-Objekte sind von Anfang an verfügbar. Alles Weitere lässt sich mit `require(...)` laden.

## Module [#modules]

`require(moduleName)` registriert die über Wrapper zugänglichen Typen eines Moduls im Interpreter und gibt das zugehörige Modulobjekt zurück. Bei einem erneuten Aufruf mit demselben Modulnamen bleibt das zurückgegebene Objekt dasselbe.

| Modulname | Inhalt | Referenz |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindungsübersicht](./bindings#system) |
| `UnityEngine` | Unity-Grundtypen, mathematische Structs, Physik, Rendering, Audio und Partikel | [UnityEngine-Bindungen](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` und verwandte Typen | [UnityEngine-Bindungen](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-Komponenten | [UnityEngine-Bindungen](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindungsübersicht](./bindings#cvr) |
| `CVR.CCK` | CCK-Komponenten und ihre Enums | [CCK- und RCC-Bindungen](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindungsübersicht](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- und RCC-Bindungen](./bindings-cck#rcc-realistic-car-controller) |

Für alle übrigen Modulnamen lautet der Rückgabewert `nil`, auch für `CVR.Network`. Benötigt ein Eintrag in `BoundObjects` ein Modul, etwa für eine gebundene `AudioSource`, lädt das Spiel das Modul automatisch. Der Zugriff auf dessen statische API-Elemente und Konstruktoren erfolgt weiterhin über `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hilfsfunktionen [#helper-functions]

| Funktion | Beschreibung |
| --- | --- |
| `IsValid(object) : bool` | Gibt `false` zurück, wenn das Argument `nil`, ein zerstörtes Unity-Objekt oder ein ungültig gewordenes API-Objekt ist, etwa ein [Spieler](./player-api#player), der die Instanz verlassen hat. Für Unity-Objekte verwendet die Funktion die Nullprüfung von Unity. |
| `typeof(object) : string` | Liefert den vollständigen .NET-Typnamen des Werts, auf den der Wrapper verweist, etwa `"UnityEngine.Transform"`. Für zerstörte Unity-Objekte und ungültige API-Objekte lautet der Rückgabewert `nil`. |
| `cast(wrapper, typeName) : value` | Stellt denselben Wert über einen Wrapper eines anderen Typs bereit, etwa mit `cast(component, "UnityEngine.Collider")`. Als `typeName` wird der vollständige Typname angegeben. |
| `print(...)` | Gibt `print: <text>` im Spiellog und in der Skriptkonsole aus. |

## Kontextflags [#context-flags]

| Globale Variable | Beschreibung |
| --- | --- |
| `RunningOnClient` | Kennzeichnet die Ausführung auf dem Client mit `true`. Derzeit ist der Wert stets `true`. |
| `RunningOnServer` | Bei Ausführung auf dem Server ist der Wert `true`. Derzeit ist er immer `false`. |
| `RunningInAvatar` | Kennzeichnet die Ausführung auf einem Avatar. |
| `RunningInProp` | Kennzeichnet die Ausführung auf einem Prop. |
| `RunningInWorld` | Kennzeichnet die Ausführung in einer Welt. |
| `IsWornByMe` | Bei Avatarskripten erhält der Avatarträger `true`, alle anderen Spieler erhalten `false`. Für Skripte außerhalb von Avataren lautet der Wert `nil`. |
| `IsSpawnedByMe` | Bei Prop-Skripten erhält der Spieler, der das Prop gespawnt hat, `true`, alle anderen Spieler erhalten `false`. Für Skripte außerhalb von Props lautet der Wert `nil`. |

## Eigene Objekte des Skripts [#the-scripts-own-objects]

| Globale Variable | Beschreibung |
| --- | --- |
| `gameObject` | Das GameObject mit der Komponente `CVRLuaClientBehaviour` (Geltungsbereich `SELF`). |
| `transform` | Transform des GameObjects, zu dem das Behaviour gehört. |
| `name` | Name des Behaviours. |
| `Hash` | Base64-kodierter SHA-512-Hash des Skripttexts. |
| `BoundObjects` | Schreibgeschützte Tabelle der Objekte, die im Editor an der Komponente unter Bound Objects eingetragen sind. Die dort vergebenen Namen dienen als Tabellenschlüssel. |
| [`Script`](./lua-behaviour) | Das laufende `CVRLuaClientBehaviour`, etwa für den Aufruf `Script.Destroy("done")`. |
| [`Storage`](./storage) | Dauerhafte lokale Speicherung für diesen Inhalt. |

### Bound Objects [#bound-objects]

Als Eintrag eignet sich ein GameObject, eine Komponente oder ein anderes Unity-Objekt wie ein Material oder eine Textur. Einträge ohne Namen überspringt das Spiel mit einer Warnung. Das Skript erhält für einen Eintrag `nil`, wenn die Referenz leer ist oder auf ein Objekt außerhalb des eigenen Inhalts verweist, etwa außerhalb des Avatars oder Props. Dasselbe gilt, wenn ein Skript außerhalb einer Welt auf ein Prefab verweist oder für den Typ keine Lua-Bindung existiert. Prefabs lassen sich nur in Weltskripten binden. Das Skriptlog nennt den jeweiligen Grund.

## Spiel-APIs [#game-apis]

| Globale Variable | Beschreibung | Beispiel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spieler in der Instanz | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Lokaler Avatar und Avatar, zu dem das Skript gehört | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Aktuelle Instanz | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props in der Instanz | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Aktuelle Welt | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Laufzeit-Gizmos | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbibliothek [#standard-library]

Die Lua-Laufzeitumgebung lädt aus den MoonSharp-Kernmodulen die Grundfunktionen, globalen Konstanten, Tabelleniteratoren und Metatabellen sowie `string`, `table`, `math`, `coroutine`, `bit32` und die Zeitfunktionen aus `os`. Nicht geladen werden die Ladefunktionen (`load`, `loadstring`, `dofile`), die Funktionen zur Fehlerbehandlung (`pcall`, `xpcall`, `error`), `io`, die übrigen Funktionen aus `os`, `debug` und `json`. An die Stelle der Standardfunktion `require` tritt der oben beschriebene Modullader von ChilloutVR.
