---
title: "Zustandsverhalten"
description: "Die StateMachineBehaviours des CCK für Animator-Zustände (Animator Driver, BodyControl und StateMachineCallbackSender) und ihre gemeinsamen Regeln."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

Zustandsverhalten sind Skripte, die einem Zustand oder einem untergeordneten Zustandsautomaten im Animator Controller zugewiesen werden. Sie laufen beim Eintritt in den Zustand und beim Austritt. Dadurch lässt sich Logik einmal pro Übergang ausführen, ohne sie an ein GameObject oder an jeden Frame zu binden.

Zum Hinzufügen wird der Controller im Animator-Fenster von Unity geöffnet, ein Zustand ausgewählt und im Inspector Add Behaviour gewählt. Ein Verhalten auf einem untergeordneten Zustandsautomaten gilt für alle enthaltenen Zustände.

## Zustandsverhalten im CCK [#behaviours-in-the-cck]

Das CCK enthält drei Zustandsverhalten. Sie liegen im Namespace `ABI.CCK.Components` und werden in `Assembly-CSharp.dll` kompiliert.

| Verhalten | Funktion | Avatare | Props | Welten |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Setzt, kopiert oder berechnet Animator-Parameter beim Eintritt und Austritt, auch mit Zufallswerten. | ja | ja | ja |
| [BodyControl](/cck/state-behaviours/body-control) | Schaltet die IK für Kopf, Becken, Arme, Beine und Fortbewegung beim lokalen Spieler ein oder aus. | nur beim Avatarträger | nein | nein |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Leitet Eintritt und Austritt an ein CVR Interactable oder ein Lua-Skript weiter. | Lua-Empfänger | ja | ja |

Die Komponente [CVR Animator Driver](/cck/components/cvr-animator-driver) sitzt an einem GameObject und kopiert in jedem Frame 16 animierte Float-Slots in andere Animatoren. Das Zustandsverhalten Animator Driver wird einem Animator-Zustand zugewiesen und führt je eine Liste von Parameteraufgaben beim Eintritt und beim Austritt aus.

## Eintritt und Austritt [#enter-and-exit]

Das Spiel verwendet die regulären Unity-Callbacks `OnStateEnter` und `OnStateExit`. Unity meldet den Eintritt zu Beginn des Übergangs in den Zustand und den Austritt am Ende des Übergangs aus dem Zustand. Während eines Übergangs wurde der Eintritt in den neuen Zustand also bereits gemeldet, der Austritt aus dem alten steht aber noch aus. Diese Reihenfolge ist relevant, wenn beide Zustände denselben Parameter setzen.

## Zuordnung des Animators [#which-animator-is-running]

Animator Driver und StateMachineCallbackSender ermitteln bei der ersten Ausführung den Typ des Animators, auf dem sie laufen. Beide prüfen in derselben Reihenfolge.

| Typ | Kriterium des Spiels |
| --- | --- |
| Lokaler Avatar | Haupt-Animator des Avatars des lokalen Spielers. |
| Avatar eines anderen Spielers | Haupt-Animator des Avatars eines anderen Spielers auf dem lokalen Client. |
| Prop | Animator an beliebiger Stelle unter einem `CVRSpawnable`. |
| Sonstige | Welt-Animatoren und untergeordnete Animatoren an beliebigen Avataren. |

Die Option Local Only wirkt sich nur auf die Avatare anderer Spieler und auf Props aus. Bei Avataren beschränkt sie die Ausführung auf den Client des Avatarträgers, bei Props auf den Client des Spielers, der das Prop gespawnt hat. Bei allen sonstigen Animatoren, einschließlich Welt-Animatoren und untergeordneten Animator-Komponenten an Avataren, wird Local Only ignoriert. Das Verhalten läuft dann auf jedem Client, auf dem es den Animator gibt.

BodyControl prüft lediglich, ob sein Animator unter dem lokalen Spieler liegt. Nur in diesem Fall wird es ausgeführt.

## Verwandte Themen [#related]

[Schreibzugriffe auf Animator-Parameter](/avatars/parameter-setters) beschreibt die weiteren Möglichkeiten, Avatar-Parameter zu setzen. Die [Animator-Parameter](/avatars/animator-parameters) führen die schreibgeschützten Kernparameter auf.
