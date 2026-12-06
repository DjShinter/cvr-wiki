---
title: "KI-gestützte Skripterstellung"
description: "Systemprompt, Referenzseiten und eine Checkliste für Lua-Skripte, die mit Claude, Gemini, ChatGPT oder lokalen Modellen für die API von ChilloutVR entstehen."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Sprachmodelle gehen zunächst von Standard-Lua aus. Ist ihnen die CVR-API unbekannt, erfinden sie eine eigene oder greifen auf Funktionen wie `io.open`, `socket.http` oder `os.execute` zurück. Der folgende Block legt deshalb im Systemprompt die Einschränkungen fest, während die Referenzseiten dem Modell die verfügbaren Funktionen zeigen. Vor der Veröffentlichung wird jeder Aufruf mit der [Bindungsübersicht](/lua/api/bindings/) abgeglichen.

## Systemprompt [#system-prompt]

Der Block gehört an die Stelle, an der das jeweilige Werkzeug den Systemprompt erwartet, etwa in die Anweisungen eines Claude-Projekts, in ein Gemini-Gem, in die individuellen Anweisungen von ChatGPT oder in die Zeile `SYSTEM` eines Ollama-Modelfiles. Dieser knappe Kontext genügt, um die meisten erfundenen Funktionen bereits im Ansatz zu vermeiden.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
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
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Referenzseiten für das Sprachmodell [#pages-to-give-the-model]

Das Modell kann die folgenden Seiten selbst abrufen. Alternativ lassen sich die Inhalte in die Unterhaltung einfügen.

| Seite | Inhalt und Nutzen |
| --- | --- |
| `/lua/api/bindings/` und die dort verlinkten Modulseiten | Alle Typen, auf die Lua zugreifen kann, nach den mit `require()` ladbaren Modulen geordnet. |
| `/lua/api/context-and-permissions/` | Zugriffsregeln, ohne die das Modell Aufrufe schreiben kann, die zur Laufzeit eine Ausnahme auslösen. |
| `/lua/api/globals/` | Tatsächlich verfügbare Namen globaler Variablen. |
| `/lua/api/events/` | Namen der Ereignisfunktionen mit den jeweiligen Argumenten. |
| `/lua/api/storage/` | Dauerhafte Speicherung über die vorgesehene API, damit das Modell keine Aufrufe von `io.open` vorschlägt. |
| `/lua/security/` | Hintergrund für den Fall, dass das Modell ein fest im Skript hinterlegtes Passwort „verschlüsseln“ will. |
| `/lua/examples/` und `/lua/recipes/` | Ausgearbeitete Beispiele für wiederkehrende Aufgaben. |

Unterstützt das Werkzeug den Zugriff auf Webseiten, etwa Claude per Webabruf, Gemini mit Grounding oder ChatGPT per Websuche, sollte das Modell ausdrücklich die angegebenen Adressen öffnen. So stützt sich die Antwort auf die Referenzseiten statt allein auf das Trainingswissen.

## Hinweise für einzelne Werkzeuge [#tool-notes]

| Werkzeug | Einrichtung und Verwendung |
| --- | --- |
| Claude | Der Block gehört in die Projektanweisungen. Das Modell sollte vor dem Schreiben die Referenzseiten öffnen und Kommentare auf Stellen beschränken, an denen der Grund für eine Entscheidung aus dem Code allein nicht hervorgeht. |
| Gemini | Der Block wird in einem Gem hinterlegt. Da Gemini schneller wieder auf Standard-Lua zurückgreift, empfiehlt es sich, die Einschränkungen in längeren Unterhaltungen zu wiederholen. |
| ChatGPT | Der Block lässt sich in den individuellen Anweisungen oder in einem Projekt hinterlegen. Bei Reasoning-Modellen hilft es, zunächst die vorgesehenen API-Bindungen auflisten zu lassen. |
| Lokale Modelle | Im Modelfile genügen kurze, konkrete Vorgaben. Da kleinere Modelle leicht APIs erfinden, hilft es, erst einen Entwurf für das Vorgehen und danach den Code anzufordern. |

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

Wenn das Modell zunächst die vorgesehenen Module und Ereignisse nennt und anschließend auf die Freigabe wartet, lassen sich die meisten erfundenen APIs erkennen, bevor sie in den Code gelangen.

## Häufige Fehler bei der Skripterstellung [#common-mistakes]

| Fehler | Verhalten und Vorgehen |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Da Lua keine Netzwerk-API hat, lässt sich keines dieser Module laden. |
| `io.open`, `os.execute` | Beide Funktionen fehlen. Daten lassen sich mit `Storage` dauerhaft speichern, Zeitangaben mit `UnityEngine.Time` oder `os.time()` ermitteln. |
| `pcall` / `error` | Da die Bibliothek zur Fehlerbehandlung nicht geladen wird, sollten Werte vor dem Aufruf geprüft werden, etwa mit `IsValid`. |
| `debug.*`, `load`, `loadstring` | Diese Funktionen sind in der Laufzeitumgebung nicht verfügbar. |
| Kleingeschriebene oder erfundene Namen globaler Variablen (`players`, `boundObjects`, `PublicBin`) | Die Referenz der [globalen Variablen](/lua/api/globals/) führt die verfügbaren Namen auf. |
| Lange Coroutinen zur Zeitsteuerung | Da die Skriptausführung ereignisgesteuert ist, eignen sich Timer in `Update()` besser für zeitgesteuerte Abläufe. |
| Nachträgliche Änderungen an gebundenen Typen (Monkeypatching) | Die Wrapper für Unity- und CVR-Objekte liegen in Lua als Userdata vor. Ein Aufruf von `setmetatable` schlägt bei diesen Objekten fehl. |

## Checkliste vor der Veröffentlichung [#checklist-before-you-ship]

1. Für jeden Aufruf von `require(...)` prüfen, ob er eines der acht verfügbaren Module lädt.
2. Alle Methodenaufrufe mit der Bindungsübersicht abgleichen. Dazu dem Modell das Skript erneut zusammen mit der Bindungsübersicht vorlegen und alle Aufrufe markieren lassen, die sich darin nicht belegen lassen.
3. Prüfen, ob auf oberster Skriptebene ausschließlich Deklarationen und Ereignisfunktionen ausgeführt werden.
4. Das Skript auf fest hinterlegte vertrauliche Werte prüfen, etwa Zugangsdaten (siehe [Sicherheit](/lua/security/)).
5. Aufrufe, die dem Besitzer vorbehalten sind, mit `IsWornByMe` oder `IsSpawnedByMe` absichern.
6. Schreibzugriffe auf die vorgesehenen Speicherschlüssel beschränken, da Daten im privaten Speicher über Sitzungen hinweg erhalten bleiben.

## Was hilft, wenn das Sprachmodell beim Skriptentwurf nicht weiterkommt? [#when-the-model-is-stuck]

Die Bindungsübersicht führt Wrapperklassen wie `_LUAINSTANCE_ScriptedCamera` auf. Der genaue Klassenname gibt dem Modell einen verlässlicheren Bezugspunkt als eine Beschreibung der Klasse.

Noch vor der Skripterstellung kann das Modell beschreiben, wie sich die Funktion im Spiel überprüfen lässt. Hilft auch das nicht weiter, kann sich der Wechsel zu einem anderen Modell lohnen, da sich die Schwächen der Modelle unterscheiden.

## Verwandte Themen [#see-also]

[Erste Schritte](/lua/getting-started/), [API-Referenz](/lua/api/), [Kontext und Berechtigungen](/lua/api/context-and-permissions/) und [Sicherheitshinweise](/lua/security/).
