---
title: CVR:n syötteet
description: "CVR.CVRInput-rajapinnasta voi lukea paikallisen pelaajan liike- ja katselusyötteet sekä painikkeiden tilan kaikissa skripteissä, ja maailmaskripti voi myös korvata nämä arvot."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

`CVR.CVRInput`-rajapinnasta skripti voi lukea paikallisen pelaajan liike-, katselu-, vuorovaikutus- ja tarttumissyötteet sekä painikkeiden tilan. Maailmojen, propien ja avatarien skriptit voivat lukea myös edellisen syötepäivityksen arvot sekä syötearvojen erotukset. Maailmaskripti voi lisäksi korvata syötteitä `Set*`-metodeilla, mutta peli ottaa korvaavat arvot käyttöön vain maailman virtuaalikoneesta ja vain, jos maailmassa on määritelty `OnInputReady`.

Rajapinta toimii ilman isäntäfunktioita. Isäntä kopioi jokaisella syötepäivityksellä `CVRInputStruct`-tietuerakenteen moduulin muistiin, joten skripti voi lukea arvot suoraan sieltä ilman isäntäkutsun kustannusta.

## Syötteiden välitys [#how-it-works]

Pelin `CVRInputModuleWasm` kokoaa syötteenhallinnan arvoista joka ruudulla `CVRInputStruct`-tietuerakenteen `Update_Interaction`-metodissa ja laukaisee sen jälkeen `OnInputReady`-tapahtuman. Kukin `WasmVM` käsittelee tapahtuman `CallOnInputReady`-metodilla.

1. Alustuksen aikana virtuaalikone selvittää, mihin vierasmoduuli tallentaa syötteiden tilan. Sitä varten virtuaalikone kutsuu kerran vierasmoduulin vientifunktiota `CVR_Input_GetInputPointer()`.
2. Jos virtuaalikone ei ole kaatunut ja sillä on aktiivisia käyttäytymiskomponentteja, isäntä siirtää jokaisella syötepäivityksellä nykyisen tietuerakenteen heti sitä seuraavaan muistipaikkaan ja kirjoittaa uuden rakenteen vapautuneeseen paikkaan.
3. Jos virtuaalikoneen käyttäytymiskomponentit määrittelevät `OnInputReady`-tapahtuman, isäntä välittää tapahtuman kutsumalla `CVR_WasmBehaviour_OnInputReady`-funktiota kaikille aktiivisille käyttäytymiskomponenteille.
4. Kutsun jälkeen isäntä lukee tietuerakenteen takaisin vain maailman virtuaalikoneesta (`ScriptContext.RunningInWorld`) ja asettaa sen `CVRInputModuleWasm.Instance.Input`-jäsenen arvoksi. Syötemoduuli vie arvot syötteenhallintaan, joten skriptin asettamat arvot vaikuttavat pelaajan ohjaukseen.

Propien ja avatarien virtuaalikoneissa suoritetaan vain kolme ensimmäistä vaihetta, joten skriptien kirjoittamat arvot jäävät virtuaalikoneen muistiin eivätkä välity peliin. Syötteiden lukeminen toimii silti. Lue propin skriptissä napsautukset tästä rajapinnasta, sillä `UnityEngine.Input`-sidonta puuttuu propeilta kokonaan ja sen kutsut palauttavat niissä aina arvon `0` tai `false`.

## Painikkeiden vastaavuudet [#which-button-is-which]

| Kenttä ja painikebitti | Työpöytätila (oletussidonnat) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Hiiren vasen painike (Interact-toiminto) | Oikean ohjaimen liipaisin |
| `GripRight`, `CVRButton.GripRight` | Hiiren oikea painike (Grab-toiminto) | Oikean ohjaimen tarttumispainike |
| `InteractLeft`, `GripLeft` | Hiiri ei ohjaa näitä | Vasemman ohjaimen liipaisin ja tarttumispainike |

Työpöytätilassa `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` täyttää syötteenhallinnan vuorovaikutus- ja tarttumiskentät toimintojen `Interact` ja `Grab` arvoilla. `DesktopControls` yhdistää toiminnot vastaavasti hiiren painikkeisiin `<Mouse>/leftButton` ja `<Mouse>/rightButton`. Kaikki nämä määrittelyt ovat kokoonpanossa `Assembly-CSharp.dll`. Työpöytätilassa arvot ovat `0` tai `1`, kun taas VR-tilassa ne ovat analogisia.

`CVRInput` ei välitä tietoa siitä, onko valikko auki tai kirjoittaako pelaaja tekstiä. Vielä ei ole varmistettu, nollaako peli vuorovaikutus- ja tarttumissyötteet, kun kohdistus on valikossa. Jos propin on ohitettava valikkoon kohdistuvat napsautukset, katso [Propien skriptausopas](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Syötteiden lukeminen [#reading]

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

Skripti saa uusimman syötepäivityksen arvot jo `Update`-tapahtumassa, ja ne ovat käytettävissä myös sitä seuraavissa tapahtumissa.

## Apumetodien toiminta moduulin versiossa 0.0.86 [#caveats-in-module-0086]

CCK:n WASM-moduulin versiossa 0.0.86 apumetodien nimet eivät vastaa niiden todellista toimintaa. Taulukosta käy ilmi, mitä kukin metodi palauttaa ja miten erotukset lasketaan.

| Jäsen | Paluuarvo |
| --- | --- |
| `GetButtonDown(b)` | `true` aina, kun painike on tällä syötepäivityksellä pohjassa, myös painallusta seuraavilla päivityksillä |
| `WasButtonDown(b)` | `true`, jos painike oli pohjassa edellisellä syötepäivityksellä |
| `WasPressedThisFrame(b)` | `true`, jos painikkeen tila muuttui tällä syötepäivityksellä eli jos painiketta painettiin tai se vapautettiin |
| `WasReleasedThisFrame(b)` | Sama arvo kuin metodilla `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` ja muut erotukset | Edellisen syötepäivityksen arvo miinus nykyinen arvo, joten etumerkki on päinvastainen kuin erotuksessa yleensä |

Vertaa nykyistä ja edellistä painiketilaa, jotta skripti tunnistaa painalluksen tai vapautuksen.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Painikkeet [#buttons]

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

Samat arvot ovat käytössä myös pelin omassa `CVRButton`-luettelotyypissä.

## Syötteiden korvaaminen maailmaskripteissä [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Kirjoitusmetodit tallentavat korvaavat arvot vierasmoduulin muistissa olevaan tietuerakenteeseen. Peli ottaa arvot käyttöön vain, jos skripti suoritetaan maailman virtuaalikoneessa ja vähintään yksi maailman käyttäytymiskomponentti määrittelee `OnInputReady`-tapahtuman. Vasta tapahtuman välityksen jälkeen isäntä lukee tietuerakenteen takaisin.

Aseta korvaavat arvot `OnInputReady`-tapahtuman käsittelyn aikana, sillä isäntä kirjoittaa tietuerakenteeseen uudet syötteet ennen jokaista tapahtumakutsua. Siksi `Update`-tapahtumassa asetetut arvot ylikirjoitetaan seuraavalla syötepäivityksellä.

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

Syötemoduuli tunnistaa vuorovaikutus- ja tarttumispainikkeiden painallukset ja vapautukset tilan muutoksista. Kun skripti asettaa painikkeen pohjaan yhdellä syötepäivityksellä ja vapauttaa sen seuraavalla, peli tulkitsee muutokset painallukseksi ja vapautukseksi.

## OnInputReady [#oninputready]

`void OnInputReady()` on nimestään huolimatta toistuva tapahtumafunktio. Kukin virtuaalikone suorittaa sen jokaisella syötepäivityksellä kerran kullekin käyttäytymiskomponentille, joka määrittelee sen. Pidä käsittely lyhyenä, sillä se tapahtuu syötepäivityksen aikana ja siihen pätee sama kutsukohtainen laskentabudjetti kuin muidenkin tapahtumien käsittelyyn. Katso [Rajat](../limits.md).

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

Kun isäntä kopioi nykyiset syötteet vierasmoduulin muistiin tässä muodossa, edellisen syötepäivityksen tietuerakenne on muistissa heti nykyisen perässä. Arvot luetaan tavallisesti `CVRInput`-rajapinnan ominaisuuksista suoran muistiluvun sijaan.

## Aiheesta lisää [#related]

Sivu [Tapahtumat](../events.md) käsittelee `OnInputReady`-tapahtumaa ja sen välitystä skripteille. Käytä [LocalPlayer.CharacterController](character-controller.md) -rajapintaa, kun tarkoitus on muuttaa liikkumisen fysiikkaa syötteiden sijaan. Sivulla [Rajapinnan sidonnat](bindings-surface.mdx) näkyy, että `UnityEngine.Input` on käytettävissä vain maailmaskripteissä.
