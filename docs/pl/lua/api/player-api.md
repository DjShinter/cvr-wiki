---
title: "PlayerAPI"
description: "Globalny obiekt PlayerAPI i typ Player udostępniają listy graczy, wartości parametrów podstawowych komponentu Animator i dane o położeniu, a dla lokalnego gracza także sterowanie ruchem, teleportacją i IK."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` udostępnia listy graczy w instancji. Każdego gracza reprezentuje obiekt [Player](#player), z którego można odczytać dane identyfikacyjne, wartości parametrów podstawowych komponentu Animator oraz pozycje. W przypadku lokalnego gracza API pozwala też sterować ruchem i lotem, teleportować gracza, zmieniać avatar i ustawiać wagi IK. Większość tych operacji zależy od kontekstu właściciela i ustawień ruchu lokalnego gracza. Funkcje obsługi zdarzeń wywoływane przy dołączeniu do instancji i jej opuszczeniu opisano w sekcji [Zdarzenia graczy](./events#player-events).

## Funkcje statyczne [#static-functions]

| Nazwa | Opis |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Zwraca gracza o podanej nazwie użytkownika lub `nil`, jeśli go nie znaleziono. |
| `FindPlayerByUserId(string userId) : Player` | Zwraca gracza o podanym identyfikatorze użytkownika lub `nil`, jeśli go nie znaleziono. |
| `GetClosestPlayer(Vector3 position) : Player` | Zwraca gracza najbliższego pozycji `position`, uwzględniając także lokalnego gracza. |
| `IsFriendsWith(string userId) : bool` | Sprawdza, czy wskazany użytkownik jest znajomym lokalnego gracza. |

## Właściwości statyczne [#static-properties]

| Nazwa | Opis |
| --- | --- |
| `LocalPlayer : Player` | Lokalny gracz. |
| `AllPlayers : List<Player>` | Lista wszystkich graczy, łącznie z lokalnym. |
| `RemotePlayers : List<Player>` | Lista pozostałych graczy w instancji. |
| `PlayerCount : int` | Liczba graczy z uwzględnieniem lokalnego gracza. |

## Player [#player]

Składowe opisane w tej sekcji działają na obiektach `Player` reprezentujących zarówno lokalnego gracza, jak i pozostałych graczy. Przed użyciem zapisanego wcześniej odwołania wywołaj `IsValid(player)`, ponieważ obiekt gracza traci ważność, gdy gracz opuści instancję.

### Właściwości [#properties]

| Nazwa | Opis |
| --- | --- |
| `IsLocal : bool` | Wskazuje, czy obiekt reprezentuje lokalnego gracza. |
| `IsRemote : bool` | Wskazuje, czy obiekt reprezentuje innego gracza. |
| `Username : string` | Nazwa użytkownika przypisana do gracza. |
| `UserID : string` | Identyfikator użytkownika. Do identyfikacji gracza używaj tego identyfikatora zamiast nazwy użytkownika. |
| `Avatar : Avatar` | Obiekt [Avatar](./avatar-api#avatar) odpowiadający avatarowi gracza. |
| `Spawnables : List<Spawnable>` | Lista propów przywołanych przez gracza (typ [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Zestaw [parametrów podstawowych](#core-parameters) gracza. |
| `IsNameplateActive : bool` | Wskazuje, czy gra pokazuje plakietkę z nazwą gracza, zgodnie z ustawieniem widoczności dla lokalnego gracza lub pozostałych graczy. |

### Parametry podstawowe [#core-parameters]

Właściwość `Player.Core` udostępnia wartości parametrów podstawowych komponentu Animator avatara tylko do odczytu. Gra wyznacza je na potrzeby animacji, więc nie muszą odpowiadać surowym sygnałom sterowania. Sposób wyznaczania każdej wartości opisano na stronie [Parametry komponentu Animator](/avatars/animator-parameters/).

| Nazwa | Opis |
| --- | --- |
| `Core.MovementX : float` | Wartość ruchu w bok w zakresie od `-1.0` do `1.0`. |
| `Core.MovementY : float` | Wartość ruchu w przód w zakresie od `-1.0` do `1.0`. |
| `Core.GestureLeft : float` | Wartość gestu lewej dłoni mieści się w zakresie od `-1.0` do `6.0`, przy czym wartości od `0.0` do `1.0` odpowiadają stopniowi zaciśnięcia pięści. Poszczególne wartości opisano w [tabeli gestów](#gesture-values). |
| `Core.GestureLeftIdx : float` | Wartość gestu lewej dłoni po zaokrągleniu do najbliższej liczby całkowitej. |
| `Core.GestureRight : float` | Wartość gestu prawej dłoni w tym samym zakresie co dla lewej. |
| `Core.GestureRightIdx : float` | Wartość gestu prawej dłoni po zaokrągleniu do najbliższej liczby całkowitej. |
| `Core.Crouching : bool` | Wskazuje, czy gracz kuca. |
| `Core.Prone : bool` | Wskazuje, czy gracz leży. |
| `Core.Flying : bool` | Wskazuje, czy gracz leci lub korzysta ze sterowania w trybie bez grawitacji. |
| `Core.Sitting : bool` | Wskazuje, czy gracz siedzi. |
| `Core.Swimming : bool` | Wskazuje, czy gracz pływa. |
| `Core.Grounded : bool` | Wskazuje kontakt gracza z podłożem, przy czym wartość jest prawdziwa także podczas pływania, siedzenia lub pauzy. |
| `Core.AFK : bool` | Wskazuje nieobecność gracza po zdjęciu gogli VR przy włączonym wykrywaniu AFK lub po użyciu przełącznika AFK. |
| `Core.Toggle : int` | Wybrany stan przełącznika w zakresie od `0` do `7`. |
| `Core.Emote : int` | Numer emotki do odtworzenia w zakresie od `0` (brak emotki) do `8`. U lokalnego gracza gra przywraca `0` w ciągu 0,1 s od ustawienia parametru. |
| `Core.CancelEmote : bool` | Przyjmuje wartość prawdziwą, gdy odtwarzanie emotki ma się przerwać, na przykład po poruszeniu się gracza. |
| `Core.VisemeIdx : int` | Indeks aktualnego wizemu mieści się w zakresie od `0` do `14`. Przypisania indeksów podano w [tabeli wizemów](#viseme-values). |
| `Core.VisemeLoudness : float` | Głośność wizemu w zakresie od `0.0` do `1.0`. |
| `Core.DistanceTo : float` | Odległość od lokalnego gracza wyrażona w metrach, dla niego samego zawsze równa `0.0`. |

:::note[Nowości w gałęzi public-nightly]
Od buildu 27075534 (2026-12-02) `Core.GestureLeftIdx` i `Core.GestureRightIdx` przyjmują zaokrągloną wartość gestu także wtedy, gdy kontroler animacji avatara nie ma parametru o odpowiadającej nazwie. Wcześniej aktualizacja wymagała obecności takiego parametru. U innych graczy `Core.CancelEmote` zwykle przyjmuje wartość `true` tylko wtedy, gdy gracz porusza się podczas odtwarzania emotki, a w pozostałych przypadkach ma wartość `false`. Przy ponownym wyświetleniu avatara lub przy animacji śmierci w walce gra może jednak wymusić `true` do kolejnej aktualizacji w zwykłym cyklu.
:::

#### Wartości gestów [#gesture-values]

Poniższe wartości odpowiadają typowi wyliczeniowemu CCK `ABI.CCK.Scripts.CVRCommon.GestureIndex` z biblioteki `Assembly-CSharp.dll`.

| Wartość | Gest |
| --- | --- |
| `-1` | Otwarta dłoń |
| `0` | Gest neutralny |
| `0` do `1` | Pięść o zmiennym stopniu zaciśnięcia (`1` oznacza pełne zaciśnięcie) |
| `2` | Kciuk w górę |
| `3` | Gest pistoletu |
| `4` | Wskazywanie palcem |
| `5` | Znak zwycięstwa (pokoju) |
| `6` | Rock and roll |

Strona [Gesty dłoni](/avatars/hand-gestures/) opisuje, jak poszczególne urządzenia sterujące wyznaczają te wartości.

#### Wartości wizemów [#viseme-values]

| Indeks | Wizem | Indeks | Wizem | Indeks | Wizem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Pozycja i orientacja [#position-and-orientation]

| Nazwa | Opis |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Aktualna pozycja gracza w układzie współrzędnych świata. |
| `GetRotation() : Quaternion` | Aktualny obrót gracza w układzie współrzędnych świata. |
| `GetForward(): Vector3` | Wektor wskazujący, w którą stronę gracz jest zwrócony. |

### Punkt widoku i punkt emisji głosu [#view-and-voice-points]

| Nazwa | Opis |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Położenie punktu widoku w układzie współrzędnych świata. |
| `GetViewPointRotation() : Quaternion` | Obrót punktu widoku w układzie współrzędnych świata. |
| `GetVoicePointPosition() : Vector3` | Położenie punktu emisji głosu w układzie współrzędnych świata. |
| `GetVoicePointRotation() : Quaternion` | Obrót punktu emisji głosu w układzie współrzędnych świata. |

### Grawitacja [#gravity]

| Nazwa | Opis |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Aktualny wektor grawitacji działającej na gracza. |
| `GetGravityDirection() : Vector3` | Kierunek, w którym grawitacja działa na gracza. |

### Zdjęcie profilowe [#profile-picture]

Zdjęcie profilowe wymaga pobrania, dlatego `RequestProfileImage` nie zwraca wartości i dopiero po zakończeniu żądania wywołuje przekazaną funkcję. Całą procedurę pokazuje [przykład ze zdjęciem profilowym gracza i obrazem avatara](../examples/player-profile-picture).

| Nazwa | Opis |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Zleca pobranie zdjęcia profilowego gracza. Przekaż `true` jako drugi argument, aby otrzymać obiekt typu `Texture` zamiast `Texture2D`. Tego typu wymaga metoda `Material.SetTexture`. |
| `callback(texture, userId)` | Funkcja obsługi otrzymuje teksturę (lub `nil`, jeśli pobieranie się nie powiedzie) oraz identyfikator użytkownika gracza. |

### Plakietka z nazwą gracza [#nameplate]

| Nazwa | Opis |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Położenie plakietki nad graczem w układzie współrzędnych świata. |

## Lokalny gracz [#local-player]

Te składowe działają tylko dla lokalnego gracza. W przypadku innego gracza metody odczytu zwracają `nil`, a pozostałe metody nie wykonują żadnej operacji.

### Uprawnienia do wywołań [#who-can-call-what]

Oprócz [reguł kontekstu](./context-and-permissions) gra sprawdza dwa dodatkowe warunki.

Metody zastrzeżone dla właściciela (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) wymagają lokalnego kontekstu właściciela. Ten warunek spełnia każdy skrypt świata, skrypt avatara używanego przez lokalnego gracza (`IsWornByMe`) oraz skrypt propa przywołanego przez lokalnego gracza (`IsSpawnedByMe`). Wywołanie z innego skryptu kończy się błędem dostępu.

Metody sterowania ruchem (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) można wywołać z dowolnego skryptu, ale gra wykona operację tylko wtedy, gdy ustawienie gracza dotyczące ruchu bez udziału gracza (*move without user input*) dopuszcza dane źródło wywołania. Skrypty świata i propów osadzonych w świecie zawsze mają takie uprawnienie. W przypadku pozostałych propów i avatarów decyduje to ustawienie. Domyślnie zezwala na ruch wywołany przez skrypty propów przywołanych przez lokalnego gracza lub jego znajomego oraz avatarów, z których któryś z nich korzysta. Ponadto `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` i większość przeciążeń `TeleportPlayerTo` działają w skryptach avatarów i propów tylko wtedy, gdy świat zezwala na lot. Jeśli wywołanie metody ruchu ze skryptu avatara lokalnego gracza nie daje efektu, w pierwszej kolejności sprawdź oba ustawienia.

### Właściwości [#properties-1]

| Nazwa | Opis |
| --- | --- |
| `IsAuthenticated : bool` | Stan uwierzytelnienia gracza. |
| `IsUsingVR : bool` | Wskazuje, czy gracz korzysta z trybu VR. |
| `ImmersionDepth : float` | Stopień zanurzenia gracza w wodzie w zakresie od `0` (brak zanurzenia) do `1` (pełne zanurzenie). |
| `IsImmobilized : bool` | Wskazuje, czy gracz pozostaje unieruchomiony. |
| `IsFlying : bool` | Wskazuje, czy gracz leci. |
| `IsFlyingWithNoClip : bool` | Wskazuje, czy gracz leci w trybie bez kolizji. |
| `IsFlightAllowed : bool` | Wskazuje, czy bieżący świat dopuszcza lot. |

### Metody [#methods]

| Nazwa | Opis |
| --- | --- |
| `GetHeadingOffset() : float` | Kąt między kierunkiem wyznaczającym przód przestrzeni gry a kierunkiem, w którym obecnie zwrócony jest gracz. |
| `GetPlaySpaceScale() : float` | Stosunek wysokości avatara do rzeczywistego wzrostu gracza. |
| `GetPlaySpaceOffset() : Vector3` | Przesunięcie od środka przestrzeni gry do pozycji gracza, wyrażone w lokalnym układzie współrzędnych. |
| `GetControllerVelocity() : Vector3` | Aktualna prędkość kontrolera gracza. |

### Ruch [#movement]

| Nazwa | Opis |
| --- | --- |
| `Respawn() : void` | Powoduje odrodzenie gracza. Dostępna tylko dla właściciela. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Włącza lub wyłącza tryb lotu i tryb bez kolizji. Dostępna tylko dla właściciela. |
| `SetImmobilized(bool isImmobilized) : void` | Blokuje ruch gracza lub przywraca mu możliwość poruszania się. Dostępna tylko dla właściciela. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Przykłada do gracza zadaną siłę. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Wyrzuca gracza z określoną prędkością. |
| `ResetAllForces() : void` | Usuwa wszystkie siły działające na gracza. |
| `PauseGroundConstraint() : void` | Zwalnia na 0,1 s ograniczenie utrzymujące gracza przy podłożu, dzięki czemu gracz może się od niego oderwać. |
| `SetControllerVelocity(Vector3 velocity) : void` | Nadaje kontrolerowi gracza podaną prędkość. |
| `SetPosition(Vector3 worldPosition) : void` | Zmienia pozycję gracza bez interpolacji, dopasowania do podłoża ani zachowania prędkości. Więcej kontroli nad przeniesieniem gracza dają metody [teleportacji](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Zmienia obrót gracza na tych samych zasadach. |

### Teleportacja [#teleportation]

| Nazwa | Opis |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleportuje gracza do wskazanej pozycji, uwzględniając różnicę obrotu, jeśli została podana. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportuje gracza do wskazanej pozycji i ustawia obrót określony kątami Eulera. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportuje gracza do wskazanej pozycji i ustawia jego obrót bez sprawdzania, czy świat zezwala na lot. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportuje gracza do pozycji wskazanej przez komponent Transform z orientacją określoną w tym komponencie. |

### Zmiana avatara [#avatar-management]

| Nazwa | Opis |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Wczytuje avatar dla lokalnego gracza, a jeśli trwa wspólny, trzysekundowy okres oczekiwania między zmianami avatara, zwraca `false`. Dostępna tylko dla właściciela. |

### Sterowanie IK [#ik-control]

#### Właściwości [#properties-2]

| Nazwa | Opis |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokalna oś kości lewej dłoni, skierowana od nadgarstka w stronę wnętrza dłoni. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokalna oś kości lewej dłoni, skierowana od wnętrza dłoni ku kciukowi. |
| `IKRightWristToPalmAxis : Vector3` | Lokalna oś kości prawej dłoni, skierowana od nadgarstka w stronę wnętrza dłoni. |
| `IKRightPalmToThumbAxis : Vector3` | Lokalna oś kości prawej dłoni, skierowana od wnętrza dłoni ku kciukowi. |

#### Metody [#methods-1]

Każdą z tych metod może wywołać tylko właściciel, a wszystkie wagi przyjmują wartości od `0.0` do `1.0`.

| Nazwa | Opis |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Ustawia wagę głowy w systemie sterowania ciałem. |
| `SetBodyControlPelvisWeight(float value) : void` | Ustawia wagę miednicy w systemie sterowania ciałem. |
| `SetBodyControlLeftArmWeight(float value) : void` | Ustawia wagę lewej ręki w systemie sterowania ciałem. |
| `SetBodyControlRightArmWeight(float value) : void` | Ustawia wagę prawej ręki w systemie sterowania ciałem. |
| `SetBodyControlLeftLegWeight(float value) : void` | Ustawia wagę lewej nogi w systemie sterowania ciałem. |
| `SetBodyControlRightLegWeight(float value) : void` | Ustawia wagę prawej nogi w systemie sterowania ciałem. |
| `SetBodyControlLocomotionWeight(float value) : void` | Ustawia wagę lokomocji w systemie sterowania ciałem. |
