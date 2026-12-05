---
title: "AAS-synkronointi ja profiilit"
description: "Mitkä avatarin Animator-parametrit synkronoituvat Advanced Avatar Settingsin kautta, miten 3200 bitin budjetti ja synkronointirakenne toimivat, miten AAS-valikko käyttää parametrien nimiä ja mitä profiileihin tallennetaan."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Advanced Avatar Settings (AAS) välittää omien Animator-parametriesi arvot muille pelaajille. Parametrit synkronoituvat vain, kun avatarilla on Advanced Avatar Settings käytössä. Niillä on yhteinen 3200 bitin budjetti. Jokainen synkronoitava liuku- tai kokonaisluku vie 32 bittiä, ja kukin enintään kahdeksan totuusarvon ryhmä vie 8 bittiä. Budjettiin mahtumattomat parametrit jäävät paikallisiksi. Väri- ja joystick-valinnat käyttävät parametrien nimissä päätteitä (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Profiileihin tallentuvat vain valikkokohtiin kuuluvat parametrit.

## Mitkä parametrit synkronoituvat

Kun avatar latautuu, `AvatarAnimatorManager.CreateParameterDefinition` suoritetaan kerran kullekin Animator-parametrille. Parametri otetaan mukaan synkronointirakenteeseen vain, jos kaikki ehdot täyttyvät. Avatarin `CVRAvatar`-komponentissa on Advanced Avatar Settings käytössä (`avatarUsesAdvancedSettings`), nimi on kelvollinen eikä ala merkillä `#`, parametri ei ole `Trigger` eikä [ydinparametri](/avatars/animator-parameters/), animaatiokäyrä ei ohjaa sitä ja se mahtuu vielä budjettiin.

Se, näkyykö parametri AAS-valikossa, ei vaikuta sen synkronointiin. Ohjaimen jokainen ehdot täyttävä parametri vie tilaa, myös sellainen, jota et enää käytä. Jos avatarilla ei ole Advanced Avatar Settings käytössä, sen omat parametrit eivät synkronoidu lainkaan.

## Bittibudjetti

`AvatarDefinitions` määrittää rajat.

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

Peli käy parametrit läpi yksitellen ohjaimen järjestyksessä. Parametri, joka nostaisi yhteismäärän yli 3200 bitin, ohitetaan ja jää paikalliseksi. Myöhempi, vähemmän tilaa vievä parametri voi silti mahtua mukaan, esimerkiksi totuusarvo, joka mahtuu jo aloitettuun tavuun. Peli ei varoita parametrin ohittamisesta, joten jätä budjettiin hieman varaa.

## Synkronointirakenne

Kun alustus on valmis, peli järjestää synkronoitavat parametrit tyypin mukaan. Ensin tulevat liukuluvut, sitten kokonaisluvut ja lopuksi totuusarvot. Peli antaa kullekin parametrille synkronointi-indeksin ja pakkaa niiden oletusarvot synkronointidataksi. Se laskee rakenteesta eli nimistä ja tyypeistä myös tiivisteen, jonka avulla vastaanottajat voivat varmistaa muodostaneensa samasta avatarista saman rakenteen.

Avatarin käyttäjän pelissä jokainen kirjoitus synkronoitavaan parametriin päivittää synkronointidatan ja merkitsee kyseisen parametrin muuttuneeksi. Peli lähettää joko koko synkronointidatan rakenteen tiivisteineen tai pelkät muuttuneet arvot indekseineen. Vastaanottaja hyväksyy koko synkronointidatan vain, jos rakenteen tiiviste ja datan koko vastaavat sen omia. Muuttuneet arvot se käsittelee yksitellen. Muiden pelaajien pelissä olevat avatarin kopiot eivät lähetä muutoksia takaisin.

:::note[Coming in public-nightly]
Koontiversiosta 27128313 (2026-12-03) lähtien vastaanottaja pitää toisen pelaajan avatarin passiivisena ja alustamatta, jos sen on odotettava käyttäjän ensimmäistä asentoa ja asetuksia. Aiemmin vastaanottaja aktivoi avatarin ja piilotti sen sitten uudelleen. Jos koko synkronointidata saapuu odotuksen aikana, vastaanottaja säilyttää sen ja tarkistaa sen alustuksen yhteydessä ennen kuin peli ilmoittaa avatarin latautuneen. Vastaanottaja ottaa arvot käyttöön vain, jos rakenteen tiiviste ja datan koko täsmäävät. Peli aktivoi avatarin ennen alustusta, joten sen komponenttien ja skriptien `Awake` ja `OnEnable` suoritetaan edelleen ennen arvojen käyttöönottoa. Peli ilmoittaa latautumisesta myös silloin, kun se hylkää synkronointidatan.
:::

## AAS-valikon kohdat ja parametrien nimet

Alustuksen aikana peli lukee jokaisen `CVRAdvancedSettingsEntry`-kohdan ja kirjaa sen `machineName`-arvon perusteella, mitä Animator-parametreja kohta ohjaa.

| Valikkokohdan tyyppi | Animator-parametrit |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Muut (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Jos värivalitsimen nimi on `HairColor`, lisää ohjaimeen liukulukuparametrit `HairColor-r`, `HairColor-g` ja `HairColor-b`. Yksittäinen `HairColor`-niminen parametri ei saa arvoja värivalitsimelta.

Valikkokohdan käyttämä parametri saa `IsAAS`-merkinnän, jonka perusteella se voidaan tallentaa profiiliin.

## Profiilit

`GetAdditionalSettingsCurrent()` kerää kaikki parametrit, joille `CanSaveToProfile` on tosi.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Profiiliin tallentuvat vain kelvolliset AAS-valikon kohdan parametrit, jotka eivät ole ydinparametreja ja joita animaatiokäyrä ei ohjaa. Jos ohjaat parametria vain skripteillä, parametriohjaimilla tai OSC:llä, se voi silti synkronoitua, jos se mahtuu budjettiin. Profiiliin se ei tallennu.

Kun lataat profiilin, `ApplyAdvancedSettingsFileProfile(values)` kutsuu jokaiselle tallennetulle arvolle metodia `SetParameter` ja ilmoittaa valikolle kutsulla `SendAdvancedAvatarUpdate(name, value, markChange: false)`. `ApplyDefaultAASProfile()` ottaa avatarin oletusarvot käyttöön samalla tavalla.

## Avatarin tarkastelu

Jos teet työkalua tai modia, voit lukea `AvatarAnimatorManager`-luokasta kaksi arvoa.

| Ominaisuus | Merkitys |
| --- | --- |
| `SyncedParameterCount` | Parametrien määrä synkronointirakenteessa. |
| `AasLayoutHash` | Synkronointirakenteen tiiviste. Kahden peliasiakkaan pitäisi ilmoittaa samalle avatarille sama arvo. |

Pelin aiemmissa koontiversioissa oli tyyppikohtaiset laskurit (`AASBitUsage`, `AASSyncedFloatCount` ja vastaavat) ja yksi yhteinen muutoslippu. Nykyisessä koontiversiossa niitä ei enää ole.
