---
title: "Animator Driver (Zustandsverhalten)"
description: "Zustandsverhalten zum Setzen, Kopieren, Berechnen und zufälligen Belegen von Animator-Parametern beim Eintritt in einen Animator-Zustand oder beim Austritt."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Das Zustandsverhalten Animator Driver führt beim Eintritt in einen Animator-Zustand eine Aufgabenliste und beim Austritt eine weitere Liste aus. Jede Aufgabe setzt einen Parameter anhand einer Konstanten, eines anderen Parameters, einer Zufallszahl oder einer einfachen Berechnung. Das eignet sich für Zähler, zufällige Leerlaufanimationen, Menülogik und andere Vorgänge, die einmal pro Zustandswechsel stattfinden sollen.

Die gleichnamige Komponente [CVR Animator Driver](/cck/components/cvr-animator-driver) ist davon zu unterscheiden. Sie befindet sich an einem GameObject und kopiert in jedem Frame animierte Float-Slots in andere Animatoren, während das Zustandsverhalten einem Animator-Zustand zugeordnet ist.

## Felder [#fields]

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | leer | Aufgaben, die beim Eintritt in den Zustand in Listenreihenfolge ausgeführt werden. Im Inspector als On Enter Tasks angezeigt. |
| `ExitTasks` | `List<AnimatorDriverTask>` | leer | Aufgaben, die beim Verlassen des Zustands in Listenreihenfolge ausgeführt werden. Im Inspector als On Exit Tasks angezeigt. |
| `localOnly` | `bool` | `false` | Unterbindet die Ausführung der Aufgaben auf Avatar-Kopien anderer Spieler und an Props, die andere Spieler gespawnt haben. Siehe [Synchronisierungsregeln](#sync-rules). |

Im Inspector erscheint jede Aufgabe als Formel, beispielsweise `Counter = Counter + 1`. Über Menübefehle lassen sich einzelne oder sämtliche Aufgaben zwischen den Listen für Eintritt und Austritt verschieben. Während des Play Mode lässt sich der Animator-Driver nicht bearbeiten.

## Felder einer Aufgabe [#task-fields]

Jeder Eintrag in den beiden Listen enthält folgende Felder.

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typ des Zielparameters: `None`, `Float`, `Int`, `Bool` oder `Trigger`. Bei der Auswahl des Parameters übernimmt der Editor den Typ aus dem Controller. |
| `targetName` | `string` | leer | Name des Zielparameters. |
| `op` | `Operator` | `Set` | Operation gemäß der nachfolgenden Tabelle. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Quelle des jeweiligen Operanden: `Static`, `Parameter` oder `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Konstante bei `Static` oder Mindestwert bei `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Höchstwert bei `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Typ des Quellparameters bei `Parameter`. |
| `aName`, `bName`, `cName` | `string` | leer | Name des Quellparameters bei `Parameter`. |

Ein Operand vom Typ `Random` liefert einen Float-Wert über `Random.Range(min, max)`. Ein Operand vom Typ `Parameter` liest einen Bool als `1` oder `0`, einen Int mit `GetInteger` und einen Float mit `GetFloat`. Ein Trigger oder `None` als Quelle liefert `0`.

## Operatoren [#operators]

Operand A wird stets gelesen. B wird bei allen Operatoren außer `Set`, `IPart` und `FPart` gelesen, C ausschließlich bei `Conditional`. Bis zur Zuweisung liegt jedes Ergebnis als Float vor.

| Operator | Ergebnis |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (Rest einer Float-Division in C# mit dem Vorzeichen von A) |
| `Power` | A hoch B |
| `Log` | Logarithmus von A zur Basis B |
| `Equal`, `NotEqual` | `1` oder `0`, Vergleich mit `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` oder `0` |
| `IPart` | Auf ganze Zahlen abgerundetes A |
| `FPart` | A abzüglich des auf ganze Zahlen abgerundeten Werts von A |
| `LogicalAnd`, `LogicalOr` | `1` oder `0`, Werte ab `0.5` gelten als wahr |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A und B auf `int` gekürzt und anschließend bitweise verknüpft |
| `LeftShift`, `RightShift` | A auf `int` gekürzt und um B Stellen bitweise verschoben |
| `RotateLeft`, `RotateRight` | A auf `int` gekürzt und um B modulo 32 Stellen bitweise rotiert |
| `Conditional` | B, wenn A mindestens `0.5` beträgt, andernfalls C |

Im Spiel-Build lauten die Namen zweier Operatoren `LessThen` und `MoreThen`. Da die Operatoren numerisch gespeichert werden, hat die abweichende Schreibweise keine Auswirkung auf den Controller.

Bei der Zuweisung nimmt ein Bool-Zielparameter ab `0.5` den Wert wahr an. Bei einem Int-Zielparameter wird auf die nächstgelegene ganze Zahl gerundet (genau in der Mitte, etwa bei `2.5`, auf die gerade Zahl). Ein Trigger-Zielparameter wird ab einem Ergebnis von `0.5` ausgelöst. Ein kleineres Ergebnis bleibt bei Animatoren von Props und Welten sowie bei untergeordneten Animatoren von Avataren ohne Wirkung. Im Hauptanimator eines Avatars (des eigenen oder der lokalen Kopie des Avatars eines anderen Spielers) wird der Trigger jedoch zurückgesetzt, sodass ein bereits gesetzter, aber noch von keinem Übergang verwendeter Trigger gelöscht wird.

## Eintritt und Austritt [#enter-and-exit]

Beim Eintritt in den Zustand wird die erste Aufgabenliste der Reihe nach ausgeführt. Bis zum Verlassen des Zustands geschieht nichts weiter, dann folgt die zweite Liste in ihrer Reihenfolge. Die Aufgaben lesen die Parameter zum Zeitpunkt ihrer Ausführung. Eine spätere Aufgabe derselben Liste erhält daher den von einer früheren Aufgabe gesetzten Wert, sofern diese direkt in den Animator geschrieben hat. Im Play Mode von Unity schreibt der Animator-Driver innerhalb des CCK unmittelbar in den Animator, ohne Synchronisierungsregeln anzuwenden.

## Synchronisierungsregeln [#sync-rules]

Bei der ersten Ausführung ermittelt das Zustandsverhalten die Art des zugehörigen Animators (siehe [Zustandsverhalten](/cck/state-behaviours/)). Davon hängt ab, ob die Aufgaben ausgeführt werden und auf welchem Weg das Ergebnis zugewiesen wird.

| Animator | Ausführung | Schreibzugriff |
| --- | --- | --- |
| Hauptanimator des eigenen Avatars | Immer | Auf dieselbe Weise wie über das Menü Advanced Settings. Synchronisierte Parameter werden wie gewohnt an andere Spieler übertragen, schreibgeschützte Parameter werden ignoriert (siehe [Schreibzugriffe auf Animator-Parameter](/avatars/parameter-setters)). |
| Hauptanimator des Avatars eines anderen Spielers | Nur bei deaktiviertem Local Only | Ausschließlich auf der lokalen Kopie dieses Avatars. Der Schreibzugriff bleibt auf den eigenen Client beschränkt. |
| Prop-Animator auf dem Client des Spielers, der das Prop gespawnt hat | Immer | Verwendet ein Synchronisierungswert des [CVR Spawnable](/cck/components/cvr-spawnable) denselben Parameternamen, wird der Synchronisierungswert gesetzt und an andere Spieler übertragen. Andernfalls erfolgt der Schreibzugriff direkt auf den Animator. |
| Prop-Animator auf allen anderen Clients | Nur bei deaktiviertem Local Only | Direkt auf den Animator. Der Schreibzugriff bleibt auf den jeweiligen Client beschränkt. |
| Weltanimatoren und untergeordnete Animatoren von Avataren | Immer, unabhängig von Local Only | Direkt auf den Animator, auf jedem Client. |

Beim Setzen eines synchronisierten Parameters durch den Animator-Driver sollte Local Only aktiviert werden. Der Besitzer berechnet den Wert einmal, die anderen Clients erhalten ihn per Synchronisierung, sodass keine konkurrierenden Schreibzugriffe entstehen. Soll jeder Client den Wert selbst berechnen, etwa für einen lokalen `#`-Parameter eines Avatars, bleibt die Option deaktiviert. Zufallsoperanden werden auf jedem Client, der die Aufgabe ausführt, separat ermittelt. Ein Zufallswert stimmt daher nur dann bei allen Spielern überein, wenn der Besitzer ihn ermittelt und in einen synchronisierten Parameter schreibt.

Untergeordnete Animatoren von Avataren zählen zu den sonstigen Animatoren. Ein dort eingerichteter Animator-Driver läuft unabhängig von Local Only auf jedem Client und nutzt die Synchronisierung der Avatar-Parameter zu keinem Zeitpunkt.

## Avatare, Props und Welten [#avatars-props-and-worlds]

| Inhalt | Hinweise |
| --- | --- |
| Avatare | Am Hauptanimator mit vollständiger Synchronisierung für den Avatarträger verwendbar. Unter [Schreibzugriffe auf Animator-Parameter](/avatars/parameter-setters) ist beschrieben, wie die Änderungen andere Spieler erreichen. |
| Props | Der Spieler, der das Prop gespawnt hat, setzt Synchronisierungswerte anhand des Parameternamens. Bei anderen Spielern wird das Verhalten nur bei deaktiviertem Local Only ausgeführt, wobei ihre Schreibzugriffe lokal bleiben. |
| Welten | Ausführung auf jedem Client. Der Animator-Driver synchronisiert selbst keine Werte, daher sollten ihm Werte zugrunde liegen, die bereits auf allen Clients übereinstimmen. |

## Verwandte Themen [#related]

Der Typ lässt sich auch aus Lua verwenden (siehe [CCK-Bindungen](/lua/api/bindings-cck)).
