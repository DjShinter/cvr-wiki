---
title: "Schreibzugriffe auf Avatar-Parameter"
description: "Alle Möglichkeiten, Animator-Parameter eines Avatars zur Laufzeit zu ändern (Advanced Settings, Profile, OSC, Trigger, Parameter-Streams, Animator Driver, Lua und WASM), ihre Synchronisierung mit anderen Spielern und die gemeinsamen Regeln."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "7685783d392e"
---

Die Animator-Parameter eines Avatars lassen sich über das Menü Advanced Settings, OSC-Anwendungen, CCK-Komponenten am Avatar und Skripte ändern. Ob andere Spieler eine Änderung sehen, hängt vom Schreibzugriff und vom Parameter selbst ab. Diese Regeln helfen bei der Fehlersuche, wenn sich ein Wert nur auf dem eigenen Client ändert oder ein Schreibzugriff wirkungslos bleibt.

## Systeme zum Setzen von Parametern [#who-can-change-a-parameter]

| Schreibzugriff | Einrichtung | Für andere Spieler sichtbar |
| --- | --- | --- |
| Advanced Settings im Quick Menu oder Main Menu | Ein Eintrag in der Liste Advanced Settings der Komponente [CVR Avatar](/cck/components/cvr-avatar) | Ja |
| Profile und Standardwerte des Menüs | Keine Einrichtung erforderlich. Der Spieler speichert Profile, die Standardwerte stammen aus den Menüeinträgen des Avatars. | Ja |
| OSC `/avatar/parameters/<name>` | Eine OSC-Anwendung auf dem PC des Avatarträgers, siehe [OSC](/avatars/osc/) | Ja |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Ein Triggerbereich am Avatar, den Pointer betreten | Ja |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), Output auf Avatar Animator eingestellt | Ein Stream-Eintrag am Avatar, siehe [Parameter-Streams](/avatars/parameter-streams/) | Ja |
| CVR Parameter Stream, Output auf Sub Animator eingestellt | Ein Stream-Eintrag mit einem anderen `Animator` innerhalb des Avatars als Ziel | Nein |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) mit dem eigenen `Animator` des Avatars als Ziel | Ein Driver, dessen Slot-Werte durch Animationen verändert werden | Ja |
| Zustandsverhalten [Animator Driver](/cck/state-behaviours/animator-driver) im Animator Controller des Avatars | Aufgaben beim Betreten und Verlassen eines Zustands | Ja, sofern die Ausführung auf dem eigenen Client erfolgt |
| Lua `SetParameter` | Ein Lua-Skript, siehe [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Ja beim eigenen Avatar des lokalen Spielers, nein bei Avataren anderer Spieler |
| WASM | Im aktuellen Scripting-Build nicht möglich, siehe [WASM-Skripte](#wasm-scripts) | |

„Ja“ bedeutet, dass der Wert auf dem Client des Avatarträgers gesetzt und anschließend über die Synchronisierung der Advanced Avatar Settings an alle anderen Clients übertragen wird. Dafür muss der Parameter einen Platz im Synchronisierungslayout haben. In CVR Avatar muss Advanced Settings aktiviert sein, der Parametername darf nicht mit `#` beginnen, der Parameter darf kein Trigger sein und er muss in das Bitbudget von 3200 Bit passen (siehe [AAS-Synchronisierung](/avatars/aas-bookkeeping/)). Bei Parametern ohne Platz im Synchronisierungslayout bleibt die Änderung unabhängig vom Schreibzugriff auf den Client des Avatarträgers beschränkt.

Parameter Stream und Advanced Avatar Settings Trigger laufen ausschließlich auf der eigenen Kopie des Avatars. Da das Spiel beide Komponenten beim Laden der Kopien auf anderen Clients entfernt, ändert ein Stream-Eintrag mit Sub Animator nur den `Animator` auf dem Client des Avatarträgers.

Das Zustandsverhalten Animator Driver läuft auch auf den Kopien des Avatars bei anderen Spielern und ändert dort jeweils nur die lokale Kopie, sofern die Option Local Only nicht aktiviert ist. Die Tabelle mit den [Synchronisierungsregeln](/cck/state-behaviours/animator-driver#sync-rules) behandelt alle Arten von Animatoren. Ein CVR Animator Driver mit dem eigenen `Animator` des Avatars als Ziel setzt den Parameter ebenfalls auf der Kopie jedes Betrachters, sobald die Animation auf dessen Client den Slot-Wert ändert.

## Gemeinsame Regeln für Schreibzugriffe [#rules-every-path-shares]

Das Menü, Profile, OSC, der Trigger, die Ausgabe Avatar Animator des Parameter-Streams, das Zustandsverhalten Animator Driver und Lua verwenden dieselbe Funktion des Spiels zum Setzen von Parametern. Auch CVR Animator Driver verwendet diese Funktion, wenn das Ziel der eigene `Animator` des Avatars ist und der Zugriff auf dem Client des Avatarträgers erfolgt. Dabei gelten folgende Regeln.

1. Der Name muss mit einem Parameter des `Animator` des Avatars exakt übereinstimmen, einschließlich der Groß- und Kleinschreibung. Schreibzugriffe auf Namen, die im Controller nicht definiert sind, werden ohne Meldung verworfen.
2. Die 25 [Kernparameter](/avatars/animator-parameters/) wie `GestureLeft` oder `Grounded` sowie alle durch Animationskurven gesteuerten Parameter sind schreibgeschützt. Schreibzugriffe auf diese Parameter werden ignoriert.
3. Der Wert wird in den festgelegten Parametertyp umgewandelt. Float übernimmt den Wert unverändert, Int rundet auf die nächste Ganzzahl, Bool wird zu `true` ab `0.5`. Ein Trigger wird ab `0.5` gesetzt und bei kleineren Werten zurückgesetzt.
4. Schreibzugriffe auf Float-, Int- oder Bool-Parameter werden übersprungen, wenn der Wert dem zuletzt vom Spiel geschriebenen Wert entspricht (siehe [Überspringen wiederholter Werte](#repeated-values-are-skipped)).
5. Nur Schreibzugriffe auf dem Client des Avatarträgers können andere Spieler erreichen, und auch dann nur bei Parametern mit einem Platz im Synchronisierungslayout. Trigger werden nie synchronisiert.

Zwei Komponenten umgehen einen Teil dieser Regeln. Bei CVR Animator Driver wird ein Bool-Slot erst dann zu `true`, wenn der Wert oberhalb von `0.5` liegt. Ein Trigger-Slot löst den Trigger direkt am `Animator` aus, sobald sich sein Wert auf einen Wert oberhalb von `0.5` ändert, ohne die genannten Prüfungen. Die Ausgabe Sub Animator eines Parameter-Streams setzt die Werte direkt am zugewiesenen `Animator`. Bei Int-Werten werden die Nachkommastellen abgeschnitten, Bool wird zu `true` ab `0.5`, Trigger-Parameter werden nie gesetzt und durch Animationskurven gesteuerte Parameter werden übersprungen. Auf den Kopien bei anderen Spielern setzt CVR Animator Driver die Werte direkt am jeweiligen `Animator`. Bei Float- und Int-Slots werden nur die durch Animationskurven gesteuerten Parameter übersprungen, während bei Bool- und Trigger-Slots keine Parameter übersprungen werden. Dort kann ein Driver-Slot daher auch einen Kernparameter wie `Grounded` oder einen durch eine Animationskurve gesteuerten Bool ändern.

## Überspringen wiederholter Werte [#repeated-values-are-skipped]

Das Spiel merkt sich für jeden Parameter den zuletzt geschriebenen Float-, Int- oder Bool-Wert und überspringt einen erneuten Schreibzugriff mit demselben Wert, ohne den aktuellen Wert im `Animator` abzufragen. Übersprungene Schreibzugriffe werden weder an andere Spieler übertragen noch über OSC gemeldet. Trigger sind davon ausgenommen und werden bei jedem Schreibzugriff ausgelöst.

Das führt nur dann zu Problemen, wenn etwas den `Animator` unter Umgehung der Parameterfunktion des Spiels ändert, etwa ein Lua-Skript durch direkten Aufruf der Setter von Unitys `Animator`. Wird anschließend über einen der auf dieser Seite beschriebenen Zugriffswege erneut der frühere Wert gesetzt, bleibt die Änderung wirkungslos, bis ein anderer Wert geschrieben wird. Für denselben Parameter sollten deshalb keine unterschiedlichen Arten von Schreibzugriffen kombiniert werden. Das Spiel verwirft die gespeicherten Werte, sobald es den Controller neu zusammensetzt. Das geschieht beim Einsetzen einer Sitz- oder Todesanimation in einen [Override-Slot](/avatars/override-slots-and-layers/), beim erneuten Anzeigen eines ausgeblendeten Avatars eines anderen Spielers und wenn der Client eines Betrachters das Humanoid-Rig eines solchen Avatars entfernt oder wiederherstellt (Dehumanize Remote Avatars). Vor 2026.4.0 wurde jeder Schreibzugriff an den `Animator` weitergegeben.

## Anzeige in den Menüs [#what-the-menus-show]

Die Bedienelemente unter Advanced Settings im Quick Menu und Main Menu übernehmen Änderungen durch die Menüs selbst, OSC, den Trigger, die Ausgabe Avatar Animator des Parameter-Streams, das Zustandsverhalten Animator Driver und Lua. CVR Animator Driver setzt Parameter ohne Benachrichtigung der Menüs. Ein Menüeintrag, dessen Parameter auch durch einen Driver gesetzt wird, kann daher einen veralteten Wert anzeigen.

Auf der Seite für Avatar-Einstellungen im Main Menu befindet sich neben der Schaltfläche Apply Changes der Toggle Auto Apply Changes (Einstellung `AvatarSettingsAutoApply`, standardmäßig aktiviert). Ist er deaktiviert, erscheint eine dort vorgenommene Änderung zunächst nur am Vorschau-Avatar der Seite. Erst wenn der Spieler Apply Changes auswählt, wird sie am tatsächlichen Avatar wirksam und an andere Spieler übertragen.

## WASM-Skripte [#wasm-scripts]

Im aktuellen Scripting-Build (public-scripting, Build 27800895) lassen sich Avatar-Parameter nicht durch WASM-Skripte setzen. In einem Avatar-Skript löst jeder Setter des `Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) eine Ausnahme aus, da das Spiel Avatar-Skripten keinen Besitzerkontext und keine eigenen Inhalte zuweist. Im Spiellog erscheint der Fehler als `WasmAccessDeniedException`, das Skript erhält jedoch eine `WasmScripting.WasmRemoteException` mit der Meldung des Spiels, beispielsweise `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`. Die Ausnahme lässt sich daher als `Exception` abfangen (siehe [Ausnahmen im Skript](/wasm/errors-and-debugging#exceptions-in-your-script)). Ein Welt- oder Prop-Skript darf diese Setter nur für Animatoren innerhalb der eigenen Welt oder des eigenen Props aufrufen und kann somit ebenfalls keine Avatar-Parameter setzen. Als Alternative eignen sich ein Eintrag unter Advanced Settings oder Lua, das ebenfalls nur im Scripting-Build verfügbar ist. Das Lesen der Parameter ist in Welt- und Prop-Skripten möglich, siehe [Animator-Parameter](/avatars/animator-parameters/#scripting-view).

## Funktionstest [#testing]

Zur Prüfung, welche Schreibzugriffe wirksam werden, lässt sich Settings > Implementation > OSC > Enable Verbose Logging aktivieren. Das Spiel protokolliert dann jeden über OSC gesendeten Avatar-Parameter. Da es Parameter nur nach einer tatsächlichen Wertänderung sendet, erscheint für übersprungene oder ignorierte Schreibzugriffe kein Logeintrag (siehe [OSC](/avatars/osc/)). Die Ansicht anderer Spieler lässt sich mit einem zweiten Client in derselben Instanz oder mithilfe eines anderen Spielers prüfen. Dazu muss der hochgeladene Avatar getragen werden, da ein über Build & Test geladener Avatar keine Parameterwerte sendet und für andere Spieler als Incompatible angezeigt wird. Auf deren Kopie des Avatars sind ausschließlich die synchronisierten Werte sichtbar.
