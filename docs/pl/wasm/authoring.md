---
title: Pisanie skryptu WASM
description: "Pisanie skryptów WASM ChilloutVR: reguły klas skryptów, wzajemne wywoływanie skryptów, dodawanie ich podczas działania i niedostępne funkcje C#."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

Skrypt WASM to klasa C# dziedzicząca po `WasmBehaviour`, którą dodaje się jako komponent do obiektu w świecie, propie lub avatarze. Tworzenie takiej klasy przypomina pisanie skryptu Unity typu `MonoBehaviour`, ale obowiązuje kilka dodatkowych reguł związanych z kompilacją do modułu działającego w środowisku izolowanym. Na tej stronie opisano te reguły oraz sposoby współpracy skryptów.

## Tworzenie komponentu skryptu [#create-a-behaviour]

W oknie Project wybierz Create > CVR Wasm Behavior (C#). Unity tworzy plik `NewWasmBehavior.cs` na podstawie poniższego szablonu. Nazwa klasy odpowiada nazwie pliku.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Dodaj skrypt jako komponent do dowolnego obiektu w zawartości i rozpocznij budowanie. CCK automatycznie znajduje wszystkie komponenty skryptów, również na nieaktywnych obiektach, więc dodatkowa konfiguracja nie jest potrzebna. Opcjonalny komponent CCK Wasm Project Descriptor służy wyłącznie do ustawiania opcji budowania (patrz [Budowanie](build-pipeline.md#project-descriptor)).

## Reguły definiowania klas skryptów [#rules-for-script-classes]

| Reguła | Skutek jej naruszenia |
| --- | --- |
| Dziedzicz po `WasmBehaviour` bezpośrednio lub przez własną klasę bazową. | Klasa dziedzicząca po `MonoBehaviour` nie kompiluje się do modułu z powodu błędu `CS7036` i nie działa w grze. |
| Deklaruj klasę jako `partial`. | Podczas budowania CCK dodaje drugą część klasy i kompilacja kończy się błędem `CS0260`. |
| Pozostaw publiczny konstruktor bez parametrów lub pomiń deklarację konstruktora. | Konstruktor z parametrami powoduje błąd `CS7036` w wygenerowanym pliku, a konstruktor bez parametrów oznaczony jako `private` lub `protected` powoduje błąd `WASM0001`. Kod inicjalizacji umieść w `Awake` lub `Start`. |
| Umieść w każdym pliku jedną klasę skryptu o nazwie zgodnej z nazwą pliku. | Unity wymaga zgodności nazw w przypadku komponentów. Dodatkowa klasa skryptu w pliku może też spowodować utworzenie niewłaściwego skryptu w grze, ponieważ proces budowania numeruje klasy skryptów według nazw. |
| Nadaj każdej klasie skryptu unikatową nazwę, również w różnych przestrzeniach nazw. | Proces budowania rozróżnia klasy skryptów wyłącznie na podstawie nazwy. Dwie klasy skryptów o tej samej nazwie powodują błąd nawet w różnych przestrzeniach nazw. Pojawia się ostrzeżenie `CS8785` o konieczności użycia unikatowej nazwy generowanego pliku, a następnie `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Oznacz metody obsługi zdarzeń we wspólnej klasie bazowej jako `protected`. | Metoda obsługi zdarzenia oznaczona w klasie bazowej jako `private` powoduje błąd `CS0122`. |
| Nie oznaczaj pól publicznych jako `readonly`. | Kompilacja kończy się błędem `CS0192` (patrz [Serializacja](serialization.md#which-fields-are-included)). |

Można używać abstrakcyjnych klas bazowych, o ile klasy dodawane do obiektów nie są abstrakcyjne. Działa również deklaracja przestrzeni nazw o zasięgu pliku.

## Współpraca skryptów [#how-scripts-work-together]

Wszystkie skrypty jednej zawartości działają w tym samym module, więc współpracują tak samo jak skrypty Unity. Pole o typie innego skryptu pojawia się w panelu Inspector, a w grze zawiera obiekt tego skryptu. Metody `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` i ich odpowiedniki zwracające wiele wyników znajdują skrypty tej samej zawartości według klasy. Wszystkie skrypty zawartości współdzielą pola `static`. Wywołanie metody innego skryptu jest zwykłym wywołaniem C# i nie wiąże się z dodatkowym kosztem.

Poniższe dwa skrypty działają w światach i propach.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

Atrybut `[ExternallyVisible]` pozwala przyciskowi interfejsu lub komponentowi CVR Interactable wywołać metodę `Hit` (patrz [Wywoływanie skryptów ze zdarzeń Unity](unity-events-rewiring.md)). Skrypty należące do innej zawartości są niedostępne, więc prop nie może znaleźć ani wywołać skryptu świata. Aby skontaktować się z kopiami tej samej zawartości u innych klientów, wyślij wiadomość za pomocą [komunikacji sieciowej](networking.md).

## Dodawanie skryptów podczas działania [#adding-scripts-at-run-time]

Wywołanie `AddComponent<T>()` z własną klasą skryptu przechodzi kompilację i działa w trybie testowym CCK w edytorze, ale w obecnym buildzie gry skrypty światów i propów zgłaszają przy nim wyjątek. Dodaj wcześniej skrypt do obiektu w Unity, odznacz jego komponent, ustaw pola z poziomu kodu i włącz komponent przez `enabled = true`. W tym momencie uruchamia się `OnEnable`, a zdarzenie `Start` następuje przed kolejnym `Update`. Poniższe dwa skrypty działają w światach i propach.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

Dodawanie komponentów Unity, takich jak `Light`, działa tylko w światach (patrz [Wywołania dostępne tylko w skryptach światów](architecture.md#what-only-world-scripts-can-call)). W obecnym buildzie gry skrypty avatarów nie mogą dodawać żadnych komponentów.

## Symbole preprocesora [#compile-defines]

Podczas budowania CCK definiuje dokładnie jeden symbol odpowiadający typowi zawartości, dzięki czemu można pominąć kod, który nie dotyczy danego typu.

| Symbol | Typ buildu |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | Świat |
| `CVR_SCRIPTING_CONTEXT_PROP` | Prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | Avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Każdy build WASM, nigdy kompilacja wykonywana przez samo Unity |

Wywołania dostępne tylko w światach umieść w bloku `#if CVR_SCRIPTING_CONTEXT_WORLD`. W propach i avatarach przeszłyby kompilację, lecz nie miałyby żadnego efektu. Użyj `#if !CVR_SCRIPTING_ENVIRONMENT` dla kodu przeznaczonego wyłącznie dla Unity, na przykład narzędzi edytora lub atrybutów niedostępnych w module. Własne symbole można ustawić na liście Project Defines w deskryptorze projektu.

Ten przykład jest przeznaczony dla świata lub propa. W avatarze wyrażenie `lamp.enabled = true` zgłasza wyjątek w obecnym buildzie gry (patrz [Skrypty avatarów](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## Niedostępne funkcje [#what-is-not-available]

| Niedostępna funkcja | Rozwiązanie |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Nie przechodzą kompilacji. Odmierzaj czas w `Update`. |
| Wątki i kod `async` oczekujący na zakończenie operacji | Moduł nie ma wątków i nic nie wznawia oczekującej metody (patrz [Działanie skryptów](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` i inne API poza środowiskiem izolowanym | Strona [Niedostępne API](api/not-exposed.md) wymienia zamienniki, na przykład [przechowywanie plików](file-storage.md) w światach. |
| Refleksja (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Użyj `switch` lub delegatów albo włącz Enable Reflection (patrz [Budowanie](build-pipeline.md#reflection)). |
| `OnMouseDown` i pozostałe zdarzenia myszy, `OnGUI` | Użyj przycisku interfejsu, komponentu CVR Interactable lub `CVRInput` (patrz [Zdarzenia](events.md#mouse-events)). |
| `Debug.DrawLine` i `Debug.DrawRay` | Przechodzą kompilację, ale niczego nie rysują. |
| Dane we własnych zasobach typu ScriptableObject | Przechowuj wspólne dane w polach skryptu. |
| Skrypty na prefabach będących zasobami poza sceną | Umieść obiekt na scenie lub w propie, w razie potrzeby jako nieaktywny, i skopiuj go za pomocą `Instantiate` (tylko w światach). |
| Animowanie pól skryptu przez `Animator` | Zmieniaj wartości z poziomu kodu lub odczytuj parametry komponentu Animator. |

## Kontrola projektu przed budowaniem [#before-you-build]

Sprawdź, czy każda klasa skryptu na obiekcie dziedziczy po `WasmBehaviour` i ma deklarację `partial`, czy wywołania dostępne tylko w światach w kodzie współdzielonym znajdują się w bloku `#if CVR_SCRIPTING_CONTEXT_WORLD` oraz czy każda metoda wywoływana przez przycisk ma atrybut `[ExternallyVisible]`. [Walidator skryptów](validator.mdx) sprawdza zgodność z tymi regułami przed budowaniem w Unity.

## Powiązane strony [#related]

Strona [Zdarzenia](events.md) wymienia wszystkie zdarzenia wraz z sygnaturami, [Serializacja](serialization.md) opisuje pola przekazywane do gry, [Uprawnienia skryptów](permissions.md) wyjaśniają przyczyny odmowy wykonania wywołania, a [Budowanie](build-pipeline.md) przedstawia przebieg budowania.
