---
title: CVR:s insignaler
description: "Med CVR.CVRInput kan världs-, prop- och avatarskript läsa av den lokala spelarens rörelse, blick och knappläge. Världsskript kan även åsidosätta värdena."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Med `CVR.CVRInput` kan ett skript läsa av hur spelaren vid den egna datorn använder sina kontroller för rörelse, blick, interaktion, grepp, hopp och sprint, inklusive värdena från föregående bildruta för insignalerna. Avläsningen fungerar i världs-, prop- och avatarskript och kostar ingen beräkningstid för anrop eftersom spelet överför värdena till skriptet en gång per uppdatering av insignalerna. Världsskript kan även åsidosätta insignalerna.

## Spelaren som insignalerna tillhör [#whose-input-you-read]

`CVRInput` ger alltid värden för spelaren vid den egna datorn. Ett prop- eller avatarskript körs på varje klient som har innehållet inläst och tillåter skriptkörning. Varje skriptkopia läser därför av den lokala spelarens kontroller, oavsett vem som spawnade propen eller bär avataren. Följande kontroller avgör vilken skriptkopia som ska reagera på insignalerna.

| Skript på | Reagerar bara för | Kontroll |
| --- | --- | --- |
| En prop | Spelaren som spawnade propen | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| En avatar | Spelaren som bär avataren | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| En värld | Varje spelare på den egna klienten | Ingen kontroll behövs |

Det här propskriptet räknar klick med avtryckaren enbart för spelaren som spawnade propen.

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

## Knappbindningar [#which-button-is-which]

| Fält och knapp | Skrivbordsläge | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Vänster musknapp (Interact) | Avtryckaren på höger handkontroll |
| `GripRight`, `CVRButton.GripRight` | Höger musknapp (Grab) | Greppknappen på höger handkontroll |
| `InteractLeft`, `GripLeft` | Används inte av musen | Avtryckaren och greppknappen på vänster handkontroll |
| `CVRButton.Jump` | Mellanslag | Handkontrollens bindning för hopp |
| `CVRButton.Sprint` | Skift | Handkontrollens bindning för sprint |
| `Movement` | Rörelsetangenterna | Rörelsespaken |
| `Look` | Musrörelser | Vridspaken |

I skrivbordsläget är värdena för interaktion och grepp `0` eller `1`, medan de i VR är analoga och kan variera mellan 0 och 1. Kolumnen för skrivbordsläge visar spelets fasta tangentbords- och musbindningar, som inte går att ändra i den aktuella spelbuilden. Om spelaren ställer in Keyboard Sprint Mode på Always hålls sprintknappen nere hela tiden, så `CVRButton.Sprint` kan ange att knappen är nedtryckt även när Skift inte hålls nere. `CVRInput` saknar uppgifter om huruvida en meny är öppen eller spelaren skriver text. [Guiden till propskript](../prop-scripting.md) visar hur en prop kan undvika att reagera på klick i en meny.

## Avläsning av insignaler [#reading]

Värdena kommer från den senaste uppdateringen av insignalerna och är därför aktuella i `Update` och efterföljande händelser.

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

| Aktuellt värde | Föregående bildruta | Differens |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Avvikelser i modul 0.0.86 [#caveats-in-module-0086]

Hjälpmetoderna för knappar och differensvärdena i CCK:s WASM-modul 0.0.86 fungerar annorlunda än namnen antyder.

| Medlem | Faktiskt returvärde |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` under hela tiden som knappen hålls nere, även efter bildrutan då den trycktes ned |
| `bool WasButtonDown(CVRButton button)` | `true` om knappen hölls nere i föregående bildruta för insignalerna |
| `bool WasPressedThisFrame(CVRButton button)` | `true` när knappläget ändrades i den aktuella bildrutan, både vid nedtryckning och när knappen släpps |
| `bool WasReleasedThisFrame(CVRButton button)` | Samma värde som `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` och övriga differensvärden | Föregående värde minus det aktuella värdet, alltså med omvänt tecken jämfört med en vanlig differens |

För att avgöra om en knapp trycks ned eller släpps jämför skriptet knappläget i de båda bildrutorna.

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

## Åsidosättning (världsskript) [#overriding-world-scripts]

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

De angivna värdena ersätter spelarens faktiska insignaler under den aktuella bildrutan. Det gäller rörelse, blick, hopp, sprint samt värdena för interaktion och grepp. Tre villkor gäller. Skriptet måste vara ett världsskript, minst en av världens skriptkomponenter måste definiera `OnInputReady` och värdena måste anges inuti `OnInputReady`, eftersom spelet skriver aktuella insignaler före varje anrop och bara läser tillbaka skriptets värden direkt efteråt. I props och avatarer går skrivmetoderna att kompilera, men de ändrar bara skriptets egen kopia av värdena och når aldrig spelet.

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

Spelet tolkar ändringar av interaktions- och greppknapparnas tillstånd som nedtryckningar och släpp. Ett skript kan därför skapa ett klick genom att hålla en knapp nere under en bildruta och släppa den i nästa.

## OnInputReady [#oninputready]

`void OnInputReady()` körs en gång per uppdatering av insignalerna på varje aktiverad skriptkomponent som definierar metoden, i alla världs-, prop- och avatarskript på klienten. Trots namnet är det alltså en återkommande händelse. Metoden körs under spelets uppdatering av insignalerna med samma tidsbudget som övriga händelser (se [Begränsningar](../limits.md)), så håll körningen kort.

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

Strukturen innehåller värdena från en bildruta för insignalerna. Normalt läser skriptet av egenskaperna i `CVRInput` i stället.

## Vidare läsning [#related]

Sidan [Händelser](../events.md) beskriver `OnInputReady` tillsammans med övriga händelser. För att ändra rörelsefysiken i stället för insignalerna används [LocalPlayer.CharacterController](character-controller.md). `UnityEngine.Input` fungerar bara i världsskript, se [Tillgängliga delar av UnityEngine](unity-surface.md#input).
