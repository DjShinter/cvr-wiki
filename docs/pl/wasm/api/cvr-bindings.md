---
title: API CVR
description: "API WASM ChilloutVR według typów (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage i inne), z sygnaturami i dostępnością."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "3dac43cd83bc"
---

Typy ChilloutVR pozwalają skryptom wyszukiwać graczy, propy, avatary i portale, sterować ruchem lokalnego gracza, wysyłać wiadomości sieciowe oraz zapisywać pliki. Przy każdej składowej podano sygnaturę C#, wynik lub działanie, obsługiwane typy zawartości i szczegóły istotne przy wywołaniu.

Tabele opisują CCK 4.0.3-Preview.2-WASM (moduł WASM CCK 0.0.86) działający w buildzie gry public-scripting z 2026-12-31 (build 27800895).

## Objaśnienie tabel [#reading-the-tables]

Kolumna Dostępność wskazuje, gdzie wywołanie działa. „Wszystkie” oznacza skrypty światów, propów i avatarów. „Świat, prop” oznacza, że składowa sprawdza dostęp. Działa w światach i propach, natomiast w skryptach avatarów zgłasza wyjątek, ponieważ bieżący build gry nie przypisuje skryptom avatarów właściciela, a każde sprawdzenie go wymaga (zobacz [Zawartość, do której należy skrypt](index.md#your-own-content)). „Świat” oznacza wyłącznie skrypty światów. W propie lub avatarze takie wywołanie przechodzi kompilację, ale niczego nie zmienia i zwraca wartość domyślną.

Wywołanie działa na lokalnym kliencie. Dane trafiają do innych graczy tylko wtedy, gdy wiersz zawiera taką informację. Skrypty świata działają jednak na każdym kliencie w instancji, a skrypty propa na każdym kliencie zezwalającym na ich uruchomienie. Instrukcja zmieniająca stan lokalnego gracza (odrodzenie, teleportacja, prędkość) wpływa więc na każdego gracza, którego klient ją wykonuje. Jeśli zmiana ma dotyczyć tylko jednego gracza, najpierw sprawdź warunek, na przykład `player == LocalPlayer.PlayerObject` w zdarzeniu wyzwalacza lub `WasmUtils.GetOwnerContext()` w propie.

`Player`, `Prop`, `Avatar` i pozostałe obiekty są referencjami do obiektów w grze. Porównanie dwóch referencji do tego samego gracza za pomocą `==` daje wynik prawdziwy, a referencja do obiektu, którego już nie ma (gracza, który opuścił instancję, lub usuniętego propa), porównuje się jako równa `null`. Skrypt otrzymuje błędy w postaci wyjątków z komunikatem gry, zobacz [Problemy z dostępnością wywołań](index.md#when-a-call-does-not-work-where-you-are).

Na początku skryptu umieść zarówno `using CVR;`, jak i `using WasmScripting;`. Typy `Networking` i `SendType` należą do przestrzeni nazw `WasmScripting` podczas kompilacji w Unity, a do `CVR` podczas budowania w CCK, więc pełna nazwa typu powoduje błąd na jednym z tych etapów.

## Player [#player]

`CVR.Player` reprezentuje pojedynczego gracza w instancji, lokalnego lub innego.

| Składowa | Wynik lub działanie | Dostępność | Uwagi |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Wszyscy gracze w instancji | wszystkie | Najpierw inni gracze, na końcu lokalny gracz |
| `static Player[] GetRemotePlayers()` | Wszyscy poza lokalnym graczem | wszystkie | |
| `string GetUserId()` | Identyfikator użytkownika | świat, prop | `00000000-0000-0000-0000-000000000000`, jeśli gracz nie przyznał bieżącemu światu uprawnienia `AccessUserIdentity`, zobacz niżej |
| `string GetUsername()` | Nazwa wyświetlana gracza | świat, prop | Nie wymaga uprawnienia |
| `short GetNetworkId()` | Identyfikator adresata wiadomości sieciowych | wszystkie | Aby wskazać gracza innym klientom, prześlij ten identyfikator zamiast obiektu `Player` |
| `GameObject GetGameObject()` | Obiekt główny gracza | wszystkie | Tylko do odczytu, obiekt nie należy do zawartości skryptu |
| `AvatarPoint GetViewPoint()` | Punkt widoku avatara | wszystkie | Zobacz [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Punkt emisji głosu gracza | wszystkie | Głowa, dłoń lub biodra, zależnie od ustawienia Voice Parent avatara |
| `float GetInitialHeight()` | Wysokość oczu avatara z chwili przesłania, w metrach | wszystkie | 1,8 dla innego gracza, którego avatar nie jest wczytany |
| `float GetCurrentHeight()` | Bieżąca wysokość oczu nad stopami gracza, w metrach | wszystkie | Zmienia się przy kucaniu, kładzeniu się i skalowaniu avatara |
| `Vector3 GetGravity()` | Grawitacja działająca na gracza | wszystkie | Uwzględnia strefy grawitacji |
| `Avatar GetWornAvatar()` | Avatar gracza | wszystkie | `null`, gdy avatar tego gracza nie jest wczytany na lokalnym kliencie: trwa pobieranie lub przetwarzanie, avatar oczekuje na gracza, został zablokowany lub zastąpiony modelem Lookalike przez filtry albo indywidualne ustawienia moderacji, nie wczytał się lub został zwolniony z pamięci po 60 sekundach ukrycia z powodu odległości albo limitu wyświetlanych avatarów (wartość domyślna). W tym czasie widać model Lookalike, postać zastępczą lub, w przypadku avatara typu Generic, model zastępczy dla tego typu. Dla lokalnego gracza wynik to `null` podczas wczytywania avatara, po błędzie wczytywania lub zablokowaniu oraz podczas podglądu modelu Lookalike. Przed wersją 2026.6.0 w przypadku blokady lub błędu metoda zwracała avatar zastępczy gry |
| `Prop[] GetSpawnedProps()` | Propy przywołane przez lokalnego gracza | wszystkie | Zwraca propy lokalnego gracza niezależnie od tego, dla którego gracza wywołano metodę. Wpis ma wartość `null`, dopóki prop się wczytuje |
| `void SetOriginPosition(Vector3 targetPos)` | Brak wyniku | świat, prop | Brak implementacji w bieżącym buildzie gry. Wywołanie zgłasza wyjątek `WasmRemoteException` z komunikatem "The method or operation is not implemented." Użyj `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Brak wyniku | świat, prop | Brak implementacji w bieżącym buildzie gry. Wywołanie zgłasza wyjątek `WasmRemoteException` z komunikatem "The method or operation is not implemented." Użyj `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` uwzględnia decyzję gracza dotyczącą bieżącego świata, również w skryptach propów. W funkcji `OnWorldPermissionsChanged`, zaraz po zaakceptowaniu prośby przez gracza, metoda nadal zwraca pusty identyfikator, ponieważ gra stosuje nową decyzję dopiero po wywołaniu funkcji skryptów. Odczytaj identyfikator później, na przykład w następnym `Update`. Zobacz [Uprawnienia świata](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` to statyczna klasa reprezentująca gracza przy danym komputerze. Ruch i fizykę obsługuje `LocalPlayer.CharacterController`, któremu poświęcono osobną stronę [LocalPlayer.CharacterController](character-controller.md).

| Składowa | Wynik lub działanie | Dostępność | Uwagi |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Lokalny gracz jako obiekt `Player` | wszystkie | Użyj porównania `==`, aby rozpoznać lokalnego gracza w zdarzeniach i listach |
| `static float GetPlaySpaceScale()` | Wysokość avatara lokalnego gracza podzielona przez rzeczywisty wzrost gracza w VR lub przez 1,6 m w trybie desktopowym | wszystkie | |
| `static Vector3 GetPlaySpaceOffset()` | W VR przesunięcie gogli względem środka przestrzeni gry w płaszczyźnie podłogi | wszystkie | `Vector3.zero` w trybie desktopowym |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Ukrywa głowę lokalnego avatara w obrazie renderowanym przez `camera` | świat, prop | Kamera musi należeć do zawartości skryptu. Przekaż `false`, aby ponownie wyświetlić głowę |
| `static void Respawn()` | Przenosi lokalnego gracza do jednego z punktów pojawiania się w świecie | świat, prop | Uwzględnia regułę pojawiania się i promień pojawiania się świata, podnosi gracza z siedzenia, pozostawia otwarte menu i wywołuje `OnPlayerRespawned` |

`Respawn()` i wszystkie metody zapisu w `CharacterController` działają na graczu, którego klient wykonuje instrukcję. W propie dotyczy to każdego gracza, którego klient uruchamia skrypt propa (domyślnie gracza, który go przywołał, i jego znajomych), więc prop wywołujący `LocalPlayer.Respawn()` w `Start` powoduje odrodzenie ich wszystkich. Starsze skrypty wywołujące `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` lub `IgnoreCollision` muszą korzystać z odpowiedników w `LocalPlayer.CharacterController`.

## Avatar [#avatar]

`CVR.Avatar` reprezentuje avatar wczytany w instancji. Unity również zawiera klasę `Avatar`, więc w skrypcie zawierającym zarówno `using CVR;`, jak i `using UnityEngine;` użyj nazwy `CVR.Avatar`, aby uniknąć błędu CS0104 podczas budowania.

| Składowa | Wynik lub działanie | Dostępność | Uwagi |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Wszystkie wczytane avatary, w tym lokalny avatar | wszystkie | |
| `static Avatar GetCurrentAvatar()` | W skrypcie avatara, avatar, do którego należy skrypt | wszystkie | `null` w skryptach światów i propów |
| `Player GetWearer()` | Gracz korzystający z avatara | wszystkie | `null`, jeśli nikt z niego nie korzysta |
| `string GetName()` | Nazwa opublikowanego avatara | wszystkie | |
| `string GetContentId()` | Identyfikator zawartości avatara | wszystkie | |
| `GameObject GetRootObject()` | Obiekt główny avatara | wszystkie | Tylko do odczytu |
| `Transform GetRootTransform()` | Transformacja obiektu głównego avatara | wszystkie | Tylko do odczytu |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Ustawia ignorowanie wskazanych warstw przez wszystkie kolidery avatara | świat, prop | Dowolny avatar, tylko na lokalnym kliencie. Zastępuje ustawienie Exclude Layers każdego kolidera, również nieaktywnych |
| `LayerMask GetCollisionExcludeLayers()` | Ostatnia maska ustawiona przez to API | wszystkie | `0`, dopóki nie zostanie ustawiona. Metoda nie odczytuje koliderów |
| `void ResetCollisionExcludeLayers()` | Czyści ustawienie Exclude Layers wszystkich koliderów avatara | świat, prop | Ustawia pustą maskę bez przywracania wartości z chwili przesłania avatara |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` to śledzony punkt na avatarze gracza. Zwraca go metoda `Player.GetViewPoint()` lub `Player.GetVoicePoint()`. Żadna z tych składowych nie sprawdza dostępu, więc wszystkie działają w skryptach światów, propów i avatarów.

| Składowa | Wynik |
| --- | --- |
| `Transform GetPointTransform()` | Transformacja punktu na avatarze lub `null`, gdy avatar nie jest wczytany (zobacz niżej) |
| `Vector3 GetPointPosition()` | Pozycja w układzie współrzędnych świata |
| `Vector3 GetLocalPointPosition()` | Pozycja względem obiektu nadrzędnego punktu (kości głowy dla punktu widoku, kości wskazanej w Voice Parent dla punktu emisji głosu, obiektu głównego w przypadku avatara niehumanoidalnego) |
| `Vector3 GetRelativePointPosition()` | Pozycja w układzie współrzędnych świata pomniejszona o pozycję obiektu głównego avatara (lub obiektu gracza, gdy avatar nie jest wczytany), bez uwzględnienia obrotu |
| `Quaternion GetPointRotation()` | Obrót w układzie współrzędnych świata |
| `Quaternion GetLocalPointRotation()` | Obrót względem obiektu nadrzędnego punktu |
| `Quaternion GetRelativePointRotation()` | Obrót względem obrotu obiektu głównego avatara (lub obiektu gracza, gdy avatar nie jest wczytany) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Osie punktu w układzie współrzędnych świata |

Podczas wczytywania avatara gra umieszcza punkt widoku na kości głowy avatara, w pozycji widoku avatara, i obraca go tak, aby jego oś skierowana do przodu pokrywała się z kierunkiem avatara w spoczynku. Punkt emisji głosu znajduje się na kości wskazanej w polu Voice Parent avatara, w pozycji emisji głosu. Oba punkty poruszają się wraz ze swoimi kośćmi, więc punkt widoku przejmuje pochylenie kości głowy avatara. Punkt widoku działa niezależnie od kamery. Aby kierunek celowania pokrywał się z celownikiem w trybie desktopowym, użyj `Camera.main` (zobacz [Kamery CVR](cvr-camera.md#the-players-view-cameramain)).

Avatar niehumanoidalny nie ma kości głowy, więc gra umieszcza oba punkty na obiekcie głównym avatara, w jego pozycjach widoku i emisji głosu. `GetPointTransform()` nadal zwraca transformację, ale punkt obraca się tylko wraz z obiektem głównym avatara, więc jego wektor skierowany do przodu nigdy się nie pochyla.

Gdy lokalny klient wyświetla innego gracza jako [model Lookalike](/avatars/lookalikes) lub postać zastępczą (avatar się wczytuje, jest ukryty ze względu na odległość, zablokowany lub nie wczytał się), wszystkie metody odczytu poza `GetPointTransform()` odczytują punkt widoku lub emisji głosu modelu zastępczego, który podąża za jego głową. Wartości lokalne odnoszą się wtedy do głowy modelu zastępczego. `GetPointTransform()` nadal zwraca punkt na samym avatarze: punkt ukrytego avatara, dopóki pozostaje wczytany, a po zwolnieniu avatara z pamięci `null`.

Jeśli avatar gracza jest synchronizowany sieciowo jako typ Generic, oglądający widzą model zastępczy dla avatarów typu Generic zamiast humanoidalnego modelu Lookalike lub postaci zastępczej, chociaż po błędzie wczytywania avatara nadal wyświetla się czerwona postać zastępcza. Model zastępczy dla typu Generic nie ma punktu widoku ani punktu emisji głosu, więc dla takiego gracza metody odczytują punkt ukrytego avatara, dopóki pozostaje wczytany, a w przeciwnym razie punkt 1,6 m nad obiektem gracza, z obrotem tego obiektu. Ten sam punkt na wysokości 1,6 m stosuje się dla innego gracza, który nie ma wczytanego avatara, modelu Lookalike ani postaci zastępczej.

W przypadku lokalnego gracza postać zastępcza używana podczas wczytywania avatara, po błędzie wczytywania lub zablokowaniu oraz model Lookalike podczas podglądu są skonfigurowane jak avatar, więc punkty i wynik `GetPointTransform()` podążają za nimi. Transformacje punktów nie należą do zawartości skryptu, więc można je odczytywać, ale nie przesuwać.

## Prop [#prop]

`CVR.Prop` reprezentuje prop przywołany w instancji.

| Składowa | Wynik lub działanie | Dostępność | Uwagi |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Wszystkie propy w instancji | wszystkie | Wpis ma wartość `null`, gdy prop nie ma wczytanego obiektu na lokalnym kliencie, na przykład podczas pobierania lub po ukryciu przez gracza |
| `static Prop GetCurrentProp()` | W skrypcie propa, prop, do którego należy skrypt | wszystkie | `null` w skryptach światów i avatarów |
| `Player GetSpawner()` | Gracz, który przywołał prop | wszystkie | `null`, gdy tego gracza nie ma w instancji |
| `string GetName()` | Nazwa opublikowanego propa | wszystkie | |
| `string GetContentId()` | Identyfikator zawartości propa | wszystkie | |
| `GameObject GetRootObject()` | Obiekt główny propa | wszystkie | Tylko do odczytu, chyba że skrypt należy do tego propa |
| `Transform GetRootTransform()` | Transformacja obiektu głównego propa | wszystkie | Tylko do odczytu, chyba że skrypt należy do tego propa |
| `void Destroy()` | Usuwa prop | świat, prop | W propie metodę może wywołać wyłącznie kopia skryptu u gracza, który go przywołał. Pozostałe kopie zgłaszają wyjątek. Zobacz niżej |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Ustawia ignorowanie wskazanych warstw przez wszystkie kolidery propa | świat, prop | Dowolny prop, tylko na lokalnym kliencie. Zastępuje ustawienie Exclude Layers każdego kolidera |
| `LayerMask GetCollisionExcludeLayers()` | Ostatnia maska ustawiona przez to API | wszystkie | `0`, dopóki nie zostanie ustawiona |
| `void ResetCollisionExcludeLayers()` | Czyści ustawienie Exclude Layers wszystkich koliderów propa | świat, prop | Ustawia pustą maskę |

Działanie `Destroy()` zależy od tego, kto przywołał prop. Jeśli przywołał go lokalny gracz, prop znika u wszystkich. Każdy inny prop zostaje tylko ukryty na lokalnym kliencie, tak jak po wybraniu opcji Hide w menu. Metoda pomija propy osadzone w świecie i przywołane przez grę. Skrypt świata działa na każdym kliencie, więc wywołanie `Destroy()` na wszystkich klientach usuwa prop u wszystkich za pośrednictwem klienta gracza, który go przywołał.

Poniższy skrypt usuwa po minucie prop, do którego należy. Działa tylko kopia u gracza, który przywołał prop, ponieważ tylko ona ma prawo wywołać `Destroy()`.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

`CVR.Portal` reprezentuje portal w instancji. Skrypt otrzymuje portale w funkcjach `OnPortalCreated(Portal portal)` i `OnPortalDestroyed(Portal portal)`, zobacz [Zdarzenia](../events.md).

| Składowa | Wynik lub działanie | Dostępność | Uwagi |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Gracz, który postawił portal | wszystkie | `null`, gdy portalu już nie ma lub gracz opuścił instancję |
| `GameObject RootObject { get; }` | Obiekt główny portalu | wszystkie | `null`, gdy portalu już nie ma |
| `Transform RootTransform { get; }` | Transformacja obiektu głównego portalu | wszystkie | `null`, gdy portalu już nie ma |
| `Vector3 GetPosition()` | Pozycja portalu | wszystkie | `Vector3.zero`, gdy portalu już nie ma |
| `Quaternion GetRotation()` | Obrót portalu | wszystkie | `Quaternion.identity`, gdy portalu już nie ma |
| `void SetPosition(Vector3 position)` | Przesuwa portal | świat, prop | Dowolny portal, tylko na lokalnym kliencie. Gra pomija wywołanie, gdy portalu już nie ma |
| `void SetRotation(Quaternion rotation)` | Obraca portal | świat, prop | Tak samo jak `SetPosition` |
| `bool IsAnchored()` | Czy portal jest przypisany do obiektu nadrzędnego | wszystkie | Zwykle prawda tylko dla portali umieszczonych w świecie za pomocą CCK |

W odróżnieniu od innych typów obiekt `Portal` nigdy nie porównuje się jako równy `null` po zamknięciu portalu. Sprawdź zamiast tego warunek `portal.RootObject == null`.

## Networking [#networking]

`Networking` przesyła bajty między kopiami skryptu na różnych klientach. Strona [Komunikacja sieciowa](../networking.md) opisuje dostarczanie wiadomości, limity i sposoby wyboru klienta zarządzającego stanem.

| Składowa | Wynik lub działanie | Dostępność | Uwagi |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Umieszcza w kolejce wiadomość do tej samej zawartości na innych klientach | wszystkie | Gdy `playerIds` ma wartość `null` lub jest pustą tablicą, wiadomość trafia do wszystkich pozostałych graczy. Na liście pomijane są identyfikator lokalnego gracza i identyfikatory graczy spoza instancji. Jeśli nie pozostanie żaden adresat, wiadomość nie zostaje wysłana |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Działa tak samo, przesyłając `writer.Span` | wszystkie | Zobacz [BufferReader i BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Funkcja obsługi, `void (Player sender, Span<byte> message)` | wszystkie | Zwykłe pole delegata. Dodaj funkcję za pomocą `+=`, ponieważ `=` zastępuje funkcje zarejestrowane przez inne komponenty skryptów. Zakres bajtów jest ważny tylko podczas wywołania, więc skopiuj dane potrzebne później |
| `static bool WillMessageBeDropped(int messageSize)` | Czy wiadomość o tym rozmiarze zostałaby teraz odrzucona | wszystkie | |
| `static float NetworkCloggedPercentage()` | Wykorzystanie chwilowego limitu wysyłania | wszystkie | Ułamek od 0 do 1, nie wartość procentowa |
| `static int Ping { get; }` | Czas przesłania danych do serwera gry i z powrotem, w milisekundach | wszystkie | |
| `static Player GetInstanceOwner()` | Obiekt niereprezentujący rzeczywistego gracza | wszystkie | Tymczasowa implementacja w tym buildzie. Wynik nigdy nie jest równy żadnemu graczowi. Zastosuj wzorzec wyboru gracza o najniższym identyfikatorze sieciowym ze strony [Komunikacja sieciowa](../networking.md) |
| `static long GetServerStartTime()` | `0` | wszystkie | Tymczasowa implementacja w tym buildzie |
| `static long GetServerUptime()` | Bieżący czas uniksowy w milisekundach | wszystkie | Ponieważ czas uruchomienia to `0` |

Wiadomość dłuższa niż 8113 bajtów lub powodująca przekroczenie 262144 bajtów w kolejce jest odrzucana bez błędu, podobnie jak wszystkie wiadomości wysyłane, gdy klient nie jest połączony. Typ `SendType` zawiera wartości `Unreliable`, `UnreliableSequenced` i `Reliable`, a bieżący build gry wysyła wiadomości w trybie `UnreliableSequenced` tak samo jak w trybie `Unreliable`. Przy `loopback: true` funkcja `OnReceiveMessage` lokalnej kopii skryptu także wykonuje się od razu, z lokalnym graczem jako nadawcą, bez przesyłania danych przez sieć.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` dostarcza informacji o samym skrypcie oraz o obiektach. Żadna z jego składowych nie sprawdza dostępu.

| Składowa | Wynik | Uwagi |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` lub `Avatar`: typ zawartości, dla której zbudowano skrypt | Ustalany podczas budowania, więc nie wymaga obliczeń podczas działania |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` dla zawartości, do której należy skrypt, `ExternalContent` dla pozostałej zawartości, `None` dla prefabu jako zasobu projektu | Sprawdź przed zmianą obiektu utworzonego poza skryptem. Zniszczony obiekt zachowuje wcześniejszą wartość, więc najpierw sprawdź `== null` |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` na kliencie gracza, który go przywołał, `Other` na pozostałych klientach. Świat: `Any`. Avatar: `None` w tym buildzie | Świat otrzymuje `Any` zamiast `Self` podanego w komentarzu CCK. W kodzie wspólnym dla światów i propów sprawdź `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` |

Wartości to `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4, następnie `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3 oraz `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` dodaje metodę `bool IsDestroyed(this object obj)`, która zwraca prawdę, gdy obiekt już nie istnieje. Jest to takie samo sprawdzenie jak `obj == null`. Dodawanie komponentu własnej klasy `WasmBehaviour` za pomocą `GameObject.AddComponent<T>()` wygląda na dostępne, ale w bieżącym buildzie gry zgłasza wyjątek (zobacz [Niedostępne API](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` działa w grze. Zatrzymuje wszystkie skrypty danego świata lub danej kopii propa albo avatara na lokalnym kliencie, aż do ponownego wczytania zawartości. Metoda istnieje tylko w API używanym podczas budowania, więc umieść wywołanie wewnątrz `#if CVR_SCRIPTING_ENVIRONMENT`, aby uniknąć błędu kompilacji w Unity (zobacz [Limity](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` ma opisywać bieżący świat. Wszystkie trzy składowe mają powiązania dostępne jedynie dla skryptów światów, ale żadna nie ma implementacji w bieżącym buildzie gry. Wywołanie zgłasza wyjątek `WasmRemoteException` z komunikatem "The method or operation is not implemented." Blok `catch (NotImplementedException)` go nie przechwytuje. Przechwyć `Exception`.

| Składowa | Zamierzony wynik |
| --- | --- |
| `static World GetCurrentWorld()` | Bieżący świat |
| `string Name { get; }` | Nazwa świata |
| `string ContentId { get; }` | Identyfikator zawartości świata |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` ukrywa propy lub innych graczy przed lokalnym graczem. Obie składowe działają wyłącznie w skryptach światów. W propach i avatarach nie mają żadnego efektu. Strona [Ustawienia świata](world-settings.md) opisuje, co widzi gracz.

| Składowa | Działanie |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` usuwa propy lokalnego gracza, ukrywa propy wszystkich pozostałych graczy i blokuje przywoływanie propów na lokalnym kliencie |
| `static void SetPlayerVisibility(bool visibility)` | `false` ukrywa wszystkich innych graczy na lokalnym kliencie |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` pozwala prosić gracza o dostęp do identyfikatorów użytkowników i miejsca na pliki. Wnioskowanie o uprawnienia działa tylko w skryptach światów. Strona [Uprawnienia świata](../world-permissions.md) przedstawia okno prośby o uprawnienia i miejsce zapisu decyzji.

| Składowa | Typ i wartość domyślna | Znaczenie |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` zwraca rzeczywiste identyfikatory |
| `FileStorageApiAllowed` | `bool`, `false` | Wywołania `FileStorage` działają |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` może odczytywać pliki umieszczone przez gracza w folderze przechowywania plików świata. W bieżącym buildzie gry uprawnienie jest także potrzebne do tworzenia nowych plików, zobacz [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Limit miejsca w bajtach (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Zarezerwowane. Bieżący build gry nie ma API HTTP |
| `HttpAllowedDomains` | `string[]`, `null` | Zarezerwowane. Każdy wpis musi zaczynać się od `https://`, w przeciwnym razie `Request` zgłasza wyjątek |
| `static WorldPermissions CurrentPermissions { get; }` | | Uprawnienia przyznane przez gracza, aktualizowane przed wykonaniem `OnWorldPermissionsChanged` |
| `static void Request(WorldPermissions permissions)` | | Wyświetla prośbę o uprawnienia najwyżej raz na wczytanie świata i tylko wtedy, gdy wnioskowane uprawnienia różnią się od dotychczasowego wyboru gracza |

Odpowiedź gracza trafia do funkcji `void OnWorldPermissionsChanged(WorldPermissions permissions)`, która wykonuje się w każdym komponencie skryptu świata, także wyłączonym. Jeśli argument jest zbędny, działa również `void OnWorldPermissionsChanged()`.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` odczytuje i zapisuje pliki należące do danego świata na komputerze gracza. Działa tylko w skryptach światów, a każde wywołanie poza `GetTotalCapacity()` zgłasza wyjątek z komunikatem `File Storage API is currently not permitted.`, dopóki gracz nie przyzna miejsca na pliki. Strona [Przechowywanie plików](../file-storage.md) opisuje nazwy plików, limity miejsca i błędy.

| Składowa | Wynik lub działanie |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Cały plik. Zgłasza wyjątek, jeśli plik nie istnieje, więc najpierw sprawdź `FileExists` |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` bajtów od pozycji `offset` lub pusty plik, gdy zakres wykracza poza koniec pliku |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Zastępuje zawartość pliku danymi `bytes` lub tworzy plik (zobacz niżej) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Ma zapisywać dane `bytes` od pozycji `offset` w istniejącym pliku. W bieżącym buildzie gry `offset` równy 0 powoduje nadpisanie początku pliku z zachowaniem reszty, a dowolna wartość `offset` większa od 0 powoduje dopisanie danych `bytes` na końcu całego pliku. Metoda zgłasza wyjątek, jeśli plik o danej nazwie jeszcze nie istnieje. Aby zmienić bajty w środku pliku, odczytaj go, zmień bajty i zapisz cały plik za pomocą `WriteFile(string, Span<byte>)` (zobacz [Przechowywanie plików](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Usuwa plik |
| `static void RenameFile(string oldFileName, string newFileName)` | Zmienia nazwę pliku. Nie robi nic, jeśli plik o starej nazwie nie istnieje, i zgłasza wyjątek, jeśli plik o nowej nazwie już istnieje |
| `static bool FileExists(string fileName)` | Czy plik istnieje |
| `static string[] GetFiles()` | Nazwy plików świata |
| `static int GetFileSize(string fileName)` | Rozmiar pliku na dysku. W przypadku plików zapisanych przez świat obejmuje również niewielki nagłówek, więc jest większy od rozmiaru danych |
| `static long GetTotalSize()` | Liczba bajtów zajmowanych na dysku przez pliki świata |
| `static long GetTotalCapacity()` | Limit miejsca przyznany przez gracza, w bajtach |

W bieżącym buildzie gry wyszukiwanie nazwy, pod którą jeszcze nie ma pliku, działa tylko wtedy, gdy gracz przyznał również uprawnienie `FileStorageReadRawFiles`. Bez niego wywołania `WriteFile` i `RenameFile` z nową nazwą oraz `ReadFile`, `GetFileSize` lub `DeleteFile` dla nieistniejącego pliku zgłaszają `ArgumentNullException`. Wnioskuj więc o `FileStorageReadRawFiles` razem z `FileStorageApiAllowed` i sprawdzaj `FileExists` przed odczytem. Strona [Przechowywanie plików](../file-storage.md) wymienia wszystkie różnice.

`CVRFile` udostępnia `int Length` i `Bytes`. Składowa `Bytes` ma typ `Span<byte>` w buildzie, a w Unity `byte[]`, więc traktuj ją jako zakres bajtów (`new BufferReader(file.Bytes)`, `file.Bytes.Length`). Taki kod przechodzi kompilację w obu przypadkach.

## CVRInput i pozostałe typy [#cvrinput-and-the-rest]

`CVR.CVRInput` odczytuje sterowanie ruchem, kierunkiem spojrzenia i przyciskami lokalnego gracza oraz pozwala skryptowi świata nadpisywać te sygnały. Opisuje go osobna strona [Sterowanie w CVR](cvr-input.md). Typy `CVR.CVRClone` i `CVR.CVRCamera` występują w niektórych wersjach API, ale nie można z nich korzystać w tym buildzie, zobacz [Niedostępne API](not-exposed.md#in-the-module-but-not-callable) i [Kamery CVR](cvr-camera.md).

## Powiązane tematy [#related]

[Dokumentacja API](index.md) opisuje zasady dostępu do zawartości, do której należy skrypt, oraz zachowanie w przypadku nieudanych wywołań. [Dokumentacja typów](/wasm/api/types/) zawiera osobną stronę dla każdego typu z wyróżnikami dostępności, a strona [Uprawnienia](../permissions.md) szczegółowo omawia sprawdzanie dostępu.
