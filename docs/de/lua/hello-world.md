---
title: "Das erste Lua-Skript"
description: "Ein Prop gibt \"Hello, world!\" aus und dient als Beispiel für die Grundbegriffe von Lua in ChilloutVR."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Das erste Lua-Skript gibt beim Spawnen eines Würfels „Hello, world!“ aus. Der Würfel erhält dazu ein `CVRLuaClientBehaviour` mit einem neuen CVR Lua Script, das `print("Hello, world!")` in `Start()` ausführt, und wird anschließend als Prop hochgeladen. Das Beispiel führt die dafür nötigen Lua-Grundbegriffe ein.

## Komponente am Würfel [#the-component]

Das `CVRLuaClientBehaviour` führt das Skript aus, das der Komponente zugewiesen ist.

1. Im Unity-Editor über *GameObject* > *3D Object* > *Cube* einen Würfel anlegen.
2. Den Würfel auswählen.
3. Unten im Inspector *Add Component* auswählen, nach `cvrlua` suchen und *CVR Lua Client Behaviour* hinzufügen.

## Skriptdatei und Zuweisung [#the-script]

1. Optional einen eigenen Ordner für die Skripte anlegen, etwa `Lua/Hello World`. Ein separater Ordner hält das Projekt übersichtlich.
2. Den Ordner mit der rechten Maustaste anklicken und *Create* > *CVR Lua Script* auswählen.
3. Die Datei `helloworld.lua` nennen und dem Skriptfeld der Komponente zuweisen.
4. In VSCode zuerst den Projektordner öffnen, der `Assets` enthält, und anschließend `helloworld.lua` öffnen. Falls VSCode noch eingerichtet werden muss, die Schritte unter [Erste Schritte mit Lua](/lua/getting-started/) ausführen.

## Inhalt der Skriptvorlage [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Die Vorlage enthält bereits Funktionen und Kommentare, zwei Grundelemente von Lua.

Eine *Funktion* beginnt mit dem Schlüsselwort `function`, gefolgt vom Namen. Dieser darf weder Leerzeichen enthalten noch mit einer Ziffer beginnen. In den Klammern hinter dem Namen steht, welche *Argumente* die Funktion entgegennimmt. Nimmt sie keine entgegen, bleiben die Klammern leer. Auf die Klammern folgen die auszuführenden *Anweisungen* und schließlich `end`. Funktionen können Argumente unterschiedlicher Typen entgegennehmen, etwa *Zahlen*, *Zeichenketten* (Text) oder *Tabellen* (Listen oder Zuordnungen von Schlüsseln zu Werten), und einen Wert *zurückgeben*.

Zwei Bindestriche (`--`) leiten einen *Kommentar* ein. Da der Interpreter Kommentare ignoriert, dienen sie ausschließlich dazu, den Code beim Lesen verständlicher zu machen.

Wie bei einem `MonoBehaviour` in Unity beginnt der Lebenszyklus eines Lua-Behaviours, sobald CVR den zugehörigen Avatar, das Prop oder das Objekt in der Welt instanziiert, und endet, wenn das Objekt zerstört wird. CVR ruft beim Start des Skripts einmal `Start()` auf und führt danach `Update()` in jedem Frame aus, solange die Komponente aktiv ist. Die vollständige Liste der Funktionen, die CVR aufrufen kann, steht unter [Ereignisse](/lua/api/events/).

## Ausgabe der Meldung [#print-the-message]

Der folgende `print`-Aufruf wird in `Start()` eingefügt.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

Die eingebaute Funktion `print` schreibt die Meldung in CVR sowohl ins Spiellog als auch in die Skriptkonsole im Spiel.

Besteht die Argumentliste aus einem einzigen Zeichenkettenliteral, können die Klammern in Lua entfallen. `print "Hello, world!"` bezeichnet daher denselben Aufruf. Solche Kurzschreibweisen heißen *Syntax Sugar*.

Lua ordnet Argumente den Parametern *nach ihrer Position* zu. Der erste übergebene Wert gehört zum ersten Parameter der Funktion, der zweite zum zweiten und so weiter.

## Upload des Props [#upload]

Für den Upload als Prop wird der Würfel um ein `CVRSpawnable` ergänzt. Sobald das hochgeladene Prop im Spiel gespawnt wird, erscheint „Hello, world!“ im Spiellog und in der Skriptkonsole.
