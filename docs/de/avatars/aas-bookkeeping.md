---
title: "AAS-Synchronisierung und Profile"
description: "Synchronisierung eigener Animator-Parameter über Advanced Avatar Settings mit einem Budget von 3200 Bit, Aufbau der Nutzdaten, Namensregeln für AAS-Menüeinträge und Speicherung in Profilen."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

Eigene Animator-Parameter werden nur dann an andere Spieler übertragen, wenn am Avatar die Advanced Avatar Settings (AAS) aktiviert sind. Für die Synchronisierung stehen insgesamt 3200 Bit zur Verfügung, von denen jeder Float- oder Int-Wert 32 Bit und jede Gruppe aus bis zu acht Bool-Werten 8 Bit belegt. Parameter, die nicht mehr ins Budget passen, bleiben lokal. Für Farb- und Joystick-Einträge im AAS-Menü sind Namenssuffixe vorgesehen (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), und in Profilen lassen sich nur Parameter speichern, die einem Menüeintrag zugeordnet sind.

## Voraussetzungen für die Synchronisierung [#which-parameters-sync]

Beim Laden des Avatars wird `AvatarAnimatorManager.CreateParameterDefinition` für jeden Animator-Parameter einmal aufgerufen. Für die Aufnahme ins Synchronisierungslayout müssen die Advanced Avatar Settings am `CVRAvatar` aktiviert sein (`avatarUsesAdvancedSettings`), und der Parameter muss einen gültigen Namen haben, der nicht mit `#` beginnt. Er darf weder vom Typ `Trigger` noch ein [Kernparameter](/avatars/animator-parameters/) sein, von keiner Animationskurve gesteuert werden und muss ins verbleibende Bitbudget passen.

Da die Synchronisierung unabhängig vom AAS-Menü alle geeigneten Parameter im Animator Controller berücksichtigt, belegen auch ungenutzte Parameter weiterhin einen Teil des Bitbudgets. Sind die Advanced Avatar Settings am Avatar deaktiviert, bleiben sämtliche eigenen Parameter lokal.

## Bitbudget [#bit-budget]

Die Grenzen für das Bitbudget sind in `AvatarDefinitions` festgelegt.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametertyp | Bitbedarf |
| --- | --- |
| `Float` | 32 Bit |
| `Int` | 32 Bit |
| `Bool` | 8 Bit für den ersten Bool-Wert einer Achtergruppe, `0` für die übrigen sieben |
| `Trigger` | 0 Bit (nur lokal) |

Das Spiel prüft jeden Parameter einzeln in der Reihenfolge des Animator Controllers. Würde ein Parameter die Grenze von 3200 Bit überschreiten, wird er übersprungen und bleibt lokal, während nachfolgende Parameter mit geringerem Bitbedarf noch aufgenommen werden können, etwa ein Bool-Wert, für den in einem bereits angebrochenen Byte Platz ist. Da das Spiel beim Überspringen keine Warnung ausgibt, empfiehlt sich ein Puffer.

## Synchronisierungslayout [#sync-layout]

Nach der Einrichtung ordnet das Spiel die synchronisierten Parameter nach Typ an, zuerst die Floats, dann die Ints und zuletzt die Bools. Es weist jedem Parameter einen Synchronisierungsindex zu, packt die Standardwerte in die Nutzdaten und berechnet aus den Namen und Typen einen Hash des Synchronisierungslayouts. Empfangende Clients können damit prüfen, ob sie für denselben Avatar ein identisches Layout erstellt haben.

Bei jedem Schreibzugriff auf einen synchronisierten Parameter aktualisiert der Client des Avatarträgers die Nutzdaten und markiert den betreffenden Eintrag als geändert. Er sendet entweder die vollständigen Nutzdaten samt Hash des Synchronisierungslayouts oder ein Delta, das nur die geänderten Einträge mit ihren Indizes enthält. Der empfangende Client übernimmt vollständige Nutzdaten nur, wenn Hash und Größe mit seinen eigenen übereinstimmen, und verarbeitet Deltas Eintrag für Eintrag. Von Kopien des Avatars auf anderen Clients werden keine Änderungen zurückgesendet.

Die Kopie eines Avatars auf dem empfangenden Client bleibt inaktiv und wird erst eingerichtet, wenn die erste Pose und die Einstellungen des Avatarträgers vorliegen. Gehen währenddessen vollständige Nutzdaten ein, speichert der Client sie zwischen und prüft sie bei der Einrichtung, bevor das Spiel den Avatar als geladen meldet. Er übernimmt die Daten nur, wenn der Hash des Synchronisierungslayouts und die Größe übereinstimmen. Da der Avatar vor der Einrichtung aktiviert wird, werden `Awake` und `OnEnable` auf seinen Komponenten und Skripten weiterhin vor der Übernahme der Werte ausgeführt. Die Meldung erfolgt auch dann, wenn der Client die Nutzdaten verwirft. Vor 2026.4.0 wurde der Avatar während der Wartezeit aktiviert und anschließend wieder ausgeblendet.

## AAS-Menüeinträge und Parameternamen [#aas-menu-entries-and-parameter-names]

Bei der Einrichtung liest das Spiel jeden `CVRAdvancedSettingsEntry` und ermittelt anhand von `machineName` die Namen der Animator-Parameter, die der jeweilige Eintrag steuert.

| Typ des Menüeintrags | Animator-Parameter |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Übrige Typen (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Für eine Farbauswahl namens `HairColor` müssen im Animator Controller daher die Float-Parameter `HairColor-r`, `HairColor-g` und `HairColor-b` angelegt sein. Ein einzelner Parameter namens `HairColor` wird von dieser Farbauswahl nicht gesetzt.

Das Spiel kennzeichnet die einem Menüeintrag zugeordneten Parameter als `IsAAS`. Diese Kennzeichnung ist Voraussetzung für die Speicherung in Profilen.

## Profile [#profiles]

`GetAdditionalSettingsCurrent()` erfasst alle Parameter, für die `CanSaveToProfile` wahr ist.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Ein Profil speichert nur gültige Parameter, die einem AAS-Menüeintrag zugeordnet sind. Kernparameter und von Animationskurven gesteuerte Parameter sind davon ausgenommen. Ein Parameter, der ausschließlich über Skripte, Driver oder OSC gesetzt wird, kann bei ausreichendem Bitbudget weiterhin synchronisiert werden, wird aber nie in einem Profil gespeichert.

Beim Laden eines Profils setzt `ApplyAdvancedSettingsFileProfile(values)` jeden gespeicherten Wert über `SetParameter` und gibt ihn mit `SendAdvancedAvatarUpdate(name, value, markChange: false)` an das Menü weiter. Auf dieselbe Weise stellt `ApplyDefaultAASProfile()` die Standardwerte des Avatars ein. Das Spiel ruft diese Methode nur bei der Einrichtung des lokalen Avatars auf.

## Abfrage des Synchronisierungslayouts [#inspecting-an-avatar]

Tools und Mods können über `AvatarAnimatorManager` zwei schreibgeschützte Eigenschaften abfragen.

| Eigenschaft | Bedeutung |
| --- | --- |
| `SyncedParameterCount` | Zahl der Parameter im Synchronisierungslayout. |
| `AasLayoutHash` | Hash des Synchronisierungslayouts, der bei zwei Clients für denselben Avatar übereinstimmen sollte. |

Die in älteren Spiel-Builds verfügbaren Zähler für einzelne Typen (`AASBitUsage`, `AASSyncedFloatCount` und ähnliche) sowie das gemeinsame Änderungsflag sind entfallen.
