---
title: Pag-redirect ng mga UnityEvent
description: Pagbabago ng CCK sa mga persistent listener ng Unity habang nagbi-build upang makatawag ang mga button, toggle at slider ng UI sa mga method ng WASM behaviour.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Kapag ikinonekta ang isang button sa script sa Inspector, itinatala ng `UnityEvent` ang koneksiyon bilang persistent call. Sa mga event na gaya ng `Button.onClick`, `Slider.onValueChanged` at mga trigger ng CCK, ang persistent call ay naka-serialize na data na tumutukoy sa isang partikular na `Object` at sa pangalan ng method. Dahil pinapalitan ng CCK ang bawat `WasmBehaviour` habang nagbi-build, binabago rin nito ang lahat ng persistent call na nakaturo sa mga behaviour na iyon. Itinuturo nito ang bawat tawag sa kapalit na `WasmRuntimeBehaviour` at pinapalitan ang tinutukoy na method ng isa sa mga nakatakdang trampoline, na nagdi-dispatch ng tawag sa WASM ayon sa pangalan ng orihinal na method.

## Pagtutugma ng mga mode sa setter at trigger [#the-rewrite-map]

Sa `WasmBuildProcessor.RewireMap` nakatala kung aling setter at trigger ang gagamitin para sa bawat type ng argument.

| Orihinal na type ng argument (`m_Mode`) | Setter | Trigger | Field ng naka-serialize na argument |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Ang `m_Mode` ang nagtatala ng value ng `PersistentListenerMode` ng Unity para sa tawag.

| Value | Pangalan | Pagbabago sa tawag |
| --- | --- | --- |
| 0 | EventDefined | Ang generic na type ng argument ng event ang batayan sa pagpili ng pares ng setter at trigger. Kung walang argument, ginagamit ang `TriggerScriptEvent` na void. |
| 1 | Void | Dahil walang argument, pinapalitan ang tawag ng iisang `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Pinapalitan ang tawag ng `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Pagkakasunod ng mga tawag sa setter at trigger [#the-two-call-pattern]

Kapag may argument ang mode, pinapalitan ng build processor ang iisang naka-serialize na tawag ng dalawang magkasunod na tawag.

1. Inilalagay ng setter na `set__InternalEventXxxArg(value)` sa runtime behaviour ang argument na may nakatakdang value o ang argument na mula sa event.
2. Ipinapasa ng trigger na `TriggerScriptEventXxx("MethodName")` ang tawag sa guest, na siyang kumukuha sa itinabing argument at tumatawag sa method.

Isinasaad ng mode ng setter (2 hanggang 6) ang orihinal na type ng argument, samantalang laging `5` (String) ang mode ng trigger dahil pangalan ng method ang naka-serialize na argument nito.

## Mga argument na may nakatakdang value o mula sa event [#hardcoded-vs-event-defined-arguments]

Kung may nakatakdang value ang argument, gaya ng `42` na inilagay sa Inspector para sa event na may argument na int, kasama na ang value sa naka-serialize na persistent call. Sa ganitong kaso, `isHardcoded = true` at iyon mismong value ang natatanggap ng setter.

Kapag mula sa event ang argument, sa mismong pagtawag sa runtime nakukuha ang value, gaya ng kasalukuyang value na ipinapasa ng `Slider.onValueChanged(float)`. Sa kasong ito, `isHardcoded = false` at itinatakda sa zero ang field ng argument ng setter sa build. Sa runtime pa inilalagay ang aktuwal na value sa field.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

Sa bawat nire-redirect na tawag, itinatakda ang field sa `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, ang buong pangalan ng type ng runtime behaviour sa host. Sa runtime, ginagamit ng Unity ang pangalang iyon upang mahanap ang method sa pamamagitan ng reflection kahit wala na ang orihinal na MonoScript.

## Kinakailangang attribute na `[ExternallyVisible]` [#externallyvisible-is-required]

Minamarkahan ng attribute na `WasmScripting.ExternallyVisibleAttribute` ang mga method na puwedeng tawagin mula sa labas ng WASM module. Kapag may `WasmScripting.ExternallyVisibleAttribute` ang method, puwedeng tawagin ito ng host sa pamamagitan ng `TriggerScriptEvent(methodName)`. Mula noong Preview.11-WASM, ito na lamang ang paraan para makatawag ang host ng method ayon sa pangalan nito.

Kaya kailangang `public` at may `[ExternallyVisible]` ang bawat method na nakaugnay sa persistent listener ng UnityEvent, gaya ng mga ginagamit ng Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, mga animation event at CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Mga method na nangangailangan ng attribute [#what-needs-the-attribute]

Kailangan ang attribute sa bawat method na tinutukoy ng persistent listener ng UnityEvent, kahit walang argument ang listener, gaya ng sa `UnityEngine.UI.Button.onClick`. Kailangan din ito kapag pangalan ng method ang ginagamit ng host sa pagtawag, gaya ng mga tawag mula sa `CVRInteractable`, mga event ng `CVRPointer` na dumaraan sa `TriggerScriptEvent` at mga callback ng animation event.

### Mga method na hindi nangangailangan ng attribute [#what-doesnt]

Hindi kailangan ng attribute ang mga lifecycle method ng Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` at ang mga pangkat ng method na `OnTrigger*` / `OnCollision*`) dahil nakikilala ang mga ito ng `WasmBuildProcessor.ScanForUnityEvents` sa mga pangalan sa enum. Ganoon din ang paghahanap ng `ScanForGameEvents` sa mga event sa laro (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`). Sa parehong paraan nakikilala ang `OnInstanceOwnerChange`, pero walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Kaya iwasang ibatay ang awtoridad sa may-ari ng instance at sundin ang paraang nasa [Networking](networking.md#authority-patterns).

Hindi rin kailangan ang attribute sa mga delegate subscription, gaya ng `Networking.OnReceiveMessage += HandleMessage`, dahil sa mismong delegate pointer tumatawag ang host at wala itong kailangang hanaping pangalan sa dispatcher. Hindi rin ito kailangan sa direktang pagtawag ng isang behaviour sa isa pa sa iisang VM (`other.RunMethod()`), dahil karaniwang tawag iyon sa C# na nananatili sa loob ng guest.

### Epekto ng nawawalang attribute [#failure-mode]

Kapag walang attribute ang method na tinutukoy ng UnityEvent, walang lalabas na error sa editor o sa build. Pinapalitan pa rin ng build processor ang listener ng `TriggerScriptEvent("YourMethod")`, pero walang entry para sa pangalang iyon sa dispatcher na binubuo ng CCK toolchain para sa guest, kaya walang epekto ang tawag sa runtime at walang abisong lumalabas. Sa Inspector, mukhang nakakonekta ang button kahit hindi nito kailanman napapatakbo ang code na nakaugnay rito.

## Mga suportadong signature [#supported-signatures]

Ang mga method lamang na tumatanggap ng hanggang isang argument ang puwedeng i-redirect.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Hanggang isang argument lamang ang kayang ipasa ng persistent call ng Unity, kaya para sa method na tumatanggap ng higit sa isa, pagsama-samahin ang payload sa iisang argument at tawagin ang method mula sa handler na tumatanggap sa argument na iyon.

## Pag-redirect sa proseso ng pag-build [#integration-in-the-build-flow]

Ang pag-redirect ang huli sa tatlong hakbang ng `WasmBuildProcessor.BuildScripts`.

1. Pinapalitan ng build processor ang `WasmBehaviour` ng `WasmRuntimeBehaviour` at itinatala kung aling bagong instance ID ang katumbas ng bawat lumang ID.
2. Sa `RemapWasmBehaviourReferences(...)`, itinuturo ng build processor sa bagong runtime behaviour ang bawat naka-serialize na object reference na dating nakaturo sa lumang behaviour.
3. Sa `RewireUnityEvents(...)`, sinusuri ng build processor ang bawat Component, pati ang mga nested na property nito, upang mahanap ang mga entry na `SerializedProperty` na may type na `PersistentCall`. Binabago nito ayon sa talahanayan sa itaas ang mga tawag na nakaturo sa lumang instance ID.

## Log para sa pag-debug [#debug-logging]

Isinusulat ng build processor sa log ang bawat pag-redirect, gaya ng nasa mga linyang ito.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Kung mukhang hindi na-redirect ang isang persistent call, hanapin ang mga kaukulang linya sa Unity Console pagkatapos ng CCK build.

## Mga limitasyon sa pag-redirect [#what-to-avoid]

Ang mga dynamic na listener na idinaragdag sa `UnityEvent.AddListener(lambda)` ay umiiral lamang sa C# runtime at walang katumbas sa WASM runtime behaviour, kaya gumamit ng persistent call na itinakda sa Inspector o magpatupad ng event dispatch sa loob ng guest. Sa mga tawag mula sa UI, hindi puwedeng i-redirect ang mga method na may higit sa isang argument o may argument na hindi kayang i-serialize, gaya ng struct na dineklara ng user, dahil limang primitive na type na kayang i-serialize ng Unity at ang `Object` lamang ang sakop ng talahanayan.

## Pinagmulan [#source]

| Uri | Gamit |
| --- | --- |
| `WasmBuildProcessor` | Naglalaman ng `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` at ng dictionary na `RewireMap`, kung saan nakatala ang pares ng setter at trigger para sa bawat mode. |
| `WasmRuntimeBehaviour` | Naglalaman ng mga setter na `_InternalEventXxxArg` at mga trampoline na `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}` na pinatutunguhan ng mga tawag pagkatapos ng pag-redirect. |
| `WasmScripting.ExternallyVisibleAttribute` | Ito ang attribute na sinusuri ng dispatcher sa guest. |

## Mga kaugnay na pahina [#related]

Saklaw ng [Mga Event](events.md) ang mga event ng Unity at ng laro na hinahanap ng build processor sa pamamagitan ng hiwalay na mekanismo. Inilalarawan sa [Lifecycle ng runtime](runtime-lifecycle.md) ang mga export na `scripting_call_trigger_script_event*` na tumatanggap sa mga tawag na ito, at nasa [Pagsulat ng WASM Script](authoring.md) ang mga inirerekomendang signature ng method para sa mga behaviour.
