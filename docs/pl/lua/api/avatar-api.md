---
title: "AvatarAPI"
description: "Zmienna globalna AvatarAPI i obiekt Avatar: identyfikacja, wysokość, kości, parametry komponentu Animator i obrazy avatarów."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

`AvatarAPI` udostępnia dwa avatary. `AvatarAPI.LocalAvatar` wskazuje avatar lokalnego gracza, a `AvatarAPI.CurrentAvatar` wskazuje avatar, na którym działa skrypt. Z obiektu [Avatar](#avatar) można odczytać identyfikator, wysokość, kości szkieletu humanoidalnego i parametry komponentu Animator, a także zlecić pobranie obrazu avatara. Funkcje obsługi zdarzeń wczytania i usunięcia avatara opisano w sekcji [Zdarzenia avatara](./events#avatar-events).

## Właściwości statyczne [#static-properties]

| Nazwa | Opis |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar lokalnego gracza. |
| `CurrentAvatar : Avatar` | Avatar, na którym działa skrypt. Właściwość dostępna tylko w skryptach avatara. Próba jej odczytu w skrypcie propa lub świata zgłasza błąd `Access to property CurrentAvatar (get) denied in a PROP object context.` (lub `WORLD`) i zatrzymuje skrypt. |

## Avatar [#avatar]

Obiekt `Avatar` można uzyskać z `AvatarAPI` lub przez właściwość `Player.Avatar` obiektu [Player](./player-api#player).

### Właściwości [#properties]

| Właściwość | Opis |
| --- | --- |
| `AvatarID : string` | Identyfikator zasobu avatara lub pusty ciąg znaków, gdy żaden avatar nie jest wczytany. |
| `Wearer : Player` | Obiekt [Player](./player-api#player) reprezentujący gracza korzystającego z avatara. |
| `IsLoaded : bool` | Określa, czy avatar gracza jest wczytany w lokalnym kliencie. Ma wartość `false` podczas wczytywania, gdy klient wyświetla model Lookalike lub postać zastępczą z powodu blokady avatara lub błędu wczytywania, a także po zwolnieniu ukrytego avatara z pamięci (patrz [Zdarzenia avatara](./events#avatar-events)). |
| `IsHuman : bool` | Określa, czy komponent Animator avatara korzysta ze szkieletu humanoidalnego. |

### Wysokość [#height]

| Metoda | Opis |
| --- | --- |
| `GetHeight() : float` | Zwraca wysokość avatara lub wysokość punktu widoku, gdy żaden avatar nie jest wczytany. |
| `GetInitialHeight() : float` | Zwraca początkową wysokość avatara lub `1.6`, gdy żaden avatar nie jest wczytany. |

### Kości [#bones]

| Metoda | Opis |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Sprawdza, czy avatar ma wskazaną kość szkieletu humanoidalnego. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Zwraca pozycję kości w układzie współrzędnych świata lub `nil`, jeśli kości brakuje. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Zwraca obrót kości w układzie współrzędnych świata lub `nil`, jeśli kości brakuje. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Zwraca obie wartości lub `nil`, jeśli kości brakuje. |

Typ `HumanBodyBones` pochodzi z modułu `UnityEngine`, a przykładowa wartość to `UnityEngine.HumanBodyBones.Head`.

### Parametry komponentu Animator [#animator-parameters]

| Metoda | Opis |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Sprawdza, czy komponent Animator avatara ma wskazany parametr. |
| `GetParameterAsBool(string parameterName) : bool` | Zwraca parametr jako wartość logiczną lub `nil`, jeśli parametr nie istnieje. |
| `GetParameterAsInt(string parameterName) : int` | Zwraca parametr jako liczbę całkowitą lub `nil`, jeśli parametr nie istnieje. |
| `GetParameterAsFloat(string parameterName) : float` | Zwraca parametr jako liczbę zmiennoprzecinkową lub `nil`, jeśli parametr nie istnieje. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Ustawia parametr. Metoda konwertuje wartość na rzeczywisty typ parametru. |

`SetParameter` działa według tych samych reguł co pozostałe [mechanizmy zapisu parametrów](/avatars/parameter-setters/). [Parametry podstawowe](/avatars/animator-parameters/), takie jak `MovementX` lub `GestureLeft`, są tylko do odczytu, więc metoda pomija je bez zgłaszania błędu. W avatarze lokalnego gracza zmiana działa tak samo jak zmiana z menu. Wartości synchronizowanych parametrów docierają do innych graczy, a Advanced Avatar Settings (AAS) w szybkim menu i menu głównym pokazują nową wartość. W avatarze innego gracza wartość zmienia się tylko w lokalnym kliencie.

`SetParameter` nie zmienia parametru typu Float, Int lub Bool, gdy wartość jest równa ostatniej wartości zapisanej przez grę, nawet jeśli w międzyczasie parametr został zmieniony bezpośrednio w komponencie Animator (na przykład za pomocą metody zapisu na obiekcie `Animator` w Lua). Wyjątkiem są parametry typu Trigger, które aktywują się ponownie przy każdym wywołaniu. Aby ponowny zapis tej samej wartości odniósł skutek, stosuj tylko jeden sposób zapisu danego parametru. Szczegóły zawiera strona [Mechanizmy zapisu parametrów](/avatars/parameter-setters/).

Każdy skrypt może wywołać `SetParameter`, niezależnie od rodzaju zawartości i jej właściciela. Parametry lokalnego avatara może więc ustawić także skrypt świata lub propa. Gdy przełącznik uruchamiania skryptu jest włączony, skrypt avatara działa tylko u gracza korzystającego z tego avatara. Wywołanie `AvatarAPI.CurrentAvatar.SetParameter(...)` zmienia wówczas jego własny avatar, a wartości synchronizowanych parametrów docierają do pozostałych graczy.

### Obraz avatara [#avatar-picture]

Obraz trzeba najpierw pobrać, dlatego `RequestImage` nie zwraca wartości i wywołuje przekazaną funkcję po zakończeniu żądania. Zastosowanie metody pokazuje [przykład z profilem gracza i obrazem avatara](../examples/player-profile-picture).

| Metoda | Opis |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Zleca pobranie obrazu avatara. Przekaż `true`, aby otrzymać `Texture` zamiast `Texture2D`. |
| `callback(texture, avatarId)` | Funkcja otrzymuje teksturę (lub `nil`, jeśli pobieranie się nie powiodło) i identyfikator avatara. |
