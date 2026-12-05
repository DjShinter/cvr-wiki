---
title: Unity-gebeurtenissen omleiden
description: Hoe de CCK tijdens de build opgeslagen Unity-listeners omleidt, zodat knoppen, schakelaars en schuifregelaars methoden op WASM-behaviours kunnen aanroepen.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Als je in de Inspector een knop aan een script koppelt, legt Unity's `UnityEvent` de koppeling vast als een opgeslagen aanroep. Dat gebeurt onder meer bij `Button.onClick`, `Slider.onValueChanged` en CCK-triggers. De geserialiseerde gegevens verwijzen naar een specifiek `Object` en een methodenaam. Omdat de CCK tijdens de build elke `WasmBehaviour` vervangt, leidt hij ook alle opgeslagen aanroepen om die erop gericht zijn. De vervangende `WasmRuntimeBehaviour` wordt het doel. Een van de vaste doorgeefmethoden neemt de plaats van de oorspronkelijke methode in en roept die binnen WASM bij naam aan.

## Omleiding per argumenttype

`WasmBuildProcessor.RewireMap` bepaalt hoe de CCK elke aanroep omleidt.

| Oorspronkelijk argumenttype (`m_Mode`) | Setter | Triggermethode | Geserialiseerd argumentveld |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

De waarden van `m_Mode` komen uit Unity's `PersistentListenerMode`.

| Waarde | Naam | Bewerking |
| --- | --- | --- |
| 0 | EventDefined | Gebruikt het generieke argumenttype van de gebeurtenis. De CCK kiest de bijbehorende setter en triggermethode. Zonder argument gebruikt hij een `TriggerScriptEvent` van het type void. |
| 1 | Void | Geen argument. Wordt één aanroep van `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Wordt `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Twee opeenvolgende aanroepen

Als een modus een argument doorgeeft, maakt de buildprocessor van de ene geserialiseerde aanroep twee opeenvolgende aanroepen.

1. De setter `set__InternalEventXxxArg(value)` slaat het vaste argument of het argument van de gebeurtenis op in de runtimebehaviour.
2. De triggermethode `TriggerScriptEventXxx("MethodName")` stuurt de aanroep door naar de gastmodule. Die haalt het opgeslagen argument op en roept de methode aan.

De modus van de setter geeft het oorspronkelijke argumenttype aan (2 tot en met 6). De triggermethode gebruikt altijd modus `5` (String), omdat de methodenaam als tekenreeks in het geserialiseerde argument staat.

## Vaste argumenten en argumenten van de gebeurtenis

Een vast argument wordt in de geserialiseerde aanroep opgeslagen, bijvoorbeeld als je in de Inspector `42` invult voor een gebeurtenis met een int als argument. Dan geldt `isHardcoded = true` en krijgt de setter diezelfde waarde.

Een argument van de gebeurtenis krijgt zijn waarde pas bij de aanroep. Denk aan de actuele waarde die `Slider.onValueChanged(float)` doorgeeft. Dan geldt `isHardcoded = false`. Tijdens de build wordt het argumentveld van de setter op nul gezet. Tijdens het uitvoeren krijgt het veld zijn waarde.

## `m_TargetAssemblyTypeName`

Bij elke omgeleide aanroep krijgt dit veld de waarde `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, de volledig gekwalificeerde naam van het hosttype van de runtimebehaviour. Unity gebruikt die naam om de methode tijdens het uitvoeren via reflectie te vinden, ook als het oorspronkelijke MonoScript al verdwenen is.

## `[ExternallyVisible]` is vereist

Het attribuut `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) maakt een methode aanroepbaar van buiten de WASM-module. De host gebruikt daarvoor `TriggerScriptEvent(methodName)`. Sinds Preview.11-WASM is dit de enige manier waarop de host een methode bij naam kan aanroepen.

Elke methode die je koppelt aan een opgeslagen UnityEvent-listener moet dus `public` zijn en `[ExternallyVisible]` hebben. Dat geldt bijvoorbeeld voor Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, animatiegebeurtenissen en CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Wanneer je het attribuut nodig hebt

Voeg het attribuut toe aan elke methode waarnaar een opgeslagen UnityEvent-listener verwijst, ook als de listener geen argumenten doorgeeft (`UnityEngine.UI.Button.onClick`). Hetzelfde geldt voor elke methode die de host bij naam aanroept. Denk aan methodeaanroepen van `CVRInteractable`, gebeurtenissen van `CVRPointer` die via `TriggerScriptEvent` lopen en callbacks voor animatiegebeurtenissen.

### Wanneer je het attribuut kunt weglaten

Voor methoden uit de Unity-levenscyclus (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` en de groepen `OnTrigger*` en `OnCollision*`) kun je het attribuut weglaten. `WasmBuildProcessor.ScanForUnityEvents` vindt die methoden aan de hand van de namen in een enum. Voor spelgebeurtenissen (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) doet `ScanForGameEvents` hetzelfde. Die vindt ook `OnInstanceOwnerChange`. In de huidige build geeft `Networking.GetInstanceOwner()` echter geen echte speler terug. Hoe je in die build bepaalt welke speler de toestand beheert, lees je in [Netwerkcommunicatie](networking.md#authority-patterns).

Als je je via een delegate op een gebeurtenis abonneert, bijvoorbeeld met `Networking.OnReceiveMessage += HandleMessage`, kun je het attribuut ook weglaten. De host roept de methode rechtstreeks aan via de delegatepointer en hoeft niets op te zoeken in de dispatcher. Directe aanroepen tussen behaviours in dezelfde VM (`other.RunMethod()`) zijn gewone C#-aanroepen en blijven volledig buiten de host.

### Wat er misgaat zonder attribuut

Laat je het attribuut weg op een methode waarnaar een UnityEvent verwijst, dan krijg je geen fout in de editor of tijdens de build. De CCK vervangt de listener nog steeds door `TriggerScriptEvent("YourMethod")`, maar de dispatcher die hij voor de gastmodule genereert, kent die naam niet. Bij het uitvoeren doet de aanroep daardoor niets en verschijnt er geen foutmelding. In de Inspector lijkt de knop gekoppeld, maar je code wordt nooit uitgevoerd.

## Ondersteunde methodesignaturen

De CCK kan alleen methoden met hooguit één argument omleiden.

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

Unity ondersteunt geen opgeslagen aanroepen naar methoden met meerdere argumenten. Roep zulke methoden aan vanuit een afhandelingsfunctie die de payload in één argument verpakt.

## Omleiding tijdens de build

In `WasmBuildProcessor.BuildScripts` is het omleiden de laatste van drie stappen.

1. Vervang `WasmBehaviour` door `WasmRuntimeBehaviour` en leg vast welke oude instantie-ID bij welke nieuwe instantie hoort.
2. `RemapWasmBehaviourReferences(...)` laat elke geserialiseerde objectverwijzing naar de oude behaviour voortaan naar de nieuwe runtimebehaviour wijzen.
3. `RewireUnityEvents(...)` doorzoekt elke Component recursief op `SerializedProperty`-vermeldingen van het type `PersistentCall`. Aanroepen naar een vervangen instantie-ID worden omgeleid volgens de tabel hierboven.

## Logregels bij het debuggen

De buildprocessor schrijft voor elke omleiding logregels zoals deze.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Vermoed je dat een opgeslagen aanroep niet is omgeleid? Zoek de bijbehorende regels in de Unity Console na een CCK-build.

## Wat je moet vermijden

Dynamische listeners die je toevoegt met `UnityEvent.AddListener(lambda)` bestaan alleen in de C#-runtime. De WASM-runtimebehaviour heeft daar geen equivalent voor. Stel opgeslagen aanroepen in via de Inspector of handel gebeurtenissen zelf af in de gastmodule. Aanroepen vanuit de UI naar methoden met meerdere argumenten komen niet in aanmerking voor omleiding. Hetzelfde geldt voor argumenttypen die Unity niet kan serialiseren, zoals een eigen struct. De omleidingstabel ondersteunt alleen de vijf primitieve typen die Unity kan serialiseren, plus `Object`.

## Bron

| Type | Rol |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` en de dictionary `RewireMap`, die elke modus aan een setter en een triggermethode koppelt. |
| `WasmRuntimeBehaviour` | De setters `_InternalEventXxxArg` en de doorgeefmethoden `TriggerScriptEvent` en `TriggerScriptEvent{String,Int,Float,Bool,Object}` waarnaar de CCK de aanroepen omleidt. |
| `WasmScripting.ExternallyVisibleAttribute` | Het attribuut waarnaar de dispatcher in de gastmodule zoekt. |

## Zie ook

In [Gebeurtenissen](events.md) staan de Unity- en spelgebeurtenissen die de buildprocessor apart opspoort. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) beschrijft de exports `scripting_call_trigger_script_event*` die deze aanroepen ontvangen. In [Een WASM-script schrijven](authoring.md) vind je de aanbevolen methodesignaturen voor je behaviour.
