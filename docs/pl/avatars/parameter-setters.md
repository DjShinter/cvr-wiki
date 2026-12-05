---
title: "Mechanizmy zapisu parametrów"
description: "Wszystkie sposoby zapisu parametrów komponentu Animator awatara podczas działania gry (OSC, menu AAS, profile, strumienie parametrów, sterowniki, kontakty, czujniki, Lua i WASM) oraz ich obsługa synchronizacji."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Parametry awatara możesz zmieniać na kilka sposobów. Od wybranego mechanizmu zależy, czy zmiana się zsynchronizuje. Większość mechanizmów wywołuje `AvatarAnimatorManager.SetParameter`, który pomija parametry podstawowe i te sterowane przez krzywe animacji, a na kliencie gracza używającego awatara aktualizuje pakiet danych AAS. W przypadku lokalnego awatara `PlayerSetup.ChangeAnimatorParam` wywołuje tę metodę i dodatkowo aktualizuje menu. Mechanizmy odwołujące się bezpośrednio do komponentu `Animator` Unity (kontakty, czujniki i WASM) zmieniają tylko lokalny komponent Animator.

## Mechanizmy

| Mechanizm | Kod gry | Sposób zapisu | Synchronizuje się? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Obsługuje wartości całkowite, zmiennoprzecinkowe i logiczne. Wiadomość bez argumentu zapisuje `1.0`. Wartości zmiennoprzecinkowe trafiają też do modułów śledzenia twarzy. Zobacz [Śledzenie twarzy przez OSC](/avatars/osc-face-tracking/). | tak |
| Menu AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` lub `ChangeAnimatorParam(..., MainMenu)`. | tak |
| Profile | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` wywołuje `SetParameter` dla każdej zapisanej wartości. | tak |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Wybór `AvatarAnimator` jako celu powoduje wywołanie `ChangeAnimatorParam` wyłącznie na własnym awatarze lokalnego gracza. Pozostałe cele zapisują dane w komponencie `Animator` Unity lub w `CVRVariableBuffer` albo zmieniają wartość rekwizytu. Zobacz [Strumienie parametrów](/avatars/parameter-streams/). | tylko dla celu `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Na komponencie Animator lokalnego awatara wywołuje `AvatarAnimatorManager.SetParameter`. Na każdym innym wywołuje bezpośrednio `Animator.SetFloat`/`SetInteger`/`SetBool`. | na lokalnym awatarze |
| Kontakty (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Zapisuje wartość kontaktu przez `Animator.SetFloat`, `SetInteger` lub `SetBool`. | nie |
| Czujniki (`Sensor`) | `Koneko.Sensors.Sensor` | Zapisuje `Distance`, `BoxDistance`, składowe odległości ze znakiem i obrotu oraz wartości dla poszczególnych obiektów docelowych przez `Animator.Set*`. | nie |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` wywołuje `ChangeAnimatorParam` na lokalnym awatarze albo `AvatarAnimatorManager.SetParameter` na zdalnych kopiach (zmiana tylko lokalna). Zobacz [AvatarAPI](/lua/api/avatar-api#animator-parameters). | na lokalnym awatarze |
| WASM | przestrzeń nazw `WasmScripting.Bindings.UnityEngine` | Skrypty wywołują metody Unity `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` na komponentach Animator, do których mają dostęp. | nie |

„Nie” oznacza, że zapis omija pakiet danych AAS. W przypadku kontaktów i czujników zwykle to wystarcza, bo na ogół działają na każdym kliencie i każdy oblicza własną wartość.

## Metoda obsługująca zapis i aktualizację menu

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

`ParameterChangeSource` przyjmuje wartość `Default`, `QuickMenu`, `MainMenu` lub `OSC`. Służy tylko do wyboru menu, które mają dostać powiadomienie o zmianie. Menu, w którym dokonano zmiany, nie dostaje własnej aktualizacji z powrotem. Sam zapis zawsze przechodzi przez `AvatarAnimatorManager.SetParameter`.

## Ochrona parametrów tylko do odczytu

W menedżerze komponentu Animator metoda `SetParameter(name, value)` zapisuje wartość tylko wtedy, gdy parametr istnieje, jest poprawny i pozwala na zapis.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Parametr jest tylko do odczytu, gdy steruje nim krzywa animacji albo gdy należy do 25 [parametrów podstawowych](/avatars/animator-parameters/). Należą do nich teraz również `Swimming`, `AFK` i `IsAnimatorEnabled`, które we wcześniejszych kompilacjach gry pozwalały na zapis. Gra zapisuje parametry podstawowe przez właściwości o określonych typach w `AvatarAnimatorManager` (na przykład `MovementX = 1f`). Te właściwości pomijają sprawdzanie dostępu do zapisu.

## Wpływ zapisu na synchronizację

`AvatarAnimatorManager` nadpisuje metody zapisu wartości zmiennoprzecinkowych, całkowitych i logicznych. Po zapisaniu wartości w komponencie Animator wywołuje zdarzenia `OnParameterChangedFloat`/`Int`/`Bool`, z których OSC korzysta przy wysyłaniu wartości. Na kliencie gracza używającego awatara dodatkowo aktualizuje wpis parametru w pakiecie danych AAS i oznacza go jako zmieniony. Etap aktualizacji pakietu pomijają parametry bez slotu synchronizacji, czyli parametry lokalne z prefiksem `#`, wyzwalacze, parametry wykraczające poza budżet oraz wszystkie parametry awatara bez Advanced Avatar Settings. Zapis wyzwalacza nigdy nie zmienia pakietu. Układ danych opisuje strona [Synchronizacja AAS i profile](/avatars/aas-bookkeeping/).

:::note[Coming in public-nightly]
Od kompilacji 27075534 (2026-12-02) gra zapamiętuje ostatnią zapisaną wartość zmiennoprzecinkową, całkowitą lub logiczną każdego parametru. Gdy dostanie tę samą wartość, pomija ponowny zapis bez sprawdzania bieżącej wartości w komponencie Animator. Robi to do chwili, gdy sama zresetuje Animator, na przykład po podmianie klipu. Jeśli w międzyczasie kontakt, czujnik albo metoda zapisu komponentu `Animator` w Lua zmieni wartość, ponowne podanie wcześniejszej wartości przez `SetParameter`, `ChangeAnimatorParam` lub sterownik komponentu Animator nie przyniesie efektu. Wyzwalacze uruchamiają się przy każdym zapisie.
:::

## Obsługa wiadomości OSC

`OSCAvatarModule` rejestruje osobną kolejkę dla każdego typu wartości. Każda kolejka wyszukuje parametr po skrócie nazwy i wywołuje `ChangeAnimatorParam` z wartością `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Wartości logiczne są przesyłane jako `1` lub `0`. Mod, który ma reagować na przychodzące zapisy OSC, może skorzystać ze statycznych funkcji zwrotnych `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` i `OnIncomingAvatarNullOSCParameter`.

