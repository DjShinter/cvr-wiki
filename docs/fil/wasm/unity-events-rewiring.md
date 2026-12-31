---
title: Pagtawag sa mga script mula sa mga UnityEvent
description: "Pagtawag sa method ng WASM script sa ChilloutVR mula sa UI Button, Toggle, Slider, CVR Interactable o ibang UnityEvent: mga type ng argument at pag-debug."
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

Sa world o prop, puwedeng ikonekta sa method ng script ang UI `Button`, `Toggle`, `Slider`, `Dropdown` o input field, CVR Interactable, o anumang ibang component na may UnityEvent. Sa Inspector ito ginagawa, gaya ng sa karaniwang Unity script. Kailangang `public` ang method, may attribute na `[ExternallyVisible]` at walang argument o may iisang argument na `int`, `float`, `string`, `bool` o `UnityEngine.Object`. Hindi ito direktang matatawag ng mga animation event (tingnan ang [Mga pinagmumulan ng tawag](#where-the-call-can-come-from)).

## Pag-set up ng tawag [#setting-it-up]

1. Sumulat ng `public` na method na walang parameter o may iisang parameter na suportado ang type. Lagyan ito ng `[ExternallyVisible]`.
2. Piliin ang component na may event, halimbawa ang `Button`, at pindutin ang + sa ilalim ng event nito (On Click).
3. I-drag sa object field ang GameObject na may script, saka piliin ang script at method sa listahan ng mga function. Kung may parameter ang method, piliin ang entry sa ilalim ng Dynamic para matanggap ang value mula sa component (value ng slider, state ng toggle o teksto), o ang entry sa ilalim ng Static para maglagay ng nakatakdang value.
4. I-build ang content. Inire-redirect ng CCK ang bawat tawag sa script habang nagbi-build at nagsusulat ng isang linyang `[RewireUnityEvents]` para sa bawat tawag sa Unity Console.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## Pangangailangan sa `[ExternallyVisible]` [#externallyvisible-is-required]

Hinahanap ng laro ang method ayon sa pangalan nito, at mga method lamang na may `[ExternallyVisible]` ang mahahanap sa ganitong paraan. Kapag wala ang attribute, walang lumalabas na error o warning. Makikita ang method sa Inspector at magtatagumpay ang build, pero sa runtime, walang epekto ang tawag at walang abiso. Gumagana rin ang attribute sa mga private na method, pero public na method lamang ang nasa listahan ng mga function sa Unity, kaya gawing `public` ang method.

Gumamit ng magkakaibang pangalan para sa bawat method na tinatawag sa ganitong paraan. Iisang method lamang ang kinikilala ng module para sa bawat pangalan, ang unang idineklara sa class. Kaya hindi kailanman matatawag ang ibang overload, at maaaring mabigo ang build kung ikokonekta sa dynamic na value ang pangalang may mga overload.

Hindi kailangan ang attribute sa mga method na awtomatikong tinatawag ng laro, gaya ng mga event ng Unity at ng laro na `Update` o `OnPlayerJoined`, mga method na inirehistro bilang listener sa `Networking.OnReceiveMessage`, at mga tawag sa pagitan ng sariling mga script.

## Mga type ng argument [#argument-types]

| Uri ng parameter | Static na value mula sa Inspector | Dynamic na value mula sa event |
| --- | --- | --- |
| Wala | Oo | Hindi naaangkop |
| `int` | Oo | Oo, halimbawa mula sa `Dropdown.onValueChanged` |
| `float` | Oo | Oo, halimbawa mula sa `Slider.onValueChanged` |
| `string` | Oo, maliban sa string na walang laman | Oo, maliban sa string na walang laman |
| `bool` | Oo | Oo, halimbawa mula sa `Toggle.onValueChanged` |
| `UnityEngine.Object` o anumang subclass nito, gaya ng `GameObject`, `Transform` o `Material` | Oo, maliban sa None | Oo, maliban sa None |
| Iba pang type, gaya ng `Vector2` mula sa `ScrollRect.onValueChanged` | Walang ganitong opsyon sa Unity | Hindi |

May tatlong sitwasyon kung saan pumapalya ang tawag sa runtime. Sa bawat isa, may error sa log ng laro at hindi tinatawag ang method. Naglalabas ng `ArgumentNullException` kapag walang laman ang string na inilagay bilang static na value o ipinadala ng input field na binura ang laman. Kapag None ang object argument, naglalabas ng `NullReferenceException`. Itinatapon habang nagbi-build ang dynamic na value na hindi suportado ang type, kaya sinusubukan ng laro na tawagin ang method nang walang argument at naglalabas ng `IndexOutOfRangeException` bago pa tumakbo ang method. Para sa ganitong mga event, gumamit ng method na walang parameter at direktang basahin sa component ang value.

Bukod sa mga method ng script, puwede ring i-enable at i-disable ng UnityEvent ang script gamit ang checkbox na `enabled` nito. Dini-disable sa build ang mga minanang tawag na walang gamit sa laro, ang `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` at `StopAllCoroutines`.

## Mga pinagmumulan ng tawag [#where-the-call-can-come-from]

| Pinagmulan | Paraan ng pagkonekta |
| --- | --- |
| Mga UI component (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, mga input field), sa mga world at prop | Gamitin ang event ng component sa Inspector gaya ng nasa itaas. Hindi magagamit ang mga ito sa avatar dahil binubura ng laro ang lahat ng UI object sa avatar kapag nilo-load ito. |
| CVR Interactable, sa mga world at prop | Magdagdag ng action na may operation na Method Call at ikonekta ang method sa event nito. |
| Mga animation event, sa mga world at prop | Hindi direktang matatawag ang method. Kapag nilo-load ang content, inaalis ng laro ang bawat animation event na ang function ay wala sa maikling listahan ng mga function ng CVR component, kaya hindi nakakarating sa script ang animation event na nakapangalan sa method nito. Ang tanging paraan ay ang custom trigger ng CVR Interactable. Pangalanang `CustomTrigger` ang function ng animation event, maglagay ng CVR Interactable sa GameObject na kinalalagyan ng `Animator`, at bigyan ito ng action na On Custom Trigger na may Method Call na tumatawag sa method. |
| Iba pang component sa content | Anumang UnityEvent ng component na pinapanatili ng laro para sa uri ng content. Nakalista sa [Mga pinapayagang component](/cck/allowed-components) ang mga component na pinapanatili sa bawat uri ng content at ang mga tawag mula sa event na gumagana pa rin. |

## Client na nagpapatakbo ng method [#which-client-runs-the-method]

Tumatakbo ang UnityEvent sa client kung saan ito na-trigger at walang ipinapadala sa ibang client. Kapag nag-click sa UI, sa client lamang ng manlalarong nag-click tumatakbo ang method. Para makita ng lahat ang resulta, magpadala ng mensahe sa network at patakbuhin ang kaukulang aksiyon sa bawat client:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

Sa `loopback: true`, nakakarating din ang mensahe sa sariling instance ng script ng nagpadala, kaya parehong code ang nagpapatunog ng kampana para sa manlalarong nag-click. Saklaw ng [Networking](networking.md) ang laki ng mensahe at mga limitasyon sa dalas ng paggamit.

Inilalarawan naman sa [Mga field na UnityEvent](serialization.md#unityevent-fields) ang kabaligtarang direksiyon, kung saan may field na `UnityEvent` sa script na tini-trigger mula sa code. Hindi kailanman tumatakbo ang mga listener nito sa kasalukuyang CCK.

## Bakit walang epekto ang tawag? [#when-the-call-does-nothing]

Suriin ang Unity Console pagkatapos ng build at ang log ng laro pagkatapos mag-click. Nagsusulat ang build ng isang linya sa log para sa bawat tawag na na-redirect, gaya ng `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` o `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Nakikitang sintomas | Sanhi at solusyon |
| --- | --- |
| Walang linyang `[RewireUnityEvents]` para sa tawag | Walang tinutukoy na script ng content na ito ang event, o nawawala ang target. Suriin ang object field ng event. |
| May linya sa build log pero wala sa log ng laro | Walang `[ExternallyVisible]` ang method, o pinalitan ang pangalan nito pagkatapos ikonekta (ipinakikita ng Unity na nawawala ang target). Idagdag ang attribute o piliin ulit ang method. |
| `-> no-op (disabled)` | Tinatawag ng event ang isa sa mga naka-disable na minanang method, gaya ng `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` para sa method na may parameter | Hindi suportado ang type ng value ng event. Lalabas ang `IndexOutOfRangeException` sa log ng laro. |
| Warning na `Unhandled argument mode` | Gumagamit ang tawag ng argument mode na hindi nire-redirect ng CCK. Ikonekta itong muli gamit ang suportadong type. |
| `ArgumentNullException` o `NullReferenceException` sa log ng laro | Walang lamang string o object na None ang ipinasa. |
| `... threw ..., dispatching to the wasm module to handle.` | Tumakbo ang method pero may tawag sa loob nito na tinanggihan (tingnan ang [Mga object na maaaring gamitin ng script](permissions.md)). |
| Gumagana sa lokal na manlalaro pero walang nakikita ang iba | Normal ito para sa mga UI event. Magpadala ng mensahe sa network gaya ng nasa itaas. |

Magdagdag ng `Debug.Log` na may tag sa unang linya ng method para malaman mula sa log ng laro kung tumakbo ang method.

## Mga kaugnay na pahina [#related]

Nakalista sa [Mga Event](events.md) ang mga event na tinatawag ng laro ayon sa pangalan, nasa [Paggawa ng WASM script](authoring.md) ang mga tuntunin para sa mga class ng script, at nasa [Mga error ng compiler at pag-debug](errors-and-debugging.md) ang lokasyon ng log ng laro.
