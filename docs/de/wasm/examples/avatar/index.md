---
title: Beispiele im Avatarkontext
description: "Verfügbare Funktionen von WASM-Skripten auf Avataren im aktuellen Spiel-Build, Einschränkungen und alternative Ansätze."
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

Ein Avatarskript läuft auf jedem Client, der den Avatar lädt und dessen Skripte ausführen lässt, einschließlich des Clients des Avatarträgers. Standardmäßig lässt der Inhaltsfilter Scripts eines Betrachters die Ausführung nur zu, wenn dieser den Avatar selbst trägt oder der Träger mit ihm befreundet ist. Der Betrachter kann die Anzeige des Avatars auch ausdrücklich erzwingen (siehe [Ausführung auf den einzelnen Clients](/wasm/runtime-lifecycle#who-runs-your-code)). Im aktuellen Spiel-Build sind Avatarskripte stark eingeschränkt, da beinahe alle Zugriffe auf Unity-Objekte fehlschlagen, selbst auf untergeordnete Objekte des eigenen Avatars. Vor der Einrichtung eines Avatarskripts sind die folgenden Einschränkungen zu berücksichtigen, da sich ein am Avatar befestigtes Prop in der Regel besser dafür eignet.

## Derzeit verfügbare Aufrufe auf Avataren [#what-runs-on-an-avatar-today]

Im aktuellen Spiel-Build (public-scripting 27823568) behandelt das Spiel Avatarskripte als besitzerlos und jedes Objekt als fremden Inhalt, einschließlich der untergeordneten Objekte des eigenen Avatars. Dadurch löst jeder Lese- oder Schreibzugriff auf ein Unity-Objekt eine Ausnahme aus. Das betrifft `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` und beinahe alle übrigen Unity-API-Elemente sowie CVR-Aufrufe wie `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` und die Setter von `LocalPlayer.CharacterController`. Die Ausnahmemeldung nennt das API-Element und die Ursache, etwa `requires Any owner context, this script runs as None.` bei einem Lesezugriff oder `requires Self scope, the target object is ExternalContent.` bei einem Schreibzugriff. Derselbe Text erscheint im Spiellog.

Folgende Aufrufe funktionieren weiterhin.

| Auf Avataren verfügbar | Hinweise |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Ausgabe im Spiellog. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` und weitere Getter von `Player`, `Avatar`, `AvatarPoint`, `Prop` und `Portal` | Darunter `Player.GetAllPlayers`, `GetRemotePlayers` und `GetNetworkId`. Ausgenommen sind `GetUsername` und `GetUserId`. |
| `LocalPlayer.PlayerObject` und die Getter von `LocalPlayer.CharacterController` | Die Setter lösen Ausnahmen aus. |
| Lesezugriffe auf `CVRInput` | Stets die Eingaben des lokalen Spielers des jeweiligen Clients. |
| `Networking.SendMessage` und `Networking.OnReceiveMessage` | Die Aufrufe funktionieren mit der unten beschriebenen Einschränkung. |
| `WasmUtils.GetObjectContext()` | Gibt `Avatar` zurück. Der Wert wird beim Build des Skripts durch das CCK festgelegt. |
| `WasmUtils.GetOwnerContext()` | Gibt auf jedem Client `None` zurück, sodass sich Avatarträger und Betrachter nicht unterscheiden lassen. |

Ob der lokale Spieler den Avatar trägt, lässt sich durch einen Vergleich von `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject` feststellen. Beide Aufrufe funktionieren in einem Avatarskript.

Die Netzwerkkommunikation ist stark eingeschränkt. Die Kopie des Avatars auf dem Client des Trägers und die Kopien auf allen anderen Clients erkennen einander nicht als dasselbe Objekt. Daher erreichen Nachrichten von der Kopie des Trägers die übrigen Kopien nicht, und auch Nachrichten an die Kopie des Trägers kommen nicht an. Die Kopien auf den Clients zweier Betrachter können Nachrichten austauschen. Die Seite [Netzwerk](/wasm/networking/#batching-and-flushing) erläutert die Zuordnung der Kopien.

Jede Seite der [Typreferenz](/wasm/api/types/) kennzeichnet die API-Elemente, die auf Avataren funktionieren. Avatarskripte sollten auch im Spiel selbst getestet werden.

## Vorgesehene Funktionen von Avatarskripten [#what-avatar-scripts-are-meant-to-do]

Das CCK-Modul beschreibt Avatarskripte, die den Avatarträger (`Self`) von Betrachtern (`Other`) unterscheiden und Objekte innerhalb des eigenen Avatars ändern können. Im aktuellen Spiel-Build erhalten Avatarskripte diesen Kontext noch nicht. Sichtbare Änderungen und Netzwerkfunktionen sollten deshalb über ein Prop umgesetzt werden, während sich Avatarskripte auf die Aufrufe in der obigen Tabelle beschränken.

## Grenzen von Avatarskripten [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` und `World` sind Welten vorbehalten. Entsprechende Aufrufe in Avatarskripten lassen sich kompilieren, bleiben aber wirkungslos und liefern Standardwerte. `OnWorldPermissionsChanged` wird auf Kopien eines Avatars bei anderen Spielern nie ausgelöst. Im aktuellen Spiel-Build erhält die Kopie auf dem Client des Trägers die Berechtigungsentscheidungen der Welt, kann aber weiterhin keine Berechtigungen anfordern oder `FileStorage` nutzen (siehe [Weltberechtigungen](/wasm/world-permissions/#props-and-avatars)). Dasselbe Verhalten gilt für das Erstellen von Objekten (`Instantiate`, `AddComponent`, `new GameObject()` und ähnliche Aufrufe) und für die Welten vorbehaltenen Unity-Typen wie `Graphics`, `ComputeShader` und `Input`. Alle übrigen Zugriffe auf Unity-Objekte lösen wie oben beschrieben Ausnahmen aus, sodass Avatarskripte auf die Aufrufe in der Tabelle beschränkt bleiben sollten.

Für Avatare gibt es keine Speicher-API, sodass der Zustand nur erhalten bleibt, solange der Avatar geladen ist. `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` und `OnGUI` werden in keinem Skript aufgerufen (die Seite [Ereignisse](/wasm/events/) führt die verfügbaren Ereignisse auf).

## Umsetzung unter den aktuellen Einschränkungen [#working-with-these-limits]

Für Toggles ohne zusätzliche Logik ist kein Skript erforderlich. Unter Advanced Settings des Avatars lassen sich Objekte ein- und ausblenden, wobei das Spiel den Zustand für alle Betrachter synchronisiert.

Für sichtbare Änderungen und Netzwerkfunktionen eignet sich ein Prop, das mit einer Komponente `CVR Attachment` am Avatar getragen wird. Auf jedem Client, der das Prop-Skript ausführt, funktioniert `SetActive` für die untergeordneten Objekte des Props. Mit `WasmUtils.GetOwnerContext()` lässt sich der Spieler erkennen, der das Prop gespawnt hat, und Nachrichten erreichen jede Kopie des Skripts. Das Beispiel [Umschalten von Avatar-Zubehör](/wasm/examples/avatar/accessory-toggle/) setzt dieses Verfahren um.

Ein Skript auf dem Avatar läuft auf jedem Client, der seine Ausführung zulässt. Vorgänge, die nur einmal stattfinden sollen, sollten daher von der oben beschriebenen Prüfung auf den Avatarträger abhängen. Auch auf `CVRInput` sollte nur der Client des Trägers reagieren, da auf dem Client eines Betrachters dessen eigene Eingaben erfasst werden.

## Test im Spiel [#test-it]

Zum Testen wird der Avatar hochgeladen oder über Build & Test im CCK ausschließlich auf dem eigenen Client geladen, anschließend angelegt und das Spiellog wie unter [Spiellogs](/logs/) beschrieben geöffnet. Jeder fehlgeschlagene Aufruf hinterlässt dort einen Eintrag zur Ausnahme. Zur Prüfung aus Sicht der Betrachter wird ein zweiter Client in derselben Instanz benötigt, weil das Skript auf jedem Client separat läuft. Der Client eines befreundeten Spielers führt eine Kopie des Skripts für Betrachter aus. Der Client eines Spielers außerhalb der Freundesliste zeigt das Verhalten für die meisten Betrachter, bei denen mit der Standardeinstellung des Filters Scripts überhaupt keine Skriptkopie vorhanden ist.

## Beispiel zum Umschalten von Avatar-Zubehör [#example-in-this-section]

Das Beispiel [Umschalten von Avatar-Zubehör](/wasm/examples/avatar/accessory-toggle/) zeigt zwei Möglichkeiten für den aktuellen Spiel-Build. Ein Toggle unter Advanced Settings kommt ohne Skript aus. Bei der zweiten Variante synchronisiert ein am Avatar befestigtes Prop die Auswahl für Betrachter, bei denen sein Skript läuft.

## Verwandte Themen [#related]

Die Seite [Berechtigungen](/wasm/permissions/) erläutert das Zugriffsmodell, [Netzwerk](/wasm/networking/) den Nachrichtenaustausch zwischen Clients und [CVR Input](/wasm/api/cvr-input/) die Regeln für Lese- und Schreibzugriffe auf Eingaben.
