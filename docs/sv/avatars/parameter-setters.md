---
title: "Skrivning till parametrar"
description: "Alla sätt att skriva till avatarens Animator-parametrar under körtid (OSC, AAS-menyn, profiler, parameterströmmar, Animator-drivare, kontakter, sensorer, Lua och WASM) och vilka skrivningar som synkroniseras."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Du kan skriva till avatarparametrar på flera sätt. Värdet kan synkroniseras med andra spelare beroende på hur du skriver det. De flesta anropen går via `AvatarAnimatorManager.SetParameter`. Metoden hoppar över kärnparametrar och parametrar som styrs av animationskurvor. På bärarens klient uppdaterar den också AAS-datablocket för synkronisering. För den lokala avataren anropar `PlayerSetup.ChangeAnimatorParam` metoden och uppdaterar dessutom menyerna. Kontakter, sensorer och WASM anropar Unitys `Animator` direkt och ändrar bara värdet i Animator på den egna klienten.

## Sätt att skriva till parametrar

| Mekanism | Spelkod | Anropsväg | Synkroniseras? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Tar heltal, flyttal och booleska värden. Ett meddelande utan argument skriver `1.0`. Flyttal går också till ansiktsspårningen. Se [Ansiktsspårning via OSC](/avatars/osc-face-tracking/). | ja |
| AAS-menyn | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` eller `ChangeAnimatorParam(..., MainMenu)`. | ja |
| Profiler | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` anropar `SetParameter` för varje sparat värde. | ja |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Målet `AvatarAnimator` anropar `ChangeAnimatorParam`, endast på den lokala spelarens egen avatar. Andra mål skriver till Unitys `Animator`, till en `CVRVariableBuffer` eller till ett värde på en spawnable. Se [Parameterströmmar](/avatars/parameter-streams/). | bara målet `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | För den lokala avatarens Animator anropas `AvatarAnimatorManager.SetParameter`. För andra Animator-komponenter anropas `Animator.SetFloat`/`SetInteger`/`SetBool` direkt. | på den lokala avataren |
| Kontakter (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Skriver kontaktvärdet med `Animator.SetFloat`, `SetInteger` eller `SetBool`. | nej |
| Sensorer (`Sensor`) | `Koneko.Sensors.Sensor` | Skriver `Distance`, `BoxDistance`, avstånds- och rotationskomponenter med tecken samt värden per mål med `Animator.Set*`. | nej |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` använder `ChangeAnimatorParam` på den lokala avataren och `AvatarAnimatorManager.SetParameter` på kopior av andra spelares avatarer (bara på den egna klienten). Se [AvatarAPI](/lua/api/avatar-api#animator-parameters). | på den lokala avataren |
| WASM | namnrymden `WasmScripting.Bindings.UnityEngine` | Skript anropar Unitys `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` på Animator-komponenter som de har åtkomst till. | nej |

Vid nej i tabellen stannar skrivningen på den egna klienten och går inte via AAS-datablocket. Kontakter och sensorer körs normalt på alla klienter, som var och en beräknar sitt eget värde.

## Så hanterar spelet ändringar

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

`ParameterChangeSource` är `Default`, `QuickMenu`, `MainMenu` eller `OSC`. Värdet avgör bara vilka menyer som får veta att parametern har ändrats, så att en meny slipper få tillbaka sin egen ändring. Själva skrivningen går alltid via `AvatarAnimatorManager.SetParameter`.

## Skrivskydd

`SetParameter(name, value)` i Animator-hanteraren skriver bara värdet om parametern finns, är giltig och går att skriva till.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

En parameter är skrivskyddad när den styrs av en animationskurva eller är en av de 25 [kärnparametrarna](/avatars/animator-parameters/). Dit räknas nu även `Swimming`, `AFK` och `IsAnimatorEnabled` (i tidigare spelbyggen gick de att skriva till). Spelet skriver till kärnparametrar via typade egenskaper i `AvatarAnimatorManager` (till exempel `MovementX = 1f`), som går förbi den här kontrollen.

## Vad som händer vid synkronisering

`AvatarAnimatorManager` ersätter metoderna som skriver flyttal, heltal och booleska värden. När värdet har skrivits till Animator utlöser den `OnParameterChangedFloat`/`Int`/`Bool`, som OSC använder för att skicka ut värden. På bärarens klient uppdaterar den också parameterns plats i AAS-datablocket och markerar den som ändrad. Parametrar utan synkplats lämnar datablocket orört. Det gäller lokala namn med `#`, triggers, parametrar som överskrider budgeten och alla parametrar på en avatar utan Advanced Avatar Settings. Triggers påverkar aldrig datablocket. Se [Synkronisering och profiler i AAS](/avatars/aas-bookkeeping/) för hur layouten fungerar.

:::note[Coming in public-nightly]
Sedan bygge 27075534 (2026-12-02) minns spelet det senaste flyttalet, heltalet eller booleska värdet som det skrev till varje parameter. Det hoppar över nya skrivningar av samma värde utan att läsa av vad som faktiskt finns i Animator, tills spelet självt återställer Animator (till exempel efter att ett klipp har ersatts). Om kontakter, sensorer eller ett Lua-anrop till en skrivmetod i `Animator` ändrar värdet under tiden, händer ingenting när du skriver det gamla värdet igen via `SetParameter`, `ChangeAnimatorParam` eller en Animator-drivare. Triggers utlöses vid varje skrivning.
:::

## Så behandlas OSC-meddelanden

`OSCAvatarModule` registrerar en kö per värdetyp. Varje kö slår upp parametern med namnets hashvärde och anropar `ChangeAnimatorParam` med `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Booleska värden skickas som `1` eller `0`. Om du skriver en mod som ska bevaka inkommande OSC-skrivningar kan du använda `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` och `OnIncomingAvatarNullOSCParameter`, som är statiska.
