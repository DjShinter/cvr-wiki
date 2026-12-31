---
title: "Eigene Ereignisse zwischen Lua-Skripten"
description: "Mit CallGlobalFunction eine globale Funktion in einem anderen Lua-Skript aufrufen und ihren Rückgabewert verwenden."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Ein Skript kann eine Funktion in einem anderen Skript aufrufen, indem dessen `CVR Lua ClientBehaviour` unter Bound Objects gebunden und darauf `CallGlobalFunction("Name", ...)` aufgerufen wird. Auf diese Weise lässt sich ein größerer Aufbau in kleinere Skripte aufteilen, etwa für mehrere Schaltflächen, die ihre Ereignisse an einen gemeinsamen Controller melden. Im empfangenden Skript genügt eine globale Funktion mit dem entsprechenden Namen, die wie `RECEIVE_Touch` im folgenden Beispiel auf oberster Ebene des Skripts definiert wird. Das Spiel erfasst die globalen Funktionen einmalig unmittelbar nach der ersten Ausführung des Skripts. Eine später angelegte Funktion (etwa innerhalb von `Start`) lässt sich daher über diesen Weg nicht aufrufen und das sendende Skript erhält `nil`.

In diesem Beispiel meldet ein Triggerbereich jeden Collider, der ihn betritt, an ein Zählerskript, das die bisherige Anzahl zurückgibt. Beide Skripte müssen zum selben Inhalt gehören (Avatar, Prop oder Welt). Besonders leicht lässt sich das Beispiel in einer Welt erproben.

## Einrichtung [#setup]

1. Ein GameObject namens `Counter` erstellen, ein `CVR Lua ClientBehaviour` hinzufügen und ihm das folgende empfangende Skript zuweisen.
2. Ein GameObject namens `Zone` mit einem `BoxCollider` erstellen, bei dem Is Trigger aktiviert ist. Ein `CVR Lua ClientBehaviour` hinzufügen und ihm das folgende sendende Skript zuweisen.
3. In der Komponente von `Zone` ein gebundenes Objekt namens `OtherScript` hinzufügen, `Counter` in den Eintrag ziehen und über die Schaltfläche C dessen Komponente `CVRLuaClientBehaviour` auswählen.

## Empfangendes Skript [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Sendendes Skript [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## Funktionsweise [#how-it-works]

`CallGlobalFunction` führt die Funktion des empfangenden Skripts unmittelbar aus und gibt deren Ergebnis zurück. Damit enthält `total` den Zählerstand des empfangenden Skripts. Auf diesem Weg lassen sich ausschließlich globale Funktionen aufrufen. Da `touches` mit `local` deklariert ist, kann das sendende Skript den Wert weder lesen noch ändern. So bleibt der Zustand eines Skripts vor Zugriffen anderer Skripte geschützt.

Kann die Funktion nicht ausgeführt werden, scheitert der Aufruf ohne Fehlermeldung: Das Ergebnis ist `nil`, wenn das empfangende Skript keine entsprechende Funktion enthält oder bereits beendet wurde. Löst die Funktion des empfangenden Skripts einen Fehler aus, stoppt dieses Skript, während das sendende Skript `nil` erhält und weiterläuft. Die Ausführungszeit der aufgerufenen Funktion wird auch auf das Zeitlimit des sendenden Skripts von einer Sekunde angerechnet. Überschreitet das empfangende Skript diese Sekunde, stoppt es zuerst. Das sendende Skript stoppt, sobald es die nächste Zeile ausführt. Namen von Ereignisfunktionen wie `Update` oder `OnTriggerEnter` lassen sich auf diesem Weg nicht aufrufen. Wenn das empfangende Skript eine solche Funktion definiert, beendet der Aufruf das empfangende Skript und erzeugt beispielsweise den Logeintrag `Update is a Game Event function, and can't be manually called!`. Fehlt die Funktion, lautet der Rückgabewert `nil`.

Beide Skripte laufen auf demselben Client, ohne Daten an andere Spieler zu senden. Welche weiteren API-Elemente über eine Referenz auf ein Behaviour verfügbar sind, ist unter [Lua Behaviour](../api/lua-behaviour) beschrieben.

## Überprüfung im Spiel [#test-it]

Beim Betreten des Triggerbereichs zeigt die Lua-Konsole im Main Menu die Meldung des Zählers unter dem Namen des empfangenden Skripts und den Gesamtwert unter dem Namen des sendenden Skripts an. Beide Werte erhöhen sich mit jedem Collider, der den Bereich betritt.
