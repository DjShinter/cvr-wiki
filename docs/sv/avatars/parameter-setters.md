---
title: "Skrivning till parametrar"
description: "Skrivning till avatarens Animator-parametrar vid körning via OSC, AAS-menyn, profiler, parameterströmmar, Animator-drivare, kontakter, sensorer, Lua och WASM, med villkor för synkronisering."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

Om ett nytt värde för en avatarparameter synkroniseras beror på hur värdet skrivs. De flesta skrivningar går via `AvatarAnimatorManager.SetParameter`, som hoppar över kärnparametrar och parametrar som styrs av animationskurvor. På bärarens klient uppdaterar metoden också AAS-datablocket för synkronisering. För den lokala avataren anropar `PlayerSetup.ChangeAnimatorParam` den metoden och uppdaterar samtidigt menyerna. Kontakter, sensorer och WASM anropar Unitys `Animator` direkt, så de ändrar bara värdet i Animator på den egna klienten.

## Anropsvägar för skrivning till parametrar [#mechanisms]

| Källa | Spelkod | Anropsväg | Synkronisering |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | Värdet skrivs via `ChangeAnimatorParam(..., OSC)`. OSC-meddelandet kan innehålla ett heltal, ett flyttal eller ett booleskt värde. Om argumentet saknas skrivs `1.0`. Flyttal går även till [ansiktsspårningen via OSC](/avatars/osc-face-tracking/). | ja |
| AAS-menyn | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` eller `ChangeAnimatorParam(..., MainMenu)`. | ja |
| Profiler | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | När profilen läses in anropar `ApplyAdvancedSettingsFileProfile` metoden `SetParameter` för varje sparat värde. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Med målet `AvatarAnimator` anropas `ChangeAnimatorParam` enbart på den lokala spelarens egen avatar. Med andra mål skrivs värdet till Unitys `Animator`, en `CVRVariableBuffer` eller en prop. Se [Parameterströmmar](/avatars/parameter-streams/). | enbart med målet `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Komponenten anropar `AvatarAnimatorManager.SetParameter` för den lokala avatarens Animator. För alla andra Animator-komponenter anropar den `Animator.SetFloat`/`SetInteger`/`SetBool` direkt. | på den lokala avataren |
| [Animator Driver som tillståndsbeteende](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | På huvudkomponenten Animator för den lokala spelarens egen avatar anropar uppgifterna vid inträde och utträde `PlayerSetup.ChangeAnimatorParam`, samma väg som menyn. På andra spelares avatarkopior, props och Animator-komponenter i världar skriver de direkt till Animator. | Ja på den egna avatarens huvudkomponent Animator. I övriga fall gäller ändringen lokalt på varje klient. |
| Kontakter (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Kontaktvärdet skrivs med `Animator.SetFloat`, `SetInteger` eller `SetBool`. | nej |
| Sensorer (`Sensor`) | `Koneko.Sensors.Sensor` | Värdena för `Distance` och `BoxDistance`, avstånds- och rotationskomponenterna med tecken samt värdena för varje mål skrivs med `Animator.Set*`. | nej |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` anropar `ChangeAnimatorParam` för den lokala avataren. För kopior av andra spelares avatarer går anropet via `AvatarAnimatorManager.SetParameter` och ändringen stannar på den egna klienten. Se [AvatarAPI](/lua/api/avatar-api#animator-parameters). | på den lokala avataren |
| WASM | namnrymden `WasmScripting.Bindings.UnityEngine` | Skripten använder Unitys `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` för de Animator-komponenter som de har åtkomst till. | nej |

Ett nej i tabellen betyder att ändringen stannar på den egna klienten eftersom den inte går via AAS-datablocket. För kontakter och sensorer brukar det räcka, eftersom de normalt körs på alla klienter och varje klient beräknar sitt eget värde.

## Central skrivmetod och menyuppdateringar [#the-central-dispatcher]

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

`ParameterChangeSource` kan vara `Default`, `QuickMenu`, `MainMenu` eller `OSC`. Värdet styr enbart vilka menyer som meddelas om ändringen, så att den meny som gjorde ändringen inte får den tillbaka. Skrivningen går alltid via `AvatarAnimatorManager.SetParameter`.

## Skrivskydd [#read-only-protection]

`SetParameter(name, value)` i Animator-hanteraren skriver bara värdet när parametern finns, är giltig och saknar skrivskydd.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Skrivskyddet gäller parametrar som styrs av en animationskurva och de 25 [kärnparametrarna](/avatars/animator-parameters/). Bland kärnparametrarna finns numera `Swimming`, `AFK` och `IsAnimatorEnabled` (i tidigare spelbuilds var de skrivbara). När spelet självt skriver ett kärnvärde använder det typade egenskaper i `AvatarAnimatorManager`, till exempel `MovementX = 1f`, som passerar förbi skrivskyddskontrollen.

## Ändringar i AAS-datablocket [#sync-side-effects]

`AvatarAnimatorManager` åsidosätter skrivmetoderna för flyttal, heltal och booleska värden. Efter skrivningen till Animator utlöser den `OnParameterChangedFloat`/`Int`/`Bool`, som OSC använder för att skicka värden vidare. På bärarens klient uppdaterar den dessutom parameterns post i AAS-datablocket och markerar posten som ändrad. Skrivningar till parametrar utan plats i synklayouten påverkar aldrig datablocket. Det gäller lokala parametrar med prefixet `#`, utlösarparametrar, parametrar som inte ryms inom budgeten och alla parametrar på avatarer utan Advanced Avatar Settings. Se [Synkronisering och profiler i AAS](/avatars/aas-bookkeeping/) för en beskrivning av synklayouten.

## Upprepade parametervärden [#repeated-values-are-skipped]

Spelet behåller det senaste flyttal, heltal eller booleska värde som det har skrivit till varje parameter. Om samma värde skrivs igen hoppar spelet över skrivningen utan att läsa av det aktuella värdet i Animator. Det gäller tills spelet självt återställer Animator, till exempel när ett klipp har ersatts. När skrivningen hoppas över utlöses ingen ändringshändelse och AAS-datablocket lämnas orört. Om en kontakt, en sensor eller en skrivmetod i `Animator` som anropas från Lua ändrar parametern under tiden, får en ny skrivning av det tidigare värdet via `SetParameter`, `ChangeAnimatorParam` eller en Animator-drivare ingen effekt. Utlösarparametrar är undantagna och utlöses vid varje skrivning. Före 2026.4.0 nådde varje skrivning Animator.

## Köer för inkommande OSC-meddelanden [#osc-dispatch]

`OSCAvatarModule` registrerar en kö för varje värdetyp. När ett meddelande behandlas i kön slås parametern upp med hjälp av parameternamnets hashvärde och `ChangeAnimatorParam` anropas med `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Booleska värden skickas som `1` respektive `0`. Moddar kan bevaka inkommande OSC-skrivningar via de statiska återanropen `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` och `OnIncomingAvatarNullOSCParameter`.
