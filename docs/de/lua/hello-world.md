---
title: "Dein erstes Lua-Skript"
description: "Schreibe dein erstes Lua-Skript für ChilloutVR, das von einem Prop aus \"Hello, world!\" ausgibt, und lerne dabei die Grundbegriffe."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Für dein erstes Skript baust du einen Würfel, der beim Spawnen „Hello, world!“ ausgibt. Füge dem Würfel ein `CVRLuaClientBehaviour` hinzu und weise ihm ein neues CVR Lua Script zu. Das Skript führt `print("Hello, world!")` in `Start()` aus. Lade den Würfel anschließend als Prop hoch. Dabei lernst du die Lua-Grundbegriffe kennen, die du dafür brauchst.

## Die Komponente

Die Komponente `CVRLuaClientBehaviour` nimmt das Skript auf und führt es aus.

1. Erstelle im Unity Editor einen Würfel über *GameObject* > *3D Object* > *Cube*.
2. Wähle den Würfel aus.
3. Klicke unten im Inspector auf *Add Component*, suche nach `cvrlua` und wähle *CVR Lua Client Behaviour*.

## Das Skript

1. Lege einen Ordner für deine Skripte an, zum Beispiel `Lua/Hello World`. Der Ordner ist optional und hilft dir, den Überblick zu behalten.
2. Klicke mit der rechten Maustaste auf den Ordner und wähle *Create* > *CVR Lua Script*.
3. Nenne die Datei `helloworld.lua` und weise sie dem Skriptfeld der Komponente zu.
4. Öffne deinen Projektordner (den Ordner über `Assets`) in VSCode und öffne dann `helloworld.lua`. Falls VSCode noch eingerichtet werden muss, folge der Anleitung unter [Einstieg in Lua](/lua/getting-started/).

## Was in der Vorlage steht

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Die Vorlage verwendet bereits zwei Lua-Konzepte, Funktionen und Kommentare.

Eine *Funktion* beginnt mit dem Schlüsselwort `function` und einem Namen. Der Name enthält keine Leerzeichen und darf nicht mit einer Ziffer anfangen. Nach dem Namen folgen die Klammern mit null oder mehr *Argumenten*, dann die auszuführenden *Anweisungen* und zum Schluss `end`. Eine Funktion kann Argumente verschiedener Typen annehmen, etwa *Zahlen*, *Zeichenketten* (Text) und *Tabellen* (Listen oder Zuordnungen von Schlüsseln zu Werten). Sie kann auch einen Wert *zurückgeben*.

Zwei Bindestriche (`--`) leiten einen *Kommentar* ein. Der Interpreter überspringt Kommentare. Sie helfen den Leuten, die den Code lesen.

Wie ein `MonoBehaviour` in Unity startet ein Lua Behaviour, wenn CVR deinen Avatar, dein Prop oder dein Weltobjekt instanziiert. Es bleibt bestehen, bis das Objekt zerstört wird. CVR ruft `Start()` einmal beim Start des Skripts auf. Danach ruft es `Update()` in jedem Frame auf, solange die Komponente aktiv ist. Unter [Ereignisse](/lua/api/events/) stehen alle Funktionen, die CVR aufrufen kann.

## Die Meldung ausgeben

Füge diesen `print`-Aufruf in `Start()` ein.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` ist eine eingebaute Funktion. In CVR schreibt sie die Meldung ins Spiellog und in die Skriptkonsole im Spiel.

Wenn das einzige Argument ein Zeichenkettenliteral ist, darfst du in Lua die Klammern weglassen. `print "Hello, world!"` führt also denselben Aufruf aus. Solche Kurzschreibweisen nennt man *syntaktischen Zucker*.

Lua ordnet Argumente *nach ihrer Reihenfolge* zu. Der erste übergebene Wert landet im ersten Parameter der Funktion, der zweite im zweiten und so weiter.

## Hochladen

Füge dem Würfel ein `CVRSpawnable` hinzu und lade ihn als Prop hoch. Wenn du ihn im Spiel spawnst, erscheint „Hello, world!“ im Spiellog und in der Skriptkonsole.
