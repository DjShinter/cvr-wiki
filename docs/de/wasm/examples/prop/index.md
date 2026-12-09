---
title: Beispiele im Prop-Kontext
description: "Möglichkeiten und Grenzen von WASM-Skripten auf Props und bewährte Ansätze für ihren Einsatz."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

Ein Prop-Skript läuft auf jedem Client, der das Prop lädt. Die Prüfung des Geltungsbereichs erlaubt Schreibzugriffe innerhalb der eigenen Hierarchie des Props und sperrt sie für die Welt, Avatare und andere Props. Nur der Client des Spielers, der das Prop gespawnt hat, läuft im Besitzerkontext `Self` und darf das Prop zerstören. Beim Despawnen wird der gesamte Skriptzustand verworfen.

## Möglichkeiten von Prop-Skripten [#what-prop-scripts-can-do]

Ein Prop-Skript kann die Hierarchie seines Props lesen und ändern. Es empfängt Lebenszyklus- und Physikereignisse von Unity sowie Spielereignisse wie `OnPlayerJoined`, `OnPropSpawned` und `OnPropDespawned`. An den Collidern des Props stehen `OnPlayerTriggerEnter(Player)` und die übrigen Trigger- und Kollisionsereignisse für Spieler zur Verfügung.

Über `Prop.GetCurrentProp().GetSpawner()` lässt sich der Spieler ermitteln, der das Prop gespawnt hat. Mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` lässt sich prüfen, ob es sich dabei um den lokalen Spieler handelt. Auf dessen Client darf das Skript mit `Prop.Destroy()` das eigene Prop zerstören.

Da `LocalPlayer` und `LocalPlayer.CharacterController` zu den gemeinsamen API-Bindungen für Props und Welten gehören, kann etwa ein Sprungbrett als Prop den lokalen Spieler in die Luft befördern. Für den Versand und Empfang von Netzwerknachrichten steht `WasmScripting.Networking` zur Verfügung, während `CVR.CVRInput` die Eingabewerte des Benutzers am jeweiligen Client liefert. Der [Leitfaden für Prop-Skripting](../../prop-scripting.md) führt die verfügbaren API-Elemente einzeln auf und zeigt, wie sich ein Ziel anvisieren, ein Klick erfassen und ein Raycast ausführen lässt.

## Grenzen von Prop-Skripten [#what-prop-scripts-cannot-do]

In Prop-Modulen stehen für `FileStorage`, `WorldPermissions`, `WorldSettings` und `World` nur wirkungslose Stubs bereit, weil diese APIs ausschließlich für Welten gebunden sind. Auch die Welten vorbehaltenen Unity-Typen (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) stehen dort bis auf eine Überladung von `Graphics.DrawMeshInstanced` und `RenderParams.lightProbeProxyVolume` nicht zur Verfügung. Auch bei der Objekterstellung sind `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` und die Texturkonstruktoren in Props mit Stubs belegt. Über die Kompatibilitätsimporte für Unity 2022 bindet das Spiel jedoch `new PhysicMaterial(...)` und die Überladung von `new Texture2D(...)` mit acht Argumenten auch für Props.

Die Bindung für `Prop.Destroy()` setzt den Besitzerkontext `Self` voraus. Den Aufruf dürfen daher nur die VM des Spielers, der das Prop gespawnt hat, und Weltskripte ausführen. Prop-Skripte können Transforms nur innerhalb der Hierarchie ihres Wurzelobjekts ändern. Eingaben sind für sie schreibgeschützt, weil `CVRInput.Set*` ausschließlich in Welt-VMs wirksam ist.

## Bewährte Ansätze für Prop-Skripte [#patterns-that-work]

`WasmUtils.GetOwnerContext()` zeigt an, ob der lokale Spieler das Prop gespawnt hat. Auf seinem Client lautet der Rückgabewert `Self`, auf allen anderen `Other`. Für Felder, deren im Inspector eingestellte Werte zur Laufzeit erhalten bleiben sollen, ist `[WasmSerialized]` vorgesehen. Da `prop.GetRootTransform()` und `prop.GetRootObject()` Hostaufrufe sind, werden ihre Rückgabewerte am besten bereits in `Start` zwischengespeichert.

Für einen übers Netzwerk synchronisierten Zustand ist der Spieler zuständig, der das Prop gespawnt hat. Andere Clients übernehmen Änderungen erst, nachdem sie den Absender der Nachricht geprüft haben. Weil ihre Kopien des Props deutlich später geladen werden können, sollten sie den aktuellen Zustand in `Start` beim zuständigen Spieler abfragen.

## Häufige Fehler [#common-mistakes]

Der Skriptzustand geht beim Despawnen verloren. Beim erneuten Spawnen erhält das Prop eine neue VM, und eine API zur dauerhaften Speicherung steht für Props nicht zur Verfügung.

`OnPropSpawned` wird für jedes Prop ausgelöst, das auf dem lokalen Client spawnt. Für die Initialisierung des eigenen Props ist daher `Start` vorgesehen.

Aufrufe, die nur in Welten verfügbar sind, lösen in einem Prop keine Ausnahme aus und liefern ohne Fehlermeldung Standardwerte. Da dies Fehler verdecken kann, empfiehlt sich vor dem Portieren der Abgleich mit der Übersicht zum [Weltkontext](../world/index.md). `[DefaultExecutionOrder]` legt lediglich die Reihenfolge von WASM-Behaviours innerhalb derselben VM fest und hat daher keinen Einfluss auf die Reihenfolge gegenüber Unity.

## Beispiel [#included-in-this-book]

Beim [Würfel-Prop](/wasm/examples/prop/dice-roller/) würfelt der Spieler, der das Prop gespawnt hat, und alle Clients zeigen dasselbe Ergebnis an. Später hinzukommende Clients fragen die aktuelle Augenzahl ab.

## Verwandte Themen [#related]

Das Zugriffsmodell ist unter [Berechtigungen](/wasm/permissions/) beschrieben. Die Seite [Ereignisse](/wasm/events/#prop-events) führt die Signaturen der Prop-Ereignisse auf. Unter [Netzwerk](/wasm/networking/) stehen Beispiele für die Synchronisierung über den Besitzer, und die [CVR-Hostfunktionen](/wasm/api/cvr-bindings/#prop) dokumentieren die genauen Namen der Bindungen.
