---
title: "Käsieleet"
description: "Mitä arvoja peli kirjoittaa parametreihin GestureLeft ja GestureRight, miten eri VR-ohjaimet tuottavat ne ja miten estetyt avatarit käyttävät niitä."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Peli kirjoittaa käsieleet parametreihin `GestureLeft` ja `GestureRight` liukulukuina väliltä `-1` ja `6`. Arvo `-1` tarkoittaa avointa kättä ja `0` neutraalia asentoa. Välillä `0` ja `1` käsi puristuu asteittain nyrkkiin. Arvot väliltä `2` ja `6` tarkoittavat järjestyksessä peukkua, sormipistoolia, osoitusta, V-merkkiä ja rock-merkkiä. Eleen tuottavat painikkeet tai sormien koukistukset riippuvat käyttämästäsi ohjaimesta.

## Eleiden arvot

CCK määrittelee eleiden nimet tyypissä `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Arvo | Ele |
| --- | --- |
| `-1` | Avoin käsi |
| `0` | Neutraali |
| Välillä `0` ja `1` | Asteittain sulkeutuva nyrkki (`1` on täysin suljettu nyrkki) |
| `2` | Peukku pystyssä |
| `3` | Sormipistooli |
| `4` | Osoitus etusormella |
| `5` | V-merkki (rauhanmerkki) |
| `6` | Rock-merkki |

`GestureLeftIdx` ja `GestureRightIdx` sisältävät samat arvot kokonaisluvuiksi pyöristettyinä (katso [Animator-parametrit](/avatars/animator-parameters/)). Luassa voit lukea ne `Player.Core`-rajapinnan kautta (katso [PlayerAPI](/lua/api/player-api#gesture-values)).

## Toiminta eri ohjaimilla

`CVRXRModule.Update_Gestures()` valitsee yhden kolmesta ohjaustavasta ohjaimen tyypin perusteella.

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### Oletus (Touch-tyyppiset ohjaimet)

Oletusohjaustapa on käytössä, jos käytössä ei ole Index-, Vive- tai Mixed Reality -ohjainta eikä kädenseurantaa. Peli tarkistaa peukalon kosketuksen (jokin syötteistä `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), liipaisimen käytön (`TriggerTouch` tai `Trigger > 0`) ja kahvapainikkeen käytön (`GripTouch` tai `Grip > 0`).

| Peukalon kosketus | Liipaisin | Kahvapainike | Ele |
| --- | --- | --- | --- |
| ei | ei | ei | `-1` avoin käsi |
| kyllä | kyllä | kyllä | asteittain sulkeutuva nyrkki kahvapainikkeen arvon mukaan |
| ei | kyllä | `> 0.5` | `2` peukku pystyssä |
| ei | ei | `> 0.5` | `3` sormipistooli |
| kyllä | ei | `> 0.5` | `4` osoitus etusormella |
| kyllä | ei | ei | `5` V-merkki |
| kyllä | `> 0.5` | ei | `6` rock-merkki |

Muut yhdistelmät antavat arvon `0`. Asteittain sulkeutuva nyrkki edellyttää, että kaikki kolme syötettä ovat aktiivisia. Nyrkin sulkeutuminen seuraa kahvapainikkeen akselin arvoa.

### Vive ja Windows Mixed Reality

Peli tulkitsee kosketuslevyn syötteen kulmana. Syöte tulee arvosta `Primary2DAxis` tai ohittavasta elevalinnasta, kun pidät sitä painettuna. Ele määräytyy sen mukaan, millä sektorilla peukalosi on. `VrViveGestureDeadZone`-kuolleella alueella nyrkki sulkeutuu liipaisimen arvon mukaan. Jos puristat kahvapainikkeen yli arvon `0.5` painamatta kosketuslevyä, saat arvon `-1`.

| Kosketuslevyn sektori | Vasen käsi | Oikea käsi |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` ja `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| kuolleella alueella, kosketuslevyä painamatta | liipaisimen arvo | liipaisimen arvo |
| kahvapainike `> 0.5`, kosketuslevyä painamatta | `-1` | `-1` |

### Index ja XR-kädenseuranta

`Update_Gestures_Index` vertaa viiden sormen normalisoituja koukistusarvoja kahteen raja-arvoon. `VrIndexLowerBound`-rajan alittava arvo lasketaan matalaksi ja vähintään `VrIndexUpperBound`-rajan suuruinen arvo korkeaksi.

| Peukalo | Etusormi | Keskisormi | Nimetön | Pikkusormi | Ele |
| --- | --- | --- | --- | --- | --- |
| matala | matala | matala | matala | matala | `-1` avoin käsi |
| yksikin sormi korkealla | | | | | liipaisimen arvo (asteittain sulkeutuva nyrkki), jos mikään alla olevista riveistä ei täsmää |
| matala | korkea | korkea | korkea | korkea | `2` peukku pystyssä |
| matala | matala | korkea | korkea | korkea | `3` sormipistooli |
| korkea | matala | korkea | korkea | korkea | `4` osoitus etusormella |
| korkea | matala | matala | korkea | korkea | `5` V-merkki |
| korkea | korkea | matala | korkea | korkea | `6` |
| korkea | alle ylärajan | vähintään alaraja | korkea | alle ylärajan | `6` rock-merkki |

Peli tallentaa tuloksen arvoon `GestureRaw`. Index-ohjaimilla ele seuraa tätä arvoa, kun luuranko-ohjaus on käytössä tai kun peli on asetettu päättelemään eleet sormenseurannasta. XR-kädenseurannassa ele seuraa arvoa `GestureRaw`, kun luuranko-ohjaus on käytössä eikä käsi käytä painiketta.

## Estetyt avatarit

Kun avatar on estetty, `CVRBlockedAvatarController` näyttää käden 3D-mallin, jossa on seitsemän blendshapea, ja ohjaa sitä parametreilla `GestureLeft` ja `GestureRight`. Peli muuntaa eleiden arvot blendshape-indekseiksi.

| Ele | Blendshape-indeksi |
| --- | --- |
| `-1` avoin käsi | `0` |
| `4` osoitus etusormella | `1` |
| `3` sormipistooli | `2` |
| `5` V-merkki | `3` |
| muu nollasta poikkeava arvo (esimerkiksi asteittain sulkeutuva nyrkki) | `4` |
| `2` peukku pystyssä | `5` |
| `6` rock-merkki | `6` |
