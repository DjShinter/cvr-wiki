---
title: "AAS-Synchronisierung und Profile"
description: "Welche Animator-Parameter Advanced Avatar Settings synchronisiert, wie das Budget von 3200 Bit und das Synchronisierungslayout funktionieren, welche Namen AAS-Menüeinträge erwarten und welche Werte in Profilen landen."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Über Advanced Avatar Settings (AAS) gelangen deine eigenen Animator-Parameter zu anderen Spielern. Dafür muss AAS auf deinem Avatar aktiviert sein. Alle synchronisierten Parameter teilen sich ein Budget von 3200 Bit. Jeder Float- oder Int-Wert belegt 32 Bit, jede Gruppe von bis zu acht Bool-Werten belegt 8 Bit. Was nicht mehr ins Budget passt, bleibt lokal. Menüeinträge für Farben und Joysticks brauchen Parameternamen mit Endungen (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Ein Profil speichert nur Parameter, die zu einem Menüeintrag gehören.

## Welche Parameter synchronisiert werden

Beim Laden des Avatars läuft `AvatarAnimatorManager.CreateParameterDefinition` einmal pro Animator-Parameter. Damit ein Parameter ins Synchronisierungslayout aufgenommen wird, müssen alle Bedingungen erfüllt sein. Advanced Avatar Settings sind am `CVRAvatar` aktiviert (`avatarUsesAdvancedSettings`), der Name ist gültig und beginnt nicht mit `#`, der Typ ist kein `Trigger`, der Parameter ist weder ein [Kernparameter](/avatars/animator-parameters/) noch durch eine Animationskurve gesteuert und er passt noch ins Budget.

Für die Synchronisierung spielt das AAS-Menü keine Rolle. Jeder passende Parameter im Controller zählt. So belegen auch alte Parameter, die du gar nicht mehr verwendest, einen Teil des Budgets. Sind Advanced Avatar Settings auf dem Avatar deaktiviert, bleiben alle eigenen Parameter lokal.

## Bitbudget

`AvatarDefinitions` legt die Grenzen fest.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertyp | Bedarf |
| --- | --- |
| `Float` | 32 Bit |
| `Int` | 32 Bit |
| `Bool` | 8 Bit für den ersten Bool-Wert jeder Achtergruppe, `0` für die nächsten sieben |
| `Trigger` | 0 (immer lokal) |

Das Spiel prüft die Parameter nacheinander in der Reihenfolge des Controllers. Würde ein Parameter die Grenze von 3200 Bit überschreiten, überspringt ihn das Spiel und der Parameter bleibt lokal. Spätere Parameter mit geringerem Bitbedarf können noch hineinpassen, etwa ein Bool-Wert, der in ein bereits belegtes Byte passt. Beim Überspringen gibt es keine Warnung. Lass deshalb etwas Puffer.

## Synchronisierungslayout

Nach der Einrichtung sortiert das Spiel die synchronisierten Parameter nach Typ. Zuerst kommen Floats, dann Ints und zuletzt Bools. Das Spiel weist jedem Parameter einen Synchronisierungsindex zu und packt die Standardwerte in die Nutzdaten. Aus den Namen und Typen bildet es außerdem einen Layout-Hash. So können empfangende Clients prüfen, ob sie für denselben Avatar dasselbe Layout erstellt haben.

Sobald der Client des Spielers einen synchronisierten Parameter schreibt, aktualisiert er die Nutzdaten und markiert den Eintrag als geändert. Er verschickt entweder die vollständigen Nutzdaten mit dem Layout-Hash oder ein Delta, das nur die geänderten Einträge mit ihren Indizes enthält. Der empfangende Client übernimmt vollständige Nutzdaten nur bei übereinstimmendem Layout-Hash und gleicher Größe. Deltas wendet er Eintrag für Eintrag an. Avatar-Kopien auf anderen Clients senden keine Änderungen zurück.

:::note[Coming in public-nightly]
Seit Build 27128313 (2026-12-03) bleibt die Kopie eines Avatars auf dem empfangenden Client inaktiv und wird erst eingerichtet, wenn die erste Pose und die Einstellungen des Spielers vorliegen. Zuvor wurde der Avatar zuerst aktiviert und dann wieder ausgeblendet. Treffen während der Wartezeit vollständige Nutzdaten ein, hält der Client sie bis zur Einrichtung zurück. Er prüft sie, bevor das Spiel meldet, dass die Avatar-Kopie geladen ist, und übernimmt sie nur, wenn Layout-Hash und Größe übereinstimmen. Der Avatar wird vor der Einrichtung aktiviert. Daher laufen `Awake` und `OnEnable` seiner Komponenten und Skripte, bevor die Werte übernommen werden. Die Meldung, dass der Avatar geladen ist, erfolgt auch dann, wenn die Nutzdaten verworfen wurden.
:::

## AAS-Menüeinträge und Parameternamen

Bei der Einrichtung liest das Spiel jeden `CVRAdvancedSettingsEntry`. Anhand seines `machineName` hält es fest, welche Animator-Parameter der Eintrag steuert.

| Eintragstyp | Animator-Parameter |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Alle anderen (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Für eine Farbauswahl namens `HairColor` braucht dein Controller also die Float-Parameter `HairColor-r`, `HairColor-g` und `HairColor-b`. Ein einzelner Parameter namens `HairColor` erhält von der Farbauswahl keinen Wert.

Wenn ein Menüeintrag einen Parameter anspricht, markiert ihn das Spiel als `IsAAS`. Dadurch kommt er für Profile infrage.

## Profile

`GetAdditionalSettingsCurrent()` sammelt alle Parameter, für die `CanSaveToProfile` wahr ist.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Ein Profil speichert nur gültige Parameter, die zu einem AAS-Menüeintrag gehören, keine Kernparameter sind und von keiner Animationskurve gesteuert werden. Steuerst du einen Parameter ausschließlich über Skripte, Driver oder OSC, wird er bei ausreichendem Budget weiterhin synchronisiert. In einem Profil wird er aber nie gespeichert.

Beim Laden eines Profils ruft `ApplyAdvancedSettingsFileProfile(values)` für jeden gespeicherten Wert `SetParameter` auf und meldet den neuen Wert mit `SendAdvancedAvatarUpdate(name, value, markChange: false)` an das Menü. `ApplyDefaultAASProfile()` übernimmt auf dieselbe Weise die Standardwerte des Avatars.

## Einen Avatar untersuchen

Wenn du ein Tool oder einen Mod schreibst, kannst du über `AvatarAnimatorManager` zwei schreibgeschützte Werte abfragen.

| Eigenschaft | Bedeutung |
| --- | --- |
| `SyncedParameterCount` | Anzahl der Parameter im Synchronisierungslayout. |
| `AasLayoutHash` | Hash des Synchronisierungslayouts. Zwei Clients sollten für denselben Avatar denselben Wert liefern. |

In älteren Builds gab es Zähler für die einzelnen Typen (`AASBitUsage`, `AASSyncedFloatCount` und ähnliche) und ein gemeinsames Änderungsflag. Diese gibt es inzwischen nicht mehr.
