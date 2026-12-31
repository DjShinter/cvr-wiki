---
title: Skriptin käyttöoikeudet
description: "WASM-skriptin luku- ja muokkausoikeudet ChilloutVR:n maailmoissa, propeissa ja avatareissa, vain omistajalle sallittu kutsu ja estetyn kutsun poikkeus."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

Skripti saa lukea useimpia objekteja, joihin se saa viitteen, mutta muuttaa vain oman sisältönsä objekteja. Yksi kutsu, `Prop.Destroy()`, toimii vain sisältöä hallitsevassa peliasiakkaassa. Tällä sivulla kuvataan, mikä lasketaan skriptin omaksi sisällöksi maailmoissa, propeissa ja avatareissa, mitä hylätystä kutsusta seuraa ja miten koodissa noudatetaan käyttöoikeuksia.

Nämä säännöt ovat erillisiä [maailman käyttöoikeuksista](world-permissions.md), joita koskevassa kyselyssä pelaaja sallii maailmalle tiedostotallennuksen, käyttäjätunnisteensa käytön tai verkkopyynnöt.

## Käyttöoikeudet yhdellä silmäyksellä [#the-rules-at-a-glance]

| | Maailmaskripti | Propin skripti | Avatarin skripti (nykyinen pelibuild) |
| --- | --- | --- | --- |
| Käytettävissä oleva rajapinta | Kaikki | Ei objektien luontia, globaaleja asetuksia, syötettä tai maailman palveluja (katso [Vain maailmaskriptien käytettävissä olevat kutsut](architecture.md#what-only-world-scripts-can-call)) | Sama kuin propissa |
| Muokattavat objektit | Kaikki maailman skenessä | Propin omat objektit | Ei mitään |
| Luettavat objektit | Kaikki, joihin skripti saa viitteen, prefab-resursseja lukuun ottamatta | Samat | Vain CVR:n lukumetodeilla, joissa ei ole käyttöoikeustarkistusta |
| `Prop.Destroy()`, ainoa omistajalle rajattu kutsu | Sallittu kaikissa peliasiakkaissa | Vain propin maailmaan tuoneen pelaajan peliasiakkaassa | Ei koskaan |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` propin maailmaan tuoneella pelaajalla, `Other` muissa peliasiakkaissa | `None` |

## Skriptin oma sisältö [#what-counts-as-your-own-content]

Maailmaskriptin omaan sisältöön kuuluu jokainen maailman skenen objekti. Pelaajat, heidän avatarinsa, propit, portaalit ja pelin valikoita ja järjestelmiä varten lisäämät objektit eivät kuulu maailman skeneen, vaikka ne olisivat maailmassa. Maailmaskripti saa siis lukea niitä, mutta ei muuttaa niitä.

Propin skriptin oma sisältö käsittää CVR Spawnable -komponentin sisältävän objektin ja kaikki sen alaiset objektit. Maailma, muut propit, pelaajat ja avatarit jäävät sen ulkopuolelle.

Inspectorissa skriptin kenttiin määritetyt resurssit, kuten materiaalit, meshit, tekstuurit ja äänileikkeet, kuuluvat skriptin omaan sisältöön. Projektin prefab-resurssi ei kuulu mihinkään sisältöön. Kaikki siihen kohdistuvat käyttöoikeustarkistuksen sisältävät kutsut epäonnistuvat, joten skripti ei voi lukea sitä tai kopioida sitä metodilla `Instantiate`. Lisää kopioitava objekti skeneen tai propiin (se voi olla poissa käytöstä) ja viittaa siihen. Metodilla `Instantiate` luotu kopio kuuluu samaan sisältöön kuin alkuperäinen.

Peli määrittää objektin kuulumisen sisältöön, kun skripti saa siihen ensimmäisen kerran viitteen. Tulos säilyy samana, vaikka objekti siirrettäisiin myöhemmin toisen emo-objektin alle. `WasmUtils.GetScopeContext(obj)` palauttaa käyttöalueen. Skriptin omilla objekteilla se on `CVRScriptScopeContext.Self`, muilla skriptin tavoittamilla objekteilla `ExternalContent` ja prefab-resursseilla `None`.

## Objektien lukeminen ja muuttaminen [#reading-and-changing]

Useimmat Unity-objektien lukumetodit, kuten `transform.position`, `renderer.enabled` ja `light.color`, toimivat skriptin omilla objekteilla ja kaikilla muilla objekteilla, joihin skriptillä on viite. Kirjoitusmetodit ja muut tilaa muuttavat metodit, kuten arvon `transform.position` asettaminen, `SetActive`, `Destroy` ja `AudioSource.Play`, toimivat vain skriptin omilla objekteilla. Joillakin jäsenillä on poikkeavat säännöt, jotka löytyvät jäsenen omalta sivulta [tyyppiviitteestä](/wasm/api/types/).

Useimmat CVR:n lukumetodit (tyyppien `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` ja `LocalPlayer.CharacterController` lukumetodit) sekä `Networking`-kutsut toimivat ilman käyttöoikeustarkistusta. Osa CVR:n kutsuista hyväksyy minkä tahansa kohteen sen omistajasta riippumatta. `LocalPlayer.Respawn()`, tyypin `LocalPlayer.CharacterController` liikkumismetodit, `Portal.SetPosition` ja `SetRotation` sekä tyyppien `Avatar` ja `Prop` törmäystasometodit toimivat maailman ja propin skripteissä kaikissa peliasiakkaissa. Propin skriptiä suoritetaan jokaisessa peliasiakkaassa, jossa propi on ladattuna ja sen skriptit sallittu (oletuksena propin maailmaan tuoneen pelaajan ja hänen ystäviensä peliasiakkaat). Rajoittamaton `LocalPlayer.CharacterController.MoveTo(...)`-kutsu siirtää siis jokaisen näiden peliasiakkaiden paikallista pelaajaa. Suorita tällaiset kutsut vain siinä peliasiakkaassa, jossa toiminnon on tarkoitus tapahtua, esimerkiksi painikkeen painalluksesta, joka käsitellään vain painaneen pelaajan peliasiakkaassa, tai tarkistamalla ensin `WasmUtils.GetOwnerContext()`.

## Hylätty kutsu [#when-a-call-is-refused]

Hylätty kutsu aiheuttaa poikkeuksen. Peli kirjoittaa siitä ensin lokirivin.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Sen jälkeen peli välittää poikkeuksen skriptille. Nykyisessä pelibuildissa poikkeuksen tyyppi on `WasmScripting.WasmRemoteException` (ei `WasmAccessDeniedException`), joten sieppaa `Exception` ja lue sen viesti. Viesti nimeää kutsun ja kertoo, mikä sääntö esti sen.

| Viesti | Merkitys |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Skripti yritti muuttaa oman sisältönsä ulkopuolista objektia. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | Objekti on prefab-resurssi, jota skripti ei saa käsitellä. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | Kutsu toimii vain omistajan, tässä tapauksessa propin maailmaan tuoneen pelaajan, peliasiakkaassa. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Avatarin skriptin kutsu johti käyttöoikeustarkistukseen (katso jäljempänä). |

Viestin ensimmäinen sana on kutsutun jäsenen nimi pelissä. Lopussa oleva numero erottaa ylikuormitukset toisistaan. `Transform_set_position_1` tarkoittaa ominaisuuden `transform.position` kirjoitusmetodia, `Transform_get_position_1` sen lukumetodia ja `Prop_fn_Destroy_1` kutsua `Prop.Destroy()`.

Jos skripti ei sieppaa poikkeusta, tapahtumankäsittelijän loppuosa jää suorittamatta ja moduuli kirjaa poikkeuksen uudelleen virheenä (katso [Skriptien suoritus](architecture.md#when-your-script-throws)). Pelaajille ei näy mitään.

Sisältötyypissä puuttuva kutsu, esimerkiksi `FileStorage.WriteFile` tai ominaisuuden `RenderSettings.fog` asettaminen propissa, ei tee mitään, aiheuta poikkeusta tai jätä lokimerkintää. Jos kutsulla on paluuarvo, se on oletusarvo. Tarkista sisältötyyppi ennen tällaista kutsua.

## Avatarin skriptit [#avatar-scripts]

Nykyisessä pelibuildissa avatarin skriptiä suoritetaan ilman omistajaa jokaisessa peliasiakkaassa, myös avatarin käyttäjän omassa peliasiakkaassa. Yksikään käyttöoikeustarkistus ei hyväksy tätä. Siksi kaikki käyttöoikeuden tarkistavat jäsenet aiheuttavat poikkeuksen, mukaan lukien lähes kaikki Unityn jäsenet, myös lukumetodit kuten `transform.position` ja `Time.deltaTime`, sekä `Player.GetUsername()`. Lukumetodit epäonnistuvat viestillä `... requires Any owner context, this script runs as None.` ja avatarin omien objektien muuttaminen viestillä `... requires Self scope, the target object is ExternalContent.`, koska avatarin objektitkaan eivät kuulu skriptin omaan sisältöön. CCK:n testitila editorissa ei jäljittele tätä tilannetta, joten editorissa toimiva avatarin skripti voi epäonnistua pelissä.

Toimivia kutsuja ovat edelleen `Debug.Log` ja vastaavat metodit, `Object.ToString` ja `Object.GetHashCode`, CVR:n käyttöoikeutta tarkistamattomat lukumetodit (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, tyyppien `Avatar`, `AvatarPoint`, `Prop` ja `Portal` lukumetodit, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, `Networking`-kutsut sekä C#-laskenta tyypeillä `Vector3`, `Quaternion` ja `Mathf`. Toteuta näkyvä tai verkon kautta välitettävä toiminta propissa, jonka avatarin käyttäjä tuo maailmaan tai kiinnittää avatariin (katso [Asusteen tilan vaihtaminen](/wasm/examples/avatar/accessory-toggle/)).

Seuraava avatarin skripti käyttää vain toimivia kutsuja.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## Käytännön esimerkkejä [#worked-examples]

### Propin omien osien siirtäminen [#a-prop-moving-its-own-parts]

Propi saa siirtää omia lapsiobjektejaan ja lukea muita objekteja. Seuraava propin skripti tarkistaa ennen kirjoittamista, kuuluuko objekti sen omaan sisältöön, ja sieppaa lisäksi poikkeuksen siltä varalta, että tarkistus antoi väärän tuloksen.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### Omistajalle rajatut kutsut [#owner-only-calls]

`Prop.Destroy()` on ainoa omistajalle rajattu kutsu. Sitä saa käyttää vain propin maailmaan tuoneen pelaajan skriptikopio tai maailmaskripti. Propin maailmaan tuoneen pelaajan peliasiakkaassa kutsu poistaa propin kaikilta. Muissa peliasiakkaissa, esimerkiksi kun maailmaskripti reagoi pelaajan painikkeen painallukseen, kutsu vain piilottaa propin kyseisessä peliasiakkaassa. Tarkista omistaja ensin, jotta kutsu ei aiheuta poikkeusta muissa peliasiakkaissa.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### Pelaajien lukeminen ja maailman omien objektien siirtäminen [#a-world-reading-players-and-moving-its-own-objects]

Maailmaskripti saa lukea kaikkia pelaajia, mutta siirtää vain maailman objekteja. Seuraava skripti suuntaa nuolen korkeimmalla olevaan pelaajaan.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## Vianmääritys [#rules-of-thumb]

| Oire | Syy ja korjaus |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Skripti muutti oman sisältönsä ulkopuolista objektia. Viittaa oman maailman tai propin lapsiobjektiin tai lähetä pyyntö objektin omistajalle verkon kautta. |
| `the target object is None` | Viite osoittaa prefab-resurssiin. Viittaa skenessä tai propissa olevaan objektiin. |
| `requires Self owner context, this script runs as Other` | Kutsu toimii vain propin maailmaan tuoneen pelaajan peliasiakkaassa. Tarkista ensin `WasmUtils.GetOwnerContext()` tai lähetä viesti propin maailmaan tuoneelle pelaajalle. |
| `this script runs as None` | Avatarin skriptin kutsu johti käyttöoikeustarkistukseen. Käytä vain kohdassa [Avatarin skriptit](#avatar-scripts) lueteltuja kutsuja tai siirrä toiminta propiin. |
| Ei poikkeusta eikä vaikutusta | Kutsu on käytettävissä vain maailmoissa, ja skripti on propissa tai avatarissa. Käytä määrittelyä `#if CVR_SCRIPTING_CONTEXT_WORLD` (katso [WASM-skriptin kirjoittaminen](authoring.md#compile-defines)). |
| Toimii editorissa mutta ei pelissä | Editorin testitila suorittaa jokaisen skriptin omistajan ominaisuudessa täydellä käyttöoikeudella. Testaa pelissä. Testaa omistajalle rajattu koodi peliin lähetetyllä buildilla ja toisella peliasiakkaalla, koska Build & Test -sisältö on käytettävissä vain omassa peliasiakkaassa. |

## Aiheesta lisää [#related]

[Skriptien suoritus](architecture.md) kuvaa sisältötyypit ja objektiviitteet, [Maailman käyttöoikeudet](world-permissions.md) pelaajan hyväksymät toiminnot ja [CVR:n rajapinta](api/cvr-bindings.md) kunkin CVR-kutsun säännöt.
