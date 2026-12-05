---
title: Inndata i CVR
description: "Med CVR.CVRInput kan du lese den lokale spillerens bevegelse, blikkretning og knappetilstand i alle skript, og overstyre verdiene i verdensskript."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Med `CVR.CVRInput` kan du lese hvordan den lokale spilleren bruker kontrollene. Du får bevegelse, blikkretning, verdier for samhandling og grep, knappetilstand, verdier fra forrige bilde og endringer mellom bildene. Du kan lese verdiene i verdener, rekvisitter og avatarer. Verdensskript kan også overstyre inndata med `Set*`-metodene. Spillet bruker bare overstyringer fra verdens-VM-en, og bare hvis verdenen definerer `OnInputReady`.

Verten kopierer en `CVRInputStruct` til modulens minne for hvert inndatabilde. Skriptet leser rett fra minnet, uten kostnaden ved et vertskall.

## Slik fungerer det

For hvert bilde bygger spillets `CVRInputModuleWasm` en `CVRInputStruct` fra inndatabehandleren i `Update_Interaction` og utløser deretter `OnInputReady`. Hver `WasmVM` håndterer hendelsen i `CallOnInputReady`.

1. Under oppsettet kaller VM-en gjesteeksporten `CVR_Input_GetInputPointer()` én gang for å finne hvor gjesten lagrer inndatatilstanden.
2. For hvert inndatabilde der VM-en fortsatt kjører og har aktive skriptkomponenter, flytter verten den forrige strukturen til plassen rett etter den gjeldende og skriver så den nye strukturen.
3. Hvis skriptkomponentene i VM-en definerer `OnInputReady`, kaller verten `CVR_WasmBehaviour_OnInputReady` for alle aktive skriptkomponenter.
4. Bare i verdens-VM-en (`ScriptContext.RunningInWorld`) leser verten strukturen tilbake etter kallet og tilordner den til `CVRInputModuleWasm.Instance.Input`. Modulen skriver deretter verdiene til inndatabehandleren, slik at overstyringene dine styrer spilleren.

VM-ene for rekvisitter og avatarer kommer bare til trinn 3. Det de skriver, blir derfor liggende i deres eget minne. Du kan fortsatt lese verdiene der. Bruk dem til å lese klikk i et rekvisittskript, der `UnityEngine.Input` mangler binding og alltid returnerer `0` eller `false`.

## Hvilken knapp gjør hva?

| Felt og knappens bit | Skrivebordsmodus (standardbindinger) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Venstre museknapp (handlingen Interact) | Avtrekkeren på høyre kontroller |
| `GripRight`, `CVRButton.GripRight` | Høyre museknapp (handlingen Grab) | Grepet på høyre kontroller |
| `InteractLeft`, `GripLeft` | Styres ikke av musen | Avtrekkeren og grepet på venstre kontroller |

I skrivebordsmodus kommer koblingen fra `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`. Den fyller ut feltene for samhandling og grep i inndatabehandleren fra handlingene `Interact` og `Grab` i `DesktopControls` (bundet til `<Mouse>/leftButton` og `<Mouse>/rightButton`). Alt dette ligger i `Assembly-CSharp.dll`. I skrivebordsmodus er verdiene `0` eller `1`. I VR er de analoge.

`CVRInput` viser ikke om en meny er åpen eller om spilleren skriver. Det er uavklart om spillet allerede nullstiller samhandling og grep når en meny har fokus. Hvis en rekvisitt må ignorere klikk som er ment for en meny, kan du se [veiledningen for rekvisittskript](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Lese inndata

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

| Gjeldende bilde | Forrige bilde | Differanse |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Verdiene kommer fra det siste inndatabildet, så de er oppdatert i `Update` og i senere hendelser.

## Fallgruver i modul 0.0.86

Hjelpemetodene i CCKs WASM-modul 0.0.86 oppfører seg annerledes enn navnene tilsier. Tabellen viser returverdiene.

| Medlem | Returverdi |
| --- | --- |
| `GetButtonDown(b)` | `true` så lenge knappen holdes inne, også etter bildet der den ble trykket inn |
| `WasButtonDown(b)` | `true` hvis knappen ble holdt inne i forrige inndatabilde |
| `WasPressedThisFrame(b)` | `true` hvis knappens tilstand endret seg i dette bildet, enten du trykket den inn eller slapp den |
| `WasReleasedThisFrame(b)` | Samme verdi som `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` og de andre differansene | Verdien i forrige bilde minus verdien i dette bildet, med motsatt fortegn av det du vanligvis forventer |

Sammenlign knappetilstanden i de to bildene for å finne ut om knappen ble trykket inn eller sluppet.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Knapper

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

Spillets egen `CVRButton` bruker de samme verdiene.

## Overstyre inndata i verdensskript

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Setterne skriver til strukturen i gjesteminnet. For at spillet skal bruke verdiene, må skriptet kjøre i verdens-VM-en, og minst én skriptkomponent i verdenen må definere `OnInputReady`. Verten leser først strukturen tilbake etter at hendelsen er kjørt.

Sett verdiene i `OnInputReady`. Verten overskriver strukturen med nye inndata før hvert hendelseskall, så det du setter i `Update`, blir borte ved neste inndatabilde.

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

Inndatamodulen registrerer samhandling og grep ut fra når knappen går ned eller opp. Hvis du setter en knapp til aktiv i ett bilde og deaktiverer den i neste, registreres det som et trykk og et slipp.

## OnInputReady

`void OnInputReady()` kjører én gang per inndatabilde i hver skriptkomponent som definerer metoden, i alle VM-er. Den kjører altså også etter oppstarten. Hold metoden kort. Den kjører under inndataoppdateringen og har samme beregningsbudsjett per kall som andre hendelser (se [grenser](../limits.md)).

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

Dette er strukturen verten kopierer til gjesteminnet, med kopien fra forrige bilde rett etter. Du leser vanligvis verdiene gjennom egenskapene på `CVRInput`.

## Se også

På siden om [hendelser](../events.md) kan du lese om `OnInputReady` og når den utløses. Bruk [LocalPlayer.CharacterController](character-controller.md) hvis du vil endre bevegelsesfysikken. [Bindingsoversikten](bindings-surface.mdx) viser at `UnityEngine.Input` bare er bundet for verdensskript.
