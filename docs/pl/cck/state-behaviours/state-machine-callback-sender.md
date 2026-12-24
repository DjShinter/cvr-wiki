---
title: "StateMachineCallbackSender"
description: "Zachowanie stanu, które przekazuje wejście i wyjście komponentu Animator do CVR Interactable lub skryptu Lua wskazanego ścieżką względną."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender umożliwia stanowi komponentu Animator uruchomienie logiki poza nim. Przy wejściu w stan lub wyjściu z niego wywołuje `OnStateMachineEnter` lub `OnStateMachineExit` na obiekcie odbiorcy w hierarchii komponentu Animator. Użyj go do wykonania akcji interakcji lub kodu Lua w określonym momencie animacji, na przykład po otwarciu drzwi lub zakończeniu stanu odliczania.

## Pola [#fields]

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Pomija wywołanie w zdalnych kopiach avatara i w propach przywołanych przez innych graczy. Zobacz [Zasady synchronizacji](#sync-rules). |
| `receiverPath` | `string` | puste | Ścieżka od obiektu GameObject komponentu Animator do odbiorcy, wyszukiwana za pomocą `Transform.Find`. |

Obok ścieżki w panelu Inspector znajduje się pole obiektu. Przeciągnij do niego obiekt odbiorcy, aby CCK uzupełnił ścieżkę względną. Taka ścieżka działa również wtedy, gdy ten sam kontroler jest współdzielony przez różne obiekty.

## Odbiorcy [#receivers]

Odbiorcą jest dowolny komponent implementujący interfejs `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

Interfejs implementują dwa komponenty.

| Odbiorca | Działanie |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Wykonuje akcje z wyzwalaczem On State Machine Enter lub On State Machine Exit. Pole State Tag filtruje akcje według tagu stanu. Pozostaw je puste, aby akcja reagowała na dowolny stan. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Wywołuje funkcję zdarzenia `OnStateMachineEnter(animator, stateInfo, layerIndex)` lub `OnStateMachineExit(...)` w skrypcie. Szczegóły opisuje strona [Zdarzenia Lua](/lua/api/events). |

Nadawca używa pierwszego komponentu odbiorcy znalezionego na obiekcie docelowym.

## Wejście w stan i wyjście ze stanu [#enter-and-exit]

Nadawca szuka odbiorcy tylko raz, przy pierwszym wejściu w stan lub wyjściu z niego. Jeśli wtedy pod ścieżką `receiverPath` nie ma komponentu implementującego interfejs, nadawca przestaje działać dla tego komponentu Animator i nie ponawia wyszukiwania. Umieść odbiorcę pod wskazaną ścieżką przed pierwszym uruchomieniem stanu. Odbiorca może być nieaktywny. Po udanym wyszukaniu każde wejście wywołuje `OnStateMachineEnter`, a każde wyjście `OnStateMachineExit` na tym samym odbiorcy.

## Zasady synchronizacji [#sync-rules]

Nadawca przekazuje wywołania osobno u każdego klienta i sam nie przesyła ich przez sieć. O przekazaniu decydują rodzaj komponentu Animator (zobacz [Zachowania stanów](/cck/state-behaviours/)) i ustawienie Local Only.

| Komponent Animator | Local Only włączone (domyślnie) | Local Only wyłączone |
| --- | --- | --- |
| Główny komponent lokalnego avatara | przekazuje | przekazuje |
| Główny komponent avatara innego gracza | pomija | przekazuje |
| Komponent propa u gracza, który go przywołał | przekazuje | przekazuje |
| Komponent propa u pozostałych graczy | pomija | przekazuje |
| Komponenty świata i podrzędne komponenty avatarów | przekazuje | przekazuje |

Jeżeli wynik ma dotrzeć do innych graczy, odbiorca musi go zsynchronizować. Akcje CVR Interactable na propach zawsze działają lokalnie. Aby wynik był widoczny dla wszystkich, ustaw synchronizowaną wartość propa. Komponenty CVR Interactable w światach mogą korzystać z sieciowych trybów wykonania opisanych na stronie CVR Interactable.

## Avatary, propy i światy [#avatars-props-and-worlds]

| Zawartość | Dostępność |
| --- | --- |
| Avatary | Odbiorcą może być skrypt Lua. Gra usuwa z avatarów niedozwolony komponent CVR Interactable. |
| Propy | Działają oba typy odbiorców. Akcje CVR Interactable wykonują się lokalnie. |
| Światy | Działają oba typy odbiorców. Local Only nie wpływa na komponenty Animator świata. |
