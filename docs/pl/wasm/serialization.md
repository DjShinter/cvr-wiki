---
title: Serializacja
description: "Które pola WasmBehaviour przekazują wartości z panelu Inspector do działającego skryptu i jak uwzględniać lub pomijać pola za pomocą atrybutów."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Wartości ustawione na komponencie `WasmBehaviour` w panelu Inspector trafiają do skryptu dzięki serializacji. Podczas kompilacji mechanizm serializacji zapisuje wartości początkowe, a moduł WASM odtwarza je przy tworzeniu instancji komponentu. Domyślnie zapisują się publiczne pola obsługiwanych typów. Dodaj `[WasmSerialized]`, aby uwzględnić pola prywatne lub własne klasy, a `[NonWasmSerialized]`, aby pominąć pole publiczne.

## Zachowanie domyślne

Bez atrybutu pole podlega serializacji, jeśli spełnia oba warunki. Musi być publicznym polem instancji klasy pochodnej `WasmBehaviour` (lub należeć do łańcucha klas, które same podlegają serializacji) i mieć jeden z typów wymienionych w tabeli. Lista pochodzi z komentarza dokumentacyjnego `WasmSerializedAttribute`.

| Kategoria | Typy |
| --- | --- |
| Typy proste C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Obiekty Unity | Klasy pochodne `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, zasoby) |
| Kontenery | `T[]`, `IList<T>`, `IDictionary<K,V>`, jeśli typy `T`/`K`/`V` też podlegają serializacji |

Struktury Unity (`Vector3`, `Quaternion`, `Color`, `Bounds` i inne) korzystają z obsługi typów Unity, o ile dany typ jest dostępny przez powiązania WASM. Standardowe struktury są dostępne.

## Atrybuty

Oba atrybuty należą do przestrzeni nazw `WasmScripting`. Ich pełne nazwy to `WasmScripting.WasmSerializedAttribute` i `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` na polu

Dodaj ten atrybut do pola niepublicznego, aby uwzględnić je w serializacji.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` na klasie

Jeśli chcesz serializować pola własnej klasy spoza Unity, dodaj atrybut do samej klasy. Bez niego mechanizm serializacji dotrze do odwołania, ale pominie zawartość obiektu.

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

### `[NonWasmSerialized]` na polu publicznym

Użyj tego atrybutu, aby pominąć tymczasowy stan interfejsu lub dane do debugowania.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Kiedy odbywa się serializacja

1. Przy kompilacji `WasmBuildProcessor.BuildScripts` wywołuje `WasmSerializer.SerializeBehaviour(component, eventContext)` dla każdego `WasmBehaviour` w scenie. Zapisuje wartości z panelu Inspector jako `WasmSerializedObject` (`references[]` i blok danych binarnych). Wynik trafia do `WasmRuntimeBehaviour.serializationData` w komponencie zastępczym.
2. Podczas działania, przy inicjalizacji maszyny wirtualnej, `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` przypisuje każdemu komponentowi uchwyt WASM. Następnie `MarshalSerializedObject(vmData)` kopiuje zserializowany blok danych do pamięci modułu WASM i zwraca wskaźnik. Wywołanie `_deserializeInstance(handle, ptr)` zleca modułowi odtworzenie wartości pól z tych danych.

Zapis obejmuje też `references[]`, tablicę odwołań do obiektów Unity. Dzięki temu pola typu GameObject i Component zachowują odwołania po kompilacji i podczas działania skryptu.

## Czego serializacja nie zachowuje

| Dane | Powód |
| --- | --- |
| Pola typów spoza listy obsługiwanych typów bez `[WasmSerialized]` | Po deserializacji zawsze mają wartość null. |
| Zmienne lokalne w metodach | Istnieją tylko w trakcie działania skryptu. |
| Pola statyczne | Należą do globalnego stanu modułu WASM. Są wspólne dla komponentów i znikają po ponownym uruchomieniu maszyny wirtualnej. |
| Delegaty, wskaźniki funkcji i surowe wskaźniki natywne | Mechanizm serializacji ich nie przenosi. |

## UnityEvents

Trwałe wywołania dodane w panelu Inspector (na przykład w `Button.onClick`) są podczas kompilacji przekierowywane do `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Zserializowany stan `m_Arguments`/`m_Mode` pozostaje bez zmian, a zmienia się tylko cel wywołania. Szczegóły znajdziesz na stronie [Przekierowywanie zdarzeń Unity](unity-events-rewiring.md).

## Interfejs

Mechanizm serializacji rozpoznaje obsługiwane obiekty po interfejsie znacznikowym `IWasmSerialized` (w obu postaciach, `WasmScripting.IWasmSerialized` i `IWasmSerialized`). `WasmBehaviour` implementuje go niejawnie.

## W praktyce

| Dane | Co zrobić |
| --- | --- |
| Dane, które chcesz pokazać w panelu Inspector | Użyj pola publicznego, aby móc je wygodnie edytować i zachować jego wartość. |
| Prywatne dane pomocnicze, które chcesz zachować między sesjami gry | Użyj `[WasmSerialized]`. |
| Pamięć podręczna lub stan interfejsu odtwarzany w `Start` lub `OnEnable` | Użyj `[NonWasmSerialized]` na polu publicznym albo zostaw pole prywatne bez `[WasmSerialized]`. |
| Własne typy danych | Oznacz klasę atrybutem `[WasmSerialized]`. Pola nadal podlegają zwykłym regułom widoczności i atrybutów. |

## Zobacz też

Strona [Tworzenie skryptów](authoring.md) pokazuje, kiedy używa się tych atrybutów, a [Cykl życia skryptu](runtime-lifecycle.md) opisuje przebieg wywołania `_deserializeInstance`. Jeśli chcesz przekształcić dane przy zapisie lub odczycie, na stronie [Zdarzenia](events.md) znajdziesz `OnBeforeSerialize` / `OnAfterDeserialize`.
