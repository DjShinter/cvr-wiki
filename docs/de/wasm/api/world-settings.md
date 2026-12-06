---
title: Welteinstellungen
description: "Mit CVR.WorldSettings lassen sich Props oder andere Spieler per Weltskript auf dem lokalen Client ausblenden."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Mit `CVR.WorldSettings` lassen sich Props oder andere Spieler für den lokalen Spieler ausblenden, etwa während einer per Skript gesteuerten Szene. Die beiden verfügbaren Methoden `SetPropVisibility(bool)` und `SetPlayerVisibility(bool)` beeinflussen jeweils, was der lokale Spieler sieht und welche Aktionen ihm möglich sind. Die Bindungen stehen nur Weltskripten zur Verfügung. In Prop- und Avatarskripten sind die Importe durch Stubs belegt, sodass die Aufrufe dort wirkungslos bleiben.

## API-Signaturen [#shape]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

Die im Stub ebenfalls aufgeführten Methoden `SetPropUsability`, `SetPenVisibility` und `SetPenUsability` sind auskommentiert und haben keine Hostbindung. Sie lassen sich daher nicht aufrufen.

## Hostbindungen [#host-bindings]

| Import (Modul `CVR`) | Besitzer | Geltungsbereich | Aufruf im Spiel |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Die Methoden sind auf Weltskripte beschränkt, weil `BindingManager.BindWorld` die Klasse `WorldSettingsBindings` registriert und dieser Schritt bei `BindProp` entfällt. Die Unterschiede zwischen den Linkern sind in der [API-Referenz](index.md#world-linker-versus-prop-linker) beschrieben.

## Sichtbarkeit von Props [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Laut Dokumentation im Stub kann der lokale Spieler bei ausgeschalteter Sichtbarkeit weder selbst Props spawnen noch die Props sehen, die andere Spieler spawnen. Bereits gespawnte Props bleiben geladen, werden jedoch deaktiviert. Solange die Sichtbarkeit ausgeschaltet ist, werden keine Props heruntergeladen oder instanziiert.

Die Einstellung gilt jeweils nur auf dem Client, auf dem die Methode aufgerufen wird. Da das Weltskript auf allen Clients läuft, wirkt sich ein Aufruf ohne Bedingung dennoch auf alle Spieler in der Instanz aus, jeweils auf ihrem eigenen Client.

## Sichtbarkeit anderer Spieler [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Laut Dokumentation im Stub sieht der lokale Spieler bei ausgeschalteter Sichtbarkeit keine anderen Spieler und kann sich nicht per Sprachchat verständigen. Für die anderen Spieler bleibt er weiterhin sichtbar. Die Einstellung hat keine Auswirkungen auf Props und Stifte.

## Hinweise [#notes]

Da es für beide Einstellungen weder Getter noch Änderungsereignisse gibt, sollten die gesetzten Werte in eigenen Feldern festgehalten werden.

Beim Entladen der Welt stellt `WorldLoader` die Sichtbarkeit von Props und anderen Spielern wieder her, sodass die Einstellungen nicht in die nächste Welt übernommen werden. Innerhalb der Welt bleibt der gesetzte Wert bis zur nächsten Änderung gültig. Sobald die per Skript gesteuerte Szene endet, sollte die Sichtbarkeit daher wieder auf `true` gesetzt werden.

## Quelle [#source]

| Typ | Aufgabe |
| --- | --- |
| `CVR.WorldSettings` | C#-API einschließlich der auskommentierten Methoden |
| `WasmScripting.WorldSettingsBindings` | Hostbindung im CCK |
| `WorldSettingsBindings` | Hostbindung im Spiel |

## Verwandte Themen [#related]

Weitere Informationen zu den Importen und zum Zugriff bieten [CVR-Hostfunktionen](cvr-bindings.md) und [Berechtigungen](../permissions.md).
