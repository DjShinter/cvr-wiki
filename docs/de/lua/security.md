---
title: "Sicherheitshinweise für Skripte"
description: "Bedrohungsmodell und Regeln für Lua-Skripte in ChilloutVR. Prüfe, wem du vertraust, begrenze den Zugriff und halte Geheimnisse aus dem Skript heraus."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Jeder Client erhält dein Skript als Klartext und führt es auf einem Gerät aus, das der Spieler kontrolliert. Ein Skript kann darum weder Geheimnisse schützen noch seinem eigenen Zustand trauen. Die Laufzeitumgebung hält Skripte in der Sandbox. Welche Daten dein Skript preisgibt, hängt von deinem Entwurf ab.

## Bedrohungsmodell

CVR führt Lua mit [MoonSharp](https://moonsharp.org) auf dem Client aus. Die Zugriffsprüfung folgt den vier Achsen aus [Kontext und Berechtigungen](/lua/api/context-and-permissions/). Jeder Client, der deine Inhalte lädt, erhält das gesamte Skript. Seine Variablen liegen im Arbeitsspeicher des Spielers. Der Spieler kann sie lesen und ändern oder gleich das ganze Skript austauschen. Im aktuellen Spiel-Build gibt es außerdem kein Lua-Netzwerkmodul. Damit fehlt auch ein Kanal, über den Skripte auf verschiedenen Clients miteinander kommunizieren könnten.

Daraus ergeben sich drei Regeln.

1. Vertraue dem Client nie. Geh davon aus, dass sich alles fälschen lässt, was er meldet, etwa Eingaben, Animator-Parameter oder der Inhalt des Speichers. [Regel 0](#rule-0-never-trust-the-client) zeigt dir ein Beispiel.
2. Halte den Geltungsbereich so klein wie möglich. Andere Skripte können deine globalen Variablen lesen und deine globalen Funktionen über `CallGlobalFunction` aufrufen. Verwende deshalb `local`. Mehr dazu steht in [Regel 1](#rule-1-scope).
3. Stimme die Prüfung darauf ab, was die Aktion bewirkt. Ein rein kosmetischer Effekt braucht keine Prüfung. Vergibst du etwas von Wert, brauchst du eine verlässliche Datenquelle außerhalb des Skripts. Lua auf dem Client bietet dir keine solche Quelle.

## Identität und Besitz

Nutze für Positivlisten und Prüfungen, die bestimmte Aktionen dem Besitzer vorbehalten, `Player.UserID` anstelle von `Player.Username`. Ein Benutzername kann sich ändern und lässt sich leichter verwechseln.

Prüfe auf Avataren und Props die globalen Variablen `IsWornByMe` und `IsSpawnedByMe`, wenn nur der Besitzer einen Teil des Skripts ausführen soll. Aufrufe, die dem Besitzer vorbehalten sind, etwa `SetFlight`, `Respawn`, `SwitchAvatar` und Schreibzugriffe auf den Speicher, lösen bei anderen Spielern bereits eine Ausnahme aus. Jeder Client führt diese Prüfungen lokal durch. Ein veränderter Client kann sie überspringen.

## Daten dauerhaft speichern

`Storage.Public` ist eine normale JSON-Datei, die der Benutzer bearbeiten kann. `Storage.Private` ist verschlüsselt und liegt ebenfalls auf dem Rechner des Benutzers. Schreibzugriff hat nur der lokale Spieler, dem der Inhalt gehört (siehe [Speicher](/lua/api/storage/)). Ein Spieler kann seine Dateien löschen, kopieren oder wiederherstellen. Verlass dich deshalb bei keinem der beiden Speicherbereiche darauf, dass die Daten als Nachweis taugen.

## Was nie ins Skript gehört

Fest eingetragene Schlüssel, Tokens und Passwörter gehören nie ins Skript. Wer das Inhaltspaket entpackt, kann sie lesen. Auch wenn du sie verschleierst, bleiben sie auffindbar. [Regel 0](#rule-0-never-trust-the-client) zeigt, warum.

Lass auch alles weg, was dir unangenehm wäre, wenn es öffentlich würde, etwa Debug-Flags, versteckte Testmodi oder Kommentare über andere Leute.

## Was funktioniert

Wenn du prüfen willst, ob der Spieler den richtigen Code eingegeben hat, verwende Hashes. Vergleiche den Hash der Eingabe mit einem gespeicherten Hash. So taucht der Code selbst im Skript nirgends auf.

Halte Eingaben klein und beschränke ihre Formate. Je weniger Datenformate eine Funktion annimmt, desto leichter kannst du sie prüfen.

Begrenze außerdem, wie oft aufwendige Arbeit ausgeführt werden darf. Andere Skripte können jede globale Funktion aufrufen.

## Regel 0. Vertraue dem Client nie

:::caution
Wer genug Aufwand betreibt, kann seinen Client verändern. Geh immer davon aus, dass andere Spieler die Skripte auf ihrem Client lesen und verändern können.
:::

Ein Tastenfeld zum Öffnen einer Tür ist ein typisches Beispiel.

### Den Code direkt hinterlegen

Die einfachste Variante hinterlegt den Code als Konstante im Skript.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

Wer den Inhalt entpackt, kann `KEYCODE` lesen.

### Den Code verschleiern

Die Konstante zu verschleiern, indem du etwa `1234` aus einer langen Kette von Rechenoperationen zusammensetzt, bringt nur scheinbar mehr Sicherheit. Wer das Skript ändern kann, braucht nach dem verschleierten Ausdruck nur eine Zeile einzufügen.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Bei Verschlüsselung hast du dasselbe Problem, denn auch der Schlüssel muss im Skript stehen.

### Besser Hashes vergleichen

Speichere einen kryptografischen Hash des Codes und bilde vor dem Vergleich den Hash der Eingabe. Da `require` nur CVR-Module lädt, musst du eine Hash-Bibliothek in reinem Lua direkt in dein Skript kopieren, etwa eines der Hash-Module aus [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Damit ist der Code beim Lesen des Skripts nicht sichtbar. Ein veränderter Client kann die Prüfung trotzdem überspringen und die Tür lokal öffnen. Mach deshalb nichts von Wert allein von einer Prüfung auf dem Client abhängig.

## Regel 1. Geltungsbereich

Andere Skripte können deine globalen Funktionen aufrufen und deine globalen Variablen lesen. Einzelheiten stehen unter [Lua Behaviour](/lua/api/lua-behaviour/). Deklariere alles mit `local`, was innerhalb deines Skripts bleiben soll.

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

Gib jeder Funktion und jeder Variablen nur den Geltungsbereich, den sie tatsächlich braucht.
