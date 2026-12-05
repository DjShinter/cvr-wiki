---
title: "Mga Setter ng Parameter"
description: "Mga paraan ng pagsulat sa mga parameter ng Animator ng avatar habang tumatakbo ang laro (OSC, AAS menu, mga profile, parameter stream, animator driver, contact, sensor, Lua at WASM) at kung alin ang nagsi-sync."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Maraming paraan para magsulat sa mga parameter ng avatar, at depende sa dinaanan ng pagsulat kung magsi-sync ang value. Karamihan ay dumadaan sa `AvatarAnimatorManager.SetParameter`. Nilalaktawan nito ang mga core parameter at mga parameter na kontrolado ng animation curve. Sa client ng gumagamit ng avatar, inilalagay nito ang mga value sa AAS payload. Para sa lokal na avatar, tinatawag ito ng `PlayerSetup.ChangeAnimatorParam` at ina-update din ang mga menu. Lokal na Animator lang ang nababago ng mga direktang tumatawag sa `Animator` ng Unity (contact, sensor at WASM).

## Mga paraan ng pagsulat

| Paraan | Code ng laro | Daan ng pagsulat | Nagsi-sync? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Tumatanggap ng int, float at bool. Kapag walang argument ang message, `1.0` ang isinusulat. Ginagamit din ang mga float sa face tracking. Tingnan ang [OSC Face Tracking](/avatars/osc-face-tracking/). | oo |
| AAS menu | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` o `ChangeAnimatorParam(..., MainMenu)`. | oo |
| Mga profile | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | Tinatawag ng `ApplyAdvancedSettingsFileProfile` ang `SetParameter` para sa bawat naka-save na value. | oo |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Tinatawag ng target na `AvatarAnimator` ang `ChangeAnimatorParam` sa sariling avatar lang ng lokal na manlalaro. Nagsusulat ang ibang target sa `Animator` ng Unity, sa `CVRVariableBuffer` o sa value ng spawnable. Tingnan ang [Mga Parameter Stream](/avatars/parameter-streams/). | sa target na `AvatarAnimator` lang |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Tinatawag nito ang `AvatarAnimatorManager.SetParameter` sa Animator ng lokal na avatar. Sa ibang Animator, direkta nitong tinatawag ang `Animator.SetFloat`/`SetInteger`/`SetBool`. | sa lokal na avatar |
| Mga contact (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Isinusulat ang value ng contact gamit ang `Animator.SetFloat`, `SetInteger` o `SetBool`. | hindi |
| Mga sensor (`Sensor`) | `Koneko.Sensors.Sensor` | Isinusulat ang `Distance`, `BoxDistance`, signed distance at mga component ng rotation, at mga value para sa bawat target gamit ang `Animator.Set*`. | hindi |
| Lua | `ABI_RC.API.Avatar` | Gamit ng `Avatar.SetParameter` ang `ChangeAnimatorParam` sa lokal na avatar at `AvatarAnimatorManager.SetParameter` sa mga remote na kopya (lokal lang ang pagbabago sa kopya). Tingnan ang [AvatarAPI](/lua/api/avatar-api#animator-parameters). | sa lokal na avatar |
| WASM | namespace na `WasmScripting.Bindings.UnityEngine` | Tinatawag ng mga script ang `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` ng Unity sa mga Animator na naa-access nila. | hindi |

Kapag “hindi” ang nakalagay, hindi dumadaan sa AAS payload ang pagsulat. Karaniwan ay ayos lang ito sa mga contact at sensor dahil tumatakbo naman sila sa bawat client at kinakalkula ng bawat isa ang sarili nitong value.

## Pagpapadaan ng mga pagbabago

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

Ang `ParameterChangeSource` ay `Default`, `QuickMenu`, `MainMenu` o `OSC`. Gamit lang ito para malaman kung aling mga menu ang aabisuhan tungkol sa pagbabago, para hindi matanggap ng menu ang sarili nitong pagbabago. Laging dumadaan ang mismong pagsulat sa `AvatarAnimatorManager.SetParameter`.

## Proteksiyon sa mga read-only na parameter

Sa animator manager, nagsusulat lang ang `SetParameter(name, value)` kapag umiiral ang parameter, valid ito at puwede itong sulatan.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Read-only ang parameter kapag kontrolado ito ng animation curve o isa ito sa 25 [core parameter](/avatars/animator-parameters/). Kasama na ngayon dito ang `Swimming`, `AFK` at `IsAnimatorEnabled`, na puwedeng sulatan sa mga naunang build ng laro. Isinusulat ng laro ang mga core parameter gamit ang mga property na may nakatakdang uri sa `AvatarAnimatorManager` (halimbawa, `MovementX = 1f`). Nilalaktawan ng mga property na iyon ang pagsusuring ito.

## Ano ang nangyayari sa pag-sync

May sariling float, int at bool setter ang `AvatarAnimatorManager` na ginagamit bilang override. Pagkatapos magsulat sa Animator, tine-trigger nito ang `OnParameterChangedFloat`/`Int`/`Bool` (na ginagamit ng OSC para magpadala ng mga value). Sa client ng gumagamit ng avatar, ina-update din nito ang slot ng parameter sa AAS payload at minamarkahan itong nabago. Nilalaktawan ang pag-update sa payload para sa mga parameter na walang sync slot, gaya ng mga lokal na pangalang may `#`, mga trigger, mga parameter na lampas sa budget, at lahat ng parameter ng avatar na walang Advanced Avatar Settings. Hindi kailanman kasama ang mga trigger sa payload. Nasa [Pagsubaybay sa mga Parameter ng AAS](/avatars/aas-bookkeeping/) ang mga detalye ng layout.

:::note[Coming in public-nightly]
Mula sa build 27075534 (2026-12-02), tinatandaan ng laro ang huling float, int at bool na isinulat nito sa bawat parameter. Nilalaktawan nito ang pagsulat kapag pareho ang value, kahit ano pa ang kasalukuyang laman ng Animator, hanggang i-reset mismo ng laro ang Animator (halimbawa, pagkatapos ng clip override). Kung may contact, sensor o Lua setter ng `Animator` na magbago sa Animator sa pagitan ng dalawang pagsulat, walang mangyayari kapag sinubukan mong isulat ulit ang naunang value gamit ang `SetParameter`, `ChangeAnimatorParam` o animator driver. Hindi kasama ang mga trigger sa pagsusuring ito at nagfi-fire ang mga iyon sa bawat pagsulat.
:::

## Pagproseso sa mga OSC queue

Nagrerehistro ang `OSCAvatarModule` ng isang queue para sa bawat uri ng value. Hinahanap ng bawat queue ang parameter gamit ang hash ng pangalan at tinatawag ang `ChangeAnimatorParam` gamit ang `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Ipinapadala ang mga bool bilang `1` o `0`. Kung gumagawa ka ng mod na sumusubaybay sa mga papasok na pagsulat mula sa OSC, puwede mong gamitin ang mga static na callback na `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` at `OnIncomingAvatarNullOSCParameter`.
