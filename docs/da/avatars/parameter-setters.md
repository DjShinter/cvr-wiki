---
title: "Ændring af avatarparametre"
description: "Metoder til at ændre avatarens Animator-parametre under kørsel via OSC, AAS-menuen, profiler, parameterstrømme, Animator-drivere, kontakter, sensorer, Lua og WASM, samt reglerne for synkronisering af ændringerne."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

Det afhænger af metoden, om en ændring af en avatarparameter synkroniseres. De fleste metoder ender i `AvatarAnimatorManager.SetParameter`, som springer kerneparametre og parametre styret af animationskurver over. Kører metoden på klienten hos den spiller, der bruger avataren, opdaterer den også nyttedataene til AAS-synkronisering. For den lokale avatar går kaldet via `PlayerSetup.ChangeAnimatorParam`, som også opdaterer menuerne. Når kontakter, sensorer og WASM kalder Unitys `Animator` direkte, gælder ændringen kun på den klient, der foretager kaldet.

## Metoder til ændring af parametre [#mechanisms]

| Metode | Spilkode | Skrivning af værdien | Synkronisering |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)` modtager int-, float- og bool-værdier og skriver `1.0`, hvis beskeden ikke har et argument. Float-værdier bruges også til [ansigtssporing via OSC](/avatars/osc-face-tracking/). | ja |
| AAS-menu | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` eller `ChangeAnimatorParam(..., MainMenu)`. | ja |
| Profiler | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` anvender de gemte værdier ved at kalde `SetParameter` for hver af dem. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Med målet `AvatarAnimator` kalder parameterstrømmen `ChangeAnimatorParam`, og det sker kun på den lokale spillers egen avatar. Med andre mål skriver den til Unitys `Animator`, en `CVRVariableBuffer` eller en værdi på en prop. Se [Parameterstrømme](/avatars/parameter-streams/). | kun med målet `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Driveren kalder `AvatarAnimatorManager.SetParameter` på den lokale avatars Animator. På alle andre Animator-komponenter kalder driveren `Animator.SetFloat`, `SetInteger` eller `SetBool` direkte. | kun på den lokale avatar |
| [Animator Driver som tilstandsadfærd](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | På hoved-Animator på din egen avatar kalder opgaverne ved indgang og udgang `PlayerSetup.ChangeAnimatorParam`, ligesom menuen gør. For andre klienters kopier, props og Animator-komponenter i verdener skriver opgaverne direkte til Animator. | Ja for hoved-Animator på din egen avatar. Ellers gælder værdien lokalt på hver klient. |
| Kontakter (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Skriver værdien fra kontakten via `Animator.SetFloat`, `SetInteger` eller `SetBool`. | nej |
| Sensorer (`Sensor`) | `Koneko.Sensors.Sensor` | Skriver `Distance`, `BoxDistance`, afstands- og rotationskomponenter med fortegn samt værdier for de enkelte mål via `Animator.Set*`. | nej |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` bruger `ChangeAnimatorParam` på den lokale avatar. På kopier af andre spilleres avatarer bruger metoden `AvatarAnimatorManager.SetParameter`, så ændringen kun gælder på klienten, hvor scriptet kører. Se [AvatarAPI](/lua/api/avatar-api#animator-parameters). | kun på den lokale avatar |
| WASM | navnerummet `WasmScripting.Bindings.UnityEngine` | Scripts kan bruge Unitys `Animator.SetBool`, `SetFloat`, `SetInteger` og `SetTrigger` på de Animator-komponenter, de har adgang til. | nej |

Et »nej« i tabellen betyder, at ændringen ikke indgår i nyttedataene til AAS-synkronisering. For kontakter og sensorer er det som regel tilstrækkeligt, fordi de normalt kører på alle klienter, som hver især beregner deres egen værdi.

## Fælles metode til parameterændringer [#the-central-dispatcher]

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

`ParameterChangeSource` har værdien `Default`, `QuickMenu`, `MainMenu` eller `OSC` og bruges kun til at afgøre, hvilke menuer der skal have besked. På den måde modtager den menu, hvor ændringen blev foretaget, ikke sin egen ændring igen. Selve parameterværdien skrives altid via `AvatarAnimatorManager.SetParameter`.

## Skrivebeskyttelse [#read-only-protection]

Metoden `SetParameter(name, value)` skriver kun værdien, hvis parameteren findes, er gyldig og kan ændres.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Skrivebeskyttelsen gælder parametre, som styres af en animationskurve, og alle 25 [kerneparametre](/avatars/animator-parameters/). Det omfatter nu også `Swimming`, `AFK` og `IsAnimatorEnabled`, som eksterne metoder kunne skrive til i tidligere builds. Spillet skriver til kerneparametrene via egenskaber på `AvatarAnimatorManager` med den tilhørende datatype, f.eks. `MovementX = 1f`. Når spillet bruger de egenskaber, springer det kontrollen over.

## Opdatering af nyttedata til AAS-synkronisering [#sync-side-effects]

`AvatarAnimatorManager` har sine egne metoder til at skrive float-, int- og bool-værdier. Efter at have skrevet til Animator udløser metoden den relevante hændelse, `OnParameterChangedFloat`/`Int`/`Bool`, som OSC bruger til at sende værdien ud. På klienten hos den spiller, der bruger avataren, opdaterer metoden også parameterens post i nyttedataene til AAS-synkronisering og markerer den som ændret. Parametre uden en plads i synkroniseringslayoutet kommer ikke med. Det gælder lokale parametre med `#`, triggere, parametre, der ikke er plads til i budgettet, og alle parametre på avatarer, hvor Advanced Avatar Settings er slået fra. Triggere indgår aldrig i nyttedataene. Se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/) for en beskrivelse af layoutet.

## Gentagne parameterværdier [#repeated-values-are-skipped]

Spillet husker den seneste float-, int- eller bool-værdi, det skrev til hver parameter, og springer en gentagelse af værdien over uden at læse den aktuelle værdi fra Animator. Det gælder, indtil spillet selv nulstiller Animator, f.eks. efter udskiftning af et klip. Når spillet springer en skrivning over, udløser det ingen ændringshændelse og lader AAS-nyttedataene være uændrede. Hvis kontakter, sensorer eller en skrivemetode på `Animator` i Lua ændrer Animator i mellemtiden, har det ingen virkning at skrive den tidligere værdi igen via `SetParameter`, `ChangeAnimatorParam` eller en Animator-driver. Triggerparametre udløses ved hver skrivning. Før 2026.4.0 nåede alle skrivninger frem til Animator.

## Behandling af OSC-beskeder [#osc-dispatch]

`OSCAvatarModule` registrerer en særskilt kø for hver værditype. Når en kø behandler en besked, bruger den hashværdien for parameternavnet til at slå parameteren op og kalder derefter `ChangeAnimatorParam` med `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

OSC sender bool-værdier som `1` eller `0`. Et mod kan følge de indgående OSC-ændringer via de statiske callbacks `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` og `OnIncomingAvatarNullOSCParameter`.
