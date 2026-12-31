---
title: "Zustandsverhalten"
description: "Die StateMachineBehaviours des CCK für Animator-Zustände (Animator Driver, BodyControl und StateMachineCallbackSender) und ihre gemeinsamen Regeln."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Zustandsverhalten sind Skripte, die einem Zustand oder einem untergeordneten Zustandsautomaten im Animator Controller anstelle eines GameObjects zugewiesen werden. Da sie beim Eintritt in den jeweiligen Zustand und beim Austritt ausgeführt werden, eignen sie sich für Logik, die einmal pro Übergang statt in jedem Frame ausgeführt werden soll.

Zum Hinzufügen eines Zustandsverhaltens wird der Controller im Animator-Fenster von Unity geöffnet. Anschließend lässt sich ein Zustand auswählen und über Add Behaviour im Inspector das Verhalten hinzufügen. Ist es einem untergeordneten Zustandsautomaten zugewiesen, gilt es für alle darin enthaltenen Zustände.

## Zustandsverhalten im CCK [#behaviours-in-the-cck]

Das CCK umfasst drei Zustandsverhalten.

| Verhalten | Funktion | Avatare | Props | Welten |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Setzt oder kopiert Animator-Parameter beim Eintritt und Austritt und kann ihnen dabei Zufallswerte oder berechnete Werte zuweisen. | ja | ja | ja |
| [BodyControl](/cck/state-behaviours/body-control) | Aktiviert oder deaktiviert die IK für Kopf, Becken, Arme, Beine und Fortbewegung des lokalen Spielers. | nur beim Avatarträger | nein | nein |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Meldet den Eintritt und Austritt an ein CVR Interactable oder ein Lua-Skript. | Lua-Empfänger | ja | ja |

Das Zustandsverhalten Animator Driver unterscheidet sich von der Komponente [CVR Animator Driver](/cck/components/cvr-animator-driver). Die Komponente ist einem GameObject zugeordnet und kopiert in jedem Frame die Werte von 16 animierten Float-Slots in andere Animatoren. Das Zustandsverhalten ist einem Animator-Zustand zugeordnet und führt jeweils einmal beim Eintritt und beim Austritt eine Liste von Aufgaben für Animator-Parameter aus.

## Eintritt und Austritt [#enter-and-exit]

Unity führt das jeweilige Verhalten beim Eintritt in den Zustand und beim Austritt aus. Der Eintritt erfolgt zu Beginn des Übergangs in den Zustand, der Austritt am Ende des Übergangs aus dem Zustand. Während eines Übergangs wurden die Aufgaben beim Eintritt in den neuen Zustand daher bereits ausgeführt, während die Ausführung beim Austritt aus dem bisherigen Zustand noch aussteht. Diese Reihenfolge ist zu berücksichtigen, wenn zwei Zustände denselben Parameter setzen.

## Zuordnung des Animators [#which-animator-is-running]

Animator Driver und StateMachineCallbackSender bestimmen bei der ersten Ausführung, welcher Kategorie der jeweilige Animator angehört. Die Prüfung erfolgt in dieser Reihenfolge.

| Kategorie | Zugehörige Animatoren |
| --- | --- |
| Lokaler Avatar | Der Hauptanimator des Avatars des lokalen Spielers. |
| Avatar eines anderen Spielers | Der Hauptanimator des Avatars eines anderen Spielers auf dem lokalen Client. |
| Prop | Ein Animator an beliebiger Stelle unter einem `CVRSpawnable` in der Hierarchie. |
| Sonstige | Alle übrigen Animatoren, darunter Welt-Animatoren und untergeordnete Animatoren an beliebigen Avataren. |

Die Option Local Only wirkt sich nur auf die Kategorien für Avatare anderer Spieler und Props aus. Bei Avataren beschränkt sie die Ausführung auf den Client des Avatarträgers, bei Props auf den Client des Spielers, der das Prop gespawnt hat. Bei allen übrigen Animatoren, einschließlich Welt-Animatoren und untergeordneten Animatoren an Avataren, bleibt Local Only ohne Wirkung. Das Verhalten wird auf jedem Client ausgeführt, auf dem der betreffende Animator vorhanden ist.

Bei BodyControl genügt eine Prüfung, ob sich der Animator in der Hierarchie des lokalen Spielers befindet. Nur dann hat das Verhalten eine Wirkung.

## Verwandte Themen [#related]

[Schreibzugriffe auf Animator-Parameter](/avatars/parameter-setters) beschreibt alle weiteren Möglichkeiten zum Setzen von Avatar-Parametern. Die Seite [Animator-Parameter](/avatars/animator-parameters) führt die Kernparameter auf, für die das Spiel nur Lesezugriffe zulässt.
