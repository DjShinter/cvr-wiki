---
title: CVR-input
description: "Med CVR.CVRInput kan alle scripts aflæse den lokale spillers bevægelse, blikretning og knaptilstand. Verdensscripts kan også tilsidesætte spillerens input."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Med `CVR.CVRInput` kan dit script aflæse den lokale spillers input fra bevægelse, blikretning, interaktion, greb og knapper. Du kan også læse værdierne fra sidste inputopdatering og forskellen mellem de to opdateringer. Du kan aflæse input i verdener, på props og på avatarer. Et verdensscript kan også tilsidesætte spillerens input med `Set*`-metoderne. Ændringerne når kun frem til spillet fra verdens virtuelle maskine (VM), og kun hvis verdenen definerer `OnInputReady`.

Aflæsning kræver ingen værtsfunktioner. Ved hver inputopdatering kopierer værten en `CVRInputStruct` ind i modulets hukommelse, så du kan læse værdierne direkte uden ekstra omkostninger.

## Sådan virker det

For hver inputopdatering bygger spillets `CVRInputModuleWasm` en `CVRInputStruct` ud fra inputsystemet i `Update_Interaction` og udløser derefter `OnInputReady`. Hver `WasmVM` håndterer hændelsen i `CallOnInputReady`.

1. Under opsætningen kalder VM'en den eksporterede gæstefunktion `CVR_Input_GetInputPointer()` én gang for at finde den adresse, hvor gæsten gemmer sin inputtilstand.
2. Ved hver inputopdatering flytter værten den forrige struct til pladsen lige efter den aktuelle og skriver så den nye struct. Det sker, hvis VM'en stadig kører og har aktive scriptkomponenter.
3. Hvis VM'ens scriptkomponenter definerer `OnInputReady`, kalder værten `CVR_WasmBehaviour_OnInputReady` for alle aktive scriptkomponenter.
4. Kun for verdens VM (`ScriptContext.RunningInWorld`) læser værten structen tilbage efter kaldet og tildeler den til `CVRInputModuleWasm.Instance.Input`. Modulet skriver derefter værdierne ind i inputsystemet, så dine ændringer styrer spilleren.

VM'er til props og avatarer får kun trin 1 til 3, så det, de skriver, bliver i deres egen hukommelse. Du kan stadig aflæse input. Brug det til at registrere klik i et prop-script, da `UnityEngine.Input` mangler bindinger til props og altid returnerer `0` eller `false` der.

## Knapper på skrivebordet og i VR

| Felt og knapbit | Skrivebord (standardtildeling) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Venstre museknap (handlingen Interact) | Højre controllers aftrækker |
| `GripRight`, `CVRButton.GripRight` | Højre museknap (handlingen Grab) | Højre controllers grebsknap |
| `InteractLeft`, `GripLeft` | Styres ikke med musen | Venstre controllers aftrækker og grebsknap |

På skrivebordet kommer tildelingen fra `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, som udfylder inputsystemets felter for interaktion og greb med handlingerne `Interact` og `Grab` fra `DesktopControls`. De er knyttet til `<Mouse>/leftButton` og `<Mouse>/rightButton`. Det hele ligger i `Assembly-CSharp.dll`. På skrivebordet er værdierne `0` eller `1`, og i VR er de analoge.

`CVRInput` angiver ikke, om en menu er åben, eller om spilleren er ved at skrive. Det er heller ikke bekræftet, om spillet allerede nulstiller interaktion og greb, mens en menu har fokus. Skal en prop ignorere klik, der er beregnet til en menu, så se [Guiden til scripting på props](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Aflæs input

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

| Aktuel værdi | Forrige inputopdatering | Forskel |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Værdierne stammer fra den seneste inputopdatering, så de er aktuelle i `Update` og senere hændelser.

## Faldgruber i modul 0.0.86

Hjælpemetoderne i CCK's WASM-modul 0.0.86 opfører sig anderledes, end navnene antyder. Tabellen viser, hvad de faktisk returnerer.

| Medlem | Hvad det faktisk returnerer |
| --- | --- |
| `GetButtonDown(b)` | `true` ved hver inputopdatering, hvor knappen er nede, også efter det første tryk |
| `WasButtonDown(b)` | `true`, hvis knappen var nede ved forrige inputopdatering |
| `WasPressedThisFrame(b)` | `true`, hvis knaptilstanden ændrede sig ved denne inputopdatering, både ved tryk og slip |
| `WasReleasedThisFrame(b)` | Samme værdi som `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` og de øvrige forskelle | Forrige værdi minus den aktuelle, så fortegnet er omvendt af det sædvanlige |

Sammenlign knaptilstanden fra de to inputopdateringer for at se, om spilleren lige har trykket på knappen eller sluppet den.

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

Spillets egen `CVRButton` bruger de samme værdier.

## Tilsidesæt input (verdensscripts)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Skrivemetoderne skriver i structen i gæstens hukommelse. Spillet læser først structen tilbage efter hændelseskaldet. Der skal derfor være mindst én scriptkomponent i verdenen, som definerer `OnInputReady`, og scriptet skal køre i verdens VM.

Sæt også værdierne inde i `OnInputReady`. Værten overskriver structen med nyt input før hvert kald, så alt, hvad du sætter i `Update`, forsvinder ved næste inputopdatering.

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

Inputmodulet registrerer, hvornår interaktions- og grebsknapperne skifter tilstand. Hvis du sætter en knap til at være nede ved én inputopdatering og oppe ved den næste, registrerer modulet først et tryk og derefter et slip.

## OnInputReady

`void OnInputReady()` kører ved hver inputopdatering på alle scriptkomponenter, der definerer hændelsen, i alle VM'er. Navnet kan lyde som en engangsinitialisering, men hændelsen gentages. Hold koden kort. Den kører midt i inputopdateringen med samme beregningsbudget pr. kald som andre hændelser (se [Grænser](../limits.md)).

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

Værten kopierer structen med dette layout ind i gæstens hukommelse og lægger kopien fra forrige inputopdatering lige efter den. Til almindelig aflæsning bruger du egenskaberne på `CVRInput` direkte.

## Relaterede sider

[Hændelser](../events.md) beskriver `OnInputReady` og hvornår den kaldes. Brug [LocalPlayer.CharacterController](character-controller.md), hvis du vil ændre bevægelsesfysikken frem for at ændre inputtet. I [bindingskataloget](bindings-surface.mdx) kan du se, at `UnityEngine.Input` kun er bundet til verdensscripts.
