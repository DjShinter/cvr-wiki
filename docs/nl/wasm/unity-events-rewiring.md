---
title: Omleiding van UnityEvent-aanroepen
description: De CCK past opgeslagen UnityEvent-listeners tijdens de build aan, zodat knoppen, schakelaars en schuifregelaars methoden van WASM-scriptinstanties kunnen aanroepen.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Als in de Inspector een knop aan een script wordt gekoppeld, legt Unity die koppeling vast als een opgeslagen aanroep in een `UnityEvent`. Bij onder meer `Button.onClick`, `Slider.onValueChanged` en CCK-triggers bevat zo'n geserialiseerde aanroep een verwijzing naar een specifiek `Object` en de naam van de methode. Omdat elke `WasmBehaviour` tijdens de build wordt vervangen, leidt de CCK ook de opgeslagen aanroepen naar die component om. Die verwijzen voortaan naar de vervangende `WasmRuntimeBehaviour` en gebruiken een van de vaste doorgeefmethoden, die de oorspronkelijke methode binnen WASM bij naam aanroept.

## Omleiding per argumenttype [#the-rewrite-map]

In `WasmBuildProcessor.RewireMap` staat welke setter en triggermethode de CCK per argumenttype gebruikt.

| Oorspronkelijk argumenttype (`m_Mode`) | Setter | Triggermethode | Veld voor het geserialiseerde argument |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Voor `m_Mode` gebruikt Unity de volgende waarden uit `PersistentListenerMode`.

| Waarde | Naam | Bewerking |
| --- | --- | --- |
| 0 | EventDefined | De CCK gebruikt het generieke argumenttype van de gebeurtenis om de setter en triggermethode te kiezen. Geeft de gebeurtenis geen argument door, dan kiest de CCK de void-modus met `TriggerScriptEvent`. |
| 1 | Void | Bij een aanroep zonder argument volstaat `TriggerScriptEvent("MethodName")`. |
| 2 | Object | De CCK gebruikt `set__InternalEventObjectArg` en daarna `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Twee opeenvolgende aanroepen [#the-two-call-pattern]

Voor elke modus met een argument vervangt de buildprocessor de geserialiseerde aanroep door twee opeenvolgende aanroepen.

1. Sla het vaste argument of het argument van de gebeurtenis met de setter `set__InternalEventXxxArg(value)` op in de vervangende scriptinstantie.
2. Geef de aanroep met de triggermethode `TriggerScriptEventXxx("MethodName")` door aan de gastmodule, die het opgeslagen argument ophaalt en de methode aanroept.

De modus van de setter (2 tot en met 6) geeft aan welk type het oorspronkelijke argument heeft. Voor de triggermethode geldt altijd modus `5` (String), omdat die de methodenaam als geserialiseerd argument krijgt.

## Vaste argumenten en argumenten van de gebeurtenis [#hardcoded-vs-event-defined-arguments]

Een vast argument, bijvoorbeeld `42` in de Inspector bij een gebeurtenis met een int als argument, wordt samen met de opgeslagen aanroep geserialiseerd. In dat geval geldt `isHardcoded = true` en krijgt de setter de opgeslagen waarde.

Een argument van de gebeurtenis krijgt pas tijdens het uitvoeren een waarde, zoals de actuele waarde die `Slider.onValueChanged(float)` bij de aanroep doorgeeft. In dat geval geldt `isHardcoded = false` en zet de CCK het argumentveld van de setter tijdens de build op nul, waarna de runtime het bij de aanroep invult.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

Voor elke omgeleide aanroep vult de CCK hier `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"` in, de volledig gekwalificeerde naam van het hosttype voor de vervangende scriptinstantie. Met die naam kan Unity de methode tijdens het uitvoeren via reflectie vinden, hoewel het oorspronkelijke MonoScript niet meer bestaat.

## Verplicht attribuut `[ExternallyVisible]` [#externallyvisible-is-required]

Het attribuut `WasmScripting.ExternallyVisibleAttribute` stelt een methode beschikbaar voor aanroepen van buiten de WASM-module. De host kan een met `WasmScripting.ExternallyVisibleAttribute` gemarkeerde methode via `TriggerScriptEvent(methodName)` aanroepen. Sinds Preview.11-WASM is dat voor de host de enige manier om een methode bij naam aan te roepen.

Een methode die aan een opgeslagen UnityEvent-listener is gekoppeld, moet daarom `public` zijn en het attribuut `[ExternallyVisible]` hebben. Dat geldt onder meer voor koppelingen via Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, animatiegebeurtenissen en CVR Interactable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Methoden die het attribuut vereisen [#what-needs-the-attribute]

Het attribuut is vereist voor elke methode waarnaar een opgeslagen UnityEvent-listener verwijst, ook als de listener geen argument doorgeeft (`UnityEngine.UI.Button.onClick`). Dezelfde eis geldt voor methoden die de host bij naam aanroept, onder meer bij methodeaanroepen vanuit `CVRInteractable`, gebeurtenissen van `CVRPointer` die via `TriggerScriptEvent` worden doorgegeven en callbacks voor animatiegebeurtenissen.

### Methoden zonder verplicht attribuut [#what-doesnt]

Bij methoden uit de Unity-levenscyclus (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` en de groepen `OnTrigger*` en `OnCollision*`) is het attribuut niet nodig, omdat `WasmBuildProcessor.ScanForUnityEvents` ze herkent aan de namen in een enum. Voor spelgebeurtenissen (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) gebruikt `ScanForGameEvents` dezelfde aanpak. Die herkent ook `OnInstanceOwnerChange`, maar `Networking.GetInstanceOwner()` geeft in de huidige build geen echte speler terug. Gebruik de instantie-eigenaar daarom niet om te bepalen welke speler de toestand beheert. [Netwerkcommunicatie](networking.md#authority-patterns) beschrijft een aanpak die in deze build werkt.

Bij een abonnement via een delegate, zoals `Networking.OnReceiveMessage += HandleMessage`, is het attribuut evenmin nodig. De host roept de methode via de delegatepointer aan, zodat de dispatcher geen naam hoeft op te zoeken. Ook directe aanroepen tussen scriptinstanties in dezelfde VM (`other.RunMethod()`) hebben het attribuut niet nodig, omdat het gewone C#-aanroepen zijn die de hostgrens niet passeren.

### Gevolgen van een ontbrekend attribuut [#failure-mode]

Als het attribuut ontbreekt op een methode waarnaar een UnityEvent verwijst, verschijnt er geen foutmelding in de editor of tijdens de build. De CCK vervangt de listener nog steeds door `TriggerScriptEvent("YourMethod")`, maar in de dispatcher die de CCK-toolchain voor de gastmodule genereert, ontbreekt de naam van de methode. Daardoor doet de aanroep tijdens het uitvoeren niets en blijft een foutmelding uit. De knop lijkt in de Inspector correct gekoppeld, maar voert de methode nooit uit.

## Ondersteunde methodesignaturen [#supported-signatures]

De CCK kan een aanroep alleen omleiden als de methode hooguit één argument accepteert.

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

Unity ondersteunt zelf geen opgeslagen aanroepen naar methoden met meerdere argumenten. Roep zulke methoden daarom aan vanuit een afhandelingsfunctie die de payload in één argument verpakt.

## Omleiding tijdens de build [#integration-in-the-build-flow]

In `WasmBuildProcessor.BuildScripts` voert de buildprocessor drie stappen uit, waarvan de omleiding de laatste is.

1. Vervang `WasmBehaviour` door `WasmRuntimeBehaviour` en leg de koppeling tussen de oude en de nieuwe instantie-ID vast.
2. Laat met `RemapWasmBehaviourReferences(...)` alle geserialiseerde objectverwijzingen naar de oude scriptinstantie voortaan naar de vervangende instantie wijzen.
3. Doorzoek met `RewireUnityEvents(...)` elke Component recursief op `SerializedProperty`-vermeldingen van het type `PersistentCall` en leid de aanroepen die naar een vervangen instantie-ID verwijzen om volgens de tabel hierboven.

## Logregels in de Unity Console [#debug-logging]

De buildprocessor legt elke omleiding vast in logregels zoals de volgende.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Zoek na een CCK-build in de Unity Console naar de bijbehorende logregels als een opgeslagen aanroep niet lijkt te zijn omgeleid.

## Beperkingen van de omleiding [#what-to-avoid]

Dynamische listeners die via `UnityEvent.AddListener(lambda)` worden toegevoegd, zijn geen opgeslagen aanroepen. Ze bestaan alleen in de C#-runtime en hebben geen equivalent in de WASM-scriptinstantie. Stel daarom opgeslagen aanroepen in via de Inspector of stuur gebeurtenissen binnen de gastmodule zelf door. De CCK kan UI-aanroepen naar methoden met meerdere argumenten niet omleiden en ondersteunt evenmin argumenttypen die Unity niet kan serialiseren, zoals een zelfgedefinieerde struct. De tabel omvat alleen de vijf primitieve typen die Unity kan serialiseren, plus `Object`.

## Bron [#source]

| Type | Rol |
| --- | --- |
| `WasmBuildProcessor` | Leidt aanroepen om met `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget` en `RewireEventDefinedTarget`. De dictionary `RewireMap` koppelt elke modus aan de bijbehorende setter en triggermethode. |
| `WasmRuntimeBehaviour` | Bevat de setters `_InternalEventXxxArg` en de doorgeefmethoden `TriggerScriptEvent` en `TriggerScriptEvent{String,Int,Float,Bool,Object}`, die na de omleiding worden aangeroepen. |
| `WasmScripting.ExternallyVisibleAttribute` | Markeert methoden voor de dispatcher in de gastmodule. |

## Verwante onderwerpen [#related]

[Gebeurtenissen](events.md) vermeldt de Unity- en spelgebeurtenissen die de buildprocessor via een afzonderlijk mechanisme opspoort. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) beschrijft de exports `scripting_call_trigger_script_event*` die de omgeleide aanroepen ontvangen. De aanbevolen methodesignaturen voor scripts staan in [Ontwikkeling van WASM-scripts](authoring.md).
