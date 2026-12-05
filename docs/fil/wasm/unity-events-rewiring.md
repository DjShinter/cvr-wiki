---
title: Pag-redirect ng mga Event ng Unity
description: Paano nire-redirect ng CCK build ang mga persistent listener ng Unity para makatawag ang mga button, toggle at slider ng UI sa mga method ng WASM behaviour.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Kapag ikinonekta mo ang isang button sa script sa Inspector, sine-save ng `UnityEvent` ng Unity ang koneksiyon bilang "persistent call". Ginagamit ito ng `Button.onClick`, `Slider.onValueChanged`, mga trigger ng CCK at iba pa. Ang persistent call ay naka-serialize na data na tumutukoy sa isang partikular na `Object` at pangalan ng method. Pinapalitan ang bawat `WasmBehaviour` habang nagbi-build, kaya nire-redirect din ng CCK ang lahat ng persistent call na nakaturo rito. Itinuturo ang tawag sa kapalit na `WasmRuntimeBehaviour` at pinipili ang isa sa mga nakatakdang trampoline na nagdi-dispatch sa WASM gamit ang pangalan ng method.

## Pagtutugma ng mga tawag

Batayan ng pag-redirect ang `WasmBuildProcessor.RewireMap`.

| Orihinal na type ng argument (`m_Mode`) | Setter na method | Trigger na method | Field ng naka-serialize na argument |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Ang mga value ng `m_Mode` ay mula sa `PersistentListenerMode` ng Unity.

| Value | Pangalan | Ginagawa |
| --- | --- | --- |
| 0 | EventDefined | Ginagamit ang generic na type ng argument ng event. Nire-redirect sa katugmang pares ng setter at trigger, o sa `TriggerScriptEvent` na void kung walang argument. |
| 1 | Void | Walang argument. Nagiging isang tawag sa `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Nagiging `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Magkasunod na tawag sa setter at trigger

Sa bawat mode na may argument, hinahati ng build processor ang iisang naka-serialize na tawag sa dalawang magkasunod na tawag.

1. Sine-save ng setter na `set__InternalEventXxxArg(value)` sa runtime behaviour ang naka-hardcode na argument o ang argument na galing sa event.
2. Nagdi-dispatch sa guest ang trigger na `TriggerScriptEventXxx("MethodName")`. Kinukuha ng guest ang naka-save na argument at tinatawag ang method.

Nasa mode ng tawag sa setter (2 hanggang 6) ang type ng orihinal na argument. Laging `5` (String) ang mode ng tawag sa trigger dahil ang pangalan ng method ang naka-serialize na argument nito.

## Mga argument na naka-hardcode o galing sa event

Direktang naka-save sa naka-serialize na persistent call ang naka-hardcode na argument. Halimbawa, puwede mong ilagay ang `42` sa Inspector para sa int event. Sa ganitong kaso, `isHardcoded = true` at iyon din ang value na matatanggap ng setter.

Nakukuha naman sa mismong pagtawag sa runtime ang argument na galing sa event, gaya ng kasalukuyang value na ipinapasa ng `Slider.onValueChanged(float)`. Dito, `isHardcoded = false`. Sine-set sa zero ang field ng argument ng setter habang nagbi-build, at pinupunan ito sa runtime.

## `m_TargetAssemblyTypeName`

Sa bawat tawag na nire-redirect, sine-set ito sa `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, ang buong pangalan ng host type ng runtime behaviour. Ginagamit ito ng Unity sa reflection para mahanap ang method sa runtime kahit wala na ang orihinal na MonoScript.

## Kailangan ang `[ExternallyVisible]`

Minamarkahan ng attribute na `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) ang method na puwedeng tawagin mula sa labas ng WASM module. Tinatawag ito ng host sa pamamagitan ng `TriggerScriptEvent(methodName)`. Mula noong Preview.11-WASM, ito lang ang paraan para makatawag ang host sa method gamit ang pangalan nito.

Kaya dapat `public` at may `[ExternallyVisible]` ang bawat method na ikinokonekta mo sa persistent listener ng UnityEvent (Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, mga animation event, CVRInteractable at iba pa).

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Mga method na nangangailangan ng attribute

Kailangan ito ng bawat method na tinutukoy ng persistent listener ng UnityEvent, kahit walang argument ang listener (`UnityEngine.UI.Button.onClick`). Kailangan din ito ng bawat method na tinatawag ng host gamit ang pangalan nito. Kasama rito ang mga tawag sa method mula sa `CVRInteractable`, mga event ng `CVRPointer` na dumadaan sa `TriggerScriptEvent`, at mga callback ng animation event.

### Mga method na puwedeng walang attribute

Puwedeng walang attribute ang mga lifecycle method ng Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy`, at mga method na `OnTrigger*` / `OnCollision*`). Nakikita sila ng `WasmBuildProcessor.ScanForUnityEvents` sa pag-scan ng mga pangalan sa enum. Ganito rin hinahanap ng `ScanForGameEvents` ang mga event sa laro (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`). Nakikita rin ang `OnInstanceOwnerChange` sa parehong paraan. Sa kasalukuyang build ng laro, walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()`, kaya iwasang ibatay ang awtoridad sa may-ari. Nasa [Networking](networking.md#authority-patterns) ang paraang gumagana.

Puwede ring walang attribute ang mga delegate subscription (halimbawa, `Networking.OnReceiveMessage += HandleMessage`). Direktang ginagamit ng host ang delegate pointer kaya wala itong hinahanap sa dispatcher. Ganoon din sa mga direktang tawag sa pagitan ng mga behaviour sa iisang VM (`other.RunMethod()`). Ordinaryong tawag sa C# ang mga ito at sa loob lang ng guest nangyayari.

### Kapag kulang ang attribute

Kapag walang attribute ang method na tina-target ng UnityEvent, walang error sa editor o sa build. Papalitan pa rin ng build processor ang listener ng `TriggerScriptEvent("YourMethod")`, pero walang entry para sa pangalang iyon sa dispatcher na binuo ng CCK toolchain para sa guest. Kaya walang nangyayari sa runtime at walang error na lalabas. Mukhang nakakonekta ang button sa Inspector, pero hindi nito pinapatakbo ang code mo.

## Mga suportadong signature

Puwede lang i-redirect ang mga method na may isa o walang argument.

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

Hanggang isang argument lang ang suportado ng persistent call system ng Unity. Kung kailangan mong tumawag ng method na may higit sa isang argument, balutin ang payload sa iisang argument at gamitin ang handler na tumatanggap nito.

## Pag-redirect habang nagbi-build

Sa loob ng `WasmBuildProcessor.BuildScripts`, pangatlo at huli ang pag-redirect.

1. Pinapalitan ang `WasmBehaviour` ng `WasmRuntimeBehaviour` at itinatala kung aling mga instance ID ang magkatugma.
2. Sa `RemapWasmBehaviourReferences(...)`, inililipat sa bagong runtime behaviour ang bawat naka-serialize na object reference na nakaturo sa lumang behaviour.
3. Sa `RewireUnityEvents(...)`, isa-isang sine-scan ang mga property sa bawat Component, pati ang mga nested na property, para mahanap ang mga entry na `SerializedProperty` na may type na `PersistentCall`. Nire-redirect ayon sa talahanayan sa itaas ang mga entry na tumutukoy sa instance ID na pinalitan.

## Log para sa pag-debug

Nila-log ng build processor ang bawat pag-redirect sa mga linyang gaya nito.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Kung sa tingin mo ay may persistent call na hindi na-redirect, hanapin ang mga linya nito sa Unity Console pagkatapos ng CCK build.

## Mga dapat iwasan

Sa C# runtime lang umiiral ang mga dynamic na listener na `UnityEvent.AddListener(lambda)`. Walang katumbas ang mga ito sa WASM runtime behaviour. Mag-set up ng persistent call sa Inspector o gumawa ng sarili mong event dispatch sa guest. Hanggang isang argument lang ang puwedeng i-redirect sa mga tawag mula sa UI. Kailangan ding masaklaw ng talahanayan ang type ng argument. Limang primitive na type na kayang i-serialize ng Unity at ang `Object` lang ang sakop nito, kaya hindi puwede ang type na hindi nase-serialize, gaya ng sarili mong struct.

## Source

| Type | Gamit |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget`, at ang dictionary na `RewireMap` na nagtutugma sa bawat mode sa pares ng setter at trigger nito. |
| `WasmRuntimeBehaviour` | Dito itinuturo ang mga tawag sa mga setter na `_InternalEventXxxArg` at mga trampoline na `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}`. |
| `WasmScripting.ExternallyVisibleAttribute` | Attribute na hinahanap ng dispatcher sa guest. |

## Kaugnay na mga page

Nakalista sa [Mga Event](events.md) ang mga event ng Unity at ng laro na hinahanap ng build processor sa hiwalay na pag-scan. Nasa [Lifecycle ng Runtime](runtime-lifecycle.md) ang mga export na `scripting_call_trigger_script_event*` na tumatanggap ng mga tawag na ito. Nasa [Pagsulat ng WASM Script](authoring.md) ang mga inirerekomendang signature ng method para sa behaviour mo.
