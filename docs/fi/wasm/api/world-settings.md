---
title: Maailman asetukset
description: "CVR.WorldSettings-rajapinnalla maailmaskripti voi piilottaa propit tai muut pelaajat paikalliselta pelaajalta."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

`CVR.WorldSettings`-rajapinnalla maailmaskripti voi piilottaa propit tai muut pelaajat paikalliselta pelaajalta esimerkiksi skriptatun kohtauksen ajaksi. Rajapinnan kaksi toimivaa metodia, `SetPropVisibility(bool)` ja `SetPlayerVisibility(bool)`, vaikuttavat sekä siihen, mitä paikallinen pelaaja näkee, että siihen, mitä hän voi tehdä. Metodit on sidottu vain maailmaskripteille, joten propin tai avatarin skriptissä tuonnit ohjautuvat tynkiin eikä kutsuilla ole vaikutusta.

## Rajapinnan määrittely [#shape]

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

Tyngässä mainitaan myös `SetPropUsability`, `SetPenVisibility` ja `SetPenUsability`, mutta ne on kommentoitu pois eikä niillä ole isäntäsidontaa, joten niitä ei voi kutsua.

## Isäntäsidonnat [#host-bindings]

| Tuonti (moduuli `CVR`) | Omistaja | Käyttöalue | Pelin kutsu |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` rekisteröi `WorldSettingsBindings`-sidonnat vain maailmaskripteille, sillä `BindProp` ei rekisteröi niitä. Linkittäjien erot on kuvattu [rajapintaviitteessä](index.md#world-linker-versus-prop-linker).

## Propien näkyvyys [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Tyngän dokumentaation mukaan propien piilottaminen estää paikallista pelaajaa tuomasta propeja maailmaan ja piilottaa myös muiden pelaajien tuomat propit. Maailmaan jo tuodut propit pysyvät muistissa, vaikka ne poistetaan käytöstä, ja propien lataus verkosta sekä niiden instansointi keskeytyvät.

Asetus on peliasiakaskohtainen, mutta maailmaskripti suoritetaan jokaisessa peliasiakkaassa. Jos skripti kutsuu metodia ilman ehtoa, asetus tulee voimaan kaikille instanssin pelaajille kunkin omalla koneella.

## Pelaajien näkyvyys [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Tyngän dokumentaation mukaan muiden pelaajien piilottaminen estää paikallista pelaajaa näkemästä heitä ja käyttämästä puheviestintää. Muut pelaajat näkevät silti paikallisen pelaajan, ja propit sekä kynät toimivat tavalliseen tapaan.

## Asetusten seuranta ja palautus [#notes]

Pidä asetusten arvot tallessa skriptin omissa kentissä, sillä kummallakaan asetuksella ei ole lukumetodia eikä muutostapahtumaa.

Kun maailma puretaan muistista, `WorldLoader` palauttaa propit ja pelaajat näkyviin, joten asetus ei siirry seuraavaan maailmaan. Saman maailman sisällä asetus pysyy voimassa, kunnes skripti muuttaa sitä. Palauta siksi näkyvyys asettamalla arvoksi `true`, kun skriptattu kohtaus päättyy.

## Lähde [#source]

| Tyyppi | Tehtävä |
| --- | --- |
| `CVR.WorldSettings` | C#-rajapinta ja pois kommentoidut metodit. |
| `WasmScripting.WorldSettingsBindings` | CCK:n isäntäsidonta. |
| `WorldSettingsBindings` | Pelin isäntäsidonta. |

## Aiheesta lisää [#related]

Sidonnoista ja niiden käyttöehdoista kerrotaan lisää sivuilla [CVR:n isäntäfunktiot](cvr-bindings.md) ja [Käyttöoikeudet](../permissions.md).
