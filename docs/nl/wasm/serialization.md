---
title: Serialisatie
description: "Welke WasmBehaviour-velden hun waarde uit de Inspector behouden en hoe attributen bepalen welke velden de serializer verwerkt."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Serialisatie zorgt ervoor dat een script begint met de waarden die in de Unity Inspector voor een `WasmBehaviour` zijn ingesteld. Het buildproces legt die beginwaarden vast, waarna de WASM-gastmodule ze deserialiseert zodra er een scriptinstantie wordt aangemaakt. Openbare velden van ondersteunde typen gaan standaard mee. Gebruik `[WasmSerialized]` voor privévelden of eigen klassen en `[NonWasmSerialized]` om een openbaar veld uit te sluiten.

## Standaardgedrag [#default-behavior]

Zonder attribuut serialiseert de serializer alleen openbare instantievelden met een type uit de tabel hieronder. Zo'n veld moet rechtstreeks bij een subklasse van `WasmBehaviour` horen of bereikbaar zijn via een reeks klassen die zelf voor serialisatie in aanmerking komen. De tabel is gebaseerd op het documentatiecommentaar bij `WasmSerializedAttribute`.

| Categorie | Typen |
| --- | --- |
| Primitieve C#-typen | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objecten | Subklassen van `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, assets) |
| Verzamelingen | `T[]`, `IList<T>` en `IDictionary<K,V>`, mits `T`/`K`/`V` zelf serialiseerbaar zijn |

Unity-structs (`Vector3`, `Quaternion`, `Color`, `Bounds`, enzovoort) doorlopen dezelfde verwerking als andere Unity-typen, mits er een WASM-binding voor bestaat. Voor de gangbare structs is zo'n binding beschikbaar.

## Serialisatieattributen [#the-attributes]

De naamruimte `WasmScripting` bevat beide attributen onder de namen `WasmScripting.WasmSerializedAttribute` en `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` op een veld [#wasmserialized-on-a-field]

Een veld hoeft met dit attribuut niet openbaar te zijn om mee te gaan in de serialisatie.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` op een klasse [#wasmserialized-on-a-class]

Plaats het attribuut op een eigen klasse die geen Unity-type is als de velden ervan geserialiseerd moeten worden. Zonder het attribuut bereikt de serializer via de verwijzing wel het object, maar slaat hij de velden ervan over.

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

### `[NonWasmSerialized]` op een openbaar veld [#nonwasmserialized-on-a-public-field]

Gebruik het attribuut om tijdelijke gegevens van de interface of voor foutopsporing uit te sluiten van serialisatie.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Serialisatie en herstel van veldwaarden [#when-serialization-happens]

1. Tijdens de build roept `WasmBuildProcessor.BuildScripts` de methode `WasmSerializer.SerializeBehaviour(component, eventContext)` aan voor elke `WasmBehaviour` in de scène. De methode legt de waarden uit de Inspector vast in een `WasmSerializedObject`, bestaande uit `references[]` en een blob. Het buildproces bewaart dat object op de vervangende component in `WasmRuntimeBehaviour.serializationData`.
2. Bij het opzetten van de VM krijgt elke scriptinstantie een WASM-handle via `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)`. Daarna kopieert `MarshalSerializedObject(vmData)` de geserialiseerde blob naar het gastgeheugen en geeft het een pointer terug. Via `_deserializeInstance(handle, ptr)` gebruikt de gastmodule die pointer om de veldwaarden te herstellen.

Ook `references[]`, de array met verwijzingen naar Unity-objecten, gaat mee met de blob, zodat velden met verwijzingen naar GameObjects en Components na de build bruikbaar blijven tijdens het uitvoeren.

## Gegevens buiten de serialisatie [#what-does-not-survive-serialization]

| Gegevens | Gedrag |
| --- | --- |
| Velden met een niet-ondersteund type en zonder `[WasmSerialized]` | Hebben na deserialisatie altijd de waarde null. |
| Lokale variabelen in methoden | Bestaan alleen tijdens het uitvoeren van de methode. |
| Statische velden | Maken deel uit van de globale toestand van de gastmodule. Scriptinstanties binnen dezelfde VM delen die velden. Bij een herstart van de VM gaan de waarden verloren. |
| Delegates, functiepointers en ruwe native pointers | Gaan niet mee in de serialisatie. |

## UnityEvents [#unityevents]

Tijdens de build worden in de Unity Inspector opgeslagen aanroepen, bijvoorbeeld op `Button.onClick`, omgeleid naar `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. De geserialiseerde waarden in `m_Arguments`/`m_Mode` blijven behouden, aangezien alleen het doel van de aanroep wijzigt. De pagina [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) beschrijft hoe dit werkt.

## Markerinterface [#interface]

De serializer bepaalt aan de hand van de markerinterface `IWasmSerialized` welke typen in aanmerking komen. Dat geldt voor zowel `WasmScripting.IWasmSerialized` als `IWasmSerialized`. De klasse `WasmBehaviour` implementeert de interface impliciet.

## Attribuutkeuze per gegevenstype [#practical-guidance]

| Gegevens | Veld of attribuut |
| --- | --- |
| Waarden die zichtbaar moeten zijn in de Inspector | Gebruik een openbaar veld, zodat de waarde behouden blijft en eenvoudig te bewerken is. |
| Privévelden waarvan de waarde tussen speelsessies behouden moet blijven | Gebruik `[WasmSerialized]`. |
| Caches of interfacegegevens die het script in `Start` of `OnEnable` opnieuw opbouwt | Gebruik `[NonWasmSerialized]` op een openbaar veld of laat het veld privé zonder `[WasmSerialized]`. |
| Eigen gegevenstypen | Voeg `[WasmSerialized]` toe aan de klasse. Voor de velden gelden de gewone regels voor zichtbaarheid en attributen. |

## Verwante onderwerpen [#related]

[Ontwikkeling van WASM-scripts](authoring.md) laat zien waar de attributen in het ontwikkelproces van pas komen. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) beschrijft hoe de aanroep van `_deserializeInstance` verloopt. Raadpleeg in [Gebeurtenissen](events.md) de callbacks `OnBeforeSerialize` en `OnAfterDeserialize` om gegevens vóór serialisatie of na deserialisatie aan te passen.
