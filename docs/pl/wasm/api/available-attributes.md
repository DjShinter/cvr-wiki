---
title: Atrybuty C# w skryptach WASM
description: Atrybuty C# sterujące serializacją i wywołaniami UnityEvent w skryptach WASM dla ChilloutVR oraz atrybuty Unity pomijane przez środowisko uruchomieniowe.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

W przestrzeni nazw `WasmScripting` CVR udostępnia cztery własne atrybuty. Trzy z nich, `[WasmSerialized]`, `[NonWasmSerialized]` i `[ExternallyVisible]`, określają, jakie dane trafią do modułu podczas serializacji i które metody host będzie mógł wywołać po nazwie. Czwarty, `[WasmRuntimeInitializeOnLoadMethod]`, zadeklarowano z myślą o późniejszej implementacji. Atrybuty Unity nadal wpływają na panel Inspector w edytorze, lecz środowisko uruchomieniowe CVR w ogóle ich nie odczytuje. Wersja CCK 4.0.3-Preview.2-WASM nie wprowadza tu zmian.

## Atrybuty CVR [#cvr-attributes]

CCK definiuje te atrybuty w przestrzeni nazw `WasmScripting` w bibliotece Assembly-CSharp.dll, a gra zawiera ich odpowiedniki we własnej przestrzeni nazw `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Atrybut | Zastosowanie | Działanie |
| --- | --- | --- |
| `[WasmSerialized]` | pole, klasa | Włącza pole prywatne do serializacji, a po dodaniu do klasy umożliwia serializację pól tego typu. |
| `[NonWasmSerialized]` | pole | Wyłącza pole publiczne z serializacji. |
| `[ExternallyVisible]` | metoda | Umożliwia hostowi wywołanie metody po nazwie w ramach UnityEvent lub zdarzenia skryptu. |
| `[WasmRuntimeInitializeOnLoadMethod]` | bez ograniczeń | Na razie istnieje tylko deklaracja atrybutu z adnotacją TODO. Żaden kod go nie odczytuje. |

### `[WasmSerialized]` [#wasmserialized]

Atrybut zdefiniowano w `WasmScripting.allow`. Jak podaje komentarz do definicji, serializacja domyślnie obejmuje podstawowe typy C# (`int`, `bool`, `string`, ...), obiekty Unity, tablice, `IList` i `IDictionary`. Jeśli typem pola jest własna klasa bez atrybutu `[WasmSerialized]`, serializator pomija całe pole, więc wartość ustawiona w panelu Inspector nie trafia do modułu.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

Podczas budowania serializator (`WasmScripting.Serialization.WasmSerializer`) zapisuje wartości z każdego komponentu skryptu w odpowiadającym mu komponencie `WasmRuntimeBehaviour`. Szczegóły opisuje strona [Serializacja](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

Ten atrybut również zdefiniowano w `WasmScripting.allow`. Dodaj go do pola publicznego, jeśli jego wartość ma pozostać poza modułem, na przykład gdy przechowuje stan potrzebny do debugowania lub używany wyłącznie w edytorze.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

Atrybut `WasmScripting.ExternallyVisibleAttribute` ma deklarację `[AttributeUsage(AttributeTargets.Method)]`, która ogranicza jego użycie do metod.

Atrybut jest wymagany przy każdej metodzie, którą host wywołuje po nazwie. Obejmuje to metody trwale przypisane do UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, zdarzenia animacji) oraz metody obsługujące zdarzenia skryptu wyzwalane przez hosta po nazwie. Procesor budowania przepina wywołanie także bez atrybutu, ale w module brakuje wtedy wpisu odpowiadającego nazwie metody, więc wywołanie nie ma skutku. Przycisk wygląda w panelu Inspector na poprawnie skonfigurowany, choć po kliknięciu nie uruchamia przypisanej metody.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Atrybutu nie wymagają metody cyklu życia i fizyki Unity (`Start`, `Update`, `OnTriggerEnter`, ...), zdarzenia gry CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), subskrypcje delegatów, takich jak `Networking.OnReceiveMessage`, ani bezpośrednie wywołania między własnymi komponentami skryptów. Więcej informacji zawiera strona [Przepinanie wywołań zdarzeń Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` to na razie deklaracja klasy opatrzona adnotacją TODO. CCK pomija ten atrybut podczas budowania, a gra nie odczytuje go podczas działania, więc oznaczenie nim metody nigdy nie spowoduje jej wywołania.

## Atrybuty Unity [#unity-attributes]

| Atrybut | Działanie w skryptach WASM |
| --- | --- |
| `[SerializeField]` | Udostępnia pole prywatne w panelu Inspector. Aby jego wartość trafiła do modułu, dodaj również `[WasmSerialized]`, ponieważ domyślnie serializacja obejmuje tylko pola publiczne. |
| `[Serializable]` | Umożliwia edycję pól własnej klasy w panelu Inspector. Aby zapisać te wartości w module, zastosuj również `[WasmSerialized]`. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Określają wygląd panelu Inspector podczas pracy nad komponentem `WasmBehaviour` i działają wyłącznie w edytorze. |
| `[ContextMenu]` | Działa wyłącznie w edytorze, więc w CVR nie uruchamia metody. |
| `[DefaultExecutionOrder]` | Nie wpływa na moment uruchomienia maszyny wirtualnej względem systemów Unity ani CVR. Host przekazuje każde zdarzenie `Update`, `LateUpdate` i `FixedUpdate` w jednym wywołaniu na maszynę wirtualną, wraz z uchwytami wszystkich aktywnych komponentów skryptów. Ich kolejność ustala środowisko uruchomieniowe modułu, którego kodu nie ma w źródłach referencyjnych, więc nie należy na tej kolejności polegać. |
| `[RuntimeInitializeOnLoadMethod]` | Środowisko uruchomieniowe WASM pomija ten atrybut Unity przy wywoływaniu metod. |
| `[DllImport]` | Moduł może korzystać wyłącznie z importów zdefiniowanych przez linker CVR, dlatego ten atrybut nie działa. |
| `[Preserve]` | Nie wpływa na usuwanie nieużywanego kodu przez NativeAOT w skryptach WASM. |

## Powiązane materiały [#related]

Strona [Pisanie skryptu WASM](../authoring.md) pokazuje, na którym etapie pracy przydają się poszczególne atrybuty. [Serializacja](../serialization.md) wyjaśnia, jakie dane trafiają do modułu i jak są zapisywane, a [Przepinanie wywołań zdarzeń Unity](../unity-events-rewiring.md) opisuje, dlaczego atrybut `[ExternallyVisible]` jest wymagany.
