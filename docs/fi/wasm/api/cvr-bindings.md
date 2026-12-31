---
title: CVR-rajapinta
description: "ChilloutVR:n WASM-rajapinta tyypeittäin (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage ym.): allekirjoitukset ja saatavuus."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "3dac43cd83bc"
---

Näillä ChilloutVR:n tyypeillä skripti voi hakea pelaajia, propeja, avatareja ja portaaleja, siirtää paikallista pelaajaa, lähettää verkkoviestejä ja tallentaa tiedostoja. Kustakin jäsenestä käy ilmi C#-allekirjoitus, palautusarvo tai toiminta, tuetut sisältötyypit sekä kutsussa huomioitavat asiat.

Taulukot koskevat CCK:n versiota 4.0.3-Preview.2-WASM (CCK:n WASM-moduuli 0.0.86) ja pelin public-scripting-haaran 31.12.2026 päivättyä buildia (koontitunnus 27800895).

## Taulukoiden lukeminen [#reading-the-tables]

Toimii-sarake kertoo, missä sisältötyypeissä kutsu vaikuttaa. ”Kaikki” tarkoittaa maailman, propin ja avatarin skriptejä. Merkintä ”maailma, prop” tarkoittaa, että jäsen tekee käyttöoikeustarkistuksen. Se toimii maailmoissa ja propeissa, mutta aiheuttaa avatarin skriptissä poikkeuksen, koska pelin nykyisessä buildissa avatarin skripteillä ei ole omistajaa ja jokainen tarkistus vaatii omistajan (katso [Oma sisältö](index.md#your-own-content)). Merkintä ”maailma” tarkoittaa vain maailmaskriptejä. Propissa tai avatarissa tällainen kutsu kääntyy, mutta sillä ei ole vaikutusta ja se palauttaa oletusarvon.

Kutsu vaikuttaa paikalliseen peliasiakkaaseen. Tietoja välitetään muille pelaajille vain, jos taulukkorivillä niin kerrotaan. Maailmaskriptit toimivat kuitenkin instanssin kaikilla peliasiakkailla ja propien skriptit kaikilla niiden suorituksen sallivilla peliasiakkailla. Paikallista pelaajaa muuttava koodirivi (palautus aloituspisteeseen, teleporttaus, nopeuden muutos) vaikuttaa siis jokaiseen pelaajaan, jonka peliasiakas suorittaa sen. Kun vaikutuksen on kohdistuttava vain yhteen pelaajaan, tarkista ensin esimerkiksi laukaisutapahtumassa `player == LocalPlayer.PlayerObject` tai propissa `WasmUtils.GetOwnerContext()`.

`Player`, `Prop`, `Avatar` ja muut vastaavat objektit ovat viitteitä pelin objekteihin. Samaan pelaajaan osoittavat viitteet ovat `==`-vertailussa yhtä suuret. Poistuneeseen kohteeseen osoittava viite (esimerkiksi instanssista lähtenyt pelaaja tai poistettu prop) on vertailussa yhtä suuri kuin `null`. Skripti saa virheet poikkeuksina, jotka sisältävät pelin virheilmoituksen. Katso [Kun kutsu ei toimi kyseisessä sisältötyypissä](index.md#when-a-call-does-not-work-where-you-are).

Lisää skriptin alkuun sekä `using CVR;` että `using WasmScripting;`. `Networking` ja `SendType` kuuluvat `WasmScripting`-nimiavaruuteen Unityn kääntäessä skriptiä ja `CVR`-nimiavaruuteen CCK:n kootessa sitä. Täydellinen tyyppinimi aiheuttaa siksi virheen toisessa näistä vaiheista.

## Player [#player]

`CVR.Player` vastaa yhtä instanssin pelaajaa, paikallista pelaajaa tai jotakuta muuta.

| Jäsen | Palautusarvo tai toiminta | Toimii | Huomautukset |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Kaikki instanssin pelaajat | kaikki | Muut pelaajat ensin, paikallinen pelaaja viimeisenä |
| `static Player[] GetRemotePlayers()` | Kaikki muut pelaajat paitsi paikallinen pelaaja | kaikki | |
| `string GetUserId()` | Pelaajan käyttäjätunniste | maailma, prop | `00000000-0000-0000-0000-000000000000`, ellei pelaaja ole myöntänyt nykyiselle maailmalle käyttöoikeutta `AccessUserIdentity`, katso alta |
| `string GetUsername()` | Pelaajan näyttönimi | maailma, prop | Ei vaadi pelaajan myöntämää käyttöoikeutta |
| `short GetNetworkId()` | Tunniste, jolla verkkoviestit osoitetaan pelaajalle | kaikki | Lähetä tämä tunniste `Player`-objektin sijaan, kun muille peliasiakkaille on välitettävä tieto tietystä pelaajasta |
| `GameObject GetGameObject()` | Pelaajan juuriobjekti | kaikki | Vain luettavissa, skriptin oman sisällön ulkopuolella |
| `AvatarPoint GetViewPoint()` | Avatarin katselupiste | kaikki | Katso [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Piste, josta pelaajan puheääni kuuluu | kaikki | Pää, käsi tai lantio sen mukaan, mikä on asetettu avatarin äänipisteen emoluuksi |
| `float GetInitialHeight()` | Avatarin alkuperäinen silmänkorkeus metreinä sellaisena kuin avatar on julkaistu | kaikki | 1,8, jos toisen pelaajan avataria ei ole ladattu |
| `float GetCurrentHeight()` | Nykyinen silmänkorkeus pelaajan jalkoihin nähden metreinä | kaikki | Muuttuu kyykistyessä, makuulle mentäessä ja avataria skaalattaessa |
| `Vector3 GetGravity()` | Pelaajaan kohdistuva painovoima | kaikki | Huomioi myös painovoima-alueet |
| `Avatar GetWornAvatar()` | Pelaajan avatar | kaikki | `null`, jos kyseisen pelaajan avatar ei ole ladattuna paikallisella peliasiakkaalla. Syynä voi olla kesken oleva lataus tai käsittely, avatarin käyttäjän odottaminen, sisältösuodattimen tai pelaajan omien moderointivalintojen aiheuttama esto tai korvaaminen Lookalikella, epäonnistunut lataus tai avatarin purkaminen muistista, kun se on ollut piilossa etäisyyden tai näytettävien avatarien enimmäismäärän vuoksi 60 sekuntia (oletus). Sillä välin näkyvissä on pelaajan Lookalike, varahahmo tai Generic-avatarin tapauksessa yleinen sijaismalli. Paikalliselle pelaajalle arvo on `null` avatarin latauksen aikana, epäonnistuneen latauksen tai eston jälkeen ja oman Lookaliken esikatselun aikana. Ennen versiota 2026.6.0 estetty tai latauksessa epäonnistunut avatar palautti pelin vara-avatarin |
| `Prop[] GetSpawnedProps()` | Paikallisen pelaajan maailmaan tuomat propit | kaikki | Palauttaa aina paikallisen pelaajan propit riippumatta siitä, mille pelaajalle metodia kutsutaan. Taulukon alkio on `null` propin latauksen aikana |
| `void SetOriginPosition(Vector3 targetPos)` | Ei palautusarvoa | maailma, prop | Toteutus puuttuu pelin nykyisestä buildista. Skripti saa kutsusta `WasmRemoteException`-poikkeuksen, jonka viesti on "The method or operation is not implemented." Käytä metodia `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Ei palautusarvoa | maailma, prop | Toteutus puuttuu pelin nykyisestä buildista. Skripti saa kutsusta `WasmRemoteException`-poikkeuksen, jonka viesti on "The method or operation is not implemented." Käytä metodia `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` noudattaa pelaajan nykyiselle maailmalle tekemää käyttöoikeusvalintaa myös propien skripteissä. Metodi palauttaa tyhjän käyttäjätunnisteen vielä `OnWorldPermissionsChanged`-tapahtuman aikana heti käyttöoikeuskyselyn hyväksymisen jälkeen, koska peli ottaa uuden valinnan käyttöön vasta skriptikutsujen jälkeen. Lue tunniste myöhemmin, esimerkiksi seuraavassa `Update`-kutsussa. Katso [Maailman käyttöoikeudet](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` on paikallista pelaajaa koskeva staattinen luokka. Liikkumista ja fysiikkaa käsittelevästä luokasta `LocalPlayer.CharacterController` kerrotaan omalla sivullaan [LocalPlayer.CharacterController](character-controller.md).

| Jäsen | Palautusarvo tai toiminta | Toimii | Huomautukset |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Paikallinen pelaaja `Player`-objektina | kaikki | Tunnista paikallinen pelaaja tapahtumissa ja luetteloissa `==`-vertailulla |
| `static float GetPlaySpaceScale()` | Paikallisen avatarin pituus jaettuna pelaajan todellisella pituudella VR:ssä tai 1,6 metrillä työpöytätilassa | kaikki | |
| `static Vector3 GetPlaySpaceOffset()` | VR:ssä VR-lasien siirtymä pelialueen keskipisteestä lattian tasossa | kaikki | `Vector3.zero` työpöytätilassa |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Piilottaa paikallisen avatarin pään kameran `camera` renderöimästä kuvasta | maailma, prop | Kameran on kuuluttava skriptin omaan sisältöön. Palauta pää näkyviin antamalla arvo `false` |
| `static void Respawn()` | Palauttaa paikallisen pelaajan johonkin maailman aloituspisteistä | maailma, prop | Noudattaa maailman aloituspisteen valintasääntöä ja aloitussädettä, nostaa pelaajan seisomaan istuimelta, jättää avoimet valikot auki ja laukaisee tapahtuman `OnPlayerRespawned` |

`Respawn()` ja kaikki luokan `CharacterController` kirjoitusmetodit vaikuttavat koodirivin suorittavaan pelaajaan. Propissa tämä tarkoittaa jokaista pelaajaa, jonka peliasiakas suorittaa propin skriptiä (oletuksena propin maailmaan tuonut pelaaja ja hänen ystävänsä). Jos prop kutsuu metodia `LocalPlayer.Respawn()` metodissa `Start`, kaikki nämä pelaajat palaavat aloituspisteeseen. Jos vanha skripti kutsuu metodeja `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` tai `IgnoreCollision`, vaihda ne luokan `LocalPlayer.CharacterController` vastineisiin.

## Avatar [#avatar]

`CVR.Avatar` on instanssiin ladattu avatar. Unityssa on myös luokka `Avatar`. Kun skripti sisältää sekä direktiivin `using CVR;` että direktiivin `using UnityEngine;`, käytä nimeä `CVR.Avatar`, muuten koonti epäonnistuu virheeseen CS0104.

| Jäsen | Palautusarvo tai toiminta | Toimii | Huomautukset |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Kaikki ladatut avatarit, myös paikallinen avatar | kaikki | |
| `static Avatar GetCurrentAvatar()` | Avatarin skriptissä se avatar, jossa skripti toimii | kaikki | `null` maailman ja propin skripteissä |
| `Player GetWearer()` | Avataria käyttävä pelaaja | kaikki | `null`, jos kukaan ei käytä avataria |
| `string GetName()` | Avatarin julkaistu nimi | kaikki | |
| `string GetContentId()` | Avatarin sisältötunniste | kaikki | |
| `GameObject GetRootObject()` | Avatarin juuriobjekti | kaikki | Vain luettavissa |
| `Transform GetRootTransform()` | Avatarin juuriobjektin Transform | kaikki | Vain luettavissa |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Asettaa avatarin kaikki törmäyttimet ohittamaan kyseiset tasot | maailma, prop | Mikä tahansa avatar, vain paikallisella peliasiakkaalla. Korvaa kunkin törmäyttimen poissuljettujen tasojen asetukset, myös passiivisissa törmäyttimissä |
| `LayerMask GetCollisionExcludeLayers()` | Viimeksi tämän rajapinnan kautta asetettu tasomaski | kaikki | `0`, kunnes maski asetetaan. Metodi ei lue törmäyttimien asetuksia |
| `void ResetCollisionExcludeLayers()` | Tyhjentää kaikkien avatarin törmäyttimien poissuljetut tasot | maailma, prop | Tyhjentää asetukset kokonaan palauttamatta avatarin julkaisuhetken asetuksia |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` on pelaajan avatarissa seurattava piste. Sen saa metodilla `Player.GetViewPoint()` tai `Player.GetVoicePoint()`. Yksikään jäsenistä ei tee käyttöoikeustarkistusta, joten kaikki toimivat maailman, propin ja avatarin skripteissä.

| Jäsen | Palautusarvo |
| --- | --- |
| `Transform GetPointTransform()` | Avatarissa olevan pisteen Transform tai `null`, kun avataria ei ole ladattu (katso alta) |
| `Vector3 GetPointPosition()` | Sijainti maailmakoordinaatistossa |
| `Vector3 GetLocalPointPosition()` | Sijainti suhteessa objektiin, johon piste on kiinnitetty (katselupisteellä pääluu, äänipisteellä äänipisteen emoluu, muulla kuin humanoidiavatarilla avatarin juuriobjekti) |
| `Vector3 GetRelativePointPosition()` | Pisteen sijainti maailmakoordinaatistossa vähennettynä avatarin juuriobjektin sijainnilla (pelaajaobjektin sijainnilla, kun avataria ei ole ladattu), ilman kierron huomioimista |
| `Quaternion GetPointRotation()` | Kierto maailmakoordinaatistossa |
| `Quaternion GetLocalPointRotation()` | Kierto suhteessa objektiin, johon piste on kiinnitetty |
| `Quaternion GetRelativePointRotation()` | Kierto suhteessa avatarin juuriobjektin kiertoon (pelaajaobjektin kiertoon, kun avataria ei ole ladattu) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Pisteen akselit maailmakoordinaatistossa |

Kun avatar latautuu, peli asettaa katselupisteen avatarin pääluuhun avatarin määritettyyn katselusijaintiin ja suuntaa sen avatarin lepoasennon etusuuntaan. Äänipiste sijaitsee avatarin äänipisteen emoluuksi määritetyssä luussa, määritetyssä äänisijainnissa. Molemmat pisteet liikkuvat oman luunsa mukana, joten katselupiste kallistuu ylös tai alas pääluun kallistuksen verran. Katselupisteen suunta eroaa kameran suunnasta. Käytä ominaisuutta `Camera.main`, kun tähtäyksen on vastattava työpöytätilan tähtäinristikkoa (katso [CVR:n kamerat](cvr-camera.md#the-players-view-cameramain)).

Muulla kuin humanoidiavatarilla ei ole pääluuta, joten peli kiinnittää molemmat pisteet avatarin juuriobjektiin katselu- ja äänipisteen määritettyihin sijainteihin. `GetPointTransform()` palauttaa edelleen Transformin, mutta piste kääntyy vain avatarin juuriobjektin mukana, joten sen etusuunta ei koskaan kallistu ylös tai alas.

Kun paikallinen peliasiakas näyttää toisen pelaajan [Lookaliken](/avatars/lookalikes) tai varahahmon (avatar latautuu, on piilossa etäisyyden vuoksi, estetty tai lataus on epäonnistunut), kaikki lukumetodit paitsi `GetPointTransform()` lukevat sijaismallin katselu- tai äänipistettä, joka seuraa mallin päätä. Paikalliset arvot ovat tällöin suhteessa sijaismallin päähän. `GetPointTransform()` palauttaa edelleen varsinaisen avatarin pisteen: piilotetun avatarin pisteen niin kauan kuin avatar pysyy ladattuna, ja arvon `null`, kun ladattua avataria ei enää ole.

Jos pelaajan avatarin tyyppi välitetään verkossa Generic-avatarina, muut pelaajat näkevät pelin yleisen sijaismallin humanoidimuotoisen Lookaliken tai varahahmon sijaan. Epäonnistuneen latauksen yhteydessä näkyy silti punainen varahahmo. Yleisellä sijaismallilla ei ole katselu- eikä äänipistettä, joten lukumetodit lukevat piilotetun avatarin pisteen niin kauan kuin avatar on ladattuna. Muulloin ne käyttävät pistettä 1,6 metriä pelaajaobjektin yläpuolella pelaajaobjektin kierrolla. Samaa 1,6 metrin pistettä käytetään toiselle pelaajalle, jolla ei ole ladattua avataria, Lookalikea eikä varahahmoa.

Paikallisen pelaajan varahahmo avatarin latauksen aikana, epäonnistuneen latauksen tai eston jälkeen sekä Lookalike esikatselun aikana on määritetty avatarin tavoin. Pisteet ja `GetPointTransform()` seuraavat siis niitä. Pisteiden Transformit ovat skriptin oman sisällön ulkopuolella, joten niitä voi lukea, mutta ei siirtää.

## Prop [#prop]

`CVR.Prop` on instanssiin tuotu prop.

| Jäsen | Palautusarvo tai toiminta | Toimii | Huomautukset |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Kaikki instanssin propit | kaikki | Taulukon alkio on `null`, kun propin objektia ei ole ladattu paikalliselle peliasiakkaalle, esimerkiksi latauksen aikana tai pelaajan piilotettua propin |
| `static Prop GetCurrentProp()` | Propin skriptissä se prop, jossa skripti toimii | kaikki | `null` maailman ja avatarin skripteissä |
| `Player GetSpawner()` | Propin maailmaan tuonut pelaaja | kaikki | `null`, kun pelaaja ei ole instanssissa |
| `string GetName()` | Propin julkaistu nimi | kaikki | |
| `string GetContentId()` | Propin sisältötunniste | kaikki | |
| `GameObject GetRootObject()` | Propin juuriobjekti | kaikki | Vain luettavissa, ellei prop kuulu skriptin omaan sisältöön |
| `Transform GetRootTransform()` | Propin juuriobjektin Transform | kaikki | Vain luettavissa, ellei prop kuulu skriptin omaan sisältöön |
| `void Destroy()` | Poistaa propin | maailma, prop | Propissa vain sen maailmaan tuoneen pelaajan skripti-instanssi voi kutsua metodia. Muissa kutsu aiheuttaa poikkeuksen. Katso alta |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Asettaa propin kaikki törmäyttimet ohittamaan kyseiset tasot | maailma, prop | Mikä tahansa prop, vain paikallisella peliasiakkaalla. Korvaa kunkin törmäyttimen omat poissuljetut tasot |
| `LayerMask GetCollisionExcludeLayers()` | Viimeksi tämän rajapinnan kautta asetettu tasomaski | kaikki | `0`, kunnes maski asetetaan |
| `void ResetCollisionExcludeLayers()` | Tyhjentää propin kaikkien törmäyttimien poissuljetut tasot | maailma, prop | Jättää tasomaskit tyhjiksi |

Metodin `Destroy()` toiminta riippuu siitä, kuka toi propin maailmaan. Jos paikallinen pelaaja toi sen, prop poistuu kaikilta. Muun pelaajan prop vain piilotetaan paikallisella peliasiakkaalla samaan tapaan kuin valitsemalla valikosta Hide. Maailmaan kuuluviin ja pelin itsensä tuomiin propeihin kutsu ei vaikuta. Maailmaskripti toimii kaikilla peliasiakkailla, joten kutsumalla `Destroy()`-metodia kaikkialla prop poistuu, sillä sen maailmaan tuoneen pelaajan peliasiakas poistaa sen kaikilta.

Tämä propin skripti poistaa oman propinsa minuutin kuluttua. Vain sen maailmaan tuoneen pelaajan skripti-instanssi toimii, koska vain se saa kutsua metodia `Destroy()`.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

`CVR.Portal` on instanssissa oleva portaali. Skripti saa portaalit tapahtumissa `OnPortalCreated(Portal portal)` ja `OnPortalDestroyed(Portal portal)`, katso [Tapahtumat](../events.md).

| Jäsen | Palautusarvo tai toiminta | Toimii | Huomautukset |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Portaalin asettanut pelaaja | kaikki | `null`, kun portaali on poistunut tai pelaaja ei ole instanssissa |
| `GameObject RootObject { get; }` | Portaalin juuriobjekti | kaikki | `null`, kun portaali on poistunut |
| `Transform RootTransform { get; }` | Portaalin juuriobjektin Transform | kaikki | `null`, kun portaali on poistunut |
| `Vector3 GetPosition()` | Portaalin sijainti | kaikki | `Vector3.zero`, kun portaali on poistunut |
| `Quaternion GetRotation()` | Portaalin kierto | kaikki | `Quaternion.identity`, kun portaali on poistunut |
| `void SetPosition(Vector3 position)` | Siirtää portaalia | maailma, prop | Mikä tahansa portaali, vain paikallisella peliasiakkaalla. Ei vaikutusta portaalin poistuttua |
| `void SetRotation(Quaternion rotation)` | Kääntää portaalia | maailma, prop | Samat ehdot kuin metodilla `SetPosition` |
| `bool IsAnchored()` | Onko portaali kiinnitetty emo-objektiin | kaikki | Tavallisesti tosi vain CCK:lla maailmaan sijoitetuille portaaleille |

Muista tyypeistä poiketen `Portal` ei portaalin sulkeuduttua koskaan ole vertailussa yhtä suuri kuin `null`. Tarkista sen sijaan `portal.RootObject == null`.

## Networking [#networking]

`Networking` lähettää tavuja skriptin eri peliasiakkailla toimivien kopioiden välillä. Viestien toimituksesta, budjeteista ja ohjausvastuun jakamisesta kerrotaan sivulla [Verkkoliikenne](../networking.md).

| Jäsen | Palautusarvo tai toiminta | Toimii | Huomautukset |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Lisää muilla peliasiakkailla samaan sisältöön toimitettavan viestin lähetysjonoon | kaikki | Jos `playerIds` on `null` tai tyhjä taulukko, viesti lähetetään kaikille muille. Luettelosta ohitetaan paikallisen pelaajan ja instanssissa olemattomien pelaajien tunnisteet. Jos jäljelle ei jää yhtään tunnistetta, viestiä ei lähetetä |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Sama toiminta, lähettää näkymän `writer.Span` | kaikki | Katso [BufferReader ja BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Tapahtumankäsittelijä `void (Player sender, Span<byte> message)` | kaikki | Tavallinen delegaattikenttä. Lisää tapahtumankäsittelijä operaattorilla `+=`, koska `=` korvaa muiden käyttäytymiskomponenttien lisäämät käsittelijät. Span-näkymä on voimassa vain kutsun ajan, joten kopioi säilytettävät tiedot |
| `static bool WillMessageBeDropped(int messageSize)` | Hylättäisiinkö tämän kokoinen viesti tällä hetkellä | kaikki | |
| `static float NetworkCloggedPercentage()` | Lähetyspiikin sallitusta tavumäärästä käytössä oleva osuus | kaikki | Osuus väliltä 0 ja 1, ei prosenttiluku |
| `static int Ping { get; }` | Edestakainen viive pelipalvelimelle millisekunteina | kaikki | |
| `static Player GetInstanceOwner()` | Objekti, joka ei vastaa todellista pelaajaa | kaikki | Nykyisessä buildissa paikkamerkki, joka ei koskaan ole yhtä suuri kuin mikään pelaaja. Käytä sivulla [Verkkoliikenne](../networking.md) kuvattua pienimmän verkkotunnisteen menetelmää |
| `static long GetServerStartTime()` | `0` | kaikki | Paikkamerkki nykyisessä buildissa |
| `static long GetServerUptime()` | Nykyinen Unix-aika millisekunteina | kaikki | Koska käynnistysaika on `0` |

Yli 8113 tavun viesti tai viesti, joka kasvattaisi lähetysjonon yli 262144 tavuun, hylätään ilman virheilmoitusta. Myös kaikki peliasiakkaan ollessa ilman verkkoyhteyttä lähetetyt viestit hylätään. `SendType` sisältää arvot `Unreliable`, `UnreliableSequenced` ja `Reliable`. Pelin nykyinen build lähettää arvolla `UnreliableSequenced` samoin kuin arvolla `Unreliable`. Kun käytetään argumenttia `loopback: true`, myös paikallinen `OnReceiveMessage` suoritetaan heti, lähettäjänä paikallinen pelaaja, ilman verkkoliikennettä.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` kertoo skriptistä itsestään sekä objekteista. Yksikään sen jäsenistä ei tee käyttöoikeustarkistusta.

| Jäsen | Palautusarvo | Huomautukset |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` tai `Avatar`: sisältötyyppi, jota varten skripti on koottu | Määräytyy koonnin yhteydessä, joten ei aiheuta ajonaikaista kustannusta |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` omalle sisällölle, `ExternalContent` muulle sisällölle, `None` prefab-resurssille | Tarkista käyttöalue ennen sellaisen objektin muuttamista, jota skripti ei luonut. Poistettu objekti säilyttää aiemman arvonsa, joten tarkista ensin `== null` |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` sen maailmaan tuoneen pelaajan peliasiakkaalla, `Other` muiden peliasiakkailla. Maailma: `Any`. Avatar: `None` nykyisessä buildissa | Maailma saa arvon `Any` CCK:n kommentissa mainitun arvon `Self` sijaan. Käytä maailman ja propin yhteisessä koodissa vertailua `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` |

Arvot ovat `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4, `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3 ja `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` lisää metodin `bool IsDestroyed(this object obj)`, joka palauttaa toden, kun objektia ei enää ole. Tarkistus vastaa vertailua `obj == null`. Oman `WasmBehaviour`-luokan lisääminen metodilla `GameObject.AddComponent<T>()` näyttää mahdolliselta, mutta aiheuttaa poikkeuksen pelin nykyisessä buildissa (katso [Puuttuvat rajapinnat](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` toimii pelissä ja pysäyttää maailman tai kyseisen propin tai avatarin kopion kaikki skriptit paikallisella peliasiakkaalla, kunnes sisältö ladataan uudelleen. Metodi on käytettävissä vain koonnissa käytettävässä rajapinnassa, joten rajaa kutsu ehdon `#if CVR_SCRIPTING_ENVIRONMENT` sisälle, muuten käännös epäonnistuu Unityssa (katso [Rajoitukset](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` on tarkoitettu nykyisen maailman tietojen hakemiseen. Kaikki kolme jäsentä ovat käytettävissä vain maailmaskripteissä, eikä yhtäkään ole toteutettu pelin nykyisessä buildissa. Skripti saa kutsusta `WasmRemoteException`-poikkeuksen, jonka viesti on "The method or operation is not implemented." `catch (NotImplementedException)` ei koskaan sieppaa tätä poikkeusta. Sieppaa `Exception`.

| Jäsen | Tarkoitettu palautusarvo |
| --- | --- |
| `static World GetCurrentWorld()` | Nykyinen maailma |
| `string Name { get; }` | Maailman nimi |
| `string ContentId { get; }` | Maailman sisältötunniste |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` piilottaa propit tai muut pelaajat paikalliselta pelaajalta. Molemmat jäsenet toimivat vain maailmaskripteissä, ja propeissa ja avatareissa niillä ei ole vaikutusta. Sivulla [Maailman asetukset](world-settings.md) kerrotaan, mitä pelaaja näkee.

| Jäsen | Toiminta |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` poistaa paikallisen pelaajan omat propit, piilottaa muiden propit ja estää propien tuomisen maailmaan paikallisella peliasiakkaalla |
| `static void SetPlayerVisibility(bool visibility)` | `false` piilottaa kaikki muut pelaajat paikallisella peliasiakkaalla |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` pyytää pelaajalta käyttöoikeutta käyttäjätunnisteisiin ja tiedostotallennukseen. Käyttöoikeuksien pyytäminen toimii vain maailmaskripteissä. Sivulla [Maailman käyttöoikeudet](../world-permissions.md) esitellään käyttöoikeuskysely ja valintojen tallennuspaikka.

| Jäsen | Tyyppi ja oletusarvo | Merkitys |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` palauttaa todelliset käyttäjätunnisteet |
| `FileStorageApiAllowed` | `bool`, `false` | `FileStorage`-kutsut toimivat |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` voi lukea pelaajan maailman tallennuskansioon sijoittamia tiedostoja. Pelin nykyisessä buildissa oikeus tarvitaan myös uusien tiedostojen luomiseen, katso [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Tallennuskiintiö tavuina (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Varattu tulevaa käyttöä varten. Pelin nykyisessä buildissa ei ole HTTP-rajapintaa |
| `HttpAllowedDomains` | `string[]`, `null` | Varattu tulevaa käyttöä varten. Jokaisen alkion on alettava merkkijonolla `https://`, muuten `Request` aiheuttaa poikkeuksen |
| `static WorldPermissions CurrentPermissions { get; }` | | Pelaajan myöntämät käyttöoikeudet, jotka päivitetään ennen `OnWorldPermissionsChanged`-kutsua |
| `static void Request(WorldPermissions permissions)` | | Näyttää käyttöoikeuskyselyn enintään kerran maailman latausta kohden ja vain, jos pyyntö poikkeaa pelaajan aiemmasta valinnasta |

Pelaajan vastaus saapuu tapahtumaan `void OnWorldPermissionsChanged(WorldPermissions permissions)`, joka suoritetaan maailman jokaisessa käyttäytymiskomponentissa riippumatta siitä, onko komponentti käytössä. Jos argumenttia ei tarvita, myös `void OnWorldPermissionsChanged()` toimii.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` lukee ja kirjoittaa maailmalle kuuluvia tiedostoja pelaajan tietokoneella. Rajapinta toimii vain maailmaskripteissä. Kaikki kutsut paitsi `GetTotalCapacity()` aiheuttavat poikkeuksen viestillä `File Storage API is currently not permitted.`, kunnes pelaaja on myöntänyt käyttöoikeuden tiedostotallennukseen. Tiedostonimet, tallennuskiintiöt ja virheet on kuvattu sivulla [Tiedostotallennus](../file-storage.md).

| Jäsen | Palautusarvo tai toiminta |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Koko tiedosto. Aiheuttaa poikkeuksen, jos tiedostoa ei ole, joten tarkista ensin `FileExists` |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` tavua kohdasta `offset` alkaen tai tyhjä tiedosto, jos alue ulottuu tiedoston lopun yli |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Korvaa tiedoston sisällön tavuilla `bytes` tai luo tiedoston (katso alta) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Tarkoitettu kirjoittamaan `bytes` olemassa olevan tiedoston kohtaan `offset`. Pelin nykyisessä buildissa parametrin `offset` arvo 0 korvaa tiedoston alun ja säilyttää loput, ja mikä tahansa nollaa suurempi `offset` lisää tavut `bytes` koko tiedoston loppuun. Aiheuttaa poikkeuksen, jos sen nimistä tiedostoa ei vielä ole. Muuta tiedoston keskellä olevia tavuja lukemalla koko tiedosto, muokkaamalla tavuja ja kirjoittamalla tiedosto takaisin metodilla `WriteFile(string, Span<byte>)` (katso [Tiedostotallennus](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Poistaa tiedoston |
| `static void RenameFile(string oldFileName, string newFileName)` | Nimeää tiedoston uudelleen. Ei tee mitään, jos vanhaa tiedostoa ei ole, ja aiheuttaa poikkeuksen, jos uusi nimi on jo käytössä |
| `static bool FileExists(string fileName)` | Onko tiedosto olemassa |
| `static string[] GetFiles()` | Maailman tiedostojen nimet |
| `static int GetFileSize(string fileName)` | Tiedoston koko levyllä. Maailman kirjoittamissa tiedostoissa kokoon sisältyy pieni otsake, joten se on suurempi kuin varsinaisten tietojen koko |
| `static long GetTotalSize()` | Maailman tiedostojen levyltä viemä tavumäärä |
| `static long GetTotalCapacity()` | Pelaajan myöntämä tallennuskiintiö tavuina |

Pelin nykyinen build löytää nimen, jolla ei vielä ole tiedostoa, vain, jos pelaaja on myöntänyt myös käyttöoikeuden `FileStorageReadRawFiles`. Ilman sitä uuden nimen käyttäminen kutsussa `WriteFile` tai `RenameFile` sekä puuttuvan tiedoston nimen käyttäminen kutsussa `ReadFile`, `GetFileSize` tai `DeleteFile` aiheuttaa poikkeuksen `ArgumentNullException`. Pyydä siis `FileStorageReadRawFiles` yhdessä käyttöoikeuden `FileStorageApiAllowed` kanssa ja tarkista `FileExists` ennen lukemista. Sivulla [Tiedostotallennus](../file-storage.md) on lueteltu kaikki poikkeamat.

`CVRFile` sisältää jäsenet `int Length` ja `Bytes`. `Bytes` on kootussa skriptissä `Span<byte>` ja Unityssa `byte[]`. Käytä sitä span-näkymänä (`new BufferReader(file.Bytes)`, `file.Bytes.Length`), jolloin skripti kääntyy molemmissa.

## CVRInput ja muut rajapinnat [#cvrinput-and-the-rest]

`CVR.CVRInput` lukee paikallisen pelaajan liikkumista, katselusuuntaa ja painikkeita koskevat syötteet ja sallii maailmaskriptin korvata ne. Rajapinnasta kerrotaan omalla sivullaan [CVR:n syötteet](cvr-input.md). `CVR.CVRClone` ja `CVR.CVRCamera` ovat mukana joissakin rajapinnan versioissa, mutta niitä ei voi käyttää tässä buildissa. Katso [Puuttuvat rajapinnat](not-exposed.md#in-the-module-but-not-callable) ja [CVR:n kamerat](cvr-camera.md).

## Aiheesta lisää [#related]

[Rajapintaviitteessä](index.md) kuvataan omaa sisältöä koskeva sääntö ja epäonnistuneiden kutsujen toiminta. [Tyyppiviitteessä](/wasm/api/types/) jokaisella tyypillä on oma sivunsa saatavuusmerkintöineen, ja sivulla [Käyttöoikeudet](../permissions.md) käsitellään käyttöoikeustarkistuksia tarkemmin.
