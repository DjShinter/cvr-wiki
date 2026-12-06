---
title: Weltberechtigungen
description: Zusätzliche Berechtigungen, die Weltskripte für den Abruf der Benutzer-ID, den Dateispeicher samt Speicherkontingent und für HTTP-Domains anfordern können.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Für bestimmte Zugriffe benötigt ein Weltskript die Zustimmung des Benutzers. Mit `WorldPermissions.Request(...)` kann es beantragen, die tatsächliche Benutzer-ID abzufragen, den Dateispeicher mit einem festgelegten Speicherkontingent zu nutzen, Rohdateien zu lesen oder auf HTTPS-Domains zuzugreifen, die in der Anfrage als Liste angegeben sind. Die Anfrage lässt sich auf einer Berechtigungsseite prüfen, bevor die Auswahl übernommen wird.

Das Spiel speichert die Auswahl für jede Welt in `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` unter den lokalen Anwendungsdaten. Die API ist ausschließlich im Welt-Linker gebunden, sodass Props und Avatare darauf nicht zugreifen können.

## Verfügbare Berechtigungen [#the-permission-set]

Das Weltskript beschreibt den angeforderten Zugriff mit `WasmScripting.WorldPermissions`. Dem Berechtigungssatz `WasmScripting.WorldPermissions` im Gast entspricht `WasmWorldPermissions` auf dem Host.

| Feld | Standardwert im Gast | Auswirkung |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Ohne diese Freigabe gibt `Player.GetUserId()` den Wert `Guid.Empty` als Zeichenkette zurück. `GetUsername()` setzt die Berechtigung nicht voraus. |
| `FileStorageApiAllowed` | `false` | Solange die Berechtigung fehlt, löst jeder Aufruf von `FileStorage` eine Ausnahme aus. |
| `FileStorageReadRawFiles` | `false` | Mit dieser Berechtigung kann das Skript beim Lesen auf Rohdateien zurückgreifen, die der Benutzer im Ordner `LocalStorage` der Welt abgelegt hat. Im aktuellen Spiel-Build wird die Berechtigung auch zum Anlegen neuer Dateien benötigt. Näheres steht unter [Dateispeicher](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Legt das Speicherkontingent in Byte fest. |
| `HttpApiAllowed` | `false` | Das Spiel speichert den Wert und gibt ihn an die abonnierten Welt-VMs weiter. In diesem Build fehlt die HTTP-Hostbindung. |
| `HttpAllowedDomains` | keine | Beginnt ein Eintrag nicht mit `https://`, löst die Anfrage eine Ausnahme mit der Meldung „only https protocol is allowed in http api“ aus. |

Liegt für eine Welt noch keine Berechtigungsdatei vor, verwendet der Host eine neue Instanz von `WasmWorldPermissions` mit eigenen Standardwerten. Bis der Benutzer eine Anfrage übernimmt, sind darin alle Flags deaktiviert und das Speicherkontingent beträgt 0.

## Ablauf einer Berechtigungsanfrage [#request-flow]

1. Beim Laden einer von Benutzern erstellten Welt auf `CVRGameEventSystem.World.OnWorldLoad` reagieren und mit `WorldPermissionsManager` die Datei `WasmPermissions.json` laden oder die leeren Standardwerte verwenden. Anschließend `OnPermissionsChanged` auslösen und das Flag zurücksetzen, das die Anzeige auf eine Anfrage pro Sitzung begrenzt. Welt-VMs, die `OnWorldPermissionsChanged` definieren, erhalten so den aktuellen Stand.
2. Im Skript `WorldPermissions.Request(permissions)` aufrufen. Die zugehörige Hostfunktion `WorldPermissions_fn_Request_1(structPtr)` im Modul `CVR` ist ausschließlich im Welt-Linker gebunden. Sie liest einen `WorldPermissionsMarshalStruct` aus dem Gastspeicher und wandelt ihn um.
3. Die Berechtigungsseite in `RequestNewPermissions` nur öffnen, wenn in dieser Sitzung noch keine Anfrage angezeigt wurde und die angeforderten Berechtigungen vom aktuellen Stand abweichen (`IsContentsSame`). Damit kann eine Welt die Seite höchstens einmal pro Ladevorgang öffnen.
4. Die Anfrage auf der `WasmPermissionsPage` prüfen und die Auswahl mit „Apply“ übernehmen. Die Seite enthält einen Schalter für jedes Flag und einen Schieberegler für das Speicherkontingent. Die angeforderten Domains werden als schreibgeschützter Text angezeigt, und eine Schaltfläche öffnet den Speicherordner.
5. Beim Übernehmen mit „Apply“ über `AcceptPermissions` die Datei `WasmPermissions.json` schreiben. Gehört die Datei zur gerade geladenen Welt, löst die Methode `OnPermissionsChanged` aus und ersetzt `CurrentPermissions`.
6. Aus der VM den Gastexport `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` aufrufen. Der Gast stellt das Ereignis allen Behaviours zu, die `OnWorldPermissionsChanged` definieren. Das Ereignis wird ausschließlich von Welt-VMs abonniert.

## Schieberegler für das Speicherkontingent [#storage-slider]

Der Schieberegler in `WasmPermissionsPage` rastet auf 46 festen Stufen ein, die von 1 KB bis 16 GB (`17179869184` Byte) reichen.

## Speicherorte auf dem Datenträger [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` steht für die ID der veröffentlichten Welt. Der Aufbau des Speichers ist unter [Dateispeicher](file-storage.md) beschrieben.

## Zusammenspiel mit Zugriffsprüfungen [#relation-to-access-checks]

Weltberechtigungen ergänzen die Trennung der Linker und die unter [Berechtigungen](permissions.md) beschriebenen Prüfungen von Besitzer und Geltungsbereich. Da der Prop-Linker für Props und Avatare keine `FileStorage`-Funktionen enthält, lässt sich der Dateispeicher für diese Inhaltstypen auch über Weltberechtigungen nicht freigeben.

## Aktueller Berechtigungsstand [#reading-the-current-state]

Der aktuelle Berechtigungssatz lässt sich in der Gast-API über `WorldPermissions.CurrentPermissions` abfragen. Üblicherweise fordert das Skript die Berechtigungen einmal an und verarbeitet das Ergebnis in `OnWorldPermissionsChanged`. Das Ereignis wird bereits beim Laden einmal mit dem gespeicherten Stand ausgelöst.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Beteiligte Typen [#source]

| Typ | Aufgabe |
|------|------|
| `WasmWorldPermissions` | Enthält den Berechtigungssatz auf der Hostseite. |
| `WorldPermissionsManager` | Lädt und speichert Berechtigungen und zeigt höchstens eine Anfrage pro Sitzung an. |
| `WorldPermissionsBindings` | Bindet die Hostfunktion `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Dient als Struct für die Übergabe zwischen Gast und Host und prüft das Präfix `https://`. |
| `WasmPermissionsPage` | Stellt die Berechtigungsseite und die Stufen des Schiebereglers bereit. |
| `WasmScripting.WorldPermissions` | Stellt die Berechtigungen in der Gast-API bereit. |

## Verwandte Themen [#related]

Unter [Berechtigungen](permissions.md) sind die Zugriffsprüfungen beschrieben, die unabhängig von Weltberechtigungen gelten. [Dateispeicher](file-storage.md) behandelt die API, die sich über diese Berechtigungen freigeben lässt. [Netzwerkfunktionen](networking.md) innerhalb der Instanz setzen keine Weltberechtigung voraus.
