---
title: CVR Input
description: "Sa CVR.CVRInput, mababasa ng anumang script ang galaw, direksiyon ng tingin at state ng mga button ng lokal na manlalaro, at maaari ding i-override ng world script ang input."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Sa `CVR.CVRInput`, mababasa ng mga script sa world, prop at avatar ang input mula sa mga kontrol ng lokal na manlalaro. Kasama rito ang galaw, direksiyon ng tingin, input para sa Interact at Grip, at state ng mga button, pati ang mga value sa nakaraang frame at mga delta. Maaari ding i-override ng world script ang input gamit ang mga method na `Set*`. Ilalapat lamang ng laro ang mga override kung mula ang mga ito sa world VM at may `OnInputReady` ang world.

Sa bawat input frame, kinokopya ng host ang `CVRInputStruct` sa memory ng module. Direkta sa kopyang ito kumukuha ng mga value ang script, kaya walang kailangang tawagin na host function sa pagbasa.

## Daloy ng input sa bawat frame [#how-it-works]

Sa bawat frame, kumukuha ng data mula sa input manager ang `CVRInputModuleWasm` ng laro upang buuin ang `CVRInputStruct` sa loob ng `Update_Interaction`, saka nito tini-trigger ang `OnInputReady`. Ganito pinoproseso ng bawat `WasmVM` ang event sa `CallOnInputReady`.

1. Sa pag-set up ng VM, isang beses lamang nitong tinatawag ang guest export na `CVR_Input_GetInputPointer()` para matukoy kung saan sa memory nakalagay ang state ng input ng guest.
2. Sa bawat input frame, kung hindi nag-crash ang VM at may aktibo itong mga behaviour, inililipat muna ng host ang struct mula sa nakaraang frame sa slot na "last" na kasunod mismo ng kasalukuyang struct, saka nito isinusulat ang bagong struct.
3. Kung may behaviour sa VM na nagde-define ng `OnInputReady`, tinatawag ng host ang `CVR_WasmBehaviour_OnInputReady` para sa lahat ng aktibong behaviour.
4. Pagkatapos ng tawag, sa world VM lamang (`ScriptContext.RunningInWorld`) muling binabasa ng host ang struct at itinatalaga ito sa `CVRInputModuleWasm.Instance.Input`. Isinusulat naman ng module ang mga value sa input manager, kaya ang mga override ang nasusunod sa pagkontrol sa manlalaro.

Hanggang hakbang 3 lamang ang ginagawa para sa mga VM ng prop at avatar, kaya sa memory ng kani-kanilang VM nananatili ang anumang isulat ng mga ito at hindi iyon nakararating sa laro. Mababasa pa rin ng mga script ang input. Ganito nakakabasa ng mga click ang mga prop script, dahil walang binding ang `UnityEngine.Input` para sa prop at lagi itong nagbabalik ng `0` o `false` doon.

## Mga katumbas na kontrol sa desktop at VR [#which-button-is-which]

| Field at bit na kumakatawan sa button | Desktop (mga default na binding) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Kaliwang button ng mouse (action na Interact) | Trigger sa kanang controller |
| `GripRight`, `CVRButton.GripRight` | Kanang button ng mouse (action na Grab) | Grip sa kanang controller |
| `InteractLeft`, `GripLeft` | Walang input mula sa mouse | Trigger at grip sa kaliwang controller |

Sa desktop, ang `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` ang naglalagay ng mga value sa mga field para sa Interact at Grip ng input manager. Kinukuha nito ang mga value sa mga action na `Interact` at `Grab` ng `DesktopControls`, na naka-bind sa `<Mouse>/leftButton` at `<Mouse>/rightButton`, ayon sa pagkakasunod. Nasa `Assembly-CSharp.dll` ang lahat ng ito. `0` o `1` ang mga value sa desktop, samantalang analog ang mga ito sa VR.

Walang state sa `CVRInput` na nagsasaad kung bukas ang menu o kung may tina-type, at hindi pa tiyak kung itinatakda ng laro sa zero ang mga value para sa Interact at Grip habang nasa menu ang focus. Kung kailangang balewalain ng prop ang mga click para sa menu, tingnan ang [Gabay sa pag-script ng prop](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Pagbasa ng input [#reading]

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

| Kasalukuyang frame | Nakaraang frame | Delta |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Mula sa pinakahuling input frame ang mga value na mababasa sa `Update` at sa mga kasunod na event.

## Pag-andar ng mga helper sa module 0.0.86 [#caveats-in-module-0086]

Sa CCK WASM module 0.0.86, iba ang ibinabalik ng mga helper sa ipinahihiwatig ng kanilang mga pangalan. Nasa talahanayan ang mga aktuwal na resulta.

| Member | Aktuwal na ibinabalik na value |
| --- | --- |
| `GetButtonDown(b)` | `true` sa bawat frame na nakadiin ang button, simula sa mismong frame ng pagpindot |
| `WasButtonDown(b)` | `true` kung nakadiin ang button noong nakaraang input frame |
| `WasPressedThisFrame(b)` | `true` sa anumang pagbabago ng state ng button sa kasalukuyang frame, pagpindot man o pagbitaw |
| `WasReleasedThisFrame(b)` | Ang value na ibinabalik din ng `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` at iba pang delta | Value ng nakaraang frame na binawasan ng value ng kasalukuyang frame, kaya kabaligtaran ang sign nito sa karaniwang delta |

Para matukoy ang pagpindot o pagbitaw, paghambingin kung nakadiin ang button sa kasalukuyan at sa nakaraang input frame.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Mga button [#buttons]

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

Ganito rin ang mga value ng `CVRButton` na ginagamit mismo ng laro.

## Pag-override ng input sa mga world script [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Isinusulat ng mga setter ang mga value sa struct sa guest memory. Para mailapat ng laro ang mga value, kailangang tumakbo ang script sa world VM at kailangang may `OnInputReady` ang kahit isang behaviour ng world, dahil pagkatapos lamang i-dispatch ang event muling binabasa ng host ang struct.

Sa loob mismo ng `OnInputReady` itakda ang mga value. Bago ang bawat dispatch, pinapalitan ng host ng bagong input ang laman ng struct, kaya nawawala sa susunod na input frame ang anumang value na itinakda sa `Update`.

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

Ibinabatay ng input module ang state ng mga button na Interact at Grip sa mga sandali ng pagpindot at pagbitaw. Kaya kung sapilitang itatakdang nakapindot ang button sa isang frame at nakabitaw sa kasunod, ituturing iyon na isang pagpindot at isang pagbitaw.

## OnInputReady [#oninputready]

Sa lahat ng VM, tumatakbo ang `void OnInputReady()` nang isang beses sa bawat input frame para sa bawat behaviour na may ganitong method, kaya patuloy itong tinatawag pagkatapos ng initialization. Panatilihing maikli ang code rito dahil tumatakbo ito sa loob ng input update at kapareho ng sa ibang event ang compute budget sa bawat tawag (tingnan ang [Mga Limitasyon](../limits.md)).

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

Ganito ang layout ng struct na kinokopya ng host sa guest memory, at kasunod mismo ng struct ang kopya mula sa nakaraang frame. Karaniwang sa mga property ng `CVRInput` binabasa ang mga value sa halip na direkta sa struct.

## Mga kaugnay na pahina [#related]

Ipinaliliwanag sa [Mga Event](../events.md) kung paano dini-dispatch ang `OnInputReady`. Kung ang physics ng paggalaw ang kailangang baguhin sa halip na ang input, gamitin ang [LocalPlayer.CharacterController](character-controller.md). Ayon sa [Saklaw ng mga Binding](bindings-surface.mdx), para lamang sa mga world script ang binding ng `UnityEngine.Input`.
