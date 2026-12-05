---
title: Maailman käyttöoikeudet
description: Lisäoikeudet, joita CVR-maailman skripti voi pyytää käyttäjältä esimerkiksi käyttäjätunnisteeseen, tiedostotallennustilaan, tallennuskiintiöön ja HTTP-verkkotunnuksiin.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Jotkin maailman skriptin toiminnot edellyttävät käyttäjän suostumusta. Skripti voi pyytää kutsulla `WorldPermissions.Request(...)` oikeutta lukea todellisen käyttäjätunnisteen, käyttää tietyn kokoista tiedostotallennustilaa, lukea raakatiedostoja tai käyttää luettelossa mainittuja HTTPS-verkkotunnuksia. Käyttäjä tarkistaa pyynnön käyttöoikeussivulla. Päätökset tallennetaan maailmakohtaisesti tiedostoon `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` paikallisen sovellusdatan kansioon. Rajapinta kuuluu vain maailman linkittäjään, joten esineet ja avatarit eivät voi käyttää sitä.

## Käyttöoikeusjoukko

Vierasmoduulissa käyttöoikeusjoukon tyyppi on `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`) ja isännässä `WasmWorldPermissions`.

| Kenttä | Vierasmoduulin oletusarvo | Vaikutus |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Ilman oikeutta `Player.GetUserId()` palauttaa arvon `Guid.Empty` merkkijonona. `GetUsername()` toimii ilman tätä oikeutta. |
| `FileStorageApiAllowed` | `false` | Ilman oikeutta jokainen `FileStorage`-kutsu aiheuttaa poikkeuksen. |
| `FileStorageReadRawFiles` | `false` | Jos lukukutsu ei löydä tallennettua tiedostoa, se voi lukea tavallisen tiedoston, jonka käyttäjä on sijoittanut maailman `LocalStorage`-kansioon. Nykyisessä pelin koontiversiossa oikeus tarvitaan myös uuden tiedoston luomiseen. Katso [Tiedostotallennustila](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 Mt) | Tallennuskiintiö tavuina. |
| `HttpApiAllowed` | `false` | Arvo tallennetaan ja välitetään virtuaalikoneille. Tässä koontiversiossa ei ole HTTP-isäntäsidontaa. |
| `HttpAllowedDomains` | tyhjä | Jokaisen merkinnän on alettava merkkijonolla `https://`. Muussa tapauksessa pyyntö aiheuttaa poikkeuksen, jonka viesti on "only https protocol is allowed in http api". |

Yllä olevat oletusarvot koskevat vierasmoduulia. Jos maailmalle ei ole tallennettua tiedostoa, isäntä käyttää uutta `WasmWorldPermissions`-instanssia. Kaikki sen liput ovat pois käytöstä ja tallennuskiintiö on 0, kunnes käyttäjä ottaa pyydetyt asetukset käyttöön.

## Pyynnön käsittely

1. Maailman lataus. Kun käyttäjän luomasta maailmasta saadaan tapahtuma `CVRGameEventSystem.World.OnWorldLoad`, `WorldPermissionsManager` lataa tiedoston `WasmPermissions.json` tai käyttää tyhjää oletusjoukkoa. Se laukaisee tapahtuman `OnPermissionsChanged` ja nollaa istuntokohtaisen lipun, joka kertoo, onko pyyntö jo näytetty. Nykyinen tila välitetään niille maailman virtuaalikoneille, jotka määrittelevät metodin `OnWorldPermissionsChanged`.
2. Pyyntö. Skripti kutsuu metodia `WorldPermissions.Request(permissions)`. Kutsu vastaa moduulin `CVR` isäntäfunktiota `WorldPermissions_fn_Request_1(structPtr)`, johon on sidonta vain maailman linkittäjässä. Funktio lukee tietuerakenteen `WorldPermissionsMarshalStruct` vierasmoduulin muistista ja muuntaa sen isännän muotoon.
3. Vertailu. `RequestNewPermissions` avaa sivun vain, jos istunnon aikana ei ole vielä näytetty pyyntöä ja pyydetty käyttöoikeusjoukko poikkeaa nykyisestä (`IsContentsSame`). Maailma voi siis näyttää enintään yhden pyynnön kutakin latauskertaa kohti.
4. Tarkistus. `WasmPermissionsPage` näyttää kytkimen jokaiselle lipulle, tallennuskiintiön liukusäätimen, pyydetyt verkkotunnukset vain luettavana tekstinä, tallennuskansion avaavan painikkeen sekä Apply-painikkeen.
5. Tallennus. Kun käyttäjä painaa Apply, `AcceptPermissions` kirjoittaa tiedoston `WasmPermissions.json`. Jos tallennus koskee nykyistä maailmaa, se laukaisee tapahtuman `OnPermissionsChanged` ja korvaa arvon `CurrentPermissions`.
6. Välitys. Virtuaalikone kutsuu vierasmoduulin vientiä `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. Vierasmoduuli välittää tapahtuman jokaiselle käyttäytymiskomponentille, joka määrittelee metodin `OnWorldPermissionsChanged`. Vain maailman virtuaalikoneet tilaavat tapahtuman.

## Tallennuskiintiön liukusäädin

Sivun `WasmPermissionsPage` liukusäätimessä on 46 kiinteää arvoa yhdestä kilotavusta 16 gigatavuun (`17179869184` tavua).

## Tiedostot levyllä

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` on julkaistun maailman tunniste. Tallennusrakenne kuvataan sivulla [Tiedostotallennustila](file-storage.md).

## Suhde käyttöoikeustarkistuksiin

Maailman käyttöoikeudet täydentävät [Käyttöoikeudet-sivulla](permissions.md) kuvattua jakoa eri linkittäjiin sekä omistajuus- ja käyttöaluetarkistuksia. Näillä oikeuksilla ei voi antaa esineelle tai avatarille tiedostotallennustilaa, koska esineen linkittäjässä ei ole `FileStorage`-funktioita.

## Nykyisen tilan lukeminen

Vierasmoduulin rajapinnasta voit lukea nykyisen käyttöoikeusjoukon ominaisuudesta `WorldPermissions.CurrentPermissions`. Lähetä pyyntö yleensä kerran ja käsittele muutokset metodissa `OnWorldPermissionsChanged`. Metodia kutsutaan myös kerran latauksen yhteydessä, jolloin voit lukea tallennetun tilan.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Lähde

| Tyyppi | Tehtävä |
|------|------|
| `WasmWorldPermissions` | Isännän käyttöoikeusjoukko. |
| `WorldPermissionsManager` | Lataus, tallennus ja pyynnön näyttäminen enintään kerran istunnossa. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Vierasmoduulin ja isännän välillä siirrettävä tietuerakenne sekä `https://`-tarkistus. |
| `WasmPermissionsPage` | Käyttöliittymä ja liukusäätimen arvoasteikko. |
| `WasmScripting.WorldPermissions` | Vierasmoduulin rajapinta. |

## Katso myös

[Käyttöoikeudet](permissions.md) kuvaa aina tehtävät tarkistukset, ja [Tiedostotallennustila](file-storage.md) esittelee rajapinnan, jonka nämä käyttöoikeudet avaavat. Instanssin sisäinen [verkkoliikenne](networking.md) toimii ilman maailman käyttöoikeuksia.
