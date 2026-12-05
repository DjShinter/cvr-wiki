---
title: CVR Input
description: "Binabasa ng CVR.CVRInput ang galaw, direksiyon ng tingin at state ng mga button ng lokal na manlalaro sa anumang script. Puwede ring i-override ng world script ang input."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Gamitin ang `CVR.CVRInput` para basahin ang ginagawa ng lokal na manlalaro sa mga control. Makukuha mo ang galaw, direksiyon ng tingin, input para sa Interact at Grip, at state ng mga button, pati ang mga value sa nakaraang frame at mga delta. Puwede kang magbasa nito sa world, prop at avatar. Puwede ring i-override ng world script ang input gamit ang mga method na `Set*` mula sa world VM, basta may `OnInputReady` ang world.

Kinokopya ng host ang isang `CVRInputStruct` sa memory ng module mo sa bawat input frame. Direktang binabasa ng script ang kopyang iyon kaya walang tawag sa host function.

## Paano ito gumagana

Sa bawat frame, bumubuo ang `CVRInputModuleWasm` ng laro ng `CVRInputStruct` mula sa input manager sa loob ng `Update_Interaction`. Pagkatapos, tina-trigger nito ang `OnInputReady`. Hinahawakan ito ng bawat `WasmVM` sa `CallOnInputReady`.

1. Sa setup, isang beses na tinatawag ng VM ang guest export na `CVR_Input_GetInputPointer()` para mahanap kung saan nakalagay ang input state ng guest.
2. Sa bawat input frame, kung hindi nag-crash ang VM at may mga aktibong behaviour ito, inililipat ng host ang lumang struct sa slot na "last" na kasunod mismo ng kasalukuyang struct. Saka nito isinusulat ang bagong struct.
3. Kung may `OnInputReady` sa mga behaviour ng VM, tinatawag ng host ang `CVR_WasmBehaviour_OnInputReady` para sa lahat ng aktibong behaviour.
4. Pagkatapos ng tawag, binabasa ulit ng host ang struct mula sa world VM lang (`ScriptContext.RunningInWorld`) at ina-assign ito sa `CVRInputModuleWasm.Instance.Input`. Isinusulat ng module ang mga value sa input manager para ang mga override mo ang masunod sa pagkontrol sa manlalaro.

Hanggang hakbang 3 lang ang mga VM ng prop at avatar. Anumang isulat nila ay hanggang sa sarili nilang memory lang. Puwede pa ring magbasa ng input. Ito ang paraan para mabasa ng prop script ang mga click dahil walang binding ang `UnityEngine.Input` sa prop at laging `0` o `false` ang ibinabalik nito roon.

## Katumbas ng bawat button

| Field at bit ng button | Desktop (mga default na binding) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Kaliwang button ng mouse (Interact) | Trigger ng kanang controller |
| `GripRight`, `CVRButton.GripRight` | Kanang button ng mouse (Grab) | Grip ng kanang controller |
| `InteractLeft`, `GripLeft` | Walang katumbas sa mouse | Trigger at grip ng kaliwang controller |

Galing ang desktop mapping sa `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`. Pinupunan nito ang mga field para sa Interact at Grip sa input manager mula sa mga action na `Interact` at `Grab` ng `DesktopControls` (naka-bind sa `<Mouse>/leftButton` at `<Mouse>/rightButton`). Nasa `Assembly-CSharp.dll` ang lahat ng ito. Sa desktop, `0` o `1` ang mga value. Sa VR, analog ang mga ito.

Walang state ang `CVRInput` para sa bukas na menu o sa pagta-type. Hindi pa kumpirmado kung ginagawang zero ng laro ang input para sa Interact at Grip kapag nasa menu ang focus. Kung kailangan ng prop na balewalain ang mga click na para sa menu, tingnan ang [Gabay sa Pag-script ng Prop](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Pagbasa ng input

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

| Kasalukuyan | Nakaraang frame | Delta |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Galing ang mga value sa pinakahuling input frame, kaya bago na ang mga ito pagdating sa `Update` at sa mga kasunod na event.

## Mga dapat bantayan sa module 0.0.86

Iba ang ginagawa ng mga helper sa CCK WASM module 0.0.86 sa ipinahihiwatig ng mga pangalan nila. Makikita sa table ang aktuwal nilang ibinabalik.

| Miyembro | Aktuwal na ibinabalik |
| --- | --- |
| `GetButtonDown(b)` | `true` sa bawat frame na nakapindot ang button, kasama ang frame na pinindot ito |
| `WasButtonDown(b)` | `true` kung nakapindot ang button sa nakaraang input frame |
| `WasPressedThisFrame(b)` | `true` kapag nagbago ang state ng button sa frame na ito, pinindot man o binitiwan |
| `WasReleasedThisFrame(b)` | Parehong value ng `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` at iba pang delta | Value sa nakaraang frame na binawasan ng value sa kasalukuyang frame, kaya baligtad ang sign kumpara sa karaniwang delta |

Para malaman kung kailan pinindot o binitiwan ang button, ikumpara kung nakapindot ito sa dalawang frame.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Mga button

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

Pareho ang mga value sa sariling `CVRButton` ng laro.

## Pag-override ng input (mga world script)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Nagsusulat ang mga setter sa struct sa guest memory. Para magamit ng laro ang mga isinulat mo, dapat tumakbo ang script sa world VM at may `OnInputReady` sa kahit isang behaviour ng world. Doon lang binabasa ulit ng host ang struct pagkatapos i-dispatch ang event.

Itakda ang mga value sa loob mismo ng `OnInputReady`. Pinapalitan ng host ang laman ng struct ng bagong input bago i-dispatch ang event, kaya mawawala sa susunod na input frame ang anumang itinakda mo sa `Update`.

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

Tinitingnan ng input module kung kailan lumilipat sa nakapindot o nakabitaw na state ang mga button na Interact at Grip. Kung itatakda mong nakapindot ang button sa isang frame at nakabitaw sa susunod, mabibilang iyon bilang isang pagpindot at isang pagbitaw.

## OnInputReady

Paulit-ulit na tumatakbo ang `void OnInputReady()`, isang beses sa bawat input frame para sa bawat behaviour na may ganitong method, sa lahat ng VM. Panatilihing maikli ang code mo rito. Tumatakbo ito sa loob ng input update at pareho ang compute budget sa bawat tawag gaya ng ibang event (tingnan ang [Mga Limitasyon](../limits.md)).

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

Ito ang layout na kinokopya ng host sa guest memory. Kasunod mismo nito ang kopya mula sa nakaraang frame. Karaniwan, sa mga property ng `CVRInput` ka magbabasa.

## Mga kaugnay na page

Tinalakay sa [Mga Event](../events.md) ang `OnInputReady` at kung paano ito dini-dispatch. Gamitin ang [LocalPlayer.CharacterController](character-controller.md) kung physics ng paggalaw ang gusto mong baguhin. Makikita sa [Saklaw ng mga Binding](bindings-surface.mdx) na para lang sa mga world script ang binding ng `UnityEngine.Input`.
