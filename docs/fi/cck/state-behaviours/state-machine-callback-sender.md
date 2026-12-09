---
title: "StateMachineCallbackSender"
description: "Tilatoiminto, joka välittää Animatorin tilaan saapumisen ja siitä poistumisen CVR Interactable -komponentille tai Lua-skriptille Animatoriin suhteutetun polun perusteella."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender käynnistää Animatorin tilasta toimintoja Animatorin ulkopuolella. Tilaan siirryttäessä tai siitä poistuttaessa se kutsuu Animatorin alla olevan vastaanottajaobjektin metodia `OnStateMachineEnter` tai `OnStateMachineExit`. Käytä sitä CVR Interactable -toimintojen tai Lua-koodin suorittamiseen määrätyssä animaation kohdassa, esimerkiksi oven avauduttua kokonaan tai ajastintilan päättyessä.

## Kentät [#fields]

| Nimi | Tyyppi | Oletus | Kuvaus |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Ohittaa takaisinkutsun muiden pelaajien avatarien kopioissa ja propeissa, jotka joku muu toi maailmaan. Katso [Synkronointisäännöt](#sync-rules). |
| `receiverPath` | `string` | tyhjä | Polku Animatorin GameObjectista vastaanottajaan, joka haetaan metodilla `Transform.Find`. |

Inspectorissa polun vieressä on objektikenttä. Vedä vastaanottajaobjekti kenttään, jolloin CCK täyttää suhteellisen polun. Suhteellinen polku toimii myös silloin, kun samaa ohjainta käytetään eri objekteissa.

## Vastaanottajat [#receivers]

Vastaanottajaksi käy mikä tahansa komponentti, joka toteuttaa rajapinnan `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

Rajapinnan toteuttaa kaksi komponenttia.

| Vastaanottaja | Toiminta |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Suorittaa toiminnot, joilla on On State Machine Enter- tai On State Machine Exit -laukaisin. State Tag rajaa toiminnon tilan tunnisteen perusteella. Jätä kenttä tyhjäksi, jos toiminnon on reagoitava kaikkiin tiloihin. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Kutsuu skriptin tapahtumafunktiota `OnStateMachineEnter(animator, stateInfo, layerIndex)` tai `OnStateMachineExit(...)`. Katso [Lua-tapahtumat](/lua/api/events). |

Lähetin käyttää kohdeobjektista löytämäänsä ensimmäistä vastaanottajakomponenttia.

## Tilaan saapuminen ja siitä poistuminen [#enter-and-exit]

Lähetin hakee vastaanottajan vain kerran, kun tilaan saavutaan tai siitä poistutaan ensimmäisen kerran. Jos polussa `receiverPath` ei tällöin ole rajapinnan toteuttavaa komponenttia, lähetin ei enää hae vastaanottajaa kyseiselle Animatorille eikä välitä sen takaisinkutsuja. Varmista, että vastaanottaja on olemassa ennen tilan ensimmäistä suoritusta. Vastaanottaja voi olla passiivinen. Haun jälkeen jokainen saapuminen kutsuu saman vastaanottajan metodia `OnStateMachineEnter` ja jokainen poistuminen metodia `OnStateMachineExit`.

## Synkronointisäännöt [#sync-rules]

Lähetin välittää kutsut kullakin peliasiakkaalla erikseen eikä itse lähetä mitään verkon kautta. Välitys riippuu Animatorin luokasta (katso [Tilatoiminnot](/cck/state-behaviours/)) ja Local Only -asetuksesta.

| Animator | Local Only käytössä (oletus) | Local Only pois käytöstä |
| --- | --- | --- |
| Oman avatarin pääasiallinen Animator | välittää | välittää |
| Toisen pelaajan avatarin pääasiallinen Animator | ohittaa | välittää |
| Propin Animator propin maailmaan tuoneella pelaajalla | välittää | välittää |
| Propin Animator muilla pelaajilla | ohittaa | välittää |
| Maailman Animator-komponentit ja avatarien muut Animator-komponentit | välittää | välittää |

Vastaanottaja vastaa muille pelaajille tarkoitetun tiedon välittämisestä verkossa. Propin CVR Interactable -toiminnot suoritetaan aina paikallisesti. Jos tuloksen on näyttävä kaikille, muuta propin synkronointiarvoa. Maailman CVR Interactable -komponentit voivat käyttää komponentin sivulla lueteltuja verkon kautta välitettäviä suoritustapoja.

## Avatarit, propit ja maailmat [#avatars-props-and-worlds]

| Sisältö | Toimiiko |
| --- | --- |
| Avatarit | Kyllä, kun vastaanottaja on Lua-skripti. CVR Interactable ei ole sallittu avatareissa, joten peli poistaa sen. |
| Propit | Kyllä, kummallakin vastaanottajalla. CVR Interactable -toiminnot suoritetaan paikallisesti. |
| Maailmat | Kyllä, kummallakin vastaanottajalla. Local Only ei vaikuta maailman Animator-komponentteihin. |
