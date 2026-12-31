---
title: Rajapintaviite
description: "ChilloutVR:n WASM-kutsut, tyyppisivujen saatavuusmerkinnät maailmoille, propeille ja avatareille, objektien muokkausoikeudet ja estetyt kutsut."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "39eabaf4caf3"
---

Tavallisen C#-koodin lisäksi `WasmBehaviour`-skripteissä voi käyttää ChilloutVR:n rajapintaa, nimiavaruuden `WasmScripting` aputoimintoja ja suurta osaa Unityn rajapinnasta. Sivulla esitellään kunkin osan sisältö, tyyppisivujen saatavuusmerkinnät, skriptin oikeudet muuttaa objekteja ja se, mitä tapahtuu, jos kutsu ei toimi skriptin sisältötyypissä.

Osio koskee CCK:n versiota 4.0.3-Preview.2-WASM (CCK:n WASM-moduuli 0.0.86) ja pelin public-scripting-haaran 31.12.2026 päivättyä buildia (koontitunnus 27800895).

## Käytettävissä olevat kutsut [#what-you-can-call]

| Osa | Nimiavaruudet | Sisältö | Ohjeet |
| --- | --- | --- | --- |
| ChilloutVR:n rajapinta | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput` sekä `Networking` ja `SendType` (buildissa nimiavaruudessa `CVR` ja Unityssa nimiavaruudessa `WasmScripting`, joten ota molemmat nimiavaruudet käyttöön) | [CVR-rajapinta](cvr-bindings.md) |
| Skriptauksen aputoiminnot | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` sekä serialisointi- ja tapahtumaattribuutit | [CVR-rajapinta](cvr-bindings.md), [BufferReader ja BufferWriter](buffer-reader-writer.md), [Käytettävissä olevat attribuutit](available-attributes.md) |
| Unityn rajapinta | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Noin 320 tyyppiä sijainnin, kierron ja skaalan käsittelyyn, fysiikkaan, renderöintiin, ääneen, animointiin, käyttöliittymiin, tekstiin ja navigointiin | [UnityEngine-rajapinta](unity-surface.md), [Tyyppiviite](/wasm/api/types/), [Rajapinnan sidonnat](bindings-surface.mdx) |
| Tavallinen C# | `System` ja muu .NET | Matematiikka, merkkijonot, kokoelmat, LINQ ja Unityn arvotyypit, kuten `Vector3`, `Quaternion` ja `Color` | Suoritetaan skriptin sisällä ilman kutsuja peliin, joten toimii kaikissa sisältötyypeissä |

Muut toiminnot, kuten `Application`, `PlayerPrefs` ja korutiinit, puuttuvat kokonaan. Sivulla [Puuttuvat rajapinnat](not-exposed.md) esitellään tavallisimmat puuttuvat toiminnot ja korvaavat ratkaisut.

## Koodin kääntyminen Unityssa ja koonnissa [#write-code-that-compiles-in-unity-and-in-the-build]

Skripti käännetään kahdesti. Unity käyttää käännöksessä CCK:n kopiota rajapinnasta, jotta skriptiä voi muokata ja sen kenttien arvot asettaa Inspector-ikkunassa. Koontivaiheessa CCK kääntää skriptin uudelleen pelissä käytettävää rajapintaa vasten (CCK:n WASM-moduuli 0.0.86). Skriptin toiminnan kannalta ratkaiseva on toinen käännös, sillä rajapinnat poikkeavat toisistaan.

| Unityssa | Buildissa | Toimintaohje |
| --- | --- | --- |
| Unityn jäsenet, joille ei ole sidontaa, kuten `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Puuttuvat. Koonti epäonnistuu yleensä virheeseen CS0103, CS0117, CS0246 tai CS1061 | Jätä ne pois. Sijoita vain Unityssa käytettävät attribuutit ehdon `#if !CVR_SCRIPTING_ENVIRONMENT` sisään |
| `Networking` ja `SendType` ovat nimiavaruudessa `WasmScripting` | Ne ovat nimiavaruudessa `CVR` | Kirjoita `using CVR;` ja `using WasmScripting;` ja käytä lyhyitä nimiä |
| `WasmAccessDeniedException` on olemassa | Puuttuu tällä nimellä | Sieppaa `Exception`, katso [Siepattavat virheet](#errors-you-can-catch) |
| `CVRFile.Bytes` on tyyppiä `byte[]` | Tyyppi on `Span<byte>` | Käsittele arvoa span-näkymänä |
| `CVR.CVRCamera` on olemassa | Puuttuu | Älä käytä sitä, katso [CVR:n kamerat](cvr-camera.md) |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` puuttuvat | Ovat olemassa | Sijoita niitä käyttävä koodi ehdon `#if CVR_SCRIPTING_ENVIRONMENT` sisään. Ainoastaan `CVRUtils.CrashVM()` tekee jotain, katso [Rajat](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` on nimiavaruudessa `ABI_RC.Core` | Nimi on `CVR.CVRLayers` | Käytä sivulla [Tasot](/cck/layers#the-layer-table) lueteltuja tasojen numeroita |

Molemmissa ympäristöissä syntyy ristiriita yhdestä nimestä. Kun koodissa on sekä `using CVR;` että `using UnityEngine;`, nimi `Avatar` voi tarkoittaa tyyppiä `CVR.Avatar` tai `UnityEngine.Avatar`. Kirjoita siis `CVR.Avatar`, muuten käännös epäonnistuu virheeseen CS0104.

Koonti määrittelee sisältötyypin perusteella myös yhden symboleista `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` tai `CVR_SCRIPTING_CONTEXT_AVATAR`. Ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD` voi jättää vain maailmoille tarkoitetun koodin pois propin buildista. Unity ei määrittele näistä mitään, ja ajon aikana saman tiedon saa metodilla `WasmUtils.GetObjectContext()`.

Symboli `CVR_SCRIPTING_ENVIRONMENT` on määritelty jokaisessa buildissa, mutta Unityssa sitä ei määritellä. Ehto `#if CVR_SCRIPTING_ENVIRONMENT` piilottaa vain buildissa käytettävät nimet Unitylta ja `#if !CVR_SCRIPTING_ENVIRONMENT` jättää vain Unityssa käytettävän koodin pois buildista (katso [Esikääntäjän määrittelyt](../authoring.md#compile-defines)).

## Tyyppisivujen lukeminen [#reading-a-type-page]

Jokaisella sidotulla tyypillä on oma sivu [tyyppiviitteessä](/wasm/api/types/). Kullakin jäsenellä on kolme saatavuusmerkintää, yksi maailmaskripteille, yksi propien skripteille ja yksi avatarien skripteille.

| Merkintä | Merkitys |
| --- | --- |
| Works | Kutsu toimii. Access-sarake kertoo, mitkä objektit kelpaavat kohteiksi |
| Limited | Vain osa ylikuormituksista toimii tai ainoastaan lukeminen tai kirjoittaminen onnistuu |
| Does nothing | Jäsen toimii vain maailmoissa. Propissa tai avatarissa kutsu kääntyy, mutta ei tee mitään ja palauttaa oletusarvon |
| Throws | Kutsu aiheuttaa poikkeuksen. Avatareissa tämä koskee kaikkia jäseniä, joille tehdään käyttöoikeustarkistus |

| Access | Merkitys |
| --- | --- |
| none | Tarkistusta ei tehdä, joten kutsu toimii myös avatarien skripteissä |
| any target | Mikä tahansa objekti kelpaa. Kutsu ei heitä poikkeusta maailmoissa eikä propeissa, mutta avatareissa poikkeus tulee aina |
| own or other content | Skriptin oma sisältö ja muu skenessä oleva sisältö kelpaavat. Prefab-resurssi aiheuttaa poikkeuksen |
| own content only | Kutsu heittää poikkeuksen, ellei objekti kuulu skriptin omaan sisältöön |
| spawner's copy only | Propissa kutsu on sallittu vain sen pelaajan peliasiakkaassa suoritettavalle kopiolle, joka toi propin maailmaan. Maailmaskriptit läpäisevät tarkistuksen aina |

Saman ominaisuuden lukemiseen ja kirjoittamiseen pätevät usein eri ehdot. Ominaisuuden `Transform.position` voi lukea muusta sisällöstä, mutta kirjoittaminen edellyttää skriptin omaa sisältöä. Sivulta [Rajapinnan sidonnat](bindings-surface.mdx) voi hakea kaikkien jäsenten vastaavat tiedot sekä tarkistaa, säilyttääkö peli kunkin komponenttityypin avatareissa, propeissa ja maailmoissa.

## Skriptin oma sisältö [#your-own-content]

Useimmat objektiin kohdistuvat kutsut tarkistavat ensin, mihin sisältöön objekti kuuluu.

| Skriptin sijainti | Skriptin oma sisältö |
| --- | --- |
| Maailma | Kaikki maailman oman skenen objektit, myös skriptin sinne luomat objektit |
| Prop | Propin juuriobjekti ja kaikki sen alla olevat objektit |
| Avatar | Nykyisessä pelin buildissa ei mitään käytettävissä olevaa sisältöä, katso jäljempänä |

Muu sisältö kattaa kaiken muun, kuten pelaajat ja heidän avatarinsa, muut propit, portaalit ja pelin omat objektit. Muun sisällön lukeminen yleensä onnistuu, mutta sen muuttaminen aiheuttaa poikkeuksen. Jos prefab-resurssi ei sijaitse missään skenessä, kaikki siihen kohdistuvat kutsut estetään, myös lukeminen ja `Instantiate`. Kun maailmaan tarvitaan kopioita objektista, pidä skenessä käytöstä poistettu malliobjekti ja luo kopiot siitä. Staattisilla jäsenillä, kuten `Physics.Raycast` ja `Time.time`, ei ole kohdeobjektia, joten niihin vaikuttaa vain skriptin sisältötyyppi.

Propin skriptit suoritetaan kaikissa peliasiakkaissa, joihin prop on ladattu ja joissa Scripts-sisältösuodatin sallii niiden suorituksen (oletuksena propin maailmaan tuoneen pelaajan ja hänen ystäviensä peliasiakkaissa). Propin maailmaan tuoneen pelaajan tietokoneessa suoritettava kopio on omistaja. Muut kopiot eivät ole omistajia, ja osa kutsuista, kuten `Prop.Destroy()`, on varattu omistajan kopiolle. `WasmUtils.GetOwnerContext()` kertoo kopion omistajakontekstin. Myös maailmaskriptit suoritetaan kaikissa peliasiakkaissa, ja ne läpäisevät kaikki omistajuustarkistukset.

Avatarien skriptit ladataan ja suoritetaan, mutta nykyisessä pelin buildissa niillä ei ole omistajaa, joten jokainen käyttöoikeustarkistuksen sisältävä kutsu aiheuttaa poikkeuksen. Tämä koskee kaikkia Unityn jäseniä paitsi jäseniä `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` ja `Object.GetHashCode` sekä kaikkia tilaa muuttavia CVR-kutsuja. Tavallinen C#-koodi, useimmat CVR:n lukumetodit (paitsi `Player.GetUserId()` ja `GetUsername()`), `Networking`, `CVRInput` ja `== null` -tarkistukset toimivat edelleen. Kunkin jäsenen saatavuus on merkitty tyyppisivuille.

Tarkista ennen objektin muuttamista sen käyttöalue kutsumalla metodia `WasmUtils.GetScopeContext(obj)`. Se palauttaa skriptin omalle sisällölle arvon `Self`, muulle sisällölle arvon `ExternalContent` ja prefab-resurssille arvon `None`. Tämä maailman tai propin skripti kiertää sille määritettyä objektia vain, jos objekti kuuluu samaan maailmaan tai propiin.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Unityn Play Mode ei testaa näitä ehtoja. Editorissa CCK käsittelee kaikkia objekteja skriptin omana sisältönä ja jokaista skriptiä omistajana, joten pelissä poikkeuksen aiheuttava kutsu toimii siellä normaalisti. Testaa maailmaskriptit pelissä Build & Test -toiminnolla. Nykyisessä pelin buildissa Build & Test ei tuo propeja maailmaan, joten lähetä prop, tuo se maailmaan ja tarkista sen toiminta myös toisella peliasiakkaalla, joka ei tuonut propia maailmaan. Toinen peliasiakas suorittaa propin skriptin vain, jos sen pelaaja on propin maailmaan tuoneen pelaajan ystävä tai jos pelaaja on asettanut propien Scripts-suodattimen arvoksi Show.

## Toimimattomat kutsut eri sisältötyypeissä [#when-a-call-does-not-work-where-you-are]

Seurauksia on neljä erilaista, joista vain ensimmäinen näkyy koonnin aikana.

| Tapahtuma | Tilanne | Havaittava seuraus |
| --- | --- | --- |
| Koonti epäonnistuu | Jäsentä ei ole buildin rajapinnassa | CCK:n koontitulosteessa näkyy C#-virhe, yleensä CS0103, CS0117, CS0246 tai CS1061, vaikka Unity käänsi skriptin |
| Kutsu ei tee mitään | Propin tai avatarin skripti kutsuu vain maailmoissa käytettävää jäsentä | Virhettä ei tule. Lukuarvot ovat 0, `bool` on epätosi ja tietuerakenteet on nollattu. Unityn jäsenet palauttavat merkkijonojen ja taulukoiden tilalla arvon `null`, kun taas CVR:n jäsenet, kuten `FileStorage`, palauttavat tyhjiä merkkijonoja ja taulukoita. Objektin palauttava kutsu palauttaa arvon `null` tai objektin, jonka arvo ei ole `null` mutta joka ei vastaa todellista objektia. Sen käyttäminen aiheuttaa virheen `Handle resolves to ..., expected ...` tai kohdistuu skriptin oman sisällön toiseen objektiin |
| Kutsu heittää poikkeuksen | Käyttöoikeustarkistus epäonnistuu, jokin raja tulee vastaan tai jäsentä ei ole toteutettu | Poikkeus sisältää pelin virheilmoituksen, katso jäljempänä |
| Skriptin suoritus keskeytetään | Yksittäinen kutsu ylittää aikabudjettinsa | Katso [Rajat](../limits.md) |

Jos yhteistä koodia saatetaan käyttää propissa, tarkista sisältötyyppi metodilla `WasmUtils.GetObjectContext()` ennen vain maailmoissa käytettävän jäsenen kutsumista. Toimimattomasta kutsusta ei saa jälkikäteen ilmoitusta.

### Siepattavat virheet [#errors-you-can-catch]

Taulukossa ovat tavallisimmat virheilmoitukset.

| Ilmoitus | Syy |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Skripti yritti muuttaa muuhun sisältöön kuuluvaa kohdetta |
| `... requires Self or ExternalContent scope, the target object is None.` | Objekti on prefab-resurssi |
| `... requires Any owner context, this script runs as None.` | Avatarin skripti kutsui jäsentä, jolle tehdään käyttöoikeustarkistus |
| `... requires Self owner context, this script runs as Other.` | Muu kuin propin maailmaan tuoneen pelaajan kopio kutsui vain omistajalle sallittua jäsentä |
| `The method or operation is not implemented.` | Jäsen on olemassa, mutta sitä ei ole vielä toteutettu (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` ja muut vastaavat | Turvallisuusraja, katso [Rajat ja turvallisuussäännöt](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | Pelaaja ei ole antanut tiedostotallennuksen käyttöoikeutta |

Käyttöoikeusvirheilmoituksen ensimmäinen sana ilmoittaa jäsenen nimen pelin käyttämässä muodossa, esimerkiksi `Transform_set_position_1` ominaisuuden `Transform.position` kirjoitusmetodille.

Koontitapa määrää, mitä `catch` vastaanottaa. Tavallisessa buildissa (Build & Test tai lähetys) jokainen pelin ilmoittama virhe välittyy tyypin `WasmScripting.WasmRemoteException` poikkeuksena, joka sisältää edellä kuvatun ilmoituksen. Tyyppi on olemassa vain buildissa, joten Unity ei pysty kääntämään sitä käyttävää `catch`-lohkoa. Virheenkorjausbuildissa (Unityn Play Mode tai virheenkorjaus käytössä kohteessa `CCKWasmProjectDescriptor`) CCK käärii jokaisen `try`-lohkon sisällä heitetyn poikkeuksen toiseen poikkeukseen ennen `catch`-lohkon käsittelyä, myös skriptin oman koodin virheet. Tällöin `e.Message` ei sisällä varsinaista virheilmoitusta (kääreellä ei ole omaa ilmoitusta, ja ilman reflektiota teksti on esimerkiksi `Exception_WasThrown, ...`). Varsinainen poikkeus on `e.InnerException`. Sieppaa siis aina yleinen `Exception` ja lue `e.GetBaseException().Message` kuten edellä olevassa esimerkissä. Tiettyyn tyyppiin rajattu `catch`, kuten `catch (IndexOutOfRangeException)`, tunnistaa poikkeuksen tavallisessa buildissa, mutta ei koskaan virheenkorjausbuildissa.

Peli kirjoittaa lokiinsa myös esimerkiksi rivin `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` sekä koko poikkeuksen riippumatta siitä, sieppaako skripti sen. Myös sieppaamaton poikkeus kirjataan lokiin (tapahtumasta `OnWorldPermissionsChanged` se näkyy poikkeuksena `TrapException`, katso [Maailman käyttöoikeudet](../world-permissions.md#when-your-script-learns-the-answer)). Tapahtumassa, joka välitetään kaikille sisällön skripteille kerralla, kuten `Update`, sieppaamaton poikkeus päättää tapahtuman myös muiden skriptien osalta. Samassa maailmassa tai propissa vielä `Update`-kutsua odottavat käyttäytymiskomponentit jäävät sillä ruudulla ilman kutsua.

### Objektiviitteet [#objects-you-hold]

Rajapinnan palauttamat objektit ovat viitteitä pelin objekteihin. Peli säilyttää viitteitä skriptikohtaisessa taulukossa kyseisessä peliasiakkaassa. Tarkista viitteet ehdolla `== null`, joka tarkistaa peliltä, onko objekti vielä olemassa. Ilmaukset `is null`, `?.` ja `??` tarkastelevat pelkkää C#-muuttujaa. Tuhottu objekti vertautuu samaksi kuin `null`, ja siihen kohdistuvat kutsut aiheuttavat poikkeuksen.

Viite on merkityksellinen vain kyseiselle skriptille sen omassa peliasiakkaassa. Älä tallenna viitettä tiedostotallennustilaan tai lähetä sitä verkkoviestissä. Lähetä sen sijaan pysyvämpi tunniste, kuten `Player.GetNetworkId()` tai oman sisällön objektitaulukon indeksi. Palautettavat taulukot, esimerkiksi `Player.GetAllPlayers()` tai `GetComponents<T>()`, ovat kutsuhetkellä muodostettuja kopioita. Kutsu metodia uudelleen, kun tarvitaan ajantasaisia tietoja, ja säilytä haetut tiedot kentissä, jotta niitä ei tarvitse hakea joka ruudulla (katso [Suorituskyky](../performance.md)).

Kaikki skriptin koodi suoritetaan pelin pääsäikeessä koodin käynnistäneen tapahtumakutsun aikana. Reflektio on poissa käytöstä, ellei sitä oteta käyttöön kohteessa `CCKWasmProjectDescriptor`. Reflektion käyttöönotto kasvattaa moduulia huomattavasti.

## Ohjeet käyttötarkoituksittain [#where-to-find-each-area]

| Käyttötarkoitus | Sivu |
| --- | --- |
| Pelaajien, propien, avatarien ja portaalien etsiminen | [CVR-rajapinta](cvr-bindings.md) |
| Paikallisen pelaajan liikuttaminen, nopeuden, hyppäämisen tai painovoiman muuttaminen | [LocalPlayer.CharacterController](character-controller.md) |
| Pelaajan syötteiden lukeminen tai korvaaminen | [CVR:n syötteet](cvr-input.md) |
| Propien tai muiden pelaajien piilottaminen | [Maailman asetukset](world-settings.md) |
| Pelaajan kameran tai oman sisällön kameroiden käyttäminen | [CVR:n kamerat](cvr-camera.md) |
| Tietojen lähettäminen muille pelaajille | [Verkkoliikenne](../networking.md) ja [BufferReader ja BufferWriter](buffer-reader-writer.md) |
| Tietojen tallentaminen käyntikertojen välillä | [Tiedostotallennus](../file-storage.md) ja [Maailman käyttöoikeudet](../world-permissions.md) |
| Kenttien arvojen asettaminen Inspector-ikkunassa, metodien kutsuminen painikkeista | [Käytettävissä olevat attribuutit](available-attributes.md) ja [Serialisointi](../serialization.md) |
| Reagointi pelaajien saapumiseen, laukaisimiin ja syötteisiin | [Tapahtumat](../events.md) |
| Unityn tyyppien käyttäminen ja niiden rajoitusten selvittäminen | [UnityEngine-rajapinta](unity-surface.md) |
| Puuttuvan toiminnon syyn selvittäminen | [Puuttuvat rajapinnat](not-exposed.md) |
| Yksittäisen jäsenen tarkistaminen | [Tyyppiviite](/wasm/api/types/) tai [Rajapinnan sidonnat](bindings-surface.mdx) |
