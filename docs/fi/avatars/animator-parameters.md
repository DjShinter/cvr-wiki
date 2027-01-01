---
title: "Animator-parametrit"
description: "ChilloutVR:n lukemat tai kirjoittamat avatarin Animator-parametrit: 25 ydinparametria, välitys muille pelaajille, paikallinen #-etuliite ja skriptaus."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

Peli ohjaa avatarin Animator-komponentissa 25 parametria. Määritä Animator-ohjaimeen oikeanniminen parametri, niin peli asettaa sen arvon automaattisesti. Skriptit, OSC ja Advanced Settings -valikko eivät voi kirjoittaa näihin parametreihin. Muut peliasiakkaat saavat arvot avatarin käyttäjän liiketiedoista tai laskevat ne itse. Muut parametrit synkronoituvat [Advanced Avatar Settingsin](/avatars/aas-bookkeeping/) kautta.

## Ydinparametrit [#core-parameters]

Kaikki 25 ydinparametria ovat muiden parametrien asetustapojen kautta vain luettavissa (katso [Parametrien asettaminen](/avatars/parameter-setters/)). Taulukon Tyyppi-sarake kertoo, minkä tyyppisen arvon peli kirjoittaa. Ydinparametrin voi määrittää myös toisella tyypillä, jolloin peli muuntaa arvon kuten muissakin kirjoituksissa. Int pyöristetään, Bool saa arvon `true` arvosta `0.5` alkaen ja Trigger laukeaa arvosta `0.5` alkaen ja nollataan sen alapuolella. CCK:n oletusohjaimessa `AvatarAnimator` parametrit `Emote` ja `Toggle` ovat tyyppiä Float ja `CancelEmote` tyyppiä Trigger.

| Nimi | Tyyppi | Arvon lähde muilla pelaajilla | Huomioita |
| --- | --- | --- | --- |
| `MovementX` | `float` | liiketiedot | Sivuttaisliikkeen syöte. Paikallisen pelaajan syöte kerrotaan juoksukertoimella ja jaetaan maailman juoksukertoimella, joten kävelyn arvo jää alle arvon `1.0` ja juoksun arvo saavuttaa arvon `1.0`. |
| `MovementY` | `float` | liiketiedot | Eteenpäin liikkumisen syöte, skaalataan samalla tavalla. |
| `Grounded` | `bool` | liikelippu | Tosi, kun pelaaja on maassa, ui tai istuu tai peli on tauolla. |
| `Crouching` | `bool` | liikelippu | Kyykistymisen tila. |
| `Prone` | `bool` | liikelippu | Makuuasennon tila. |
| `Flying` | `bool` | liikelippu | Tosi lennettäessä tai käytettäessä painottoman tilan ohjausta. |
| `Sitting` | `bool` | liikelippu | Tosi pelaajan ollessa istuimella. |
| `Swimming` | `bool` | liikelippu | Tosi, kun pelaajan liikeohjain käyttää uintianimaatiota. |
| `GestureLeft` | `float` | liiketiedot | Vasemman käden ele, katso [Käsieleet](/avatars/hand-gestures/). |
| `GestureRight` | `float` | liiketiedot | Oikean käden ele. |
| `GestureLeftIdx` | `int` | lasketaan paikallisesti | `GestureLeft` pyöristettynä lähimpään kokonaislukuun. Kirjoitetaan aina kirjoitettaessa parametria `GestureLeft`. |
| `GestureRightIdx` | `int` | lasketaan paikallisesti | Vastaava arvo oikealle kädelle. |
| `Toggle` | `int` | liiketiedot (tavu) | Valittu vaihtovalinnan tila, `0` ... `7`. |
| `Emote` | `int` | liiketiedot (tavu) | `0` tarkoittaa, ettei eleanimaatiota toisteta. Arvot `1` ... `8` toistavat animaatiot `Emote1` ... `Emote8`. Paikallisella pelaajalla arvo palaa arvoon `0` 0,1 sekunnin kuluttua. |
| `CancelEmote` | `bool` | lasketaan paikallisesti | Asetetaan, kun eleanimaatio pitää pysäyttää. Muiden pelaajien avatarien kopioille arvo lasketaan joka ruudulla jäljempänä kuvatulla tavalla. |
| `AFK` | `bool` | liikelippu | Tosi, kun VR:n AFK-tunnistus on käytössä ja VR-lasit on otettu pois päästä tai AFK-valinta on käytössä. |
| `IsLocal` | `bool` | lasketaan paikallisesti | `true` omalla avatarilla, `false` kaikilla muiden pelaajien kopioilla. |
| `IsFriend` | `bool` | lasketaan paikallisesti | Tieto siitä, onko katsoja avatarin käyttäjän kaveri. Omalla avatarilla aina `false`. |
| `DistanceTo` | `float` | lasketaan paikallisesti | Paikallisen pelaajan etäisyys avatarista metreinä. Omalla avatarilla `0`. |
| `VisemeIdx` | `int` | lasketaan paikallisesti | Vastaanottajan oman huulisynkronoinnin nykyinen viseemi, `0` ... `14`. |
| `VisemeLoudness` | `float` | lasketaan paikallisesti | Viseemin voimakkuus. Viseemipohjaisessa huulisynkronoinnissa arvo on `1 - peak`, kun viseemi on `0` (hiljaisuus). Käännä siis arvo, jos käyrän on tarkoitus kuvata puhetta. Yhden blendshapen ja leukaluun tiloissa painoarvo välittyy sellaisenaan. |
| `VelocityX` | `float` | lasketaan paikallisesti | X-akselin suuntainen nopeus maailmakoordinaatistossa. Omalla avatarilla käytetään liikeohjaimen nopeutta, muiden pelaajien avatareilla verkossa välitettyä juuren nopeutta. |
| `VelocityY` | `float` | lasketaan paikallisesti | Y-akselin suuntainen (pystysuuntainen) nopeus maailmakoordinaatistossa. |
| `VelocityZ` | `float` | lasketaan paikallisesti | Z-akselin suuntainen nopeus maailmakoordinaatistossa. |
| `IsAnimatorEnabled` | `bool` | lasketaan paikallisesti | `true` alustuksesta alkaen. Toisen pelaajan avatarilla arvo on `false`, kun peli rajaa avatarin pois näkymän, etäisyyden tai arvoluokan perusteella. |

Ohjaimen ydinparametreille määrittämiin oletusarvoihin ei kannata luottaa. Peli korvaa ne omilla arvoillaan avatarin alustuksen yhteydessä, kun istumis- tai kuolema-animaatio vaihdetaan [korvauspaikkaan](/avatars/override-slots-and-layers/), kun katsojan Dehumanize Remote Avatars -asetus poistaa avatarin humanoidirigin tai palauttaa sen ja kun piilotettu toisen pelaajan avatar tulee jälleen näkyviin. Alustuksessa `IsAnimatorEnabled` on `true` jokaisella avatarilla, myös omalla avatarilla, ja `DistanceTo` on `-1` ensimmäiseen päivitykseen asti. Luan `Player.Core` ilmoittaa arvot `GestureLeftIdx` ja `GestureRightIdx` silloinkin, kun ohjain ei määritä niitä.

### Ydinparametrien muutokset [#what-changed]

`Swimming`, `AFK` ja `IsAnimatorEnabled` ovat nykyään ydinparametreja. Aiemmissa pelin buildeissa `Swimming` ja `AFK` olivat paikallisia parametreja, joihin sai kirjoittaa. Nyt ne ovat vain luettavissa ja arvot välittyvät muille pelaajille liikelippuina. `IsAnimatorEnabled` on uusi parametri.

CCK 4.0.4 jättää parametrin `IsAnimatorEnabled` pois avatarin lisäasetusten synkronointibudjetista.

## Ydinparametrien arvojen välittyminen muille pelaajille [#how-core-values-reach-other-players]

Avatarin käyttäjän liiketiedot sisältävät parametrit `MovementX`, `MovementY`, `GestureLeft` ja `GestureRight` liukulukuina, parametrit `Emote` ja `Toggle` tavuina sekä parametrit `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` ja `AFK` lippubitteinä. Kukin vastaanottava peliasiakas kirjoittaa arvot avatarin omaan kopioonsa joka ruudulla. Ne laskevat parametrin `CancelEmote` arvon itse avatarin käyttäjän arvon käyttämisen sijaan, kuten jäljempänä kuvataan.

Taistelun kuolema-animaation aikana on yksi poikkeus. Muut peliasiakkaat eivät käytä liiketiedoista saatuja arvoja `Grounded` ja `Emote` ennen animaation päättymistä.

Vastaanottajat laskevat loput parametrit oman tilansa perusteella: `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` ja `IsAnimatorEnabled`.

Omalla avatarilla `CancelEmote` on `true`, kun eleanimaatio on käynnissä ja pelaajalta tulee liikesyötettä. Muiden pelaajien avatareilla ruutukohtainen päivitys asettaa parametrin `CancelEmote` arvoksi `true` vain eleanimaation ollessa käynnissä ja pelaajan antaessa liikesyötettä (paitsi taistelun kuolema-animaation aikana). Muulloin arvo on `false`. Peli pakottaa arvoksi `true` seuraavaan tavalliseen päivitykseen asti myös silloin, kun piilossa ollut toisen pelaajan avatar tulee jälleen näkyviin tai kuolema-animaatio alkaa tai päättyy. Ennen versiota 2026.4.0 vastaanottajat käyttivät avatarin käyttäjän liiketiedoissa välitettyä parametrin `CancelEmote` arvoa.

## Paikallisten parametrien etuliite `#` [#local-only--prefix]

Parametri on paikallinen, jos sen nimen alussa on `#`. Paikalliset parametrit ja `Trigger`-parametrit eivät koskaan synkronoidu eivätkä kuluta AAS:n bittibudjettia. Käytä etuliitettä `#` esimerkiksi valikon tilaa ja virheenkorjauksen vaihtovalintoja kuvaavissa parametreissa, joiden kuuluu jäädä paikallisiksi.

## Muiden parametrien AAS-synkronointi [#everything-else-aas-sync]

Parametri synkronoituu Advanced Avatar Settingsin kautta, jos se ei ole paikallinen, laukaisin tai ydinparametri eikä animaatiokäyrän ohjaama. Lisäksi [CVR Avatar](/cck/components/cvr-avatar) -komponentin Advanced Settings -valintaruudun on oltava valittuna ja parametrin on mahduttava 3 200 bitin budjettiin. Katso tarkemmat ehdot sivulta [AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping/).

## Käyttö skripteissä [#scripting-view]

Lua-skriptit voivat lukea osan parametreista rajapinnan `Player.Core` kautta (katso [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` ja `AFK`.

Parametrit `IsLocal`, `IsFriend`, `IsAnimatorEnabled` ja `VelocityX/Y/Z` puuttuvat rajapinnasta `Player.Core`. Jos avatarissa on määritetty nämä parametrit, lue ne avatarilta metodilla `Avatar.GetParameterAsBool` tai `GetParameterAsFloat`.

Maailmojen ja propien WASM-skriptit voivat lukea kenen tahansa pelaajan avatarin juuriobjektin `Animator`-komponentista ydinparametreja, mutta eivät muuttaa niitä. Hae avatar kutsumalla metodia `GetWornAvatar()` tyypin `CVR.Player` objektilta ja hae juuriobjekti metodilla `GetRootObject()`. Kutsu sitten metodia `GetComponent<Animator>()` ja lue arvot metodilla `GetFloat`, `GetBool` tai `GetInteger`. Tarkista joka vaiheessa, onko tulos `null`, sillä pelaajan avatar ei välttämättä ole ladattuna kyseisellä peliasiakkaalla. Se voi vielä latautua, olla estetty tai suodatettu, olla pakotettu Lookalikeen tai olla poistettu muistista jonkin aikaa piilossa oltuaan. Pelkän etäisyyden tai katsojan Max Shown Avatar Limit -asetuksen vuoksi piilotettu avatar näkyy [Lookalikenä](/avatars/lookalikes), mutta `GetWornAvatar()` palauttaa avatarin, kunnes peli poistaa sen muistista (Unload Hidden Avatars After, oletuksena 60 sekuntia). Cull Avatars by View -asetuksen vuoksi piilotettu avatar on edelleen saatavilla, koska näkymään perustuva rajaus ei koskaan poista avataria muistista. Kummassakin tapauksessa juuriobjekti on passiivinen ja ydinparametrien päivitykset keskeytyvät, kunnes avatar tulee taas näkyviin (katso [Skaalaus ja näkyvyysrajaus](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Hae Animator-komponentti joka kerta uudelleen, koska se vaihtuu pelaajan vaihtaessa avataria tai piilotetun avatarin latautuessa uudelleen. Jos ohjain ei määritä parametria, lukutulos on `0`. Kirjoitusmetodit aiheuttavat poikkeuksen, koska avatar ei kuulu skriptin omaan sisältöön (`... requires Self scope, the target object is ExternalContent.`). Avatarin skriptissä myös `GetComponent` ja lukumetodit aiheuttavat poikkeuksen kuten kaikki käyttöoikeustarkistuksen sisältävät kutsut (katso [Parametrien asettaminen](/avatars/parameter-setters/#wasm-scripts)).

Seuraava maailma- tai prop-skripti kirjoittaa lokirivin joka ruudulla, kun paikallinen pelaaja osoittaa vasemmalla kädellä ja `Grounded` on tosi.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

Seuraa arvoja testatessa OSC-monitorilla pelin lähetysportista. Peli ilmoittaa OSC:n kautta jokaisen määritetyn parametrin arvon sen muuttuessa, myös ydinparametrien arvot (katso [OSC](/avatars/osc/)).
