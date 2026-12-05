---
title: CVR:n syötteet
description: "CVR.CVRInput lukee paikallisen pelaajan liike- ja katselusyötteet sekä painikkeiden tilan kaikissa skripteissä. Maailman skripti voi korvata nämä arvot."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

`CVR.CVRInput`-rajapinnalla voit lukea paikallisen pelaajan liike-, katselu-, vuorovaikutus- ja tarttumissyötteet sekä painikkeiden tilan. Saat myös edellisen syötepäivityksen arvot ja niiden erot nykyisiin arvoihin. Lukeminen toimii maailmoissa, esineissä ja avatareissa. Voit korvata syötteitä `Set*`-metodeilla, mutta korvaavat arvot välittyvät peliin vain maailman virtuaalikoneesta ja vain, jos maailmassa on määritelty `OnInputReady`.

Rajapinta ei käytä isäntäfunktioita. Isäntä kopioi jokaisella syötepäivityksellä `CVRInputStruct`-tietuerakenteen moduulisi muistiin, joten arvojen lukemisesta ei aiheudu lisäkustannuksia.

## Näin syötteet välittyvät

Pelin `CVRInputModuleWasm` kokoaa syötteenhallinnan arvoista joka ruudulla `CVRInputStruct`-tietuerakenteen. Tämä tapahtuu `Update_Interaction`-metodissa, joka laukaisee sitten `OnInputReady`-tapahtuman. Jokainen `WasmVM` käsittelee tapahtuman `CallOnInputReady`-metodissa.

1. Alustuksessa virtuaalikone kutsuu kerran vierasmoduulin vientifunktiota `CVR_Input_GetInputPointer()` selvittääkseen, missä moduuli säilyttää syötteen tilan.
2. Jos virtuaalikone on toimintakunnossa ja sillä on aktiivisia käyttäytymiskomponentteja, isäntä siirtää jokaisella syötepäivityksellä edellisen tietuerakenteen sille varattuun muistipaikkaan heti nykyisen perään ja kirjoittaa sitten uuden tietuerakenteen.
3. Jos virtuaalikoneen käyttäytymiskomponenteissa on määritelty `OnInputReady`, isäntä kutsuu `CVR_WasmBehaviour_OnInputReady`-funktiota kaikille aktiivisille käyttäytymiskomponenteille.
4. Kutsun jälkeen isäntä lukee tietuerakenteen takaisin vain maailman virtuaalikoneesta (`ScriptContext.RunningInWorld`) ja sijoittaa sen kohtaan `CVRInputModuleWasm.Instance.Input`. Moduuli kirjoittaa arvot syötteenhallintaan, jolloin asettamasi arvot ohjaavat pelaajaa.

Esineiden ja avatarien virtuaalikoneissa suoritetaan vain vaiheet 1, 2 ja 3. Niiden kirjoittamat arvot jäävät niiden omaan muistiin. Voit silti lukea syötteitä. Käytä tätä rajapintaa napsautusten lukemiseen esineen skriptissä, sillä `UnityEngine.Input` ei ole sidottu esineille ja palauttaa niissä aina arvon `0` tai `false`.

## Painikkeiden vastaavuudet

| Kenttä ja painikebitti | Työpöytätila (oletussidonnat) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Hiiren vasen painike (Interact-toiminto) | Oikean ohjaimen liipaisin |
| `GripRight`, `CVRButton.GripRight` | Hiiren oikea painike (Grab-toiminto) | Oikean ohjaimen tarttumispainike |
| `InteractLeft`, `GripLeft` | Hiiri ei ohjaa näitä | Vasemman ohjaimen liipaisin ja tarttumispainike |

Työpöytätilassa `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` päivittää syötteenhallinnan vuorovaikutus- ja tarttumiskenttiä toimintojen `Interact` ja `Grab` arvoilla. `DesktopControls` sitoo nämä toiminnot hiiren painikkeisiin `<Mouse>/leftButton` ja `<Mouse>/rightButton`. Nämä määrittelyt ovat kaikki kokoonpanossa `Assembly-CSharp.dll`. Työpöytätilassa arvot ovat `0` tai `1`. VR:ssä arvot ovat analogisia.

`CVRInput` ei kerro, onko valikko auki tai kirjoittaako pelaaja tekstiä. Ei ole varmistettu, nollaako peli vuorovaikutus- ja tarttumissyötteet kun kohdistus on valikossa. Jos esineen pitää ohittaa valikolle tarkoitetut napsautukset, katso [Esineiden skriptausopas](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Syötteiden lukeminen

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

| Nykyinen arvo | Edellisen syötepäivityksen arvo | Erotus |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Arvot ovat viimeisimmästä syötepäivityksestä, joten ne ovat ajan tasalla `Update`-tapahtumassa ja sitä seuraavissa tapahtumissa.

## Huomioitavaa moduulin versiossa 0.0.86

CCK:n WASM-moduulin versiossa 0.0.86 apumetodien toiminta poikkeaa siitä, mitä niiden nimistä voisi päätellä.

| Jäsen | Paluuarvo |
| --- | --- |
| `GetButtonDown(b)` | `true` aina, kun painike on tällä syötepäivityksellä pohjassa, myös painallusta seuraavilla päivityksillä |
| `WasButtonDown(b)` | `true`, jos painike oli pohjassa edellisellä syötepäivityksellä |
| `WasPressedThisFrame(b)` | `true`, jos painikkeen tila muuttui tällä syötepäivityksellä eli jos painiketta painettiin tai se vapautettiin |
| `WasReleasedThisFrame(b)` | Sama arvo kuin metodilla `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` ja muut erotukset | Edellisen syötepäivityksen arvo miinus nykyinen arvo, joten etumerkki on päinvastainen kuin erotuksessa yleensä |

Tunnista painallukset ja vapautukset vertaamalla, oliko painike pohjassa nykyisellä ja edellisellä syötepäivityksellä.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Painikkeet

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

Pelin omassa `CVRButton`-luettelotyypissä on samat arvot.

## Syötteiden korvaaminen maailman skripteissä

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Kirjoitusmetodit kirjoittavat arvot vierasmoduulin muistissa olevaan tietuerakenteeseen. Jotta peli käyttää arvoja, skriptin on toimittava maailman virtuaalikoneessa ja vähintään yhden maailman käyttäytymiskomponentin on määriteltävä `OnInputReady`. Isäntä lukee tietuerakenteen takaisin vasta tapahtuman käsittelyn jälkeen.

Aseta arvot `OnInputReady`-tapahtumassa. Isäntä kirjoittaa tietuerakenteeseen tuoreet syötteet ennen jokaista tapahtumakutsua, joten `Update`-tapahtumassa asettamasi arvot katoavat seuraavalla syötepäivityksellä.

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

Syötemoduuli tunnistaa vuorovaikutus- ja tarttumispainikkeiden painallukset ja vapautukset tilan muutoksista. Kun asetat painikkeen pohjaan yhden syötepäivityksen ajaksi ja vapautat sen seuraavalla, peli tulkitsee sen painallukseksi ja vapautukseksi.

## OnInputReady

`void OnInputReady()` suoritetaan jokaisessa virtuaalikoneessa kerran syötepäivitystä kohti jokaiselle käyttäytymiskomponentille, joka määrittelee sen. Kyseessä on siis toistuva tapahtuma. Pidä tapahtuman käsittely lyhyenä, sillä se suoritetaan syötteen päivityksen aikana samalla kutsukohtaisella laskentabudjetilla kuin muutkin tapahtumat. Katso [Rajat](../limits.md).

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

Isäntä kopioi vierasmoduulin muistiin tämän rakenteen mukaiset tiedot. Edellisen syötepäivityksen kopio on muistissa heti nykyisen perässä. Lue yleensä arvot `CVRInput`-ominaisuuksista.

## Katso myös

[Tapahtumat](../events.md) kertoo, milloin `OnInputReady` laukaistaan ja miten se välitetään skripteille. Jos haluat muuttaa liikkumisen fysiikkaa, käytä [LocalPlayer.CharacterController](character-controller.md) -rajapintaa. [Rajapinnan sidonnat](bindings-surface.mdx) kertoo, että `UnityEngine.Input` on sidottu vain maailman skripteille.
