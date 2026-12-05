---
title: Pierwszy skrypt WASM
description: 'Napisz, skompiluj i uruchom swój pierwszy skrypt WASM w ChilloutVR, który zapisze w logu komunikat "Hello, world!".'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

W tym poradniku uruchomisz swój pierwszy skrypt WASM w ChilloutVR. Zainstalujesz pakiet CCK Wasm, dodasz `CCKWasmProjectDescriptor` do głównego obiektu zawartości, napiszesz `WasmBehaviour` zapisujący „Hello, world!” w logu, a potem skompilujesz i prześlesz zawartość. Jeśli masz już za sobą pisanie skryptów w Unity, zajmie ci to mniej niż pięć minut.

## Czego potrzebujesz

Użyj wersji Unity zgodnej z CVR CCK i zaimportuj do projektu pakiet `CVR.CCK.Wasm`. Przy pierwszej kompilacji potrzebujesz też połączenia z internetem. Proces kompilacji pobierze wersję zapoznawczą .NET 10 SDK, WASI SDK 25 oraz moduł CCK WASM 0.0.86 do katalogu `ChilloutVR/CVRBuildTools/` w folderze lokalnych danych aplikacji.

## Stan prac

Skrypty WASM działają już w grze na gałęzi public-scripting, która podąża za wydaniem stabilnym, oraz na gałęzi public-nightly. CCK z obsługą WASM, którego potrzebujesz do kompilacji, nadal przechodzi zamknięte testy dostępne tylko na zaproszenie. Docelowo WASM ma zastąpić skrypty Lua w ChilloutVR.

## Krok 1. Utwórz skrypt

W Unity wybierz `Assets > Create > CVR Wasm Behavior (C#)` i nazwij plik `HelloWorld.cs`. Unity utworzy skrypt na podstawie tego szablonu.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Zwróć uwagę na trzy elementy szablonu.

| Element | Do czego służy |
| --- | --- |
| `using WasmScripting;` | Importuje przestrzeń nazw, w której są `WasmBehaviour` i atrybuty serializacji. |
| `: WasmBehaviour` | Każdy skrypt WASM dziedziczy po tej klasie, bez bezpośredniego dziedziczenia po `MonoBehaviour`. |
| `partial` | Jest wymagane, bo generator serializacji tworzy podczas kompilacji drugą część klasy. |

## Krok 2. Zapisz powitanie w logu

W `Start()` dodaj wywołanie zapisujące komunikat w logu.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)` jest powiązane z systemem logów ChilloutVR, więc w trybie Play Mode komunikat trafi do konsoli Unity, a w grze do logu klienta.

## Krok 3. Dodaj skrypt do obiektu GameObject

1. Wstaw do sceny prostą bryłę poleceniem `GameObject > 3D Object > Cube`.
2. Zaznacz ją.
3. W panelu Inspector kliknij Add Component, wyszukaj `HelloWorld` i dodaj go.

## Krok 4. Dodaj deskryptor zawartości

Główny obiekt GameObject twojej zawartości (awatar, rekwizyt lub świat) musi mieć `CCKWasmProjectDescriptor`. Do pierwszej próby użyj rekwizytu lub świata. W obecnej wersji klienta skrypty awatara zgłaszają wyjątek przy każdym wywołaniu, które sprawdza dostęp, czyli przy niemal każdym wywołaniu Unity. Zobacz [Uprawnienia](permissions.md#layer-2-the-script-context). `Debug.Log` nie sprawdza dostępu, więc ten przykład zadziała także na awatarze, ale następny skrypt, który wypróbujesz, może już nie zadziałać.

1. Zaznacz główny obiekt zawartości.
2. Wybierz Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Zostaw wartości domyślne. Podczas kompilacji CCK automatycznie znajdzie twoje komponenty `WasmBehaviour`.

Jeśli obiekt GameObject ze skryptem `HelloWorld` nie jest jeszcze obiektem potomnym głównego obiektu zawartości, przenieś go pod ten obiekt w hierarchii.

## Krok 5. Skompiluj zawartość

Skorzystaj ze standardowego przesyłania w CCK. W przypadku rekwizytu zaznacz `CVRSpawnable` i kliknij Upload. Przy awatarze lub świecie użyj odpowiadającego mu przycisku przesyłania. Przy pierwszej kompilacji Unity wyświetli paski postępu `Installing .NET SDK` i `Installing WASI SDK`. Ta jednorazowa instalacja zajmie kilka minut. Kolejne kompilacje korzystają z pamięci podręcznej i kończą się po kilku sekundach.

Wynik kompilacji znajdziesz w `Assets/WasmModule.wasm`. Do głównego obiektu zawartości zostanie dodany `WasmVMAnchor` wskazujący na ten plik.

## Krok 6. Sprawdź log

Gdy dołączysz do instancji ze skompilowaną zawartością, ChilloutVR wczyta moduł WASM i wywoła `Start`. W logu klienta (lub w konsoli Unity, jeśli testujesz w trybie Play Mode) powinien pojawić się ten komunikat.

```text
Hello, world!
```

## Co dalej

[Tworzenie skryptów](authoring.md) opisuje cały proces, atrybuty serializacji i pola deskryptora. Na stronie [Zdarzenia](events.md) znajdziesz pozostałe zdarzenia, które możesz obsłużyć (`Update`, `OnPlayerJoined`, zdarzenia wyzwalaczy i inne). Strona [Uprawnienia](permissions.md) wyjaśnia, dlaczego niektóre wywołania zgłaszają wyjątki i jak pisać kod z uwzględnieniem ograniczeń środowiska.

[Przykłady](/wasm/examples/) prowadzą krok po kroku do kompletnego systemu wyścigów. Strona [Wydajność](performance.md) pokazuje, jak utrzymać sprawne działanie skryptu w miarę jego rozbudowy.

## Gdy coś pójdzie nie tak

Na stronie [Rozwiązywanie problemów](troubleshooting.md) znajdziesz typowe problemy przy pierwszych próbach. Są to między innymi zawieszenie pobierania przy pierwszej kompilacji, `error CS0103` dla typu, który wydaje się zaimportowany, `WasmAccessDeniedException` oraz skrypt, który się kompiluje, ale nic nie robi i nie zgłasza błędów.
