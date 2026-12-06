---
title: "Lua-Beispielskripte"
description: "Vollständige Beispielskripte für die Arbeit mit Lua in ChilloutVR."
tags: [lua, example]
sourceHash: "b6f1a29fc7b7"
---

Die Beispiele bestehen aus vollständigen Skripten, die sich in eine `CVRLuaClientBehaviour`-Komponente einfügen lassen. Da jedes Skript für einen bestimmten Inhaltstyp (Prop, Avatar oder Welt) geschrieben wurde, sind vor der Verwendung in einem anderen Inhaltstyp die Hinweise auf der jeweiligen Seite zu beachten.

| Beispiel | Beschreibung |
|---------|--------------|
| [Wirbelwürfel](/lua/examples/funny-cube/) | Dreht ein Prop um eine zufällig gewählte Achse und ändert seine Position. |
| [Deaktivierung eines GameObjects in der Heimatinstanz](/lua/examples/instances-disable-go-in-home/) | Deaktiviert ein GameObject in der Heimatinstanz des Spielers. |
| [Teleportation aus dem Wasser](/lua/examples/player-teleport-away-from-water/) | Teleportiert den Spieler aus dem Wasser, sobald er vollständig eingetaucht ist. |
| [Aufwärtsschub per Daumengeste](/lua/examples/player-thumbs-up-launch/) | Schleudert den Spieler nach oben, sobald er mit beiden Händen die Geste „Daumen hoch“ ausführt. |
| [Raycast ab der Blickposition](/lua/examples/viewpoint-raycast/) | Verwendet die Blickposition des Spielers als Ausgangspunkt für einen Raycast. |
| [Spielerprofil und Avatarbild](/lua/examples/player-profile-picture/) | Zeigt Profil- und Avatarbilder an. |
| [Dauerhafte Speicherung](/lua/examples/persistence/) | Speichert Daten auf dem Rechner des Benutzers und lädt sie von dort. |
| [Mesh-Erstellung zur Laufzeit (Wackelwürfel)](/lua/examples/runtime-mesh-gen/) | Baut ein Mesh in einer Welt auf und animiert es. |
| [Benutzerdefinierte Ereignisse für Skripte](/lua/examples/sending-events-to-a-script/) | Ruft eine Funktion eines anderen Skripts auf. |
