---
title: "PlayerAPI"
description: "Globalny obiekt PlayerAPI i obiekt Player. Listy graczy, parametry podstawowe komponentu Animator, pozycje oraz sterowanie ruchem, teleportacją i IK lokalnego gracza."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

Za pomocą `PlayerAPI` pobierzesz listę graczy w instancji jako obiekty [Player](#player). Dla każdego gracza możesz odczytać jego dane identyfikacyjne, parametry podstawowe komponentu Animator i pozycje. Lokalnego gracza możesz też przesuwać, teleportować, przełączać mu tryb lotu i awatar oraz ustawiać wagi IK. Dostęp do większości tych operacji zależy od właściciela skryptu i ustawień ruchu gracza. Funkcje wywoływane przy dołączaniu i wychodzeniu opisano w sekcji [Zdarzenia graczy](./events#player-events).

## Funkcje statyczne

| Nazwa | Opis |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Gracz o podanej nazwie użytkownika lub `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Gracz o podanym identyfikatorze użytkownika lub `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Gracz najbliżej `position`, licząc także lokalnego gracza. |
| `IsFriendsWith(string userId) : bool` | Czy dany użytkownik jest znajomym lokalnego gracza. |

## Właściwości statyczne

| Nazwa | Opis |
| --- | --- |
| `LocalPlayer : Player` | Lokalny gracz. |
| `AllPlayers : List<Player>` | Wszyscy gracze, w tym lokalny gracz. |
| `RemotePlayers : List<Player>` | Wszyscy gracze poza lokalnym. |
| `PlayerCount : int` | Liczba graczy, w tym lokalny gracz. |

## Player

Obiekt `Player` może reprezentować lokalnego gracza lub innego gracza. Składowe z tej sekcji działają w obu przypadkach. Jeśli masz wcześniej zapisane odwołanie do gracza, przed użyciem wywołaj `IsValid(player)`. Po wyjściu gracza z instancji jego obiekt przestaje być ważny.

### Właściwości

| Nazwa | Opis |
| --- | --- |
| `IsLocal : bool` | Czy to lokalny gracz. |
| `IsRemote : bool` | Czy to inny gracz. |
| `Username : string` | Nazwa użytkownika gracza. |
| `UserID : string` | Identyfikator użytkownika. Do identyfikacji gracza używaj tej wartości zamiast nazwy użytkownika. |
| `Avatar : Avatar` | Obiekt [Avatar](./avatar-api#avatar) gracza. |
| `Spawnables : List<Spawnable>` | Rekwizyty przywołane przez gracza (zobacz [Spawnable](./spawnable-api#spawnable)). |
| `Core` | [Parametry podstawowe](#core-parameters) gracza. |
| `IsNameplateActive : bool` | Czy wyświetla się plakietka z nazwą tego gracza, zgodnie z ustawieniem dla lokalnego gracza lub pozostałych graczy. |

### Parametry podstawowe

`Player.Core` udostępnia parametry podstawowe komponentu Animator awatara tylko do odczytu. Gra ustawia je na potrzeby animacji, więc mogą się różnić od surowych sygnałów sterowania gracza. Sposób wyznaczania poszczególnych wartości opisano na stronie [Parametry komponentu Animator](/avatars/animator-parameters/).

| Nazwa | Opis |
| --- | --- |
| `Core.MovementX : float` | Wartość ruchu w bok, od `-1.0` do `1.0`. |
| `Core.MovementY : float` | Wartość ruchu w przód, od `-1.0` do `1.0`. |
| `Core.GestureLeft : float` | Gest lewej dłoni, od `-1.0` do `6.0`. Zakres od `0.0` do `1.0` określa stopień zaciśnięcia pięści. Zobacz [wartości gestów](#gesture-values). |
| `Core.GestureLeftIdx : float` | Gest lewej dłoni zaokrąglony do najbliższej liczby całkowitej. |
| `Core.GestureRight : float` | Gest prawej dłoni, ten sam zakres. |
| `Core.GestureRightIdx : float` | Gest prawej dłoni zaokrąglony do najbliższej liczby całkowitej. |
| `Core.Crouching : bool` | Gracz kuca. |
| `Core.Prone : bool` | Gracz leży. |
| `Core.Flying : bool` | Gracz leci lub używa sterowania w stanie nieważkości. |
| `Core.Sitting : bool` | Gracz siedzi. |
| `Core.Swimming : bool` | Gracz pływa. |
| `Core.Grounded : bool` | Gracz stoi na podłożu. Ta wartość jest też prawdziwa podczas pływania, siedzenia lub pauzy. |
| `Core.AFK : bool` | Gracz jest AFK. Zdjął gogle VR przy włączonym wykrywaniu AFK lub włączył przełącznik AFK. |
| `Core.Toggle : int` | Wybrany stan przełącznika, od `0` do `7`. |
| `Core.Emote : int` | Emotka do odtworzenia, od `0` (brak) do `8`. U lokalnego gracza wartość wraca do `0` w ciągu 0,1 s od ustawienia. |
| `Core.CancelEmote : bool` | Wartość prawdziwa, gdy emotka ma się zakończyć, na przykład gdy gracz się poruszy. |
| `Core.VisemeIdx : int` | Indeks bieżącego wizemu, od `0` do `14`. Zobacz [wartości wizemów](#viseme-values). |
| `Core.VisemeLoudness : float` | Głośność wizemu, od `0.0` do `1.0`. |
| `Core.DistanceTo : float` | Odległość od lokalnego gracza w metrach. Dla lokalnego gracza zawsze wynosi `0.0`. |

:::note[Coming in public-nightly]
Od kompilacji 27075534 (2026-12-02) `Core.GestureLeftIdx` i `Core.GestureRightIdx` podają zaokrągloną wartość gestu nawet wtedy, gdy w kontrolerze animacji awatara brakuje parametru o takiej nazwie. Wcześniej aktualizowały się tylko wtedy, gdy taki parametr istniał. U innych graczy `Core.CancelEmote` zwykle ma wartość `true` tylko wtedy, gdy gracz porusza się w trakcie odtwarzania emotki, a w pozostałych przypadkach ma wartość `false`. Gra może jednak wymusić `true` do następnej zwykłej aktualizacji, gdy awatar znów stanie się widoczny lub w okolicach animacji śmierci w walce.
:::

#### Wartości gestów

Wartości odpowiadają typowi wyliczeniowemu CCK `ABI.CCK.Scripts.CVRCommon.GestureIndex` w `Assembly-CSharp.dll`.

| Wartość | Gest |
| --- | --- |
| `-1` | Otwarta dłoń |
| `0` | Neutralny |
| `0` do `1` | Pięść (stopień zaciśnięcia, `1` oznacza całkowicie zaciśniętą pięść) |
| `2` | Kciuk w górę |
| `3` | Pistolet z palców |
| `4` | Wskazanie palcem |
| `5` | Znak zwycięstwa (pokoju) |
| `6` | Rock and roll |

Na stronie [Gesty dłoni](/avatars/hand-gestures/) znajdziesz opis tego, jak poszczególne urządzenia sterujące wyznaczają te wartości.

#### Wartości wizemów

| Indeks | Wizem | Indeks | Wizem | Indeks | Wizem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Pozycja i orientacja

| Nazwa | Opis |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Bieżąca pozycja gracza w układzie współrzędnych świata. |
| `GetRotation() : Quaternion` | Bieżący obrót gracza w układzie współrzędnych świata. |
| `GetForward(): Vector3` | Wektor kierunku do przodu gracza. |

### Punkt widzenia i punkt emisji głosu

| Nazwa | Opis |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Pozycja punktu widzenia w układzie współrzędnych świata. |
| `GetViewPointRotation() : Quaternion` | Obrót punktu widzenia w układzie współrzędnych świata. |
| `GetVoicePointPosition() : Vector3` | Pozycja punktu emisji głosu w układzie współrzędnych świata. |
| `GetVoicePointRotation() : Quaternion` | Obrót punktu emisji głosu w układzie współrzędnych świata. |

### Grawitacja

| Nazwa | Opis |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Bieżący wektor grawitacji działającej na gracza. |
| `GetGravityDirection() : Vector3` | Kierunek grawitacji działającej na gracza. |

### Zdjęcie profilowe

Zdjęcie trzeba najpierw pobrać. `RequestProfileImage` nie zwraca wartości i wywołuje twoją funkcję po zakończeniu żądania. Cały przebieg pokazuje [przykład ze zdjęciem profilowym gracza i obrazem awatara](../examples/player-profile-picture).

| Nazwa | Opis |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Żąda pobrania zdjęcia profilowego gracza. Przekaż `true` jako drugi argument, żeby otrzymać `Texture` zamiast `Texture2D`, jeśli używasz `Material.SetTexture`. |
| `callback(texture, userId)` | Funkcja otrzymuje teksturę (lub `nil`, jeśli pobieranie się nie powiodło) oraz identyfikator użytkownika. |

### Plakietka z nazwą gracza

| Nazwa | Opis |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Pozycja plakietki nad graczem w układzie współrzędnych świata. |

## Lokalny gracz

Poniższe składowe zwracają wartości tylko dla lokalnego gracza. Dla innego gracza funkcje odczytu zwracają `nil`, a metody niczego nie zmieniają.

### Uprawnienia do wywołań

Oprócz [reguł kontekstu](./context-and-permissions) obowiązują dwa dodatkowe warunki.

Metody dostępne tylko dla właściciela (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) wymagają lokalnego kontekstu właściciela. Może ich użyć każdy skrypt świata, skrypt awatara używanego przez lokalnego gracza (`IsWornByMe`) oraz skrypt rekwizytu przywołanego przez lokalnego gracza (`IsSpawnedByMe`). Pozostałe skrypty dostają błąd dostępu.

Metody ruchu (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) możesz wywołać z dowolnego skryptu. Gra wykonuje je tylko wtedy, gdy ustawienie ruchu bez udziału gracza (*move without user input*) pozwala na ruch wywołany z danego źródła. Skrypty świata i rekwizytów osadzonych w świecie zawsze mają to uprawnienie. W przypadku skryptów awatarów i rekwizytów decyduje ustawienie. Domyślnie zezwala na ruch wywołany przez awatary używane lub rekwizyty przywołane przez lokalnego gracza albo jego znajomego. Dodatkowo `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` i większość przeciążeń `TeleportPlayerTo` wywołanych ze skryptu awatara lub rekwizytu działa tylko w świecie, który pozwala na lot. Jeśli skrypt twojego awatara próbuje poruszyć graczem i nic się nie dzieje, najpierw sprawdź te dwa ustawienia.

### Właściwości

| Nazwa | Opis |
| --- | --- |
| `IsAuthenticated : bool` | Czy gracz jest uwierzytelniony. |
| `IsUsingVR : bool` | Czy gracz jest w trybie VR. |
| `ImmersionDepth : float` | Stopień zanurzenia gracza w wodzie, od `0` (poza wodą) do `1` (całkowite zanurzenie). |
| `IsImmobilized : bool` | Czy gracz jest unieruchomiony. |
| `IsFlying : bool` | Czy gracz leci. |
| `IsFlyingWithNoClip : bool` | Czy gracz leci bez kolizji. |
| `IsFlightAllowed : bool` | Czy bieżący świat zezwala na lot. |

### Metody

| Nazwa | Opis |
| --- | --- |
| `GetHeadingOffset() : float` | Kąt między kierunkiem do przodu przestrzeni gry a bieżącym kierunkiem do przodu gracza. |
| `GetPlaySpaceScale() : float` | Stosunek wysokości awatara do rzeczywistego wzrostu gracza. |
| `GetPlaySpaceOffset() : Vector3` | Lokalne przesunięcie od środka przestrzeni gry do pozycji gracza. |
| `GetControllerVelocity() : Vector3` | Bieżąca prędkość kontrolera gracza. |

### Ruch

| Nazwa | Opis |
| --- | --- |
| `Respawn() : void` | Odradza gracza. Tylko dla właściciela. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Włącza lub wyłącza lot i tryb bez kolizji. Tylko dla właściciela. |
| `SetImmobilized(bool isImmobilized) : void` | Unieruchamia gracza lub przywraca mu możliwość ruchu. Tylko dla właściciela. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Przykłada siłę do gracza. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Wyrzuca gracza z podaną prędkością. |
| `ResetAllForces() : void` | Zeruje wszystkie siły działające na gracza. |
| `PauseGroundConstraint() : void` | Na 0,1 s zwalnia ograniczenie utrzymujące gracza przy podłożu, żeby mógł się od niego oderwać. |
| `SetControllerVelocity(Vector3 velocity) : void` | Ustawia prędkość kontrolera gracza. |
| `SetPosition(Vector3 worldPosition) : void` | Przenosi gracza bez interpolacji, dopasowania do podłoża ani zachowania prędkości. Jeśli potrzebujesz większej kontroli, użyj [teleportacji](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Obraca gracza na tych samych zasadach. |

### Teleportacja

| Nazwa | Opis |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleportuje gracza do podanej pozycji i opcjonalnie stosuje różnicę obrotu. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportuje gracza do podanej pozycji i ustawia obrót podany w kątach Eulera. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportuje gracza do podanej pozycji i ustawia obrót. To przeciążenie pomija sprawdzanie, czy świat zezwala na lot. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleportuje gracza do pozycji i orientacji wskazanej przez komponent Transform. |

### Zmiana awatara

| Nazwa | Opis |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Wczytuje awatar lokalnemu graczowi. Zwraca `false`, dopóki trwa wspólny 3-sekundowy okres oczekiwania między zmianami awatara. Tylko dla właściciela. |

### Sterowanie IK

#### Właściwości

| Nazwa | Opis |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokalna oś kości lewej dłoni skierowana od nadgarstka ku wnętrzu dłoni. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokalna oś kości lewej dłoni skierowana od wnętrza dłoni ku kciukowi. |
| `IKRightWristToPalmAxis : Vector3` | Odpowiednia oś prawej dłoni. |
| `IKRightPalmToThumbAxis : Vector3` | Odpowiednia oś prawej dłoni. |

#### Metody

Wszystkie wagi mieszczą się w zakresie od `0.0` do `1.0`. Tych metod może używać tylko właściciel.

| Nazwa | Opis |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Waga głowy w systemie sterowania ciałem. |
| `SetBodyControlPelvisWeight(float value) : void` | Waga miednicy w systemie sterowania ciałem. |
| `SetBodyControlLeftArmWeight(float value) : void` | Waga lewej ręki w systemie sterowania ciałem. |
| `SetBodyControlRightArmWeight(float value) : void` | Waga prawej ręki w systemie sterowania ciałem. |
| `SetBodyControlLeftLegWeight(float value) : void` | Waga lewej nogi w systemie sterowania ciałem. |
| `SetBodyControlRightLegWeight(float value) : void` | Waga prawej nogi w systemie sterowania ciałem. |
| `SetBodyControlLocomotionWeight(float value) : void` | Waga lokomocji w systemie sterowania ciałem. |
