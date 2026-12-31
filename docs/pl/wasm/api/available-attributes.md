---
title: Atrybuty C# w skryptach WASM
description: "Atrybuty C# w skryptach WASM ChilloutVR: które pola trafiają do skryptu, które metody mogą wywoływać przyciski i które atrybuty uniemożliwiają budowanie."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

Atrybuty w skrypcie WASM określają, które wartości pól z panelu Inspector trafiają do działającego w grze skryptu i które metody może wywołać zdarzenie UnityEvent, na przykład zdarzenie kliknięcia przycisku. CVR dodaje atrybuty `[WasmSerialized]`, `[NonWasmSerialized]` i `[ExternallyVisible]` w przestrzeni nazw `WasmScripting`. Część atrybutów Unity również działa, ale kilka powszechnie stosowanych powoduje błąd budowania.

## Pola, których wartości trafiają do skryptu [#which-fields-reach-your-script]

CCK zapisuje wartości ustawione w panelu Inspector podczas budowania. Pola skryptu zawierają te wartości jeszcze przed wywołaniem `Awake`. Zapis obejmuje następujące pola.

| Pole | Zapis |
| --- | --- |
| `public` | Tak, o ile nie ma atrybutu `[NonWasmSerialized]` lub `[NonSerialized]` |
| `private` z atrybutem `[WasmSerialized]` lub `[SerializeField]` | Tak |
| Pozostałe pola `private` | Nie, początkowo przyjmują wartość domyślną |

| Typ pola | Zapis |
| --- | --- |
| Liczby, `bool`, typy wyliczeniowe i struktury Unity, takie jak `Vector3`, `Color` lub `LayerMask` | Tak |
| `string` | Tak |
| Referencje do obiektów Unity: komponentów, obiektów GameObject, materiałów, klipów audio i innych zasobów | Tak |
| `UnityEvent` | Tak |
| Własne klasy oznaczone atrybutem `[WasmSerialized]` lub `[Serializable]`, zadeklarowane jako `partial` i niebędące typami generycznymi | Tak, pole po polu, ale tylko pod warunkiem, że powyższe zasady pozwalają zapisać każde pole instancji tej klasy. Jeśli choć jedno z nich jest pomijane (pole prywatne bez `[SerializeField]` lub `[WasmSerialized]`, pole z atrybutem `[NonSerialized]` lub `[NonWasmSerialized]`, słownik lub właściwość automatyczna), wszystkie pola tego typu klasowego są pomijane bez ostrzeżenia |
| Tablice i `List<T>` powyższych typów | Tak |
| Słowniki, pola o typie interfejsu, takim jak `IList<T>`, oraz klasy bez obu atrybutów | Nie |

Komentarz do atrybutu `[WasmSerialized]` wymienia `IList` i `IDictionary` jako typy zapisywane domyślnie. W bieżącej wersji CCK pole typu `List<T>` jest zapisywane, ale pola o typie interfejsu, takim jak `IList<T>`, oraz wszystkie słowniki są pomijane. Szczegóły opisuje strona [Serializacja](../serialization.md).

## Atrybuty CVR [#cvr-attributes]

| Atrybut | Zastosowanie | Działanie |
| --- | --- | --- |
| `[WasmSerialized]` | Pole lub klasa | Zapisuje wartość pola prywatnego. Po dodaniu do klasy umożliwia zapis wartości pól tego typu |
| `[NonWasmSerialized]` | Pole | Wyłącza pole publiczne z zapisu |
| `[ExternallyVisible]` | Metoda | Pozwala zdarzeniu UnityEvent, na przykład `onClick` przycisku, wywołać metodę po nazwie |

### `[WasmSerialized]` na klasie [#wasmserialized-on-a-class]

Klasa używana jako typ pola musi mieć atrybut `[WasmSerialized]` lub `[Serializable]` i być zadeklarowana jako `partial`, ponieważ CCK dodaje kod zapisu do samej klasy. Bez deklaracji `partial` CCK zgłasza wyjątek `InvalidCastException` podczas budowania, gdy pole ma wartość, a Unity uzupełnia każde pole oznaczone `[Serializable]`, które wyświetla w panelu Inspector. Aby móc edytować wartości w panelu Inspector, dodaj `[Serializable]`, ponieważ Unity wyświetla w nim tylko klasy z atrybutem `[Serializable]`.

Każde pole instancji klasy musi spełniać powyższe zasady zapisu. Wystarczy jedno prywatne pole pomocnicze, jedno pole z atrybutem `[NonSerialized]` lub `[NonWasmSerialized]` albo jedna właściwość automatyczna, aby CCK pominął wszystkie pola tego typu klasowego bez ostrzeżenia, mimo że Unity nadal wyświetla klasę z atrybutem `[Serializable]` w panelu Inspector. Stan pomocniczy przechowuj w komponencie skryptu. Metody oraz pola `static` i `const` nie stanowią problemu (zob. [Serializacja](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

Atrybut jest wymagany przy każdej metodzie wywoływanej przez UnityEvent, czyli metodzie trwale przypisanej do `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` lub innego zdarzenia UnityEvent w zawartości. Podczas budowania CCK przepina takie wywołanie, aby uruchamiało metodę po nazwie, niezależnie od obecności atrybutu. W grze jednak tylko metody z tym atrybutem można odnaleźć po nazwie. Bez niego przycisk wygląda w panelu Inspector na poprawnie skonfigurowany, lecz po kliknięciu nic się nie dzieje i nie pojawia się komunikat o błędzie. Na stronie [Przepinanie wywołań zdarzeń Unity](../unity-events-rewiring.md) wymieniono typy argumentów obsługiwane przez taką metodę.

Atrybutu nie wymagają komunikaty Unity (`Start`, `Update`, `OnTriggerEnter` i pozostałe), zdarzenia CVR (`OnPlayerJoined`, `OnInputReady` i pozostałe), subskrybowane delegaty, takie jak `Networking.OnReceiveMessage`, ani wywołania między własnymi komponentami skryptów.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

W deklaracjach API CCK używanych w Unity ten atrybut jest jedynie zapowiedzią przyszłej implementacji. Żaden kod go nie odczytuje, a w API używanym podczas budowania w ogóle go nie ma, więc skrypt z tym atrybutem powoduje błąd budowania CS0246.

## Atrybuty Unity [#unity-attributes]

| Atrybut | Działanie w skrypcie WASM |
| --- | --- |
| `[SerializeField]` | Wyświetla pole prywatne w panelu Inspector i zapisuje jego wartość, podobnie jak `[WasmSerialized]` |
| `[Serializable]` | Wyświetla własną klasę w panelu Inspector, a w połączeniu z `partial` umożliwia zapis jej pól (zob. wyżej) |
| `[NonSerialized]` | Wyłącza pole publiczne z zapisu, podobnie jak `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Nie powodują błędu budowania, a ich działanie ogranicza się do edytora Unity. Pole publiczne z atrybutem `[HideInInspector]` nadal jest zapisywane z wartością zachowaną przez Unity |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Istnieją tylko w Unity, więc powodują błąd budowania. Umieść je wewnątrz `#if !CVR_SCRIPTING_ENVIRONMENT` zgodnie z przykładem |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Brakuje ich w buildzie, więc budowanie kończy się błędem. Żaden mechanizm i tak by ich nie wywołał |
| `[DefaultExecutionOrder]` | Nie powoduje błędu budowania, ale w grze nie ma skutku. Wszystkie komponenty skryptów otrzymują tę samą kolejność wykonywania, a komponenty tej samej zawartości działają w nieustalonej kolejności względem siebie |
| `[DllImport]` | Nie powoduje błędu budowania, ale gra nie ma kodu natywnego do wczytania. Wywołanie metody zgłasza wyjątek `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Jeśli jeden komponent skryptu musi wykonać operację przed drugim, wywołaj metodę drugiego z pierwszego komponentu, zamiast polegać na kolejności wykonywania. Na przykład w `Update` jednego komponentu wywołaj metodę drugiego.

## Powiązane strony [#related]

[Serializacja](../serialization.md) opisuje, co jest zapisywane i kiedy, [Przepinanie wywołań zdarzeń Unity](../unity-events-rewiring.md) wyjaśnia, dlaczego atrybut `[ExternallyVisible]` jest wymagany, a [Pisanie skryptu WASM](../authoring.md) pokazuje, na którym etapie pracy przydają się poszczególne atrybuty.
