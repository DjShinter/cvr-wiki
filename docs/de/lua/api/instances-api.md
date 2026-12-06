---
title: "InstancesAPI"
description: "Die globale Variable InstancesAPI liefert Ping und Verbindungsstatus sowie Angaben zur aktuellen Instanz, darunter ID, Name, Privatsphäre und das Kennzeichen für die Heimatinstanz."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Mit `InstancesAPI` lassen sich Ping und Verbindungsstatus sowie ID, Name und Privatsphäre der Instanz abfragen, mit der der lokale Spieler verbunden ist. Die API gibt außerdem an, ob es sich um seine Heimatinstanz handelt. In Verbindung mit den [Instanzereignissen](./events#instances-events) kann das Skript auf Änderungen der Verbindung reagieren.

## Statische Eigenschaften [#static-properties]

| Name | Beschreibung |
| --- | --- |
| `Ping : int` | Ping zum Spielserver |
| `IsConnected : bool` | Gibt an, ob eine Verbindung zwischen dem lokalen Spieler und dem Spielserver besteht. |
| `IsHomeInstance : bool` | Gibt an, ob die aktuelle Instanz die Heimatinstanz des lokalen Spielers ist. |
| `InstanceID : string` | ID der aktuellen Instanz |
| `InstanceName : string` | Name der aktuellen Instanz, bestehend aus Anzeigename und ID |
| `InstancePrivacy : string` | Privatsphäre der Instanz als Zeichenkette mit einem der Werte `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` oder `GroupPublic`. Ist die Privatsphäre unbekannt, lautet der Wert `Invalid`. |
