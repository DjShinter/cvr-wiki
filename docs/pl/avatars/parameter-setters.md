---
title: "Mechanizmy zapisu parametrów"
description: "Zapis parametrów komponentu Animator avatara w grze przez OSC, menu AAS, profile, strumienie parametrów, sterowniki, kontakty, czujniki, Lua i WASM oraz zakres synchronizacji w każdym z tych mechanizmów."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Gra pozwala zapisywać parametry avatara na kilka sposobów, a od wybranego mechanizmu zależy, czy zmiana trafi do innych graczy. Większość mechanizmów korzysta z metody `AvatarAnimatorManager.SetParameter`, która pomija parametry podstawowe i sterowane krzywą animacji, a na kliencie gracza korzystającego z avatara aktualizuje pakiet danych AAS. W przypadku lokalnego avatara metoda `PlayerSetup.ChangeAnimatorParam` zleca w ten sposób zapis i dodatkowo aktualizuje menu. Kontakty, czujniki i WASM odwołują się bezpośrednio do komponentu `Animator` Unity, więc ich zmiany pozostają na kliencie, który je wykonuje.

## Mechanizmy [#mechanisms]

| Mechanizm | Kod gry | Sposób zapisu | Synchronizacja |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | Zapis przechodzi przez `ChangeAnimatorParam(..., OSC)`. OSC przyjmuje wartości całkowite, zmiennoprzecinkowe i logiczne, a przy wiadomości bez argumentu gra zapisuje `1.0`. Wartości zmiennoprzecinkowe trafiają także do modułów opisanych na stronie [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking/). | tak |
| Menu AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` lub `ChangeAnimatorParam(..., MainMenu)`. | tak |
| Profile | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | Przy wczytywaniu profilu metoda `ApplyAdvancedSettingsFileProfile` przekazuje każdą zapisaną wartość do `SetParameter`. | tak |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Dla celu `AvatarAnimator` strumień wywołuje `ChangeAnimatorParam` wyłącznie na avatarze lokalnego gracza. Dla pozostałych celów zapisuje wartość w komponencie `Animator` Unity, w `CVRVariableBuffer` lub w propie. Cele opisuje strona [Strumienie parametrów](/avatars/parameter-streams/). | tylko dla celu `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Sterownik korzysta z `AvatarAnimatorManager.SetParameter` dla komponentu Animator lokalnego avatara, a dla każdego innego wywołuje bezpośrednio `Animator.SetFloat`/`SetInteger`/`SetBool`. | na lokalnym avatarze |
| Kontakty (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Komponent zapisuje wartość kontaktu za pomocą `Animator.SetFloat`, `SetInteger` lub `SetBool`. | nie |
| Czujniki (`Sensor`) | `Koneko.Sensors.Sensor` | Czujnik przekazuje `Distance`, `BoxDistance`, składowe odległości ze znakiem, składowe obrotu i wartości dla poszczególnych celów za pomocą metod `Animator.Set*`. | nie |
| Lua | `ABI_RC.API.Avatar` | Metoda `Avatar.SetParameter` używa `ChangeAnimatorParam` na lokalnym avatarze. W zdalnych kopiach zapisuje przez `AvatarAnimatorManager.SetParameter`, więc zmiana pozostaje na kliencie wykonującym zapis. Szczegóły opisuje strona [AvatarAPI](/lua/api/avatar-api#animator-parameters). | na lokalnym avatarze |
| WASM | przestrzeń nazw `WasmScripting.Bindings.UnityEngine` | Skrypty korzystają z metod Unity `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` w komponentach Animator, do których mają dostęp. | nie |

Wiersze oznaczone jako „nie” dotyczą zapisów, które omijają pakiet danych AAS. W przypadku kontaktów i czujników synchronizacja zazwyczaj jest zbędna, ponieważ te komponenty zwykle działają na każdym kliencie, a każdy klient oblicza własną wartość.

## Metoda obsługująca zapis i aktualizację menu [#the-central-dispatcher]

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

Wartość `ParameterChangeSource` (`Default`, `QuickMenu`, `MainMenu` lub `OSC`) służy wyłącznie do ustalenia, które menu powiadomić. Dzięki temu gra pomija menu, z którego pochodzi zmiana. Zapis wartości zawsze wykonuje `AvatarAnimatorManager.SetParameter`.

## Warunki zapisu i parametry tylko do odczytu [#read-only-protection]

W menedżerze komponentu Animator metoda `SetParameter(name, value)` zapisuje wartość pod warunkiem, że parametr istnieje, jest poprawny i jest dostępny do zapisu.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Parametr jest dostępny tylko do odczytu, jeśli steruje nim krzywa animacji lub jeśli należy do 25 [parametrów podstawowych](/avatars/animator-parameters/). Do tej grupy zaliczają się teraz również `Swimming`, `AFK` i `IsAnimatorEnabled`, których zapis był możliwy we wcześniejszych buildach gry. Sama gra zapisuje parametry podstawowe za pośrednictwem właściwości o określonych typach w `AvatarAnimatorManager` (na przykład `MovementX = 1f`). Właściwości te pomijają sprawdzenie, czy parametr dopuszcza zapis.

## Wpływ zapisu na synchronizację [#sync-side-effects]

Klasa `AvatarAnimatorManager` nadpisuje metody zapisu wartości zmiennoprzecinkowych, całkowitych i logicznych. Po zapisaniu wartości w komponencie Animator zgłasza zdarzenia `OnParameterChangedFloat`/`Int`/`Bool`, z których korzysta OSC przy wysyłaniu wartości. Na kliencie gracza korzystającego z avatara aktualizuje też wpis parametru w pakiecie danych AAS i oznacza go jako zmieniony, o ile parametr ma przydzielone miejsce w układzie danych synchronizacji. Nie mają go parametry lokalne z prefiksem `#`, parametry przekraczające budżet ani żaden parametr avatara z wyłączoną funkcją Advanced Avatar Settings. Wyzwalacze nigdy nie trafiają do pakietu. Układ danych opisuje strona [Synchronizacja AAS i profile](/avatars/aas-bookkeeping/).

:::note[Nowości w gałęzi public-nightly]
Od buildu 27075534 (2026-12-02) gra zapamiętuje dla każdego parametru ostatnią zapisaną przez siebie wartość zmiennoprzecinkową, całkowitą lub logiczną. Dopóki sama nie zresetuje komponentu Animator, na przykład po podmianie klipu, pomija ponowny zapis tej samej wartości bez sprawdzania bieżącego stanu komponentu. Jeśli w tym czasie wartość zmieni kontakt, czujnik lub skrypt Lua przez metodę zapisu komponentu `Animator`, próba ponownego zapisania wcześniejszej wartości przez `SetParameter`, `ChangeAnimatorParam` lub sterownik komponentu Animator niczego nie zmieni. Wyzwalacze są wyjątkiem i uruchamiają się przy każdym zapisie.
:::

## Obsługa wiadomości OSC [#osc-dispatch]

Moduł `OSCAvatarModule` rejestruje osobną kolejkę dla każdego typu wartości. Podczas obsługi każdej z kolejek gra wyszukuje parametr na podstawie skrótu nazwy i wywołuje `ChangeAnimatorParam` z wartością `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

OSC przesyła wartości logiczne jako `1` lub `0`. Mod może śledzić żądania zapisu przychodzące przez OSC za pomocą statycznych funkcji obsługi zdarzeń `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` i `OnIncomingAvatarNullOSCParameter`.

