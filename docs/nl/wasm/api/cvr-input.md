---
title: CVR-invoer
description: "CVR.CVRInput leest bewegings- en kijkinvoer en knopstatus van de lokale speler in wereld-, prop- en avatarscripts. Wereldscripts kunnen die overschrijven."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Met `CVR.CVRInput` leest een script de besturing van de lokale speler uit: bewegen, rondkijken, interactie, grijpen, springen en sprinten, inclusief de waarden van het vorige invoerframe. De waarden zijn zonder extra kosten beschikbaar in wereldscripts, propscripts en avatarscripts, omdat het spel ze eenmaal per invoerframe aan het script doorgeeft. Een wereldscript kan de invoer ook overschrijven.

## Herkomst van de invoer [#whose-input-you-read]

`CVRInput` geeft altijd de invoer van de speler achter de lokale computer terug. Een propscript of avatarscript draait op elke client die de prop of avatar heeft geladen en de scripts ervan toestaat. Elke kopie leest dus de besturing van de eigen lokale speler uit, ongeacht wie de prop heeft gespawnd of de avatar draagt. Bepaal eerst welke kopie op de invoer moet reageren.

| Script op | Alleen reageren voor | Controle |
| --- | --- | --- |
| Een prop | De speler die de prop heeft gespawnd | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| Een avatar | De speler die de avatar draagt | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| Een wereld | Elke speler op de eigen client | Geen controle nodig |

Dit propscript telt klikken met de trekker uitsluitend voor de speler die de prop heeft gespawnd.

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

## Knoptoewijzing op desktop en in VR [#which-button-is-which]

| Veld en knop | Desktopmodus | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Linkermuisknop (Interact) | Trekker van de rechtercontroller |
| `GripRight`, `CVRButton.GripRight` | Rechtermuisknop (Grab) | Greepknop van de rechtercontroller |
| `InteractLeft`, `GripLeft` | Geen toewijzing aan de muis | Trekker en greepknop van de linkercontroller |
| `CVRButton.Jump` | Spatiebalk | De knop die op de controller aan springen is toegewezen |
| `CVRButton.Sprint` | Shift | De knop die op de controller aan sprinten is toegewezen |
| `Movement` | Bewegingstoetsen | Bewegingsstick |
| `Look` | Muisbeweging | Stick om te draaien |

In desktopmodus zijn de waarden voor interactie en grijpen `0` of `1`, terwijl ze in VR analoog zijn en van 0 tot 1 lopen. De kolom Desktopmodus toont de vaste toetsenbord- en muistoewijzingen van het spel. Deze zijn in de huidige spelbuild niet aanpasbaar. Als een speler Keyboard Sprint Mode op Always instelt, blijft Sprint continu actief, waardoor `CVRButton.Sprint` kan aangeven dat de toets is ingedrukt terwijl Shift niet wordt ingedrukt. `CVRInput` geeft niet door of er een menu openstaat of de speler aan het typen is. De [handleiding voor propscripts](../prop-scripting.md) beschrijft hoe een prop klikken kan negeren die voor een menu bedoeld zijn.

## Invoerwaarden [#reading]

De waarden komen uit het meest recente invoerframe en zijn dus actueel in `Update` en latere gebeurtenissen.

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

| Huidige waarde | Vorig invoerframe | Verschil |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Afwijkend gedrag in module 0.0.86 [#caveats-in-module-0086]

De hulpfuncties voor knoppen en de verschilwaarden in CCK WASM-module 0.0.86 werken anders dan hun namen suggereren.

| API-element | Werkelijke retourwaarde |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` zolang de knop ingedrukt blijft, ook na het frame waarin de knop is ingedrukt |
| `bool WasButtonDown(CVRButton button)` | `true` als de knop in het vorige invoerframe ingedrukt was |
| `bool WasPressedThisFrame(CVRButton button)` | `true` als de knopstatus in dit frame verandert, zowel bij indrukken als bij loslaten |
| `bool WasReleasedThisFrame(CVRButton button)` | Dezelfde waarde als `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` en de overige verschilwaarden | De vorige waarde min de huidige waarde, dus met het omgekeerde teken van een gebruikelijke verschilwaarde |

Vergelijk de huidige en vorige knopstatus om indrukken en loslaten te detecteren.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Knoppen [#buttons]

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

## Invoeroverschrijving (wereldscripts) [#overriding-world-scripts]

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

De ingestelde waarden vervangen de werkelijke invoer van de speler voor dat invoerframe, waaronder beweging, kijkrichting, springen, sprinten en de waarden voor interactie en grijpen. Er gelden drie voorwaarden. Het script moet een wereldscript zijn, minstens één scriptinstantie van de wereld moet `OnInputReady` definiëren en het instellen van de waarden moet binnen `OnInputReady` gebeuren. Het spel schrijft namelijk vóór elke aanroep nieuwe invoerwaarden en leest de gewijzigde waarden alleen direct na afloop terug. In props en avatars compileren de setters wel, maar ze wijzigen uitsluitend de eigen kopie van de waarden in het script. Het spel neemt die wijzigingen nooit over.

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

Het spel interpreteert veranderingen van de interactie- en greepknoppen als indrukken en loslaten. Zo ontstaat een klik als een script een knop het ene frame aanzet en het volgende frame uitzet.

## OnInputReady [#oninputready]

`void OnInputReady()` wordt eenmaal per invoerframe uitgevoerd voor elke ingeschakelde scriptinstantie die deze methode definieert, in alle wereldscripts, propscripts en avatarscripts op de client. Ondanks de naam is het dus een terugkerende gebeurtenis. De methode draait tijdens de invoerverwerking van het spel en heeft hetzelfde tijdsbudget als andere gebeurtenissen (zie [Limieten](../limits.md)). Houd de uitvoering daarom kort.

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

Deze struct bevat de gegevens van één invoerframe. Normaal gesproken volstaat het uitlezen van de eigenschappen van `CVRInput`.

## Verwante onderwerpen [#related]

De pagina [Gebeurtenissen](../events.md) behandelt `OnInputReady` samen met de overige gebeurtenissen. Gebruik [LocalPlayer.CharacterController](character-controller.md) om de bewegingsfysica zelf te wijzigen. `UnityEngine.Input` werkt alleen in wereldscripts, zie [Beschikbare UnityEngine-API](unity-surface.md#input).
