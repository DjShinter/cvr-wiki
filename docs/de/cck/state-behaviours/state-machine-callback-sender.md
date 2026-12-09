---
title: "StateMachineCallbackSender"
description: "Zustandsverhalten, das Eintritt und Austritt eines Animator-Zustands an ein CVR Interactable oder Lua-Skript unter einem zum Animator relativen Pfad weiterleitet."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

Mit StateMachineCallbackSender kann ein Animator-Zustand Logik außerhalb des Animators auslösen. Beim Eintritt oder Austritt ruft das Verhalten `OnStateMachineEnter` oder `OnStateMachineExit` auf einem Empfängerobjekt unter dem Animator auf. Dadurch lassen sich Interactable-Aktionen oder Lua-Code zu einem bestimmten Zeitpunkt der Animation ausführen, etwa sobald sich eine Tür vollständig geöffnet hat oder ein Timer-Zustand endet.

## Felder [#fields]

| Name | Typ | Standardwert | Beschreibung |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Überspringt den Callback auf Kopien eines Avatars auf anderen Clients und bei Props, die andere Spieler gespawnt haben. Siehe [Synchronisierungsregeln](#sync-rules). |
| `receiverPath` | `string` | leer | Pfad vom GameObject des Animators zum Empfänger, der mit `Transform.Find` gesucht wird. |

Im Inspector befindet sich neben dem Pfad ein Objektfeld. Wird das Empfängerobjekt in dieses Feld gezogen, trägt das CCK den relativen Pfad ein. Der Pfad bleibt dadurch verwendbar, wenn mehrere Objekte denselben Controller nutzen.

## Empfänger [#receivers]

Als Empfänger kommen Komponenten infrage, die `ABI.CCK.Components.IStateMachineCallbackReceiver` implementieren.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

Zwei Komponenten implementieren diese Schnittstelle.

| Empfänger | Verhalten |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Führt Aktionen mit dem Trigger On State Machine Enter oder On State Machine Exit aus. State Tag filtert anhand des Tags des Zustands. Bei leerem Feld reagieren die Aktionen auf jeden Zustand. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Ruft die Ereignisfunktion `OnStateMachineEnter(animator, stateInfo, layerIndex)` oder `OnStateMachineExit(...)` des Skripts auf (siehe [Lua-Ereignisse](/lua/api/events)). |

Der Sender verwendet die erste Empfängerkomponente auf dem Zielobjekt.

## Eintritt und Austritt [#enter-and-exit]

Der Sender sucht den Empfänger einmalig beim ersten Eintritt oder Austritt. Wenn zu diesem Zeitpunkt keine Komponente unter `receiverPath` die Schnittstelle implementiert, sendet er für diesen Animator keine Callbacks und wiederholt die Suche nicht. Der Empfänger muss daher vor der ersten Ausführung des Zustands vorhanden sein, darf aber inaktiv sein. Danach ruft jeder Eintritt `OnStateMachineEnter` und jeder Austritt `OnStateMachineExit` am selben Empfänger auf.

## Synchronisierungsregeln [#sync-rules]

Der Sender leitet die Aufrufe für jeden Client separat weiter und sendet selbst keine Daten über das Netzwerk. Ob ein Client die Aufrufe weiterleitet, hängt vom Typ des Animators (siehe [Zustandsverhalten](/cck/state-behaviours/)) und von Local Only ab.

| Animator | Local Only aktiv (Standard) | Local Only inaktiv |
| --- | --- | --- |
| Haupt-Animator des lokalen Avatars | weitergeleitet | weitergeleitet |
| Haupt-Animator des Avatars eines anderen Spielers | übersprungen | weitergeleitet |
| Prop-Animator auf dem Client des Spielers, der das Prop gespawnt hat | weitergeleitet | weitergeleitet |
| Prop-Animator auf allen anderen Clients | übersprungen | weitergeleitet |
| Welt-Animatoren und untergeordnete Animator-Komponenten an Avataren | weitergeleitet | weitergeleitet |

Der Empfänger muss alle Auswirkungen synchronisieren, die andere Spieler sehen sollen. Interactable-Aktionen an Props werden immer lokal ausgeführt. Soll das Ergebnis für alle sichtbar sein, kann das Prop daher einen synchronisierten Wert steuern. Interactables in Welten können die auf der Seite zu CVR Interactable aufgeführten netzwerkfähigen Ausführungstypen verwenden.

## Avatare, Props und Welten [#avatars-props-and-worlds]

| Inhalt | Verfügbarkeit |
| --- | --- |
| Avatare | Mit einem Lua-Skript als Empfänger. CVR Interactable ist für Avatare nicht zugelassen und wird vom Spiel entfernt. |
| Props | Mit beiden Empfängertypen. Interactable-Aktionen werden lokal ausgeführt. |
| Welten | Mit beiden Empfängertypen. Local Only hat bei Welt-Animatoren keine Wirkung. |
