---
title: "KI-gestützte Skripterstellung"
description: "Systemprompt, Referenzseiten und eine Checkliste, mit denen Claude, Gemini, ChatGPT oder lokale Modelle Lua-Skripte für die tatsächlich verfügbare API von ChilloutVR erstellen können."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Sprachmodelle erzeugen standardmäßig gewöhnlichen Lua-Code. Wenn ihnen die CVR-API unbekannt ist, erfinden sie API-Elemente oder greifen auf Funktionen wie `io.open`, `socket.http` oder `os.execute` zurück. Drei Maßnahmen helfen dabei, solche Fehler zu vermeiden. Der folgende Block legt die Einschränkungen im Systemprompt fest, die Referenzseiten informieren das Modell über die verfügbare API und vor der Veröffentlichung wird jeder Aufruf anhand der [Bindungsübersicht](/lua/api/bindings/) geprüft.

## Systemprompt [#system-prompt]

Der folgende Block wird an der für den Systemprompt vorgesehenen Stelle des jeweiligen Werkzeugs hinterlegt, beispielsweise in einem Claude-Projekt, einem Gemini-Gem, den individuellen Anweisungen von ChatGPT oder der Zeile `SYSTEM` eines Ollama-Modelfiles. Dieser kurze Kontext reicht aus, um die meisten erfundenen Funktionen zu verhindern.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Referenzseiten für das Sprachmodell [#pages-to-give-the-model]

Die folgenden Seiten lassen sich vom Modell abrufen oder direkt in die Unterhaltung einfügen.

| Seite | Inhalt und Nutzen |
| --- | --- |
| `/lua/api/bindings/` und die verlinkten Modulseiten | Alle für Lua zugänglichen Typen mit ihren gebräuchlichen API-Elementen, geordnet nach den mit `require()` ladbaren Modulen. |
| `/lua/api/context-and-permissions/` | Legt dar, welche Änderungen ein Skript vornehmen darf und wer es ausführt. Ohne diese Informationen erzeugt das Modell Aufrufe, die zur Laufzeit fehlschlagen und das Skript beenden. |
| `/lua/api/globals/` | Die tatsächlich verfügbaren globalen Namen. |
| `/lua/api/events/` | Die Namen der Ereignisfunktionen und ihre Argumente. |
| `/lua/api/storage/` | Dauerhafte Speicherung von Daten über die vorgesehene API, damit das Modell nicht auf `io.open` zurückgreift. |
| `/lua/security/` | Hilfreich, wenn das Modell ein fest im Skript hinterlegtes Passwort „verschlüsseln“ will. |
| `/lua/examples/` und `/lua/recipes/` | Ausgearbeitete Lösungsbeispiele. |

Wenn das Werkzeug auf Webseiten zugreifen kann, etwa Claude per Webabruf, Gemini mit Grounding oder ChatGPT per Websuche, sollte das Modell ausdrücklich zum Öffnen dieser Adressen aufgefordert werden. So stützt es sich auf die Referenzseiten statt auf sein Trainingswissen.

## Hinweise für einzelne Werkzeuge [#tool-notes]

| Werkzeug | Hinweise |
| --- | --- |
| Claude | Der Block gehört in die Anweisungen eines Projekts. Das Modell sollte die Referenzadressen vor dem Schreiben öffnen und Kommentare auf Stellen beschränken, an denen der Grund für eine Entscheidung aus dem Code allein nicht hervorgeht. |
| Gemini | Für den Block eignet sich ein Gem. Da Gemini schneller auf gewöhnliches Lua zurückgreift, sollten die Einschränkungen in längeren Unterhaltungen erneut genannt werden. |
| ChatGPT | Der Block lässt sich in den individuellen Anweisungen oder einem Projekt hinterlegen. Bei Reasoning-Modellen hat es sich bewährt, zunächst die vorgesehenen API-Bindungen auflisten zu lassen. |
| Lokale Modelle | Im Modelfile empfiehlt sich ein kurzer Block mit konkreten Aussagen. Kleinere Modelle neigen dazu, APIs zu erfinden. Daher hilft eine zweiteilige Anfrage, bei der zunächst ein Lösungsplan und anschließend der Code angefordert wird. |

## Anfragevorlage [#request-template]

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

Wenn das Modell zunächst die vorgesehenen Module und Ereignisse auflistet und auf eine Bestätigung wartet, lassen sich die meisten erfundenen APIs noch vor der eigentlichen Skripterstellung erkennen.

## Häufige Fehler bei der Skripterstellung [#common-mistakes]

| Fehler | Verhalten und Vorgehen |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Keines dieser Module lässt sich laden, da Lua über keine Netzwerk-API verfügt. |
| `io.open`, `os.execute` | Beide Funktionen sind nicht verfügbar. Daten lassen sich mit `Storage` dauerhaft speichern, Zeitangaben mit `UnityEngine.Time` oder `os.time()` ermitteln. |
| `pcall` / `xpcall` | Nicht verfügbar. Die Funktionen `error` und `assert` existieren, ihre Fehler lassen sich jedoch nicht abfangen und beenden daher das Skript. Stattdessen sollten Werte vor dem Aufruf geprüft werden, beispielsweise mit `IsValid`. |
| `debug.*`, `load`, `loadstring` | Nicht verfügbar. |
| Kleingeschriebene oder erfundene globale Namen (`players`, `boundObjects`, `PublicBin`) | Die Seite [Globale Variablen](/lua/api/globals/) führt die tatsächlichen Namen auf. |
| Lange Schleifen oder Coroutinen zur Zeitsteuerung | Für jeden Ereignisaufruf gilt ein Zeitlimit von einer Sekunde. Wird es überschritten, endet das Skript. Die verstrichene Zeit lässt sich stattdessen in `Update()` mit `UnityEngine.Time.deltaTime` aufsummieren. |
| Nachträgliches Ändern von Unity- oder Spielobjekten (Monkeypatching) | Diese Objekte liegen als Userdata vor, während `setmetatable` nur bei Tabellen funktioniert. |

## Checkliste vor der Veröffentlichung [#checklist-before-you-ship]

1. Für jeden Aufruf von `require(...)` prüfen, ob eines der acht ladbaren Module verwendet wird.
2. Alle im Skript verwendeten Typen mit den Bindungsseiten abgleichen und jedes dort nicht auffindbare API-Element im Spiel erproben. Die Seiten führen nur die gebräuchlichen API-Elemente auf. Der Zugriff auf ein nicht vorhandenes Element erzeugt einen Fehler, der in der Lua-Konsole angezeigt wird.
3. Prüfen, ob auf oberster Skriptebene ausschließlich Deklarationen und Ereignisfunktionen ausgeführt werden und jede Ereignisfunktion dort als globale Funktion definiert ist.
4. Das Skript auf fest hinterlegte vertrauliche Daten prüfen (siehe [Sicherheit](/lua/security/)).
5. Aufrufe, die dem Besitzer vorbehalten sind, mit `IsWornByMe` oder `IsSpawnedByMe` absichern.
6. Schreibzugriffe auf die dafür vorgesehenen Speicherschlüssel beschränken, da die Daten im privaten Speicher über Sitzungen hinweg erhalten bleiben.

## Unterstützung bei Schwierigkeiten mit dem Modell [#when-the-model-is-stuck]

Anhand der Bindungsseiten lassen sich dem Modell genaue Typ- und Elementnamen vorgeben, beispielsweise `UnityEngine.Camera` mit `fieldOfView` oder `Player.TeleportPlayerTo` mit der zugehörigen Argumentliste. Ein tatsächlich vorhandener Name gibt dem Modell einen deutlich verlässlicheren Bezugspunkt als eine Beschreibung.

Noch vor der Skripterstellung sollte das Modell erläutern, wie sich die Funktionsfähigkeit des Skripts im Spiel überprüfen lässt. Führt auch das nicht zum Ziel, kann ein anderes Modell ausprobiert werden, da die Modelle unterschiedliche Schwächen aufweisen.

## Verwandte Themen [#see-also]

[Erste Schritte](/lua/getting-started/), [API-Referenz](/lua/api/), [Kontext und Berechtigungen](/lua/api/context-and-permissions/) und [Sicherheitshinweise](/lua/security/).
