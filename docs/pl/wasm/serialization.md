---
title: Serializacja
description: "Przenoszenie wartości pól WasmBehaviour z panelu Inspector do działającego skryptu oraz wybór pól do serializacji za pomocą atrybutów."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Serializacja przenosi wartości ustawione w panelu Inspector dla komponentu `WasmBehaviour` do działającego skryptu. Podczas budowania serializator utrwala wartości początkowe, a gdy powstaje instancja komponentu skryptu, moduł WASM odtwarza je przez deserializację. Domyślnie serializator uwzględnia publiczne pola obsługiwanych typów. Atrybut `[WasmSerialized]` pozwala objąć serializacją również pola prywatne lub własne klasy, natomiast `[NonWasmSerialized]` wyłącza z niej pole publiczne.

## Domyślne reguły serializacji [#default-behavior]

Pole bez atrybutu podlega serializacji, jeśli jest publicznym polem instancji klasy dziedziczącej po `WasmBehaviour` (lub należy do łańcucha klas, które same podlegają serializacji), a jego typ spełnia warunki z poniższej tabeli. Wykaz pochodzi z komentarza dokumentacyjnego atrybutu `WasmSerializedAttribute`.

| Kategoria | Typy |
| --- | --- |
| Typy podstawowe C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Obiekty Unity | Typy dziedziczące po `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject` i zasoby) |
| Kolekcje | `T[]`, `IList<T>` i `IDictionary<K,V>`, o ile odpowiednie typy `T`, `K` i `V` również można serializować |

Serializator przetwarza struktury Unity, takie jak `Vector3`, `Quaternion`, `Color` i `Bounds`, tak jak pozostałe typy Unity, o ile mają powiązania WASM. Standardowe struktury mają takie powiązania.

## Atrybuty [#the-attributes]

W przestrzeni nazw `WasmScripting` zdefiniowano oba atrybuty, `WasmScripting.WasmSerializedAttribute` i `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` na polu [#wasmserialized-on-a-field]

Pole niepubliczne z tym atrybutem również podlega serializacji.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` na klasie [#wasmserialized-on-a-class]

Aby objąć serializacją pola własnej klasy spoza Unity, dodaj atrybut do definicji klasy. Bez tego atrybutu serializator odczytuje odwołanie do obiektu, ale pomija wszystkie jego pola.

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

### `[NonWasmSerialized]` na polu publicznym [#nonwasmserialized-on-a-public-field]

Ten atrybut pozwala pominąć w serializacji tymczasowy stan interfejsu lub dane używane do debugowania.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Serializacja podczas budowania i odtwarzanie danych w grze [#when-serialization-happens]

1. Podczas budowania `WasmBuildProcessor.BuildScripts` wywołuje `WasmSerializer.SerializeBehaviour(component, eventContext)` dla każdego komponentu `WasmBehaviour` w scenie. Serializator zapisuje wartości z panelu Inspector w obiekcie `WasmSerializedObject`, który zawiera `references[]` i blok danych binarnych, po czym wynik trafia do pola `WasmRuntimeBehaviour.serializationData` w komponencie zastępującym oryginał.
2. Gdy gra inicjalizuje maszynę wirtualną, wywołanie `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` nadaje każdemu komponentowi uchwyt WASM. Następnie `MarshalSerializedObject(vmData)` kopiuje blok danych binarnych do pamięci modułu WASM i zwraca wskaźnik, dzięki któremu przy wywołaniu `_deserializeInstance(handle, ptr)` moduł może odtworzyć wartości pól z zapisanych danych.

Dane obejmują również tablicę `references[]` z odwołaniami do obiektów Unity, więc pola typu GameObject i Component wskazują te obiekty także w działającym skrypcie.

## Dane pomijane w serializacji [#what-does-not-survive-serialization]

| Dane | Zachowanie |
| --- | --- |
| Pola nieobsługiwanych typów bez atrybutu `[WasmSerialized]` | Deserializacja zawsze pozostawia w nich wartość null. |
| Zmienne lokalne metod | Istnieją wyłącznie podczas działania skryptu. |
| Pola statyczne | Należą do stanu globalnego modułu WASM, więc komponenty skryptu współdzielą ich wartości do chwili ponownego uruchomienia maszyny wirtualnej. |
| Delegaty, wskaźniki do funkcji i surowe wskaźniki natywne | Serializator pomija te wartości. |

## Trwałe wywołania UnityEvent [#unityevents]

Podczas budowania CCK przepina trwałe wywołania dodane w panelu Inspector, na przykład w `Button.onClick`, ustawiając `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` jako ich nowy cel. CCK zmienia wyłącznie cel, więc zapisany stan pól `m_Arguments` i `m_Mode` zostaje zachowany. Mechanizm opisano na stronie [Przepinanie wywołań zdarzeń Unity](unity-events-rewiring.md).

## Interfejs znacznikowy [#interface]

Serializator rozpoznaje obiekty podlegające serializacji po interfejsie znacznikowym `IWasmSerialized`, zarówno w postaci `WasmScripting.IWasmSerialized`, jak i `IWasmSerialized`. Klasa `WasmBehaviour` implementuje ten interfejs niejawnie.

## Dobór pól i atrybutów [#practical-guidance]

| Dane | Zalecana deklaracja |
| --- | --- |
| Dane przeznaczone do wyświetlania w panelu Inspector | Zadeklaruj pole publiczne, aby można było je wygodnie edytować i zachować jego wartość. |
| Prywatne dane pomocnicze wymagające zachowania między sesjami gry | Oznacz pole atrybutem `[WasmSerialized]`. |
| Dane w pamięci podręcznej lub stan interfejsu odtwarzane w `Start` lub `OnEnable` | Dodaj `[NonWasmSerialized]` do pola publicznego albo pozostaw pole prywatne bez atrybutu `[WasmSerialized]`. |
| Własne typy danych | Dodaj atrybut `[WasmSerialized]` do klasy. O serializacji jej pól nadal decydują zwykłe reguły dotyczące widoczności i atrybutów. |

## Powiązana dokumentacja [#related]

Zastosowanie atrybutów w procesie pracy opisuje rozdział [Tworzenie skryptów](authoring.md), a przebieg wywołania `_deserializeInstance` przedstawia strona [Cykl życia skryptu WASM](runtime-lifecycle.md). Do przekształcania danych przy zapisie lub odczycie służą funkcje `OnBeforeSerialize` i `OnAfterDeserialize`, opisane na stronie [Zdarzenia](events.md).
