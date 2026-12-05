---
title: Maailman asetukset
description: "CVR.WorldSettings antaa maailman skriptin piilottaa esineet tai muut pelaajat paikalliselta käyttäjältä."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

`CVR.WorldSettings` antaa maailman skriptin piilottaa esineet tai muut pelaajat paikalliselta käyttäjältä esimerkiksi skriptatun kohtauksen ajaksi. Rajapinnassa on kaksi toimivaa metodia, `SetPropVisibility(bool)` ja `SetPlayerVisibility(bool)`. Molemmat muuttavat sitä, mitä paikallinen käyttäjä näkee ja voi tehdä. Sidonnat ovat vain maailman skriptien käytössä. Esineen tai avatarin skriptissä tuonnit johtavat tyhjiin tynkiin, joten kutsuilla ei ole vaikutusta.

## Rajapinnan määrittely

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

Tyngässä ovat myös `SetPropUsability`, `SetPenVisibility` ja `SetPenUsability`. Ne on kommentoitu pois, eikä niillä ole isäntäsidontaa, joten et voi kutsua niitä.

## Isäntäsidonnat

| Tuonti (moduuli `CVR`) | Omistaja | Käyttöalue | Pelin kutsu |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` rekisteröi `WorldSettingsBindings`-sidonnat. Ne puuttuvat `BindProp`-metodista, joten vain maailman skriptit voivat käyttää niitä. Katso [Rajapintaviite](index.md#world-linker-versus-prop-linker).

## Esineiden näkyvyys

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Tyngän dokumentaation mukaan paikallinen käyttäjä ei voi tuoda esineitä maailmaan eikä näe muiden tuomia esineitä, kun esineiden näkyvyys on pois käytöstä. Maailmaan tuodut esineet poistetaan käytöstä, mutta ne pysyvät ladattuina. Esineiden lataaminen ja instansointi keskeytyvät.

Asetus koskee kutakin peliasiakasta erikseen. Maailman skripti ajetaan kuitenkin jokaisessa peliasiakkaassa. Jos metodia kutsutaan ilman ehtoa, asetus tulee voimaan kaikille instanssin käyttäjille kunkin omalla koneella.

## Pelaajien näkyvyys

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Tyngän dokumentaation mukaan paikallinen käyttäjä ei näe muita käyttäjiä eikä voi käyttää puheviestintää, kun pelaajien näkyvyys on pois käytöstä. Muut käyttäjät näkevät hänet edelleen. Asetus ei vaikuta esineisiin tai kyniin.

## Huomioitavaa

Kummallakaan asetuksella ei ole lukumetodia eikä muutostapahtumaa, joten pidä asetetuista arvoista kirjaa omissa kentissäsi.

Kun maailmasta poistutaan, `WorldLoader` palauttaa esineet ja pelaajat näkyviin. Asetus pysyy maailmassasi voimassa, kunnes muutat sitä. Palauta siis näkyvyydeksi `true`, kun skriptattu kohtaus päättyy.

## Lähde

| Tyyppi | Tehtävä |
| --- | --- |
| `CVR.WorldSettings` | C#-rajapinta ja pois kommentoidut metodit. |
| `WasmScripting.WorldSettingsBindings` | CCK:n isäntäsidonta. |
| `WorldSettingsBindings` | Pelin isäntäsidonta. |

## Aiheeseen liittyvää

Katso [CVR:n isäntäfunktiot](cvr-bindings.md) ja [Käyttöoikeudet](../permissions.md).
