---
title: Omkoppling av Unity-händelser
description: Så kopplar CCK om beständiga lyssnare i Unity vid bygget så att knappar, kryssrutor och reglage kan anropa metoder på WASM-skriptkomponenter.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

När du kopplar en knapp till ett skript i Inspector lagrar Unitys `UnityEvent` kopplingen som ett beständigt anrop. Samma mekanism används av bland annat `Button.onClick`, `Slider.onValueChanged` och utlösare i CCK. Ett beständigt anrop består av serialiserade data som pekar på ett visst `Object` och anger metodens namn. Eftersom CCK ersätter varje `WasmBehaviour` vid bygget kopplar det också om alla beständiga anrop som riktar sig till en sådan komponent. Anropet får den nya `WasmRuntimeBehaviour` som mål och använder någon av ett fåtal förmedlingsmetoder för att anropa metoden i WASM efter namn.

## Hur anropen kopplas om

Omkopplingen styrs av `WasmBuildProcessor.RewireMap`.

| Ursprunglig argumenttyp (`m_Mode`) | Sättmetod | Utlösarmetod | Serialiserat argumentfält |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Värdena i `m_Mode` kommer från Unitys `PersistentListenerMode`.

| Värde | Namn | Åtgärd |
| --- | --- | --- |
| 0 | EventDefined | Använder händelsens generiska argumenttyp. Anropet ersätts med motsvarande par av sättmetod och utlösarmetod. Om argument saknas används `TriggerScriptEvent` utan händelseargument. |
| 1 | Void | Inget argument. Anropet ersätts med ett enda anrop till `TriggerScriptEvent("MethodName")`. |
| 2 | Object | Ersätts med `set__InternalEventObjectArg` + `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Två anrop i följd

I alla lägen där händelsen har ett argument delar byggprocessorn upp det serialiserade anropet i två anrop som körs i följd.

1. Sättmetoden `set__InternalEventXxxArg(value)` lagrar argumentet på skriptkomponenten som används vid körtid. Värdet är antingen hårdkodat eller hämtat från händelsen.
2. Utlösarmetoden `TriggerScriptEventXxx("MethodName")` skickar anropet till modulen, som hämtar det lagrade argumentet och anropar metoden.

Sättmetodens läge anger argumentets ursprungliga typ (2 till 6). Utlösarmetoden använder alltid läge `5` (String) eftersom dess serialiserade argument är metodnamnet.

## Hårdkodade argument och argument från händelsen

Ett hårdkodat argument lagras i det serialiserade beständiga anropet, till exempel när du skriver `42` i Inspector för en händelse som tar ett heltal. Då är `isHardcoded = true` och sättmetoden får det värde du angav.

Ett argument från händelsen kommer med anropet vid körtid, till exempel det aktuella värde som `Slider.onValueChanged(float)` skickar. Då är `isHardcoded = false`. Sättmetodens argumentfält nollställs vid bygget och fylls i vid körtid.

## `m_TargetAssemblyTypeName`

Varje omkopplat anrop får värdet `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"` här. Det är det fullständiga namnet på skriptkomponentens typ på värdsidan. Unity använder namnet för att hitta metoden med reflektion vid körtid, när den ursprungliga MonoScript-resursen inte längre finns kvar.

## `[ExternallyVisible]` krävs

Attributet `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) gör att värden kan anropa metoden utifrån via `TriggerScriptEvent(methodName)`. Sedan Preview.11-WASM är det den enda vägen för värden att anropa en metod efter namn.

Varje metod du kopplar till en beständig UnityEvent-lyssnare måste därför vara `public` och ha attributet `[ExternallyVisible]`. Det gäller bland annat Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, animationshändelser och CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### När attributet behövs

Alla metoder som en beständig UnityEvent-lyssnare hänvisar till behöver attributet, även om lyssnaren saknar argument (`UnityEngine.UI.Button.onClick`). Det gäller också när värden anropar en metod efter namn, till exempel vid metodanrop från `CVRInteractable`, händelser från `CVRPointer` som går via `TriggerScriptEvent` och återanrop från animationshändelser.

### När attributet kan utelämnas

Unitys livscykelmetoder (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` och metoderna i grupperna `OnTrigger*` och `OnCollision*`) behöver inget attribut. `WasmBuildProcessor.ScanForUnityEvents` hittar dem genom att jämföra metodnamnen med namnen i en uppräkningstyp. Spelhändelser som `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged` hittas på samma sätt av `ScanForGameEvents`. Samma sökning hittar även `OnInstanceOwnerChange`. I det aktuella spelbygget ger `Networking.GetInstanceOwner()` ingen riktig spelare. Följ mönstret i [Nätverk](networking.md#authority-patterns) för att avgöra vem som har skrivrätt.

Prenumerationer via delegater, till exempel `Networking.OnReceiveMessage += HandleMessage`, behöver heller inget attribut. Värden går direkt via delegatens pekare och behöver aldrig slå upp metodnamnet. Detsamma gäller direkta anrop mellan skriptkomponenter i samma VM (`other.RunMethod()`), som är vanliga C#-anrop inom modulen.

### Vad som händer om attributet saknas

Om du utelämnar attributet på en metod som ett UnityEvent pekar på får du inget felmeddelande i redigeraren eller vid bygget. CCK ersätter ändå lyssnaren med `TriggerScriptEvent("YourMethod")`. Koden som CCK:s verktygskedja genererar för att vidarebefordra anrop i modulen saknar då en post för metodnamnet, så vid körtid händer ingenting och inget fel visas. Knappen ser ut att vara kopplad i Inspector, men din kod körs aldrig.

## Signaturer som stöds

CCK kan koppla om anrop till metoder med högst ett argument.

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

Unitys beständiga anrop kan bara rikta sig till metoder med högst ett argument. Om metoden tar flera argument, anropa den från en händelsehanterare som tar emot värdena samlade i ett argument.

## Omkopplingen i byggprocessen

I `WasmBuildProcessor.BuildScripts` sker omkopplingen sist i en följd av tre steg.

1. Ersätt `WasmBehaviour` med `WasmRuntimeBehaviour` och spara kopplingen mellan gamla och nya instans-ID:n.
2. Kör `RemapWasmBehaviourReferences(...)` så att varje serialiserad objektreferens till den gamla skriptkomponenten pekar på den nya.
3. Kör `RewireUnityEvents(...)` för att rekursivt söka igenom varje Component efter `SerializedProperty`-poster av typen `PersistentCall`. Koppla om de anrop som pekar på ett ersatt instans-ID enligt tabellen ovan.

## Loggar för felsökning

Byggprocessorn loggar varje omkoppling. Så här kan raderna se ut.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Om du misstänker att ett beständigt anrop aldrig kopplades om, leta efter raderna för det anropet i Unity Console efter ett CCK-bygge.

## Vad du bör undvika

Dynamiska lyssnare som du lägger till med `UnityEvent.AddListener(lambda)` är tillfälliga och finns bara i C#:s körmiljö. Motsvarigheten saknas i WASM-skriptkomponenten vid körtid. Lägg upp beständiga anrop i Inspector eller skriv egen kod som skickar händelser inom modulen. CCK kan bara koppla om anrop från gränssnittet om metoden har högst ett argument. Tabellen omfattar de fem grundtyper Unity kan serialisera och `Object`. Argument som Unity inte kan serialisera, till exempel en egen struktur, går därför inte att koppla om.

## Källa

| Typ | Roll |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` och uppslagstabellen `RewireMap`, som kopplar varje läge till rätt par av sättmetod och utlösarmetod. |
| `WasmRuntimeBehaviour` | Sättmetoderna `_InternalEventXxxArg` och förmedlingsmetoderna `TriggerScriptEvent` / `TriggerScriptEvent{String,Int,Float,Bool,Object}` som de omkopplade anropen pekar på. |
| `WasmScripting.ExternallyVisibleAttribute` | Attributet som modulens kod för att vidarebefordra anrop letar efter. |

## Relaterat

I [Händelser](events.md) finns Unity- och spelhändelserna som byggprocessorn letar efter med en separat mekanism. [Modulens livscykel](runtime-lifecycle.md) beskriver exporterna `scripting_call_trigger_script_event*` som tar emot anropen. I [Arbeta med skript](authoring.md) hittar du rekommenderade metodsignaturer för skriptkomponenten.
