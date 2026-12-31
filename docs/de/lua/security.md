---
title: "Sicherheitshinweise für Lua-Skripte"
description: "Bedrohungsmodell und Entwurfsregeln für Lua-Skripte in ChilloutVR. Clientdaten gelten als manipulierbar, Geltungsbereiche bleiben klein und Geheimnisse gehören nicht ins Skript."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Jeder Client erhält das Skript im Klartext und führt es auf einem Gerät aus, das der Spieler kontrolliert. Deshalb kann ein Skript keine Geheimnisse schützen und sich auch nicht auf seinen eigenen Zustand verlassen. Das Spiel unterbindet den Zugriff auf Dateien und das Netzwerk und blockiert die meisten Änderungen an fremden Inhalten. Ein Skript kann Eigenschaften nur auf Objekten innerhalb des eigenen Inhalts setzen, und für die meisten Methoden, die Änderungen vornehmen, gilt dieselbe Beschränkung. Einige Funktionen sind auch auf fremden Inhalten nutzbar, etwa die Wiedergabe über eine `AudioSource`, die Ausübung von Kraft auf einen `Rigidbody`, Materialänderungen über `renderer.material` sowie der Aufruf oder das Stoppen eines anderen Skripts (siehe [Regel 1](#rule-1-scope)). Diese Beschränkungen können jedoch nicht verhindern, dass ein fehlerhafter Skriptentwurf Daten preisgibt oder sich auf einen manipulierbaren Wert verlässt.

## Bedrohungsmodell [#threat-model]

Das Skript wird als Teil eines Avatars, Props oder einer Welt ausgeliefert und gelangt daher vollständig an jeden Client, der den Inhalt lädt, unabhängig davon, ob der Client das Skript ausführt. Sämtliche Variablen liegen im Arbeitsspeicher unter der Kontrolle des Spielers, der sie lesen oder ändern und sogar das gesamte Skript ersetzen kann. Da der aktuelle Spiel-Build keine Netzwerkkommunikation für Lua unterstützt, lassen sich die Angaben eines Clients auch nicht über einen anderen Client überprüfen.

Daraus ergeben sich drei Regeln. Alle Angaben eines Clients (Eingaben, Animator-Parameter, Speicherinhalte) gelten grundsätzlich als manipulierbar, wie [Regel 0](#rule-0-never-trust-the-client) zeigt. Geltungsbereiche sollten so klein wie möglich gehalten werden. Da andere Skripte globale Variablen lesen und globale Funktionen aufrufen können, ist `local` zu verwenden (siehe [Regel 1](#rule-1-scope)). Die erforderliche Prüfung richtet sich nach den Folgen der Aktion. Ein kosmetischer Effekt benötigt keine Prüfung, bei der Vergabe von etwas Wertvollem ist dagegen eine verlässliche Datenquelle außerhalb des Skripts erforderlich, die clientseitiges Lua nicht bietet.

## Identität und Besitz [#identity-and-ownership]

Für Positivlisten und Prüfungen, ob eine Aktion dem Besitzer vorbehalten ist, eignet sich `Player.UserID` besser als `Player.Username`, da sich Benutzernamen ändern können und leichter zu verwechseln sind.

Soll die Logik bei Avataren und Props nur vom Besitzer ausgeführt werden, bleibt die Ausführungsbeschränkung der Komponente aktiviert. Dadurch läuft das Skript ausschließlich beim Avatarträger beziehungsweise bei dem Spieler, der das Prop gespawnt hat. Ist die Einstellung deaktiviert, werden die globalen Variablen `IsWornByMe` und `IsSpawnedByMe` geprüft. Aufrufe, die dem Besitzer vorbehalten sind, etwa `SetFlight`, `Respawn`, `SwitchAvatar` und Schreibzugriffe auf den Speicher, lösen bei allen anderen Spielern bereits einen Fehler aus (siehe [Kontext und Berechtigungen](/lua/api/context-and-permissions/)). Da die Prüfungen auf jedem Client lokal erfolgen, können modifizierte Clients sie überspringen.

## Dauerhafte Speicherung [#persistence]

`Storage.Public` liegt als unverschlüsselte JSON-Datei vor, die sich vom Spieler bearbeiten lässt. `Storage.Private` ist zwar verschlüsselt, befindet sich aber ebenfalls auf dem Rechner des Spielers. Nur wenn der lokale Spieler den Inhalt besitzt, sind Schreibzugriffe zulässig (siehe [Speicher](/lua/api/storage/)). Keiner der beiden Speicherbereiche eignet sich als Nachweis, da Spieler ihre Dateien löschen, kopieren oder wiederherstellen können.

## Ungeeignete Skriptinhalte [#what-never-goes-in-a-script]

Schlüssel, Tokens und Passwörter dürfen niemals fest im Skript hinterlegt werden, da jeder, der das Inhaltspaket entpackt, sie lesen kann. Auch eine Verschleierung bietet keinen Schutz, wie [Regel 0](#rule-0-never-trust-the-client) zeigt.

Auch Informationen, die im Fall einer Veröffentlichung unangenehm wären, sollten aus dem Skript herausgehalten werden, beispielsweise Debug-Flags, versteckte Testmodi oder Kommentare über andere Personen.

## Eingabeprüfung und Aufrufbegrenzung [#what-does-work]

Ob ein Spieler den richtigen Code eingegeben hat, lässt sich durch den Vergleich des Hashwerts der Eingabe mit einem hinterlegten Hashwert überprüfen. Der Code selbst erscheint dadurch nicht im Skript.

Für Eingaben sollten ein geringer Umfang und feste Formate vorgesehen werden. Je weniger Datenstrukturen eine Funktion akzeptiert, desto leichter lassen sich ihre Eingaben überprüfen.

Auch die Aufrufhäufigkeit sollte begrenzt werden. Da andere Skripte jede globale Funktion aufrufen können, ist es sinnvoll, die Häufigkeit rechenaufwendiger Vorgänge zu beschränken. Zudem gilt für jeden Aufruf in das Skript ein Zeitlimit von einer Sekunde. Bei Überschreitung stoppt das Skript. Eine Funktion, die vom Aufrufer übergebene Eingabedaten in einer Schleife verarbeitet, lässt sich daher missbrauchen, um das Skript zu stoppen.

## Regel 0. Der Client als nicht vertrauenswürdige Umgebung [#rule-0-never-trust-the-client]

:::caution
Angreifer können ihren Client modifizieren, wenn sie genügend Aufwand betreiben. Daher ist grundsätzlich davon auszugehen, dass Spieler clientseitige Skripte lesen und ändern können.
:::

Ein typisches Beispiel ist eine Tür, die sich über ein Tastenfeld öffnen lässt.

### Code als Konstante im Skript [#the-wrong-way]

Bei einer ungesicherten Umsetzung steht der Code als Konstante im Skript.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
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

Jeder, der den Inhalt entpackt, kann `KEYCODE` auslesen.

### Verschleierung des Codes [#slightly-less-wrong]

Eine Verschleierung der Konstanten, etwa durch die Berechnung von `1234` über eine lange Folge von Rechenoperationen, erhöht die Sicherheit nur scheinbar. Ein Spieler, der das Skript ändern kann, muss lediglich eine Zeile nach dem verschleierten Ausdruck ergänzen.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Bei Verschlüsselung besteht dasselbe Problem, da der Schlüssel ebenfalls im Skript stehen muss.

### Vergleich kryptografischer Hashwerte [#better-compare-hashes]

Für den Vergleich wird ein kryptografischer Hashwert des Codes gespeichert und der Hashwert der Eingabe berechnet. Da `require` nur Module des Spiels lädt, muss eine vollständig in Lua geschriebene Hashimplementierung in das Skript kopiert werden. Dazu eignet sich eine Implementierung für Lua 5.2, die die Bibliothek `bit32` verwendet, weil der Interpreter die bitweisen Operatoren von Lua 5.3 nicht unterstützt.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Der Code lässt sich so beim Lesen des Skripts nicht unmittelbar erkennen. Ein modifizierter Client kann die Prüfung dennoch überspringen und die Tür lokal öffnen. Daher darf die Vergabe von etwas Wertvollem niemals allein von einer clientseitigen Prüfung abhängen.

## Regel 1. Geltungsbereich von Funktionen und Variablen [#rule-1-scope]

Jedes Skript, das eine Referenz auf ein `CVR Lua ClientBehaviour` erhält, kann dessen globale Funktionen aufrufen, globale Variablen lesen, über `Globals` auf die gesamte globale Tabelle zugreifen und das zugehörige Skript mit `Crash` oder `Destroy` dauerhaft stoppen (siehe [Lua Behaviour](/lua/api/lua-behaviour/)). Bei diesen Aufrufen wird nicht geprüft, zu welchem Inhalt das aufrufende Skript gehört. Da Komponenten auf jedem erreichbaren Objekt gesucht werden können, sind solche Aufrufe auch von Skripten auf fremden Avataren, Props und Welten möglich. Alles, was nur innerhalb des Skripts zugänglich sein soll, wird mit `local` deklariert.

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

Grundsätzlich sollte jede Funktion und jede Variable den kleinstmöglichen Geltungsbereich erhalten. Bei Argumenten, die eine globale Funktion entgegennimmt, sollten stets Typ und Wertebereich geprüft werden. Da andere Skripte die Ausführung beenden können, sollte auch nach einem solchen Stopp ein sicherer Zustand bestehen bleiben, etwa eine geschlossene Tür.
