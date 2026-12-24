---
title: "Parametrien asettaminen"
description: "Avatarin Animator-parametrien ajonaikaiset kirjoitustavat (OSC, AAS-valikko, profiilit, parametrivirrat, parametriohjaimet, kontaktit, anturit, Lua ja WASM) ja niiden vaikutus synkronointiin."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

Kirjoitustapa ratkaisee, synkronoituuko avatarin Animator-parametrin uusi arvo. Useimmat kirjoitukset kulkevat metodin `AvatarAnimatorManager.SetParameter` kautta. Metodi ohittaa ydinparametrit ja animaatiokäyrien ohjaamat parametrit sekä päivittää AAS-synkronointidatan avatarin käyttäjän peliasiakkaassa. Paikallisella avatarilla `PlayerSetup.ChangeAnimatorParam` kutsuu tätä metodia ja päivittää myös valikot. Kontaktit, anturit ja WASM-skriptit asettavat arvot suoraan Unityn `Animator`-komponenttiin, jolloin muutos jää paikalliseksi.

## Kirjoitustavat [#mechanisms]

| Kirjoitustapa | Pelin koodi | Miten arvo kirjoitetaan | Synkronoituuko? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Tukee kokonaislukuja, liukulukuja ja totuusarvoja. Viesti ilman argumenttia kirjoittaa arvon `1.0`. Liukuluvut menevät myös kasvonseurantaan (katso [OSC-kasvonseuranta](/avatars/osc-face-tracking/)). | kyllä |
| AAS-valikko | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` tai `ChangeAnimatorParam(..., MainMenu)`. | kyllä |
| Profiilit | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` kutsuu metodia `SetParameter` jokaiselle tallennetulle arvolle. | kyllä |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | `AvatarAnimator`-kohde kutsuu metodia `ChangeAnimatorParam` vain paikallisen pelaajan omalla avatarilla. Muilla kohteilla arvo kirjoitetaan Unityn `Animator`-komponenttiin, `CVRVariableBuffer`-puskuriin tai maailmaan tuotavan esineen arvoksi. Katso [Parametrivirrat](/avatars/parameter-streams/). | vain kohteella `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Paikallisen avatarin Animatorilla kutsutaan metodia `AvatarAnimatorManager.SetParameter`. Muilla Animator-komponenteilla kutsutaan suoraan metodeja `Animator.SetFloat`/`SetInteger`/`SetBool`. | paikallisella avatarilla |
| [Animator Driver -tilatoiminto](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | Paikallisen avatarin pääasiallisessa Animator-komponentissa tilaan saapumisen ja tilasta poistumisen tehtävät käyttävät samaa metodia kuin valikko, `PlayerSetup.ChangeAnimatorParam`. Muiden pelaajien avatarien kopioissa sekä propien ja maailmojen Animator-komponenteissa tehtävät kirjoittavat arvon suoraan Animatoriin. | Paikallisen avatarin pääasiallisessa Animator-komponentissa kyllä, muulloin muutos jää kullekin peliasiakkaalle paikalliseksi. |
| Kontaktit (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Kirjoittaa kontaktin arvon metodilla `Animator.SetFloat`, `SetInteger` tai `SetBool`. | ei |
| Anturit (`Sensor`) | `Koneko.Sensors.Sensor` | Kirjoittaa parametrit `Distance` ja `BoxDistance`, etumerkillisen etäisyyden, kierron komponentit sekä kohdekohtaiset arvot metodilla `Animator.Set*`. | ei |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` kutsuu paikallisella avatarilla metodia `ChangeAnimatorParam` ja muiden pelaajien avatarien kopioilla metodia `AvatarAnimatorManager.SetParameter` (muutos jää paikalliseksi). Katso [AvatarAPI](/lua/api/avatar-api#animator-parameters). | paikallisella avatarilla |
| WASM | nimiavaruus `WasmScripting.Bindings.UnityEngine` | Skriptit kutsuvat Unityn metodeja `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` Animator-komponenteilla, joihin niillä on pääsy. | ei |

Taulukon vastaus ”ei” tarkoittaa, ettei arvoa viedä AAS-synkronointidataan. Kontakteille ja antureille tästä ei yleensä ole haittaa, sillä ne toimivat tavallisesti kaikilla peliasiakkailla, joista kukin laskee arvonsa itse.

## Parametrimuutosten välitys [#the-central-dispatcher]

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

`ParameterChangeSource` voi saada arvon `Default`, `QuickMenu`, `MainMenu` tai `OSC`. Arvo määrää vain sen, mille valikoille muutoksesta ilmoitetaan, jotta valikko ei saa ilmoitusta omasta muutoksestaan. Parametrin arvon kirjoittaa aina `AvatarAnimatorManager.SetParameter`.

## Vain luettavien parametrien suojaus [#read-only-protection]

Animator-parametreja käsittelevä `SetParameter(name, value)` kirjoittaa arvon vain olemassa olevaan, kelvolliseen ja kirjoitettavissa olevaan parametriin.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Parametri on vain luettavissa, jos sitä ohjaa animaatiokäyrä tai se on yksi 25 [ydinparametrista](/avatars/animator-parameters/). Niihin kuuluvat nykyään myös `Swimming`, `AFK` ja `IsAnimatorEnabled`, joiden arvoja pystyi aiemmissa buildeissa muuttamaan. Peli asettaa ydinparametrien arvot `AvatarAnimatorManager`-luokan tyypitettyjen ominaisuuksien kautta, esimerkiksi lauseella `MovementX = 1f`, jolloin tämä tarkistus ohitetaan.

## Kirjoituksen vaikutus synkronointiin [#sync-side-effects]

`AvatarAnimatorManager` määrittelee uudelleen liukulukujen, kokonaislukujen ja totuusarvojen kirjoitusmetodit. Kun arvo on kirjoitettu Animatoriin, luokka laukaisee arvon tyyppiä vastaavan tapahtuman `OnParameterChangedFloat`/`Int`/`Bool`, jonka perusteella OSC lähettää arvon eteenpäin. Avatarin käyttäjän peliasiakkaassa luokka kirjoittaa arvon myös parametrille varattuun kohtaan AAS-synkronointidatassa ja merkitsee parametrin muuttuneeksi.

Synkronointidataan kirjoitetaan parametriarvo vain, jos parametrille on varattu paikka. Paikkaa ei ole paikallisilla `#`-alkuisilla parametreilla, laukaisimilla eikä bittibudjetin ylittävillä parametreilla. Laukaisimet eivät siis koskaan muuta synkronointidataa, ja jos Advanced Avatar Settings ei ole käytössä, avatarin yhdelläkään parametrilla ei ole paikkaa synkronointidatassa. Synkronointirakenne kuvataan sivulla [AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping/).

## Toistuvien arvojen ohitus [#repeated-values-are-skipped]

Peli muistaa, minkä liukuluvun, kokonaisluvun tai totuusarvon se viimeksi kirjoitti kuhunkin parametriin. Peli ohittaa saman arvon toistuvat kirjoitukset tarkistamatta Animatorin nykyistä arvoa, kunnes se itse nollaa Animatorin esimerkiksi animaatioleikkeen korvaamisen jälkeen. Ohitettu kirjoitus ei laukaise muutostapahtumaa eikä muuta AAS-synkronointidataa.

Jos kontakti, anturi tai Luan `Animator`-kirjoitusmetodi muuttaa parametrin arvoa sillä välin, aiempi arvo ei palaudu, vaikka se kirjoitettaisiin uudelleen metodilla `SetParameter` tai `ChangeAnimatorParam` tai parametriohjaimen kautta. Laukaisin aktivoituu jokaisella siihen kohdistuvalla kirjoituksella. Ennen versiota 2026.4.0 jokainen kirjoitus välittyi Animatoriin.

## OSC-kirjoitusten käsittely [#osc-dispatch]

`OSCAvatarModule` rekisteröi jokaiselle arvotyypille oman jonon. Jonoa käsiteltäessä moduuli hakee parametrin nimen tiivisteen perusteella ja kutsuu metodia `ChangeAnimatorParam` niin, että muutoksen lähteenä on `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Totuusarvo välitetään lukuna `1` tai `0`. Modi voi seurata saapuvia OSC-kirjoituksia staattisilla takaisinkutsuilla `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` ja `OnIncomingAvatarNullOSCParameter`.
