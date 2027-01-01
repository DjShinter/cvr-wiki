---
title: "Parametry komponentu Animator"
description: "Parametry komponentu Animator avatara w ChilloutVR: odczyt i zapis, 25 podstawowych, przekazywanie innym graczom, lokalny prefiks # i dostęp ze skryptów."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

Gra steruje 25 parametrami komponentu Animator avatara. Wystarczy zadeklarować parametr o odpowiedniej nazwie w kontrolerze animacji, a gra będzie zapisywać jego wartość. Skrypty, OSC i menu Advanced Settings nie mogą zmieniać tych parametrów. Klienci innych graczy pobierają wartości z danych ruchu gracza korzystającego z avatara lub obliczają je samodzielnie. Za synchronizację pozostałych parametrów odpowiada funkcja [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Parametry podstawowe [#core-parameters]

Wszystkie 25 parametrów podstawowych jest dostępnych wyłącznie do odczytu dla pozostałych mechanizmów zapisu (zob. [Mechanizmy zapisu parametrów](/avatars/parameter-setters/)). Kolumna Typ określa rodzaj wartości zapisywanej przez grę. Parametr podstawowy można zadeklarować z innym typem, a gra przeliczy wartość na tej samej zasadzie co przy każdym zapisie. W przypadku Int gra zaokrągla wartość, dla Bool zapisuje `true` od progu `0.5`, a Trigger ustawia od progu `0.5` i resetuje poniżej niego. Domyślny kontroler CCK `AvatarAnimator` deklaruje `Emote` i `Toggle` jako Float, a `CancelEmote` jako Trigger.

| Nazwa | Typ | Źródło wartości u innych graczy | Uwagi |
| --- | --- | --- | --- |
| `MovementX` | `float` | dane ruchu | Sygnał sterowania ruchem w bok. Dla lokalnego gracza gra mnoży sygnał przez mnożnik sprintu i dzieli przez mnożnik sprintu świata, więc przy chodzeniu wartość jest mniejsza niż `1.0`, a przy sprincie dochodzi do `1.0`. |
| `MovementY` | `float` | dane ruchu | Sygnał ruchu do przodu, skalowany tak samo jak w przypadku ruchu w bok. |
| `Grounded` | `bool` | flaga ruchu | Wartość prawdziwa, gdy gracz dotyka podłoża, pływa, siedzi lub gra jest wstrzymana. |
| `Crouching` | `bool` | flaga ruchu | Stan kucania. |
| `Prone` | `bool` | flaga ruchu | Stan leżenia. |
| `Flying` | `bool` | flaga ruchu | Wartość prawdziwa podczas lotu lub sterowania w stanie nieważkości. |
| `Sitting` | `bool` | flaga ruchu | Wartość prawdziwa, gdy gracz zajmuje siedzenie. |
| `Swimming` | `bool` | flaga ruchu | Wartość prawdziwa, gdy kontroler korzysta z animacji pływania. |
| `GestureLeft` | `float` | dane ruchu | Gest lewej dłoni, zob. [Gesty dłoni](/avatars/hand-gestures/). |
| `GestureRight` | `float` | dane ruchu | Gest prawej dłoni. |
| `GestureLeftIdx` | `int` | obliczany lokalnie | Wartość `GestureLeft` zaokrąglona do najbliższej liczby całkowitej, aktualizowana przy każdym zapisie `GestureLeft`. |
| `GestureRightIdx` | `int` | obliczany lokalnie | Analogiczna wartość dla prawej dłoni. |
| `Toggle` | `int` | dane ruchu (bajt) | Wybrany stan przełącznika, od `0` do `7`. |
| `Emote` | `int` | dane ruchu (bajt) | `0` oznacza brak emotki, wartości od `1` do `8` odtwarzają odpowiednio `Emote1` do `Emote8`. U lokalnego gracza wartość wraca do `0` po 0,1 s. |
| `CancelEmote` | `bool` | obliczany lokalnie | Ustawiany, gdy trzeba przerwać emotkę. W zdalnych kopiach gra oblicza wartość w każdej klatce, zgodnie z opisem poniżej. |
| `AFK` | `bool` | flaga ruchu | Wartość prawdziwa, gdy przy włączonym wykrywaniu AFK w VR gracz zdjął gogle lub gdy użył przełącznika AFK. |
| `IsLocal` | `bool` | obliczany lokalnie | `true` na lokalnym avatarze, `false` na każdej zdalnej kopii. |
| `IsFriend` | `bool` | obliczany lokalnie | Określa, czy oglądający ma na liście znajomych gracza korzystającego z avatara. Na lokalnym avatarze zawsze `false`. |
| `DistanceTo` | `float` | obliczany lokalnie | Odległość lokalnego gracza od danego avatara w metrach. Na lokalnym avatarze `0`. |
| `VisemeIdx` | `int` | obliczany lokalnie | Bieżący wizem od `0` do `14`, wyznaczany przez mechanizm synchronizacji ruchu ust u odbiorcy. |
| `VisemeLoudness` | `float` | obliczany lokalnie | Głośność wizemu. W trybie synchronizacji ruchu ust na podstawie wizemów wynosi `1 - peak`, gdy wizem ma indeks `0` (cisza). Aby otrzymać krzywą odpowiadającą mówieniu, odwróć tę wartość. W trybach pojedynczego blendshape’u i kości żuchwy parametr zawiera wagę bez przeliczenia. |
| `VelocityX` | `float` | obliczany lokalnie | Składowa X prędkości w układzie współrzędnych świata. Dla lokalnego avatara jest to prędkość kontrolera ruchu, a dla zdalnych avatarów prędkość obiektu głównego przekazywana przez sieć. |
| `VelocityY` | `float` | obliczany lokalnie | Składowa Y (pionowa) prędkości w układzie współrzędnych świata. |
| `VelocityZ` | `float` | obliczany lokalnie | Składowa Z prędkości w układzie współrzędnych świata. |
| `IsAnimatorEnabled` | `bool` | obliczany lokalnie | `true` od momentu konfiguracji. Na avatarach innych graczy wynosi `false`, gdy gra ukrywa avatar z powodu pola widzenia, odległości lub rangi. |

Wartości domyślne parametrów podstawowych z kontrolera nie są miarodajne. Gra nadpisuje je podczas konfiguracji avatara, po podmianie animacji siedzenia lub śmierci w [slocie podmiany klipu](/avatars/override-slots-and-layers/), gdy ustawienie Dehumanize Remote Avatars u oglądającego usuwa lub przywraca humanoidalny szkielet avatara oraz przy ponownym wyświetleniu ukrytego avatara innego gracza. Podczas konfiguracji `IsAnimatorEnabled` ma wartość `true` na każdym avatarze, także lokalnym, a `DistanceTo` ma wartość `-1` do pierwszej aktualizacji. W Lua `Player.Core` udostępnia `GestureLeftIdx` i `GestureRightIdx` również wtedy, gdy kontroler ich nie deklaruje.

### Zmiany w zestawie parametrów podstawowych [#what-changed]

`Swimming`, `AFK` i `IsAnimatorEnabled` należą teraz do parametrów podstawowych. We wcześniejszych buildach gry `Swimming` i `AFK` były parametrami lokalnymi z możliwością zapisu. Obecnie są dostępne wyłącznie do odczytu i docierają do innych graczy we flagach ruchu. Nowym parametrem jest `IsAnimatorEnabled`.

CCK 4.0.4 pomija `IsAnimatorEnabled` przy obliczaniu budżetu synchronizacji zaawansowanych ustawień avatara.

## Przekazywanie wartości parametrów podstawowych innym graczom [#how-core-values-reach-other-players]

Dane ruchu gracza zawierają `MovementX`, `MovementY`, `GestureLeft` i `GestureRight` jako wartości zmiennoprzecinkowe, `Emote` i `Toggle` jako bajty oraz `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` i `AFK` jako bity flag. Każdy klient odbiorcy zapisuje je w swojej kopii avatara gracza w każdej klatce. Odbiorcy nie stosują wartości `CancelEmote` lokalnego gracza, lecz obliczają ją samodzielnie, zgodnie z opisem poniżej.

Wyjątkiem jest odtwarzanie animacji śmierci w walce. Do jej zakończenia zdalne kopie nie stosują wartości `Grounded` i `Emote` pochodzących z danych ruchu gracza.

Pozostałe wartości klient odbiorcy oblicza na podstawie własnego stanu: `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` i `IsAnimatorEnabled`.

Na lokalnym avatarze `CancelEmote` ma wartość `true`, gdy gracz steruje ruchem podczas odtwarzania emotki. Na avatarach innych graczy aktualizacja w każdej klatce ustawia `CancelEmote` na `true` tylko wtedy, gdy trwa odtwarzanie emotki, a gracz wysyła sygnał sterowania ruchem (z wyjątkiem animacji śmierci w walce). W pozostałych przypadkach ustawia `false`. Gra wymusza też `true` przy ponownym wyświetleniu ukrytego avatara innego gracza oraz na początku i końcu animacji śmierci, do kolejnej zwykłej aktualizacji. Przed wersją 2026.4.0 odbiorcy stosowali wartość `CancelEmote` z danych ruchu gracza korzystającego z avatara.

## Prefiks `#` parametrów lokalnych [#local-only--prefix]

Parametr o nazwie zaczynającej się od `#` jest lokalny. Parametry lokalne i parametry typu `Trigger` nigdy nie podlegają synchronizacji i nie zajmują miejsca w budżecie AAS. Stosuj prefiks `#` w nazwach parametrów stanu menu, przełączników do debugowania i innych parametrów, których wartość ma pozostać na lokalnym kliencie.

## Synchronizacja pozostałych parametrów przez AAS [#everything-else-aas-sync]

Parametr podlega synchronizacji przez Advanced Avatar Settings, jeśli nie jest lokalny, nie jest wyzwalaczem ani parametrem podstawowym i nie steruje nim krzywa animacji. Wymaga to zaznaczenia pola Advanced Settings komponentu [CVR Avatar](/cck/components/cvr-avatar) i zmieszczenia parametru w budżecie 3200 bitów. Szczegóły opisuje strona [Synchronizacja AAS i profile](/avatars/aas-bookkeeping/).

## Dostęp ze skryptów [#scripting-view]

Skrypty Lua mogą odczytywać część parametrów przez `Player.Core` (zob. [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` i `AFK`.

Parametry `IsLocal`, `IsFriend`, `IsAnimatorEnabled` i `VelocityX/Y/Z` nie są dostępne przez `Player.Core`. Jeśli avatar je deklaruje, można je odczytać z avatara za pomocą `Avatar.GetParameterAsBool` lub `GetParameterAsFloat`.

Skrypty WASM w światach i propach mogą odczytywać parametry podstawowe dowolnego gracza z komponentu `Animator` na obiekcie głównym jego avatara. Są one dostępne wyłącznie do odczytu. Pobierz avatar za pomocą `GetWornAvatar()` na obiekcie `CVR.Player`, a jego obiekt główny za pomocą `GetRootObject()`, następnie wywołaj `GetComponent<Animator>()` oraz `GetFloat`, `GetBool` lub `GetInteger`. Na każdym etapie sprawdź, czy wynik nie jest równy `null`, ponieważ avatar gracza może jeszcze się wczytywać na tym kliencie, być zablokowany lub odfiltrowany, mieć wymuszone wyświetlanie w postaci Lookalike lub zostać usunięty z pamięci po dłuższym ukryciu. Gdy avatar gracza jest ukryty wyłącznie ze względu na odległość lub limit Max Shown Avatar Limit u oglądającego, gra wyświetla [Lookalike](/avatars/lookalikes), ale `GetWornAvatar()` nadal zwraca avatar do momentu usunięcia go z pamięci (Unload Hidden Avatars After, domyślnie 60 sekund). W przypadku ukrycia przez Cull Avatars by View metoda nadal zwraca avatar, ponieważ ukrywanie według pola widzenia nigdy nie usuwa go z pamięci. W obu przypadkach obiekt główny jest nieaktywny, a aktualizacja parametrów podstawowych ustaje do czasu ponownego wyświetlenia avatara (zob. [Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Za każdym razem pobieraj komponent Animator na nowo, ponieważ gra zastępuje go, gdy gracz zmienia avatar lub gdy ukryty avatar zostaje ponownie wczytany. Odczyt parametru niezadeklarowanego w kontrolerze zwraca `0`. Metody zapisu zgłaszają wyjątek, ponieważ avatar należy do zawartości zewnętrznej względem skryptu (`... requires Self scope, the target object is ExternalContent.`). W skrypcie avatara również `GetComponent` oraz metody odczytu zgłaszają wyjątki, podobnie jak każde wywołanie ze sprawdzaniem dostępu (zob. [Mechanizmy zapisu parametrów](/avatars/parameter-setters/#wasm-scripts)).

Poniższy skrypt świata lub propa zapisuje wpis w logu w każdej klatce, gdy lokalny gracz wskazuje lewą dłonią, a parametr `Grounded` ma wartość prawdziwą.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

Aby obserwować wartości podczas testowania, użyj monitora OSC nasłuchującego na porcie, na który gra wysyła dane. Gra przekazuje przez OSC każdą zmianę wartości zadeklarowanego parametru, w tym parametrów podstawowych (zob. [OSC](/avatars/osc/)).
