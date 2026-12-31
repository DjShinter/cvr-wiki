---
title: "PlayerAPI"
description: "Globalny obiekt PlayerAPI i typ Player udostępniają listy graczy, wartości parametrów podstawowych komponentu Animator i pozycje, a także sterowanie ruchem, teleportacją i IK lokalnego gracza."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` udostępnia listy graczy w instancji w postaci obiektów [Player](#player). Dla każdego gracza można odczytać dane identyfikacyjne, wartości parametrów podstawowych komponentu Animator i pozycje. W przypadku lokalnego gracza API pozwala też sterować ruchem, teleportacją i lotem, zmieniać avatar oraz ustawiać wagi IK. Niektóre z tych operacji są dostępne wyłącznie dla właściciela zawartości, a ruch zależy również od ustawień gracza. Każdy klient może poruszać wyłącznie własnym lokalnym graczem, więc skrypt nie może przemieszczać innych graczy. Funkcje obsługi dołączania do instancji i jej opuszczania opisano w sekcji [Zdarzenia graczy](./events#player-events).

## Funkcje statyczne [#static-functions]

| Nazwa | Opis |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Zwraca gracza o dokładnie podanej nazwie użytkownika (z rozróżnieniem wielkości liter) lub `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Zwraca gracza o wskazanym identyfikatorze użytkownika lub `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Zwraca gracza (lokalnego lub innego) znajdującego się najbliżej pozycji `position` lub `nil`, jeśli w promieniu około 3 km nie ma nikogo. |
| `IsFriendsWith(string userId) : bool` | Sprawdza, czy podany użytkownik należy do znajomych lokalnego gracza. Zwraca `true` również dla identyfikatora samego lokalnego gracza. |

## Właściwości statyczne [#static-properties]

| Nazwa | Opis |
| --- | --- |
| `LocalPlayer : Player` | Lokalny gracz. |
| `AllPlayers : List<Player>` | Wszyscy gracze, w tym lokalny. |
| `RemotePlayers : List<Player>` | Wszyscy pozostali gracze. |
| `PlayerCount : int` | Liczba graczy, w tym lokalnego. |

## Player [#player]

Obiekt `Player` reprezentuje lokalnego gracza lub innego gracza. Opisane w tej sekcji składowe działają w obu przypadkach. Przed użyciem zachowanego wcześniej odwołania do gracza sprawdź `IsValid(player)`, ponieważ po opuszczeniu instancji przez gracza odwołanie przestaje być ważne.

### Właściwości [#properties]

| Nazwa | Opis |
| --- | --- |
| `IsLocal : bool` | Określa, czy jest to lokalny gracz. |
| `IsRemote : bool` | Określa, czy jest to inny gracz. |
| `Username : string` | Nazwa użytkownika gracza. |
| `UserID : string` | Identyfikator użytkownika gracza. Do rozpoznawania graczy używaj identyfikatora zamiast nazwy użytkownika. |
| `Avatar : Avatar` | Obiekt [Avatar](./avatar-api#avatar) gracza. |
| `Spawnables : List<Spawnable>` | Propy przywołane przez gracza (zob. [Spawnable](./spawnable-api#spawnable)). |
| `Core` | [Parametry podstawowe](#core-parameters) gracza. |
| `IsNameplateActive : bool` | Określa, czy plakietka z nazwą gracza jest widoczna (zgodnie z ustawieniem plakietek lokalnego gracza lub innych graczy). |

### Parametry podstawowe [#core-parameters]

`Player.Core` udostępnia do odczytu wartości parametrów podstawowych komponentu Animator avatara. Gra steruje nimi na potrzeby animacji, więc mogą się różnić od surowych sygnałów sterowania gracza. Strona [Parametry komponentu Animator](/avatars/animator-parameters/) opisuje sposób wyznaczania poszczególnych wartości.

| Nazwa | Opis |
| --- | --- |
| `Core.MovementX : float` | Wartość ruchu w bok od `-1.0` do `1.0`. |
| `Core.MovementY : float` | Wartość ruchu do przodu od `-1.0` do `1.0`. |
| `Core.GestureLeft : float` | Gest lewej dłoni, od `-1.0` do `6.0`. Zakres od `0.0` do `1.0` określa stopień zaciśnięcia pięści. Zob. [wartości gestów](#gesture-values). |
| `Core.GestureLeftIdx : float` | Wartość gestu lewej dłoni zaokrąglona do najbliższej liczby całkowitej. |
| `Core.GestureRight : float` | Gest prawej dłoni w tym samym zakresie. |
| `Core.GestureRightIdx : float` | Wartość gestu prawej dłoni zaokrąglona do najbliższej liczby całkowitej. |
| `Core.Crouching : bool` | Gracz kuca. |
| `Core.Prone : bool` | Gracz leży. |
| `Core.Flying : bool` | Gracz leci (lub korzysta ze sterowania w trybie bez grawitacji). |
| `Core.Sitting : bool` | Gracz siedzi. |
| `Core.Swimming : bool` | Gracz pływa. |
| `Core.Grounded : bool` | Gracz znajduje się na podłożu (wartość jest prawdziwa także podczas pływania, siedzenia lub pauzy). |
| `Core.AFK : bool` | Gracz jest nieobecny (zdjął gogle VR przy włączonym wykrywaniu AFK lub użył przełącznika AFK). |
| `Core.Toggle : int` | Wybrany stan przełącznika, od `0` do `7`. |
| `Core.Emote : int` | Emotka do odtworzenia, od `0` (brak) do `8`. U lokalnego gracza wartość wraca do `0` w ciągu 0,1 s od ustawienia. |
| `Core.CancelEmote : bool` | Wartość prawdziwa, gdy należy przerwać odtwarzanie emotki, np. po poruszeniu się gracza. |
| `Core.VisemeIdx : int` | Indeks bieżącego wizemu, od `0` do `14`. Zob. [wartości wizemów](#viseme-values). |
| `Core.VisemeLoudness : float` | Głośność wizemu od `0.0` do `1.0`. |
| `Core.DistanceTo : float` | Odległość od lokalnego gracza w metrach. Dla samego lokalnego gracza zawsze `0.0`. |

`Core.GestureLeftIdx` i `Core.GestureRightIdx` odzwierciedlają zaokrąglony gest nawet wtedy, gdy w kontrolerze animacji avatara brakuje parametrów o tych nazwach. U innych graczy `Core.CancelEmote` zwykle ma wartość `true` wyłącznie podczas ruchu gracza w trakcie odtwarzania emotki, a poza tym ma wartość `false`. Przy ponownym wyświetleniu avatara lub w czasie związanym z animacją śmierci w walce gra może jednak wymusić `true` aż do następnej aktualizacji w zwykłym cyklu. Przed wersją 2026.4.0 obie wartości `Idx` zmieniały się tylko wtedy, gdy kontroler deklarował odpowiadające im parametry.

#### Wartości gestów [#gesture-values]

Wartości odpowiadają typowi wyliczeniowemu CCK `ABI.CCK.Scripts.CVRCommon.GestureIndex` w bibliotece `Assembly-CSharp.dll`.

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

Sposób wyznaczania tych wartości przez poszczególne urządzenia sterujące opisano na stronie [Gesty dłoni](/avatars/hand-gestures/).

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
| `GetPosition() : Vector3` | Bieżąca pozycja gracza w układzie współrzędnych świata. |
| `GetRotation() : Quaternion` | Bieżący obrót gracza w układzie współrzędnych świata. |
| `GetForward(): Vector3` | Wektor kierunku, w którym gracz jest zwrócony. |

### Punkt widoku i punkt emisji głosu [#view-and-voice-points]

| Nazwa | Opis |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Pozycja punktu widoku w świecie. |
| `GetViewPointRotation() : Quaternion` | Obrót punktu widoku w świecie. |
| `GetVoicePointPosition() : Vector3` | Pozycja punktu emisji głosu w świecie. |
| `GetVoicePointRotation() : Quaternion` | Obrót punktu emisji głosu w świecie. |

Gdy klient wyświetla innego gracza jako model Lookalike lub postać zastępczą, te cztery metody odczytują punkty widoku i emisji głosu modelu zastępczego, więc ich wyniki podążają za jego głową.

### Grawitacja [#gravity]

| Nazwa | Opis |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Bieżący wektor grawitacji działającej na gracza. |
| `GetGravityDirection() : Vector3` | Kierunek grawitacji działającej na gracza. |

### Zdjęcie profilowe [#profile-picture]

Zdjęcie profilowe trzeba najpierw pobrać, dlatego `RequestProfileImage` nie zwraca wartości, a po zakończeniu żądania wywołuje przekazaną funkcję. Przebieg całej operacji pokazuje [przykład ze zdjęciem profilowym gracza i obrazem avatara](../examples/player-profile-picture).

| Nazwa | Opis |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Zleca pobranie zdjęcia profilowego gracza. Przekaż `true` jako drugi argument, aby otrzymać obiekt typu `Texture` zamiast `Texture2D` (wymagany przez `Material.SetTexture`). |
| `callback(texture, userId)` | Wywołanie z teksturą (lub `nil` w przypadku nieudanego pobierania) oraz identyfikatorem użytkownika gracza. |

### Plakietka z nazwą gracza [#nameplate]

| Nazwa | Opis |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Pozycja plakietki nad graczem w układzie współrzędnych świata. |

## Lokalny gracz [#local-player]

Poniższe składowe zwracają wartości wyłącznie dla lokalnego gracza. W przypadku innego gracza metody odczytu zwracają `nil`, a pozostałe metody nie mają żadnego skutku.

### Uprawnienia do wywołań [#who-can-call-what]

Oprócz [reguł kontekstu](./context-and-permissions) obowiązują dwa dodatkowe warunki.

Metody dostępne tylko dla właściciela (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) działają wyłącznie wtedy, gdy właścicielem zawartości, do której należy skrypt, jest lokalny gracz. Dotyczy to każdego skryptu świata, skryptu avatara na kliencie korzystającego z niego gracza (`IsWornByMe`) oraz skryptu propa na kliencie gracza, który go przywołał (`IsSpawnedByMe`). W innym przypadku wywołanie powoduje błąd `Access to method Respawn denied in a OTHER owner context.` i zatrzymuje skrypt.

Metody sterowania ruchem (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) można wywołać z dowolnego skryptu, ale gra uwzględnia je tylko wtedy, gdy ustawienie gracza dotyczące ruchu bez udziału użytkownika (*move without user input*) zezwala na operacje z danego źródła. Skrypty świata i propów osadzonych w świecie zawsze mają to uprawnienie. Dla skryptów avatarów i propów decyduje ustawienie, które domyślnie dopuszcza zawartość używaną lub przywołaną przez lokalnego gracza bądź jego znajomego. Ponadto `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` i większość przeciążeń `TeleportPlayerTo` w avatarach i propach działają tylko w światach zezwalających na lot. Jeśli wywołanie metody ruchu ze skryptu własnego avatara nie daje widocznych efektów, najpierw sprawdź te dwa ustawienia.

### Właściwości [#properties-1]

| Nazwa | Opis |
| --- | --- |
| `IsAuthenticated : bool` | Określa, czy gracz jest uwierzytelniony. |
| `IsUsingVR : bool` | Określa, czy gracz korzysta z VR. |
| `ImmersionDepth : float` | Stopień zanurzenia gracza w wodzie, od `0` (brak zanurzenia) do `1` (pełne zanurzenie). |
| `IsImmobilized : bool` | Określa, czy gracz jest unieruchomiony. |
| `IsFlying : bool` | Określa, czy gracz leci. |
| `IsFlyingWithNoClip : bool` | Określa, czy gracz leci w trybie bez kolizji. |
| `IsFlightAllowed : bool` | Określa, czy bieżący świat zezwala na lot. |

### Metody [#methods]

| Nazwa | Opis |
| --- | --- |
| `GetHeadingOffset() : float` | Kąt pomiędzy kierunkiem do przodu w przestrzeni gry a bieżącym kierunkiem, w którym zwrócony jest gracz. |
| `GetPlaySpaceScale() : float` | Stosunek wysokości avatara do rzeczywistego wzrostu gracza. |
| `GetPlaySpaceOffset() : Vector3` | Lokalne przesunięcie pozycji gracza względem środka przestrzeni gry. |
| `GetControllerVelocity() : Vector3` | Bieżąca prędkość kontrolera ruchu gracza. |

### Ruch [#movement]

| Nazwa | Opis |
| --- | --- |
| `Respawn() : void` | Powoduje odrodzenie gracza. Tylko dla właściciela. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Włącza lub wyłącza lot i tryb bez kolizji. Tylko dla właściciela. |
| `SetImmobilized(bool isImmobilized) : void` | Unieruchamia gracza lub przywraca mu możliwość ruchu. Tylko dla właściciela. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Przykłada siłę do gracza. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Wyrzuca gracza z zadaną prędkością. |
| `ResetAllForces() : void` | Usuwa wszystkie siły działające na gracza. |
| `PauseGroundConstraint() : void` | Zwalnia na 0,1 s ograniczenie utrzymujące gracza przy podłożu, aby mógł się od niego oderwać. |
| `SetControllerVelocity(Vector3 velocity) : void` | Ustawia prędkość kontrolera ruchu gracza. |
| `SetPosition(Vector3 worldPosition) : void` | Przemieszcza gracza bez interpolacji, ustalania kontaktu z podłożem ani zachowania prędkości. Aby dokładniej określić przebieg przeniesienia, użyj metod [teleportacji](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Obraca gracza na tych samych zasadach. |

### Teleportacja [#teleportation]

| Nazwa | Opis |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleportuje do wskazanej pozycji z opcjonalnym zastosowaniem różnicy obrotu. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportuje do wskazanej pozycji i ustawia obrót określony kątami Eulera. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportuje do wskazanej pozycji i ustawia obrót. To przeciążenie pomija sprawdzanie, czy świat zezwala na lot. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportuje do pozycji i orientacji wskazanych przez komponent Transform. |

### Zmiana avatara [#avatar-management]

| Nazwa | Opis |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Wczytuje avatar lokalnego gracza. Zwraca `false`, gdy trwa wspólny dla zmian avatara trzysekundowy okres oczekiwania. Tylko dla właściciela. |

### Sterowanie IK [#ik-control]

#### Właściwości [#properties-2]

| Nazwa | Opis |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokalna oś kości lewej dłoni skierowana od nadgarstka ku wnętrzu dłoni. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokalna oś kości lewej dłoni skierowana od wnętrza dłoni ku kciukowi. |
| `IKRightWristToPalmAxis : Vector3` | Odpowiednia oś od nadgarstka do wnętrza prawej dłoni. |
| `IKRightPalmToThumbAxis : Vector3` | Odpowiednia oś od wnętrza prawej dłoni do kciuka. |

#### Metody [#methods-1]

Wszystkie wagi mieszczą się w zakresie od `0.0` do `1.0`, a każda z tych metod jest dostępna wyłącznie dla właściciela.

| Nazwa | Opis |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Waga głowy w systemie sterowania ciałem. |
| `SetBodyControlPelvisWeight(float value) : void` | Waga miednicy w systemie sterowania ciałem. |
| `SetBodyControlLeftArmWeight(float value) : void` | Waga lewej ręki w systemie sterowania ciałem. |
| `SetBodyControlRightArmWeight(float value) : void` | Waga prawej ręki w systemie sterowania ciałem. |
| `SetBodyControlLeftLegWeight(float value) : void` | Waga lewej nogi w systemie sterowania ciałem. |
| `SetBodyControlRightLegWeight(float value) : void` | Waga prawej nogi w systemie sterowania ciałem. |
| `SetBodyControlLocomotionWeight(float value) : void` | Waga lokomocji w systemie sterowania ciałem. |
