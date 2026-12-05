---
title: "InstancesAPI"
description: "Die globale Variable InstancesAPI liefert Ping, Verbindungsstatus, das Kennzeichen für die Heimatinstanz sowie ID, Name und Privatsphäre der aktuellen Instanz."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

Mit `InstancesAPI` fragst du Ping, Verbindungsstatus, ID, Name und Privatsphäre der Instanz ab, mit der du verbunden bist. Du erfährst auch, ob es deine Heimatinstanz ist. Verwende die [Instanzereignisse](./events#instances-events), wenn dein Skript auf Änderungen der Verbindung reagieren soll.

## Statische Eigenschaften

| Name | Beschreibung |
| --- | --- |
| `Ping : int` | Ping zum Spielserver. |
| `IsConnected : bool` | Gibt an, ob der lokale Spieler mit dem Spielserver verbunden ist. |
| `IsHomeInstance : bool` | Gibt an, ob dies die Instanz der Heimatwelt des lokalen Spielers ist. |
| `InstanceID : string` | ID der aktuellen Instanz. |
| `InstanceName : string` | Name der aktuellen Instanz (Anzeigename und ID). |
| `InstancePrivacy : string` | Privatsphäre der Instanz als Zeichenkette. Mögliche Werte sind `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` oder `GroupPublic` (bei unbekannter Privatsphäre `Invalid`). |
