---
title: Zakres dostępu skryptu
description: "Odczyt i modyfikacja obiektów w skryptach WASM ChilloutVR w światach, propach i avatarach, wywołanie tylko dla właściciela i wyjątek w razie odmowy."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

Skrypt może odczytywać większość obiektów, do których uzyska referencję, lecz zmieniać może tylko obiekty zawartości, do której sam należy. Jedno wywołanie, `Prop.Destroy()`, działa wyłącznie na kliencie właściciela zawartości. Zakres dostępu zależy od tego, czy skrypt działa w świecie, propie czy avatarze. Poniżej opisano reguły dostępu, skutki odmowy i sposoby pisania kodu zgodnego z tymi regułami.

Odrębnym mechanizmem są [Uprawnienia świata](world-permissions.md), czyli zgody, których gracz udziela na przechowywanie plików, dostęp do identyfikatora użytkownika lub wysyłanie żądań internetowych.

## Reguły dostępu w skrócie [#the-rules-at-a-glance]

| | Skrypt świata | Skrypt propa | Skrypt avatara (obecny build gry) |
| --- | --- | --- | --- |
| Dostępne API | Pełne | Bez tworzenia obiektów, ustawień globalnych, sterowania i usług świata (zob. [Wywołania dostępne tylko dla skryptów świata](architecture.md#what-only-world-scripts-can-call)) | Tak samo jak w propie |
| Obiekty dostępne do zmiany | Wszystkie w scenie świata | Obiekty danego propa | Żadne |
| Obiekty dostępne do odczytu | Wszystkie, do których skrypt ma dostęp, z wyjątkiem prefabów jako zasobów projektu | Tak samo | Tylko przez metody odczytu CVR bez sprawdzania dostępu |
| `Prop.Destroy()`, jedyne wywołanie zastrzeżone dla właściciela | Dozwolone na każdym kliencie | Tylko na kliencie gracza, który przywołał propa | Nigdy |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` na kliencie gracza, który przywołał propa, `Other` na pozostałych klientach | `None` |

## Zawartość, do której należy skrypt [#what-counts-as-your-own-content]

W przypadku skryptu świata do jego zawartości należą wszystkie obiekty sceny świata. Gracze, ich avatary, propy, portale oraz obiekty dodawane przez grę na potrzeby menu i innych systemów nie należą do sceny świata, nawet gdy się w nim znajdują. Skrypt świata może więc je odczytywać, ale nie może ich zmieniać.

W przypadku skryptu propa do jego zawartości należy obiekt z komponentem CVR Spawnable i wszystkie obiekty podrzędne. Świat, pozostałe propy, gracze i avatary pozostają poza tym zakresem.

Zasoby przypisane do pól w panelu Inspector, takie jak materiały, siatki, tekstury i klipy dźwiękowe, należą do zawartości skryptu. Prefab jako zasób projektu nie należy do żadnej zawartości. Każde wywołanie, które sprawdza dostęp do niego, kończy się niepowodzeniem, więc nie można go odczytać ani skopiować za pomocą `Instantiate`. Umieść obiekt do skopiowania w scenie lub propie (może pozostać nieaktywny) i przypisz referencję do niego. Kopie utworzone przez `Instantiate` należą do tej samej zawartości co oryginał.

Gra określa przynależność obiektu w chwili, gdy skrypt po raz pierwszy uzyskuje do niego referencję. Wynik pozostaje taki sam nawet po przeniesieniu obiektu pod inny obiekt nadrzędny. Metoda `WasmUtils.GetScopeContext(obj)` zwraca `CVRScriptScopeContext.Self` dla obiektów zawartości skryptu, `ExternalContent` dla pozostałych dostępnych obiektów i `None` dla prefabów jako zasobów projektu.

## Odczyt i zmiana obiektów [#reading-and-changing]

Większość metod odczytu właściwości obiektów Unity, takich jak `transform.position`, `renderer.enabled` czy `light.color`, działa na obiektach zawartości skryptu oraz wszystkich innych obiektach, do których ma on dostęp. Metody zapisu właściwości i metody zmieniające stan, takie jak zapis `transform.position`, `SetActive`, `Destroy` czy `AudioSource.Play`, działają tylko na obiektach zawartości skryptu. Od tej reguły istnieje kilka wyjątków. Zasady dostępu do poszczególnych składowych podano w [Dokumentacji typów](/wasm/api/types/).

Większość metod odczytu CVR (w typach `Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` i `LocalPlayer.CharacterController`) oraz wywołania `Networking` w ogóle nie sprawdzają dostępu. Niektóre wywołania CVR przyjmują dowolny obiekt docelowy, niezależnie od jego przynależności. `LocalPlayer.Respawn()`, metody ruchu w `LocalPlayer.CharacterController`, `Portal.SetPosition` i `SetRotation` oraz metody zmiany warstw kolizji w `Avatar` i `Prop` działają w skryptach świata i propa na każdym kliencie. Skrypt propa działa na każdym kliencie, który wczytał propa i zezwala na jego skrypty (domyślnie na kliencie gracza, który przywołał propa, i klientach jego znajomych). Wywołanie `LocalPlayer.CharacterController.MoveTo(...)` bez dodatkowego warunku przesunie więc lokalnego gracza na każdym z tych klientów. Wykonuj takie wywołania wyłącznie na kliencie, którego ma dotyczyć akcja, na przykład w reakcji na naciśnięcie przycisku, które uruchamia skrypt tylko u gracza naciskającego przycisk, albo po sprawdzeniu `WasmUtils.GetOwnerContext()`.

## Odmowa dostępu [#when-a-call-is-refused]

Odmowa wykonania wywołania powoduje wyjątek. Gra najpierw zapisuje wpis w logu.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Następnie zgłasza wyjątek w skrypcie. W obecnym buildzie gry jest to `WasmScripting.WasmRemoteException` (a nie `WasmAccessDeniedException`), więc przechwyć `Exception` i odczytaj jego komunikat. Komunikat wskazuje wywołanie i regułę, która je zablokowała.

| Komunikat | Znaczenie |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Próba zmiany obiektu spoza zawartości skryptu. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | Obiekt jest prefabem jako zasobem projektu, do którego nie ma dostępu żaden skrypt. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | Wywołanie działa tylko na kliencie właściciela, w tym przypadku gracza, który przywołał propa. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Skrypt avatara napotkał sprawdzanie dostępu (opis poniżej). |

Pierwszy wyraz komunikatu to nazwa wywołanej składowej używana przez grę. Liczba na końcu rozróżnia przeciążenia. `Transform_set_position_1` oznacza metodę zapisu właściwości `transform.position`, `Transform_get_position_1` jej metodę odczytu, a `Prop_fn_Destroy_1` metodę `Prop.Destroy()`.

Jeśli skrypt nie przechwyci wyjątku, dalsza obsługa danego zdarzenia zostaje pominięta, a moduł ponownie zapisuje wyjątek w logu jako błąd (zob. [Działanie skryptów](architecture.md#when-your-script-throws)). Gracze nie widzą żadnego komunikatu.

Inaczej działa wywołanie niedostępne dla danego typu zawartości, np. `FileStorage.WriteFile` lub zapis `RenderSettings.fog` w propie. Nie zgłasza wyjątku, nie zapisuje niczego w logu i nie wywołuje żadnego efektu. Jeśli zwraca wynik, jest to wartość domyślna. Sprawdź typ zawartości przed takim wywołaniem zamiast sprawdzać jego wynik.

## Skrypty avatarów [#avatar-scripts]

W obecnym buildzie gry skrypt avatara działa bez właściciela na każdym kliencie, w tym u gracza używającego avatara. Żadne sprawdzanie dostępu nie dopuszcza takiego kontekstu, więc każda składowa, która sprawdza dostęp, zgłasza wyjątek. Dotyczy to niemal wszystkich składowych Unity, w tym metod odczytu takich jak `transform.position` i `Time.deltaTime`, a także `Player.GetUsername()`. Metody odczytu kończą się komunikatem `... requires Any owner context, this script runs as None.`, a próby zmiany obiektów samego avatara komunikatem `... requires Self scope, the target object is ExternalContent.`, ponieważ obiekty avatara również nie należą do zawartości skryptu. Tryb testowy CCK w edytorze nie odtwarza tego zachowania, więc działający w nim skrypt avatara może w grze zgłaszać błędy.

Nadal działają `Debug.Log` i pokrewne metody, `Object.ToString` i `Object.GetHashCode`, metody odczytu CVR bez sprawdzania dostępu (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, metody odczytu `Avatar`, `AvatarPoint`, `Prop` i `Portal`, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, wywołania `Networking` oraz zwykłe obliczenia w C# na `Vector3`, `Quaternion` i `Mathf`. Logikę odpowiadającą za widoczne efekty lub komunikację sieciową umieść zamiast tego w propie przywoływanym lub mocowanym przez gracza używającego avatara (zob. [Przełącznik akcesorium](/wasm/examples/avatar/accessory-toggle/)).

Poniższy skrypt avatara wykorzystuje tylko działające wywołania.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## Przykłady [#worked-examples]

### Przesuwanie elementów propa [#a-prop-moving-its-own-parts]

Skrypt propa może przesuwać jego obiekty podrzędne i odczytywać pozostałe obiekty. Poniższy skrypt przed zapisem sprawdza, czy obiekt należy do propa, a na wypadek błędnego wyniku sprawdzenia przechwytuje również wyjątek.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### Wywołania zastrzeżone dla właściciela [#owner-only-calls]

`Prop.Destroy()` to jedyne wywołanie zastrzeżone dla właściciela. Może je wykonać tylko kopia skryptu propa na kliencie gracza, który go przywołał, lub skrypt świata. Na kliencie gracza, który przywołał propa, usuwa go u wszystkich. Na dowolnym innym kliencie, na przykład w skrypcie świata reagującym na naciśnięcie przycisku przez gracza, tylko ukrywa propa na tym kliencie. Sprawdź najpierw kontekst właściciela, aby nie doszło do zgłoszenia wyjątku na pozostałych klientach.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### Odczyt danych graczy i przesuwanie obiektów świata [#a-world-reading-players-and-moving-its-own-objects]

Skrypt świata może odczytywać dane każdego gracza, lecz przesuwać wyłącznie obiekty świata. Poniższy skrypt wskazuje strzałką najwyżej stojącego gracza.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## Rozwiązywanie problemów [#rules-of-thumb]

| Objaw | Przyczyna i rozwiązanie |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Próba zmiany obiektu spoza zawartości skryptu. Przypisz referencję do obiektu podrzędnego świata lub propa, do którego należy skrypt, lub wyślij polecenie do właściciela obiektu przez sieć. |
| `the target object is None` | Referencja wskazuje na prefab jako zasób projektu. Przypisz referencję do obiektu w scenie lub propie. |
| `requires Self owner context, this script runs as Other` | Wywołanie działa tylko na kliencie gracza, który przywołał propa. Najpierw sprawdź `WasmUtils.GetOwnerContext()` lub wyślij wiadomość do tego gracza. |
| `this script runs as None` | Skrypt avatara napotkał sprawdzanie dostępu. Korzystaj tylko z wywołań opisanych w sekcji [Skrypty avatarów](#avatar-scripts) lub przenieś logikę do propa. |
| Brak wyjątku i efektu | Wywołanie jest dostępne tylko w światach, a skrypt działa w propie lub avatarze. Użyj `#if CVR_SCRIPTING_CONTEXT_WORLD` (zob. [Pisanie skryptów](authoring.md#compile-defines)). |
| Skrypt działa w edytorze, ale nie w grze | W trybie testowym edytora każdy skrypt działa jako skrypt właściciela z pełnym dostępem. Przetestuj go w grze, a kod zastrzeżony dla właściciela sprawdź z przesłanym buildem i drugim klientem, ponieważ zawartość Build & Test istnieje wyłącznie na lokalnym kliencie. |

## Powiązana dokumentacja [#related]

Strona [Działanie skryptów](architecture.md) omawia typy zawartości i referencje do obiektów, [Uprawnienia świata](world-permissions.md) funkcje wymagające zgody gracza, a [API CVR](api/cvr-bindings.md) reguły poszczególnych wywołań CVR.
