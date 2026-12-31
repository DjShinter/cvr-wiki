---
title: CVR:n syötteet
description: "CVR.CVRInput lukee paikallisen pelaajan liike- ja katselusyötteet ja painiketilat maailman, propin ja avatarin skripteissä. Maailmaskripti voi korvata ne."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

`CVR.CVRInput`-rajapinnasta skripti voi lukea tällä tietokoneella pelaavan pelaajan liike-, katselu-, vuorovaikutus- ja tarttumissyötteet sekä hyppy- ja juoksupainikkeiden tilan. Myös edellisen syötepäivityksen arvot ovat luettavissa. Lukeminen toimii maailman, propin ja avatarin skripteissä ilman lisäkustannuksia, koska peli välittää arvot skriptille kerran syötepäivityksessä. Maailmaskripti voi myös korvata syötteet.

## Syötteiden alkuperä [#whose-input-you-read]

`CVRInput` välittää aina tällä tietokoneella pelaavan pelaajan syötteet. Propin tai avatarin skripti suoritetaan jokaisessa peliasiakkaassa, johon prop tai avatar on ladattu ja joka sallii sen skriptien suorituksen. Kukin skriptin kopio lukee siis paikallisen pelaajan syötteitä, vaikka propin olisi tuonut maailmaan toinen pelaaja tai avatar olisi toisen pelaajan käytössä. Ratkaise ennen syötteiden käsittelyä, minkä kopion kuuluu reagoida niihin.

| Skriptin sijainti | Pelaaja, jonka syötteisiin reagoidaan | Tarkistus |
| --- | --- | --- |
| Prop | Propin maailmaan tuonut pelaaja | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| Avatar | Avatarin käyttäjä | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| Maailma | Kukin pelaaja omassa peliasiakkaassaan | Tarkistusta ei tarvita |

Tämä propin skripti laskee liipaisimen painallukset vain propin maailmaan tuoneelta pelaajalta.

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

## Painikkeiden vastaavuudet [#which-button-is-which]

| Kenttä ja painike | Työpöytätila | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Hiiren vasen painike (Interact) | Oikean ohjaimen liipaisin |
| `GripRight`, `CVRButton.GripRight` | Hiiren oikea painike (Grab) | Oikean ohjaimen tarttumispainike |
| `InteractLeft`, `GripLeft` | Ei hiirikäytössä | Vasemman ohjaimen liipaisin ja tarttumispainike |
| `CVRButton.Jump` | Välilyönti | Ohjaimen hyppytoimintoon määritetty painike |
| `CVRButton.Sprint` | Shift | Ohjaimen juoksutoimintoon määritetty painike |
| `Movement` | Liikenäppäimet | Liikkumisen ohjaussauva |
| `Look` | Hiiren liike | Kääntymisen ohjaussauva |

Työpöytätilassa vuorovaikutus- ja tarttumissyötteiden arvot ovat `0` tai `1`. VR-tilassa ne ovat analogisia arvoja väliltä 0 ja 1. Työpöytäsarakkeessa näkyvät pelin kiinteät näppäimistön ja hiiren ohjausmääritykset, joita nykyisessä pelin buildissa ei voi muuttaa. Jos pelaaja valitsee Keyboard Sprint Mode -asetuksen arvoksi Always, Sprint-toiminto on jatkuvasti aktiivinen. Tällöin `CVRButton.Sprint` voi ilmaista painikkeen olevan pohjassa, vaikka Shift-näppäintä ei paineta. `CVRInput` ei välitä tietoa avoimesta valikosta tai tekstin kirjoittamisesta. [Propien skriptausopas](../prop-scripting.md) neuvoo, miten propin reagoinnin valikkoon tarkoitettuihin napsautuksiin voi estää.

## Syötteiden lukeminen [#reading]

Arvot ovat peräisin uusimmasta syötepäivityksestä, joten ne ovat ajan tasalla `Update`-tapahtumassa ja sitä seuraavissa tapahtumissa.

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

| Nykyinen arvo | Edellisen syötepäivityksen arvo | Erotus |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Apumetodien ja erotusten toiminta moduulin versiossa 0.0.86 [#caveats-in-module-0086]

CCK:n WASM-moduulin versiossa 0.0.86 painikkeiden apumetodit ja erotukset toimivat eri tavoin kuin nimet antavat ymmärtää.

| Jäsen | Todellinen paluuarvo |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` niin kauan kuin painike on pohjassa, myös painallusta seuraavilla syötepäivityksillä |
| `bool WasButtonDown(CVRButton button)` | `true`, jos painike oli pohjassa edellisellä syötepäivityksellä |
| `bool WasPressedThisFrame(CVRButton button)` | `true`, jos painikkeen tila muuttui tällä syötepäivityksellä eli painiketta painettiin tai se vapautettiin |
| `bool WasReleasedThisFrame(CVRButton button)` | Sama arvo kuin metodilla `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` ja muut erotukset | Edellinen arvo miinus nykyinen arvo, joten etumerkki on päinvastainen kuin tavallisessa erotuksessa |

Tunnista painallus ja vapautus vertaamalla painikkeen nykyistä ja edellistä tilaa.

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

## Syötteiden korvaaminen maailmaskripteissä [#overriding-world-scripts]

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

Skriptin asettamat arvot korvaavat pelaajan todelliset liike-, katselu-, hyppy-, juoksu-, vuorovaikutus- ja tarttumissyötteet kyseisellä syötepäivityksellä. Tähän liittyy kolme ehtoa. Skriptin on oltava maailmaskripti, vähintään yhden maailman käyttäytymiskomponentin on määriteltävä `OnInputReady` ja arvot on asetettava tapahtuman `OnInputReady` käsittelyn aikana. Peli kirjoittaa uudet syötteet ennen jokaista tapahtumakutsua ja lukee skriptin asettamat arvot heti sen jälkeen. Propeissa ja avatareissa kirjoitusmetodit kääntyvät, mutta muuttavat vain kyseisen skriptin omaa kopiota arvoista, eivätkä muutokset välity peliin.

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

Peli tulkitsee vuorovaikutus- ja tarttumispainikkeiden tilan muutokset painalluksiksi ja vapautuksiksi. Kun skripti asettaa painikkeen pohjaan yhdellä syötepäivityksellä ja vapauttaa sen seuraavalla, syntyy napsautus.

## OnInputReady [#oninputready]

Peli kutsuu metodia `void OnInputReady()` kerran syötepäivityksessä jokaisessa käytössä olevassa käyttäytymiskomponentissa, joka määrittelee sen, kaikissa peliasiakkaan maailman, propien ja avatarien skripteissä. Nimestään huolimatta kyse on toistuvasta tapahtumasta. Pidä käsittely lyhyenä, sillä se tapahtuu pelin syötepäivityksen aikana ja siihen pätee sama aikabudjetti kuin muihinkin tapahtumiin (katso [Rajat](../limits.md)).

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

Tietuerakenne sisältää yhden syötepäivityksen arvot. Lue arvot tavallisesti suoraan `CVRInput`-rajapinnan ominaisuuksista.

## Aiheesta lisää [#related]

Sivu [Tapahtumat](../events.md) käsittelee muiden tapahtumien ohella tapahtumaa `OnInputReady`. Käytä [LocalPlayer.CharacterController](character-controller.md) -rajapintaa, kun tarkoitus on muuttaa liikkumisen fysiikkaa syötteiden sijaan. `UnityEngine.Input` toimii vain maailmaskripteissä, katso [UnityEngine-rajapinta](unity-surface.md#input).
