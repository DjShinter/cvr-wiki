---
title: Pisanie skryptu WASM
description: "Jak napisać od zera skrypt WASM dla CVR, utworzyć plik C#, odziedziczyć po WasmBehaviour, obsłużyć zdarzenia i zarejestrować skrypt w deskryptorze projektu."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Skrypt WASM to klasa C# dziedzicząca po `WasmBehaviour`. Utwórz ją w projekcie Unity z pakietem CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`), dodaj `CCKWasmProjectDescriptor` do głównego obiektu awatara, rekwizytu lub świata, a potem dodaj komponent do dowolnego obiektu potomnego albo dopisz skrypt do listy `includedScripts` w deskryptorze. Metody o nazwach odpowiadających wartościom typów wyliczeniowych `UnityEvents` lub `GameEvents` są wykrywane automatycznie i wywoływane podczas działania gry.

## Czego potrzebujesz

Użyj wersji Unity zgodnej z CVR CCK i zaimportuj do projektu pakiet `CVR.CCK.Wasm`. Przy pierwszej kompilacji potrzebujesz też połączenia z internetem. Proces kompilacji pobierze wersję zapoznawczą .NET 10 SDK, WASI SDK 25 i moduł CCK WASM 0.0.86 do katalogu `ChilloutVR/CVRBuildTools/` w folderze lokalnych danych aplikacji (`%LOCALAPPDATA%` w Windows).

## Utwórz komponent skryptowy

W Unity wybierz Assets > Create > CVR Wasm Behavior (C#). Nowy plik zostanie utworzony z tego szablonu.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Klasa musi dziedziczyć po `WasmBehaviour`, bezpośrednio lub przez inną klasę. Żeby dodawać jej instancje do obiektów GameObject, użyj klasy konkretnej. `WasmBuildProcessor` pomija typy abstrakcyjne z listy deskryptora.

Zachowaj słowo kluczowe `partial` zarówno w klasie pochodnej `WasmBehaviour`, jak i w każdej własnej klasie oznaczonej `[WasmSerialized]`. Proces kompilacji generuje drugą część klasy potrzebną do serializacji. Klasa `WasmBehaviour` bez `partial` nadal się skompiluje, ale serializacja nie zadziała poprawnie, więc łatwo przeoczyć błąd.

Możesz używać przestrzeni nazw o zasięgu pliku. W pliku możesz też zadeklarować jeden typ najwyższego poziomu. CCK kompiluje pliki tylko z zebranych ścieżek, nawet jeśli definicja Unity `asmdef` obejmuje dodatkowe pliki.

## Obsłuż zdarzenia

Procesor kompilacji rozpoznaje funkcje obsługi zdarzeń po nazwie metody. Nadaj publicznej lub prywatnej metodzie nazwę wartości z jednego z dwóch typów wyliczeniowych, a gra wywoła ją automatycznie.

### Zdarzenia Unity (wybrane)

Poniżej są najczęściej używane zdarzenia. Pełną listę znajdziesz na stronie [Zdarzenia](./events.md).

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Zdarzenia gry

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` uruchamia się tylko przy zmianie właściciela, a `Networking.GetInstanceOwner()` w bieżącej kompilacji gry nie zwraca rzeczywistego gracza. Żadne z nich nie pozwala odczytać aktualnego właściciela instancji. Jeśli jeden gracz ma zarządzać wspólnym stanem, wybierz gracza o najniższym identyfikatorze sieciowym, zgodnie z opisem na stronie [Komunikacja sieciowa](networking.md#authority-patterns).

### Niedostępne zdarzenia Unity

`WasmBehaviour` udostępnia puste implementacje `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` i `OnApplicationPause(bool)`. Nawet jeśli zdefiniujesz te metody, gra ich nie wywoła. Puste implementacje znajdziesz w bloku `#if !CVR_SCRIPTING_ENVIRONMENT` w `WasmScripting.WasmBehaviour`.

## Serializuj stan

Pola publiczne są domyślnie serializowane. Atrybuty z `WasmScripting` pozwalają zmienić to dla poszczególnych pól.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

Bez atrybutu domyślna serializacja obejmuje typy podstawowe C# (`int`, `bool`, `string`, `float` itd.), referencje do `UnityEngine.Object`, tablice, `IList<T>` i `IDictionary<K,V>` (źródło `WasmScripting.allow`). Pełne zasady znajdziesz na stronie [Serializacja](serialization.md).

## Dodaj deskryptor do głównego obiektu zawartości

Główny obiekt GameObject awatara, rekwizytu lub świata musi mieć komponent `CCKWasmProjectDescriptor`. W panelu Inspector dodaj go przez `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Poniżej znajdziesz pola `WasmScripting.CCKWasmProjectDescriptor`.

| Pole | Zastosowanie |
| --- | --- |
| `enableDebugging` | Kompiluje w konfiguracji `Debug`, która działa wolniej i zawiera symbole debugowania. Opcja przełącza się także automatycznie w Play Mode. |
| `enableReflection` | Pomija `<IlcDisableReflection>true</IlcDisableReflection>` w generowanym pliku csproj. Włącza refleksję podczas działania skryptu, kosztem znacznie większego pliku `.wasm`. |
| `includedScripts[]` | Skrypty C# kompilowane do modułu, nawet jeśli w hierarchii nie ma komponentu, który ich używa. Każdy wpis zawiera `isActive` i referencję do `MonoScript`. |
| `projectDefines[]` | Własne symbole preprocesora (`isActive` i `define`). Proces kompilacji automatycznie dostosowuje nazwy do wymagań identyfikatorów. |
| `externalProjectPath` | Ścieżka do własnego pliku `.csproj`. Po jej ustawieniu proces kompilacji pomija generowanie pliku csproj, uruchamia `dotnet publish` dla wskazanego projektu i dołącza wynik jako moduł. |

Skrypt możesz dołączyć do kompilacji na dwa sposoby. Zwykle wystarczy dodać klasę pochodną `WasmBehaviour` jako komponent do dowolnego obiektu GameObject w hierarchii głównego obiektu, ponieważ procesor kompilacji przeszukuje tę hierarchię. Możesz też dodać `MonoScript` do `includedScripts`. Przydaje się to w przypadku typów pomocniczych lub funkcji wywoływanych dynamicznie, których nie dodajesz jako komponentu.

## Symbole preprocesora

Generowany plik csproj definiuje dokładnie jeden z symboli `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` albo `CVR_SCRIPTING_CONTEXT_WORLD`, zależnie od typu kompilowanej zawartości, oraz wszystkie własne symbole z `projectDefines`.

Od CCK 4.0.2 Preview.3 symbol kontekstu ma większe znaczenie. Moduł świata korzysta z linkera świata, a moduły rekwizytów i awatarów korzystają z linkera rekwizytu. Tworzenie obiektów, zmiana globalnych ustawień renderowania i fizyki, `Input`, operacje obliczeniowe oraz `World`, `WorldSettings`, `WorldPermissions` i `FileStorage` są dostępne tylko dla światów. Wywołania tego API w skrypcie rekwizytu lub awatara przejdą kompilację, ale podczas działania nic nie zrobią. Kod przeznaczony wyłącznie dla światów umieść w bloku `#if CVR_SCRIPTING_CONTEXT_WORLD`. Podział opisuje [sekcja o linkerach na stronie Uprawnienia](permissions.md#layer-1-the-linker).

Środowisko skryptowe definiuje też `CVR_SCRIPTING_ENVIRONMENT`. Z tego symbolu korzysta `WasmScripting.WasmBehaviour` na początku pliku. Pozwala ci oddzielić narzędzia edytora Unity od kodu kompilowanego do WASM. Typy używane tylko w edytorze możesz na przykład umieścić w bloku `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Wywołuj metody

W skrypcie wywołujesz metody tak jak w zwykłym C#. Gdy system `UnityEvent` w Unity wywołuje metodę twojego komponentu (na przykład z `Button.onClick`), procesor kompilacji automatycznie przepina trwałe wywołanie, żeby przechodziło przez `TriggerScriptEvent(...)`. Strona [Przepinanie zdarzeń Unity](unity-events-rewiring.md) opisuje, jak to działa.

## Aktualne ograniczenia

Każda klasa pochodna `WasmBehaviour` i każda własna klasa oznaczona `[WasmSerialized]` muszą mieć słowo kluczowe `partial`, bo wymaga go generator kodu serializacji.

CCK pomija przy kompilacji modułu WASM skrypty na prefabach spoza głównej sceny. Umieść potrzebne obiekty w głównej scenie i pozostaw je nieaktywne do chwili, gdy utworzysz z nich instancje. Przechodzenie po hierarchii prefabów spoza sceny również powoduje błędy uprawnień. Mechanizm ustalania zakresu nadaje ich zawartości `CVRScriptScopeContext.None`, a każde sprawdzanie dostępu odrzuca ten zakres.

W bieżącym kliencie skrypty awatarów nie przechodzą sprawdzania dostępu. Główny obiekt awatara otrzymuje kontekst właściciela `None`, więc każde powiązanie wywołujące `CheckAccess` zgłasza wyjątek. Przyczynę opisuje [sekcja o kontekście skryptu na stronie Uprawnienia](permissions.md#layer-2-the-script-context).

Skrypty WASM nie obsługują pól `ScriptableObject`. Wspólne dane trzymaj w serializowanych polach komponentu `WasmBehaviour`.

`[DefaultExecutionOrder]` nie zmienia kolejności wykonywania twoich skryptów względem systemów Unity i CVR. Nie zakładaj też określonej kolejności wykonywania komponentów w jednej maszynie wirtualnej. Jeśli potrzebujesz wykonać kod po wszystkich pozostałych, użyj `PostUpdate`, `PostLateUpdate` albo `PostFixedUpdate` (zobacz [Kolejność wykonywania zdarzeń](events.md#execution-order)).

Komponent `Animator` nie może animować pól w `WasmBehaviour`. Zmieniaj ten stan, wywołując metody ze skryptu.

`StartCoroutine` i mechanizmy asynchroniczne działają na jednym wątku WASM. W czasie oczekiwania na operację asynchroniczną sterowanie nie wraca do Unity. Cykliczne zadania wykonuj w `Update` lub `FixedUpdate`.

## Przed kompilacją

Sprawdź, czy główny obiekt ma `CCKWasmProjectDescriptor` i czy każdy wskazany przez `MonoScript` typ dziedziczy po `WasmBehaviour` oraz ma słowo kluczowe `partial`. Sprawdź też, czy skrypt omija niedostępne API, takie jak `Application`, `System.IO` i `System.Net`, oraz czy skrypt rekwizytu lub awatara omija API zarezerwowane dla światów (listę znajdziesz na stronie [Niedostępne API](api/not-exposed.md)). Używaj tylko obsługiwanych zdarzeń Unity.

Stan, który ma trafić do gry, zapisz w polach zgodnych z domyślnymi zasadami serializacji lub oznaczonych `[WasmSerialized]`. Każdy obiekt GameObject, z którego tworzysz instancję podczas gry, musi już być w głównej scenie. Może być nieaktywny. Sprawdź, czy `WasmBehaviour` nie zawiera pól `ScriptableObject`.

## Źródło

| Źródło | Co zawiera |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Klasa bazowa typu `MonoBehaviour`, po której dziedziczą skrypty WASM. Zawiera też puste implementacje `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` i `OnConnectedToServer`. |
| Przestrzeń nazw `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Pola deskryptora (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Szablon używany przez polecenie `Assets > Create > CVR Wasm Behavior (C#)`. |

## Powiązane strony

Na stronie [Zdarzenia](events.md) znajdziesz pełną listę zdarzeń i ich sygnatur. [Uprawnienia](permissions.md) wyjaśniają, dlaczego wywołanie może zgłosić `WasmAccessDeniedException`, a [Proces kompilacji](build-pipeline.md) opisuje, co dzieje się po uruchomieniu kompilacji z CCK.
