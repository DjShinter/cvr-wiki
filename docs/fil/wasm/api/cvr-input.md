---
title: CVR Input
description: "Binabasa ng CVR.CVRInput ang galaw, direksiyon ng tingin at state ng mga button ng lokal na manlalaro sa mga script ng world, prop at avatar, at puwedeng i-override ng world script ang input."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Sa `CVR.CVRInput`, mababasa ng script ang ginagawa ng lokal na manlalaro sa mga kontrol, kabilang ang galaw, direksiyon ng tingin, interaksiyon, grip, pagtalon at sprint, pati ang mga value mula sa nakaraang input frame. Walang dagdag na gastos sa pagproseso para sa pagbasa sa mga script ng world, prop at avatar dahil ipinapasa na ng laro ang mga value sa script nang isang beses sa bawat input frame. Puwede ring i-override ng world script ang input.

## Pinagmumulan ng input [#whose-input-you-read]

Palaging mula sa lokal na manlalaro ang input na ibinibigay ng `CVRInput`. Tumatakbo ang script ng prop o avatar sa bawat client kung saan naka-load ang prop o avatar at pinapayagang tumakbo ang mga script nito. Kaya sariling mga kontrol ng lokal na manlalaro ang binabasa ng bawat kopya, hindi ang mga kontrol ng nag-spawn ng prop o ng gumagamit ng avatar. Tukuyin muna kung aling kopya ang dapat tumugon sa input.

| Lokasyon ng script | Tumugon lamang para sa | Pagsusuri |
| --- | --- | --- |
| Prop | Manlalarong nag-spawn nito | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| Avatar | Gumagamit ng avatar | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| World | Bawat manlalaro, sa kani-kanilang client | Walang kailangang pagsusuri |

Binibilang ng prop script na ito ang mga click sa trigger ng manlalarong nag-spawn ng prop.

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

## Mga katumbas na kontrol sa desktop at VR [#which-button-is-which]

| Field at button | Desktop | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Kaliwang button ng mouse (Interact) | Trigger sa kanang controller |
| `GripRight`, `CVRButton.GripRight` | Kanang button ng mouse (Grab) | Grip sa kanang controller |
| `InteractLeft`, `GripLeft` | Hindi ginagamit ng mouse | Trigger at grip sa kaliwang controller |
| `CVRButton.Jump` | Space | Binding para sa pagtalon sa controller |
| `CVRButton.Sprint` | Shift | Binding para sa sprint sa controller |
| `Movement` | Mga key para sa paggalaw | Stick para sa paggalaw |
| `Look` | Paggalaw ng mouse | Stick para sa paglingon |

Sa desktop, `0` o `1` ang mga value para sa Interact at Grip. Sa VR, analog ang mga value mula 0 hanggang 1. Nasa kolum para sa desktop ang mga nakatakdang binding ng keyboard at mouse sa laro, na wala pang paraan para palitan sa kasalukuyang build ng laro. Kapag nakatakda sa Always ang Keyboard Sprint Mode ng manlalaro, palaging aktibo ang Sprint, kaya maaaring lumabas na nakadiin ang `CVRButton.Sprint` kahit hindi pinipindot ang Shift. Walang state sa `CVRInput` na nagsasaad kung bukas ang menu o may tina-type. Makikita sa [Gabay sa pag-script para sa mga prop](../prop-scripting.md) kung paano mapipigilan ang prop na tumugon sa mga click para sa menu.

## Pagbasa ng input [#reading]

Mula sa pinakahuling input frame ang mga value, kaya napapanahon ang mga ito sa `Update` at sa mga kasunod na event.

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

| Kasalukuyan | Nakaraang input frame | Delta |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Pag-andar ng mga helper sa module 0.0.86 [#caveats-in-module-0086]

Iba ang ginagawa ng mga helper para sa button at mga delta sa CCK WASM module 0.0.86 sa ipinahihiwatig ng mga pangalan ng mga ito.

| Member | Aktuwal na ibinabalik na value |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` habang nakadiin ang button, hindi lang sa frame kung kailan ito pinindot |
| `bool WasButtonDown(CVRButton button)` | `true` kung nakadiin ang button sa nakaraang input frame |
| `bool WasPressedThisFrame(CVRButton button)` | `true` kapag nagbago ang state ng button sa frame na ito, sa pagpindot pati sa pagbitaw |
| `bool WasReleasedThisFrame(CVRButton button)` | Kapareho ng value ng `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` at iba pang delta | Nakaraang value na binawasan ng kasalukuyang value, kaya kabaligtaran ang sign nito sa karaniwang delta |

Para matukoy ang pagpindot at pagbitaw, paghambingin kung nakadiin ang button sa dalawang frame.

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

## Pag-override ng input (mga world script) [#overriding-world-scripts]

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

Pinapalitan ng mga itinakdang value ang aktuwal na input ng manlalaro sa input frame na iyon, kabilang ang galaw, direksiyon ng tingin, pagtalon, sprint at mga value para sa Interact at Grip. May tatlong kondisyon. Kailangang world script ito, kailangang may kahit isang behaviour ng world na nagde-define ng `OnInputReady`, at kailangang itakda ang mga value sa loob ng `OnInputReady`. Nagsusulat kasi ang laro ng bagong input bago ang bawat tawag at kinukuha lamang nito ang mga value na itinakda ng script pagkatapos mismo ng tawag. Sa mga prop at avatar, nako-compile ang mga setter pero sariling kopya lang ng mga value ng script ang nababago. Hindi nakararating sa laro ang mga pagbabagong iyon.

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

Itinuturing ng laro na pagpindot o pagbitaw ang pagbabago sa state ng mga button na Interact at Grip, kaya isang click ang resulta kapag sapilitang in-on ang button sa isang frame at in-off sa kasunod.

## OnInputReady [#oninputready]

Tumatakbo ang `void OnInputReady()` nang isang beses sa bawat input frame sa bawat naka-enable na behaviour na nagde-define nito, sa lahat ng script ng world, prop at avatar sa client. Kaya paulit-ulit itong tinatawag kahit tapos na ang pag-set up. Tumatakbo ito sa loob ng input update ng laro at kapareho ng sa ibang event ang limitasyon sa oras (tingnan ang [Mga limitasyon](../limits.md)), kaya panatilihing maikli ang code nito.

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

Ito ang struct para sa isang input frame. Karaniwang sa mga property ng `CVRInput` binabasa ang mga value.

## Mga kaugnay na pahina [#related]

Kasama sa [Mga Event](../events.md) ang `OnInputReady` at iba pang event. Para baguhin ang physics ng paggalaw sa halip na ang input, gamitin ang [LocalPlayer.CharacterController](character-controller.md). Sa mga world script lamang gumagana ang `UnityEngine.Input`. Tingnan ang [Saklaw ng mga Binding ng UnityEngine](unity-surface.md#input).
