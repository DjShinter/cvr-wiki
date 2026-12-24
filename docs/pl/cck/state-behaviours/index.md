---
title: "Zachowania stanów"
description: "Zachowania stanów komponentu Animator dostępne w CCK: Animator Driver, BodyControl i StateMachineCallbackSender oraz wspólne zasady ich działania."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

Zachowania stanów to skrypty przypisywane do stanu lub podrzędnej maszyny stanów w Animator Controller zamiast do obiektu GameObject. Uruchamiają się przy wejściu w stan i przy wyjściu z niego, dzięki czemu nadają się do operacji wykonywanych raz na przejście.

Aby dodać zachowanie, otwórz kontroler w oknie Animator w Unity, wybierz stan i kliknij Add Behaviour w panelu Inspector. Zachowanie przypisane do podrzędnej maszyny stanów obejmuje wszystkie jej stany.

## Zachowania dostępne w CCK [#behaviours-in-the-cck]

CCK zawiera trzy zachowania stanów. Wszystkie należą do przestrzeni nazw `ABI.CCK.Components` i kompilują się do biblioteki `Assembly-CSharp.dll`.

| Zachowanie | Działanie | Avatary | Propy | Światy |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | Ustawia, kopiuje, losuje lub oblicza parametry komponentu Animator przy wejściu i wyjściu. | tak | tak | tak |
| [BodyControl](/cck/state-behaviours/body-control) | Włącza lub wyłącza IK głowy, miednicy, ramion, nóg i lokomocji lokalnego gracza. | tylko dla gracza korzystającego z avatara | nie | nie |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | Przekazuje zdarzenia wejścia i wyjścia do CVR Interactable lub skryptu Lua. | odbiorniki Lua | tak | tak |

Komponent [CVR Animator Driver](/cck/components/cvr-animator-driver) znajduje się na obiekcie GameObject i w każdej klatce kopiuje 16 animowanych wartości zmiennoprzecinkowych do innych komponentów Animator. Zachowanie Animator Driver jest przypisane do stanu i wykonuje listę zadań raz przy wejściu i raz przy wyjściu.

## Wejście w stan i wyjście ze stanu [#enter-and-exit]

Gra korzysta ze standardowych wywołań Unity `OnStateEnter` i `OnStateExit`. Unity wywołuje pierwsze z nich na początku przejścia do stanu, a drugie po zakończeniu przejścia z niego. W trakcie przejścia nowe zachowanie wykonało już zadania wejścia, a poprzednie jeszcze nie wykonało zadań wyjścia. Uwzględnij tę kolejność, jeśli dwa stany zapisują ten sam parametr.

## Rozpoznawanie rodzaju komponentu Animator [#which-animator-is-running]

Przy pierwszym uruchomieniu Animator Driver i StateMachineCallbackSender ustalają, z jakim komponentem Animator są powiązane. Oba sprawdzają warunki w tej samej kolejności.

| Rodzaj | Kryterium gry |
| --- | --- |
| Lokalny avatar | Główny komponent Animator avatara lokalnego gracza. |
| Zdalna kopia avatara | Główny komponent Animator avatara innego gracza u lokalnego klienta. |
| Prop | Komponent Animator w hierarchii pod `CVRSpawnable`. |
| Inny | Komponenty Animator świata i podrzędne komponenty Animator dowolnego avatara. |

Opcja Local Only ma znaczenie tylko w przypadku zdalnych kopii avatarów i propów. Na avatarze zachowanie działa wtedy wyłącznie u gracza korzystającego z avatara, a na propie wyłącznie u gracza, który go przywołał. W pozostałych przypadkach, między innymi w światach i na podrzędnych komponentach Animator avatarów, gra pomija Local Only, a zachowanie działa u każdego klienta, który ma dany komponent Animator.

BodyControl działa wyłącznie wtedy, gdy jego komponent Animator należy do hierarchii lokalnego gracza.

## Powiązane strony [#related]

Strona [Mechanizmy zapisu parametrów](/avatars/parameter-setters) opisuje pozostałe sposoby zapisu parametrów avatara, a strona [Parametry komponentu Animator](/avatars/animator-parameters) wymienia parametry podstawowe, które gra udostępnia tylko do odczytu.
