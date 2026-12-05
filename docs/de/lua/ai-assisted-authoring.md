---
title: "Skripte mit KI schreiben"
description: "So bleiben Claude, Gemini, ChatGPT und lokale Modelle bei der Lua-API von ChilloutVR. Nutze den Systemprompt, die Referenzseiten und die Checkliste vor der Veröffentlichung."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Sprachmodelle schreiben von sich aus Standard-Lua. Wenn sie die CVR-API nicht kennen, erfinden sie Aufrufe oder greifen zu Funktionen wie `io.open`, `socket.http` oder `os.execute`. Gib dem Modell den folgenden Block als Systemprompt und verweise es auf die Referenzseiten. Prüfe vor der Veröffentlichung jeden Aufruf anhand der [Bindungsübersicht](/lua/api/bindings/).

## Systemprompt

Füge den Block dort ein, wo dein Tool den Systemprompt erwartet, etwa in den Anweisungen eines Claude-Projekts, in einem Gemini-Gem, in den individuellen Anweisungen von ChatGPT oder in der Zeile `SYSTEM` einer Ollama-Modelfile. Dieser kurze Kontext reicht aus, damit das Modell die meisten erfundenen Funktionen gar nicht erst vorschlägt.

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

## Referenzseiten für das Modell

Lass das Modell diese Seiten abrufen oder füge sie selbst in den Chat ein.

| Seite | Was das Modell dort findet |
| --- | --- |
| `/lua/api/bindings/` und die dort verlinkten Modulseiten | Alle für Lua erreichbaren Typen, nach Modulen für `require()` geordnet. |
| `/lua/api/context-and-permissions/` | Die Zugriffsregeln. Ohne sie schreibt das Modell Aufrufe, die zur Laufzeit eine Ausnahme auslösen. |
| `/lua/api/globals/` | Die Namen der verfügbaren globalen Variablen. |
| `/lua/api/events/` | Namen und Argumente der Ereignisfunktionen. |
| `/lua/api/storage/` | Wie du Daten dauerhaft speicherst, damit das Modell nicht zu `io.open` greift. |
| `/lua/security/` | Gib dem Modell diese Seite, wenn es versucht, ein fest im Skript hinterlegtes Passwort zu „verschlüsseln“. |
| `/lua/examples/` und `/lua/recipes/` | Beispiele für typische Aufgaben. |

Wenn dein Tool Webseiten abrufen kann, etwa Claude mit Webabruf, Gemini mit Grounding oder ChatGPT mit Websuche, lass es diese URLs öffnen. So muss es sich nicht auf sein Trainingswissen verlassen.

## Hinweise zu den Tools

| Tool | Hinweise |
| --- | --- |
| Claude | Füge den Block in die Projektanweisungen ein. Bitte Claude, vor dem Schreiben die Referenzseiten zu öffnen und nur dann Kommentare zu schreiben, wenn der Grund für eine Entscheidung aus dem Code allein nicht hervorgeht. |
| Gemini | Leg den Block in einem Gem ab. Gemini fällt schneller auf Standard-Lua zurück. Wiederhole die Einschränkungen deshalb in längeren Chats. |
| ChatGPT | Nutze individuelle Anweisungen oder ein Projekt. Bei Reasoning-Modellen hilft es, wenn du dir zuerst die Bindungen nennen lässt, die das Modell verwenden will. |
| Lokale Modelle | Formuliere den Block in der Modelfile kurz und direkt. Kleine Modelle erfinden leicht APIs. Lass sie den Code erst planen und in einem zweiten Schritt schreiben. |

## Vorlage für eine Anfrage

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

Lass das Modell zuerst die Module und Ereignisse nennen und auf deine Bestätigung warten. So fallen die meisten erfundenen APIs auf, bevor sie im Code landen.

## Häufige Fehler

| Fehler | Was tatsächlich passiert |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Keines dieser Module lässt sich laden, weil Lua in CVR keine Netzwerk-API hat. |
| `io.open`, `os.execute` | Diese Funktionen fehlen. Nutze `Storage` zum dauerhaften Speichern und `UnityEngine.Time` oder `os.time()` für Zeitangaben. |
| `pcall` / `error` | Die Bibliothek für die Fehlerbehandlung wird nicht geladen. Prüfe Werte vor dem Aufruf, zum Beispiel mit `IsValid`. |
| `debug.*`, `load`, `loadstring` | Diese Funktionen fehlen. |
| Kleingeschriebene oder erfundene globale Variablen (`players`, `boundObjects`, `PublicBin`) | Die gültigen Namen stehen unter [Globale Variablen](/lua/api/globals/). |
| Lange Coroutinen zur Zeitsteuerung | Das Skript reagiert auf Ereignisse. Für Zeitabläufe eignen sich Timer in `Update()` besser. |
| Gebundene Typen per Monkeypatch ändern | Unity- und CVR-Objekte werden als Userdata bereitgestellt. Ein Aufruf von `setmetatable` schlägt bei ihnen fehl. |

## Checkliste vor der Veröffentlichung

1. Jeder Aufruf von `require(...)` lädt eines der acht verfügbaren Module.
2. Jede aufgerufene Methode steht in der Bindungsreferenz. Gib dem Modell das Skript zusammen mit der Bindungsübersicht und lass es alle Aufrufe markieren, die es dort nicht findet.
3. Auf der obersten Ebene stehen nur Deklarationen und Ereignisfunktionen.
4. Im Skript sind keine Zugangsdaten oder anderen Geheimnisse fest hinterlegt (siehe [Sicherheit](/lua/security/)).
5. Aufrufe, die dem Besitzer vorbehalten sind, sind mit `IsWornByMe` oder `IsSpawnedByMe` abgesichert.
6. Das Skript schreibt nur in die vorgesehenen Speicherschlüssel, denn die Daten im privaten Speicher bleiben über Sitzungen hinweg erhalten.

## Wenn das Modell nicht weiterkommt

Gib ihm den Namen der Wrapperklasse. Auf den Bindungsseiten stehen Klassen wie `_LUAINSTANCE_ScriptedCamera`. Mit dem genauen Namen kann das Modell mehr anfangen als mit einer Beschreibung.

Frag das Modell vor dem Schreiben, wie du im Spiel prüfen kannst, ob das Skript funktioniert. Wenn auch das nicht hilft, probier ein anderes Modell aus. Die Modelle haben unterschiedliche Schwächen.

## Siehe auch

[Einstieg](/lua/getting-started/), [API-Referenz](/lua/api/), [Kontext und Berechtigungen](/lua/api/context-and-permissions/) und [Sicherheitshinweise](/lua/security/).
