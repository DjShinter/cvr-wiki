---
title: CVR:s insignaler
description: "Med CVR.CVRInput kan alla skript läsa av den lokala spelarens insignaler för rörelse och blick samt knappläget. Världsskript kan också åsidosätta värdena."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Med `CVR.CVRInput` kan skript i världar, props och avatarer läsa av den lokala spelarens insignaler för rörelse, blick, interaktion och grepp samt knappläget. Skriptet kan också läsa värdena från föregående bildruta och skillnaden mellan bildrutorna. Ett världsskript kan åsidosätta insignalerna med metoderna `Set*`, men ändringarna når bara spelet från världens virtuella maskin (VM) och bara om världen definierar `OnInputReady`.

Värden kopierar en `CVRInputStruct` till modulens minne varje gång insignalerna uppdateras, så skriptet kan läsa värdena direkt utan värdanrop.

## Insignalernas väg genom spelet [#how-it-works]

Varje bildruta sammanställer spelets `CVRInputModuleWasm` en `CVRInputStruct` av värdena från inmatningshanteraren i `Update_Interaction` och utlöser sedan `OnInputReady`. Varje `WasmVM` hanterar händelsen i `CallOnInputReady`. När den virtuella maskinen har utfört steg 1 sköter värden resten vid varje uppdatering av insignalerna.

1. Anropa den exporterade funktionen `CVR_Input_GetInputPointer()` en gång när den virtuella maskinen initieras för att hitta platsen i modulens minne där insignalernas tillstånd lagras.
2. Flytta den gamla strukturen till platsen direkt efter den aktuella och skriv sedan den nya strukturen. Detta sker bara om den virtuella maskinen har aktiva skriptkomponenter och inte har kraschat.
3. Kontrollera om den virtuella maskinens skriptkomponenter definierar `OnInputReady` och anropa i så fall `CVR_WasmBehaviour_OnInputReady` för alla aktiva skriptkomponenter.
4. Läs efter anropet tillbaka strukturen enbart från världens virtuella maskin (`ScriptContext.RunningInWorld`) och tilldela den till `CVRInputModuleWasm.Instance.Input`. Modulen för sedan över värdena till inmatningshanteraren så att de åsidosatta värdena styr spelarfiguren.

För props och avatarer utförs bara steg 1 till 3, så alla värden som skripten skriver stannar i den egna virtuella maskinens minne och når aldrig spelet. Skripten kan fortfarande läsa av insignalerna. Det är så propskript läser av klick, eftersom `UnityEngine.Input` helt saknar bindning för props och alltid returnerar `0` eller `false` där.

## Knappbindningar i skrivbordsläge och VR [#which-button-is-which]

| Fält och motsvarande bit i knappmasken | Skrivbordsläge (standardbindningar) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Vänster musknapp (åtgärden Interact) | Avtryckaren på höger handkontroll |
| `GripRight`, `CVRButton.GripRight` | Höger musknapp (åtgärden Grab) | Greppknappen på höger handkontroll |
| `InteractLeft`, `GripLeft` | Ingen musbindning | Avtryckaren och greppknappen på vänster handkontroll |

I skrivbordsläget hämtar `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` värdena för inmatningshanterarens interaktions- och greppfält från åtgärderna `Interact` och `Grab` i `DesktopControls`. Åtgärderna är bundna till `<Mouse>/leftButton` respektive `<Mouse>/rightButton`. Koden för hela kopplingen finns i `Assembly-CSharp.dll`. I skrivbordsläget är värdena `0` eller `1`, medan de i VR är analoga.

`CVRInput` har inga värden som visar om en meny är öppen eller om spelaren skriver. Det är ännu inte bekräftat om spelet nollställer värdena för interaktion och grepp när en meny har fokus. [Guiden till propskript](../prop-scripting.md#read-clicks-on-desktop-and-in-vr) beskriver hur ett propskript kan bortse från klick som är avsedda för en meny.

## Avläsning av insignaler [#reading]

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

| Aktuell bildruta | Föregående bildruta | Skillnad mellan bildrutorna |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

I `Update` och i händelser som följer därefter är värdena redan aktuella eftersom de kommer från den senaste uppdateringen av insignalerna.

## Avvikelser i WASM-modul 0.0.86 [#caveats-in-module-0086]

Namnen på hjälpmetoderna i CCK:s WASM-modul 0.0.86 ger en missvisande bild av vilka värden metoderna returnerar.

| Medlem | Returvärde |
| --- | --- |
| `GetButtonDown(b)` | `true` i varje bildruta där knappen är nedtryckt, även när den redan hölls nere i föregående bildruta |
| `WasButtonDown(b)` | `true` om knappen var nedtryckt föregående gång insignalerna uppdaterades |
| `WasPressedThisFrame(b)` | `true` vid varje ändring av knappläget i den aktuella bildrutan, både vid nedtryckning och vid släpp |
| `WasReleasedThisFrame(b)` | Samma returvärde som för `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` och övriga skillnadsvärden | Värdet i föregående bildruta minus det aktuella värdet, med omvänt tecken jämfört med den vanliga differensen |

För att avgöra om en knapp just har tryckts ned eller släppts jämför skriptet knappläget i de två bildrutorna.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Knappar [#buttons]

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

Samma värden används i spelets egen uppräkningstyp `CVRButton`.

## Åsidosättning av insignaler i världsskript [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Skrivmetoderna uppdaterar strukturen i modulens minne. Värden läser tillbaka strukturen först efter händelseanropet, så för att ändringarna ska få effekt måste skriptet köras i världens virtuella maskin och minst en av världens skriptkomponenter definiera `OnInputReady`.

Skriptet behöver också sätta värdena i `OnInputReady`, eftersom värden skriver över strukturen med nya insignaler före varje händelseanrop. Värden som sätts i `Update` försvinner därför vid nästa uppdatering av insignalerna.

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

Inmatningsmodulen avgör när interaktions- och greppknapparna trycks ned eller släpps utifrån övergångarna mellan knapplägena. Om skriptet sätter en knapp till nedtryckt i en bildruta och släppt i nästa registrerar modulen först en knapptryckning och sedan ett knappsläpp.

## OnInputReady [#oninputready]

Vid varje uppdatering av insignalerna körs `void OnInputReady()` en gång för varje skriptkomponent som definierar metoden, oavsett virtuell maskin. Händelsen återkommer alltså under körningen, även om namnet kan låta som en engångshändelse vid initiering. Metoden bör hållas kort eftersom den körs mitt i uppdateringen av insignalerna och har samma beräkningsbudget per anrop som andra händelser (se [Gränser](../limits.md)).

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

Värden kopierar strukturen med den här layouten till modulens minne och placerar kopian från föregående bildruta direkt efter den aktuella. Skript läser normalt värdena via egenskaperna i `CVRInput` i stället för direkt ur strukturen.

## Vidare läsning [#related]

På sidan [Händelser](../events.md) beskrivs `OnInputReady` och hur händelsen anropas. [LocalPlayer.CharacterController](character-controller.md) används för att ändra själva rörelsefysiken i stället för insignalerna. Enligt [Bindningsöversikten](bindings-surface.mdx) finns bindningen för `UnityEngine.Input` bara för världsskript.
