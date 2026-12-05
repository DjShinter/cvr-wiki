---
title: "Sådan sættes parametre"
description: "Hvad der kan skrive til en avatars Animator-parametre under kørsel (OSC, AAS-menuen, profiler, parameterstrømme, Animator-drivere, kontakter, sensorer, Lua og WASM), og hvilke ændringer der synkroniseres."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Du kan skrive til avatarens parametre på flere måder. Om en ændring synkroniseres, afhænger af, hvilken metode du bruger. De fleste kald ender i `AvatarAnimatorManager.SetParameter`, som springer kerneparametre og parametre styret af animationskurver over. På avatarbrugerens klient skriver metoden også til AAS-datapakken. For den lokale avatar går kaldet via `PlayerSetup.ChangeAnimatorParam`, som også opdaterer menuerne. Kontakter, sensorer og WASM kalder Unitys `Animator` direkte og ændrer kun den lokale Animator.

## Hvad kan skrive til parametrene?

| Mekanisme | Spilkode | Sådan skrives værdien | Synkroniseres? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Tager int-, float- og bool-værdier. En besked uden argument skriver `1.0`. Float-værdier går også til ansigtssporingen. Se [Ansigtssporing via OSC](/avatars/osc-face-tracking/). | ja |
| AAS-menu | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` eller `ChangeAnimatorParam(..., MainMenu)`. | ja |
| Profiler | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` kalder `SetParameter` for hver gemt værdi. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Målet `AvatarAnimator` kalder `ChangeAnimatorParam`, men kun på den lokale spillers egen avatar. Andre mål skriver til en Unity-`Animator`, en `CVRVariableBuffer` eller en værdi på en spawnable. Se [Parameterstrømme](/avatars/parameter-streams/). | kun for målet `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | På den lokale avatars Animator kalder driveren `AvatarAnimatorManager.SetParameter`. På alle andre kalder den `Animator.SetFloat`/`SetInteger`/`SetBool` direkte. | på den lokale avatar |
| Kontakter (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Skriver kontaktværdien med `Animator.SetFloat`, `SetInteger` eller `SetBool`. | nej |
| Sensorer (`Sensor`) | `Koneko.Sensors.Sensor` | Skriver `Distance`, `BoxDistance`, afstands- og rotationskomponenter med fortegn og værdier for hvert mål med `Animator.Set*`. | nej |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` bruger `ChangeAnimatorParam` på den lokale avatar og `AvatarAnimatorManager.SetParameter` på andre spilleres avatarer (ændringen forbliver lokal). Se [AvatarAPI](/lua/api/avatar-api#animator-parameters). | på den lokale avatar |
| WASM | navnerummet `WasmScripting.Bindings.UnityEngine` | Scripts kalder Unitys `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` på de Animator-komponenter, de har adgang til. | nej |

Et "nej" betyder, at ændringen ikke sendes med AAS-datapakken. Kontakter og sensorer kører normalt på hver klient, hvor værdien beregnes lokalt. Derfor behøver de som regel ingen synkronisering.

## Den fælles metode til ændringer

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

`ParameterChangeSource` er `Default`, `QuickMenu`, `MainMenu` eller `OSC`. Værdien afgør kun, hvilke menuer der får besked om ændringen, så en menu ikke modtager sin egen ændring retur. Selve skrivningen går altid via `AvatarAnimatorManager.SetParameter`.

## Skrivebeskyttelse

I Animator-manageren skriver `SetParameter(name, value)` kun til parametre, der findes, er gyldige og kan skrives til:

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

En parameter er skrivebeskyttet, hvis den styres af en animationskurve eller er en af de 25 [kerneparametre](/avatars/animator-parameters/). Det gælder nu også `Swimming`, `AFK` og `IsAnimatorEnabled` (i tidligere builds var de ikke skrivebeskyttede). Spillet skriver til kerneparametrene via egenskaber med en fast type på `AvatarAnimatorManager`, f.eks. `MovementX = 1f`. De egenskaber springer tjekket over.

## Hvad sker der med synkroniseringen?

`AvatarAnimatorManager` har sine egne implementeringer af metoderne til at skrive float-, int- og bool-værdier. Efter at have skrevet til Animator udløser den hændelserne `OnParameterChangedFloat`/`Int`/`Bool`, som OSC bruger til at sende værdier ud. På avatarbrugerens klient opdaterer spillet også parameterens plads i AAS-datapakken og markerer posten som ændret. Spillet springer datapakken over for parametre uden en plads i synkroniseringslayoutet. Det gælder lokale navne med `#`, triggere, parametre, der ikke passer ind i budgettet, og alle parametre på avatarer uden Advanced Avatar Settings. Triggere skrives aldrig til datapakken. Læs mere om layoutet under [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/).

:::note[Coming in public-nightly]
Fra build 27075534 (2026-12-02) husker spillet den seneste float-, int- eller bool-værdi, det skrev til hver parameter. Det undlader at skrive samme værdi igen og tjekker ikke, hvad Animator indeholder lige nu. Det gælder, indtil spillet selv nulstiller Animator, f.eks. efter at have udskiftet et klip. Hvis en kontakt, en sensor eller et Lua-kald til `Animator` ændrer værdien i mellemtiden, sker der derfor ingenting, hvis du prøver at skrive den tidligere værdi igen via `SetParameter`, `ChangeAnimatorParam` eller en Animator-driver. Triggere udløses ved hver skrivning.
:::

## Sådan behandles OSC-beskeder

`OSCAvatarModule` registrerer én kø pr. værditype. Hver kø slår parameteren op via hashværdien af dens navn og kalder `ChangeAnimatorParam` med `ParameterChangeSource.OSC`:

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Bool-værdier sendes som `1` eller `0`. Hvis du vil følge indgående OSC-ændringer fra et mod, kan du bruge de statiske callbacks `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` og `OnIncomingAvatarNullOSCParameter`.
