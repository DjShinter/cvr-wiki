---
title: "Zachowania stanów"
description: "Zachowania stanów komponentu Animator dostępne w CCK, czyli Animator Driver, BodyControl i StateMachineCallbackSender, oraz wspólne zasady ich działania."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

Zachowania stanów to skrypty, które przypisuje się w kontrolerze Animator Controller do stanu lub podrzędnej maszyny stanów zamiast do obiektu GameObject. Skrypty uruchamiają się w chwili wejścia komponentu Animator w dany stan lub wyjścia z niego, więc służą do operacji, które mają się wykonać raz na przejście zamiast w każdej klatce.

Aby dodać zachowanie, otwórz kontroler w oknie Animator w Unity, zaznacz stan i kliknij Add Behaviour w panelu Inspector. Zachowanie dodane do podrzędnej maszyny stanów obowiązuje we wszystkich należących do niej stanach.

## Zachowania dostępne w CCK [#behaviours-in-the-cck]

CCK udostępnia trzy zachowania stanów.

| Zachowanie | Działanie | Avatary | Propy | Światy |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Ustawia, kopiuje, losuje lub oblicza wartości parametrów komponentu Animator przy wejściu w stan i wyjściu z niego. | tak | tak | tak |
| [BodyControl](/cck/state-behaviours/body-control) | Włącza lub wyłącza IK głowy, miednicy, ramion, nóg i lokomocji lokalnego gracza. | tylko u gracza korzystającego z avatara | nie | nie |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Przekazuje zdarzenia wejścia i wyjścia do komponentu CVR Interactable lub skryptu Lua. | odbiorcy Lua | tak | tak |

Zachowanie Animator Driver i komponent [CVR Animator Driver](/cck/components/cvr-animator-driver) to dwie różne funkcje. Komponent przypisuje się do obiektu GameObject. W każdej klatce kopiuje on do innych komponentów Animator wartości 16 animowanych pól zmiennoprzecinkowych. Zachowanie przypisane do stanu wykonuje listę zadań dotyczących parametrów raz przy wejściu w stan i raz przy wyjściu.

## Wejście w stan i wyjście ze stanu [#enter-and-exit]

Unity uruchamia zachowanie przy wejściu w stan i wyjściu z niego. Zadania wejścia wykonują się na początku przejścia do nowego stanu, a zadania wyjścia dopiero po zakończeniu przejścia z poprzedniego stanu. W trakcie przejścia zadania wejścia do nowego stanu są więc już wykonane, a zdarzenie wyjścia z poprzedniego stanu jeszcze nie wystąpiło. Uwzględnij tę kolejność, gdy dwa stany zapisują ten sam parametr.

## Rodzaje komponentów Animator [#which-animator-is-running]

Animator Driver i StateMachineCallbackSender przy pierwszym wywołaniu rozpoznają rodzaj komponentu Animator, do którego są przypisane. Sprawdzają następujące przypadki w podanej kolejności.

| Rodzaj | Komponenty Animator |
| --- | --- |
| Lokalny avatar | Główny komponent Animator avatara lokalnego gracza. |
| Zdalna kopia avatara | Główny komponent Animator avatara innego gracza na lokalnym kliencie. |
| Prop | Dowolny komponent Animator w hierarchii pod `CVRSpawnable`. |
| Inny | Wszystkie pozostałe, w tym komponenty Animator w świecie i podrzędne komponenty Animator avatarów. |

Opcja Local Only ma znaczenie wyłącznie w przypadku zdalnych kopii avatarów i propów. Po jej włączeniu na avatarze zachowanie wykonuje się tylko u gracza korzystającego z avatara, a na propie tylko u gracza, który go przywołał. W przypadku pozostałych komponentów Animator, w tym komponentów świata i podrzędnych komponentów na avatarach, gra ignoruje ustawienie Local Only, a zachowanie wykonuje się u każdego klienta, u którego znajduje się dany komponent Animator.

BodyControl sprawdza tylko, czy powiązany komponent Animator znajduje się w hierarchii lokalnego gracza, i wyłącznie wtedy wykonuje zadania.

## Powiązane strony [#related]

Pozostałe sposoby zapisywania parametrów avatara opisuje strona [Mechanizmy zapisu parametrów](/avatars/parameter-setters). Wykaz parametrów podstawowych, które gra udostępnia tylko do odczytu, znajduje się na stronie [Parametry komponentu Animator](/avatars/animator-parameters).
