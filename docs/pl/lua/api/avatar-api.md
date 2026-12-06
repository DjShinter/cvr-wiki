---
title: "AvatarAPI"
description: "Globalny obiekt AvatarAPI i typ Avatar udostępniają identyfikator, wysokość, kości, parametry komponentu Animator oraz obraz avatara."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` udostępnia dwa odwołania do avatarów. `AvatarAPI.LocalAvatar` wskazuje avatar lokalnego gracza, a `AvatarAPI.CurrentAvatar` wskazuje ten, na którym działa skrypt. Obiekt [Avatar](#avatar) pozwala odczytać identyfikator, wysokość, kości szkieletu humanoidalnego i parametry komponentu Animator, a także zlecić pobranie obrazu avatara. Funkcje wywoływane przy wczytaniu i usunięciu avatara opisano w sekcji [Zdarzenia avatara](./events#avatar-events).

## Właściwości statyczne [#static-properties]

| Nazwa | Opis |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar lokalnego gracza. |
| `CurrentAvatar : Avatar` | Avatar, na którym działa skrypt. Właściwość jest dostępna wyłącznie dla skryptów avatara, a próba odczytu z innego skryptu kończy się błędem dostępu. |

## Avatar [#avatar]

Obiekt `Avatar` jest dostępny zarówno w `AvatarAPI`, jak i przez właściwość `Player.Avatar` obiektu [Player](./player-api#player).

### Właściwości [#properties]

| Właściwość | Opis |
| --- | --- |
| `AvatarID : string` | Identyfikator zasobu avatara. |
| `Wearer : Player` | Obiekt [Player](./player-api#player) reprezentujący gracza korzystającego z avatara. |
| `IsLoaded : bool` | Informacja o tym, czy avatar jest wczytany. |
| `IsHuman : bool` | Informacja o tym, czy komponent Animator avatara korzysta ze szkieletu humanoidalnego. |

### Wysokość [#height]

| Metoda | Opis |
| --- | --- |
| `GetHeight() : float` | Zwraca wysokość avatara, a gdy nie wczytano żadnego avatara, podaje wysokość punktu widoku. |
| `GetInitialHeight() : float` | Zwraca początkową wysokość avatara lub `1.6`, gdy nie wczytano żadnego avatara. |

### Kości [#bones]

| Metoda | Opis |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Sprawdza, czy szkielet humanoidalny avatara ma wskazaną kość. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Zwraca pozycję kości w układzie współrzędnych świata lub `nil`, jeśli tej kości brakuje. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Zwraca obrót kości w układzie współrzędnych świata lub `nil`, jeśli tej kości brakuje. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Zwraca pozycję i obrót kości w układzie współrzędnych świata lub `nil`, jeśli tej kości brakuje. |

Typ `HumanBodyBones` udostępnia moduł `UnityEngine`, a jedną z jego wartości jest `UnityEngine.HumanBodyBones.Head`.

### Parametry komponentu Animator [#animator-parameters]

| Metoda | Opis |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Sprawdza, czy w komponencie Animator avatara istnieje parametr o podanej nazwie. |
| `GetParameterAsBool(string parameterName) : bool` | Zwraca wartość parametru jako wartość logiczną lub `nil`, jeśli parametr nie istnieje. |
| `GetParameterAsInt(string parameterName) : int` | Zwraca wartość parametru jako liczbę całkowitą lub `nil`, jeśli parametr nie istnieje. |
| `GetParameterAsFloat(string parameterName) : float` | Zwraca wartość parametru jako liczbę zmiennoprzecinkową lub `nil`, jeśli parametr nie istnieje. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Przekształca podaną wartość na typ docelowego parametru i zapisuje ją w tym parametrze. |

`SetParameter` podlega tym samym regułom co inne [mechanizmy zapisu parametrów](/avatars/parameter-setters/). Ponieważ [parametry podstawowe](/avatars/animator-parameters/), takie jak `MovementX` czy `GestureLeft`, służą wyłącznie do odczytu, metoda pomija próby zapisu bez zgłaszania błędu. W przypadku avatara lokalnego gracza zapis odbywa się przez `PlayerSetup.ChangeAnimatorParam`, dzięki czemu wartości synchronizowanych parametrów docierają do innych graczy, a menu AAS się aktualizuje. W przypadku avatara innego gracza wartość zmienia się tylko w kliencie, który wykonuje skrypt.

:::note[Nowości w gałęzi public-nightly]
Od buildu 27075534 (2026-12-02) `SetParameter` pomija zapis do parametru typu Float, Int lub Bool, jeśli podana wartość jest taka sama jak ostatnia wartość zapisana przez grę, nawet gdy w międzyczasie parametr zmienił się bezpośrednio w komponencie Animator, np. po wywołaniu metody zapisu na obiekcie `Animator` w Lua. Parametry typu Trigger stanowią wyjątek, ponieważ każde wywołanie aktywuje je ponownie. Jeśli ponowny zapis tej samej wartości ma odnieść skutek, używaj tylko jednego z tych sposobów zapisu dla danego parametru. Szczegóły opisano na stronie [Mechanizmy zapisu parametrów](/avatars/parameter-setters/).
:::

Reguła dostępu dopuszcza każdy typ skryptu niezależnie od właściciela, dlatego parametry lokalnego avatara może zmieniać również skrypt świata lub propa.

### Obraz avatara [#avatar-picture]

Ponieważ obraz trzeba najpierw pobrać, `RequestImage` nie zwraca wartości, tylko wywołuje przekazaną funkcję po zakończeniu żądania. Działanie metody pokazuje [przykład z profilem gracza i obrazem avatara](../examples/player-profile-picture).

| Metoda | Opis |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Zleca pobranie obrazu avatara. Przekaż `true`, aby funkcja obsługi otrzymała `Texture` zamiast `Texture2D`. |
| `callback(texture, avatarId)` | Metoda przekazuje tej funkcji teksturę (lub `nil`, jeśli pobieranie się nie powiodło) oraz identyfikator avatara. |
