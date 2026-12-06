---
title: CVR-input
description: "CVR.CVRInput giver scripts adgang til den lokale spillers bevægelse, blikretning og knaptilstand og lader verdensscripts tilsidesætte spillerens input."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Med `CVR.CVRInput` kan scripts i verdener, på props og på avatarer aflæse den lokale spillers input til bevægelse, blikretning, interaktion og greb samt knappernes tilstand. API'et giver også adgang til værdierne fra den forrige inputopdatering og til forskellen mellem de to opdateringer. Verdensscripts kan desuden tilsidesætte spillerens input med `Set*`-metoderne, men spillet bruger kun ændringerne, hvis de kommer fra verdenens virtuelle maskine (VM), og verdenen definerer `OnInputReady`.

API'et har ingen værtsfunktioner. Ved hver inputopdatering kopierer værten en `CVRInputStruct` ind i modulets hukommelse, så scriptet kan aflæse værdierne direkte uden ekstra omkostninger.

## Forløb ved en inputopdatering [#how-it-works]

Ved hver inputopdatering samler spillets `CVRInputModuleWasm` værdierne fra inputsystemet i en `CVRInputStruct` i `Update_Interaction`. Derefter udløser modulet `OnInputReady`, som hver `WasmVM` håndterer i `CallOnInputReady`.

1. Når VM'en sættes op, kalder den den eksporterede gæstefunktion `CVR_Input_GetInputPointer()` én gang for at få adressen på gæstens inputtilstand.
2. Hvis VM'en har aktive scriptkomponenter og ikke er stoppet på grund af en fejl, flytter værten ved hver inputopdatering den hidtidige struct til pladsen lige efter den aktuelle og skriver den nye struct dér, hvor den forrige lå.
3. Hvis VM'ens scriptkomponenter definerer `OnInputReady`, kalder værten `CVR_WasmBehaviour_OnInputReady` for hver aktiv scriptkomponent.
4. Efter kaldet læser værten kun structen tilbage fra verdenens VM (`ScriptContext.RunningInWorld`) og gemmer den i `CVRInputModuleWasm.Instance.Input`. Modulet sender derefter værdierne videre til inputsystemet, så de ændrede værdier styrer spilleren.

For props og avatarer stopper forløbet efter trin 3, så de værdier, scriptet skriver, bliver i VM'ens hukommelse og aldrig når frem til spillet. Aflæsningen virker stadig og er den måde, propscripts registrerer klik på, fordi `UnityEngine.Input` slet ikke er bundet for props og derfor altid returnerer `0` eller `false` dér.

## Knapper i skrivebordstilstand og VR [#which-button-is-which]

| Felt og bit for knappen | Skrivebordstilstand (standardtildeling) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Venstre museknap (Interact) | Aftrækkeren på højre controller |
| `GripRight`, `CVRButton.GripRight` | Højre museknap (Grab) | Grebsknappen på højre controller |
| `InteractLeft`, `GripLeft` | Ingen tildeling på musen | Aftrækkeren og grebsknappen på venstre controller |

I skrivebordstilstand udfylder `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` inputsystemets felter for interaktion og greb med værdierne fra handlingerne `Interact` og `Grab` i `DesktopControls`. De to handlinger er knyttet til henholdsvis `<Mouse>/leftButton` og `<Mouse>/rightButton`, og alle de nævnte typer ligger i `Assembly-CSharp.dll`. I skrivebordstilstand er værdierne enten `0` eller `1`, mens de i VR er analoge.

`CVRInput` oplyser hverken, om en menu er åben, eller om spilleren skriver, og det er endnu uvist, om spillet selv nulstiller værdierne for interaktion og greb, når en menu har fokus. Hvis et propscript skal se bort fra klik i en menu, er fremgangsmåden beskrevet i [guiden til prop-scripts](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Aflæsning af input [#reading]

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

| Aktuel værdi | Værdi ved forrige inputopdatering | Forskel |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Scriptet læser værdierne fra den seneste inputopdatering og får dermed aktuelle værdier i `Update` og i de efterfølgende hændelser.

## Afvigelser i WASM-modul 0.0.86 [#caveats-in-module-0086]

Navnene på hjælpemetoderne i CCK's WASM-modul 0.0.86 kan give et forkert indtryk af de værdier, metoderne returnerer.

| Medlem | Returværdi |
| --- | --- |
| `GetButtonDown(b)` | `true`, så længe knappen holdes nede, også ved inputopdateringerne efter selve trykket |
| `WasButtonDown(b)` | `true`, hvis knappen blev holdt nede ved den forrige inputopdatering |
| `WasPressedThisFrame(b)` | `true`, hvis knappen skiftede tilstand ved den aktuelle inputopdatering, både når den blev trykket ned, og når den blev sluppet |
| `WasReleasedThisFrame(b)` | Samme værdi som `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` og de øvrige forskelle | Den forrige værdi minus den aktuelle, hvilket giver modsat fortegn af den sædvanlige beregning |

Sammenlign i stedet knaptilstanden ved den forrige og den aktuelle inputopdatering for at afgøre, om spilleren har trykket på knappen eller sluppet den.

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

Værdierne svarer til dem i spillets egen `CVRButton`.

## Tilsidesættelse af input i verdensscripts [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Skrivemetoderne ændrer structen i gæstens hukommelse, og værten læser den først tilbage efter hændelseskaldet. Ændringerne når derfor kun frem til spillet, hvis scriptet kører i verdenens VM, og mindst én scriptkomponent i verdenen definerer `OnInputReady`.

Sæt værdierne i selve `OnInputReady`, for værten overskriver structen med nyt input før hvert hændelseskald. Derfor forsvinder værdier, som scriptet sætter i `Update`, ved næste inputopdatering.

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

Inputmodulet udleder tryk og slip for interaktions- og grebsknapperne af deres tilstandsskift. Hvis scriptet sætter en knap til at være nede ved én inputopdatering og oppe ved den næste, registrerer modulet først et tryk og derefter et slip.

## OnInputReady [#oninputready]

`void OnInputReady()` kaldes én gang pr. inputopdatering på hver scriptkomponent, der definerer metoden, i alle VM'er. Navnet antyder en engangsinitialisering, men kaldet gentages ved hver inputopdatering. Hold koden kort, da metoden kører som led i inputopdateringen og har samme beregningsbudget pr. kald som andre hændelser (se [Grænser](../limits.md)).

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

Værten følger dette layout, når den kopierer structen ind i gæstens hukommelse, og placerer kopien fra den forrige inputopdatering umiddelbart efter den aktuelle. Scripts aflæser normalt værdierne via egenskaberne i `CVRInput`.

## Relaterede sider [#related]

På siden om [hændelser](../events.md) står der, hvornår og hvordan spillet kalder `OnInputReady`. Hvis scriptet skal ændre selve bevægelsesfysikken, bruges [LocalPlayer.CharacterController](character-controller.md) i stedet for at ændre inputtet. [Bindingskataloget](bindings-surface.mdx) angiver, at `UnityEngine.Input` kun er bundet for verdensscripts.
