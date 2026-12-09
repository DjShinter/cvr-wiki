---
title: "Animator Driver (Zustandsverhalten)"
description: "Zustandsverhalten, das beim Eintritt in einen Animator-Zustand oder beim Austritt Animator-Parameter setzt, kopiert, berechnet oder mit Zufallswerten belegt."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Das Zustandsverhalten Animator Driver führt beim Eintritt in seinen Animator-Zustand und beim Austritt je eine Liste von Parameteraufgaben aus. Jede Aufgabe schreibt einen Parameter aus einer Konstante, einem anderen Parameter, einer Zufallszahl oder einer Berechnung. Das eignet sich für Zähler, zufällig ausgewählte Leerlaufanimationen, Menülogik und weitere Vorgänge, die pro Zustandswechsel einmal stattfinden sollen.

Die ähnlich benannte Komponente [CVR Animator Driver](/cck/components/cvr-animator-driver) sitzt an einem GameObject und kopiert in jedem Frame animierte Float-Slots in andere Animatoren. Das Zustandsverhalten wird dagegen einem Animator-Zustand zugewiesen.

## Felder [#fields]

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | leer | Aufgaben, die `OnStateEnter` in Listenreihenfolge ausführt. Im Inspector als On Enter Tasks angezeigt. |
| `ExitTasks` | `List<AnimatorDriverTask>` | leer | Aufgaben, die `OnStateExit` in Listenreihenfolge ausführt. Im Inspector als On Exit Tasks angezeigt. |
| `localOnly` | `bool` | `false` | Überspringt Aufgaben auf Kopien eines Avatars auf anderen Clients und an Props, die andere Spieler gespawnt haben. Siehe [Synchronisierungsregeln](#sync-rules). |

Der Inspector zeigt jede Aufgabe als Formel an, etwa `Counter = Counter + 1`. Über Menübefehle lassen sich einzelne oder alle Aufgaben zwischen den beiden Listen verschieben. Im Play Mode lässt sich der Driver nicht bearbeiten.

## Felder einer Aufgabe [#task-fields]

Jeder Eintrag ist ein `ABI.CCK.Components.AnimatorDriverTask`.

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typ des zu schreibenden Parameters (`None`, `Float`, `Int`, `Bool` oder `Trigger`). Bei der Auswahl des Parameters übernimmt der Editor den Typ aus dem Controller. |
| `targetName` | `string` | leer | Name des zu schreibenden Parameters. |
| `op` | `Operator` | `Set` | Operation gemäß der folgenden Tabelle. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Quelle des jeweiligen Operanden (`Static`, `Parameter` oder `Random`). |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Konstante für `Static` oder Minimum für `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maximum für `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Typ des Quellparameters für `Parameter`. |
| `aName`, `bName`, `cName` | `string` | leer | Name des Quellparameters für `Parameter`. |

Ein Operand vom Typ `Random` liefert einen Float über `Random.Range(min, max)`. Ein Operand vom Typ `Parameter` liest einen Bool als `1` oder `0`, einen Int über `GetInteger` und einen Float über `GetFloat`. Trigger oder `None` liefern als Quelle den Wert `0`.

## Operatoren [#operators]

Operand A wird immer gelesen. B wird außer bei `Set`, `IPart` und `FPart` für alle Operatoren gelesen, C nur für `Conditional`. Bis zum Schreiben liegt jedes Ergebnis als Float vor.

| Operator | Ergebnis |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (C#-Rest einer Float-Division, mit dem Vorzeichen von A) |
| `Power` | A hoch B |
| `Log` | Logarithmus von A zur Basis B |
| `Equal`, `NotEqual` | `1` oder `0`, verglichen mit `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` oder `0` |
| `IPart` | Auf die nächstkleinere ganze Zahl abgerundetes A |
| `FPart` | A abzüglich des abgerundeten Werts von A |
| `LogicalAnd`, `LogicalOr` | `1` oder `0`, Werte ab `0.5` gelten als wahr |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A und B, nach Abschneiden auf `int` bitweise verknüpft |
| `LeftShift`, `RightShift` | A, auf `int` abgeschnitten und um B Stellen verschoben |
| `RotateLeft`, `RotateRight` | A, auf `int` abgeschnitten und um B modulo 32 Stellen rotiert |
| `Conditional` | B, wenn A mindestens `0.5` beträgt, andernfalls C |

Im Spiel-Build heißen zwei Operatoren `LessThen` und `MoreThen`. Da Operatoren als Zahlen gespeichert werden, wirkt sich die abweichende Schreibweise nicht auf den Controller aus.

Beim Schreiben wird ein Bool-Ziel ab `0.5` auf wahr gesetzt. Für ein Int-Ziel wird mit `Mathf.RoundToInt` gerundet. Ein Trigger-Ziel löst ab `0.5` aus und bleibt bei einem kleineren Ergebnis unverändert.

## Eintritt und Austritt [#enter-and-exit]

Beim Eintritt laufen alle Eintrittsaufgaben in Listenreihenfolge. Bis zum Austritt geschieht nichts weiter, dann laufen alle Austrittsaufgaben in Listenreihenfolge. Jede Aufgabe liest Parameter zum Zeitpunkt ihrer Ausführung. Eine spätere Aufgabe derselben Liste sieht daher den Wert einer früheren Aufgabe, sofern diese direkt in den Animator geschrieben hat. Im Play Mode in Unity schreibt der Driver direkt in den Animator, ohne Synchronisierungsregeln anzuwenden.

## Synchronisierungsregeln [#sync-rules]

Bei der ersten Ausführung ermittelt das Verhalten den Typ des zugehörigen Animators (siehe [Zustandsverhalten](/cck/state-behaviours/)). Das entscheidet sowohl darüber, ob die Aufgaben ausgeführt werden, als auch darüber, wie das Ergebnis geschrieben wird.

| Animator | Ausführung | Schreibzugriff |
| --- | --- | --- |
| Haupt-Animator des lokalen Avatars | Immer | Über `PlayerSetup.ChangeAnimatorParam`, wie beim Menü. Synchronisierte Parameter werden wie gewohnt an andere Spieler gesendet. Schreibgeschützte Parameter bleiben unverändert. |
| Haupt-Animator des Avatars eines anderen Spielers | Nur bei deaktiviertem Local Only | Über den Animator-Manager der Kopie. Der Schreibzugriff bleibt auf den lokalen Client beschränkt. |
| Prop-Animator auf dem Client des Spielers, der das Prop gespawnt hat | Immer | Verwendet ein Synchronisierungswert des [CVR Spawnable](/cck/components/cvr-spawnable) diesen Parameternamen, wird der Wert gesetzt und an andere Spieler übertragen. Andernfalls wird direkt in den Animator geschrieben. |
| Prop-Animator auf allen anderen Clients | Nur bei deaktiviertem Local Only | Direkt in den Animator. Der Schreibzugriff bleibt auf den jeweiligen Client beschränkt. |
| Welt-Animatoren und untergeordnete Animator-Komponenten an Avataren | Immer, unabhängig von Local Only | Direkt in den Animator auf jedem Client. |

Schreibt der Driver einen synchronisierten Parameter, sollte Local Only aktiv sein. Der Besitzer berechnet den Wert einmal, und die anderen Clients erhalten ihn über die Synchronisierung. Damit können verschiedene Clients keine konkurrierenden Werte schreiben. Soll jeder Client selbst rechnen, etwa für einen lokalen `#`-Parameter eines Avatars, bleibt die Option deaktiviert. Zufallsoperanden werden separat auf jedem Client ermittelt, der die Aufgabe ausführt. Ein übereinstimmender Zufallswert ergibt sich daher nur, wenn der Besitzer das Ergebnis in einen synchronisierten Parameter schreibt.

Untergeordnete Animator-Komponenten an Avataren zählen zu den sonstigen Animatoren. Ein Driver darauf läuft unabhängig von Local Only auf jedem Client und nutzt die Synchronisierung der Avatar-Parameter nicht.

## Avatare, Props und Welten [#avatars-props-and-worlds]

| Inhalt | Hinweise |
| --- | --- |
| Avatare | Funktioniert am Haupt-Animator des Avatarträgers mit vollständiger Synchronisierung. [Schreibzugriffe auf Animator-Parameter](/avatars/parameter-setters) beschreibt die Übertragung an andere Spieler. |
| Props | Der Spieler, der das Prop gespawnt hat, setzt Synchronisierungswerte anhand der Parameternamen. Bei anderen Spielern läuft das Verhalten nur bei deaktiviertem Local Only, und ihre Schreibzugriffe bleiben lokal. |
| Welten | Läuft auf jedem Client. Der Driver synchronisiert selbst keine Werte. Als Eingaben sollten daher Werte dienen, die auf allen Clients bereits übereinstimmen. |

## Verwandte Themen [#related]

Derselbe Typ ist auch aus Lua erreichbar (siehe [CCK-Bindungen](/lua/api/bindings-cck)).
