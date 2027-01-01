---
title: Dokumentacja API
description: "API WASM ChilloutVR: dostępność wywołań według typów w światach, propach i avatarach, obiekty dopuszczone do modyfikacji i odrzucone wywołania."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "fabb4a393921"
---

Oprócz zwykłego kodu C# skrypty `WasmBehaviour` mogą korzystać z API ChilloutVR, narzędzi pomocniczych w `WasmScripting` i znacznej części API Unity. Strona opisuje zakres każdego z nich, znaczenie oznaczeń dostępności w dokumentacji typów, zasady modyfikowania obiektów i zachowanie składowych niedostępnych w danym skrypcie.

Ta część dokumentacji dotyczy CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86 dla CCK) i buildu gry public-scripting z 2027-01-01 (build 27823568).

## Dostępne API [#what-you-can-call]

| Grupa | Przestrzenie nazw | Zawartość | Dokumentacja |
| --- | --- | --- | --- |
| API ChilloutVR | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput` oraz `Networking` i `SendType` (w `CVR` w buildzie, a w Unity w `WasmScripting`, dlatego należy zaimportować obie przestrzenie nazw) | [API CVR](cvr-bindings.md) |
| Narzędzia pomocnicze do pisania skryptów | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` oraz atrybuty serializacji i zdarzeń | [API CVR](cvr-bindings.md), [BufferReader i BufferWriter](buffer-reader-writer.md), [Atrybuty C# w skryptach WASM](available-attributes.md) |
| API Unity | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Około 320 typów obejmujących transformacje, fizykę, renderowanie, dźwięk, animację, interfejs, tekst i nawigację | [Zakres API UnityEngine](unity-surface.md), [Dokumentacja typów](/wasm/api/types/), [Wykaz powiązań API](bindings-surface.mdx) |
| Zwykły kod C# | `System` i pozostała część .NET | Obliczenia, ciągi znaków, kolekcje, LINQ oraz typy wartościowe Unity, takie jak `Vector3`, `Quaternion` i `Color` | Wykonuje się wewnątrz skryptu bez wywołań gry, więc działa w każdym rodzaju zawartości |

Pozostałe elementy, takie jak `Application`, `PlayerPrefs` czy korutyny, są całkowicie niedostępne. Strona [Niedostępne API](not-exposed.md) opisuje najczęstsze braki i dostępne zamienniki.

## Zgodność kodu z Unity i buildem [#write-code-that-compiles-in-unity-and-in-the-build]

Skrypt jest kompilowany dwukrotnie. Unity kompiluje go z użyciem kopii API dostarczonej przez CCK, dzięki czemu można edytować skrypt i uzupełniać jego pola w panelu Inspector. Podczas budowania CCK kompiluje skrypt ponownie z użyciem API działającego w grze, czyli modułu WASM 0.0.86 dla CCK. O wyniku budowania decyduje druga kompilacja, a zakresy obu API nie pokrywają się dokładnie.

| W Unity | W buildzie | Zalecane postępowanie |
| --- | --- | --- |
| Składowe Unity bez powiązań, takie jak `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Brak. Budowanie kończy się błędem, zwykle CS0103, CS0117, CS0246 lub CS1061 | Pomiń te składowe. Umieść atrybuty przeznaczone tylko dla Unity wewnątrz `#if !CVR_SCRIPTING_ENVIRONMENT` |
| `Networking` i `SendType` należą do `WasmScripting` | Należą do `CVR` | Zapisz `using CVR;` i `using WasmScripting;`, a następnie używaj krótkich nazw |
| Istnieje `WasmAccessDeniedException` | Nie występuje pod tą nazwą | Przechwytuj `Exception`, zobacz [Wyjątki możliwe do przechwycenia](#errors-you-can-catch) |
| `CVRFile.Bytes` ma typ `byte[]` | Ma typ `Span<byte>` | Traktuj wartość jako zakres bajtów |
| Istnieje `CVR.CVRCamera` | Brak | Pomiń ten typ, zobacz [Kamery CVR](cvr-camera.md) |
| Brakuje `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` | Istnieją | Umieść kod korzystający z tych typów wewnątrz `#if CVR_SCRIPTING_ENVIRONMENT`. Działa tylko `CVRUtils.CrashVM()`, zobacz [Limity](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` należy do `ABI_RC.Core` | To `CVR.CVRLayers` | Użyj numerów warstw ze strony [Warstwy](/cck/layers#the-layer-table) |

W obu przypadkach występuje konflikt nazw. Przy jednoczesnym użyciu `using CVR;` i `using UnityEngine;` nazwa `Avatar` może oznaczać `CVR.Avatar` albo `UnityEngine.Avatar`. Użyj pełnej nazwy `CVR.Avatar`, aby uniknąć błędu kompilacji CS0104.

Podczas budowania definiowany jest też jeden z symboli `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` lub `CVR_SCRIPTING_CONTEXT_AVATAR`, zależnie od rodzaju budowanej zawartości. Dzięki `#if CVR_SCRIPTING_CONTEXT_WORLD` kod przeznaczony wyłącznie dla świata nie trafia do propa. Unity nie definiuje żadnego z tych symboli, a podczas działania skryptu tę samą informację udostępnia `WasmUtils.GetObjectContext()`.

Symbol `CVR_SCRIPTING_ENVIRONMENT` jest zdefiniowany w każdym buildzie i nigdy w Unity. Zatem `#if CVR_SCRIPTING_ENVIRONMENT` ukrywa przed Unity nazwy dostępne tylko w buildzie, a `#if !CVR_SCRIPTING_ENVIRONMENT` wyklucza z buildu kod przeznaczony wyłącznie dla Unity (zobacz [Symbole preprocesora](../authoring.md#compile-defines)).

## Oznaczenia w dokumentacji typów [#reading-a-type-page]

Każdy typ, dla którego istnieje powiązanie, ma własną stronę w [dokumentacji typów](/wasm/api/types/). Każda składowa ma trzy wyróżniki, po jednym dla skryptów światów, propów i avatarów.

| Wyróżnik | Znaczenie |
| --- | --- |
| Works | Wywołanie działa. Kolumna Access określa dopuszczalne obiekty |
| Limited | Działają tylko niektóre przeciążenia albo wyłącznie odczyt lub zapis |
| Does nothing | Składowa dostępna tylko w światach. W propie lub avatarze kod kompiluje się, ale wywołanie niczego nie zmienia i zwraca wartość domyślną |
| Throws | Wywołanie zgłasza wyjątek. W avatarach dotyczy to każdej składowej sprawdzającej dostęp |

| Dostęp | Znaczenie |
| --- | --- |
| none | Brak sprawdzania dostępu, więc składowa działa także w skryptach avatarów |
| any target | Dopuszcza dowolny obiekt. Sprawdzanie dostępu nigdy nie powoduje wyjątku w świecie ani propie, a zawsze powoduje go w avatarze |
| own or other content | Dopuszcza zawartość, do której należy skrypt, oraz pozostałą zawartość na scenie. Prefab jako zasób projektu powoduje wyjątek |
| own content only | Zgłasza wyjątek, jeśli obiekt nie należy do tej samej zawartości co skrypt |
| spawner's copy only | W propie składową może wywołać tylko kopia skryptu działająca u gracza, który go przywołał. Skrypty świata zawsze spełniają ten warunek |

Warunki odczytu i zapisu tej samej właściwości często się różnią. Odczyt `Transform.position` dopuszcza zawartość zewnętrzną, a zapis wymaga, aby obiekt należał do tej samej zawartości co skrypt. [Wykaz powiązań API](bindings-surface.mdx) pozwala wyszukać te informacje dla każdej składowej, a także sprawdzić, czy gra zachowuje poszczególne typy komponentów w avatarach, propach i światach.

## Zawartość, do której należy skrypt [#your-own-content]

Przy większości operacji na obiekcie gra najpierw sprawdza jego przynależność do zawartości.

| Skrypt | Zawartość, do której należy skrypt |
| --- | --- |
| Świata | Wszystkie obiekty na scenie tego świata, także obiekty utworzone na niej przez skrypt |
| Propa | Obiekt główny propa i wszystkie obiekty pod nim w hierarchii |
| Avatara | W bieżącym buildzie gry brak dostępnych obiektów, co opisano poniżej |

Wszystko inne to zawartość zewnętrzna, w tym gracze i ich avatary, pozostałe propy, portale i obiekty samej gry. Odczyt zawartości zewnętrznej zwykle działa, a próba jej modyfikacji zgłasza wyjątek. Gra odrzuca każde wywołanie na prefabie będącym zasobem projektu poza sceną, również przy odczycie i wywołaniu `Instantiate`. Aby przywoływać kopie obiektów w świecie, umieść na scenie nieaktywny obiekt wzorcowy i twórz jego instancje. Składowe statyczne, takie jak `Physics.Raycast` lub `Time.time`, nie mają obiektu docelowego, więc ich dostępność zależy tylko od rodzaju skryptu.

Skrypty propa działają na każdym kliencie, który wczytał propa i zezwala na nie w filtrze zawartości Scripts (domyślnie na kliencie gracza, który przywołał propa, i na klientach jego znajomych). Kopia na komputerze gracza, który przywołał propa, działa w kontekście właściciela. Pozostałe kopie nie mają tego kontekstu, a niektóre wywołania, np. `Prop.Destroy()`, są zastrzeżone dla kopii właściciela. `WasmUtils.GetOwnerContext()` pozwala ustalić kontekst danej kopii. Skrypty świata również działają na każdym kliencie i zawsze spełniają warunki dotyczące właściciela.

Skrypty avatarów wczytują się i działają, ale w bieżącym buildzie gry nie otrzymują kontekstu właściciela, więc każde wywołanie sprawdzające dostęp zgłasza wyjątek. Dotyczy to wszystkich składowych Unity z wyjątkiem `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` i `Object.GetHashCode`, a także wszystkich wywołań CVR modyfikujących stan. Nadal działają zwykły kod C#, większość metod odczytu CVR (z wyjątkiem `Player.GetUserId()` i `GetUsername()`), `Networking`, `CVRInput` i porównania `== null`. Dokumentacja typów zawiera oznaczenia dla każdej składowej.

Aby sprawdzić dostęp przed modyfikacją obiektu, wywołaj `WasmUtils.GetScopeContext(obj)`. Metoda zwraca `Self` dla zawartości, do której należy skrypt, `ExternalContent` dla pozostałych obiektów i `None` dla prefabu będącego zasobem projektu. Poniższy skrypt świata lub propa obraca przypisany obiekt tylko wtedy, gdy należy on do tego samego świata lub propa.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Tryb Play Mode w Unity nie sprawdza żadnego z tych warunków. W edytorze CCK traktuje każdy obiekt jako należący do tej samej zawartości co skrypt, a każdy skrypt jako działający w kontekście właściciela. Wywołanie zgłaszające wyjątek w grze działa więc poprawnie w edytorze. Testuj skrypty świata w grze za pomocą Build & Test. W bieżącym buildzie gry Build & Test nie przywołuje propów, więc prześlij propa, przywołaj go, a następnie sprawdź jego działanie z drugiego klienta, który go nie przywołał. Drugi klient wykona skrypt propa tylko wtedy, gdy jego gracz jest znajomym gracza, który przywołał propa, lub ustawił dla propów filtr Scripts na Show.

## Skutki wywołania składowej niedostępnej w danym skrypcie [#when-a-call-does-not-work-where-you-are]

Możliwe są cztery wyniki. Tylko pierwszy ujawnia się podczas budowania.

| Wynik | Warunek | Widoczny skutek |
| --- | --- | --- |
| Błąd budowania | Składowa nie istnieje w API buildu | Błąd C# w wynikach budowania CCK, zwykle CS0103, CS0117, CS0246 lub CS1061, mimo że Unity skompilowało skrypt |
| Brak działania | Skrypt propa lub avatara wywołuje składową dostępną wyłącznie w światach | Brak błędu. Liczby mają wartość 0, `bool` ma wartość false, a struktury są wyzerowane. Składowe Unity zwracają `null` zamiast ciągów znaków i tablic, a składowe CVR, takie jak `FileStorage`, zwracają puste ciągi lub tablice. Wywołanie, które powinno zwrócić obiekt, zwraca `null` albo obiekt różny od `null`, który nie odpowiada rzeczywistemu obiektowi. Próba jego użycia powoduje wyjątek `Handle resolves to ..., expected ...` albo wykonuje operację na innym obiekcie należącym do tej samej zawartości co skrypt |
| Wyjątek | Sprawdzanie dostępu kończy się niepowodzeniem, osiągnięto limit albo składowa nie jest zaimplementowana | Wyjątek z komunikatem gry, opisanym poniżej |
| Przerwanie skryptu | Jedno wywołanie przekracza budżet czasu | Zobacz [Limity](../limits.md) |

W kodzie współdzielonym, który może trafić do propa, sprawdź `WasmUtils.GetObjectContext()` przed wywołaniem składowej dostępnej tylko w światach, ponieważ po wywołaniu nic nie sygnalizuje, że operacja się nie wykonała.

### Wyjątki możliwe do przechwycenia [#errors-you-can-catch]

Najczęściej występują poniższe komunikaty.

| Komunikat | Przyczyna |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Próba modyfikacji zawartości zewnętrznej |
| `... requires Self or ExternalContent scope, the target object is None.` | Obiekt jest prefabem będącym zasobem projektu |
| `... requires Any owner context, this script runs as None.` | Skrypt avatara wywołał składową sprawdzającą dostęp |
| `... requires Self owner context, this script runs as Other.` | Kopia skryptu propa poza klientem gracza, który go przywołał, wywołała składową zastrzeżoną dla właściciela |
| `The method or operation is not implemented.` | Składowa istnieje, lecz jeszcze nie działa (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` i inne | Limit bezpieczeństwa, zobacz [Limity i zasady bezpieczeństwa](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | Gracz nie przyznał uprawnienia do przechowywania plików |

Pierwsze słowo komunikatu o dostępie to nazwa składowej w zapisie używanym przez grę, np. `Transform_set_position_1` dla metody zapisu właściwości `Transform.position`.

To, jaki wyjątek trafia do `catch`, zależy od sposobu budowania. W zwykłym buildzie (Build & Test, przesyłanie) każdy błąd zgłoszony przez grę trafia do skryptu jako `WasmScripting.WasmRemoteException` z odpowiednim komunikatem z powyższej tabeli. Ten typ istnieje wyłącznie w buildzie, więc Unity nie może skompilować bloku `catch` dla niego. W buildzie z debugowaniem (Play Mode w Unity lub z włączonym debugowaniem w `CCKWasmProjectDescriptor`) CCK opakowuje każdy wyjątek zgłoszony wewnątrz `try`, zanim trafi do `catch`, również w przypadku błędów we własnym kodzie. Wówczas `e.Message` nie zawiera rzeczywistego komunikatu (wyjątek opakowujący nie ma własnego komunikatu, a bez włączonej refleksji wygląda on jak `Exception_WasThrown, ...`), natomiast właściwy wyjątek znajduje się w `e.InnerException`. Przechwytuj zatem zawsze `Exception` i odczytuj `e.GetBaseException().Message`, jak w powyższym przykładzie. Blok `catch` ze wskazanym konkretnym typem, np. `catch (IndexOutOfRangeException)`, przechwytuje odpowiedni wyjątek w zwykłym buildzie, lecz nigdy w buildzie z debugowaniem.

Gra zapisuje też w logu wpis taki jak `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` oraz pełny wyjątek niezależnie od tego, czy skrypt go przechwyci. Nieprzechwycony wyjątek również trafia do logu (w przypadku `OnWorldPermissionsChanged` jako `TrapException`, zobacz [Uprawnienia świata](../world-permissions.md#when-your-script-learns-the-answer)). W przypadku zdarzenia przekazywanego jednocześnie do wszystkich skryptów, takiego jak `Update`, wyjątek przerywa także obsługę zdarzenia przez pozostałe skrypty. Komponenty, które w tym samym świecie lub propie nadal oczekują na `Update`, pomijają je w tej klatce.

### Referencje do obiektów [#objects-you-hold]

Obiekty otrzymane z API są referencjami do obiektów w grze, przechowywanymi w tabeli danego skryptu na lokalnym kliencie. Sprawdzaj je za pomocą `== null`, które sprawdza w grze, czy obiekt nadal istnieje. Operatory `is null`, `?.` i `??` uwzględniają wyłącznie wartość zmiennej C#. Zniszczony obiekt jest w porównaniu równy `null`, a wywołania na nim zgłaszają wyjątek.

Referencja ma znaczenie wyłącznie w danym skrypcie na lokalnym kliencie, więc nie zapisuj jej w plikach ani nie wysyłaj w wiadomościach sieciowych. Przesyłaj zamiast niej stabilny identyfikator, np. `Player.GetNetworkId()` lub indeks w tablicy obiektów należących do tej samej zawartości co skrypt. Tablice zwracane przez np. `Player.GetAllPlayers()` lub `GetComponents<T>()` są kopiami tworzonymi w chwili wywołania. Ponów wywołanie, gdy potrzebne są aktualne dane, i przechowuj pobrane wartości w polach, aby nie pobierać ich w każdej klatce (zobacz [Wydajność](../performance.md)).

Cały kod skryptu wykonuje się w głównym wątku gry, w ramach zdarzenia, które go wywołało. Refleksja jest domyślnie wyłączona. Włączenie jej w `CCKWasmProjectDescriptor` znacznie zwiększa rozmiar modułu.

## Dokumentacja według zastosowań [#where-to-find-each-area]

| Zastosowanie | Strona |
| --- | --- |
| Wyszukiwanie graczy, propów, avatarów i portali | [API CVR](cvr-bindings.md) |
| Przemieszczanie lokalnego gracza, zmiana prędkości, skoków lub grawitacji | [LocalPlayer.CharacterController](character-controller.md) |
| Odczyt lub nadpisywanie sygnałów sterowania gracza | [Sterowanie w CVR](cvr-input.md) |
| Ukrywanie propów lub innych graczy | [Ustawienia świata](world-settings.md) |
| Korzystanie z kamery gracza lub własnych kamer | [Kamery CVR](cvr-camera.md) |
| Wysyłanie danych do innych graczy | [Komunikacja sieciowa](../networking.md) i [BufferReader i BufferWriter](buffer-reader-writer.md) |
| Zapisywanie danych między wizytami | [Przechowywanie plików](../file-storage.md) i [Uprawnienia świata](../world-permissions.md) |
| Ustawianie pól w panelu Inspector, wywoływanie metod przyciskami | [Atrybuty C# w skryptach WASM](available-attributes.md) i [Serializacja](../serialization.md) |
| Reagowanie na dołączenie graczy, wyzwalacze i sygnały sterowania | [Zdarzenia](../events.md) |
| Korzystanie z typów Unity i sprawdzanie ich ograniczeń | [Zakres API UnityEngine](unity-surface.md) |
| Ustalanie przyczyny braku składowej | [Niedostępne API](not-exposed.md) |
| Sprawdzanie pojedynczej składowej | [Dokumentacja typów](/wasm/api/types/) lub [Wykaz powiązań API](bindings-surface.mdx) |
