---
title: "Das erste Lua-Skript"
description: "Ein erstes Lua-Skript für ChilloutVR gibt von einem Prop aus \"Hello, world!\" aus. Das Beispiel erläutert den Upload, die Ausgabe im Spiel und die Grundbegriffe von Lua."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

Als erstes Beispiel dient ein würfelförmiges Prop, das beim Spawnen „Hello, world!“ ausgibt. Dazu erhält der Würfel ein `CVR Lua ClientBehaviour` mit einem neuen CVR Lua Script, das `print("Hello, world!")` in `Start()` aufruft. Nach dem Upload des Props lässt sich die Meldung im Spiel ablesen. Das Beispiel erläutert die dafür nötigen Lua-Grundbegriffe.

## Einrichtung des Würfels [#set-up-the-cube]

1. Im Unity-Editor über *GameObject* > *3D Object* > *Cube* einen Würfel erstellen.
2. Den Würfel auswählen und über *Add Component* die Komponente *CVR Spawnable* hinzufügen. Dadurch wird der Würfel zu einem Prop.
3. Erneut *Add Component* auswählen, nach `Lua` suchen und *CVR Lua ClientBehaviour* (unter *ChilloutVR*) hinzufügen. Diese Komponente nimmt das Skript auf und führt es aus.

Die Komponente enthält zwei Bereiche. Lua Script umfasst die standardmäßig aktivierte Einstellung "Run only for Prop's Spawner", durch die das Skript nur beim Spieler läuft, der das Prop gespawnt hat, das Feld Script Asset sowie eine Vorschau des Skripttexts. Unter Bound Objects werden weitere Objekte eingetragen, die das Skript benötigt. Das Beispielskript benötigt keine weiteren Objekte.

## Erstellung des Skripts [#create-the-script]

1. Für die Skripte einen Ordner anlegen, etwa `Lua/Hello World`. Ein eigener Ordner ist optional und hält das Projekt übersichtlich.
2. Den Ordner mit der rechten Maustaste anklicken und *Create* > *CVR Lua Script* auswählen.
3. Das Skript `helloworld.lua` nennen und in das Feld Script Asset der Komponente ziehen.
4. In VSCode den Projektordner (eine Ebene oberhalb von `Assets`) öffnen und anschließend `helloworld.lua` öffnen. Falls VSCode noch eingerichtet werden muss, sind die Schritte unter [Erste Schritte mit Lua](/lua/getting-started/) beschrieben.

## Inhalt der Skriptvorlage [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Die Skriptvorlage enthält bereits zwei Grundelemente von Lua, Funktionen und Kommentare.

Eine *Funktion* beginnt mit dem Schlüsselwort `function` und einem Namen, der keine Leerzeichen enthalten und nicht mit einer Ziffer beginnen darf. In den anschließenden Klammern stehen die *Argumente*, sofern die Funktion welche entgegennimmt. Darauf folgen die auszuführenden *Anweisungen* und abschließend `end`. Eine Funktion kann Argumente verschiedener Typen entgegennehmen, etwa *Zahlen*, *Zeichenketten* (Text) und *Tabellen* (Listen oder Zuordnungen von Schlüsseln zu Werten), sowie einen Wert *zurückgeben*.

Zwei Bindestriche (`--`) leiten einen *Kommentar* ein. Der Interpreter ignoriert Kommentare. Sie dienen ausschließlich der Verständlichkeit des Codes.

`Start` und `Update` sind *Ereignisse*, also Funktionen mit festgelegten Namen, die das Spiel automatisch aufruft. Wie bei einem `MonoBehaviour` in Unity beginnt der Lebenszyklus des Skripts, sobald ChilloutVR den Avatar, das Prop oder das Objekt in der Welt lädt, und endet, sobald das Objekt zerstört wird. Das Spiel ruft `Start()` einmal beim Skriptstart auf und danach `Update()` in jedem Frame, solange die Komponente aktiviert ist. Unter [Ereignisse](/lua/api/events/) sind alle Funktionen aufgeführt, die das Spiel aufrufen kann.

## Ausgabe der Meldung [#print-the-message]

Ein Aufruf von `print` wird in `Start()` eingefügt. Die leere Funktion `Update()` kann entfallen, da sie für dieses Skript nicht erforderlich ist.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` ist eine eingebaute Funktion, die in ChilloutVR eine Meldung ins Skriptlog schreibt. Dieses lässt sich im Spiel einsehen.

Ist das einzige Argument ein Zeichenkettenliteral, dürfen die Klammern in Lua entfallen. Der Ausdruck `print "Hello, world!"` entspricht daher demselben Aufruf. Solche Kurzschreibweisen werden als *Syntax Sugar* bezeichnet.

Argumente werden *nach ihrer Position* zugeordnet. Der erste übergebene Wert entspricht dem ersten Parameter der Funktion, der zweite dem zweiten Parameter und so weiter.

Nach dem Speichern der Datei und der Rückkehr zu Unity erscheint die neue Zeile in der Skriptvorschau der Komponente. Daran lässt sich erkennen, dass Unity die Änderung übernommen hat.

## Upload und Test [#upload-and-test]

1. Sicherstellen, dass in Steam der Branch public-scripting oder public-nightly ausgewählt ist, da der Standardbranch keine Skripte ausführt.
2. Den Würfel mit dem CCK als Prop hochladen.
3. Das Prop im Spiel spawnen.
4. Das Main Menu öffnen und die Lua-Konsole aufrufen. Dort werden laufende Skripte unter dem Namen ihres Skript-Assets aufgeführt. `helloworld` auswählen. Im Log des Skripts erscheint `print: Hello, world!`.

Dieselbe Zeile erscheint in `Player.log` des Spiels nach einem Präfix `[Lua]` mit Pfad und Namen des Würfels.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

Der Speicherort von `Player.log` ist unter [Spiellogs](/logs/) beschrieben.

Da "Run only for Prop's Spawner" aktiviert ist, führt nur der Client des Spielers, der das Prop gespawnt hat, das Skript aus. Bei einem Freund, der den Würfel sieht, läuft das Skript nicht und es erscheint keine Meldung im Log. Ist die Einstellung deaktiviert, führt jeder Spieler, dessen Inhaltsfilter Skripte auf diesem Prop zulässt, eine eigene Kopie aus und erhält die Meldung im eigenen Log. Standardmäßig betrifft das neben dem Spieler selbst nur dessen Freunde, weil der Scripts-Filter für Props Skripte auf Props von fremden Spielern blockiert.

## Warum erscheint keine Ausgabe? [#if-nothing-shows-up]

Zunächst prüfen, ob das Feld Script Asset der Komponente belegt ist, die Vorschau den Skriptcode anzeigt und ein Branch mit Skripting-Unterstützung ausgewählt ist. Beginnt ein Eintrag in der Lua-Konsole mit `Syntax Error:` (in `Player.log` steht derselbe Text nach dem Präfix `[Lua] ...:`), konnte das Skript nicht geparst werden und es wurde kein Code ausgeführt. Beginnt der Eintrag mit `Script Runtime Exception (Deferred):`, konnte das Skript zwar geparst werden, bei einem Ereignis wie `Start` trat aber ein Fehler auf, beispielsweise durch einen falsch geschriebenen Funktionsaufruf wie `prnt`. Die Meldung nennt den Pfad des Skripts und die betroffene Zeile. Das Skript bleibt gestoppt, bis das Prop erneut gespawnt wird. Skripte auf selbst gespawnten Props werden vom Inhaltsfilter zugelassen, sofern der Scripts-Filter für Props nicht so eingestellt ist, dass er alle Spieler blockiert.
