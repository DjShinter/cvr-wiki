---
title: CVR:s insignaler
description: "Med CVR.CVRInput kan du läsa av den lokala spelarens rörelser, blick och knappläge i alla skript. Världsskript kan också åsidosätta värdena."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Med `CVR.CVRInput` kan du läsa av hur den lokala spelaren styr rörelse, blick, interaktion och grepp. Du kan också läsa av knappläget samt värdena från föregående bildruta och skillnaden mellan bildrutorna. Avläsningen fungerar i världar, props och avatarer. Ett världsskript kan även åsidosätta insignalerna med metoderna `Set*`. Spelet tar bara emot de ändrade värdena från världens VM, och bara om världen definierar `OnInputReady`.

Vid varje uppdatering av insignalerna kopierar värden en `CVRInputStruct` till modulens minne. Därför kan du läsa av värdena direkt utan att anropa någon värdfunktion.

## Så fungerar det

Spelets `CVRInputModuleWasm` hämtar värden från inmatningshanteraren och bygger en `CVRInputStruct` i `Update_Interaction` varje bildruta. Sedan utlöser den `OnInputReady`. Varje `WasmVM` hanterar händelsen i `CallOnInputReady`.

1. När den virtuella maskinen startar anropar den modulens exporterade funktion `CVR_Input_GetInputPointer()` en gång för att hitta platsen där modulen lagrar sina insignaler.
2. Varje gång insignalerna uppdateras flyttar värden föregående struktur till platsen direkt efter den aktuella och skriver sedan den nya strukturen. Det sker om den virtuella maskinen har aktiva skriptkomponenter och inte har kraschat.
3. Om skriptkomponenterna i den virtuella maskinen definierar `OnInputReady` anropar värden `CVR_WasmBehaviour_OnInputReady` för alla aktiva skriptkomponenter.
4. Efter anropet läser värden tillbaka strukturen enbart för världens VM (`ScriptContext.RunningInWorld`) och tilldelar den till `CVRInputModuleWasm.Instance.Input`. Modulen skriver sedan värdena till inmatningshanteraren så att de värden du anger styr spelaren.

För props och avatarer körs bara steg 1 till 3. Det som skripten skriver stannar därför i den egna virtuella maskinens minne. De kan fortfarande läsa av värdena. Ett propskript läser av klick på det här sättet eftersom `UnityEngine.Input` saknar bindning för props och alltid ger `0` eller `false` där.

## Vilken knapp motsvarar vilket fält?

| Fält och knappbit | Skrivbordsläge (standardbindningar) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Vänster musknapp (åtgärden Interact) | Avtryckaren på höger handkontroll |
| `GripRight`, `CVRButton.GripRight` | Höger musknapp (åtgärden Grab) | Greppknappen på höger handkontroll |
| `InteractLeft`, `GripLeft` | Styrs inte med musen | Avtryckaren och greppknappen på vänster handkontroll |

I skrivbordsläget sköts knappmappningen av `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`. Den fyller i inmatningshanterarens fält för interaktion och grepp med värden från åtgärderna `Interact` och `Grab` i `DesktopControls`, som är bundna till `<Mouse>/leftButton` och `<Mouse>/rightButton`. Allt detta finns i `Assembly-CSharp.dll`. I skrivbordsläget är värdena `0` eller `1`. I VR är de analoga.

`CVRInput` anger inte om en meny är öppen eller om spelaren skriver. Det är oklart om spelet redan nollställer värdena för interaktion och grepp när en meny har fokus. Om en prop behöver ignorera klick som är avsedda för en meny, se [Guiden till propskript](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Läsa av insignaler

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

| Aktuell bildruta | Föregående bildruta | Skillnad |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Värdena kommer från den senaste uppdateringen av insignalerna och är därför aktuella i `Update` och senare händelser.

## Avvikelser i modul 0.0.86

I WASM-modulen 0.0.86 för CCK beter sig hjälpmetoderna annorlunda än namnen antyder. Tabellen visar vad de faktiskt returnerar.

| Medlem | Returvärde |
| --- | --- |
| `GetButtonDown(b)` | `true` under alla bildrutor då knappen hålls nedtryckt |
| `WasButtonDown(b)` | `true` om knappen hölls nedtryckt vid föregående uppdatering av insignalerna |
| `WasPressedThisFrame(b)` | `true` när knappen ändrar läge i den aktuella bildrutan, både när den trycks ned och när den släpps |
| `WasReleasedThisFrame(b)` | samma värde som `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` och övriga skillnadsvärden | värdet från föregående bildruta minus värdet från den aktuella, vilket ger motsatt tecken mot den vanliga beräkningen |

Jämför knappläget i de två bildrutorna för att se när spelaren trycker ned eller släpper en knapp.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Knappar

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

Spelets egen `CVRButton` har samma värden.

## Åsidosätta insignaler (världsskript)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Sättmetoderna skriver till strukturen i modulens minne. För att spelet ska använda värdena måste skriptet köras i världens VM, och minst en av världens skriptkomponenter måste definiera `OnInputReady`. Värden läser tillbaka strukturen först efter händelseanropet.

Sätt även värdena i `OnInputReady`. Värden skriver över strukturen med nya insignaler före varje anrop, så det du sätter i `Update` försvinner nästa gång insignalerna uppdateras.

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

Inmatningsmodulen registrerar när interaktions- och greppknapparna växlar läge. Om du tvingar en knapp att vara nedtryckt i en bildruta och släppt i nästa får du först en knapptryckning och sedan ett knappsläpp.

## OnInputReady

`void OnInputReady()` körs vid varje uppdatering av insignalerna på alla skriptkomponenter som definierar metoden, i alla virtuella maskiner. Du kan därför inte använda händelsen för initiering som bara ska ske en gång. Håll metoden kort. Den körs under uppdateringen av insignalerna och har samma beräkningsbudget per anrop som andra händelser (se [Gränser](../limits.md)).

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

Värden kopierar strukturen med den här layouten till modulens minne. Kopian från föregående bildruta ligger direkt efter den aktuella. Normalt läser du av värdena via egenskaperna på `CVRInput`.

## Relaterat

[Händelser](../events.md) beskriver `OnInputReady` och hur händelsen anropas. Om du vill ändra rörelsefysiken kan du använda [LocalPlayer.CharacterController](character-controller.md). [Bindningsöversikten](bindings-surface.mdx) visar att `UnityEngine.Input` bara är bunden för världsskript.
