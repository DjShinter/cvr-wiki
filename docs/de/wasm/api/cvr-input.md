---
title: CVR Input
description: "Mit CVR.CVRInput lassen sich Bewegungs-, Blick- und Tasteneingaben des lokalen Spielers in allen Skripten abfragen und in Weltskripten überschreiben."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Über `CVR.CVRInput` können Skripte in Welten, Props und Avataren die Bewegungs-, Blick-, Interaktions- und Greifeingaben des lokalen Spielers sowie den Tastenzustand abfragen. Neben den aktuellen Werten stehen die Werte des vorigen Frames und die Differenzen zwischen beiden Frames zur Verfügung. Ein Weltskript kann die Eingaben mit den Methoden `Set*` überschreiben. Das Spiel übernimmt die geänderten Werte nur aus der Welt-VM und nur, wenn die Welt `OnInputReady` definiert.

Beim Lesen entstehen keine Kosten für Hostaufrufe, weil der Host in jedem Eingabeframe ein `CVRInputStruct` in den Modulspeicher kopiert und das Skript die Werte direkt dort liest.

## Ablauf der Eingabeverarbeitung [#how-it-works]

Das Spielmodul `CVRInputModuleWasm` erstellt in jedem Frame aus den Werten des Eingabemanagers ein `CVRInputStruct` und löst noch im selben Aufruf von `Update_Interaction` das Ereignis `OnInputReady` aus. Jede `WasmVM` verarbeitet das Ereignis in `CallOnInputReady` nach demselben Ablauf.

1. Beim Einrichten den Gastexport `CVR_Input_GetInputPointer()` einmal von der VM aufrufen lassen, um die Speicheradresse des Eingabezustands zu ermitteln.
2. Solange die VM nicht abgestürzt ist und aktive Behaviours hat, in jedem Eingabeframe das bisherige Struct durch den Host direkt hinter das aktuelle Struct an die Position für den vorigen Frame verschieben und danach das neue Struct schreiben lassen.
3. Sofern die Behaviours der VM `OnInputReady` definieren, den Host `CVR_WasmBehaviour_OnInputReady` für alle aktiven Behaviours aufrufen lassen.
4. Anschließend nur für die Welt-VM (`ScriptContext.RunningInWorld`) das Struct durch den Host auslesen und `CVRInputModuleWasm.Instance.Input` zuweisen lassen. Das Modul überträgt die Werte in den Eingabemanager, damit die geänderten Eingaben die Steuerung des Spielers beeinflussen.

Bei Prop- und Avatar-VMs führt der Host nur die Schritte 1 bis 3 aus, sodass Schreibzugriffe auf den eigenen Speicher beschränkt bleiben und keine Wirkung im Spiel haben. Das Auslesen der Eingaben bleibt in beiden Inhaltstypen möglich. Prop-Skripte können damit Mausklicks erfassen, da `UnityEngine.Input` für Props keine API-Bindung hat und dort immer `0` oder `false` zurückgibt.

## Tastenbelegung [#which-button-is-which]

| Feld und Tastenbit | Desktop (Standardbelegung) | VR-Controller |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Linke Maustaste (Aktion Interact) | Trigger des rechten Controllers |
| `GripRight`, `CVRButton.GripRight` | Rechte Maustaste (Aktion Grab) | Grip des rechten Controllers |
| `InteractLeft`, `GripLeft` | Keiner Maustaste zugeordnet | Trigger und Grip des linken Controllers |

Für die Desktop-Belegung ist `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` zuständig. Das Modul setzt die Felder für Interaktion und Greifen im Eingabemanager anhand der Aktionen `Interact` und `Grab` aus `DesktopControls`, die an `<Mouse>/leftButton` bzw. `<Mouse>/rightButton` gebunden sind. Der gesamte Code dafür liegt in `Assembly-CSharp.dll`. Im Desktop-Modus sind nur die Werte `0` und `1` möglich, während die Werte im VR-Modus analog sind.

Aus `CVRInput` geht weder hervor, ob ein Menü geöffnet ist, noch ob gerade Text eingegeben wird. Ob das Spiel die Werte für Interaktion und Greifen bereits auf null setzt, solange ein Menü den Fokus hat, ist unbestätigt. Wie sich Klicks auf Menüs in einem Prop ausfiltern lassen, beschreibt der [Leitfaden zum Prop-Skripting](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Lesezugriff auf Eingaben [#reading]

```csharp
// Buttons
// WasPressedThisFrame and WasReleasedThisFrame both fire on any change, see Caveats
bool jumpPressed = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);
bool sprinting = CVRInput.GetButtonDown(CVRButton.Sprint);     // held now
bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);  // held last frame

// Analog
Vector3 move  = CVRInput.Movement;
Vector2 look  = CVRInput.Look;
float trigger = CVRInput.InteractRight;   // 0..1
float grip    = CVRInput.GripLeft;        // 0..1

// Previous frame and delta
Vector3 lastMove  = CVRInput.LastMovement;
Vector3 moveDelta = CVRInput.MovementDelta;
```

| Aktueller Wert | Wert des vorigen Frames | Differenz |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Da die Werte aus dem jüngsten Eingabeframe stammen, sind sie in `Update` und in nachfolgenden Ereignissen aktuell.

## Besonderheiten in Modulversion 0.0.86 [#caveats-in-module-0086]

Die Rückgabewerte der Hilfsfunktionen im WASM-Modul 0.0.86 des CCK weichen teilweise von dem ab, was ihre Namen erwarten lassen.

| API-Element | Tatsächlicher Rückgabewert |
| --- | --- |
| `GetButtonDown(b)` | `true` in jedem Frame, in dem die Taste gehalten wird, einschließlich des Frames, in dem sie gedrückt wurde |
| `WasButtonDown(b)` | `true`, wenn die Taste im vorigen Eingabeframe gehalten wurde |
| `WasPressedThisFrame(b)` | `true` bei einem Zustandswechsel im aktuellen Frame, sowohl beim Drücken als auch beim Loslassen |
| `WasReleasedThisFrame(b)` | Derselbe Wert wie bei `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` und die übrigen Differenzen | Wert des vorigen Frames abzüglich des aktuellen Werts, also mit umgekehrtem Vorzeichen gegenüber der üblichen Differenz |

Ob eine Taste gedrückt oder losgelassen wurde, lässt sich am Vergleich der Tastenzustände beider Frames erkennen.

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

Das Spiel verwendet für sein eigenes `CVRButton` dieselben Werte.

## Überschreiben von Eingaben in Weltskripten [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Die Setter ändern das Struct im Gastspeicher. Damit das Spiel diese Änderungen übernimmt, muss das Skript in der Welt-VM laufen und mindestens ein Behaviour der Welt muss `OnInputReady` definieren, da der Host das Struct erst nach dem Ereignisaufruf ausliest.

Auch das Setzen der Werte muss in `OnInputReady` erfolgen, denn vor jedem Ereignisaufruf schreibt der Host die aktuellen Eingaben in das Struct. Änderungen aus `Update` werden damit im nächsten Eingabeframe überschrieben.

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

Das Eingabemodul leitet das Drücken und Loslassen der Tasten für Interaktion und Greifen aus den Zustandswechseln ab. Wird eine Taste für einen Frame auf gedrückt und im nächsten auf losgelassen gesetzt, registriert das Modul beide Eingaben nacheinander.

## OnInputReady [#oninputready]

`void OnInputReady()` ist trotz des Namens kein einmaliges Initialisierungsereignis, denn in jeder VM wird es für jedes Behaviour, das es definiert, einmal pro Eingabeframe aufgerufen. Der Code sollte kurz bleiben, weil das Ereignis während der Eingabeverarbeitung läuft und pro Aufruf demselben Rechenbudget wie andere Ereignisse unterliegt (siehe [Grenzwerte](../limits.md)).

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

Der Host kopiert das Struct in dieser Anordnung in den Gastspeicher und legt unmittelbar dahinter die Kopie für den vorigen Frame ab. Üblicherweise erfolgt der Zugriff auf die Eingabewerte über die Eigenschaften von `CVRInput`.

## Verwandte Themen [#related]

Die Seite [Ereignisse](../events.md) beschreibt `OnInputReady` und dessen Aufruf. Änderungen an der Bewegungsphysik selbst sind über [LocalPlayer.CharacterController](character-controller.md) möglich. Wie die [Übersicht der API-Bindungen](bindings-surface.mdx) zeigt, ist `UnityEngine.Input` nur für Weltskripte gebunden.
