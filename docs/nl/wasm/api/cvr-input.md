---
title: CVR-invoer
description: "Met CVR.CVRInput lees je in elk script de beweging, kijkrichting en knopstatus van de lokale speler. Een wereldscript kan die invoer ook overschrijven."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Met `CVR.CVRInput` lees je de invoer van de lokale speler. Je kunt de beweging, kijkrichting, interactie, greepknoppen en knopstatus uitlezen, net als de waarden van het vorige frame en de verschillen tussen beide frames. Dat werkt in werelden, props en avatars. Met de `Set*`-methoden kun je de invoer ook overschrijven. Het spel neemt de gewijzigde waarden alleen over uit de wereld-VM, en alleen als de wereld `OnInputReady` definieert.

De host kopieert elk invoerframe een `CVRInputStruct` naar het geheugen van je module. Uitlezen kost daardoor geen hostaanroep.

## Hoe het werkt

De `CVRInputModuleWasm` van het spel bouwt elk frame een `CVRInputStruct` op met de waarden uit de invoerbeheerder. Dat gebeurt in `Update_Interaction`, waarna de module `OnInputReady` activeert. Elke `WasmVM` handelt die gebeurtenis af in `CallOnInputReady`.

1. Bij het opstarten roept de VM de gastexport `CVR_Input_GetInputPointer()` één keer aan om te bepalen waar de gast zijn invoerstatus bewaart.
2. Elk invoerframe verplaatst de host de vorige struct naar de plek direct achter de huidige struct en schrijft daarna de nieuwe struct. Dit gebeurt als de VM niet is gecrasht en actieve behaviours heeft.
3. Als de behaviours van de VM `OnInputReady` definiëren, roept de host `CVR_WasmBehaviour_OnInputReady` aan voor alle actieve behaviours.
4. Na die aanroep leest de host de struct alleen voor de wereld-VM (`ScriptContext.RunningInWorld`) terug en wijst die toe aan `CVRInputModuleWasm.Instance.Input`. De module schrijft de waarden vervolgens naar de invoerbeheerder, zodat je met die waarden de speler bestuurt.

VM’s van props en avatars doorlopen alleen stap 1 tot en met 3. Alles wat ze schrijven blijft daardoor in hun eigen geheugen. Uitlezen werkt wel. Zo lees je in een propscript muisklikken uit, want `UnityEngine.Input` heeft voor props geen binding en geeft er altijd `0` of `false` terug.

## Welke knop hoort bij welk veld?

| Veld en knopbit | Desktop (standaardbediening) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Linkermuisknop (de actie Interact) | Trekker op de rechtercontroller |
| `GripRight`, `CVRButton.GripRight` | Rechtermuisknop (de actie Grab) | Greepknop op de rechtercontroller |
| `InteractLeft`, `GripLeft` | Geen muisbediening | Trekker en greepknop op de linkercontroller |

De desktopbediening komt uit `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`. Die module vult de velden voor interactie en de greepknoppen in de invoerbeheerder met de acties `Interact` en `Grab` uit `DesktopControls`. Die zijn gekoppeld aan `<Mouse>/leftButton` en `<Mouse>/rightButton`. Dit zit allemaal in `Assembly-CSharp.dll`. Op desktop zijn de waarden `0` of `1`. In VR zijn ze analoog.

`CVRInput` geeft niet aan of er een menu openstaat of dat de speler aan het typen is. Het is nog niet bevestigd of het spel de waarden voor interactie en de greepknoppen op nul zet zolang een menu focus heeft. Als een prop klikken voor een menu moet negeren, lees dan de [handleiding voor propscripts](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Invoer uitlezen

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

| Huidig frame | Vorig frame | Verschil |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Je leest de waarden van het meest recente invoerframe. In `Update` en latere gebeurtenissen zijn ze dus al bijgewerkt.

## Aandachtspunten in module 0.0.86

De namen van de hulpfuncties in CCK WASM-module 0.0.86 kunnen je op het verkeerde been zetten. Dit zijn hun retourwaarden.

| Lid | Retourwaarde |
| --- | --- |
| `GetButtonDown(b)` | `true` in elk frame waarin je de knop ingedrukt houdt |
| `WasButtonDown(b)` | `true` als de knop in het vorige invoerframe ingedrukt was |
| `WasPressedThisFrame(b)` | `true` als de knopstatus in dit frame verandert, dus zowel bij indrukken als bij loslaten |
| `WasReleasedThisFrame(b)` | Dezelfde waarde als `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` en de andere verschillen | De waarde van het vorige frame min die van het huidige frame. Het teken is dus omgekeerd ten opzichte van een gebruikelijk verschil. |

Vergelijk de knopstatus in beide frames om te zien of de speler de knop indrukt of loslaat.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Knoppen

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

De `CVRButton` van het spel zelf heeft dezelfde waarden.

## Invoer overschrijven (wereldscripts)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

De setters schrijven naar de struct in het gastgeheugen. Om die waarden in het spel te gebruiken, moet je script in de wereld-VM draaien en moet minstens één behaviour in de wereld `OnInputReady` definiëren. Pas na die aanroep leest de host de struct terug.

Stel de waarden ook binnen `OnInputReady` in. De host overschrijft de struct vóór elke aanroep met nieuwe invoer. Alles wat je in `Update` instelt, is daardoor bij het volgende invoerframe weg.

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

De invoermodule registreert indrukken en loslaten zodra de status van een interactieknop of greepknop verandert. Zet je een knop één frame aan en het volgende frame weer uit, dan registreert de module eerst het indrukken en daarna het loslaten.

## OnInputReady

`void OnInputReady()` draait elk invoerframe één keer op elke behaviour die de methode definieert, in elke VM. Houd de methode kort. De host roept haar aan tijdens het verwerken van de invoer, met hetzelfde rekenbudget per aanroep als andere gebeurtenissen (zie [Limieten](../limits.md)).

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

Dit is de indeling die de host naar het gastgeheugen kopieert, met de kopie van het vorige frame direct erachter. Gebruik doorgaans de eigenschappen van `CVRInput` om die waarden uit te lezen.

## Zie ook

[Gebeurtenissen](../events.md) beschrijft wanneer en hoe de host `OnInputReady` aanroept. Met [LocalPlayer.CharacterController](character-controller.md) pas je de bewegingsfysica zelf aan. In [Beschikbare bindings](bindings-surface.mdx) zie je dat `UnityEngine.Input` alleen voor wereldscripts is gebonden.
