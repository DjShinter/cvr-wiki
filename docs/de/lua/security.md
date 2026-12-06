---
title: "Sicherheitshinweise für Lua-Skripte"
description: "Bedrohungsmodell für Lua-Skripte in ChilloutVR mit drei Grundregeln. Clientdaten gelten als manipulierbar, Geltungsbereiche bleiben klein und Geheimnisse gehören nicht ins Skript."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Jeder Client erhält das Skript im Klartext und führt es auf einem Gerät aus, das der Spieler kontrolliert. Deshalb kann das Skript weder Geheimnisse schützen noch sich auf seinen eigenen Zustand verlassen. Die Laufzeitumgebung beschränkt das Skript auf die Sandbox, kann aber nicht verhindern, dass es aufgrund seines Entwurfs Daten preisgibt.

## Bedrohungsmodell [#threat-model]

CVR führt Lua mit [MoonSharp](https://moonsharp.org) auf dem Client aus. Bei der Zugriffsprüfung gilt das unter [Kontext und Berechtigungen](/lua/api/context-and-permissions/) beschriebene Berechtigungsmodell mit vier Achsen. Jeder Client, der den Inhalt lädt, erhält das vollständige Skript. Da alle Variablen auf dem Rechner des Spielers im Arbeitsspeicher liegen, kann der Spieler sie lesen und ändern oder das gesamte Skript ersetzen. Der aktuelle Spiel-Build enthält außerdem kein Lua-Netzwerkmodul, über das Skripte auf verschiedenen Clients miteinander kommunizieren könnten.

Für den Entwurf eines Skripts gelten deshalb drei Regeln.

1. Dem Client grundsätzlich misstrauen und alle Angaben des Clients als manipulierbar behandeln, etwa Eingaben, Animator-Parameter und Speicherinhalte. [Regel 0](#rule-0-never-trust-the-client) veranschaulicht das an einem Beispiel.
2. Den Geltungsbereich so klein wie möglich halten. Da andere Skripte globale Variablen lesen und globale Funktionen über `CallGlobalFunction` aufrufen können, werden interne Variablen und Funktionen mit `local` deklariert. Einzelheiten stehen in [Regel 1](#rule-1-scope).
3. Die Prüfung an die Folgen der Aktion anpassen. Rein kosmetische Effekte erfordern keine Prüfung. Sobald etwas von Wert vergeben wird, ist eine verlässliche Datenquelle außerhalb des Skripts nötig, die clientseitiges Lua nicht bietet.

## Identität und Besitz [#identity-and-ownership]

Positivlisten und Prüfungen, die eine Aktion dem Besitzer vorbehalten, stützen sich auf `Player.UserID`. `Player.Username` eignet sich dafür weniger gut, weil Benutzernamen sich ändern können und leichter zu verwechseln sind.

Für Skriptteile, die nur vom Besitzer ausgeführt werden sollen, werden auf Avataren und Props die globalen Variablen `IsWornByMe` und `IsSpawnedByMe` geprüft. Versucht ein anderer Spieler, `SetFlight`, `Respawn` oder `SwitchAvatar` aufzurufen oder in den Speicher zu schreiben, löst die API bereits eine Ausnahme aus. Da jeder Client die Prüfungen lokal durchführt, kann ein modifizierter Client sie überspringen.

## Dauerhafte Speicherung [#persistence]

`Storage.Public` ist eine unverschlüsselte JSON-Datei, die sich vom Spieler bearbeiten lässt. `Storage.Private` ist zwar verschlüsselt, liegt aber ebenfalls auf dem Rechner des Spielers. Schreibzugriffe sind nur zulässig, wenn der lokale Spieler den Inhalt besitzt (siehe [Speicher](/lua/api/storage/)). Keiner der beiden Speicherbereiche eignet sich als Nachweis, weil der Spieler seine Dateien löschen, kopieren oder wiederherstellen kann.

## Ungeeignete Skriptinhalte [#what-never-goes-in-a-script]

Schlüssel, Tokens und Passwörter dürfen niemals fest im Skript hinterlegt werden, da sie sich aus dem entpackten Inhaltspaket auslesen lassen. Weshalb auch eine Verschleierung sie nicht schützt, zeigt [Regel 0](#rule-0-never-trust-the-client).

Auch Inhalte, deren Veröffentlichung unangenehm wäre, sollten aus dem Skript entfernt werden, etwa Debug-Flags, versteckte Testmodi oder Kommentare über andere Personen.

## Eingabeprüfung und Aufrufbegrenzung [#what-does-work]

Ob der Spieler den richtigen Code eingegeben hat, lässt sich prüfen, indem der Hashwert der Eingabe mit einem gespeicherten Hashwert verglichen wird. Dadurch braucht das Skript den Code selbst nicht zu enthalten.

Eingaben sollten klein bleiben und auf festgelegte Formate beschränkt sein. Je weniger Datenformate eine Funktion akzeptiert, desto leichter lassen sich die Eingaben prüfen.

Da andere Skripte jede globale Funktion aufrufen können, sollte begrenzt werden, wie häufig rechenaufwendige Vorgänge ausgeführt werden dürfen.

## Regel 0. Der Client als nicht vertrauenswürdige Umgebung [#rule-0-never-trust-the-client]

:::caution
Ein Angreifer kann den eigenen Client mit genügend Aufwand verändern. Daher ist stets davon auszugehen, dass Spieler clientseitige Skripte lesen und verändern können.
:::

Ein typischer Anwendungsfall ist eine Tür, die sich über ein Tastenfeld öffnen lässt.

### Code als Konstante im Skript [#the-wrong-way]

Bei der direkten Umsetzung steht der Code als Konstante im Skript.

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

Aus dem entpackten Inhalt lässt sich `KEYCODE` auslesen.

### Verschleierung des Codes [#slightly-less-wrong]

Eine Verschleierung, etwa indem `1234` über eine lange Folge von Rechenoperationen erzeugt wird, erhöht die Sicherheit nur scheinbar. Lässt sich das Skript ändern, genügt eine zusätzliche Zeile nach dem verschleierten Ausdruck, um den Code auszulesen.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Verschlüsselung löst das Problem ebenfalls nicht, weil der Schlüssel im Skript stehen müsste.

### Vergleich kryptografischer Hashwerte [#better-compare-hashes]

Für den Vergleich wird ein kryptografischer Hashwert des Codes hinterlegt und der Hashwert der Eingabe berechnet. Weil `require` nur CVR-Module lädt, muss eine in reinem Lua geschriebene Hash-Bibliothek direkt in das Skript kopiert werden, etwa eines der Hash-Module aus [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Der Code ist damit aus dem Skript nicht direkt ablesbar. Da ein modifizierter Client die Prüfung weiterhin überspringen und die Tür lokal öffnen kann, darf nichts von Wert allein von einer clientseitigen Prüfung abhängen.

## Regel 1. Geltungsbereich von Funktionen und Variablen [#rule-1-scope]

Andere Skripte können globale Funktionen aufrufen und globale Variablen lesen, wie unter [Lua Behaviour](/lua/api/lua-behaviour/) beschrieben. Alles, was nur innerhalb des Skripts zugänglich sein soll, wird mit `local` deklariert.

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

Für jede Funktion und jede Variable sollte der kleinstmögliche Geltungsbereich gewählt werden.
