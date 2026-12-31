---
title: "Kontekst i uprawnienia"
description: "Gracze uruchamiający skrypty Lua w ChilloutVR, zasady odczytu i zmiany danych na avatarach, propach i w światach oraz błędy przy niedozwolonych wywołaniach."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Każdy skrypt Lua działa w obrębie zawartości, z którą został przesłany. Przy każdym wywołaniu gra sprawdza trzy rzeczy: typ zawartości, do której należy skrypt (avatar, prop lub świat), czy lokalny gracz jest jej właścicielem oraz czy obiekt docelowy należy do tej samej zawartości. Odczyt jest dozwolony niemal wszędzie. Zmiany ograniczają się głównie do zawartości, do której należy skrypt, a niektóre wywołania wymagają uprawnień właściciela. Niedozwolone wywołanie zgłasza błąd, który zatrzymuje skrypt. Znajomość tych zasad pozwala pisać skrypty, które unikają takich błędów.

## Gracze uruchamiający skrypt [#which-players-run-your-script]

Lua nie obsługuje komunikacji sieciowej, więc każdy gracz uruchamia własną kopię skryptu na swoim komputerze. To, u których graczy skrypt w ogóle się uruchomi, zależy od typu zawartości i jednej opcji w komponencie `CVR Lua ClientBehaviour`.

| Zawartość | Opcja włączona (domyślnie) | Opcja wyłączona |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Skrypt działa tylko na kliencie gracza korzystającego z avatara. Na klientach pozostałych graczy skrypt w ogóle się nie uruchamia. | Każdy klient, który wczyta avatar, uruchamia własną kopię skryptu. Flaga `IsWornByMe` ma wartość `true` tylko na kliencie gracza korzystającego z avatara. |
| Prop ("Run only for Prop's Spawner") | Skrypt działa tylko na kliencie gracza, który przywołał propa. Na pozostałych klientach gra usuwa komponent przy wczytywaniu propa. | Każdy klient, który wczyta propa, uruchamia własną kopię skryptu. Flaga `IsSpawnedByMe` ma wartość `true` tylko na kliencie gracza, który przywołał propa. |

Skrypty światów nie mają tej opcji. Każdy gracz w świecie uruchamia własną kopię skryptu.

Pozostaw opcję włączoną, chyba że kod rzeczywiście musi działać u każdego oglądającego, na przykład gdy trzeba lokalnie animować coś, czego nie obsłuży komponent Animator avatara. CCK wyświetla ostrzeżenie przy wyłączeniu tej opcji na avatarze.

Gracze mogą również blokować skrypty. Filtr zawartości w ustawieniach gry ma osobny filtr Scripts dla avatarów i propów. Domyślnie oba zezwalają na uruchamianie skryptów tylko w zawartości używanej lub przywołanej przez znajomych. Własny avatar i propy gracza również są traktowane jako zawartość znajomego. Gdy gracz wymusi wyświetlanie avatara w indywidualnych ustawieniach moderacji (Force Show w sekcji Avatar Visibility na liście graczy w Quick Menu), jego skrypty działają nawet wtedy, gdy filtr by je blokował. Wymuszenie wyświetlania propa nie ma takiego skutku. Filtry te nie wpływają na skrypty światów. Dostępne wartości filtrów wymienia strona [Filtrowanie zawartości](/cck/content-filtering#filter-settings).

Gdy skrypt zostanie zablokowany, gracz nie widzi żadnego komunikatu, a skrypt po prostu się nie uruchamia. Skrypty działają też wyłącznie w gałęziach Steam public-scripting i public-nightly, które wymagają ręcznego włączenia. Domyślna gałąź public usuwa komponenty Lua z całej zawartości. Przygotuj avatar lub propa tak, aby nadal wyglądał i działał zadowalająco bez uruchomionego skryptu.

Lua nie może wysyłać wiadomości między graczami, ale nadal można zapewnić wszystkim ten sam wynik. Pozostaw opcję włączoną, aby decyzje podejmowała tylko kopia skryptu właściciela, i zmieniaj w niej dane, które gra już synchronizuje. W propie przesunięcie obiektu głównego (obiektu z komponentem `CVR Spawnable`) lub obiektu podrzędnego z ustawioną synchronizacją transformacji trafia do wszystkich graczy. Metoda `SetValue(index, value)` komponentu `CVR Spawnable` zmienia jedną z synchronizowanych wartości propa (indeks `0` oznacza pierwszą wartość w panelu Inspector; załaduj moduł `CVR.CCK` przed wyszukaniem komponentu). Sterowany przez tę wartość parametr komponentu Animator zmienia się u wszystkich graczy. Na avatarze metoda `SetParameter` wywołana na avatarze gracza korzystającego z niego zmienia synchronizowany parametr u wszystkich graczy, tak samo jak menu ([AvatarAPI](./avatar-api#animator-parameters)).

## Odczyt i zmiana obiektów [#reading-and-changing-objects]

Skrypt może odczytywać niemal wszystko, do czego ma dostęp, w tym avatar innego gracza, prop przywołany przez kogoś innego, obiekty w świecie i wyniki trafień promienia. Poza kilkoma metodami wymienionymi pod tabelą może zmieniać wyłącznie obiekty należące do tej samej zawartości co skrypt.

| Typ zawartości skryptu | Obiekty dostępne do zmiany |
| --- | --- |
| Avatar | Wszystko w hierarchii obiektu głównego avatara. |
| Prop | Wszystko w hierarchii obiektu głównego propa (obiektu z komponentem `CVR Spawnable`). |
| Świat | Obiekty na scenie świata. |

Każda metoda zapisu właściwości obiektu spoza zawartości, do której należy skrypt, zgłasza błąd. To samo dotyczy większości metod zmieniających stan, takich jak `SetActive`, metody komponentu `Transform` i metody zapisu komponentu `Animator`. Niektóre metody pomijają to sprawdzenie i działają na każdym obiekcie dostępnym dla skryptu. Przykładami są `Rigidbody.AddForce` i pozostałe metody przykładania sił, `AudioSource.Play` i `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, `SetText` w komponentach tekstu TextMeshPro, `SetParameter` na dowolnym avatarze ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, większość metod `CVRPickupObject`, `CVRAttachment.DeAttach` oraz `CallGlobalFunction`, `Crash` i `Destroy` na komponencie `CVR Lua ClientBehaviour` innego skryptu ([Komponent skryptu Lua](./lua-behaviour)). Skrypty innej zawartości również mogą wywoływać te metody na obiektach danej zawartości, dlatego przygotuj ją tak, aby takie wywołania nie zakłócały jej działania. Gra usuwa obiekty tworzone w kodzie za pomocą `UnityEngine.GameObject("name")` razem z zawartością, do której należy skrypt. Obiekty te trafiają jednak na najwyższy poziom hierarchii sceny, poza hierarchię obiektu głównego, więc skrypt avatara lub propa również traktuje je jako zawartość zewnętrzną.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

Ta sama zasada dotyczy listy [Bound Objects](./globals#bound-objects). Wpis wskazujący obiekt spoza zawartości, do której należy skrypt, jest udostępniany jako `nil`, a log skryptu podaje przyczynę. Prefaby można przypisywać do listy tylko w skryptach światów.

## Wywołania wymagające uprawnień właściciela [#calls-that-need-the-owner]

Właścicielem avatara jest gracz korzystający z niego, a właścicielem propa jest gracz, który go przywołał. W skryptach światów lokalny gracz zawsze jest traktowany jako właściciel. Przy włączonej opcji ograniczającej uruchamianie skryptu i tak uruchamia go tylko właściciel, więc te ograniczenia mają znaczenie po wyłączeniu opcji.

| Wywołanie | Kto może je wykonać |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | Właściciel. Zobacz [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` i pozostałe metody ustawiania wag `SetBodyControl*` | Właściciel. |
| `Storage.Private` oraz `Set*` i `Clear()` w obu magazynach danych | Właściciel. Odczyt `Storage.Public` jest dostępny dla wszystkich. Zobacz [Magazyn danych](./storage). |

Wywołania związane z ruchem, takie jak `TeleportPlayerTo`, `AddForce` i `SetPosition`, nie wymagają uprawnień właściciela, ale gra wykonuje je tylko wtedy, gdy pozwalają na to ustawienia ruchu danego gracza i świat. Zasady opisuje sekcja [Dostępność wywołań](./player-api#who-can-call-what).

## Wywołania dostępne tylko w jednym typie zawartości [#calls-that-only-work-on-one-content-type]

Większość API działa tak samo w skryptach avatarów, propów i światów. Poniższe składowe są dostępne tylko w określonych typach zawartości.

| Dostępność | Składowe |
| --- | --- |
| Skrypty światów | Tworzenie siatek (`UnityEngine.Mesh()` lub `UnityEngine.NewMesh()`) oraz wszystkie składowe `Mesh` i `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` i `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, komponent CCK `CVRVideoPlayer` wraz z listami odtwarzania, `CVRVariableBuffer` oraz interfejs `RCC`. |
| Skrypty avatarów | `AvatarAPI.CurrentAvatar` oraz `UnityEngine.AudioRenderer` (tylko dla gracza korzystającego z avatara). |

Wywołanie jednej z tych składowych w niewłaściwym typie zawartości zgłasza błąd wskazujący bieżący typ, na przykład `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Dlaczego gra odmawia dostępu przy wywołaniu? [#when-a-call-is-denied]

Niedozwolone wywołanie zgłasza błąd Lua z komunikatem wskazującym, które sprawdzenie dostępu zakończyło się odmową:

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

Błąd przerywa obsługę zdarzenia, w której nastąpiło wywołanie, i zatrzymuje skrypt. Gra zapisuje w logu `Script Runtime Exception (Deferred): ...`, po czym podaje komunikat i numer wiersza kodu oraz wyłącza komponent. Skrypt pozostaje zatrzymany aż do ponownego wczytania zawartości. Skrypty nie mogą przechwytywać błędów, ponieważ funkcje `pcall` i `xpcall` są niedostępne, dlatego sprawdź uprawnienia przed wywołaniem. Bezpośrednio przed błędem gra zapisuje też w logu wpis zaczynający się od `<CVRLuaContext`, który wskazuje typ zawartości i kontekst właściciela, w którym działał skrypt.

| Fragment komunikatu | Znaczenie | Rozwiązanie |
| --- | --- | --- |
| `AVATAR`, `PROP` lub `WORLD object context` | Składowa nie działa w tym typie zawartości. | Skorzystaj z powyższej tabeli lub przenieś kod do odpowiedniego typu zawartości. Jeśli skrypt jest współdzielony, najpierw sprawdź `RunningInAvatar`, `RunningInProp` lub `RunningInWorld`. |
| `OTHER owner context` | Lokalny gracz nie korzysta z tego avatara ani nie przywołał tego propa. | Zakończ funkcję wcześniej, jeśli odpowiednia flaga `IsWornByMe` lub `IsSpawnedByMe` nie jest prawdziwa, albo pozostaw włączoną opcję ograniczającą uruchamianie skryptu. |
| `EXTERNAL_CONTENT scope context` | Obiekt należy do innego avatara, propa lub do świata. | Odczytuj tylko jego dane. Zmieniaj obiekty należące do tej samej zawartości co skrypt. |
| `INTERNAL scope context` | Obiekt należy do samej gry, na przykład do struktury gracza lub menu. | Korzystaj z API gry (`PlayerAPI`, `AvatarAPI`) zamiast bezpośrednio z tych obiektów. |
| `NONE scope context` | Obiekt jest prefabem w postaci zasobu projektu, a nie obiektem na scenie. | Lua nie może odczytywać ani zmieniać zasobu prefabu. Dostęp do każdej jego składowej zgłasza ten błąd. Skrypt świata może powiązać taki prefab i przekazać go do `GameObject.Instantiate`, a następnie pracować na kopii. |

## Sprawdzanie uprawnień we współdzielonym kodzie [#guarding-shared-code]

Skrypt, który może działać na klientach oglądających lub jest używany w różnych typach zawartości, powinien sprawdzać uprawnienia przed wywołaniem składowych dostępnych tylko dla właściciela lub określonego typu zawartości:

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

Załadowanie modułu `UnityEngine` pozwala grze przekazać kolider do funkcji `OnTriggerEnter` ([Zdarzenia](./events#how-the-game-finds-your-functions)), a sprawdzenie warstwy zapobiega odradzaniu lokalnego gracza po kontakcie z koliderami innych graczy i propów.

Te sprawdzenia odbywają się na komputerze każdego gracza. Określają, co skrypt robi na danym kliencie, a nie kto ma uprawnienia do określonych działań w całej instancji. Strona [Bezpieczeństwo](../security) opisuje konsekwencje tego rozróżnienia dla istotnych operacji.

## Powiązane strony [#related]

Strona [Elementy globalne](./globals) wymienia flagi kontekstu, [Zdarzenia](./events) opisuje funkcje wywoływane przez grę, a [Katalog powiązań](./bindings) zawiera wykaz typów dostępnych w Lua. Skrypty WASM korzystają z podobnego modelu, opisanego na stronie [Uprawnienia](/wasm/permissions) dla WASM.
