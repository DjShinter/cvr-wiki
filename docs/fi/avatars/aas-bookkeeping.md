---
title: "AAS-synkronointi ja profiilit"
description: "Avatarin Animator-parametrien synkronointiehdot Advanced Avatar Settingsissä, 3 200 bitin budjetti, synkronointirakenne, AAS-valikon nimeämissäännöt ja profiileihin tallennettavat arvot."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "5ce2fa1c31f5"
---

Advanced Avatar Settings (AAS) välittää avatarin omien Animator-parametrien arvot muille pelaajille. Parametrit voivat synkronoitua vain, kun AAS on käytössä, ja niiden synkronointiin on varattu yhteensä 3 200 bittiä. Kukin synkronoitava liuku- tai kokonaisluku vie 32 bittiä ja enintään kahdeksan totuusarvon ryhmä 8 bittiä. Parametrit, joille budjetissa ei ole tilaa, jäävät paikallisiksi. Väri- ja joystick-valinnat edellyttävät parametrinimiin päätteet (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), ja profiileihin tallentuvat ainoastaan AAS-valikon kohtiin kuuluvat parametrit.

## Synkronoitavat parametrit [#which-parameters-sync]

Kun avatar latautuu, peli kutsuu metodia `AvatarAnimatorManager.CreateParameterDefinition` kerran kullekin Animator-parametrille. Synkronointi edellyttää, että AAS on käytössä avatarin `CVRAvatar`-komponentissa (`avatarUsesAdvancedSettings`). Lisäksi parametrin nimen on oltava kelvollinen, eikä se saa alkaa merkillä `#`. Peli ottaa synkronointirakenteeseen vain budjettiin mahtuvat parametrit, joiden tyyppi ei ole `Trigger`, jotka eivät ole [ydinparametreja](/avatars/animator-parameters/) ja joita animaatiokäyrä ei ohjaa.

Synkronointi toimii myös ilman valikkokohtaa, joten käyttämättä jääneetkin Animator-ohjaimen parametrit vievät tilaa, jos ne täyttävät ehdot. Kun AAS on pois käytöstä, avatarin omia parametreja ei synkronoida lainkaan.

## Bittibudjetti [#bit-budget]

Bittibudjetti ja parametrityyppien bittimäärät on määritelty `AvatarDefinitions`-luokassa.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Parametrin tyyppi | Bittien käyttö |
| --- | --- |
| `Float` | 32 bittiä |
| `Int` | 32 bittiä |
| `Bool` | 8 bittiä kahdeksan parametrin ryhmän ensimmäisestä totuusarvosta, `0` seuraavista seitsemästä |
| `Trigger` | 0 (aina paikallinen) |

Peli tarkistaa parametrit yksitellen siinä järjestyksessä, jossa ne ovat ohjaimessa. Jos parametrin lisääminen ylittäisi 3 200 bitin rajan, parametri jää paikalliseksi. Seuraavista parametreista mukaan voi silti mahtua esimerkiksi totuusarvo, jolle on tilaa jo varatussa tavussa. Jätä bittibudjettiin hieman varaa, sillä peli ei varoita, jos parametri jää pois synkronointirakenteesta.

## Synkronointirakenne [#sync-layout]

Alustuksen jälkeen peli järjestää synkronoitavat parametrit niin, että ensin ovat liukuluvut, sitten kokonaisluvut ja lopuksi totuusarvot. Se antaa jokaiselle parametrille synkronointi-indeksin ja pakkaa oletusarvot synkronointidataksi. Peli laskee parametrien nimistä ja tyypeistä tiivisteen, jotta vastaanottajat voivat varmistaa muodostaneensa samalle avatarille saman synkronointirakenteen.

Kun avatarin käyttäjän peliasiakas kirjoittaa arvon synkronoitavaan parametriin, se päivittää synkronointidatan ja merkitsee parametrin muuttuneeksi. Lähetys sisältää joko koko synkronointidatan ja rakenteen tiivisteen tai vain muuttuneet arvot indekseineen. Vastaanottaja hyväksyy koko synkronointidatan vain, jos tiiviste vastaa sen itse laskemaa tiivistettä ja datan koko on odotettu. Erikseen lähetetyt muutokset se ottaa käyttöön parametri kerrallaan. Muiden pelaajien peliasiakkaat eivät lähetä avatarin kopioon tehtyjä muutoksia takaisin.

Jos toisen pelaajan avatar odottaa käyttäjänsä ensimmäisiä asento- ja asetustietoja, vastaanottaja pitää avatarin passiivisena ja alustamattomana odotuksen ajan. Jos koko synkronointidata saapuu odotuksen aikana, vastaanottaja säilyttää sen alustukseen asti ja tarkistaa rakenteen tiivisteen ja datan koon ennen latautumisilmoitusta. Arvot otetaan käyttöön vain, jos molemmat täsmäävät. Koska peli aktivoi avatarin ennen alustusta, sen komponenttien ja skriptien `Awake` ja `OnEnable` suoritetaan ennen arvojen käyttöönottoa. Peli ilmoittaa avatarin latautuneen myös silloin, kun synkronointidata hylätään. Ennen versiota 2026.4.0 vastaanottaja aktivoi avatarin ja piilotti sen sitten odotuksen ajaksi.

## AAS-valikon kohdat ja parametrien nimet [#aas-menu-entries-and-parameter-names]

Alustuksessa peli käy läpi kaikki `CVRAdvancedSettingsEntry`-valikkokohdat ja merkitsee kunkin kohdan `machineName`-arvon perusteella, mitä Animator-parametreja se ohjaa.

| Valikkokohdan tyyppi | Animator-parametrit |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Muut (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Lisää esimerkiksi `HairColor`-värivalitsinta varten ohjaimeen liukulukuparametrit `HairColor-r`, `HairColor-g` ja `HairColor-b`, sillä värivalitsin ei kirjoita arvoa pelkkään `HairColor`-nimiseen parametrien etuliite `#`
 
-Parametrin nimi vastaa valikkokohdan käyttämää nimeä, peli merkitsee parametrin tunnisteella `IsAAS`. Merkintä on edellytys sille, että arvo voidaan tallentaa profiiliin.

## Profiilit [#profiles]

`GetAdditionalSettingsCurrent()` kerää kaikki parametrit, joiden `CanSaveToProfile`-ominaisuuden arvo on tosi.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Profiiliin tallennetaan vain kelvolliset parametrit, jotka kuuluvat AAS-valikkokohtaan, eivät ole ydinparametreja ja joiden arvoa animaatiokäyrä ei ohjaa. Pelkästään skriptien, parametriohjainten tai OSC:n kautta ohjattu parametri voi synkronoitua, jos budjetissa on tilaa, mutta profiiliin sitä ei tallenneta.

Profiilia ladattaessa `ApplyAdvancedSettingsFileProfile(values)` asettaa kunkin tallennetun arvon metodilla `SetParameter` ja ilmoittaa arvosta valikolle kutsulla `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` ottaa avatarin oletusarvot käyttöön samalla tavalla. Peli kutsuu sitä vain paikallisen pelaajan oman avatarin alustuksessa.

## Avatarin tarkastelu [#inspecting-an-avatar]

Työkalut ja modit voivat lukea `AvatarAnimatorManager`-luokasta kaksi ominaisuutta, joihin ei voi kirjoittaa.

| Ominaisuus | Merkitys |
| --- | --- |
| `SyncedParameterCount` | Parametrien määrä synkronointirakenteessa. |
| `AasLayoutHash` | Synkronointirakenteen tiiviste. Kahden peliasiakkaan pitäisi ilmoittaa samalle avatarille sama arvo. |

Pelin aiemmissa buildeissa käytössä olleet tyyppikohtaiset laskurit (`AASBitUsage`, `AASSyncedFloatCount` ja vastaavat) sekä yhteinen muutoslippu on poistettu.
