---
title: Beispiele im Prop-Kontext
description: "Möglichkeiten und Grenzen von WASM-Skripten auf Props und bewährte Ansätze für ihren Einsatz."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

Ein Prop-Skript läuft auf jedem Client, der das Prop geladen hat und dessen Skriptausführung erlaubt, standardmäßig beim Spieler, der das Prop gespawnt hat, und bei seinen Freunden. Das Skript darf ausschließlich Objekte innerhalb des eigenen Props ändern und kann feststellen, ob es auf dem Client des Spielers läuft, der das Prop gespawnt hat. Beim Löschen des Props geht der gesamte Skriptzustand verloren.

## Möglichkeiten von Prop-Skripten [#what-prop-scripts-can-do]

Ein Prop-Skript kann Objekte unter seinem eigenen Wurzelobjekt lesen und ändern. Es empfängt sowohl die Lebenszyklus- und Physikereignisse von Unity als auch Spielereignisse wie `OnPlayerJoined`, `OnPropSpawned` und `OnPropDespawned`. An den eigenen Collidern empfängt es `OnPlayerTriggerEnter(Player)` sowie die übrigen Trigger- und Kollisionsereignisse für Spieler.

Mit `Prop.GetCurrentProp().GetSpawner()` lässt sich ermitteln, welcher Spieler das Prop gespawnt hat. Die Prüfung `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` zeigt an, ob die aktuelle Kopie auf dessen Client läuft. Auf diesem Client gilt `Self`, auf allen anderen `Other`. Die Kopie auf dem zuständigen Client kann das eigene Prop mit `Prop.Destroy()` löschen.

Auch Props können auf `LocalPlayer` und `LocalPlayer.CharacterController` zugreifen, sodass etwa ein Sprungbrett den lokalen Spieler in die Luft befördern kann. Mit `Networking` können Props Netzwerknachrichten senden und empfangen. Alle Kopien desselben gespawnten Props empfangen die Nachrichten der anderen Kopien. Außerdem lässt sich `CVR.CVRInput` lesen, dessen Werte stets die Eingaben des Spielers am jeweiligen Client beschreiben. Der [Leitfaden für Prop-Skripting](../../prop-scripting.md) erläutert die einzelnen Möglichkeiten und zeigt, wie sich Ziele anvisieren, Klicks erfassen und Raycasts ausführen lassen.

## Grenzen von Prop-Skripten [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` und `World` sind ausschließlich in Welten verfügbar. Aufrufe in Props lassen sich kompilieren, haben aber keine Wirkung und liefern ohne Fehlermeldung Standardwerte zurück. Auch die Objekterstellung ist Welten vorbehalten. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` und die meisten Konstruktoren von `Texture2D` haben in Props keine Wirkung. Ein Aufruf, der ein Objekt zurückgeben sollte, liefert zwar einen Wert ungleich `null`, aber ohne das angeforderte Objekt zu erzeugen. Alle benötigten Bestandteile des Props werden daher bereits in Unity eingerichtet und später mit `SetActive` aktiviert oder deaktiviert. `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` und die Aufrufe von `Graphics` sind ebenfalls ausschließlich in Welten verfügbar. Die Spielereingaben lassen sich in Props über `CVRInput` anstelle von `Input` abfragen. Ausnahmen, die auch in Props funktionieren, sind `new PhysicMaterial(...)`, der Konstruktor `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` mit acht Argumenten und die Überladung von `Graphics.DrawMeshInstanced` mit zwölf Argumenten, deren letztes ein `LightProbeProxyVolume` ist. Jede Seite der [Typreferenz](/wasm/api/types/) kennzeichnet die in Props verfügbaren API-Elemente.

`Prop.Destroy()` funktioniert ausschließlich auf dem Client des Spielers, der das Prop gespawnt hat. Auf allen anderen Clients wird eine Ausnahme ausgelöst, deren Meldung auf den erforderlichen Besitzerkontext `Self` hinweist. Prop-Skripte können außerdem keine Objekte außerhalb des eigenen Props verändern (Welt, Avatare oder andere Props). `CVRInput.Set*` hat in Props keine Wirkung, da ausschließlich Weltskripte die Spielereingaben ändern dürfen.

## Bewährte Ansätze [#patterns-that-work]

Eine einmalige Abfrage von `WasmUtils.GetOwnerContext()` in `Start` genügt, um festzustellen, ob der lokale Spieler das Prop gespawnt hat. Private Felder, die im Inspector eingestellt werden sollen, erhalten das Attribut `[SerializeField]`. Mit `[WasmSerialized]` allein behält das Feld den im Code festgelegten Wert, da Unity es weder anzeigt noch speichert. Die Rückgabewerte von `prop.GetRootTransform()` und `prop.GetRootObject()` sollten bereits in `Start` zwischengespeichert werden, um sie nicht in jedem Frame erneut abzufragen.

Für den Zustand, den alle Spieler sehen sollen, wird der Spieler, der das Prop gespawnt hat, als zuständig festgelegt. Andere Kopien übernehmen eingehende Änderungen erst nach Prüfung des Absenders. Weil die Kopie eines Betrachters mitunter deutlich später geladen wird als die des zuständigen Spielers, sollte sie den aktuellen Zustand in ihrem eigenen `Start` bei diesem abfragen.

## Häufige Fehler [#common-mistakes]

Der Zustand eines Props geht beim Löschen verloren. Beim erneuten Spawnen beginnt das Prop mit seinem Ausgangszustand, da Props über keine Speicher-API verfügen.

`OnPropSpawned` wird für jedes Prop ausgelöst, das während der Ausführung des Skripts spawnt. Für die Initialisierung des eigenen Props ist daher `Start` vorgesehen.

Aufrufe, die ausschließlich in Welten verfügbar sind, lösen in Props keine Ausnahme aus und liefern stillschweigend Standardwerte. Da dadurch Fehler unbemerkt bleiben können, empfiehlt sich vor dem Portieren von Weltcode ein Abgleich mit der Übersicht zum [Weltkontext](../world/index.md). `[DefaultExecutionOrder]` lässt sich im aktuellen CCK zwar kompilieren, hat aber keine Wirkung. Wenn die Ausführungsreihenfolge entscheidend ist, sollte deshalb ein Skript das andere aufrufen.

## Funktionstest [#test-it]

Bei Build & Test werden im aktuellen Spiel-Build keine Props gespawnt. ChilloutVR zeigt "Loading local test prop" an, aber das Prop erscheint nicht. Für einen Test muss das Prop stattdessen hochgeladen und gespawnt werden. Ein einzelner Client genügt für Logik, deren Wirkung nur der Spieler sieht, der das Prop gespawnt hat. Für synchronisierte Vorgänge ist ein zweiter Client erforderlich. Beide Clients betreten dieselbe Instanz. Auf einem Client wird das Prop gespawnt, auf dem anderen wird die Anzeige geprüft, auch nach erneutem Beitritt zur Instanz. Der zweite Account muss mit dem ersten befreundet sein oder auf seinem Client den Filter Scripts für Props auf Show stellen, damit das Prop-Skript dort ausgeführt wird.

## Beispiele in diesem Abschnitt [#examples-in-this-section]

Beim [Würfel-Prop](/wasm/examples/prop/dice-roller/) würfelt der Spieler, der das Prop gespawnt hat. Alle Spieler sehen dasselbe Ergebnis, und später hinzukommende Betrachter fragen die aktuelle Augenzahl ab.

## Verwandte Themen [#related]

Unter [Berechtigungen](/wasm/permissions/) ist das Zugriffsmodell beschrieben, unter [Ereignisse](/wasm/events/#prop-events) die Signaturen der Prop-Ereignisse, unter [Netzwerk](/wasm/networking/) die Ansätze zur Synchronisierung über den Spieler, der das Prop gespawnt hat, und unter [CVR-API](/wasm/api/cvr-bindings/#prop) die API-Elemente von `Prop`.
