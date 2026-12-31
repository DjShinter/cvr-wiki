---
title: Maailman asetukset
description: "CVR.WorldSettings: propien tai muiden pelaajien piilotus paikalliselta pelaajalta maailmaskriptillä esityksessä tai hiljaisessa huoneessa ja näkyvä tulos."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

`CVR.WorldSettings`-rajapinnalla maailmaskripti voi piilottaa propit tai muut pelaajat paikalliselta pelaajalta esimerkiksi elokuvahuoneessa, esityksen aikana tai yksin ratkaistavassa pulmatehtävässä. Molemmat kutsut vaikuttavat vain kyseisen peliasiakkaan näkymään ja toimivat vain maailmaskripteissä.

## Jäsenet [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

CCK:n luokkaan sisältyvät myös `SetPropUsability`, `SetPenVisibility` ja `SetPenUsability`, mutta ne on kommentoitu pois, joten ne eivät ole skriptin käytettävissä.

Propin tai avatarin skriptissä molemmat kutsut kääntyvät, mutta niillä ei ole vaikutusta. Kummallakaan asetuksella ei ole lukumetodia eikä tapahtumaa, joten pidä asetetut arvot tallessa skriptin omissa kentissä. Jos kutsulle annetaan jo voimassa oleva arvo, mitään ei tapahdu eikä viestiä näytetä.

## Propien näkyvyys [#prop-visibility]

`SetPropVisibility(false)` vaikuttaa peliasiakkaassa neljään asiaan. Jos pelaaja on tuonut maailmaan propeja, ne poistetaan kaikilta, ja HUD-näytössä näkyvät ilmoitus "Your props were removed" ja selite "This world hides props for you". Muiden pelaajien propit kytketään pois päältä, mutta ne pysyvät ladattuina, joten ne saadaan myöhemmin heti takaisin näkyviin. Uusia propeja ei voi tuoda maailmaan, ja peli ilmoittaa syyksi "This world hides props for you". Muiden pelaajien piilotuksen aikana maailmaan tuomat propit ladataan vasta, kun propit taas näytetään.

`SetPropVisibility(true)` kytkee propit takaisin päälle ja antaa latausta odottavien propien latautua ja tulla näkyviin. Pelaajalta poistetut propit eivät palaudu, vaan ne on tuotava uudelleen maailmaan.

## Pelaajien näkyvyys [#player-visibility]

`SetPlayerVisibility(false)` kytkee kaikki muut pelaajat pois päältä kyseisessä peliasiakkaassa, sekä avatarit että puheäänen. Myös myöhemmin liittyvät tai avataria vaihtavat pelaajat pysyvät piilossa. HUD-näytössä näkyvät ilmoitus "Player visibility changed by world!" ja selite "Other players are now hidden for you". `SetPlayerVisibility(true)` palauttaa pelaajat näkyviin ja näyttää viestin "Other players are now visible for you".

Muut pelaajat voivat edelleen nähdä ja kuulla paikallisen pelaajan, koska asetus vaikuttaa vain tämän peliasiakkaaseen. Asetus ei vaikuta propeihin.

## Vaikutus eri pelaajiin [#who-it-affects]

Maailmaskripti toimii jokaisessa peliasiakkaassa, joten ilman ehtoa tehty kutsu piilottaa propit tai pelaajat kaikilta instanssin pelaajilta, kultakin omassa peliasiakkaassaan. Jos muutoksen on tarkoitus koskea yhtä pelaajaa, tee päätös kyseisen pelaajan peliasiakkaassa esimerkiksi silloin, kun paikallinen pelaaja saapuu laukaisualueelle.

Tämä laukaisutörmäyttimeen liitetty maailmaskripti piilottaa muut pelaajat alueella olevalta pelaajalta ja palauttaa heidät näkyviin, kun pelaaja poistuu alueelta.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## Käyttö ilman skriptiä [#without-a-script]

Maailman `CVRWorld`-komponentilla on kaksi samaan tarkoitukseen sopivaa julkista metodia, `SetPlayerPropVisibility(bool)` ja `SetPlayerRemotePlayerVisibility(bool)`. Peli hyväksyy molemmat maailman Unity-tapahtumissa, joten esimerkiksi painike tai vuorovaikutteinen objekti voi kutsua niitä ilman koodia.

## Asetusten palautuminen [#when-it-resets]

Kun pelaaja poistuu maailmasta, molemmat näkyvyysasetukset palautuvat, joten ne eivät vaikuta seuraavaan maailmaan. Maailman sisällä asetetut arvot pysyvät voimassa, kunnes niitä muutetaan. Palauta näkyvyys aina, kun piilotusta edellyttänyt kohtaus päättyy, myös yllä olevan esimerkin tapaan metodissa `OnDisable`.

## Testaaminen [#testing]

Build & Test käynnistää maailman paikallisessa testi-instanssissa, johon toinen peliasiakas ei voi liittyä. Lähetä maailma ja liity samaan instanssiin toisella peliasiakkaalla. Tarkista, että HUD-näytössä näkyy viesti kerran kutakin muutosta kohden, että toisella peliasiakkaalla maailmaan tuotu prop katoaa ja palaa näkyviin ja että toinen peliasiakas näkee ensimmäisen pelaajan silloinkin, kun ensimmäiseltä pelaajalta on piilotettu muut pelaajat. Unityn Play Mode -tilassa nämä vaikutukset eivät näy, koska propit, pelaajat ja HUD-näyttö ovat olemassa vain pelissä.

## Aiheesta lisää [#related]

Muut ChilloutVR:n rajapinnat kuvataan sivulla [CVR-rajapinta](cvr-bindings.md#worldsettings) ja tapahtumat `OnPlayerTriggerEnter` ja `OnPlayerTriggerExit` sivulla [Tapahtumat](../events.md).
