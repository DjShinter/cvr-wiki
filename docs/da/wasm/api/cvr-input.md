---
title: CVR-input
description: "CVR.CVRInput aflæser den lokale spillers bevægelse, blikretning og knaptilstand i verdensscripts, propscripts og avatarscripts og lader verdensscripts tilsidesætte inputtet."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Med `CVR.CVRInput` kan et script aflæse, hvordan spilleren ved den lokale computer bruger sine betjeningselementer. Det omfatter bevægelse, blikretning, interaktion, greb, hop og sprint samt værdierne fra den forrige inputopdatering. Aflæsningen virker i verdensscripts, propscripts og avatarscripts uden ekstra omkostninger, fordi spillet leverer værdierne til scriptet én gang pr. inputopdatering. Verdensscripts kan også tilsidesætte inputtet.

## Hvilken spillers input scriptet aflæser [#whose-input-you-read]

`CVRInput` giver altid værdierne for spilleren ved den lokale computer. Et prop- eller avatarscript kører på alle klienter, som har indlæst proppen eller avataren og tillader, at dens scripts kører. Hver kopi aflæser derfor sin egen spillers input, uanset hvem der spawnede proppen eller bruger avataren. Afgør, hvilken kopi der skal reagere, før scriptet handler på inputtet.

| Script på | Reagér kun for | Kontrol |
| --- | --- | --- |
| En prop | Spilleren, der spawnede proppen | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| En avatar | Spilleren, der bruger avataren | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| En verden | Hver spiller på sin egen klient | Ingen kontrol nødvendig |

Dette propscript tæller kun tryk på aftrækkeren hos den spiller, der spawnede proppen.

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

## Knapper i skrivebordstilstand og VR [#which-button-is-which]

| Felt og knap | Skrivebordstilstand | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Venstre museknap (Interact) | Aftrækkeren på højre controller |
| `GripRight`, `CVRButton.GripRight` | Højre museknap (Grab) | Grebsknappen på højre controller |
| `InteractLeft`, `GripLeft` | Bruges ikke af musen | Aftrækkeren og grebsknappen på venstre controller |
| `CVRButton.Jump` | Mellemrum | Controllerens knap til hop |
| `CVRButton.Sprint` | Shift | Controllerens knap til sprint |
| `Movement` | Bevægelsestaster | Styrepind til bevægelse |
| `Look` | Musebevægelse | Styrepind til drejning |

I skrivebordstilstand er værdierne for interaktion og greb enten `0` eller `1`. I VR er de analoge værdier fra 0 til 1. Tabellen viser spillets faste tildeling af taster og museknapper i skrivebordstilstand. Det aktuelle klientbuild giver ingen mulighed for at ændre tildelingen. Hvis spilleren sætter Keyboard Sprint Mode til Always, registrerer spillet hele tiden sprint som aktivt, så `CVRButton.Sprint` kan være registreret som nedtrykket, selv om spilleren ikke holder Shift nede. `CVRInput` oplyser hverken, om en menu er åben, eller om spilleren skriver. [Guiden til propscripts](../prop-scripting.md) viser, hvordan en prop kan undgå at reagere på klik i en menu.

## Aflæsning af input [#reading]

Værdierne stammer fra den seneste inputopdatering, så de er aktuelle i `Update` og i de efterfølgende hændelser.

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

| Aktuel værdi | Forrige inputopdatering | Forskel |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Afvigelser i modul 0.0.86 [#caveats-in-module-0086]

I CCK's WASM-modul 0.0.86 afviger hjælpemetoderne til knapper og egenskaberne for forskelle fra den adfærd, navnene antyder.

| Medlem | Faktisk returværdi |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true`, så længe knappen holdes nede, også efter den inputopdatering, hvor spilleren trykkede på den |
| `bool WasButtonDown(CVRButton button)` | `true`, hvis knappen blev holdt nede ved den forrige inputopdatering |
| `bool WasPressedThisFrame(CVRButton button)` | `true`, hvis knappen skiftede tilstand ved den aktuelle inputopdatering, både når den blev trykket ned, og når den blev sluppet |
| `bool WasReleasedThisFrame(CVRButton button)` | Samme værdi som `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` og de øvrige forskelle | Den forrige værdi minus den aktuelle, så fortegnet er modsat det normale for en forskel |

Sammenlign knaptilstanden ved de to inputopdateringer for at registrere tryk og slip.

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

## Tilsidesættelse af input i verdensscripts [#overriding-world-scripts]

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

De værdier, du sætter, erstatter spillerens faktiske input ved den pågældende inputopdatering, herunder bevægelse, blikretning, hop, sprint samt interaktion og greb. Der gælder tre betingelser. Scriptet skal være et verdensscript, mindst én scriptkomponent i verdenen skal definere `OnInputReady`, og værdierne skal sættes i selve `OnInputReady`. Spillet skriver nemlig nyt input før hvert kald og læser kun de ændrede værdier umiddelbart efter kaldet. I propscripts og avatarscripts kan skrivemetoderne kompileres, men de ændrer kun scriptets egen kopi af værdierne, som aldrig når frem til spillet.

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

Spillet omsætter ændringer i interaktions- og grebsknappernes tilstand til tryk og slip. Hvis scriptet tvinger en knap til at være nede ved én inputopdatering og oppe ved den næste, registrerer spillet derfor et klik.

## OnInputReady [#oninputready]

`void OnInputReady()` kører én gang pr. inputopdatering på hver aktiveret scriptkomponent, der definerer metoden, i alle verdensscripts, propscripts og avatarscripts på klienten. Hændelsen gentages altså ved hver inputopdatering, selv om navnet antyder en engangsinitialisering. Hold koden kort, da metoden kører som led i spillets inputopdatering med samme tidsbudget som andre hændelser (se [Grænser](../limits.md)).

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

Structen beskriver værdierne fra én inputopdatering. Normalt aflæser scriptet dem via egenskaberne i `CVRInput`.

## Relaterede sider [#related]

Siden om [hændelser](../events.md) gennemgår `OnInputReady` sammen med de øvrige hændelser. Brug [LocalPlayer.CharacterController](character-controller.md), hvis scriptet skal ændre selve bevægelsesfysikken frem for inputtet. `UnityEngine.Input` virker kun i verdensscripts, se [UnityEngine-grænsefladen](unity-surface.md#input).
