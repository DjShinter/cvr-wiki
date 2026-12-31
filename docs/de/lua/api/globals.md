---
title: "Globale Variablen"
description: "Alle von Anfang an verfügbaren globalen Variablen und Funktionen in ChilloutVR-Lua-Skripten: require, Hilfsfunktionen, Kontextflags, skripteigene Objekte, Bound Objects, Spiel-APIs und Standardbibliothek."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Jedes Skript verfügt von Anfang an über dieselben globalen Variablen und Funktionen: `require`, die Hilfsfunktionen `cast`, `typeof` und `IsValid`, Kontextflags zur Ausführungsumgebung, die skripteigenen Objekte `gameObject`, `transform`, `BoundObjects` und `Script`, die dauerhafte lokale Speicherung über `Storage` sowie sechs Spiel-API-Objekte. Ihre Namen sollten für eigene Variablen nicht verwendet werden. Alles Weitere lässt sich mit `require(...)` laden.

## Module [#modules]

`require(moduleName)` lädt ein Modul und gibt es zurück. Bei einem erneuten Aufruf wird dasselbe Modul zurückgegeben.

| Modulname | Inhalt | Referenz |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindungsübersicht](./bindings#system) |
| `UnityEngine` | Unity-Grundtypen, mathematische Structs, Physik, Rendering, Audio, Partikel | [UnityEngine-Bindungen](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` und verwandte Typen | [UnityEngine-Bindungen](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-Komponenten | [UnityEngine-Bindungen](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Bindungsübersicht](./bindings#cvr) |
| `CVR.CCK` | CCK-Komponenten und ihre Enums | [CCK- und RCC-Bindungen](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindungsübersicht](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- und RCC-Bindungen](./bindings-cck#rcc-realistic-car-controller) |

Für alle anderen Namen wird `nil` zurückgegeben. Das gilt auch für `CVR.Network` und sämtliche nicht geladenen Lua-Standardbibliotheken. Benötigt ein Eintrag in `BoundObjects` ein Modul, etwa zur Bereitstellung einer gebundenen `AudioSource`, lädt das Spiel dieses Modul automatisch. Für den Zugriff auf statische API-Elemente, Enums und Konstruktoren des Moduls ist weiterhin `require` erforderlich.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hilfsfunktionen [#helper-functions]

| Funktion | Beschreibung |
| --- | --- |
| `IsValid(object) : bool` | Gibt `false` für `nil`, zerstörte Unity-Objekte und ungültig gewordene API-Objekte zurück (etwa einen [Spieler](./player-api#player), der die Instanz verlassen hat). Bereits gespeicherte Objektreferenzen sollten vor einem erneuten Zugriff mit dieser Funktion geprüft werden. |
| `typeof(object) : string` | Gibt den vollständigen Typnamen des Werts zurück, etwa `"UnityEngine.Transform"`. Für zerstörte Unity-Objekte und ungültige API-Objekte lautet der Rückgabewert `nil`. |
| `cast(object, typeName) : value` | Gibt dasselbe Objekt als anderen Typ zurück, etwa mit `cast(component, "UnityEngine.Collider")`. Als `typeName` wird der vollständige Typname angegeben. |
| `print(...)` | Schreibt `print: <text>` in das Skriptlog (siehe unten). Zeilenumbrüche und andere Steuerzeichen werden entfernt, sodass jeder Aufruf von `print` eine einzelne Zeile ergibt. |
| `error(message)`, `assert(value, message)` | Lösen einen Lua-Fehler aus. Da sich Fehler im Skript nicht abfangen lassen, wird das Skript bei einem solchen Fehler innerhalb einer Ereignisfunktion beendet (siehe [Ereignisse](./events#when-something-goes-wrong)). |

Ausgaben von `print`, Warnungen des Spiels und Skriptfehler erscheinen an zwei Stellen: in der Datei `Player.log` des Spiels, wo jede Zeile mit `[Lua]`, dem Pfad des GameObjects mit dem Skript und dessen Namen beginnt, sowie in der Lua-Konsole im Main Menu des Spiels, die alle laufenden Skripte unter dem Namen ihres jeweiligen Skript-Assets aufführt. Unter [Spiellogs](/logs/) ist der Speicherort von `Player.log` beschrieben.

## Kontextflags [#context-flags]

| Globale Variable | Beschreibung |
| --- | --- |
| `RunningOnClient` | Bei Ausführung auf einem Client lautet der Wert `true`. Derzeit ist er stets `true`. |
| `RunningOnServer` | Bei Ausführung auf einem Server lautet der Wert `true`. Derzeit ist er stets `false`. |
| `RunningInAvatar` | Das Skript befindet sich auf einem Avatar. |
| `RunningInProp` | Das Skript befindet sich auf einem Prop. |
| `RunningInWorld` | Das Skript befindet sich in einer Welt. |
| `IsWornByMe` | Bei Avataren `true` für den Avatarträger und `false` für alle anderen Spieler. Außerhalb von Avataren lautet der Wert `nil`. |
| `IsSpawnedByMe` | Bei Props `true` für den Spieler, der das Prop gespawnt hat, und `false` für alle anderen Spieler. Außerhalb von Props lautet der Wert `nil`. |

Wenn die Option zur eingeschränkten Skriptausführung an der Komponente aktiviert ist (Standardeinstellung), führt nur der Avatarträger bzw. der Spieler, der das Prop gespawnt hat, das Skript aus. `IsWornByMe` und `IsSpawnedByMe` haben im jeweiligen Inhaltstyp daher stets den Wert `true`. Erst bei deaktivierter Option werden diese Flags relevant. Unter [Kontext und Berechtigungen](./context-and-permissions#which-players-run-your-script) ist die Einstellung beschrieben.

## Eigene Objekte des Skripts [#the-scripts-own-objects]

| Globale Variable | Beschreibung |
| --- | --- |
| `gameObject` | Das GameObject mit der Komponente `CVR Lua ClientBehaviour`. Da es zum eigenen Inhalt des Skripts gehört, lässt es sich verändern. |
| `transform` | Der Transform dieses GameObjects. |
| `name` | Name des GameObjects. |
| `Hash` | Base64-kodierter SHA-512-Hash des Skripttexts. |
| `BoundObjects` | Schreibgeschützte Tabelle der an der Komponente unter Bound Objects eingetragenen Objekte. Die vergebenen Namen dienen als Tabellenschlüssel. Siehe unten. |
| [`Script`](./lua-behaviour) | Das laufende `CVRLuaClientBehaviour`, etwa für den Aufruf `Script.Destroy("done")`. |
| [`Storage`](./storage) | Dauerhafte lokale Speicherung für diesen Inhalt. |

### Bound Objects [#bound-objects]

Über Bound Objects greift das Skript auf andere Objekte im eigenen Inhalt zu. An der Komponente wird Add Bound Object ausgewählt, in der linken Spalte ein Name eingetragen und das Objekt in die rechte Spalte gezogen. Über die Schaltfläche C neben einem GameObject lässt sich eine seiner Komponenten anstelle des GameObjects selbst auswählen. Im Skript ist der Eintrag über `BoundObjects.<name>` erreichbar.

Ein Eintrag kann ein GameObject, eine Komponente oder ein anderes Unity-Objekt wie ein Material, eine Textur oder ein Audioclip sein. Eine gebundene Komponente wird mit ihrem jeweiligen Komponententyp bereitgestellt. Für Aufrufe von Renderer-API-Elementen wird daher der `MeshRenderer` selbst gebunden. Haben zwei Einträge denselben Namen, gilt der letzte Eintrag.

Für manche Einträge erhält das Skript den Wert `nil`. Das Skriptlog nennt den jeweiligen Grund.

| Fall | Meldung im Log |
| --- | --- |
| Der Name ist leer oder besteht nur aus Leerzeichen. | Der Eintrag wird mit einer Warnung ignoriert. |
| Die Referenz ist leer. | `Found a null reference assigned to BoundObjects.<name>` |
| Das GameObject oder die Komponente liegt außerhalb des Avatars oder Props, zu dem das Skript gehört. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Der Eintrag ist ein Prefab und das Skript befindet sich außerhalb einer Welt. | Prefabs lassen sich nur in Weltskripten binden. Das Spiellog vermerkt das übersprungene Prefab. |
| Lua unterstützt den Typ des Objekts nicht. | `There are currently no bindings for <type>.` |

Einträge sollten vor dem Zugriff geprüft werden, etwa mit `if not BoundObjects.Door then return end`, damit eine fehlende Bindung das Skript nicht mit einem Fehler beendet.

## Spiel-APIs [#game-apis]

| Globale Variable | Beschreibung | Beispiel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spieler in der Instanz. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Lokaler Avatar und Avatar, zu dem das Skript gehört. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Aktuelle Instanz. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props in der Instanz. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Aktuelle Welt. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Laufzeit-Gizmos. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbibliothek [#standard-library]

Skripte werden in MoonSharp, einem Lua-5.2-Interpreter, ausgeführt. Ein Teil der Standardbibliothek ist verfügbar.

| Verfügbar | Funktionen |
| --- | --- |
| Grundfunktionen | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metatabellen | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Bibliotheken | `string`, `table`, `math`, `coroutine`, `bit32` |
| Zeitfunktionen | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Konstanten | `_G`, `_VERSION` |

Nicht verfügbar sind `pcall` und `xpcall`, die Ladefunktionen (`load`, `loadstring`, `loadfile`, `dofile`), `io`, der übrige Teil von `os`, `debug` und `json`. An die Stelle der Standardfunktion `require` tritt der oben beschriebene Modullader. Ohne `pcall` lassen sich Fehler nicht abfangen. Werte sollten daher vor der Verwendung mit `IsValid` oder durch eine Prüfung auf `nil` überprüft werden.
