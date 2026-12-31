---
title: Serializacja
description: Wartości z panelu Inspector trafiające do pól skryptu WASM w ChilloutVR, obsługiwane typy i atrybuty, odwołania do obiektów i zasobów, pola UnityEvent oraz dane pomijane przy zapisie.
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "962b1ae39cb3"
---

Wartości ustawione dla skryptu w panelu Inspector w Unity są zapisywane podczas budowania. Gra odtwarza je w polach skryptu podczas wczytywania zawartości, przed `Awake`. Serializacja służy wyłącznie do przenoszenia wartości z edytora do gry. Zmiany dokonane przez skrypt podczas działania nie są zapisywane, a każde wczytanie zawartości zaczyna się od wartości z panelu Inspector. Aby zachować dane między wizytami, skrypt świata musi zapisać je za pomocą mechanizmu [przechowywania plików](file-storage.md).

## Pola uwzględniane w serializacji [#which-fields-are-included]

| Pole | Uwzględniane |
| --- | --- |
| Pole instancji z modyfikatorem `public` i obsługiwanym typem | Tak, o ile nie ma atrybutu `[NonWasmSerialized]` lub `[System.NonSerialized]`. |
| Pole z modyfikatorem `private`, `protected` lub `internal` i atrybutem `[SerializeField]` | Tak, Unity pokazuje je także w panelu Inspector. |
| Pole z modyfikatorem `private` i atrybutem `[WasmSerialized]` | Tak, ale Unity nie pokazuje ani nie zapisuje tego pola. Serializacja przenosi jedynie wartość, jaką pole ma w edytorze w momencie budowania. |
| Pola z modyfikatorami `static` i `const` | Nie. |
| Właściwości, w tym właściwości automatyczne | Nie. |
| Pole z modyfikatorami `public readonly` | Budowanie kończy się błędem `CS0192`. Dodaj `[NonWasmSerialized]` lub usuń `readonly`. |

Aby prywatne pole można było edytować w panelu Inspector, użyj `[SerializeField]`, tak jak w Unity. Atrybut `[WasmSerialized]` przydaje się wyłącznie w przypadku wartości obliczanej w edytorze, na przykład w `OnBeforeSerialize`.

Pole pominięte w serializacji nie jest w grze puste. Ma wartość nadaną przez inicjalizator pola lub konstruktor, ponieważ przed odtworzeniem zapisanych wartości gra tworzy skrypt za pomocą `new`.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Obsługiwane typy [#supported-types]

| Kategoria | Typy |
| --- | --- |
| Wartości C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` i dowolny typ wyliczeniowy `enum` |
| Wartości Unity | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Obiekty Unity | `GameObject`, dowolny komponent, w tym inne skrypty należące do zawartości, oraz zasoby takie jak `Material`, `Mesh`, `Texture2D` czy `AudioClip` |
| Krzywe | `AnimationCurve`, `Gradient` |
| Zdarzenia | Typ `UnityEvent` kompiluje się i zachowuje listę przypisanych metod w panelu Inspector, ale w obecnym CCK metody te nigdy się nie wykonują (patrz [Pola UnityEvent](#unityevent-fields)) |
| Własne typy | Klasy i struktury oznaczone atrybutem `[Serializable]` i modyfikatorem `partial` (patrz niżej) |
| Kolekcje | `T[]` i `List<T>` dowolnego z powyższych typów |

Serializacja pomija bez ostrzeżenia pola następujących nieobsługiwanych typów: `decimal`, `Dictionary` i innych typów kolekcji, tablic lub list zawierających tablice lub listy (`int[][]`, `List<int[]>`), własnych klas generycznych oraz pól zadeklarowanych jako interfejs. Typ `UnityEvent<T>` w ogóle się nie kompiluje.

## Własne klasy i struktury [#your-own-classes-and-structs]

Oznacz klasę lub strukturę atrybutem `[System.Serializable]` i modyfikatorem `partial`. Unity wymaga `[Serializable]`, aby wyświetlić typ w panelu Inspector, a podczas budowania w drugiej części definicji oznaczonej jako `partial` powstaje kod odpowiadający za zapis. Atrybut `[WasmSerialized]` na klasie również działa podczas budowania, ale wtedy Unity nie pokazuje ani nie zapisuje pola. Tego atrybutu w ogóle nie można stosować do struktur.

Każde pole instancji danego typu musi podlegać serializacji zgodnie z powyższymi regułami. Musi być publiczne i mieć obsługiwany typ lub być oznaczone `[SerializeField]`. Wystarczy jedno prywatne pole pomocnicze, jedno pole oznaczone `[NonSerialized]` lub `[NonWasmSerialized]` albo jedna właściwość automatyczna, aby cały typ stał się nieobsługiwany. Wszystkie pola tego typu są wtedy pomijane bez ostrzeżenia. Przechowuj stan pomocniczy w samym skrypcie lub w osobnym typie, który nie podlega serializacji. Metody oraz pola `static` i `const` nie stanowią problemu.

## Odwołania do obiektów i zasobów [#references-to-objects-and-assets]

Pole referencyjne przechowuje uchwyt obiektu w grze (patrz [Działanie skryptów](architecture.md#object-references-are-handles)). Dostępne operacje zależą od tego, jaki obiekt wskazuje pole.

| Obiekt wskazywany przez pole | Działanie w grze |
| --- | --- |
| Obiekt lub komponent należący do zawartości skryptu | Odwołanie do rzeczywistego obiektu, który można odczytywać i zmieniać. |
| Inny skrypt należący do tej samej zawartości | Bezpośrednie odwołanie do obiektu skryptu wraz z jego polami i metodami. |
| Zasób, na przykład materiał, siatka, tekstura lub klip audio | Odwołanie do zasobu, który można odczytywać i zmieniać. |
| Prefab jako zasób projektu | Nie nadaje się do użycia. Każde wywołanie sprawdzające dostęp kończy się niepowodzeniem, w tym `Instantiate`. Użyj odwołania do kopii na scenie lub w propie. |
| Własny obiekt ScriptableObject | Brak obsługi. Moduł nie zawiera kopii klasy ani danych tego zasobu, więc przechowuj wspólne dane w skrypcie. |

Pola `AnimationCurve` i `Gradient` zawierają odwołania do kopii obiektów istniejących w grze, więc `speedCurve.Evaluate(t)` wywołuje kod gry. Jeśli obliczenia są częste, zachowuj wyniki w pamięci podręcznej.

## Pola UnityEvent [#unityevent-fields]

Pole `public UnityEvent` kompiluje się i wyświetla standardową listę zdarzenia w panelu Inspector, ale w obecnym CCK podczas budowania nie dochodzi do powiązania metod dodanych do tej listy. Wywołanie `Invoke()` na polu nie daje żadnego efektu niezależnie od przypisanych metod. Ani CCK podczas budowania, ani gra nie wyświetlają ostrzeżenia. Wywołuj potrzebne metody bezpośrednio ze skryptu, na przykład za pośrednictwem pola zawierającego odwołanie do innego skryptu.

Wywołania w przeciwnym kierunku, na przykład gdy przycisk interfejsu lub komponent CVR Interactable wywołuje metodę skryptu, działają również z argumentami. Opisano je na stronie [Wywoływanie skryptów ze zdarzeń Unity](unity-events-rewiring.md).

## Wykonywanie kodu podczas serializacji [#running-code-around-serialization]

Dwa zdarzenia pozwalają wykonać własny kod w trakcie tego procesu. Zdarzenie `OnBeforeSerialize` występuje w edytorze Unity podczas budowania, tuż przed odczytaniem wartości, dzięki czemu można obliczyć dane, które trafią do buildu. Zdarzenie `OnAfterDeserialize` występuje w grze tuż po odtworzeniu wartości i przed `Awake`. Wyjątek w `OnAfterDeserialize` zatrzymuje cały moduł, więc ogranicz jego obsługę do prostych operacji.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Atrybuty panelu Inspector [#inspector-attributes]

Moduł rozpoznaje następujące atrybuty Unity, z których można korzystać na polach: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]`, a na klasach `[RequireComponent]` i `[DefaultExecutionOrder]` (ten ostatni kompiluje się, ale nie ma żadnego efektu, patrz [Kolejność wykonywania](events.md#execution-order)). Inne atrybuty Unity, takie jak `[TextArea]`, `[Min]`, `[ContextMenu]` czy `[FormerlySerializedAs]`, kompilują się w Unity, ale powodują błąd `CS0246` podczas budowania WASM. Jeśli są potrzebne w edytorze, ukryj je za pomocą `#if !CVR_SCRIPTING_ENVIRONMENT` (patrz [Tworzenie skryptów](authoring.md#compile-defines)).

## Dane pomijane przy zapisie [#what-is-not-saved]

| Dane | Zachowanie |
| --- | --- |
| Zmiany wprowadzane przez skrypt podczas działania | Przepadają po zwolnieniu zawartości z pamięci. Zapisuj dane świata za pomocą mechanizmu [przechowywania plików](file-storage.md). |
| Stan na pozostałych klientach | Każdy klient, także klient gracza dołączającego później, zaczyna od wartości z panelu Inspector. Przesyłaj stan za pomocą [komunikacji sieciowej](networking.md). |
| Wartości pól oryginału podczas kopiowania za pomocą `Instantiate` | Skrypty na kopii otrzymują wartości z panelu Inspector zapisane podczas budowania. Po `Instantiate` ustaw potrzebne wartości na kopii. |
| Pola `static` | Współdzielone przez wszystkie skrypty danej zawartości, przywracane do stanu początkowego przy każdym jej wczytaniu. |
| Pola nieobsługiwanych typów | Zachowują wartość z inicjalizatora. |

## Powiązana dokumentacja [#related]

Strona [Tworzenie skryptów](authoring.md) przedstawia zastosowanie tych atrybutów podczas pisania skryptu, [Cykl życia skryptu WASM](runtime-lifecycle.md) opisuje moment odtwarzania wartości, a [Zdarzenia](events.md) zawiera pełną listę zdarzeń.
