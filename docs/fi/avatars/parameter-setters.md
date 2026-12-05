---
title: "Parametrien asettaminen"
description: "Kaikki tavat kirjoittaa avatarin Animator-parametreja pelin aikana (OSC, AAS-valikko, profiilit, parametrivirrat, parametriohjaimet, kontaktit, anturit, Lua ja WASM) sekä tieto siitä, mitkä kirjoitukset synkronoituvat."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Avatarin parametreja voi kirjoittaa monella tavalla, ja kirjoitustapa ratkaisee, synkronoituuko arvo. Useimmat kirjoitukset kulkevat metodin `AvatarAnimatorManager.SetParameter` kautta. Se ohittaa ydinparametrit ja animaatiokäyrien ohjaamat parametrit ja päivittää avatarin käyttäjän pelissä AAS-synkronointidatan. Paikallisella avatarilla `PlayerSetup.ChangeAnimatorParam` kutsuu tätä metodia ja päivittää myös valikot. Suoraan Unityn `Animator`-komponenttia käyttävät kirjoitukset (kontaktit, anturit ja WASM) muuttavat vain paikallista Animatoria.

## Kirjoitustavat

| Kirjoitustapa | Pelin koodi | Miten arvo kirjoitetaan | Synkronoituuko? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Tukee kokonaislukuja, liukulukuja ja totuusarvoja. Viesti ilman argumenttia kirjoittaa arvon `1.0`. Liukuluvut menevät myös kasvonseurantaan (katso [OSC-kasvonseuranta](/avatars/osc-face-tracking/)). | kyllä |
| AAS-valikko | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` tai `ChangeAnimatorParam(..., MainMenu)`. | kyllä |
| Profiilit | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` kutsuu metodia `SetParameter` jokaiselle tallennetulle arvolle. | kyllä |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | `AvatarAnimator`-kohde kutsuu metodia `ChangeAnimatorParam` vain paikallisen pelaajan omalla avatarilla. Muilla kohteilla arvo kirjoitetaan Unityn `Animator`-komponenttiin, `CVRVariableBuffer`-puskuriin tai maailmaan tuotavan esineen arvoksi. Katso [Parametrivirrat](/avatars/parameter-streams/). | vain kohteella `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Paikallisen avatarin Animatorilla kutsutaan metodia `AvatarAnimatorManager.SetParameter`. Muilla Animator-komponenteilla kutsutaan suoraan metodeja `Animator.SetFloat`/`SetInteger`/`SetBool`. | paikallisella avatarilla |
| Kontaktit (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Kirjoittaa kontaktin arvon metodilla `Animator.SetFloat`, `SetInteger` tai `SetBool`. | ei |
| Anturit (`Sensor`) | `Koneko.Sensors.Sensor` | Kirjoittaa parametrit `Distance` ja `BoxDistance`, etumerkillisen etäisyyden, kierron komponentit sekä kohdekohtaiset arvot metodilla `Animator.Set*`. | ei |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` kutsuu paikallisella avatarilla metodia `ChangeAnimatorParam` ja muiden pelaajien avatarien kopioilla metodia `AvatarAnimatorManager.SetParameter` (muutos jää paikalliseksi). Katso [AvatarAPI](/lua/api/avatar-api#animator-parameters). | paikallisella avatarilla |
| WASM | nimiavaruus `WasmScripting.Bindings.UnityEngine` | Skriptit kutsuvat Unityn metodeja `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` Animator-komponenteilla, joihin niillä on pääsy. | ei |

Taulukossa ”ei” tarkoittaa, että kirjoitus ei kulje AAS-synkronointidatan kautta. Tämä sopii yleensä kontakteille ja antureille, koska ne toimivat tavallisesti jokaisen pelaajan pelissä ja kukin peliasiakas laskee oman arvonsa.

## Yhteinen kirjoitusmetodi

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

`ParameterChangeSource` on `Default`, `QuickMenu`, `MainMenu` tai `OSC`. Se määrää ainoastaan, mille valikoille muutoksesta ilmoitetaan. Näin valikko ei saa takaisin omaa muutostaan. Itse kirjoitus kulkee aina metodin `AvatarAnimatorManager.SetParameter` kautta.

## Vain luettavien parametrien suojaus

Animatorin hallinnassa `SetParameter(name, value)` kirjoittaa arvon vain, jos parametri on olemassa, kelvollinen ja kirjoitettavissa.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Parametri on vain luettavissa, jos animaatiokäyrä ohjaa sitä tai jos se kuuluu 25 [ydinparametrin](/avatars/animator-parameters/) joukkoon. Siihen kuuluvat nykyään myös `Swimming`, `AFK` ja `IsAnimatorEnabled` (aiemmissa koontiversioissa ne olivat kirjoitettavissa). Peli kirjoittaa ydinparametrit `AvatarAnimatorManager`-luokan tyypitettyjen ominaisuuksien kautta (esimerkiksi `MovementX = 1f`). Nämä kirjoitukset ohittavat tarkistuksen.

## Mitä synkronoinnissa tapahtuu

`AvatarAnimatorManager` määrittelee liuku- ja kokonaislukujen sekä totuusarvojen kirjoitusmetodit uudelleen. Kun se on kirjoittanut arvon Animatoriin, se laukaisee tapahtuman `OnParameterChangedFloat`/`Int`/`Bool`, jota OSC käyttää lähtevien arvojen lähettämiseen. Avatarin käyttäjän pelissä se myös päivittää parametrin paikan AAS-synkronointidatassa ja merkitsee parametrin muuttuneeksi. Synkronointidata päivittyy vain, jos parametrilla on siinä paikka. Paikka puuttuu paikallisilta `#`-alkuisilta parametreilta, laukaisimilta, budjettiin mahtumattomilta parametreilta ja kaikilta avatarin parametreilta, jos Advanced Avatar Settings ei ole käytössä. Laukaisimet eivät koskaan muuta synkronointidataa. Katso synkronointirakenteen kuvaus sivulta [AAS-synkronointi ja profiilit](/avatars/aas-bookkeeping/).

:::note[Coming in public-nightly]
Koontiversiosta 27075534 (2026-12-02) lähtien peli muistaa viimeisimmän kuhunkin parametriin kirjoittamansa liukuluvun, kokonaisluvun tai totuusarvon. Se ohittaa saman arvon uudet kirjoitukset tarkistamatta Animatorin nykyistä arvoa, kunnes peli itse nollaa Animatorin esimerkiksi animaatioleikkeen korvaamisen jälkeen. Jos kontakti, anturi tai Luan `Animator`-kirjoitusmetodi muuttaa arvon sillä välin, aiemman arvon kirjoittaminen uudelleen metodilla `SetParameter` tai `ChangeAnimatorParam` tai parametriohjaimella ei vaikuta. Laukaisimet ovat poikkeus ja laukeavat jokaisella kirjoituksella.
:::

## OSC-kirjoitusten käsittely

`OSCAvatarModule` rekisteröi kullekin arvotyypille oman jonon. Kukin jono hakee parametrin nimen tiivisteen perusteella ja kutsuu metodia `ChangeAnimatorParam` käyttäen lähteenä arvoa `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Totuusarvot lähetetään lukuina `1` ja `0`. Jos teet modia, joka seuraa saapuvia OSC-kirjoituksia, voit käyttää staattisia takaisinkutsuja `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` ja `OnIncomingAvatarNullOSCParameter`.
