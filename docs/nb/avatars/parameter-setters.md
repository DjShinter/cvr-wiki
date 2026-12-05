---
title: "Parametersettere"
description: "Hvordan OSC, AAS-menyen, profiler, parameterstrømmer, Animator-drivere, kontakter, sensorer, Lua og WASM skriver til avatarens Animator-parametere i spillet, og hvilke endringer som synkroniseres."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Flere funksjoner kan skrive til avatarparametere. Om en endring synkroniseres, avhenger av hvordan verdien skrives. De fleste kall ender i `AvatarAnimatorManager.SetParameter`, som hopper over kjerneparametere og parametere styrt av animasjonskurver. På klienten til spilleren som bruker avataren, oppdaterer kallet også AAS-pakken. For den lokale avataren kaller `PlayerSetup.ChangeAnimatorParam` denne metoden og oppdaterer menyene. Kontakter, sensorer og WASM kaller Unitys `Animator` direkte og endrer bare den lokale Animator-instansen.

## Hvordan verdiene skrives

| Mekanisme | Spillkode | Skrivevei | Synkroniseres? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Tar heltall, flyttall og boolske verdier. En melding uten argument skriver `1.0`. Flyttall går også til ansiktssporingen. Se [OSC-ansiktssporing](/avatars/osc-face-tracking/). | ja |
| AAS-menyen | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` eller `ChangeAnimatorParam(..., MainMenu)`. | ja |
| Profiler | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` kaller `SetParameter` for hver lagrede verdi. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Målet `AvatarAnimator` kaller `ChangeAnimatorParam` bare på den lokale spillerens egen avatar. Andre mål skriver til en `Animator` i Unity, en `CVRVariableBuffer` eller en verdi på et objekt som kan settes ut. Se [Parameterstrømmer](/avatars/parameter-streams/). | bare for målet `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | På den lokale avatarens Animator kaller den `AvatarAnimatorManager.SetParameter`. På andre Animator-instanser kaller den `Animator.SetFloat`, `SetInteger` eller `SetBool` direkte. | på den lokale avataren |
| Kontakter (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Skriver kontaktverdien med `Animator.SetFloat`, `SetInteger` eller `SetBool`. | nei |
| Sensorer (`Sensor`) | `Koneko.Sensors.Sensor` | Skriver `Distance`, `BoxDistance`, avstand med fortegn, rotasjonskomponenter og verdier per mål med `Animator.Set*`. | nei |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` bruker `ChangeAnimatorParam` på den lokale avataren og `AvatarAnimatorManager.SetParameter` på kopier av andre spilleres avatarer (bare lokalt). Se [AvatarAPI](/lua/api/avatar-api#animator-parameters). | på den lokale avataren |
| WASM | navnerommet `WasmScripting.Bindings.UnityEngine` | Skript kaller Unitys `Animator.SetBool`, `SetFloat`, `SetInteger` eller `SetTrigger` på Animator-instanser de har tilgang til. | nei |

«Nei» betyr at verdien ikke går gjennom AAS-pakken. For kontakter og sensorer går det som regel fint, siden de vanligvis kjører på alle klientene og hver klient beregner sin egen verdi.

## Den felles metoden for parameterendringer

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

`ParameterChangeSource` har verdiene `Default`, `QuickMenu`, `MainMenu` og `OSC`. Verdien avgjør bare hvilke menyer som får beskjed om endringen, slik at en meny slipper å få sin egen endring tilbake. Selve verdien skrives alltid via `AvatarAnimatorManager.SetParameter`.

## Skrivebeskyttelse

`SetParameter(name, value)` skriver verdien bare hvis parameteren finnes, er gyldig og kan skrives til.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

En parameter er skrivebeskyttet hvis den styres av en animasjonskurve eller er en av de 25 [kjerneparameterne](/avatars/animator-parameters/). Dette omfatter nå `Swimming`, `AFK` og `IsAnimatorEnabled`, som du kunne skrive til i tidligere spillbygg. Spillet skriver til kjerneparametere via egenskaper med fast type på `AvatarAnimatorManager` (for eksempel `MovementX = 1f`). Disse egenskapene hopper over sjekken.

## Hva som skjer ved synkronisering

`AvatarAnimatorManager` overstyrer metodene for å skrive flyttall, heltall og boolske verdier. Etter å ha skrevet verdien til Animator utløser den `OnParameterChangedFloat`, `Int` eller `Bool`, som OSC bruker for å sende ut verdier. På klienten til spilleren som bruker avataren, oppdateres også parameterens plass i AAS-pakken, og oppføringen merkes som endret. Dette trinnet hoppes over for parametere som mangler en synkroniseringsplass. Det gjelder lokale navn med `#`, triggere, parametere som ikke får plass i bitbudsjettet, og alle parametere på en avatar uten Advanced Avatar Settings. Triggere endrer aldri AAS-pakken. Se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/) for selve oppsettet.

:::note[Coming in public-nightly]
Fra og med bygg 27075534 (2026-12-02) husker spillet den siste verdien det skrev til hver parameter av typen flyttall, heltall eller boolsk verdi. Det hopper over nye forsøk på å skrive samme verdi uten å sjekke hva Animator faktisk inneholder. Dette gjelder frem til spillet selv nullstiller Animator, for eksempel etter å ha overstyrt et klipp. Hvis en kontakt, en sensor eller en `Animator`-setter i Lua endrer verdien i mellomtiden, skjer det ingenting når du prøver å skrive den tidligere verdien via `SetParameter`, `ChangeAnimatorParam` eller en Animator-driver. Triggere er unntatt og utløses hver gang de skrives.
:::

## Behandling av OSC-meldinger

`OSCAvatarModule` registrerer én kø per verditype. Hver kø slår opp parameteren med hashen av navnet og kaller `ChangeAnimatorParam` med `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Boolske verdier sendes som `1` eller `0`. Hvis du lager en mod som skal følge med på innkommende verdier fra OSC, kan du bruke de statiske tilbakekallene `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` og `OnIncomingAvatarNullOSCParameter`.
