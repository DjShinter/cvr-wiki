---
title: "AvatarAPI"
description: "Globalny obiekt AvatarAPI i obiekt Avatar. Tożsamość, wysokość, kości, parametry komponentu Animator i obraz awatara."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` udostępnia dwa odwołania do awatarów. `AvatarAPI.LocalAvatar` wskazuje awatar lokalnego gracza, a `AvatarAPI.CurrentAvatar` wskazuje awatar, na którym działa skrypt. Z obiektu [Avatar](#avatar) możesz odczytać identyfikator, wysokość, kości szkieletu humanoidalnego i parametry komponentu Animator. Możesz też poprosić o obraz awatara. Funkcje wywoływane przy wczytaniu i usunięciu awatara opisano w sekcji [Zdarzenia awatara](./events#avatar-events).

## Właściwości statyczne

| Nazwa | Opis |
| --- | --- |
| `LocalAvatar : Avatar` | Awatar lokalnego gracza. |
| `CurrentAvatar : Avatar` | Awatar, na którym działa skrypt. Ta właściwość jest dostępna tylko w skryptach awatara. Pozostałe skrypty dostają błąd dostępu. |

## Avatar

Obiekt `Avatar` pobierzesz z `AvatarAPI` albo przez właściwość `Player.Avatar` obiektu [Player](./player-api#player).

### Właściwości

| Właściwość | Opis |
| --- | --- |
| `AvatarID : string` | Identyfikator zasobu awatara. |
| `Wearer : Player` | Obiekt [Player](./player-api#player) gracza, który używa awatara. |
| `IsLoaded : bool` | Określa, czy wczytano awatar. |
| `IsHuman : bool` | Określa, czy komponent Animator awatara obsługuje szkielet humanoidalny. |

### Wysokość

| Metoda | Opis |
| --- | --- |
| `GetHeight() : float` | Wysokość awatara. Jeśli awatar nie jest wczytany, zwraca wysokość punktu widzenia. |
| `GetInitialHeight() : float` | Początkowa wysokość awatara. Jeśli awatar nie jest wczytany, zwraca `1.6`. |

### Kości

| Metoda | Opis |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Określa, czy w szkielecie humanoidalnym awatara jest wskazana kość. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Pozycja kości w układzie współrzędnych świata lub `nil`, jeśli nie ma tej kości. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Obrót kości w układzie współrzędnych świata lub `nil`, jeśli nie ma tej kości. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Obie wartości lub `nil`, jeśli nie ma tej kości. |

Typ `HumanBodyBones` pochodzi z modułu `UnityEngine`. Przykładowa wartość to `UnityEngine.HumanBodyBones.Head`.

### Parametry komponentu Animator

| Metoda | Opis |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Określa, czy komponent Animator awatara ma wskazany parametr. |
| `GetParameterAsBool(string parameterName) : bool` | Parametr jako wartość logiczna lub `nil`, jeśli parametr nie istnieje. |
| `GetParameterAsInt(string parameterName) : int` | Parametr jako wartość całkowita lub `nil`, jeśli parametr nie istnieje. |
| `GetParameterAsFloat(string parameterName) : float` | Parametr jako wartość zmiennoprzecinkowa lub `nil`, jeśli parametr nie istnieje. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Ustawia parametr. Metoda konwertuje podaną wartość na faktyczny typ parametru. |

`SetParameter` działa według tych samych zasad co inne [mechanizmy zapisu parametrów](/avatars/parameter-setters/). [Parametry podstawowe](/avatars/animator-parameters/), takie jak `MovementX` czy `GestureLeft`, są tylko do odczytu, więc metoda pomija próbę zapisu bez zgłaszania błędu. W przypadku awatara lokalnego gracza wywołanie przechodzi przez `PlayerSetup.ChangeAnimatorParam`. Dzięki temu synchronizowane parametry docierają do innych graczy, a menu AAS pokazuje aktualne wartości. Gdy ustawisz parametr awatara innego gracza, wartość zmieni się tylko w twoim kliencie gry.

:::note[Coming in public-nightly]
Od kompilacji 27075534 (2026-12-02) `SetParameter` pomija zapis wartości zmiennoprzecinkowej, całkowitej lub logicznej, jeśli jest taka sama jak ostatnia wartość zapisana przez grę. Dzieje się tak nawet wtedy, gdy w międzyczasie parametr zmienił się bezpośrednio w komponencie Animator, na przykład po wywołaniu metody zapisu na obiekcie `Animator` w Lua. Parametry typu Trigger uruchamiają się przy każdym wywołaniu. Używaj jednego sposobu zapisu danego parametru, jeśli ta sama wartość ma zadziałać po ponownym zapisie. Szczegóły znajdziesz na stronie [Mechanizmy zapisu parametrów](/avatars/parameter-setters/).
:::

Sprawdzanie dostępu dopuszcza wszystkie typy skryptów niezależnie od właściciela. Skrypt świata lub rekwizytu też może więc zmieniać parametry lokalnego awatara.

### Obraz awatara

Obraz trzeba najpierw pobrać. `RequestImage` nie zwraca wartości i wywołuje twoją funkcję po zakończeniu żądania. Zobacz, jak to działa w [przykładzie z profilem gracza i obrazem awatara](../examples/player-profile-picture).

| Metoda | Opis |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Żąda pobrania obrazu awatara. Przekaż `true`, jeśli chcesz otrzymać `Texture` zamiast `Texture2D`. |
| `callback(texture, avatarId)` | Funkcja otrzymuje teksturę (lub `nil`, jeśli pobieranie się nie powiodło) oraz identyfikator awatara. |
