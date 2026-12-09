---
title: "Parametersettere"
description: "Skriving til avatarens Animator-parametere under kjøring via OSC, AAS-menyen, profiler, parameterstrømmer, Animator-drivere, kontakter, sensorer, Lua og WASM, med vilkår for synkronisering."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

Flere funksjoner kan endre avatarparametere, og måten de skriver verdien på, avgjør om endringen synkroniseres. De fleste bruker `AvatarAnimatorManager.SetParameter`, som hopper over kjerneparametere og parametere styrt av animasjonskurver. På klienten til spilleren som bruker avataren, oppdaterer metoden også AAS-pakken. For den lokale avataren går skrivingen via `PlayerSetup.ChangeAnimatorParam`, som kaller metoden og oppdaterer menyene. Kontakter, sensorer og WASM kaller Unitys `Animator` direkte og endrer dermed bare Animator-instansen på den aktuelle klienten.

## Mekanismer for skriving til Animator-parametere [#mechanisms]

| Mekanisme | Spillkode | Skriving av verdier | Synkronisering |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | OSC tar imot heltall, flyttall og boolske verdier og skriver dem via `ChangeAnimatorParam(..., OSC)`. Hvis meldingen mangler et argument, skriver spillet `1.0`. Flyttall går også til [OSC-ansiktssporing](/avatars/osc-face-tracking/). | ja |
| AAS-menyen | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` eller `ChangeAnimatorParam(..., MainMenu)`. | ja |
| Profiler | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | Når spillet tar i bruk en profil, kaller `ApplyAdvancedSettingsFileProfile` metoden `SetParameter` én gang for hver lagrede verdi. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Med `AvatarAnimator` som mål kaller komponenten `ChangeAnimatorParam` bare på den lokale spillerens avatar. De andre målene skriver til en `Animator` i Unity, til en `CVRVariableBuffer` eller til en verdi på en prop. Se [Parameterstrømmer](/avatars/parameter-streams/). | bare for målet `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Driveren bruker `AvatarAnimatorManager.SetParameter` for Animator på den lokale avataren. For alle andre Animator-instanser kaller den `Animator.SetFloat`, `SetInteger` eller `SetBool` direkte. | på den lokale avataren |
| [Animator Driver for Animator-tilstander](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | På hovedanimatoren til din egen avatar kaller oppgavene ved inngang og utgang `PlayerSetup.ChangeAnimatorParam`, samme metode som menyen bruker. På andre spilleres avatarkopier og på Animator-komponenter i propper og verdener skriver driveren direkte til Animator. | Ja, på hovedanimatoren til din egen avatar. Ellers lokalt på hver klient. |
| Kontakter (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Setter parameteren til kontaktverdien via `Animator.SetFloat`, `SetInteger` eller `SetBool`. | nei |
| Sensorer (`Sensor`) | `Koneko.Sensors.Sensor` | Skriver `Distance`, `BoxDistance`, avstand med fortegn, rotasjonskomponenter og verdier for hvert mål via `Animator.Set*`. | nei |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` kaller `ChangeAnimatorParam` for den lokale avataren og `AvatarAnimatorManager.SetParameter` for andre spilleres avatarkopier, der endringen bare gjelder på klienten der skriptet kjører. Se [AvatarAPI](/lua/api/avatar-api#animator-parameters). | på den lokale avataren |
| WASM | navnerommet `WasmScripting.Bindings.UnityEngine` | For Animator-instansene skriptet har tilgang til, kan det bruke Unity-metodene `Animator.SetBool`, `SetFloat`, `SetInteger` og `SetTrigger`. | nei |

«Nei» betyr at spillet ikke sender verdien i AAS-pakken. For kontakter og sensorer er det som regel tilstrekkelig at hver klient beregner sin egen verdi, siden disse komponentene vanligvis kjører på alle klientene.

## Felles metode for parameterendringer [#the-central-dispatcher]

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

Verdien av `ParameterChangeSource` (`Default`, `QuickMenu`, `MainMenu` eller `OSC`) avgjør bare hvilke menyer som varsles om endringen, slik at menyen som gjorde endringen, slipper å få den tilbake. Metoden bruker alltid `AvatarAnimatorManager.SetParameter` til å skrive verdien.

## Skrivebeskyttelse [#read-only-protection]

Animator-håndteringen bruker `SetParameter(name, value)` til å skrive verdien, men bare hvis parameteren finnes, er gyldig og ikke er skrivebeskyttet.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Skrivebeskyttelsen gjelder parametere som styres av en animasjonskurve, og alle de 25 [kjerneparameterne](/avatars/animator-parameters/), nå også `Swimming`, `AFK` og `IsAnimatorEnabled`, som kunne endres i tidligere spillbuilds. Når spillet selv skriver til kjerneparameterne, bruker det typede egenskaper på `AvatarAnimatorManager` (for eksempel `MovementX = 1f`), som skriver verdiene uten denne kontrollen.

## Varsling og AAS-synkronisering [#sync-side-effects]

`AvatarAnimatorManager` overstyrer skrivemetodene for flyttall, heltall og boolske verdier. Etter at klassen har skrevet verdien til Animator, utløser den `OnParameterChangedFloat`, `Int` eller `Bool`, slik at OSC kan sende verdien videre. På klienten til spilleren som bruker avataren, oppdaterer klassen også parameterens plass i AAS-pakken og markerer oppføringen som endret. Klassen hopper over dette trinnet for parametere uten plass i pakken, det vil si lokale parameternavn med `#`, triggere, parametere som faller utenfor bitbudsjettet, og alle parametere på avatarer uten Advanced Avatar Settings. Triggere påvirker aldri AAS-pakken. Se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/) for oppsettet av pakken.

## Gjentatte parameterverdier [#repeated-values-are-skipped]

Spillet husker den sist skrevne verdien for hver parameter av typen flyttall, heltall eller boolsk verdi. Frem til spillet selv nullstiller Animator, for eksempel etter en overstyring av et animasjonsklipp, hopper det over forsøk på å skrive samme verdi på nytt uten å sjekke hva som står i Animator. Da utløser spillet heller ingen endringshendelse og lar AAS-pakken stå urørt. Hvis en kontakt, en sensor eller en `Animator`-setter i Lua endrer verdien i mellomtiden, har det derfor ingen virkning å skrive den forrige verdien på nytt via `SetParameter`, `ChangeAnimatorParam` eller en Animator-driver. Spillet utløser derimot triggere ved hver skriving. Før 2026.4.0 nådde hver skriving fram til Animator.

## Behandling av OSC-meldinger [#osc-dispatch]

`OSCAvatarModule` registrerer én kø for hver verditype. Når en verdi behandles i køen, slår modulen opp parameteren ved hjelp av navnets hashverdi og kaller `ChangeAnimatorParam` med `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

OSC sender boolske verdier som `1` eller `0`. For å følge med på verdier som kommer inn via OSC, kan en mod bruke de statiske callbackene `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` og `OnIncomingAvatarNullOSCParameter`.
