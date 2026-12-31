---
title: CVR Input
description: "CVR.CVRInput liest Bewegungs-, Blick- und Tasteneingaben des lokalen Spielers in Welt-, Prop- und Avatarskripten. Weltskripte können sie überschreiben."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Über `CVR.CVRInput` lassen sich die Eingaben des Spielers am lokalen Computer abfragen: Bewegung, Blickrichtung, Interaktion, Greifen, Springen und Sprinten sowie die entsprechenden Werte des vorigen Eingabeframes. Der Lesezugriff in Welt-, Prop- und Avatarskripten verursacht keinen zusätzlichen Aufwand, da das Spiel die Werte einmal pro Eingabeframe an das Skript übergibt. Weltskripte können die Eingaben auch überschreiben.

## Zuordnung der Eingaben zum Spieler [#whose-input-you-read]

`CVRInput` meldet stets die Eingaben des Spielers am lokalen Computer. Ein Prop- oder Avatarskript läuft auf jedem Client, der das Prop oder den Avatar geladen hat und die Skriptausführung zulässt. Jede Skriptkopie erfasst damit die Eingaben des lokalen Spielers, unabhängig davon, wer das Prop gespawnt hat oder den Avatar trägt. Vor der Verarbeitung der Eingaben lässt sich festlegen, welche Kopie darauf reagieren soll.

| Skript auf | Reaktion nur für | Prüfung |
| --- | --- | --- |
| Einem Prop | Den Spieler, der das Prop gespawnt hat | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| Einem Avatar | Den Avatarträger | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| Einer Welt | Jeden Spieler auf dem eigenen Client | Keine Prüfung erforderlich |

Dieses Prop-Skript zählt nur die Triggerbetätigungen des Spielers, der das Prop gespawnt hat.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public int presses;

    void Update()
    {
        // Every client runs this prop script and reads its own player's input.
        // Count only the spawner's clicks.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        bool held = CVRInput.GetButtonDown(CVRButton.InteractRight);
        bool pressed = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
        if (pressed) presses++;
    }
}
```

## Tastenbelegung [#which-button-is-which]

| Feld und Taste | Desktop | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Linke Maustaste (Interact) | Trigger des rechten Controllers |
| `GripRight`, `CVRButton.GripRight` | Rechte Maustaste (Grab) | Grip des rechten Controllers |
| `InteractLeft`, `GripLeft` | Keiner Maustaste zugeordnet | Trigger und Grip des linken Controllers |
| `CVRButton.Jump` | Leertaste | Tastenbelegung des Controllers für Springen |
| `CVRButton.Sprint` | Umschalttaste | Tastenbelegung des Controllers für Sprinten |
| `Movement` | Bewegungstasten | Stick für Bewegung |
| `Look` | Mausbewegung | Stick für Drehung |

Im Desktop-Modus liefern Interaktion und Greifen die Werte `0` oder `1`, in VR sind analoge Werte von 0 bis 1 möglich. Die Desktop-Spalte zeigt die feste Tastatur- und Mausbelegung des Spiels, die sich im aktuellen Spiel-Build nicht ändern lässt. Bei der Einstellung Always unter Keyboard Sprint Mode bleibt Sprint dauerhaft aktiv, sodass `CVRButton.Sprint` auch ohne gedrückte Umschalttaste als gehalten gemeldet werden kann. Aus `CVRInput` geht weder hervor, ob ein Menü geöffnet ist, noch ob gerade Text eingegeben wird. Der [Leitfaden zum Prop-Skripting](../prop-scripting.md) beschreibt, wie sich Reaktionen auf Klicks verhindern lassen, die einem Menü gelten.

## Lesezugriff auf Eingaben [#reading]

Die Werte stammen aus dem jüngsten Eingabeframe und sind daher in `Update` und nachfolgenden Ereignissen aktuell.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class InputRead : WasmBehaviour
{
    void Update()
    {
        // Buttons (see the caveats below before you use the other helpers)
        bool sprinting    = CVRInput.GetButtonDown(CVRButton.Sprint);    // held now
        bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);    // held last input frame
        bool jumpPressed  = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);

        // Analog values
        Vector3 move  = CVRInput.Movement;
        Vector2 look  = CVRInput.Look;
        float trigger = CVRInput.InteractRight;   // 0..1
        float grip    = CVRInput.GripLeft;        // 0..1

        // Previous input frame
        Vector3 lastMove = CVRInput.LastMovement;
    }
}
```

| Aktueller Wert | Voriger Eingabeframe | Differenz |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Besonderheiten in Modulversion 0.0.86 [#caveats-in-module-0086]

Die Rückgabewerte der Hilfsfunktionen für Tasten und der Differenzen im WASM-Modul 0.0.86 des CCK weichen von dem ab, was ihre Namen erwarten lassen.

| API-Element | Tatsächlicher Rückgabewert |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` während der gesamten Betätigung der Taste, einschließlich des Frames, in dem sie gedrückt wurde |
| `bool WasButtonDown(CVRButton button)` | `true`, wenn die Taste im vorigen Eingabeframe gehalten wurde |
| `bool WasPressedThisFrame(CVRButton button)` | `true` bei einem Zustandswechsel der Taste im aktuellen Frame, sowohl beim Drücken als auch beim Loslassen |
| `bool WasReleasedThisFrame(CVRButton button)` | Derselbe Wert wie bei `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` und die übrigen Differenzen | Voriger Wert abzüglich des aktuellen Werts, also mit umgekehrtem Vorzeichen gegenüber der üblichen Differenz |

Das Drücken und Loslassen einer Taste lässt sich durch den Vergleich der Tastenzustände beider Frames erkennen.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Tasten [#buttons]

```csharp
[Flags]
public enum CVRButton : ulong
{
    Jump          = 1ul << 0,
    Sprint        = 1ul << 1,
    InteractRight = 1ul << 2,
    InteractLeft  = 1ul << 3,
    GripRight     = 1ul << 4,
    GripLeft      = 1ul << 5,
}
```

## Überschreiben von Eingaben in Weltskripten [#overriding-world-scripts]

```csharp
public static void SetButton(CVRButton button, bool state);
public static void SetAllButtons(CVRButton buttons);
public static void SetMovement(Vector3 movement);
public static void SetLook(Vector2 look);
public static void SetInteractRight(float interact);
public static void SetInteractLeft(float interact);
public static void SetGripRight(float grip);
public static void SetGripLeft(float grip);
```

Die gesetzten Werte ersetzen die tatsächlichen Eingaben des Spielers für den jeweiligen Eingabeframe. Dazu gehören Bewegung, Blickrichtung, Springen, Sprinten sowie die Werte für Interaktion und Greifen. Damit dies funktioniert, müssen drei Bedingungen erfüllt sein. Das Skript muss ein Weltskript sein, mindestens ein Behaviour der Welt muss `OnInputReady` definieren und die Werte müssen innerhalb von `OnInputReady` gesetzt werden, da das Spiel vor jedem Aufruf die aktuellen Eingaben schreibt und die geänderten Werte unmittelbar danach übernimmt. In Props und Avataren lassen sich die Setter kompilieren, doch sie ändern lediglich die lokale Kopie der Werte im Skript, ohne die Steuerung im Spiel zu beeinflussen.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class AutoWalk : WasmBehaviour
{
    public bool active;

    void OnInputReady()
    {
        if (!active) return;
        CVRInput.SetMovement(Vector3.forward);
        CVRInput.SetButton(CVRButton.Jump, false);   // block jumping
    }
}
```

Das Spiel erkennt das Drücken und Loslassen der Tasten für Interaktion und Greifen anhand ihrer Zustandswechsel. Wird eine Taste für einen Frame aktiviert und im nächsten deaktiviert, entsteht ein Klick.

## OnInputReady [#oninputready]

`void OnInputReady()` wird in allen Welt-, Prop- und Avatarskripten auf dem Client einmal pro Eingabeframe für jedes aktivierte Behaviour aufgerufen, das dieses Ereignis definiert. Es handelt sich somit um ein regelmäßig ausgelöstes Ereignis. Es läuft während der Eingabeverarbeitung des Spiels und unterliegt demselben Zeitbudget wie andere Ereignisse (siehe [Grenzwerte](../limits.md)), weshalb der Code kurz bleiben sollte.

## CVRInputStruct [#cvrinputstruct]

```csharp
public struct CVRInputStruct
{
    public CVRButton Buttons;
    public Vector3   Move;
    public Vector2   Look;
    public float     InteractRightValue;
    public float     InteractLeftValue;
    public float     GripRightValue;
    public float     GripLeftValue;
}
```

Das Struct beschreibt den Aufbau eines Eingabeframes. Der Zugriff erfolgt üblicherweise über die Eigenschaften von `CVRInput`.

## Verwandte Themen [#related]

Die Seite [Ereignisse](../events.md) beschreibt `OnInputReady` zusammen mit den übrigen Ereignissen. Änderungen an der Bewegungsphysik selbst sind über [LocalPlayer.CharacterController](character-controller.md) möglich. `UnityEngine.Input` funktioniert nur in Weltskripten, siehe [Umfang der UnityEngine-API](unity-surface.md#input).
