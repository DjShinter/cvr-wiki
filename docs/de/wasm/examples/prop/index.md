---
title: Beispiele im Prop-Kontext
description: "Was ein WASM-Skript auf einem Prop tun kann, wo es an Grenzen stößt und welche Ansätze sich dafür eignen."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Ein Prop-Skript läuft auf jedem Client, der das Prop lädt. Das Skript darf die eigene Hierarchie ändern. Bei Schreibzugriffen auf die Welt, Avatare oder andere Props schlägt die Prüfung des Geltungsbereichs fehl. Der Client des Spielers, der das Prop gespawnt hat, hat den Besitzerkontext `Self` und kann das Prop zerstören. Wenn das Prop despawnt, geht der gesamte Skriptzustand verloren.

## Was Prop-Skripte können

Ein Prop-Skript kann seine eigene Hierarchie lesen und ändern. Es empfängt Unity-Lebenszyklus- und Physikereignisse sowie Spielereignisse wie `OnPlayerJoined`, `OnPropSpawned` und `OnPropDespawned`. An den eigenen Collidern empfängt es `OnPlayerTriggerEnter(Player)` und die übrigen Trigger- und Kollisionsereignisse für Spieler.

Mit `Prop.GetCurrentProp().GetSpawner()` findest du den Spieler, der das Prop gespawnt hat. Mit `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` prüfst du, ob dieser Spieler der lokale Spieler ist. Auf dessen Client kann das Skript `Prop.Destroy()` für das eigene Prop aufrufen.

Die Bindungen `LocalPlayer` und `LocalPlayer.CharacterController` stehen für Props und Welten bereit. Damit kann zum Beispiel ein Sprungbrett als Prop den lokalen Spieler in die Luft befördern. Ein Prop kann über `WasmScripting.Networking` Netzwerknachrichten senden und empfangen. Über `CVR.CVRInput` kann es die Eingaben des lokalen Spielers lesen. Der [Leitfaden für Prop-Skripting](../../prop-scripting.md) führt die verfügbaren Member auf und zeigt dir, wie du zielst, Klicks ausliest und einen Raycast ausführst.

## Grenzen von Prop-Skripten

`FileStorage`, `WorldPermissions`, `WorldSettings` und `World` haben nur in Welten Bindungen. In Prop-Modulen bleiben die Aufrufe leere Stubs ohne Wirkung. Auch die Unity-Typen, die Welten vorbehalten sind, fehlen (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). Props können außerdem keine Objekte erstellen. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` und alle Texturkonstruktoren sind in Props Stubs.

Die Bindung für `Prop.Destroy()` erfordert den Besitzerkontext `Self`. Nur die VM des Spielers, der das Prop gespawnt hat, und Weltskripte dürfen sie aufrufen. Transforms außerhalb des Wurzelobjekts sind für Prop-Skripte schreibgeschützt. Eingaben kannst du ebenfalls nur lesen, weil `CVRInput.Set*` ausschließlich in Welt-VMs wirkt.

## Mit den Einschränkungen arbeiten

Mit `WasmUtils.GetOwnerContext()` prüfst du, ob der lokale Spieler das Prop gespawnt hat. Auf seinem Client liefert der Aufruf `Self`, auf allen anderen `Other`. Verwende `[WasmSerialized]` für Felder des Props, deren Werte du vom Inspector in die Laufzeit übernehmen willst. `prop.GetRootTransform()` und `prop.GetRootObject()` sind Hostaufrufe. Speichere ihre Rückgabewerte deshalb in `Start`.

Lass den Spieler, der das Prop gespawnt hat, den gemeinsamen Zustand bestimmen. Die anderen Clients übernehmen eingehende Änderungen erst, nachdem sie den Absender geprüft haben. Da ihre Kopie des Props wesentlich später laden kann, lässt du sie den aktuellen Zustand in `Start` bei diesem Spieler abfragen.

## Häufige Fehler

Wenn ein Prop despawnt, geht sein Zustand verloren. Beim erneuten Spawnen erhält es eine neue VM. Props haben keine API zur dauerhaften Speicherung.

`OnPropSpawned` wird für jedes Prop ausgelöst, das auf diesem Client spawnt. Verwende `Start`, um dein eigenes Prop beim Laden zu initialisieren.

Aufrufe, die Welten vorbehalten sind, liefern in einem Prop stillschweigend Standardwerte. Dadurch können Fehler unbemerkt bleiben. Prüfe deshalb die Liste unter [Weltkontext](../world/index.md), bevor du Code aus einer Welt übernimmst. `[DefaultExecutionOrder]` bestimmt nur die Reihenfolge von WASM-Behaviours in derselben VM. Die Reihenfolge gegenüber Unity kannst du damit nicht ändern.

## Beispiel auf dieser Seite

Beim [Würfel](/wasm/examples/prop/dice-roller/) würfelt der Spieler, der das Prop gespawnt hat. Alle sehen dasselbe Ergebnis, und später hinzukommende Clients fragen die aktuelle Augenzahl ab.

## Siehe auch

Unter [Berechtigungen](/wasm/permissions/) ist das Zugriffsmodell beschrieben. [Ereignisse](/wasm/events/#prop-events) enthält die Signaturen der Prop-Ereignisse. Unter [Netzwerk](/wasm/networking/) findest du Beispiele dafür, wie der Besitzer den gemeinsamen Zustand bestimmt, und unter [CVR-Hostfunktionen](/wasm/api/cvr-bindings/#prop) die genauen Namen der Bindungen.
