---
title: Maailman käyttöoikeudet
description: CVR-maailmaskripti voi pyytää käyttäjältä lisäoikeuksia esimerkiksi käyttäjätunnisteen lukemiseen, tiedostotallennukseen ja sen kiintiöön sekä HTTP-verkkotunnusten käyttöön.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Maailmaskripti tarvitsee joihinkin toimintoihin käyttäjän suostumuksen. Skripti voi pyytää kutsulla `WorldPermissions.Request(...)` oikeutta lukea todellinen käyttäjätunniste, käyttää tiedostotallennusta määrätyn kiintiön rajoissa, lukea raakatiedostoja tai käyttää pyynnössä lueteltuja HTTPS-verkkotunnuksia. Käyttäjä käy pyynnön läpi käyttöoikeussivulla, ja peli tallentaa päätökset kullekin maailmalle erikseen paikallisten sovellustietojen kansioon tiedostoon `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`. Rajapinta on sidottu vain maailman linkittäjässä, joten sitä ei voi käyttää propeissa eikä avatareissa.

## Käyttöoikeusjoukko [#the-permission-set]

Vierasmoduuli kuvaa käyttöoikeusjoukon tyypillä `WasmScripting.WorldPermissions`. Isäntä käsittelee `WasmScripting.WorldPermissions`-tyypillä pyydettyjä oikeuksia omassa `WasmWorldPermissions`-tyypissään.

| Kenttä | Vierasmoduulin oletusarvo | Vaikutus |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Ilman oikeutta `Player.GetUserId()` palauttaa arvon `Guid.Empty` merkkijonona. `GetUsername()` toimii ilman tätä oikeutta. |
| `FileStorageApiAllowed` | `false` | Ilman oikeutta jokainen `FileStorage`-kutsu aiheuttaa poikkeuksen. |
| `FileStorageReadRawFiles` | `false` | Jos lukukutsu ei löydä tallennettua tiedostoa, se voi lukea tavallisen tiedoston, jonka käyttäjä on sijoittanut maailman `LocalStorage`-kansioon. Nykyisessä pelin koontiversiossa oikeus tarvitaan myös uuden tiedoston luomiseen. Katso [Tiedostotallennustila](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 Mt) | Tallennuskiintiö tavuina. |
| `HttpApiAllowed` | `false` | Arvo tallennetaan ja välitetään virtuaalikoneille. Tässä koontiversiossa ei ole HTTP-isäntäsidontaa. |
| `HttpAllowedDomains` | tyhjä | Jokaisen merkinnän on alettava merkkijonolla `https://`. Muussa tapauksessa pyyntö aiheuttaa poikkeuksen, jonka viesti on "only https protocol is allowed in http api". |

Taulukon oletusarvot kuuluvat vierasmoduulille. Jos maailmalla ei vielä ole tallennettua käyttöoikeustiedostoa, isäntä luo uuden `WasmWorldPermissions`-instanssin, jossa kaikki liput ovat poissa käytöstä ja tallennuskiintiö on nolla, kunnes käyttäjä ottaa pyynnön asetukset käyttöön.

## Käyttöoikeuspyynnön käsittely [#request-flow]

1. Kun `CVRGameEventSystem.World.OnWorldLoad` laukeaa käyttäjän luoman maailman latautuessa, `WorldPermissionsManager` lukee käyttöoikeudet tiedostosta `WasmPermissions.json` tai ottaa käyttöön tyhjän oletusjoukon, jos tiedostoa ei ole. Se laukaisee `OnPermissionsChanged`-tapahtuman ja nollaa lipun, jolla seurataan, onko istunnossa jo näytetty pyyntö. Nykyinen tila välitetään niille maailman virtuaalikoneille, jotka määrittelevät metodin `OnWorldPermissionsChanged`.
2. Kun skripti tekee kutsun `WorldPermissions.Request(permissions)`, kutsu ohjautuu moduuliin `CVR`, jonka isäntäfunktio `WorldPermissions_fn_Request_1(structPtr)` on sidottu vain maailman linkittäjässä. Funktio lukee vierasmoduulin muistista `WorldPermissionsMarshalStruct`-tietuerakenteen ja muuntaa sen isännän käyttämään muotoon.
3. `RequestNewPermissions` avaa käyttöoikeussivun vain, jos käyttäjälle ei ole vielä näytetty pyyntöä tässä istunnossa ja pyydetyt oikeudet eroavat nykyisistä (`IsContentsSame`). Yhdellä maailman latauskerralla voidaan siksi näyttää enintään yksi pyyntö.
4. Käyttäjä tarkistaa pyynnön `WasmPermissionsPage`-sivulla, jossa kullekin lipulle on oma kytkin ja tallennuskiintiölle liukusäädin. Pyydetyt verkkotunnukset esitetään tekstinä, jota ei voi muokata. Sivulla on myös tallennuskansion avaava painike sekä Apply-painike.
5. Kun käyttäjä valitsee Apply, `AcceptPermissions` tallentaa päätöksen tiedostoon `WasmPermissions.json`. Jos päätös koskee parhaillaan ladattua maailmaa, metodi laukaisee `OnPermissionsChanged`-tapahtuman ja vaihtaa `CurrentPermissions`-arvoksi tallennetun käyttöoikeusjoukon.
6. Virtuaalikone kutsuu vierasmoduulin vientiä `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, minkä jälkeen vierasmoduuli välittää tapahtuman kaikille käyttäytymiskomponenteille, joissa on määritelty `OnWorldPermissionsChanged`. Tapahtuman tilaavat vain maailman virtuaalikoneet.

## Tallennuskiintiön liukusäädin [#storage-slider]

`WasmPermissionsPage`-sivun liukusäädin asettuu johonkin 46 kiinteästä arvosta, joista pienin on yksi kilotavu ja suurin 16 gigatavua (`17179869184` tavua).

## Tiedostojen sijainti levyllä [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

Polussa `{worldId}` tarkoittaa julkaistun maailman tunnistetta. Kansiorakenne kuvataan tarkemmin [tiedostotallennuksen ohjeessa](file-storage.md).

## Maailman käyttöoikeudet ja muut tarkistukset [#relation-to-access-checks]

Maailman käyttöoikeudet täydentävät [pääsynhallinnan ohjeessa](permissions.md) kuvattuja omistajuus- ja käyttöaluetarkistuksia sekä jakoa maailman ja propin linkittäjään. Käyttöoikeuksilla ei voi ottaa tiedostotallennusta käyttöön propissa tai avatarissa, sillä propin linkittäjässä ei ole lainkaan `FileStorage`-funktioita.

## Nykyisen tilan lukeminen [#reading-the-current-state]

Vierasmoduulin rajapinnassa voimassa oleva käyttöoikeusjoukko on luettavissa ominaisuudesta `WorldPermissions.CurrentPermissions`. Lähetä pyyntö tavallisesti vain kerran ja käsittele oikeuksien muutokset metodissa `OnWorldPermissionsChanged`, jota kutsutaan myös kerran maailman latautuessa tallennetun tilan välittämiseksi.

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

## Lähdekoodin tyypit [#source]

| Tyyppi | Tehtävä |
|------|------|
| `WasmWorldPermissions` | Isännän käyttöoikeusjoukko. |
| `WorldPermissionsManager` | Lataus, tallennus ja pyynnön näyttäminen enintään kerran istunnossa. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Vierasmoduulin ja isännän välillä siirrettävä tietuerakenne sekä `https://`-tarkistus. |
| `WasmPermissionsPage` | Käyttöliittymä ja liukusäätimen arvoasteikko. |
| `WasmScripting.WorldPermissions` | Vierasmoduulin rajapinta. |

## Aiheesta lisää [#related]

[Käyttöoikeuksien ja pääsynhallinnan ohjeessa](permissions.md) kuvataan tarkistukset, jotka pätevät aina. [Tiedostotallennuksen ohjeessa](file-storage.md) esitellään rajapinta, jonka maailman käyttöoikeuksilla voi ottaa käyttöön. Instanssin sisäiseen [verkkoliikenteeseen](networking.md) ei tarvita maailman käyttöoikeuksia.
