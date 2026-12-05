---
title: "Globale Variablen"
description: "Alle globalen Variablen, die ChilloutVR für Lua-Skripte registriert, darunter require, Hilfsfunktionen, Kontextflags, skripteigene Objekte und Spiel-APIs."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Jedes Skript startet mit denselben schreibgeschützten globalen Variablen. `LuaScriptFactory.ForLuaBehaviour` richtet sie ein. Dazu gehören `require`, `cast`, `typeof` und `IsValid`, die Kontextflags `Running*`, `IsWornByMe` und `IsSpawnedByMe` sowie die skripteigenen Objekte `gameObject`, `transform`, `BoundObjects` und `Script`. Dazu kommen `Storage` und sechs API-Objekte. Weitere Module lädst du mit `require(...)`.

## Module

`require(moduleName)` gibt ein Modulobjekt zurück und registriert die durch Wrapper bereitgestellten Typen des Moduls im Interpreter. Ein weiterer Aufruf mit demselben Namen gibt dasselbe Objekt zurück.

| Modulname | Inhalt | Referenz |
| --- | --- | --- |
| `System` | `System.ValueType` | [Bindungsübersicht](./bindings#system) |
| `UnityEngine` | Grundlegende Unity-Typen, mathematische Structs, Physik, Rendering, Audio und Partikel | [UnityEngine-Bindungen](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` und verwandte Typen | [UnityEngine-Bindungen](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI-Komponenten | [UnityEngine-Bindungen](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Bindungsübersicht](./bindings#cvr) |
| `CVR.CCK` | CCK-Komponenten und ihre Enums | [CCK- und RCC-Bindungen](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Bindungsübersicht](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK- und RCC-Bindungen](./bindings-cck#rcc-realistic-car-controller) |

Bei jedem anderen Namen gibt die Funktion `nil` zurück. Das gilt auch für `CVR.Network`. Wenn ein Eintrag in `BoundObjects` ein Modul benötigt, etwa eine gebundene `AudioSource`, lädt das Spiel dieses Modul automatisch. Für den Zugriff auf statische Member und Konstruktoren des Moduls brauchst du weiterhin `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Hilfsfunktionen

| Funktion | Beschreibung |
| --- | --- |
| `IsValid(object) : bool` | Gibt `false` zurück für `nil`, zerstörte Unity-Objekte und ungültig gewordene API-Objekte, etwa bei einem [Spieler](./player-api#player), der die Instanz verlassen hat. Verwendet bei Unity-Objekten die Nullprüfung von Unity. |
| `typeof(object) : string` | Vollständiger .NET-Typname des Werts im Wrapper, etwa `"UnityEngine.Transform"`. Gibt bei zerstörten Unity-Objekten und ungültigen API-Objekten `nil` zurück. |
| `cast(wrapper, typeName) : value` | Erstellt für denselben Wert einen Wrapper mit einem anderen Typ, etwa mit `cast(component, "UnityEngine.Collider")`. `typeName` ist der vollständige Typname. |
| `print(...)` | Schreibt `print: <text>` ins Spiellog und in die Skriptkonsole. |

## Kontextflags

| Globale Variable | Beschreibung |
| --- | --- |
| `RunningOnClient` | `true`, wenn das Skript auf einem Client läuft. Derzeit immer `true`. |
| `RunningOnServer` | `true`, wenn das Skript auf einem Server läuft. Derzeit immer `false`. |
| `RunningInAvatar` | Das Skript läuft auf einem Avatar. |
| `RunningInProp` | Das Skript läuft auf einem Prop. |
| `RunningInWorld` | Das Skript läuft in einer Welt. |
| `IsWornByMe` | Auf Avataren gilt für den Träger `true`, für alle anderen `false`. Außerhalb von Avataren ist der Wert `nil`. |
| `IsSpawnedByMe` | Auf Props gilt für den Spieler, der das Prop gespawnt hat, `true`, für alle anderen `false`. Außerhalb von Props ist der Wert `nil`. |

## Skripteigene Objekte

| Globale Variable | Beschreibung |
| --- | --- |
| `gameObject` | Das GameObject, an dem `CVRLuaClientBehaviour` hängt (Geltungsbereich `SELF`). |
| `transform` | Der Transform dieses GameObjects. |
| `name` | Name des Behaviours. |
| `Hash` | SHA-512-Hash des Skripttexts, Base64-kodiert. |
| `BoundObjects` | Schreibgeschützte Tabelle mit den Objekten, die du im Editor an der Komponente unter Bound Objects eingetragen hast. Die vergebenen Namen sind die Schlüssel der Tabelle. |
| [`Script`](./lua-behaviour) | Das laufende `CVRLuaClientBehaviour`. Ein Beispielaufruf ist `Script.Destroy("done")`. |
| [`Storage`](./storage) | Dauerhafter lokaler Speicher für diesen Inhalt. |

### Bound Objects

Als Eintrag kannst du ein GameObject, eine Komponente oder ein anderes Unity-Objekt wie ein Material oder eine Textur verwenden. Das Spiel überspringt Einträge ohne Namen und gibt eine Warnung aus. In vier Fällen erhält das Skript für einen Eintrag `nil`. Das passiert bei einer leeren Referenz, bei einem Verweis auf ein Objekt außerhalb der eigenen Inhalte des Skripts (etwa außerhalb deines Avatars oder Props), bei einem Prefab außerhalb eines Weltskripts (nur Weltskripte können Prefabs binden) oder wenn es für den Typ keine Lua-Bindungen gibt. Im Skriptlog steht der jeweilige Grund.

## Spiel-APIs

| Globale Variable | Beschreibung | Beispiel |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Spieler in der Instanz. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Der lokale Avatar und der Avatar des Skripts. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Die aktuelle Instanz. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props in der Instanz. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Die aktuelle Welt. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Laufzeit-Gizmos. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Standardbibliothek

Skripte erhalten die MoonSharp-Kernmodule für Grundfunktionen, globale Konstanten, Tabelleniteratoren und Metatabellen sowie `string`, `table`, `math`, `coroutine`, `bit32` und die Zeitfunktionen aus `os`. Die Ladefunktionen (`load`, `loadstring`, `dofile`), die Funktionen zur Fehlerbehandlung (`pcall`, `xpcall`, `error`), `io`, die übrigen Funktionen aus `os`, `debug` und `json` stehen nicht zur Verfügung. Für `require` verwendet ChilloutVR den oben beschriebenen CVR-Modullader.
