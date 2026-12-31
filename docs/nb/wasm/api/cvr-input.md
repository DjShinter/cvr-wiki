---
title: Inndata i CVR
description: "CVR.CVRInput leser lokal spillers bevegelse, blikkretning og knappetilstand i verdens-, prop- og avatarskript. Verdensskript kan overstyre inndataene."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Med `CVR.CVRInput` kan skript lese inndata fra kontrollene til spilleren på samme klient: bevegelse, blikkretning, samhandling, grep, hopp og sprint, samt verdiene fra forrige inndatabilde. Lesing fungerer i verdensskript, propskript og avatarskript uten ekstra kostnad, fordi spillet gir skriptet verdiene én gang per inndatabilde. Verdensskript kan også overstyre inndataene.

## Inndata fra lokal spiller [#whose-input-you-read]

`CVRInput` gir alltid inndata fra spilleren på samme klient. Et propskript eller avatarskript kjører på hver klient som har proppen eller avataren lastet inn og tillater at skriptene kjører. Hver skriptkopi leser dermed inndata fra sin lokale spiller, uavhengig av hvem som satte ut proppen eller bruker avataren. Avgjør hvilken kopi som skal reagere på inndataene før skriptet utfører en handling.

| Skript på | Reager bare for | Kontroll |
| --- | --- | --- |
| En prop | Spilleren som satte ut proppen | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| En avatar | Spilleren som bruker avataren | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| En verden | Hver spiller på sin egen klient | Ingen kontroll nødvendig |

Dette propskriptet teller trykk på avtrekkeren bare for spilleren som satte ut proppen.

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

## Knapper i skrivebordsmodus og VR [#which-button-is-which]

| Felt og knapp | Skrivebordsmodus | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Venstre museknapp (Interact) | Avtrekkeren på høyre kontroller |
| `GripRight`, `CVRButton.GripRight` | Høyre museknapp (Grab) | Grepet på høyre kontroller |
| `InteractLeft`, `GripLeft` | Brukes ikke av musen | Avtrekkeren og grepet på venstre kontroller |
| `CVRButton.Jump` | Mellomrom | Kontrollerens tilordning for hopp |
| `CVRButton.Sprint` | Shift | Kontrollerens tilordning for sprint |
| `Movement` | Bevegelsestaster | Styrespak for bevegelse |
| `Look` | Musebevegelse | Styrespak for vending |

I skrivebordsmodus er verdiene for samhandling og grep enten `0` eller `1`, mens de i VR er analoge med verdier fra 0 til 1. Kolonnen for skrivebordsmodus viser spillets faste tastatur- og musetilordninger, som ikke kan endres i gjeldende spillbuild. Hvis spilleren setter Keyboard Sprint Mode til Always, er Sprint aktiv hele tiden, slik at `CVRButton.Sprint` kan angi at knappen holdes inne selv om spilleren ikke trykker på Shift. `CVRInput` gir ingen informasjon om hvorvidt spilleren har en meny åpen eller skriver tekst. [Veiledningen for propskript](../prop-scripting.md) viser hvordan du hindrer en prop i å reagere på klikk som er ment for en meny.

## Lesing av inndata [#reading]

Verdiene kommer fra det nyeste inndatabildet og er dermed oppdaterte i `Update` og senere hendelser.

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

| Gjeldende verdi | Forrige inndatabilde | Differanse |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Returverdier i modul 0.0.86 [#caveats-in-module-0086]

Navnene på hjelpemetodene for knapper og differansene i CCKs WASM-modul 0.0.86 gir et misvisende inntrykk av hvordan de virker.

| Medlem | Faktisk returverdi |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` så lenge knappen holdes inne, også etter bildet der den ble trykket inn |
| `bool WasButtonDown(CVRButton button)` | `true` hvis knappen ble holdt inne i forrige inndatabilde |
| `bool WasPressedThisFrame(CVRButton button)` | `true` når knappetilstanden endres i dette bildet, både ved trykk og slipp |
| `bool WasReleasedThisFrame(CVRButton button)` | Samme verdi som `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` og de andre differansene | Forrige verdi minus gjeldende verdi, altså med motsatt fortegn av en vanlig differanse |

Sammenlign knappetilstanden i de to bildene for å registrere trykk og slipp.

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

## Overstyring av inndata i verdensskript [#overriding-world-scripts]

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

Verdiene du setter, erstatter spillerens faktiske inndata for det aktuelle inndatabildet, både for bevegelse, blikkretning, hopp, sprint, samhandling og grep. Tre vilkår gjelder. Skriptet må være et verdensskript, minst én skriptkomponent i verdenen må definere `OnInputReady`, og du må sette verdiene inne i `OnInputReady`. Spillet skriver nemlig nye inndata før hvert kall og henter bare verdiene fra skriptet rett etter kallet. I propper og avatarer kompilerer setterne, men de endrer bare skriptets egen kopi av verdiene. Spillet får aldri disse verdiene.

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

Spillet registrerer endringer i knappene for samhandling og grep som trykk og slipp. Hvis du tvinger en knapp til å være trykket inn i ett bilde og sluppet i det neste, registreres et klikk.

## OnInputReady [#oninputready]

`void OnInputReady()` kjører én gang per inndatabilde på alle aktiverte skriptkomponenter som definerer metoden, i alle verdensskript, propskript og avatarskript på klienten. Det er altså en hendelse som gjentas, selv om navnet kan gi inntrykk av at den bare kjører ved oppstart. Hold metoden kort, siden den kjører som del av spillets inndataoppdatering og har samme tidsbudsjett som andre hendelser (se [Grenser](../limits.md)).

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

Strukturen inneholder dataene for ett inndatabilde. Vanligvis leser du verdiene via egenskapene i `CVRInput`.

## Se også [#related]

[Hendelser](../events.md) beskriver `OnInputReady` sammen med de andre hendelsene. Bruk [LocalPlayer.CharacterController](character-controller.md) for å endre bevegelsesfysikken i stedet for inndataene. `UnityEngine.Input` fungerer bare i verdensskript, se [oversikten over UnityEngine](unity-surface.md#input).
