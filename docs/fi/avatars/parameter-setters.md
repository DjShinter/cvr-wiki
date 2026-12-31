---
title: "Parametrien asettaminen"
description: "Avatarin Animator-parametrien kaikki ajonaikaiset muutostavat: Advanced Settings -valikko, OSC, laukaisimet, parametrivirrat, Lua, WASM ja synkronointi."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "d9a181474632"
---

Avatarin Animator-parametrien arvot voivat muuttua Advanced Settings -valikosta, OSC-sovelluksista, avatarin CCK-komponenteista ja skripteistä. Muutoksen näkyminen muille pelaajille riippuu kirjoitustavasta ja itse parametrista. Tältä sivulta voi selvittää, miksi arvo muuttuu vain avatarin käyttäjän näkymässä tai miksi kirjoitus ei näytä vaikuttavan lainkaan.

## Kirjoitustavat [#who-can-change-a-parameter]

| Kirjoitustapa | Tarvittavat asetukset | Näkyy muille pelaajille |
| --- | --- | --- |
| Advanced Settings -valikko Quick Menu- tai Main Menu -valikossa | Kohta [CVR Avatar](/cck/components/cvr-avatar) -komponentin Advanced Settings -luettelossa | Kyllä |
| Profiilit ja valikon oletusarvot | Ei erillisiä asetuksia. Pelaaja tallentaa profiilit, ja oletusarvot tulevat avatarin valikkokohdista. | Kyllä |
| OSC `/avatar/parameters/<name>` | OSC-sovellus avatarin käyttäjän tietokoneella, katso [OSC](/avatars/osc/) | Kyllä |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Avatarissa oleva laukaisualue, jolle osoittimet saapuvat | Kyllä |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), Output-kentän arvona Avatar Animator | Avatarissa oleva parametrivirran merkintä, katso [Parametrivirrat](/avatars/parameter-streams/) | Kyllä |
| CVR Parameter Stream, Output-kentän arvona Sub Animator | Avatarin toiseen `Animator`-komponenttiin kohdistuva parametrivirran merkintä | Ei |
| Avatarin omaan `Animator`-komponenttiin kohdistuva [CVR Animator Driver](/cck/components/cvr-animator-driver) | Parametriohjain, jonka paikkojen arvoja avatarin animaatiot muuttavat | Kyllä |
| Avatarin Animator-ohjaimen [Animator Driver](/cck/state-behaviours/animator-driver) -tilatoiminto | Tilaan saapumisen ja tilasta poistumisen tehtävät | Kyllä, kun toiminto suoritetaan avatarin käyttäjän peliasiakkaassa |
| Luan `SetParameter` | Lua-skripti, katso [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Kyllä paikallisen pelaajan omalla avatarilla, ei muiden pelaajien avatareilla |
| WASM | Ei mahdollista nykyisessä skriptausta tukevassa buildissa, katso [WASM-skriptit](#wasm-scripts) | |

Taulukon vastaus ”kyllä” tarkoittaa, että arvo kirjoitetaan avatarin käyttäjän omassa peliasiakkaassa ja välittyy muille Advanced Avatar Settings -synkronoinnin kautta. Tämä edellyttää, että parametrille on varattu paikka synkronointidatassa. CVR Avatar -komponentin Advanced Settings -valintaruudun on oltava valittuna, parametrin nimi ei saa alkaa merkillä `#`, parametri ei saa olla laukaisin ja sen on mahduttava 3200 bitin bittibudjettiin ([AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping/)). Jos parametrilla ei ole paikkaa synkronointidatassa, muutos näkyy kirjoitustavasta riippumatta vain avatarin käyttäjän näkymässä.

CVR Parameter Stream ja CVR Advanced Avatar Settings Trigger toimivat vain avatarin käyttäjän omassa avatarin kopiossa. Peli poistaa molemmat komponentit muiden pelaajien kopioista latauksen yhteydessä, joten Sub Animator -merkintä muuttaa kyseistä `Animator`-komponenttia vain avatarin käyttäjän näkymässä.

Animator Driver -tilatoiminto suoritetaan myös muiden pelaajien kopioissa, joissa se muuttaa vain kyseistä kopiota, ellei Local Only -valintaruutua ole valittu. Sen [Synkronointisäännöt](/cck/state-behaviours/animator-driver#sync-rules)-osiossa oleva taulukko kattaa kaikki Animator-komponenttien käyttökohteet. Avatarin omaan `Animator`-komponenttiin kohdistuva CVR Animator Driver kirjoittaa samoin kyseisen parametrin arvon kunkin katsojan kopioon aina, kun animaatio muuttaa parametriohjaimen paikan arvoa kyseisessä kopiossa.

## Kirjoittamisen yhteiset säännöt [#rules-every-path-shares]

Valikko, profiilit, OSC, laukaisin, parametrivirran Avatar Animator -lähtö, Animator Driver -tilatoiminto ja Lua käyttävät samaa pelin parametrien kirjoitustoimintoa. Myös avatarin omaan `Animator`-komponenttiin kohdistuva CVR Animator Driver käyttää sitä, mutta vain avatarin käyttäjän omassa peliasiakkaassa. Kirjoitustoimintoon sovelletaan seuraavia sääntöjä.

1. Nimen on vastattava täsmälleen jotakin avatarin `Animator`-komponentin parametria, myös kirjainkoon osalta. Kirjoitus ohitetaan ilman ilmoitusta, jos Animator-ohjaimessa ei ole kyseistä parametria.
2. Kaikki 25 [ydinparametria](/avatars/animator-parameters/), kuten `GestureLeft` ja `Grounded`, sekä animaatiokäyrien ohjaamat parametrit ovat vain luettavissa. Niihin kohdistuvat kirjoitukset ohitetaan.
3. Arvo muunnetaan parametrille määritettyyn tyyppiin. Float säilyttää arvon sellaisenaan, Int pyöristää sen lähimpään kokonaislukuun ja Bool saa arvon `true`, kun arvo on vähintään `0.5`. Trigger asetetaan, kun arvo on vähintään `0.5`, ja nollataan tätä pienemmillä arvoilla.
4. Jos liukuluvun, kokonaisluvun tai totuusarvon kirjoitus toistaa pelin viimeksi kirjoittaman arvon, se ohitetaan. Katso [Toistuvien arvojen ohitus](#repeated-values-are-skipped).
5. Muutos voi välittyä muille pelaajille vain avatarin käyttäjän omasta peliasiakkaasta ja vain, jos parametrille on varattu paikka synkronointidatassa. Laukaisimet eivät koskaan synkronoidu.

Kaksi komponenttia ohittaa osan näistä säännöistä. CVR Animator Driver asettaa Bool-paikan arvoksi `true` vain, kun arvo ylittää `0.5`. Trigger-paikka puolestaan aktivoi laukaisimen suoraan `Animator`-komponentissa aina, kun sen arvo muuttuu suuremmaksi kuin `0.5`, ilman edellä mainittuja tarkistuksia. Parametrivirran Sub Animator -lähtö kirjoittaa suoraan kohteena olevaan `Animator`-komponenttiin. Int-arvoista poistetaan murto-osa pyöristämättä, Bool saa arvon `true` vähintään arvolla `0.5`, Trigger-parametreihin ei koskaan kirjoiteta ja animaatiokäyrien ohjaamat parametrit ohitetaan. Muiden pelaajien kopioissa CVR Animator Driver kirjoittaa suoraan niiden `Animator`-komponenttiin. Float- ja Int-paikat ohittavat ainoastaan animaatiokäyrien ohjaamat parametrit. Bool- ja Trigger-paikoilla ei ole tällaisia rajoituksia, joten niillä voi muuttaa myös ydinparametria, kuten `Grounded`, tai animaatiokäyrän ohjaamaa totuusarvoa.

## Toistuvien arvojen ohitus [#repeated-values-are-skipped]

Peli muistaa viimeksi kuhunkin parametriin kirjoittamansa liukuluvun, kokonaisluvun tai totuusarvon. Jos kirjoitettava arvo on sama, peli ohittaa kirjoituksen tarkistamatta `Animator`-komponentin nykyistä arvoa. Ohitettu kirjoitus ei välity muille pelaajille eikä siitä tule OSC-ilmoitusta. Laukaisimet ovat poikkeus, sillä ne aktivoituvat jokaisella kirjoituksella.

Ongelma ilmenee vain, jos `Animator`-komponentin arvo muuttuu pelin kirjoitustoiminnon ohi, esimerkiksi Lua-skriptin kutsuessa suoraan Unityn `Animator`-kirjoitusmetodeja. Tämän jälkeen aiemman arvon kirjoittaminen uudelleen millä tahansa tällä sivulla kuvatulla tavalla ei vaikuta, ennen kuin kirjoitettava arvo vaihtuu. Vältä näiden kahden kirjoitustavan yhdistämistä samassa parametrissa. Peli unohtaa aiemmin kirjoitetut arvot, kun se kokoaa Animator-ohjaimen uudelleen. Näin käy, kun istuin- tai kuolemaanimaatio vaihdetaan [korvauspaikkaan](/avatars/override-slots-and-layers/), piilotettu toisen pelaajan avatar näytetään uudelleen tai katsojan peliasiakas poistaa toisen pelaajan avatarin humanoidirigin tai palauttaa sen (Dehumanize Remote Avatars). Ennen versiota 2026.4.0 jokainen kirjoitus välittyi `Animator`-komponenttiin.

## Parametrien näkyminen valikoissa [#what-the-menus-show]

Quick Menu- ja Main Menu -valikkojen Advanced Settings -säätimet päivittyvät, kun muutoksia tehdään valikkojen, OSC:n, laukaisimen, parametrivirran Avatar Animator -lähdön, Animator Driver -tilatoiminnon tai Luan kautta. CVR Animator Driver muuttaa parametria ilmoittamatta siitä valikoille, joten parametriohjaimenkin muuttaman parametrin valikkokohta voi näyttää vanhentunutta arvoa.

Main Menu -valikon avatarin asetussivulla on Auto Apply Changes -vaihtovalinta Apply Changes -painikkeen vieressä (asetus `AvatarSettingsAutoApply`, oletusarvoisesti käytössä). Jos valinta poistetaan käytöstä, asetussivulla tehty muutos näkyy vain sivun esikatseluavatarissa, kunnes pelaaja painaa Apply Changes -painiketta. Vasta silloin muutos välittyy varsinaiseen avatariin ja muille pelaajille.

## WASM-skriptit [#wasm-scripts]

Nykyisessä skriptausta tukevassa buildissa (public-scripting, koontitunnus 27800895) WASM-skripti ei voi kirjoittaa avatarin parametreihin. Avatarin skriptissä jokainen `Animator`-kirjoitusmetodi (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) aiheuttaa poikkeuksen, koska peli ei anna avatarien skripteille omistajakontekstia eikä omaa sisältöä. Pelin lokissa virheen nimi on `WasmAccessDeniedException`, mutta skripti saa poikkeuksen `WasmScripting.WasmRemoteException`, joka sisältää pelin viestin, esimerkiksi `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`. Käsittele se siis tyyppinä `Exception` (katso [Skriptin poikkeukset](/wasm/errors-and-debugging#exceptions-in-your-script)). Maailman tai propin skripti voi kutsua näitä kirjoitusmetodeja vain oman maailmansa tai propinsa Animator-komponenteilla, joten sekään ei pääse käsiksi pelaajien avatareihin. Käytä Advanced Settings -valikkokohtaa tai Luaa, joka sekin toimii vain skriptausta tukevassa buildissa. Parametrien lukeminen onnistuu maailman ja propin skripteistä, katso [Animator-parametrit](/avatars/animator-parameters/#scripting-view).

## Testaus [#testing]

Ota käyttöön Settings > Implementation > OSC > Enable Verbose Logging, jotta kirjoitusten välittymistä voi seurata. Peli kirjaa silloin lokiin jokaisen OSC:n kautta lähettämänsä avatarin parametrin. Peli lähettää parametrin vain, jos kirjoitus todella muutti sitä, joten ohitetusta kirjoituksesta ei tule lokiriviä (katso [OSC](/avatars/osc/)). Tarkista muiden pelaajien näkymä liittymällä samaan instanssiin toisella peliasiakkaalla tai pyytämällä ystävää tarkistamaan avatar. Käytä palvelimelle lähetettyä avataria, sillä Build & Test -avatar ei lähetä parametriarvoja ja näkyy muille pelaajille Incompatible-tilassa. Toisen pelaajan kopiossa näkyvät täsmälleen synkronoidut arvot, ja paikalliset muutokset jäävät näkymättä.
