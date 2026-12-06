---
title: Inndata i CVR
description: "CVR.CVRInput gir alle skript tilgang til den lokale spillerens inndata for bevegelse, blikkretning og knappetilstand. Verdensskript kan også overstyre verdiene."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Med `CVR.CVRInput` kan skript i verdener, propper og avatarer lese den lokale spillerens inndata for bevegelse, blikkretning, samhandling, grep og knappetilstand. API-et gir også verdiene fra forrige inndatabilde og differansene mellom bildene. Verdensskript kan overstyre inndata med `Set*`-metodene, men spillet tar bare i bruk overstyringer fra verdens-VM-en når verdenen definerer `OnInputReady`.

For hvert inndatabilde kopierer verten en `CVRInputStruct` til modulens minne, slik at skriptet kan lese inndataene direkte derfra uten kostnaden ved et vertskall.

## Inndataflyt mellom vert og gjest [#how-it-works]

For hvert bilde henter spillets `CVRInputModuleWasm` verdier fra inndatabehandleren og setter dem inn i en `CVRInputStruct` i `Update_Interaction`. Modulen utløser deretter `OnInputReady`, som hver `WasmVM` håndterer i `CallOnInputReady`.

1. Start med oppsettet, der VM-en kaller gjesteeksporten `CVR_Input_GetInputPointer()` én gang for å finne adressen til inndataene i gjesteminnet.
2. Følg så oppdateringen av gjesteminnet. For hvert inndatabilde flytter verten forrige struktur til plassen rett etter den gjeldende og skriver den nye strukturen, så lenge VM-en har aktive skriptkomponenter og ikke har krasjet.
3. Merk at hendelseskallet avhenger av om skriptkomponentene i VM-en definerer `OnInputReady`. Hvis de gjør det, kaller verten `CVR_WasmBehaviour_OnInputReady` for alle aktive skriptkomponenter.
4. Legg til slutt merke til at verten bare leser tilbake strukturen etter kallet i verdens-VM-en (`ScriptContext.RunningInWorld`). Verten tilordner den til `CVRInputModuleWasm.Instance.Input`, og modulen skriver verdiene til inndatabehandleren, slik at overstyringen får virkning for spilleren.

For propper og avatarer kjører VM-en bare trinn 1 til 3, så verdier den skriver, blir liggende i gjesteminnet og når aldri spillet. Skriptet kan fortsatt lese inndataene. Bruk dem til å registrere klikk i propskript, der `UnityEngine.Input` mangler binding og alltid returnerer `0` eller `false`.

## Knapper i skrivebordsmodus og VR [#which-button-is-which]

| Felt og knappens bit | Skrivebordsmodus (standardtilordning) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Venstre museknapp (handlingen Interact) | Avtrekkeren på høyre kontroller |
| `GripRight`, `CVRButton.GripRight` | Høyre museknapp (handlingen Grab) | Grepet på høyre kontroller |
| `InteractLeft`, `GripLeft` | Ingen tilordning til musen | Avtrekkeren og grepet på venstre kontroller |

I skrivebordsmodus skriver `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` verdiene for samhandling og grep til feltene i inndatabehandleren. Verdiene kommer fra handlingene `Interact` og `Grab` i `DesktopControls`, som er tilordnet henholdsvis `<Mouse>/leftButton` og `<Mouse>/rightButton`. Alt dette ligger i `Assembly-CSharp.dll`. I skrivebordsmodus er verdiene enten `0` eller `1`, mens de i VR er analoge.

`CVRInput` har ingen felter som viser om en meny er åpen eller spilleren skriver, og det er uavklart om spillet allerede nullstiller verdiene for samhandling og grep når en meny har fokus. Se [veiledningen for propskript](../prop-scripting.md#read-clicks-on-desktop-and-in-vr) hvis en prop må se bort fra klikk som er ment for en meny.

## Lesing av inndata [#reading]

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

| Dette bildet | Forrige bilde | Differanse |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Siden verdiene kommer fra det nyeste inndatabildet, er de oppdatert både i `Update` og i hendelsene som følger.

## Returverdier i WASM-modul 0.0.86 [#caveats-in-module-0086]

Navnene på hjelpemetodene i CCKs WASM-modul 0.0.86 kan gi et misvisende inntrykk av hvilke verdier de returnerer.

| Medlem | Faktisk returverdi |
| --- | --- |
| `GetButtonDown(b)` | `true` i hvert bilde der knappen holdes inne, også etter det første |
| `WasButtonDown(b)` | `true` hvis knappen var trykket inn i forrige inndatabilde |
| `WasPressedThisFrame(b)` | `true` ved begge typer endring i dette bildet, både når knappen trykkes inn og når den slippes |
| `WasReleasedThisFrame(b)` | Samme returverdi som `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` og de andre differansene | Verdien fra forrige bilde minus verdien fra dette bildet, altså med motsatt fortegn av en vanlig differanse mellom bilder |

Sammenlign i stedet knappetilstanden i dette bildet med tilstanden i forrige, slik at skriptet kan skille et trykk fra et slipp.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Knapper [#buttons]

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

Verdiene samsvarer med dem i spillets egen `CVRButton`.

## Overstyring av inndata i verdensskript [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Setterne skriver verdiene til strukturen i gjesteminnet. Spillet tar dem bare i bruk når skriptet kjører i verdens-VM-en og minst én skriptkomponent i verdenen definerer `OnInputReady`, fordi verten først leser tilbake strukturen etter hendelseskallet.

Sett også verdiene i `OnInputReady`. Siden verten fyller strukturen med nye inndata før hvert hendelseskall, overskriver den verdiene du setter i `Update` ved neste inndatabilde.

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

Inndatamodulen registrerer trykk og slipp på knappene for samhandling og grep når knappetilstanden endres. Hvis du overstyrer tilstanden slik at knappen er trykket inn i ett bilde og sluppet i det neste, registrerer modulen først et trykk og deretter et slipp.

## OnInputReady [#oninputready]

Selv om navnet kan gi inntrykk av at `void OnInputReady()` bare kjører ved oppstart, kjører metoden én gang per inndatabilde i hver skriptkomponent som definerer den, uansett VM. Hold metoden kort, siden den kjører som del av inndataoppdateringen og har samme beregningsbudsjett per kall som andre hendelser (se [grenser](../limits.md)).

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

Verten kopierer strukturen til gjesteminnet, der kopien fra forrige bilde ligger rett etter den gjeldende. Skriptet leser vanligvis verdiene via egenskapene i `CVRInput`, uten å gå direkte til strukturen.

## Se også [#related]

Referansen for [hendelser](../events.md) beskriver `OnInputReady` og hvordan verten sender ut hendelsen. Bruk [LocalPlayer.CharacterController](character-controller.md) hvis du vil endre selve bevegelsesfysikken fremfor inndataene. [Bindingsoversikten](bindings-surface.mdx) viser at bare verdensskript har bindinger for `UnityEngine.Input`.
