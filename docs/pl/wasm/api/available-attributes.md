---
title: Dostępne atrybuty
description: Atrybuty C# używane w skryptach WASM ChilloutVR do serializacji i wywołań UnityEvent oraz atrybuty Unity pomijane podczas działania skryptu.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR dodaje cztery własne atrybuty w przestrzeni nazw `WasmScripting`. Są to `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` i zarezerwowany do przyszłego użytku `[WasmRuntimeInitializeOnLoadMethod]`. Pierwsze trzy pozwalają określić, które dane trafią do modułu i które metody host może wywołać po nazwie. Atrybuty Unity dotyczące panelu Inspector działają w edytorze, a środowisko uruchomieniowe CVR je pomija. W CCK 4.0.3-Preview.2-WASM te zasady się nie zmieniły.

## Atrybuty CVR

W CCK atrybuty znajdują się w przestrzeni nazw `WasmScripting` (Assembly-CSharp.dll). Gra ma własne odpowiedniki w przestrzeni nazw `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Atrybut | Gdzie można użyć | Działanie |
| --- | --- | --- |
| `[WasmSerialized]` | pole, klasa | Uwzględnia pole prywatne w serializacji. Na klasie pozwala serializować pola, które mają typ tej klasy. |
| `[NonWasmSerialized]` | pole | Pomija pole publiczne przy serializacji. |
| `[ExternallyVisible]` | metoda | Pozwala hostowi wywołać metodę po nazwie, na przykład przez UnityEvent lub zdarzenie skryptu. |
| `[WasmRuntimeInitializeOnLoadMethod]` | bez ograniczeń | Zarezerwowany do przyszłego użytku. W kodzie jest TODO, a atrybut nie jest nigdzie odczytywany. |

### `[WasmSerialized]`

Definicja jest w `WasmScripting.allow`. Według komentarza dokumentacyjnego domyślnie serializowane są typy proste C# (`int`, `bool`, `string`, ...), obiekty Unity, tablice, `IList` i `IDictionary`. Jeśli typem pola jest własna klasa bez `[WasmSerialized]`, całe pole zostanie pominięte. Wartości ustawione w panelu Inspector nie trafią wtedy do modułu.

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

Mechanizm serializacji (`WasmScripting.Serialization.WasmSerializer`) działa podczas kompilacji i zapisuje wartości każdego komponentu skryptu w odpowiadającym mu `WasmRuntimeBehaviour`. Zobacz [Serializacja](../serialization.md).

### `[NonWasmSerialized]`

Ten atrybut również znajduje się w `WasmScripting.allow`. Dodaj go do pola publicznego, którego wartość ma zostać pominięta przy zapisie do modułu, na przykład do pola używanego przy debugowaniu lub wyłącznie w edytorze.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

W `WasmScripting.ExternallyVisibleAttribute` ma deklarację `[AttributeUsage(AttributeTargets.Method)]`.

Dodaj go do każdej metody, którą host wywołuje po nazwie. Dotyczy to trwałych wywołań UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, zdarzenia animacji) oraz wszystkich zdarzeń skryptu, które host wyzwala, podając nazwę metody. Podczas kompilacji CCK przepina wywołanie nawet wtedy, gdy brakuje atrybutu. W module nie ma jednak wtedy wpisu pod tą nazwą, więc wywołanie nic nie robi. W panelu Inspector przycisk wygląda na poprawnie podpięty, ale kliknięcie go niczego nie uruchamia.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Atrybut jest zbędny przy metodach cyklu życia i fizyki Unity (`Start`, `Update`, `OnTriggerEnter`, ...), zdarzeniach gry CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), subskrypcjach delegatów, takich jak `Networking.OnReceiveMessage`, oraz przy bezpośrednich wywołaniach między własnymi skryptami. Zobacz [Przepinanie zdarzeń Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` to sama deklaracja klasy z TODO dotyczącym implementacji. Proces kompilacji CCK i gra pomijają ten atrybut, więc opatrzona nim metoda nigdy nie jest wywoływana za jego pośrednictwem.

## Atrybuty Unity

| Atrybut | Działanie w skrypcie WASM |
| --- | --- |
| `[SerializeField]` | Pokazuje pole prywatne w panelu Inspector. Aby jego wartość trafiła do modułu, dodaj też `[WasmSerialized]`, bo domyślnie serializowane są tylko pola publiczne. |
| `[Serializable]` | Pozwala edytować pola własnej klasy w panelu Inspector. Dodaj też `[WasmSerialized]`, aby zapisać ich wartości. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Działają tylko w edytorze i wpływają na panel Inspector podczas pracy z `WasmBehaviour`. |
| `[ContextMenu]` | Działa wyłącznie w edytorze. |
| `[DefaultExecutionOrder]` | Nie zmienia kolejności wykonywania maszyny wirtualnej względem systemów Unity ani CVR. Dla każdego `Update`, `LateUpdate` i `FixedUpdate` host wykonuje po jednym wywołaniu na maszynę wirtualną i przekazuje w nim uchwyty wszystkich aktywnych komponentów skryptu. O kolejności między komponentami decyduje środowisko uruchomieniowe modułu, którego kodu nie ma w źródłach referencyjnych. Nie polegaj na tej kolejności. |
| `[RuntimeInitializeOnLoadMethod]` | Środowisko uruchomieniowe WASM nigdy nie wywołuje metod za pośrednictwem tego atrybutu Unity. |
| `[DllImport]` | Nie działa. Moduł może importować tylko to, co definiuje linker CVR. |
| `[Preserve]` | Nie wpływa na usuwanie nieużywanego kodu przez NativeAOT. |

## Zobacz też

[Pisanie skryptu WASM](../authoring.md) pokazuje, kiedy używać tych atrybutów. [Serializacja](../serialization.md) opisuje, co i jak się zapisuje, a [Przepinanie zdarzeń Unity](../unity-events-rewiring.md) wyjaśnia, dlaczego potrzebujesz `[ExternallyVisible]`.
