---
title: Pierwszy skrypt WASM w ChilloutVR
description: 'Tworzenie, budowanie i uruchamianie pierwszego skryptu WASM w ChilloutVR, który zapisuje w logu gry komunikat "Hello, world!".'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

W tym przykładzie powstaje skrypt zapisujący komunikat w logu gry. Wystarczy utworzyć skrypt dziedziczący po `WasmBehaviour`, dodać go do obiektu w świecie, zbudować świat za pomocą Build & Test i odszukać komunikat w logu. Osobie znającej podstawy pisania skryptów w Unity zajmie to kilka minut, poza jednorazowym pobraniem narzędzi.

## Wymagania [#what-you-need]

Potrzebny jest ChilloutVR z gałęzi beta public-scripting (działa też public-nightly). Na domyślnej gałęzi gra usuwa skrypty WASM ze wszystkich wczytywanych światów, propów i avatarów, więc skrypt się nie uruchomi. W Unity potrzebny jest projekt z ChilloutVR CCK i pakietem do pisania skryptów WASM. Wymagana jest wersja edytora od 2021.3.19f1 do 2022.3.61f1 na Windowsie lub Linuksie, z platformą docelową ustawioną na Windows. CCK odrzuca pozostałe wersje edytora z komunikatem "Unity version '...' is not supported." Na Linuksie dodaj moduł Windows Build Support zgodnie z instrukcją na stronie [Linux](/linux). CCK z obsługą WASM nadal jest w fazie zamkniętych testów, a jego API zmienia się między wydaniami.

Pierwsze budowanie wymaga połączenia z internetem i kilku minut na pobranie narzędzi kompilacji. Kolejne zajmują kilka sekund.

## Krok 1. Utworzenie skryptu [#step-1-create-the-script]

W oknie Project wybierz Create > CVR Wasm Behavior (C#) i nadaj plikowi nazwę `HelloWorld`. Otwórz plik i dodaj w metodzie `Start` wywołanie zapisujące komunikat w logu.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Istotne są trzy elementy szablonu. Dyrektywa `using WasmScripting;` udostępnia klasę `WasmBehaviour` oraz atrybuty. Zapis `: WasmBehaviour` zastępuje dziedziczenie po `MonoBehaviour`, którego skrypty nie mogą używać. Modyfikator `partial` jest wymagany, ponieważ podczas budowania powstaje druga część definicji klasy. Znacznik `[HelloWorld]` na początku komunikatu ułatwia wyszukiwanie w logu, ponieważ gra nie podaje, który skrypt zapisał dany wpis.

## Krok 2. Dodanie skryptu do zawartości [#step-2-put-it-in-your-content]

Do pierwszego testu użyj świata. W obecnym buildzie gry Build & Test nie przywołuje propów (ChilloutVR wyświetla komunikat "Loading local test prop", ale prop się nie pojawia), a niemal każde wywołanie w skrypcie avatara zgłasza wyjątek (patrz [Skrypty avatarów](permissions.md#avatar-scripts)). Aby przetestować skrypt propa, prześlij prop i przywołaj go.

1. Zaznacz obiekt na scenie świata. Może to być pusty obiekt.
2. W panelu Inspector wybierz Add Component, wyszukaj `HelloWorld` i dodaj komponent.

Dodatkowa konfiguracja nie jest potrzebna. CCK wykryje skrypt podczas budowania.

## Krok 3. Budowanie i testowanie [#step-3-build-and-test]

1. Otwórz panel sterowania CCK i wybierz świat.
2. Zmień tryb budowania na Local Test i kliknij Build & Test.
3. Podczas pierwszego budowania poczekaj, aż na pasku postępu pojawią się kolejno komunikaty "Installing .NET SDK", "Installing WASI SDK" i "Installing CCK Wasm Module". Następnie rozpoczyna się etap "Compiling Wasm", po którym ChilloutVR uruchamia się z przygotowaną zawartością.

Jeśli budowanie się nie powiedzie, czerwone wpisy w konsoli Unity wskazują przyczynę. Sposób ich odczytywania opisano na stronie [Budowanie](build-pipeline.md#where-build-errors-appear).

## Krok 4. Odszukanie komunikatu [#step-4-find-your-message]

Nie trzeba dołączać do żadnej instancji. ChilloutVR opuszcza bieżącą instancję i wczytuje świat do lokalnej instancji testowej, w której znajduje się tylko lokalny gracz. Gra wyświetla przy tym komunikat "Loading local test world". Skrypt wykonuje `Start` zaraz po wczytaniu świata. Otwórz log gry i wyszukaj `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

Na Windowsie log to plik `Player.log` w folderze `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. W Protonie znajduje się w tym samym folderze wewnątrz prefiksu Proton gry, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. W grze folder logów otwiera się przez Settings > Support > Open Logs Folder. Przy każdym uruchomieniu gra tworzy nowy log, więc sprawdź go przed ponownym uruchomieniem. Więcej informacji na temat odczytywania logu zawiera strona [Błędy kompilatora i debugowanie](errors-and-debugging.md).

## Dalsza dokumentacja [#what-to-read-next]

Strona [Tworzenie skryptów](authoring.md) omawia reguły dotyczące klas skryptów i współpracę między skryptami. Strona [Zdarzenia](events.md) wymienia wszystkie zdarzenia, które można obsłużyć, takie jak `Update`, `OnPlayerJoined` i zdarzenia koliderów w trybie Is Trigger, a strona [Zakres dostępu skryptu](permissions.md) wyjaśnia, dlaczego niektóre wywołania zgłaszają wyjątki. Strona [Cykl życia skryptu WASM](runtime-lifecycle.md) opisuje kolejność wykonywania kodu i wskazuje, na których klientach jest on uruchamiany.

Strona [Przykłady](/wasm/examples/) prowadzi od tego prostego skryptu do kompletnego systemu wyścigów. Strona [Rozwiązywanie problemów](troubleshooting.md) omawia typowe trudności przy pierwszych próbach, gdy budowanie sprawia wrażenie zatrzymanego, typ kompiluje się w Unity, ale nie podczas budowania, lub skrypt kompiluje się, lecz nic nie robi.
