---
title: Uprawnienia świata
description: "Prośby o dodatkowe uprawnienia skryptu świata (rzeczywiste ID użytkowników, miejsce na pliki, pliki gracza), widok gracza i obsługa odpowiedzi."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Skrypt świata może poprosić gracza o kilka dodatkowych uprawnień, które pozwalają pobierać rzeczywiste identyfikatory użytkowników, przechowywać pliki w ramach określonego limitu miejsca oraz odczytywać pliki umieszczone przez gracza w katalogu przechowywania plików danego świata. Skrypt składa wniosek za pomocą `WorldPermissions.Request`, gracz podejmuje decyzję na stronie w szybkim menu, a skrypt otrzymuje odpowiedź w zdarzeniu `OnWorldPermissionsChanged`. O uprawnienia mogą występować tylko skrypty świata, a świat powinien działać również wtedy, gdy gracz odmówi zgody.

## Możliwości wynikające z poszczególnych uprawnień [#what-each-permission-unlocks]

Uprawnienia to pola klasy `WasmScripting.WorldPermissions`. Wartości domyślne to początkowe wartości pól obiektu utworzonego za pomocą `new WorldPermissions()`.

| Pole | Typ | Wartość domyślna | Co umożliwia | Bez uprawnienia |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` zwraca rzeczywisty identyfikator użytkownika każdego gracza. | `GetUserId()` zwraca `00000000-0000-0000-0000-000000000000` dla wszystkich graczy. `GetUsername()` działa niezależnie od uprawnienia. |
| `FileStorageApiAllowed` | `bool` | `false` | API [Przechowywanie plików](file-storage.md). | Każde wywołanie `FileStorage` poza `GetTotalCapacity()` zgłasza wyjątek z komunikatem zaczynającym się od `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Odczyt plików skopiowanych przez gracza do katalogu przechowywania plików świata. W aktualnym buildzie gry umożliwia również tworzenie nowych plików za pomocą `WriteFile`. | Próba odczytu lub usunięcia pliku o nazwie, pod którą nie ma zapisanego pliku, zgłasza `ArgumentNullException`, podobnie jak pierwszy zapis nowego pliku. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | Limit miejsca w bajtach na wszystkie dane zapisane przez świat. | Świat, dla którego gracz nigdy nie zatwierdził ustawień uprawnień, ma limit równy 0. |
| `HttpApiAllowed` | `bool` | `false` | Na razie nic. Aktualny build gry nie udostępnia skryptom API HTTP, a gra jedynie zapisuje wybór gracza. | |
| `HttpAllowedDomains` | `string[]` | `null` | Na razie nic. Gra pokazuje graczowi domeny i zapisuje je wraz z jego decyzją. Każdy wpis musi zaczynać się od `https://`. | |

Decyzja w sprawie dostępu do identyfikatorów użytkowników wykracza poza skrypt samego świata. Wynik `Player.GetUserId()` zależy od ustawień uprawnień aktualnie wczytanego świata. Gdy świat otrzyma dostęp do rzeczywistych identyfikatorów, prop na tym samym kliencie również je otrzymuje.

## Wnioskowanie o uprawnienia [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Ustaw w obiekcie `WorldPermissions` uprawnienia potrzebne światu i przekaż go do `Request`. Pozostałe pola zachowują wartości domyślne, więc wniosek o miejsce na pliki obejmuje też domyślny limit 4 MB.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request` natychmiast kończy działanie. Odpowiedź gracza dociera do skryptu dopiero przez `OnWorldPermissionsChanged`. Jeśli gracz zignoruje prośbę, odpowiedź w ogóle nie nadejdzie. O wyświetleniu okna z prośbą o uprawnienia decydują poniższe reguły.

| Reguła | Znaczenie dla skryptu |
| --- | --- |
| Najwyżej jedna prośba na wczytanie świata | Pierwszy wniosek, który otwiera okno z prośbą o uprawnienia, wyczerpuje limit dla danego wczytania świata. Każde kolejne wywołanie `Request` podczas tej samej wizyty pozostaje bez efektu, nawet jeśli dotyczy innych uprawnień. Ponowne dołączenie do świata rozpoczyna nowe wczytanie. |
| Brak prośby przy identycznych ustawieniach | Jeśli wniosek dokładnie odpowiada zapisanej decyzji gracza dla tego świata (wszystkie flagi, limit miejsca i lista domen), okno się nie otwiera. Każda różnica otwiera okno, również wniosek o mniejszy zakres uprawnień. |
| Zapamiętywanie decyzji dla danego świata | Gra zapisuje odpowiedź dla danego świata i odczytuje ją przy każdej kolejnej wizycie, również po ponownym uruchomieniu gry. |
| Wniosek w `Start` lub później | Gra zeruje limit jednej prośby na wczytanie i odczytuje zapisane decyzje dopiero po zakończeniu wczytywania świata. Wniosek złożony w `Awake` lub podczas wywołania `OnWorldPermissionsChanged` przy wczytywaniu świata może zostać pominięty, jeśli poprzedni świat wyświetlił już prośbę. |
| Limit miejsca zgodny z wartościami na suwaku | Suwak w oknie z prośbą przyjmuje wyłącznie ustalone wartości, a odpowiedź gracza zapisuje wartość najbliższą tej z wniosku. Jeśli wnioskowany limit nie jest dostępny na suwaku, zapisana decyzja nigdy nie będzie odpowiadać wnioskowi i gracz otrzyma prośbę przy każdej wizycie. |
| Wpisy domen zaczynające się od `https://` | Pusty wpis lub inny schemat adresu sprawia, że `Request` zgłasza wyjątek z komunikatem `only https protocol is allowed in http api` i nie wyświetla okna. Ponieważ okno się nie pojawiło, można poprawić listę i ponowić wniosek podczas tej samej wizyty. |

Dostępne limity to 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 i 768 KB, te same wartości w MB oraz 1, 2, 3, 4, 6, 8, 12 i 16 GB, przy czym 1 KB to 1024 bajty. Wśród nich jest domyślny limit 4 MB, a także `64 * 1024`.

Gra zapisuje również częściowe zgody bez zmian. Jeśli gracz wyłączył którąś z opcji, przy kolejnej wizycie jego decyzja różni się od wniosku, więc gracz otrzymuje prośbę ponownie, raz na wizytę. Zwykle jest to pożądane zachowanie. Aby ograniczyć się do jednorazowej prośby, pomiń wniosek, jeśli gracz już udzielił odpowiedzi.

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## Widok gracza [#what-the-player-sees]

Wniosek otwiera szybkie menu z oknem zatytułowanym „World Requesting Permissions” i komunikatem „This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?”. Okno zawiera dwa przyciski, Review i Ignore.

Ignore zamyka menu. Gra niczego nie zapisuje ani nie powiadamia skryptu, więc brak odpowiedzi należy traktować jako odmowę na czas bieżącej wizyty. Review otwiera stronę „Configure World Permissions”, która pod tytułem pokazuje identyfikator świata oraz wyjaśnienie, że przełączniki są początkowo ustawione zgodnie z zaleceniami świata.

| Element sterujący | Działanie |
| --- | --- |
| User Identity | Ustawia `AccessUserIdentity`. Podpowiedź informuje, że uprawnienie dotyczy również nazwy użytkownika, ale ograniczenie dostępu obejmuje wyłącznie jego identyfikator. |
| File Storage | Ustawia `FileStorageApiAllowed`. |
| Read User Files | Ustawia `FileStorageReadRawFiles`. Opcja jest wyszarzona, gdy File Storage jest wyłączone. |
| Open Storage Folder | Otwiera katalog `LocalStorage` świata w Eksploratorze plików (pod Protonem w menedżerze plików Wine). |
| File Storage Limit | Suwak z ustalonymi wartościami limitu miejsca, przedstawianymi w postaci tekstu, np. „4 MB”. Jest wyszarzony, gdy File Storage jest wyłączone. |
| HTTPS Requests | Ustawia `HttpApiAllowed`, a pod przełącznikiem wyświetla domeny wymienione we wniosku. |
| Apply | Zapisuje decyzje dla danego świata i przekazuje je skryptowi. |

Początkowo wszystkie przełączniki odpowiadają wnioskowi, ale przed naciśnięciem Apply gracz może dowolnie je przestawić oraz zwiększyć lub zmniejszyć limit za pomocą suwaka. Odpowiedź może więc oznaczać pełną zgodę, częściową zgodę (miejsce na pliki bez Read User Files lub limit niższy od wnioskowanego) bądź całkowitą odmowę. Skrypt musi obsługiwać każdy z tych przypadków.

## Otrzymywanie odpowiedzi w skrypcie [#when-your-script-learns-the-answer]

Zdefiniuj jedną z dwóch postaci funkcji obsługi zdarzenia w dowolnym komponencie skryptu `WasmBehaviour` w świecie.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

Zdarzenie uruchamia się raz podczas wczytywania świata i przekazuje zapisane dla niego decyzje danego gracza (wszystkie opcje wyłączone i limit równy 0, jeśli gracz nigdy nie odpowiedział). Następnie uruchamia się za każdym razem, gdy gracz naciśnie Apply w ustawieniach uprawnień tego świata, zarówno po wyświetleniu prośby, jak i później z poziomu menu. Zdarzenie dociera do każdego komponentu skryptu, który definiuje jego obsługę, również na nieaktywnych obiektach. Gra aktualizuje `WorldPermissions.CurrentPermissions` przed zdarzeniem, a opcjonalny parametr funkcji obsługi wskazuje ten sam obiekt. Do pierwszego wywołania `CurrentPermissions` zawiera domyślne wartości klasy podane w pierwszej tabeli.

Podczas obsługi zdarzenia nowa decyzja już obowiązuje w `FileStorage`, więc można od razu wczytać zapis. Wyjątkiem jest `Player.GetUserId()`. Gdy zdarzenie wywołano po naciśnięciu Apply przez gracza, `GetUserId()` nadal zwraca wyniki zgodne z poprzednią decyzją, aż do zakończenia obsługi zdarzenia. Odczytaj identyfikatory użytkowników klatkę później, np. ustawiając flagę, na którą zareaguje `Update`.

Przechwytuj wyjątki wewnątrz funkcji obsługi tego zdarzenia. Przy większości zdarzeń gra przechwytuje i zapisuje w logu wyjątki, które wydostaną się z kodu skryptu. W tym przypadku wywołanie zatrzymuje się na skrypcie zgłaszającym wyjątek, a kolejne skrypty nie otrzymują zdarzenia (`WorldPermissions.CurrentPermissions` zawiera już nową decyzję). W logu pojawia się `TrapException` bez pierwotnego wyjątku ani jego komunikatu. Skrypty nadal działają i otrzymują kolejne zdarzenia, ale jeśli do wyjątku dojdzie po naciśnięciu Apply przez gracza, `Player.GetUserId()` zwraca wyniki zgodne z poprzednią decyzją aż do ponownego wczytania świata.

## Późniejsza zmiana lub cofnięcie zgody [#changing-or-revoking-a-choice-later]

Gracz może zmienić odpowiedź w dowolnej chwili. W menu głównym otwórz stronę szczegółów świata i naciśnij Permissions. Otworzy się ta sama strona z zapisanymi decyzjami, a przycisk Apply stanie się dostępny po zmianie ustawień. Jeśli gracz przebywa w tym świecie, skrypt od razu otrzymuje `OnWorldPermissionsChanged`.

Dotyczy to również cofnięcia uprawnień. Po wyłączeniu File Storage każde wywołanie `FileStorage` ponownie zgłasza wyjątek. Zatrzymaj więc zapisywanie danych już w funkcji obsługi zdarzenia, zanim kolejny zapis zakończy się błędem.

## Propy i avatary [#props-and-avatars]

API jest dostępne w propach i avatarach, ale ma tam ograniczoną przydatność. Wywołanie `Request` kompiluje się i kończy działanie bez wyświetlenia prośby ani zgłoszenia wyjątku. Prop nigdy nie otrzymuje `OnWorldPermissionsChanged`, więc jego `CurrentPermissions` zachowuje domyślne wartości klasy. Tak samo zachowują się kopie avatara u innych graczy. Na kliencie gracza korzystającego z avatara aktualny build gry przekazuje do avatara zdarzenie świata `OnWorldPermissionsChanged`, więc jego `CurrentPermissions` odzwierciedla decyzje dotyczące świata. Avatar nadal nie może prosić o uprawnienia ani używać `FileStorage`. Jeśli kod jest wspólny dla różnych typów zawartości, obejmij część dotyczącą uprawnień dyrektywą `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Testowanie [#testing]

Gra zapisuje odpowiedź w pliku `WasmPermissions.json` w katalogu świata, obok katalogu `LocalStorage` używanego do przechowywania plików.

| System | Katalog |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux z Protonem | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` wewnątrz biblioteki Steam, w której znajduje się gra |

Identyfikator świata widnieje pod tytułem strony uprawnień. Sesja Build & Test korzysta z identyfikatora nadawanego przez CCK osobno dla buildu testowego, więc sesje testowe mają własne decyzje dotyczące uprawnień i własne pliki, niezależne od identyfikatora opublikowanego świata.

1. Uruchom Build & Test dla świata i odpowiedz na prośbę o uprawnienia.
2. Opuść świat, usuń `WasmPermissions.json` (lub cały katalog świata, jeśli mają też zniknąć zapisy) i wczytaj świat ponownie. Gra odczytuje plik podczas wczytywania świata, więc usunięcie go w trakcie wizyty nie zmienia niczego aż do kolejnego wczytania.
3. Powtórz test dla każdej odpowiedzi: Apply ze wszystkimi opcjami włączonymi, Apply z włączonym File Storage i wyłączonym Read User Files, Apply ze wszystkimi opcjami wyłączonymi, wybór limitu niższego od wnioskowanego oraz Ignore.
4. W opublikowanym świecie zmień decyzję na stronie szczegółów świata podczas pobytu w nim i sprawdź, czy skrypt reaguje na zmianę.

Zapisz w logu informacje otrzymane w zdarzeniu, np. `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, ponieważ gra sama nie zapisuje w logu niczego na temat prośby o uprawnienia. Strona [Błędy kompilacji i debugowanie](errors-and-debugging.md#where-the-log-is) wskazuje lokalizację logu.

## Kompletny przykład [#complete-example]

Ten skrypt świata zapamiętuje głośność muzyki między wizytami. Bez zgody na przechowywanie plików nadal działa, lecz głośność przy następnej wizycie wraca do wartości początkowej, a etykieta tekstowa wyjaśnia graczowi przyczynę. Gdy gracz zezwoli na przechowywanie plików, ale wyłączy Read User Files, skrypt może aktualizować istniejący zapis, jednak w aktualnym buildzie gry nie może utworzyć nowego, o czym również informuje. Wartość wybrana przez gracza przed przyznaniem uprawnień zostaje zachowana i zapisana po otrzymaniu zgody. Gdy zapis się nie powiedzie (limit jest za mały lub gracz przed chwilą cofnął zgodę), skrypt zapisuje błąd w logu, a suwak nadal działa.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

Podłącz zdarzenie On Value Changed komponentu Slider interfejsu użytkownika do `SetVolume`, a w panelu Inspector przypisz źródło dźwięku muzyki i etykietę tekstową. Następnie przeprowadź powyższe testy. Suwak powinien działać niezależnie od odpowiedzi, a jedynie pełna zgoda powinna przywracać głośność przy następnej wizycie.

## Powiązane strony [#related]

[Przechowywanie plików](file-storage.md) opisuje API dostępne po przyznaniu tych uprawnień, limit miejsca i szczegóły działania w aktualnym buildzie gry. [Uprawnienia i kontrola dostępu](permissions.md) omawia sprawdzanie dostępu, któremu podlega każdy skrypt niezależnie od decyzji gracza, a [Komunikacja sieciowa](networking.md) nie wymaga żadnych dodatkowych uprawnień.
