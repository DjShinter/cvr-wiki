---
title: Serialisatie
description: "Welke velden van een WasmBehaviour hun waarden uit de Inspector doorgeven aan het draaiende script en hoe je velden met attributen opneemt of overslaat."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Via serialisatie komen de waarden die je in de Unity Inspector voor een `WasmBehaviour` instelt in je script terecht. Bij de build worden die beginwaarden vastgelegd. Zodra de gastmodule een instantie van de behaviour maakt, deserialiseert ze die waarden. Openbare velden van ondersteunde typen worden standaard opgenomen. Voeg `[WasmSerialized]` toe om privévelden of eigen klassen op te nemen en gebruik `[NonWasmSerialized]` om een openbaar veld over te slaan.

## Standaardgedrag

Zonder attribuut wordt een veld alleen geserialiseerd als het aan twee voorwaarden voldoet. Het moet een openbaar instantieveld zijn op een subklasse van `WasmBehaviour` of op een reeks geneste klassen die zelf voor serialisatie in aanmerking komen. Daarnaast moet het veld een van de ondersteunde typen hieronder hebben. De lijst komt uit het documentatiecommentaar bij `WasmSerializedAttribute`.

| Categorie | Typen |
| --- | --- |
| Primitieve C#-typen | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objecten | Subklassen van `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, assets) |
| Verzamelingen | `T[]`, `IList<T>`, `IDictionary<K,V>`, waarbij `T`/`K`/`V` zelf serialiseerbaar zijn |

Unity-structs (`Vector3`, `Quaternion`, `Color`, `Bounds`, ...) worden via de verwerking van Unity-typen ondersteund als er een WASM-binding voor het type bestaat. Voor de gebruikelijke structs is die er.

## De attributen

Beide attributen staan in de naamruimte `WasmScripting` als `WasmScripting.WasmSerializedAttribute` en `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` op een veld

Met dit attribuut neem je een niet-openbaar veld op in de serialisatie.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` op een klasse

Wil je de velden van een eigen klasse (geen Unity-type) serialiseren, zet het attribuut dan op de klasse zelf. Zonder het attribuut komt de serializer wel bij de verwijzing naar het object, maar slaat hij de inhoud ervan over.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### `[NonWasmSerialized]` op een openbaar veld

Gebruik dit attribuut om tijdelijke UI-gegevens of debuggegevens buiten de serialisatie te houden.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Wanneer serialisatie plaatsvindt

1. Tijdens de build roept `WasmBuildProcessor.BuildScripts` de methode `WasmSerializer.SerializeBehaviour(component, eventContext)` aan voor elke `WasmBehaviour` in de scène. Die aanroep legt de waarden uit de Inspector vast als een `WasmSerializedObject` (`references[]` plus een blob). Het resultaat komt in `WasmRuntimeBehaviour.serializationData` op de vervangende component te staan.
2. Bij het opzetten van de VM krijgt elke behaviour een WASM-handle via `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)`. Vervolgens kopieert `MarshalSerializedObject(vmData)` de geserialiseerde blob naar het gastgeheugen en geeft een pointer terug. Met `_deserializeInstance(handle, ptr)` vraagt de VM aan de gastmodule om de veldwaarden uit die gegevens te herstellen.

De blob bevat ook `references[]`, een array met verwijzingen naar Unity-objecten. Daardoor blijven velden met GameObject- en Component-verwijzingen vanaf de build tot tijdens het uitvoeren bruikbaar.

## Wat bij serialisatie verloren gaat

| Wat | Waarom |
| --- | --- |
| Velden van typen buiten de lijst met ondersteunde typen, zonder `[WasmSerialized]` | Na deserialisatie altijd null. |
| Lokale variabelen in methoden | Ze bestaan alleen terwijl de methode draait. |
| Statische velden | Ze horen bij de globale toestand van de gastmodule. Behaviours delen die toestand, en bij een herstart van de VM gaat die verloren. |
| Delegates, functiepointers en ruwe native pointers | De serializer neemt ze niet mee. |

## UnityEvents

Opgeslagen aanroepen die je in de Unity Inspector toevoegt, bijvoorbeeld op `Button.onClick`, worden tijdens de build omgeleid naar `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. De oorspronkelijke geserialiseerde toestand in `m_Arguments`/`m_Mode` blijft behouden. Alleen het doel van de aanroep verandert. In [Unity-gebeurtenissen omleiden](unity-events-rewiring.md) lees je hoe dit werkt.

## Interface

Aan de markerinterface `IWasmSerialized` (zowel `WasmScripting.IWasmSerialized` als `IWasmSerialized`) herkent de serializer wat in aanmerking komt. `WasmBehaviour` implementeert die interface impliciet.

## Praktische tips

| Gegevens | Wat je doet |
| --- | --- |
| Alles wat je in de Inspector wilt tonen | Gebruik een openbaar veld. De waarde blijft behouden en je kunt die makkelijk bewerken. |
| Privévelden waarvan je de ingestelde waarde tussen speelsessies wilt behouden | `[WasmSerialized]`. |
| Caches of UI-gegevens die je in `Start` of `OnEnable` opnieuw opbouwt | Zet `[NonWasmSerialized]` op een openbaar veld of houd het veld privé zonder `[WasmSerialized]`. |
| Eigen gegevenstypen | Zet `[WasmSerialized]` op de klasse. Voor de velden gelden de gebruikelijke regels voor zichtbaarheid en attributen. |

## Zie ook

[Een WASM-script schrijven](authoring.md) laat zien waar je deze attributen in de gebruikelijke werkwijze inzet. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) volgt de aanroep van `_deserializeInstance`. Wil je gegevens bij het serialiseren of deserialiseren aanpassen, bekijk dan de callbacks `OnBeforeSerialize` / `OnAfterDeserialize` in [Gebeurtenissen](events.md).
