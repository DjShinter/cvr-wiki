---
title: "Käsieleet"
description: "Parametrien GestureLeft ja GestureRight arvot, niiden määräytyminen eri VR-ohjaimilla ja käyttö estetyissä avatareissa."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

Peli kirjoittaa vasemman ja oikean käden eleitä kuvaavat liukuluvut parametreihin `GestureLeft` ja `GestureRight`, joiden pienin arvo on `-1` ja suurin `6`. Arvolla `-1` käsi on auki ja arvolla `0` neutraalissa asennossa. Käsi sulkeutuu asteittain nyrkkiin, kun arvo nousee `0`:sta `1`:een. Kokonaisluvut `2`:sta `6`:een vastaavat järjestyksessä pystyssä olevaa peukaloa, sormipistoolia, osoitusta etusormella, V-merkkiä ja rock-merkkiä. Ohjaimen tyyppi määrää, millä painikkeilla tai sormien koukistuksilla kukin ele syntyy.

## Eleiden arvot [#gesture-values]

Eleiden nimet on määritelty CCK:n tyypissä `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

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

Parametreissa `GestureLeftIdx` ja `GestureRightIdx` ovat samat eleiden arvot kokonaisluvuiksi pyöristettyinä (katso [Animator-parametrit](/avatars/animator-parameters/)). Lua-skriptit voivat lukea pyöristetyt arvot `Player.Core`-rajapinnasta (katso [PlayerAPI](/lua/api/player-api#gesture-values)).

## Eleiden tulkinta eri ohjaimilla [#per-device-behaviour]

Ohjaimen tyypin perusteella `CVRXRModule.Update_Gestures()` valitsee, mitä kolmesta eleiden tulkintatavasta peli käyttää.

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

### Oletustulkinta (Touch-tyyppiset ohjaimet) [#default-touch-style-controllers]

Peli käyttää oletustulkintaa muilla kuin Index-, Vive- ja Mixed Reality -ohjaimilla, kun kädenseurantaa ei käytetä. Eleen tulkintaa varten peli tarkistaa peukalon kosketuksen (jokin syötteistä `Primary2DAxisTouch`, `PrimaryTouch` tai `SecondaryTouch`) sekä liipaisimen (`TriggerTouch` tai `Trigger > 0`) ja kahvapainikkeen (`GripTouch` tai `Grip > 0`) tilan.

| Peukalon kosketus | Liipaisin | Kahvapainike | Ele |
| --- | --- | --- | --- |
| ei | ei | ei | `-1` avoin käsi |
| kyllä | kyllä | kyllä | asteittain sulkeutuva nyrkki kahvapainikkeen arvon mukaan |
| ei | kyllä | `> 0.5` | `2` peukku pystyssä |
| ei | ei | `> 0.5` | `3` sormipistooli |
| kyllä | ei | `> 0.5` | `4` osoitus etusormella |
| kyllä | ei | ei | `5` V-merkki |
| kyllä | `> 0.5` | ei | `6` rock-merkki |

Muille yhdistelmille peli antaa arvon `0`. Asteittain sulkeutuva nyrkki edellyttää, että kaikki kolme syötettä ovat aktiivisia, ja sen sulkeutumisaste määräytyy tarttumisakselin mukaan.

### Vive ja Windows Mixed Reality [#vive-and-windows-mixed-reality]

Peli laskee kosketuslevyn syötteestä kulman, joka kertoo, millä sektorilla peukalo on ja mikä ele sitä vastaa. Syöte saadaan arvosta `Primary2DAxis`, ellei sitä korvaavaa eleanimaatiovalintaa pidetä painettuna. Kun peukalo on asetuksen `VrViveGestureDeadZone` määrittämällä kuolleella alueella, nyrkki sulkeutuu liipaisimen arvon mukaan. Jos kahvapainikkeen arvo ylittää `0.5` eikä kosketuslevyä paineta, eleen arvoksi tulee `-1`.

| Kosketuslevyn sektori | Vasen käsi | Oikea käsi |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` ja `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| kuolleella alueella, kosketuslevyä painamatta | liipaisimen arvo | liipaisimen arvo |
| kahvapainike `> 0.5`, kosketuslevyä painamatta | `-1` | `-1` |

### Index ja XR-kädenseuranta [#index-and-xr-hand-tracking]

`Update_Gestures_Index` vertaa kunkin viiden sormen normalisoitua koukistusarvoa kahteen rajaan. Arvo tulkitaan matalaksi, jos se alittaa rajan `VrIndexLowerBound`, ja korkeaksi, jos se on vähintään `VrIndexUpperBound`.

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

Peli tallentaa tuloksen muuttujaan `GestureRaw`. Index-ohjaimilla tämä arvo määrää eleen, jos luuranko-ohjaus on käytössä tai eleet päätellään sormenseurannasta. XR-kädenseurannassa peli käyttää arvoa `GestureRaw`, jos luuranko-ohjaus on käytössä eikä kädellä käytetä painiketta.

## Estetyt avatarit [#blocked-avatars]

Estetyn avatarin tilalla `CVRBlockedAvatarController` näyttää käden meshin, jossa on seitsemän blendshapea. Peli ohjaa meshiä muuntamalla parametrien `GestureLeft` ja `GestureRight` arvot blendshape-indekseiksi seuraavan taulukon mukaisesti.

| Ele | Blendshape-indeksi |
| --- | --- |
| `-1` avoin käsi | `0` |
| `4` osoitus etusormella | `1` |
| `3` sormipistooli | `2` |
| `5` V-merkki | `3` |
| muu nollasta poikkeava arvo (esimerkiksi asteittain sulkeutuva nyrkki) | `4` |
| `2` peukku pystyssä | `5` |
| `6` rock-merkki | `6` |
