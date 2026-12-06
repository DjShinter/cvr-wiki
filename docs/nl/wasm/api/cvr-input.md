---
title: CVR-invoer
description: "Met CVR.CVRInput kan elk script de bewegingsinvoer, kijkinvoer en knopstatus van de lokale speler uitlezen. Wereldscripts kunnen die invoer ook overschrijven."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Met `CVR.CVRInput` leest een script de invoer van de lokale speler uit, van bewegen, rondkijken, interactie en grijpen tot de actuele knopstatus. Scripts in werelden, props en avatars hebben toegang tot de huidige waarden, die van het vorige invoerframe en de verschillen daartussen. Een wereldscript kan de invoer ook overschrijven met de `Set*`-methoden. Het spel neemt die wijzigingen alleen over uit de wereld-VM en alleen als de wereld `OnInputReady` definieert.

De host kopieert per invoerframe een `CVRInputStruct` naar het geheugen van de module, zodat het script de waarden rechtstreeks kan uitlezen zonder hostfunctie aan te roepen.

## Invoerverwerking per frame [#how-it-works]

De invoermodule `CVRInputModuleWasm` stelt elk frame een `CVRInputStruct` samen met de waarden van de invoerbeheerder. Dat gebeurt in `Update_Interaction`, waarna de invoermodule `OnInputReady` activeert en elke `WasmVM` de gebeurtenis via `CallOnInputReady` afhandelt.

1. Bij de initialisatie roept de VM eenmaal de gastexport `CVR_Input_GetInputPointer()` aan om het geheugenadres van de invoerstatus in de gastmodule op te vragen.
2. Als de VM niet is gecrasht en actieve scriptinstanties heeft, verplaatst de host per invoerframe eerst de vorige struct naar de plek direct achter de huidige struct. Daarna schrijft de host de nieuwe struct op de oorspronkelijke plek.
3. Als de scriptinstanties in de VM `OnInputReady` definiëren, roept de host `CVR_WasmBehaviour_OnInputReady` voor alle actieve scriptinstanties aan.
4. Na die aanroep leest de host de struct uitsluitend uit de wereld-VM (`ScriptContext.RunningInWorld`) terug en wijst die toe aan `CVRInputModuleWasm.Instance.Input`. De module geeft de waarden vervolgens door aan de invoerbeheerder, zodat de wijzigingen doorwerken in de besturing van de speler.

VM’s voor props en avatars doorlopen alleen stap 1 tot en met 3. Wijzigingen blijven daardoor in het geheugen van de eigen VM, terwijl de invoer wel beschikbaar blijft om uit te lezen. Voor propscripts is dit de manier om muisklikken te registreren, omdat `UnityEngine.Input` voor props geen binding heeft en daar altijd `0` of `false` teruggeeft.

## Knoptoewijzing op desktop en in VR [#which-button-is-which]

| Veld en knopbit | Desktop (standaardtoewijzing) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Linkermuisknop (actie Interact) | Trekker van de rechtercontroller |
| `GripRight`, `CVRButton.GripRight` | Rechtermuisknop (actie Grab) | Greepknop van de rechtercontroller |
| `InteractLeft`, `GripLeft` | Geen toewijzing aan muisknoppen | Trekker en greepknop van de linkercontroller |

Op desktop vult `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` de velden voor interactie en de greepknoppen in de invoerbeheerder op basis van de acties `Interact` en `Grab` uit `DesktopControls`, waaraan respectievelijk `<Mouse>/leftButton` en `<Mouse>/rightButton` zijn toegewezen. Deze onderdelen staan allemaal in `Assembly-CSharp.dll`. Op desktop zijn de waarden `0` of `1`, terwijl ze in VR analoog zijn.

`CVRInput` geeft niet door of er een menu openstaat of de speler aan het typen is. Of het spel de waarden voor interactie en de greepknoppen op nul zet zolang een menu de focus heeft, is nog niet bevestigd. Raadpleeg de [handleiding voor propscripts](../prop-scripting.md#read-clicks-on-desktop-and-in-vr) als een prop muisklikken moet negeren die voor een menu bedoeld zijn.

## Invoerwaarden [#reading]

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

Tijdens `Update` en latere gebeurtenissen zijn de waarden al bijgewerkt met de invoer uit het meest recente invoerframe.

## Afwijkende retourwaarden in module 0.0.86 [#caveats-in-module-0086]

In versie 0.0.86 van de CCK WASM-module geven de hulpfuncties andere waarden terug dan hun namen suggereren.

| API-element | Werkelijke retourwaarde |
| --- | --- |
| `GetButtonDown(b)` | `true` zolang de knop in het huidige frame ingedrukt is, dus ook in de frames na het indrukken |
| `WasButtonDown(b)` | `true` als de knop tijdens het vorige invoerframe ingedrukt was |
| `WasPressedThisFrame(b)` | `true` zodra de knopstatus in dit frame verandert, zowel bij indrukken als bij loslaten |
| `WasReleasedThisFrame(b)` | Dezelfde retourwaarde als `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` en de overige verschillen | De vorige waarde min de huidige, dus met het omgekeerde teken van de gebruikelijke berekening (huidig min vorig) |

Vergelijk de knopstatus van het huidige frame met die van het vorige frame om vast te stellen of de speler de knop heeft ingedrukt of losgelaten.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Knopbits [#buttons]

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

Ook in het spel zelf heeft `CVRButton` deze waarden.

## Overschrijven van invoer in wereldscripts [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

De setters werken de struct in het gastgeheugen bij. Alleen als het script in de wereld-VM draait en minstens één scriptinstantie in de wereld `OnInputReady` definieert, neemt het spel de gewijzigde invoer over. De host leest de struct namelijk pas terug nadat de aanroepen voor die gebeurtenis zijn afgehandeld.

Stel de waarden ook binnen `OnInputReady` in, want de host schrijft vóór elke verwerking van die gebeurtenis de nieuwste invoer naar de struct. Waarden die in `Update` zijn ingesteld, gaan daardoor bij het volgende invoerframe verloren.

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

De invoermodule leidt uit veranderingen in de knopstatus af wanneer een interactie- of greepknop wordt ingedrukt of losgelaten. Als een script de knopstatus één frame op ingedrukt zet en het volgende frame weer op losgelaten, registreert de module eerst het indrukken en daarna het loslaten.

## OnInputReady [#oninputready]

De naam kan aan een eenmalige initialisatie doen denken. De host roept `void OnInputReady()` in elke VM echter eenmaal per invoerframe aan voor elke scriptinstantie die de methode definieert. Houd de afhandeling kort, want ze vindt plaats tijdens de invoerverwerking en heeft hetzelfde rekenbudget per aanroep als andere gebeurtenissen (zie [Limieten](../limits.md)).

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

De host kopieert de huidige invoer volgens deze indeling naar het gastgeheugen, met de kopie van het vorige frame direct erachter. Lees de waarden doorgaans uit via de eigenschappen van `CVRInput`.

## Verwante onderwerpen [#related]

De pagina [Gebeurtenissen](../events.md) beschrijft wanneer en hoe de host `OnInputReady` aanroept. Gebruik [LocalPlayer.CharacterController](character-controller.md) als de bewegingsfysica zelf moet veranderen. De pagina [Beschikbare bindings](bindings-surface.mdx) vermeldt dat alleen wereldscripts een binding voor `UnityEngine.Input` hebben.
