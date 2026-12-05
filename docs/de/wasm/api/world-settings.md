---
title: Welteinstellungen
description: "Mit CVR.WorldSettings blendest du in einem Weltskript Props oder andere Spieler auf dem lokalen Client aus."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Mit `CVR.WorldSettings` kannst du in einem Weltskript Props oder andere Spieler auf dem lokalen Client ausblenden, etwa für eine geskriptete Szene. Die beiden funktionsfähigen Methoden `SetPropVisibility(bool)` und `SetPlayerVisibility(bool)` ändern jeweils, was der lokale Spieler sieht und tun kann. Beide Methoden sind nur für Weltskripte gebunden. In Prop- und Avatarskripten landen die Aufrufe bei Stubs und bleiben wirkungslos.

## API-Signaturen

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

Im Stub stehen auch `SetPropUsability`, `SetPenVisibility` und `SetPenUsability`. Sie sind auskommentiert und haben keine Hostbindung, daher kannst du sie nicht aufrufen.

## Hostbindungen

| Import (Modul `CVR`) | Besitzer | Geltungsbereich | Aufruf im Spiel |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registriert `WorldSettingsBindings`. `BindProp` überspringt die Registrierung. Deshalb stehen die Methoden nur Weltskripten zur Verfügung. Siehe [API-Referenz](index.md#world-linker-versus-prop-linker).

## Sichtbarkeit von Props

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Laut Dokumentation im Stub kann der lokale Spieler bei ausgeschalteter Sichtbarkeit keine Props spawnen und sieht auch keine Props, die andere spawnen. Bereits gespawnte Props werden deaktiviert, bleiben aber geladen. Das Herunterladen und Instanziieren von Props pausiert.

Die Einstellung gilt lokal für jeden Client. Das Weltskript läuft auf allen Clients. Rufst du die Methode ohne Bedingung auf, gilt die Einstellung für alle in der Instanz, jeweils auf dem eigenen Client.

## Sichtbarkeit anderer Spieler

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Laut Dokumentation im Stub sieht der lokale Spieler bei ausgeschalteter Sichtbarkeit keine anderen Spieler und kann den Sprachchat nicht nutzen. Die anderen Spieler können den lokalen Spieler weiterhin sehen. Props und Stifte sind davon ausgenommen.

## Hinweise

Für beide Einstellungen fehlen Getter und Änderungsereignisse. Speichere deshalb die gesetzten Werte in eigenen Feldern.

Beim Entladen der Welt stellt `WorldLoader` die Sichtbarkeit für beides wieder her. So bleibt keine Einstellung beim Wechsel in die nächste Welt aktiv. In deiner Welt gilt der gesetzte Wert bis zur nächsten Änderung. Setz die Sichtbarkeit wieder auf `true`, sobald deine geskriptete Szene vorbei ist.

## Quelle

| Typ | Aufgabe |
| --- | --- |
| `CVR.WorldSettings` | C#-API und die auskommentierten Methoden. |
| `WasmScripting.WorldSettingsBindings` | Hostbindung im CCK. |
| `WorldSettingsBindings` | Hostbindung im Spiel. |

## Verwandte Seiten

Siehe [CVR-Hostfunktionen](cvr-bindings.md) und [Berechtigungen](../permissions.md).
