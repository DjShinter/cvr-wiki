---
title: "StateMachineCallbackSender"
description: "Zachowanie stanu przekazujące zdarzenia wejścia w stan komponentu Animator i wyjścia z niego do CVR Interactable lub skryptu Lua wskazanego ścieżką względną."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

StateMachineCallbackSender pozwala uruchamiać logikę spoza komponentu Animator w reakcji na zmianę jego stanu. Przy wejściu w stan i wyjściu z niego powiadamia odbiorcę w hierarchii komponentu Animator. Może nim być [CVR Interactable](/cck/components/cvr-interactable) lub skrypt Lua. Użyj tego zachowania do wykonania akcji komponentu CVR Interactable lub kodu Lua w określonym momencie animacji, na przykład gdy drzwi się całkowicie otworzą lub zakończy się stan odmierzania czasu.

## Pola [#fields]

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | Pomija wywołanie w zdalnych kopiach avatarów oraz propach przywołanych przez innych graczy. Szczegóły opisuje sekcja [Zasady synchronizacji](#sync-rules). |
| `receiverPath` | `string` | puste | Ścieżka od obiektu GameObject komponentu Animator do odbiorcy, którego gra wyszukuje za pomocą `Transform.Find`. |

W panelu Inspector obok ścieżki znajduje się pole odwołania do obiektu. Przeciągnij do niego obiekt odbiorcy, a CCK automatycznie uzupełni ścieżkę względną. Dzięki temu ścieżka działa również wtedy, gdy z tego samego kontrolera korzystają różne obiekty.

## Odbiorcy [#receivers]

Odbiorcą musi być jeden z dwóch poniższych komponentów CCK. Gra usuwa własne komponenty typu `MonoBehaviour` podczas wczytywania zawartości, a skrypty WASM w buildzie skryptowym nie otrzymują zdarzeń maszyny stanów. Aby zareagować na stan ze skryptu świata lub propa, sprawdzaj go w `Update` za pomocą `Animator.GetCurrentAnimatorStateInfo` lub użyj zachowania [Animator Driver](/cck/state-behaviours/animator-driver) do ustawienia parametru, który skrypt odczyta za pomocą `GetBool` lub `GetFloat`.

| Odbiorca | Działanie |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | Wykonują się akcje z wyzwalaczem On State Machine Enter lub On State Machine Exit. Pole State Tag danej akcji pozwala filtrować stany według ich tagów. Pozostaw je puste, aby akcja reagowała na dowolny stan. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | Wywoływana jest funkcja obsługi zdarzenia `OnStateMachineEnter(animator, stateInfo, layerIndex)` lub `OnStateMachineExit(...)` w skrypcie. Więcej informacji zawiera strona [Zdarzenia Lua](/lua/api/events). |

Nadawca korzysta z pierwszego znalezionego na obiekcie docelowym komponentu odbiorcy.

## Wejście w stan i wyjście ze stanu [#enter-and-exit]

Nadawca wyszukuje odbiorcę tylko raz, przy pierwszym wejściu w stan lub wyjściu z niego. Jeśli pod ścieżką `receiverPath` nie ma wówczas komponentu CVR Interactable ani CVR Lua Client Behaviour, nadawca nie przekazuje późniejszych zdarzeń z tego komponentu Animator i nie ponawia wyszukiwania. Umieść więc odbiorcę pod wskazaną ścieżką przed pierwszym uruchomieniem stanu. Odbiorca może być nieaktywny. Po znalezieniu odbiorcy wszystkie zdarzenia wejścia i wyjścia trafiają do tego samego komponentu.

## Zasady synchronizacji [#sync-rules]

Nadawca przekazuje wywołania niezależnie u każdego klienta i sam nigdy niczego nie wysyła przez sieć. O tym, czy klient przekaże wywołanie, decyduje rodzaj komponentu Animator (patrz [Zachowania stanów](/cck/state-behaviours/)) oraz ustawienie Local Only.

| Komponent Animator | Local Only włączone (domyślnie) | Local Only wyłączone |
| --- | --- | --- |
| Główny komponent Animator lokalnego avatara | przekazuje | przekazuje |
| Główny komponent Animator avatara innego gracza | pomija | przekazuje |
| Komponent Animator propa u gracza, który go przywołał | przekazuje | przekazuje |
| Komponent Animator propa u pozostałych graczy | pomija | przekazuje |
| Komponenty Animator świata i podrzędne komponenty Animator avatarów | przekazuje | przekazuje |

Za przekazanie efektów innym graczom przez sieć musi odpowiadać odbiorca. Akcje komponentu CVR Interactable na propach zawsze wykonują się lokalnie, więc jeśli efekt ma dotrzeć do wszystkich graczy, prop powinien zmieniać synchronizowaną wartość. Komponenty CVR Interactable w światach mogą korzystać z sieciowych trybów wykonania wymienionych na stronie CVR Interactable.

## Avatary, propy i światy [#avatars-props-and-worlds]

| Zawartość | Dostępność |
| --- | --- |
| Avatary | Ze skryptem Lua jako odbiorcą. Komponent CVR Interactable jest niedozwolony na avatarach i gra go usuwa. |
| Propy | Tak, z dowolnym z obu odbiorców. Akcje komponentu CVR Interactable wykonują się lokalnie. |
| Światy | Tak, z dowolnym z obu odbiorców. Local Only nie wpływa na komponenty Animator w świecie. |
