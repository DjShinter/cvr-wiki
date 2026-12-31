---
title: "StateMachineCallbackSender"
description: "Zustandsverhalten, das den Eintritt in einen Animator-Zustand und den Austritt an ein CVR Interactable oder Lua-Skript unter einem zum Animator relativen Pfad weiterleitet."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

Mit StateMachineCallbackSender lässt sich aus einem Animator-Zustand Logik außerhalb des Animators auslösen. Beim Eintritt in den Zustand oder beim Austritt benachrichtigt das Verhalten einen Empfänger unterhalb des Animators in der Hierarchie, ein [CVR Interactable](/cck/components/cvr-interactable) oder ein Lua-Skript. So lassen sich Interactable-Aktionen oder Lua-Code zu einem bestimmten Zeitpunkt einer Animation ausführen, etwa wenn eine Tür vollständig geöffnet ist oder ein Timer-Zustand endet.

## Felder [#fields]

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Der Callback entfällt auf Kopien des Avatars auf anderen Clients und bei Props, die andere Spieler gespawnt haben. Siehe [Synchronisierungsregeln](#sync-rules). |
| `receiverPath` | `string` | leer | Pfad vom GameObject des Animators zum Empfänger. Die Suche erfolgt mit `Transform.Find`. |

Neben dem Pfad bietet der Inspector ein Objektfeld. Sobald das Empfängerobjekt in dieses Feld gezogen wird, trägt das CCK den relativen Pfad ein. Dadurch bleibt die Zuordnung auch bei gemeinsamer Nutzung des Controllers durch mehrere Objekte gültig.

## Empfänger [#receivers]

Als Empfänger kommt eine der beiden folgenden CCK-Komponenten infrage. Ein selbst erstelltes `MonoBehaviour` wird beim Laden des Inhalts entfernt. Ein WASM-Skript im Build mit Skripting-Unterstützung empfängt keine Ereignisse des Zustandsautomaten. Um in einem Welt- oder Prop-Skript auf einen Zustand zu reagieren, lässt sich dieser in `Update` mit `Animator.GetCurrentAnimatorStateInfo` abfragen. Alternativ kann ein [Animator Driver](/cck/state-behaviours/animator-driver) einen Parameter setzen, den das Skript mit `GetBool` oder `GetFloat` ausliest.

| Empfänger | Verhalten |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Führt Aktionen mit dem Trigger On State Machine Enter oder On State Machine Exit aus. Das Feld State Tag filtert nach dem Tag des Zustands. Ist das Feld leer, reagieren die Aktionen auf jeden Zustand. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Die Ereignisfunktion `OnStateMachineEnter(animator, stateInfo, layerIndex)` oder `OnStateMachineExit(...)` des Skripts wird aufgerufen. Siehe [Lua-Ereignisse](/lua/api/events). |

Der Sender verwendet die erste Empfängerkomponente, die er am Zielobjekt findet.

## Eintritt und Austritt [#enter-and-exit]

Beim ersten Eintritt in den Zustand oder beim ersten Austritt sucht der Sender einmalig nach seinem Empfänger. Ist zu diesem Zeitpunkt unter `receiverPath` kein CVR Interactable oder CVR Lua Client Behaviour vorhanden, sendet das Verhalten für diesen Animator auch künftig keine Benachrichtigungen und wiederholt die Suche nicht. Der Empfänger muss daher bereits vor der ersten Ausführung des Zustands existieren, darf aber inaktiv sein. Danach wird jeder Eintritt und jeder Austritt an denselben Empfänger gemeldet.

## Synchronisierungsregeln [#sync-rules]

Der Sender leitet Aufrufe auf jedem Client separat weiter und überträgt selbst keine Daten über das Netzwerk. Ob der jeweilige Client den Aufruf weiterleitet, hängt von der Kategorie des Animators (siehe [Zustandsverhalten](/cck/state-behaviours/)) und der Einstellung Local Only ab.

| Animator | Local Only aktiviert (Standard) | Local Only deaktiviert |
| --- | --- | --- |
| Hauptanimator des lokalen Avatars | weitergeleitet | weitergeleitet |
| Hauptanimator des Avatars eines anderen Spielers | übersprungen | weitergeleitet |
| Prop-Animator auf dem Client des Spielers, der das Prop gespawnt hat | weitergeleitet | weitergeleitet |
| Prop-Animator auf allen anderen Clients | übersprungen | weitergeleitet |
| Welt-Animatoren und untergeordnete Animatoren an Avataren | weitergeleitet | weitergeleitet |

Alles, was andere Spieler erreichen soll, muss der Empfänger über das Netzwerk synchronisieren. Interactable-Aktionen an Props werden ausschließlich lokal ausgeführt. Soll das Ergebnis für alle Spieler sichtbar sein, muss das Prop hierzu einen synchronisierten Wert steuern. Interactables in Welten können die auf der Seite zu CVR Interactable beschriebenen Ausführungstypen mit Netzwerksynchronisierung verwenden.

## Avatare, Props und Welten [#avatars-props-and-worlds]

| Inhalt | Verfügbarkeit |
| --- | --- |
| Avatare | Mit einem Lua-Skript als Empfänger. CVR Interactable ist für Avatare nicht freigegeben und wird vom Spiel entfernt. |
| Props | Ja, mit beiden Empfängertypen. Interactable-Aktionen werden lokal ausgeführt. |
| Welten | Ja, mit beiden Empfängertypen. Bei Welt-Animatoren hat Local Only keine Wirkung. |
