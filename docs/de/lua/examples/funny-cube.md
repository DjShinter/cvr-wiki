---
title: "Wirbelwürfel"
description: "Ein Prop-Skript, das seinen Würfel um eine zufällig gewählte Achse dreht und ihn alle 10 Sekunden an eine zufällige Position in der Nähe versetzt."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Dieses Prop dreht sich um eine zufällig gewählte Achse. Alle 10 Sekunden springt es an eine zufällige Position in der Nähe des Ausgangspunkts und wählt eine neue Drehachse. Es war der erste Testfall des Skripting-Teams und veranschaulicht den grundlegenden Aufbau der meisten Skripte. Die Initialisierung findet in `Start` statt, während `Update` den eigenen Transform in jedem Frame geringfügig verändert.

## Einrichtung [#setup]

1. Einen Würfel erstellen und eine Komponente `CVR Spawnable` hinzufügen, sodass der Würfel das Wurzelobjekt des Props bildet.
2. Demselben Würfel ein `CVR Lua ClientBehaviour` hinzufügen. Die Einstellung "Run only for Prop's Spawner" aktiviert lassen.
3. Ein CVR Lua Script namens `funnycube.lua` mit dem folgenden Code erstellen und in das Feld Script Asset ziehen.
4. Den Würfel als Prop hochladen.

## Code [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## Funktionsweise [#how-it-works]

Da sich die Komponente auf dem Wurzelobjekt des Props befindet, gehört `transform` zum gesamten Prop. Das Skript darf es bewegen, weil es zum eigenen Inhalt gehört. Befände sich die Komponente auf einem untergeordneten GameObject, würde sich nur dieses bewegen.

`transform.position` liefert beim Lesen eine Kopie des Werts. Dadurch behält `originalPosition` den Ausgangspunkt bei, während sich der Würfel bewegt. Vektoren unterstützen `+` und `*`. Die neue Position ergibt sich somit aus dem Ausgangspunkt und einem zufälligen Versatz innerhalb einer Kugel mit 1 m Radius. Die Drehung pro Frame ergibt sich aus der Drehachse multipliziert mit der Gradzahl für diesen Frame.

Alle Variablen sind mit `local` deklariert, mit Ausnahme der Ereignisfunktionen, die das Spiel finden muss, und `UnityEngine`. Dadurch können andere Skripte den Zustand des Würfels weder lesen noch verändern.

Frühere Fassungen dieses Beispiels riefen in jedem Frame `ForceUpdate()` auf der Komponente `CVRSpawnable` des Props auf, um die Synchronisierung zu erzwingen. Im aktuellen Spielbuild hat dieser Aufruf keine Wirkung und bleibt lediglich erhalten, damit ältere Skripte weiterhin geladen werden können. Das Beispiel verzichtet daher darauf.

## Test [#test-it]

Beim Spawnen beginnt das Prop sich zu drehen und springt alle 10 Sekunden an eine andere Position. In der Lua-Konsole des Main Menu erscheint die Meldung `print: Funny Cube started` für das Skript `funnycube`.

Da "Run only for Prop's Spawner" aktiviert ist, führt nur der Client des Spielers, der das Prop gespawnt hat, das Skript aus. Dennoch sehen alle Spieler die Bewegung des Würfels, weil dieser Client das Wurzelobjekt bewegt und die Positionssynchronisierung des Props jede Drehung und jeden Sprung an die übrigen Spieler überträgt. Das lässt sich gemeinsam mit einem Freund prüfen, der das Prop beobachtet. Bei einem solchen Skript sollte die Einstellung aktiviert bleiben. Andernfalls bewegt die Kopie jedes Spielers dasselbe synchronisierte Prop anhand eigener Zufallswerte, sodass sich die Kopien gegenseitig fortlaufend überschreiben.
