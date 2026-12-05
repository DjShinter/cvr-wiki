---
title: CVR-Eingabe
description: "Mit CVR.CVRInput liest du in jedem Skript die Bewegungs-, Blick- und Tasteneingaben des lokalen Spielers. In Weltskripten kannst du sie auch überschreiben."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Mit `CVR.CVRInput` liest dein Skript die Eingaben des lokalen Spielers für Bewegung, Blickrichtung, Interaktion und Greifen sowie den Tastenzustand. Du kannst auch die Werte des vorigen Frames und die Änderungen seitdem abfragen. Das geht in Welten, Props und Avataren. Mit den Methoden `Set*` kann ein Weltskript Eingaben auch überschreiben. Das Spiel übernimmt diese Werte nur aus der Welt-VM und nur, wenn die Welt `OnInputReady` definiert.

Beim Lesen fallen keine Hostaufrufe an. Der Host kopiert in jedem Eingabeframe ein `CVRInputStruct` in den Speicher deines Moduls. Dein Skript liest direkt aus diesem Speicher.

## So funktioniert die Eingabe

Das Spielmodul `CVRInputModuleWasm` befüllt in jedem Frame ein `CVRInputStruct` mit den Werten des Eingabemanagers. Das geschieht in `Update_Interaction`. Danach löst es `OnInputReady` aus. Jede `WasmVM` verarbeitet das Ereignis in `CallOnInputReady`.

1. Beim Einrichten ruft die VM einmal den Gastexport `CVR_Input_GetInputPointer()` auf, um die Speicheradresse des Eingabezustands zu ermitteln.
2. In jedem Eingabeframe verschiebt der Host das bisherige Struct an die Speicherstelle für den vorigen Frame direkt hinter dem aktuellen Struct. Danach schreibt er das neue Struct. Das geschieht nur, wenn die VM nicht abgestürzt ist und aktive Behaviours hat.
3. Wenn die Behaviours der VM `OnInputReady` definieren, ruft der Host `CVR_WasmBehaviour_OnInputReady` für alle aktiven Behaviours auf.
4. Danach liest der Host das Struct nur für die Welt-VM (`ScriptContext.RunningInWorld`) zurück und weist es `CVRInputModuleWasm.Instance.Input` zu. Das Modul schreibt die Werte in den Eingabemanager. So wirken sich deine Eingaben auf die Steuerung des Spielers aus.

Für Prop- und Avatar-VMs führt der Host nur die Schritte 1 bis 3 aus. Was ihre Skripte schreiben, bleibt im eigenen Speicher. Lesen funktioniert weiterhin. So kann ein Prop-Skript Mausklicks erfassen, denn `UnityEngine.Input` ist für Props ungebunden und liefert dort immer `0` oder `false`.

## Welche Taste wofür steht

| Feld und Tastenbit | Desktop (Standardbelegung) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Linke Maustaste (Aktion Interact) | Trigger am rechten Controller |
| `GripRight`, `CVRButton.GripRight` | Rechte Maustaste (Aktion Grab) | Grip am rechten Controller |
| `InteractLeft`, `GripLeft` | Ohne Mausbelegung | Trigger und Grip am linken Controller |

Die Desktop-Belegung stammt aus `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`. Das Modul befüllt die Felder für Interaktion und Greifen im Eingabemanager über die Aktionen `Interact` und `Grab` von `DesktopControls`. Diese sind an `<Mouse>/leftButton` und `<Mouse>/rightButton` gebunden. Der Code liegt in `Assembly-CSharp.dll`. Auf dem Desktop sind die Werte `0` oder `1`. In VR sind sie analog.

`CVRInput` zeigt weder an, ob ein Menü offen ist, noch ob der Spieler gerade tippt. Es ist unklar, ob das Spiel die Werte für Interaktion und Greifen auf null setzt, solange ein Menü den Fokus hat. Wenn dein Prop Klicks auf ein Menü ignorieren soll, sieh im [Leitfaden für Prop-Skripte](../prop-scripting.md#read-clicks-on-desktop-and-in-vr) nach.

## Eingaben lesen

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

| Aktuell | Voriger Frame | Delta |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Die Werte stammen aus dem letzten Eingabeframe und sind in `Update` und in späteren Ereignissen aktuell.

## Besonderheiten in Modulversion 0.0.86 [#caveats-in-module-0086]

Die Namen der Hilfsfunktionen im WASM-Modul 0.0.86 des CCK lassen teilweise ein anderes Verhalten erwarten. Die Tabelle zeigt, was du tatsächlich zurückbekommst.

| Member | Rückgabewert |
| --- | --- |
| `GetButtonDown(b)` | `true` in jedem Frame, in dem die Taste gedrückt ist, auch wenn sie schon vorher gedrückt wurde |
| `WasButtonDown(b)` | `true`, wenn die Taste im vorigen Eingabeframe gedrückt war |
| `WasPressedThisFrame(b)` | `true` bei jeder Zustandsänderung im aktuellen Frame, also beim Drücken und beim Loslassen |
| `WasReleasedThisFrame(b)` | derselbe Wert wie bei `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` und die übrigen Deltas | Wert aus dem vorigen Frame minus aktueller Wert, also mit umgekehrtem Vorzeichen gegenüber dem üblichen Delta |

Vergleiche die Tastenzustände beider Frames, um Drücken und Loslassen zu erkennen.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Tasten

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

Das spielinterne `CVRButton` verwendet dieselben Werte.

## Eingaben überschreiben (Weltskripte)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Die Setter schreiben in das Struct im Gastspeicher. Damit das Spiel die Werte übernimmt, muss dein Skript in der Welt-VM laufen, und mindestens ein Behaviour der Welt muss `OnInputReady` definieren. Erst nach dem Ereignisaufruf liest der Host das Struct zurück.

Setze die Werte in `OnInputReady`. Der Host ersetzt den Inhalt des Structs vor jedem Aufruf durch die neuen Eingaben. Werte, die du in `Update` setzt, gehen deshalb mit dem nächsten Eingabeframe verloren.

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

Das Eingabemodul erkennt das Drücken und Loslassen der Interaktions- und Grifftasten am Zustandswechsel. Wenn du eine Taste für einen Frame auf gedrückt und im nächsten auf losgelassen setzt, erzeugt das Modul beide Eingaben nacheinander.

## OnInputReady

`void OnInputReady()` läuft in jeder VM einmal pro Eingabeframe auf jedem Behaviour, das die Methode definiert. Der Name klingt nach einer einmaligen Initialisierung, doch der Aufruf wiederholt sich in jedem Eingabeframe. Halte den Code kurz. Das Ereignis läuft mitten in der Eingabeverarbeitung und hat pro Aufruf dasselbe Rechenbudget wie andere Ereignisse (siehe [Grenzwerte](../limits.md)).

## CVRInputStruct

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

Der Host kopiert das Struct in diesem Layout in den Gastspeicher. Die Kopie aus dem vorigen Frame liegt direkt dahinter. In der Regel greifst du über die Eigenschaften von `CVRInput` auf die Daten zu.

## Siehe auch

Unter [Ereignisse](../events.md) steht, wann und wie `OnInputReady` aufgerufen wird. Für Änderungen an der Bewegungsphysik verwendest du [LocalPlayer.CharacterController](character-controller.md). Die [Bindungsübersicht](bindings-surface.mdx) zeigt, dass `UnityEngine.Input` nur für Weltskripte gebunden ist.
