---
title: "Deaktivierung eines GameObjects in der Heimatinstanz"
description: "Ein GameObject des eigenen Inhalts mit InstancesAPI.IsHomeInstance und einem Bound Object ausblenden, solange sich der lokale Spieler in einer Offline-Heimatinstanz befindet."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Dieses Skript blendet in einer Offline-Heimatinstanz ein GameObject aus, etwa ein Schild, das zum Besuch der eigenen Welt einlädt und dort überflüssig ist. Es zeigt, wie über ein Bound Object auf ein anderes Objekt zugegriffen, die Bindung geprüft und der Zustand der Instanz über `InstancesAPI` abgefragt wird.

Das Skript funktioniert auf Avataren, Props und in Welten, sofern sich das auszublendende Objekt im selben Inhalt befindet. `SetActive` funktioniert nur für Objekte im eigenen Inhalt des Skripts.

## Einrichtung [#setup]

1. Einem beliebigen GameObject des Inhalts ein `CVR Lua ClientBehaviour` hinzufügen.
2. Unter Bound Objects auf Add Bound Object klicken, als Namen `TargetGameObject` eingeben und das auszublendende Objekt in das Wertfeld ziehen.
3. Ein CVR Lua Script mit dem folgenden Code erstellen und in Script Asset ziehen.

## Code [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## Funktionsweise [#how-it-works]

`BoundObjects.TargetGameObject` lautet `nil`, wenn der Eintrag leer ist oder auf ein Objekt außerhalb des eigenen Inhalts verweist. Das Skript prüft deshalb zuerst den Eintrag und gibt gegebenenfalls eine Meldung aus. Ohne diese Prüfung würde ein Aufruf von `SetActive` auf `nil` einen Fehler auslösen und das Skript beenden.

`InstancesAPI.IsHomeInstance` ist nur in einer Offline-Heimatinstanz `true`. Dabei handelt es sich um die Kopie der Heimatwelt, die das Spiel ohne Verbindung zu einem Server lädt, etwa wenn Home Instance Privacy (Settings, General) auf Offline gesetzt ist oder das Spiel keine Online-Instanz für den Spieler erstellen kann. Bei jeder anderen Einstellung der Privatsphäre erstellt das Spiel beim Start oder bei der Rückkehr in die Heimatwelt eine Online-Instanz der Heimatwelt. Dort lautet der Wert wie in jeder anderen Instanz `false`. Das Skript liest den Wert einmalig in `Start`, sodass er angibt, in welcher Instanz der Inhalt geladen wurde.

Die Änderung findet nur auf den Clients statt, die das Skript ausführen. In einer Welt führt es jeder Spieler aus und prüft den Status der eigenen Heimatinstanz. Bei einem Avatar oder Prop mit aktivierter Ausführungsbeschränkung führt nur der Besitzer das Skript aus, sodass das Objekt ausschließlich auf dessen Bildschirm ausgeblendet wird.

## Test [#test-it]

Zum Testen wird eine Welt, die das Objekt enthält, als Heimatwelt festgelegt oder der Avatar beziehungsweise das Prop in die Heimatwelt mitgebracht. Anschließend wird Home Instance Privacy auf Offline gesetzt und die Heimatwelt aufgerufen. Das Objekt ist ausgeblendet und die Lua-Konsole zeigt die Meldung "Disabling" an. In jeder Online-Instanz, einschließlich der beim Aufrufen der Heimatwelt mit einer anderen Privatsphäre-Einstellung erstellten Instanz, bleibt das Objekt sichtbar und die Konsole zeigt die andere Meldung an. Erscheint "Target GameObject not bound", lassen sich der Eintrag unter Bound Objects und das Skriptlog auf die Ursache prüfen.
