---
title: Weltberechtigungen
description: Welche zusätzlichen Berechtigungen ein Weltskript in CVR anfordern kann, etwa für die Benutzer-ID, den Dateispeicher samt Speicherkontingent und HTTP-Domains.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Ein Weltskript darf bestimmte Funktionen erst nutzen, wenn du als Benutzer zustimmst. Über `WorldPermissions.Request(...)` fordert das Skript Zugriff auf deine tatsächliche Benutzer-ID, auf den Dateispeicher samt Speicherkontingent, auf Rohdateien oder auf eine Liste von HTTPS-Domains an. Die Anfrage prüfst du auf einer Berechtigungsseite. Das Spiel speichert deine Auswahl pro Welt in `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` unter den lokalen Anwendungsdaten. Die API steht nur im Welt-Linker zur Verfügung.

## Verfügbare Berechtigungen

Auf der Gastseite liegen die Berechtigungen in `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`), auf der Hostseite in `WasmWorldPermissions`.

| Feld | Standardwert im Gast | Auswirkung |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Ohne diese Berechtigung gibt `Player.GetUserId()` den Wert `Guid.Empty` als Zeichenkette zurück. `GetUsername()` funktioniert unabhängig davon. |
| `FileStorageApiAllowed` | `false` | Ohne diese Berechtigung löst jeder Aufruf von `FileStorage` eine Ausnahme aus. |
| `FileStorageReadRawFiles` | `false` | Beim Lesen kann das Skript auf Rohdateien zurückgreifen, die du im Ordner `LocalStorage` der Welt abgelegt hast. Im aktuellen Spielbuild ist die Berechtigung auch nötig, um eine neue Datei anzulegen. Siehe [Dateispeicher](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Speicherkontingent in Byte. |
| `HttpApiAllowed` | `false` | Das Spiel speichert den Wert und gibt ihn per Broadcast weiter. Eine HTTP-Hostbindung fehlt in diesem Build. |
| `HttpAllowedDomains` | keine | Jeder Eintrag muss mit `https://` beginnen. Andernfalls löst die Anfrage eine Ausnahme mit der Meldung "only https protocol is allowed in http api" aus. |

Der Host hat eigene Startwerte. Liegt für eine Welt noch keine gespeicherte Datei vor, verwendet er ein neues `WasmWorldPermissions`. Darin sind alle Flags deaktiviert und das Speicherkontingent beträgt 0, bis du eine Anfrage bestätigst.

## Ablauf einer Anfrage

1. Wenn `CVRGameEventSystem.World.OnWorldLoad` für eine von Benutzern erstellte Welt ausgelöst wird, lädt `WorldPermissionsManager` die Datei `WasmPermissions.json` oder verwendet die leeren Standardwerte. Der Manager löst `OnPermissionsChanged` aus und setzt das Flag zurück, das die Anfrage auf einmal pro Sitzung begrenzt. Welt-VMs mit `OnWorldPermissionsChanged` erhalten den aktuellen Stand.
2. Das Skript ruft `WorldPermissions.Request(permissions)` auf. Dahinter steht die Hostfunktion `WorldPermissions_fn_Request_1(structPtr)` im Modul `CVR`, die nur im Welt-Linker gebunden ist. Die Funktion liest einen `WorldPermissionsMarshalStruct` aus dem Gastspeicher und wandelt ihn um.
3. `RequestNewPermissions` öffnet die Berechtigungsseite nur, wenn in dieser Sitzung noch keine Anfrage angezeigt wurde und die angeforderten Berechtigungen von den aktuellen abweichen (`IsContentsSame`). Eine Welt kann die Seite daher höchstens einmal pro Ladevorgang öffnen.
4. Auf der `WasmPermissionsPage` siehst du für jedes Flag einen Schalter, einen Schieberegler für das Speicherkontingent und die angeforderten Domains als schreibgeschützten Text. Ein Button öffnet den Speicherordner. Mit „Apply“ übernimmst du die Auswahl.
5. Sobald du „Apply“ wählst, schreibt `AcceptPermissions` die Datei `WasmPermissions.json`. Gelten die gespeicherten Einstellungen für die gerade geladene Welt, löst die Methode `OnPermissionsChanged` aus und ersetzt `CurrentPermissions`.
6. Die VM ruft den Gastexport `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` auf. Der Gast stellt das Ereignis jedem Behaviour zu, das `OnWorldPermissionsChanged` definiert. Nur Welt-VMs abonnieren das Ereignis.

## Schieberegler für das Speicherkontingent

Der Schieberegler in `WasmPermissionsPage` rastet auf einer von 46 Stufen zwischen 1 KB und 16 GB (`17179869184` Byte) ein.

## Dateien auf der Festplatte

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` ist die ID der veröffentlichten Welt. Unter [Dateispeicher](file-storage.md) findest du den Aufbau des Speichers.

## Zusammenspiel mit Zugriffsprüfungen

Weltberechtigungen gelten zusätzlich zur Trennung der Linker und zu den Prüfungen von Besitzer und Geltungsbereich unter [Berechtigungen](permissions.md). Props und Avatare verwenden den Prop-Linker, dem sämtliche `FileStorage`-Funktionen fehlen. Weltberechtigungen können ihnen daher keinen Dateispeicher freigeben.

## Aktuelle Berechtigungen auslesen

In der Gast-API liest du die aktuellen Berechtigungen über `WorldPermissions.CurrentPermissions` aus. Fordere sie einmal an und reagiere in `OnWorldPermissionsChanged`. Das Ereignis wird bereits beim Laden einmal mit dem gespeicherten Stand ausgelöst.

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

## Quelle

| Typ | Aufgabe |
|------|------|
| `WasmWorldPermissions` | Berechtigungen auf der Hostseite. |
| `WorldPermissionsManager` | Lädt und speichert Berechtigungen und zeigt höchstens eine Anfrage pro Sitzung an. |
| `WorldPermissionsBindings` | Stellt `WorldPermissions_fn_Request_1` bereit. |
| `WorldPermissionsMarshalStruct` | Struct für die Übergabe zwischen Gast und Host, prüft auf `https://`. |
| `WasmPermissionsPage` | Berechtigungsseite und Stufen des Schiebereglers. |
| `WasmScripting.WorldPermissions` | Gast-API. |

## Weiterführende Seiten

Unter [Berechtigungen](permissions.md) findest du die Zugriffsprüfungen, die immer gelten. [Dateispeicher](file-storage.md) beschreibt die API, die du mit diesen Berechtigungen freigibst. Für [Netzwerkfunktionen](networking.md) innerhalb der Instanz brauchst du keine Weltberechtigung.
