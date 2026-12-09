---
title: "Mga Setter ng Parameter"
description: "Lahat ng paraan ng pagsulat sa mga parameter ng Animator ng avatar sa runtime (OSC, menu ng AAS, mga profile, parameter stream, animator driver, contact, sensor, Lua at WASM), kasama ang mga paraang nagsi-sync ng value."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

Depende sa paraang ginamit sa pagbabago ng parameter ng avatar kung magsi-sync ang value. Karamihan sa mga pagbabago ay dumadaan sa `AvatarAnimatorManager.SetParameter`, na lumalaktaw sa mga core parameter at sa mga parameter na kontrolado ng animation curve. Sa client ng gumagamit ng avatar, inilalagay rin nito ang mga value sa payload para sa pag-sync ng AAS. Para sa lokal na avatar, tinatawag ng `PlayerSetup.ChangeAnimatorParam` ang naturang method at ina-update rin ang mga menu. Sa mga paraang direktang tumatawag sa `Animator` ng Unity (contact, sensor at WASM), sa lokal na Animator lamang nagbabago ang value.

## Mga paraan ng pagsulat [#mechanisms]

| Paraan | Code ng laro | Pagsulat ng value | Pag-sync |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | Dumadaan sa `ChangeAnimatorParam(..., OSC)` ang mga value na int, float at bool. Kung walang argument ang mensahe, `1.0` ang isinusulat. Ipinapasa rin ang mga float sa face tracking (tingnan ang [Face tracking gamit ang OSC](/avatars/osc-face-tracking/)). | oo |
| Menu ng AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | Dumadaan sa `ChangeAnimatorParam(..., QuickMenu)` o `ChangeAnimatorParam(..., MainMenu)`. | oo |
| Mga profile | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | Para sa bawat value na naka-save, tinatawag ng `ApplyAdvancedSettingsFileProfile` ang `SetParameter`. | oo |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | `AvatarAnimator` ang target na tumatawag sa `ChangeAnimatorParam`, at sa sariling avatar lamang ng lokal na manlalaro ito ginagawa. Nagsusulat naman ang iba pang target sa `Animator` ng Unity, sa `CVRVariableBuffer` o sa value ng spawnable (tingnan ang [Mga Parameter Stream](/avatars/parameter-streams/)). | sa target na `AvatarAnimator` lamang |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Sa Animator ng lokal na avatar, tinatawag nito ang `AvatarAnimatorManager.SetParameter`. Para sa anumang ibang Animator, direkta nitong tinatawag ang `Animator.SetFloat`/`SetInteger`/`SetBool`. | sa lokal na avatar |
| [State behaviour na Animator Driver](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | Sa pangunahing Animator ng lokal na avatar, tinatawag ng mga enter at exit task ang `PlayerSetup.ChangeAnimatorParam`, gaya ng menu. Direkta itong nagsusulat sa Animator ng mga remote na kopya, prop at world. | Oo sa pangunahing Animator ng lokal na avatar. Sa iba, sa bawat client lamang. |
| Mga contact (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Gumagamit ng `Animator.SetFloat`, `SetInteger` o `SetBool` upang isulat ang value ng contact. | hindi |
| Mga sensor (`Sensor`) | `Koneko.Sensors.Sensor` | Isinusulat ang `Distance`, `BoxDistance`, distansiyang may positibo o negatibong value, mga component ng rotation at mga value ng bawat target gamit ang `Animator.Set*`. | hindi |
| Lua | `ABI_RC.API.Avatar` | Sa lokal na avatar, tinatawag ng `Avatar.SetParameter` ang `ChangeAnimatorParam`. Sa remote na kopya, `AvatarAnimatorManager.SetParameter` ang tinatawag at sa lokal na kopya lamang nakikita ang pagbabago (tingnan ang [AvatarAPI](/lua/api/avatar-api#animator-parameters)). | sa lokal na avatar |
| WASM | namespace na `WasmScripting.Bindings.UnityEngine` | Sa mga Animator na maa-access ng script, tinatawag nito ang `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` ng Unity. | hindi |

Ang “hindi” sa kolum ng pag-sync ay nangangahulugang walang isinusulat na value sa payload ng AAS. Karaniwan itong sapat para sa mga contact at sensor, dahil karaniwang tumatakbo ang mga ito sa bawat client at doon na kinakalkula ang sariling value ng bawat client.

## Pamamahagi ng mga pagbabago sa parameter [#the-central-dispatcher]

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

Maaaring magkaroon ang `ParameterChangeSource` ng value na `Default`, `QuickMenu`, `MainMenu` o `OSC`. Tinutukoy lamang nito kung aling mga menu ang aabisuhan upang hindi makabalik ang abiso sa menu na gumawa ng pagbabago. Sa `AvatarAnimatorManager.SetParameter` pa rin palaging dumadaan ang pagsulat ng value.

## Proteksiyon sa mga read-only na parameter [#read-only-protection]

Sa animator manager, nagsusulat lamang ang `SetParameter(name, value)` kung umiiral ang parameter, valid ito at maaari itong sulatan.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Read-only ang parameter kung kontrolado ito ng animation curve o kabilang ito sa 25 [core parameter](/avatars/animator-parameters/). Kasama na rito ang `Swimming`, `AFK` at `IsAnimatorEnabled`, na nasusulatan pa sa mga naunang build ng laro. Nagsusulat ang laro sa mga core parameter gamit ang mga property na may nakatakdang type sa `AvatarAnimatorManager` (halimbawa, `MovementX = 1f`), kaya nalalaktawan ang pagsusuring ito.

## Pag-update sa payload ng AAS [#sync-side-effects]

Ino-override ng `AvatarAnimatorManager` ang mga setter para sa float, int at bool. Pagkatapos magsulat sa Animator, nagti-trigger ito ng `OnParameterChangedFloat`/`Int`/`Bool`, na ginagamit ng OSC sa pagpapadala ng mga value. Sa client ng gumagamit ng avatar, ina-update rin nito ang slot ng parameter sa payload ng AAS at minamarkahan ang slot bilang nabago. Nilalaktawan ang pag-update sa payload kapag walang slot para sa pag-sync, gaya ng sa mga lokal na parameter na may prefix na `#`, mga trigger, mga parameter na lampas sa budget at lahat ng parameter ng avatar na walang Advanced Avatar Settings. Hindi kailanman nagsusulat sa payload ang mga trigger. Ipinaliliwanag ang layout sa [Pamamahala ng mga parameter ng AAS](/avatars/aas-bookkeeping/).

## Paglaktaw sa paulit-ulit na value [#repeated-values-are-skipped]

Tinatandaan ng laro ang huling float, int o bool na isinulat nito sa bawat parameter. Nilalaktawan nito ang pagsulat ng parehong value nang hindi tinitingnan ang kasalukuyang laman ng Animator, hanggang ang laro mismo ang mag-reset ng Animator, gaya ng pagkatapos ng clip override. Kapag nilaktawan ang pagsulat, wala ring change event o pagbabago sa payload ng AAS. Kung binago ng contact, sensor o setter ng Lua `Animator` ang Animator sa pagitan ng mga pagsulat, walang epekto ang muling pagsulat ng naunang value sa pamamagitan ng `SetParameter`, `ChangeAnimatorParam` o animator driver. Hindi saklaw nito ang mga trigger, na gumagana sa bawat pagsulat. Bago ang 2026.4.0, umaabot sa Animator ang bawat pagsulat.

## Pagproseso sa mga OSC queue [#osc-dispatch]

May isang queue na inirerehistro ang `OSCAvatarModule` para sa bawat type ng value. Sa pagproseso ng bawat queue, hinahanap ang parameter batay sa hash ng pangalan nito at tinatawag ang `ChangeAnimatorParam` na may `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Ipinapadala bilang `1` o `0` ang mga bool. Maaaring subaybayan ng isang mod ang mga value na isinusulat mula sa OSC gamit ang mga static na callback na `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` at `OnIncomingAvatarNullOSCParameter`.
