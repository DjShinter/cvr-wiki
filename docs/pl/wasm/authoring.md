---
title: Pisanie skryptu WASM
description: "Tworzenie skryptu WASM dla CVR od podstaw, od pliku C# i klasy pochodnej WasmBehaviour po obsługę zdarzeń i wskazanie skryptu w deskryptorze projektu."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Skrypt WASM ma postać klasy C# dziedziczącej po `WasmBehaviour`. Utwórz klasę w projekcie Unity z pakietem CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`), a do obiektu głównego avatara, propa lub świata dodaj komponent `CCKWasmProjectDescriptor`. Następnie dodaj skrypt jako komponent do dowolnego obiektu podrzędnego albo wpisz go na listę `includedScripts` w deskryptorze. Gra automatycznie wywołuje metody, których nazwy procesor budowania dopasował do wartości typów wyliczeniowych `UnityEvents` lub `GameEvents`.

## Wymagania [#prerequisites]

Projekt musi korzystać z wersji Unity zgodnej z CCK ChilloutVR i mieć zaimportowany pakiet `CVR.CCK.Wasm`. Pierwsze budowanie wymaga też połączenia z internetem, ponieważ CCK pobiera testowe wydanie zestawu .NET 10 SDK, WASI SDK 25 oraz moduł CCK WASM 0.0.86 do katalogu `ChilloutVR/CVRBuildTools/` w folderze lokalnych danych aplikacji (`%LOCALAPPDATA%` w systemie Windows).

## Tworzenie komponentu skryptu [#create-a-behaviour]

W menu Unity wybierz Assets > Create > CVR Wasm Behavior (C#). Edytor utworzy plik na podstawie poniższego szablonu.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Klasa musi dziedziczyć po `WasmBehaviour`, bezpośrednio lub pośrednio. Żeby można było dodawać jej instancje do obiektów GameObject, klasa nie może być abstrakcyjna, ponieważ `WasmBuildProcessor` pomija typy abstrakcyjne na liście deskryptora.

Zachowaj słowo kluczowe `partial` zarówno w klasie dziedziczącej po `WasmBehaviour`, jak i w każdej własnej klasie oznaczonej atrybutem `[WasmSerialized]`. Podczas budowania generator dopisuje drugą część klasy, aby serializator mógł ją obsłużyć. Klasa dziedzicząca po `WasmBehaviour` bez słowa `partial` nadal się kompiluje, choć serializacja nie przebiega poprawnie, więc błąd łatwo przeoczyć.

W pliku można użyć przestrzeni nazw o zasięgu pliku oraz zadeklarować pojedynczy typ najwyższego poziomu. CCK kompiluje tylko pliki ze ścieżek zebranych podczas budowania, więc pozostałe pliki objęte definicją Unity `asmdef` nie trafią do modułu.

## Obsługa zdarzeń [#hook-events]

Procesor budowania rozpoznaje funkcję obsługi zdarzenia po nazwie metody. Nadaj metodzie publicznej lub prywatnej nazwę wartości z jednego z tych dwóch typów wyliczeniowych, a gra wywoła ją automatycznie w odpowiedzi na zdarzenie.

### Wybrane zdarzenia Unity [#unity-events-subset]

Poniższy przykład obejmuje najczęściej używane zdarzenia Unity. Pełny wykaz zawiera strona [Zdarzenia](./events.md).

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

### Zdarzenia gry [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

Zdarzenie `OnInstanceOwnerChange` występuje tylko przy zmianie właściciela, a `Networking.GetInstanceOwner()` w bieżącym buildzie gry nie zwraca żadnego rzeczywistego gracza. Żaden z tych mechanizmów nie pozwala więc ustalić na żądanie, kto jest właścicielem instancji. Jeśli wspólnym stanem ma zarządzać jeden gracz, wybierz gracza o najniższym identyfikatorze sieciowym zgodnie z regułą opisaną na stronie [Komunikacja sieciowa](networking.md#authority-patterns).

### Niedostępne zdarzenia Unity [#disallowed-unity-events]

`WasmBehaviour` zawiera puste implementacje metod `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` i `OnApplicationPause(bool)`. Gra nigdy nie wywołuje tych metod w skrypcie, nawet jeśli skrypt je definiuje. Implementacje znajdują się w bloku `#if !CVR_SCRIPTING_ENVIRONMENT` klasy `WasmScripting.WasmBehaviour`.

## Serializacja stanu [#serialize-state]

Serializator domyślnie uwzględnia pola publiczne. Atrybuty z przestrzeni nazw `WasmScripting` pozwalają zmienić tę regułę dla poszczególnych pól.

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

Bez dodatkowych atrybutów serializator obsługuje domyślnie podstawowe typy C# (`int`, `bool`, `string`, `float` itd.), referencje do obiektów `UnityEngine.Object`, tablice oraz `IList<T>` i `IDictionary<K,V>`, zgodnie z wykazem w `WasmScripting.allow`. Pełne reguły opisuje strona [Serializacja](serialization.md).

## Deskryptor projektu na obiekcie głównym [#attach-to-a-content-root]

Główny obiekt GameObject avatara, propa lub świata musi zawierać komponent `CCKWasmProjectDescriptor`. W panelu Inspector wybierz `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Tabela opisuje pola typu `WasmScripting.CCKWasmProjectDescriptor`.

| Pole | Zastosowanie |
| --- | --- |
| `enableDebugging` | Budowanie modułu w konfiguracji `Debug`, która zawiera symbole debugowania i działa wolniej. CCK przełącza to ustawienie również automatycznie w trybie Play Mode. |
| `enableReflection` | CCK pomija wpis `<IlcDisableReflection>true</IlcDisableReflection>` w generowanym pliku csproj, co umożliwia korzystanie z refleksji podczas działania skryptu kosztem znacznie większego pliku `.wasm`. |
| `includedScripts[]` | Lista skryptów C#, które trafiają do modułu nawet wtedy, gdy w hierarchii nie ma komponentu korzystającego z danego skryptu. Każdy wpis zawiera `isActive` oraz referencję do `MonoScript`. |
| `projectDefines[]` | Własne symbole preprocesora. Każdy wpis zawiera `isActive` i `define`, a CCK automatycznie koryguje nazwy, aby były poprawnymi identyfikatorami. |
| `externalProjectPath` | Ścieżka do własnego pliku `.csproj`. Jeśli jest ustawiona, CCK uruchamia `dotnet publish` bezpośrednio dla wskazanego projektu, pomija generowanie pliku csproj i dołącza wynik jako moduł. |

Skrypt można uwzględnić w module na dwa sposoby. Zwykle wystarczy dodać klasę dziedziczącą po `WasmBehaviour` jako komponent do dowolnego obiektu GameObject w hierarchii obiektu głównego, ponieważ procesor budowania przeszukuje tę hierarchię. Można też dodać referencję do `MonoScript` na liście `includedScripts`. Sprawdza się to w przypadku typów pomocniczych lub funkcji obsługi wywoływanych dynamicznie, których skrypty nie występują w hierarchii jako komponenty.

## Symbole preprocesora [#compile-defines]

W zależności od typu budowanej zawartości wygenerowany plik csproj definiuje dokładnie jeden z symboli `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` albo `CVR_SCRIPTING_CONTEXT_WORLD`, a ponadto wszystkie własne symbole z `projectDefines`.

Znaczenie symbolu kontekstu wzrosło w CCK 4.0.2 Preview.3. Od tej wersji moduły światów korzystają z linkera świata, a moduły propów i avatarów z linkera propa. Ten drugi nie udostępnia operacji tworzenia obiektów, globalnych ustawień renderowania i fizyki, `Input`, operacji obliczeniowych ani interfejsów `World`, `WorldSettings`, `WorldPermissions` i `FileStorage`. Wywołania tych funkcji w skrypcie propa lub avatara przechodzą kompilację, ale w grze nie mają efektu, więc kod przeznaczony wyłącznie dla światów umieść w bloku `#if CVR_SCRIPTING_CONTEXT_WORLD`. Różnicę między linkerami opisuje [sekcja o linkerach na stronie Uprawnienia](permissions.md#layer-1-the-linker).

W środowisku skryptowym obowiązuje także symbol `CVR_SCRIPTING_ENVIRONMENT`, którego `WasmScripting.WasmBehaviour` używa na początku pliku. Pozwala on oddzielić narzędzia działające w edytorze Unity od kodu kompilowanego do WASM. Na przykład typy potrzebne tylko w edytorze można umieścić w bloku `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Wywołania metod w skrypcie [#invoke-and-call]

W obrębie skryptu obowiązuje zwykły mechanizm wywołań metod C#. Gdy system `UnityEvent` wywołuje metodę komponentu skryptu (na przykład za pośrednictwem `Button.onClick`), procesor budowania automatycznie przepina trwałe wywołania tak, aby przechodziły przez `TriggerScriptEvent(...)`. Mechanizm opisuje strona [Przepinanie zdarzeń Unity](unity-events-rewiring.md).

## Aktualne ograniczenia [#current-limitations]

Generator kodu serializacji wymaga, aby każda klasa dziedzicząca po `WasmBehaviour` oraz każda własna klasa oznaczona atrybutem `[WasmSerialized]` była zadeklarowana jako `partial`.

CCK nie kompiluje do modułu WASM skryptów przypiętych do prefabów spoza głównej sceny. Umieść potrzebne obiekty na głównej scenie, pozostaw je nieaktywne do czasu użycia i twórz ich instancje z obiektów na scenie. Próba przejścia po hierarchii prefabu spoza sceny również powoduje błąd uprawnień, ponieważ mechanizm ustalający zakres przypisuje jego zawartości `CVRScriptScopeContext.None`, a sprawdzanie dostępu zawsze odrzuca ten zakres.

W bieżącym kliencie skrypty avatarów nie spełniają warunków sprawdzania dostępu. Obiekt główny avatara otrzymuje kontekst właściciela `None`, dlatego w skrypcie avatara każde powiązanie, które wywołuje `CheckAccess`, zgłasza wyjątek. Szczegóły przedstawia [sekcja o kontekście skryptu na stronie Uprawnienia](permissions.md#layer-2-the-script-context).

Skrypty WASM w grze nie obsługują pól typu `ScriptableObject`, więc wspólne dane przechowuj w serializowanych polach komponentu `WasmBehaviour`.

Atrybut `[DefaultExecutionOrder]` nie zmienia kolejności wykonywania skryptów względem wbudowanych systemów Unity lub CVR. Nie zakładaj też określonej kolejności wykonywania komponentów skryptu w obrębie jednej maszyny wirtualnej. Aby wykonać kod po wszystkich pozostałych operacjach, użyj `PostUpdate`, `PostLateUpdate` albo `PostFixedUpdate`. Reguły opisuje sekcja [Kolejność wykonywania zdarzeń](events.md#execution-order).

Komponent `Animator` nie może animować pól w komponencie `WasmBehaviour`, więc zmieniaj ich stan, wywołując metody ze skryptu.

Korutyny uruchamiane przez `StartCoroutine` i operacje asynchroniczne działają na jedynym wątku WASM. Oczekiwanie na operację asynchroniczną nie oddaje sterowania do Unity. Zadania cykliczne wykonuj w `Update` lub `FixedUpdate`.

## Kontrola projektu przed budowaniem [#before-you-build]

Sprawdź, czy obiekt główny ma komponent `CCKWasmProjectDescriptor` i czy każdy typ wskazany przez `MonoScript` dziedziczy po `WasmBehaviour` oraz jest zadeklarowany jako `partial`. Sprawdź również, czy skrypt nie korzysta z niedostępnych interfejsów, takich jak `Application`, `System.IO` i `System.Net`, oraz czy w skrypcie propa lub avatara nie ma wywołań zarezerwowanych dla światów. Wykaz zawiera strona [Niedostępne API](api/not-exposed.md). Upewnij się też, że skrypt nie polega na niedostępnych zdarzeniach Unity opisanych wyżej.

Stan, który ma zostać zachowany przy uruchomieniu gry, przechowuj w polach objętych domyślną serializacją lub oznaczonych atrybutem `[WasmSerialized]`. Każdy obiekt GameObject służący do tworzenia instancji podczas gry musi już znajdować się na głównej scenie, choć może pozostać nieaktywny. Sprawdź, czy komponent `WasmBehaviour` nie zawiera pól typu `ScriptableObject`.

## Kod źródłowy [#source]

| Źródło | Zawartość |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Klasa bazowa skryptów WASM, wywodząca się z `MonoBehaviour`. Zawiera także puste implementacje metod `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` i `OnConnectedToServer`. |
| Przestrzeń nazw `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Pola deskryptora projektu (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Szablon pliku tworzonego poleceniem `Assets > Create > CVR Wasm Behavior (C#)`. |

## Powiązane strony [#related]

[Zdarzenia](events.md) zbierają wszystkie zdarzenia wraz z sygnaturami, a [Uprawnienia](permissions.md) wyjaśniają, w jakich sytuacjach wywołanie zgłasza `WasmAccessDeniedException`. Strona [Proces budowania modułu](build-pipeline.md) opisuje, co dzieje się po uruchomieniu budowania w CCK.
