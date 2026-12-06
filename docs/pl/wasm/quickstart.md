---
title: Pierwszy skrypt WASM w ChilloutVR
description: 'Tworzenie, budowanie i uruchamianie pierwszego skryptu WASM, który zapisuje w logu gry komunikat "Hello, world!".'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Przygotowanie pierwszego skryptu WASM w ChilloutVR zaczyna się od instalacji pakietu CCK Wasm i dodania komponentu `CCKWasmProjectDescriptor` do obiektu głównego zawartości. Po napisaniu skryptu dziedziczącego po `WasmBehaviour`, który zapisuje w logu komunikat „Hello, world!”, pozostaje zbudować i przesłać zawartość. Osobie, która pisała już skrypty w Unity, cała procedura zajmuje mniej niż pięć minut.

## Wymagania [#what-you-need]

Projekt wymaga wersji Unity zgodnej z CVR CCK oraz zaimportowanego pakietu `CVR.CCK.Wasm`. Przy pierwszym budowaniu potrzebne jest też połączenie z internetem, ponieważ CCK pobiera wersję zapoznawczą pakietu .NET 10 SDK, WASI SDK 25 i moduł CCK WASM 0.0.86. Zapisuje je w katalogu `ChilloutVR/CVRBuildTools/` w folderze lokalnych danych aplikacji.

## Dostępność WASM [#status]

Skrypty WASM działają już na gałęzi public-scripting, która podąża za wydaniem stabilnym, oraz na gałęzi public-nightly. Wersja CCK potrzebna do ich zbudowania nadal jest dostępna tylko na zaproszenie w ramach zamkniętych testów. Docelowo obsługa WASM ma zastąpić skrypty Lua w ChilloutVR.

## Krok 1. Utworzenie skryptu [#step-1-create-the-script]

Wybierz w Unity polecenie `Assets > Create > CVR Wasm Behavior (C#)` i nadaj plikowi nazwę `HelloWorld.cs`. Nowy plik zawiera poniższy szablon skryptu.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Trzy elementy szablonu określają, jak skrypt korzysta z API i mechanizmu serializacji WASM.

| Element | Rola w skrypcie |
| --- | --- |
| `using WasmScripting;` | Udostępnia w pliku nazwy z przestrzeni, w której zdefiniowano `WasmBehaviour` i atrybuty serializacji. |
| `: WasmBehaviour` | To klasa bazowa wszystkich skryptów WASM. Żaden z nich nie dziedziczy bezpośrednio po `MonoBehaviour`. |
| `partial` | Klasa musi mieć ten modyfikator, ponieważ podczas budowania generator kodu serializacji tworzy drugą część jej definicji. |

## Krok 2. Zapis powitania w logu [#step-2-say-hello]

Dodaj w metodzie `Start()` wywołanie, które zapisze komunikat w logu.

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

Wywołanie `Debug.Log(string)` korzysta z mechanizmu logowania ChilloutVR. W trybie Play Mode komunikat pojawia się w konsoli Unity, a po uruchomieniu skryptu w grze trafia do logu klienta.

## Krok 3. Dodanie skryptu do obiektu GameObject [#step-3-attach-to-a-gameobject]

1. Dodaj do sceny podstawową bryłę, wybierając polecenie `GameObject > 3D Object > Cube`.
2. Zaznacz utworzony obiekt.
3. Kliknij Add Component w panelu Inspector, wyszukaj komponent `HelloWorld` i dodaj go do obiektu.

## Krok 4. Dodanie deskryptora zawartości [#step-4-wire-a-content-descriptor]

Obiekt GameObject na szczycie hierarchii avatara, propa lub świata musi mieć komponent `CCKWasmProjectDescriptor`. Do pierwszej próby użyj propa lub świata, ponieważ w obecnej wersji klienta każde wywołanie sprawdzające dostęp kończy się w skrypcie avatara wyjątkiem. Dotyczy to niemal wszystkich wywołań Unity. Szczegóły opisano na stronie [Uprawnienia](permissions.md#layer-2-the-script-context). Wywołanie `Debug.Log` nie sprawdza dostępu, więc ten przykład zadziała także na avatarze, choć kolejny skrypt prawdopodobnie już tam nie zadziała.

1. Zaznacz obiekt główny zawartości.
2. Wybierz Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Pozostaw ustawienia domyślne, ponieważ CCK sam wykrywa komponenty `WasmBehaviour` podczas budowania.

Umieść obiekt GameObject ze skryptem `HelloWorld` bezpośrednio pod obiektem głównym zawartości, jeśli jeszcze nie znajduje się w tym miejscu hierarchii.

## Krok 5. Budowanie i przesyłanie zawartości [#step-5-build]

Zbuduj zawartość, korzystając ze standardowej procedury w CCK. W przypadku propa zaznacz komponent `CVRSpawnable` i kliknij Upload, a w przypadku avatara lub świata użyj odpowiedniego przycisku przesyłania. Przy pierwszym budowaniu w konsoli Unity pojawiają się paski postępu `Installing .NET SDK` i `Installing WASI SDK`, a jednorazowa instalacja trwa kilka minut. Przy kolejnych próbach CCK korzysta z pamięci podręcznej, więc budowanie zajmuje kilka sekund.

CCK zapisuje wynik w pliku `Assets/WasmModule.wasm` i dodaje do obiektu głównego zawartości komponent `WasmVMAnchor`, który wskazuje ten plik.

## Krok 6. Sprawdzenie logu [#step-6-see-the-log]

Dołącz do instancji z przygotowaną zawartością. ChilloutVR wczyta moduł WASM i wywoła `Start`, po czym w logu klienta powinien pojawić się poniższy komunikat. W przypadku próby w trybie Play Mode sprawdź konsolę Unity.

```text
Hello, world!
```

## Dalsza dokumentacja [#what-to-read-next]

Pełny proces pracy ze skryptami, atrybuty serializacji i pola deskryptora opisano w rozdziale [Tworzenie skryptów](authoring.md). Strona [Zdarzenia](events.md) wymienia pozostałe zdarzenia dostępne dla skryptów, między innymi `Update`, `OnPlayerJoined` i zdarzenia koliderów w trybie Is Trigger. Rozdział [Uprawnienia](permissions.md) wyjaśnia, dlaczego niektóre wywołania zgłaszają wyjątki i jak uwzględniać ograniczenia środowiska izolowanego w kodzie.

Rozdział [Przykłady](/wasm/examples/) przedstawia kolejne etapy tworzenia kompletnego systemu wyścigów, a strona [Wydajność](performance.md) omawia sposoby utrzymania wydajności w miarę rozbudowy skryptu.

## Rozwiązywanie problemów [#if-something-went-wrong]

Strona [Rozwiązywanie problemów](troubleshooting.md) omawia typowe trudności przy pierwszych próbach, od pobierania, które zatrzymuje się przy pierwszym budowaniu, po skrypt, który kompiluje się poprawnie, lecz nie daje żadnego efektu ani komunikatu o błędzie. Obejmuje też komunikat `error CS0103` zgłaszany dla pozornie zaimportowanego typu oraz wyjątek `WasmAccessDeniedException`.
