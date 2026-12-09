---
title: "BodyControl"
description: "Zachowanie stanu, które przy wejściu w stan komponentu Animator lub wyjściu z niego włącza albo wyłącza IK głowy, miednicy, ramion, nóg i lokomocji lokalnego gracza."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl pozwala animacji avatara przejąć sterowanie częścią ciała od systemu śledzenia. Przy wejściu w stan lub wyjściu z niego zachowanie ustawia wagę IK danej części ciała lokalnego gracza, dzięki czemu emotka może poruszać ramionami, poza siedząca utrzymywać ułożenie nóg, a animacja tańca wyłączyć proceduralne kroki. Aby przywrócić sterowanie przez śledzenie, przywróć wagę w późniejszym stanie lub w zadaniach wyjścia.

## Pola [#fields]

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | pusta lista | Zadania wykonywane w `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | pusta lista | Zadania wykonywane w `OnStateExit`. |

Każda część ciała może wystąpić najwyżej raz na liście. Edytor oferuje tylko części, których jeszcze na niej nie ma, a `OnValidate` usuwa duplikaty.

## Pola zadania [#task-fields]

Każdy wpis ma typ `ABI.CCK.Components.BodyControlTask`.

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Część ciała lub lokomocja. Dostępne wartości to `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` i `Locomotion`. |
| `targetWeight` | `float` (od 0 do 1) | `1` | Docelowa waga IK. Lista w panelu Inspector pozwala wybrać Enabled, które zapisuje `1`, lub Disabled, które zapisuje `0`. |
| `transitionDuration` | `float` | `0` | Bieżący build gry nie używa tego pola. |
| `isBlend` | `bool` | `false` | Pole zarezerwowane dla trybu mieszania ukrytego w edytorze. W bieżącym buildzie gry zadanie z włączonym `isBlend` nie ma skutku. |

## Wpływ wag na części ciała [#what-each-part-controls]

Gra przechowuje wagi lokalnego gracza, a system IK odczytuje je w każdej klatce. Część ciała podąża za trackerem tylko wtedy, gdy jej śledzenie jest aktywne i ma wagę większą od zera. Przy wartości `0` sterowanie przejmuje animacja.

| Cel | Efekt przy wadze `0` |
| --- | --- |
| `Head` | IK przestaje dopasowywać położenie głowy do gogli. |
| `Pelvis` | Miednica przestaje podążać za trackerem. |
| `LeftArm`, `RightArm` | Ramię przestaje podążać za kontrolerem. |
| `LeftLeg`, `RightLeg` | Noga przestaje podążać za trackerem stopy. |
| `Locomotion` | Gra wyłącza proceduralne kroki, więc stopy pozostają w położeniu określonym przez animację. |

## Wejście w stan i wyjście ze stanu [#enter-and-exit]

Przy wejściu w stan lub wyjściu z niego zadania wykonują się w kolejności z listy i od razu ustawiają wagę. Zakończenie stanu nie przywraca wag, więc wyłączona część ciała pozostaje wyłączona, dopóki inne zadanie lub skrypt jej nie włączy. Gra przywraca wszystkim wagom wartość `1` przy usunięciu bieżącego avatara, na przykład przy zmianie avatara, więc pozostawiona waga nie przechodzi na następny avatar.

Skrypt Lua może ustawić te same wagi metodami `SetBodyControl...Weight` z [Player API](/lua/api/player-api). Obowiązuje ostatnia zapisana wartość.

## Zasady synchronizacji [#sync-rules]

BodyControl działa wyłącznie z komponentem Animator w hierarchii lokalnego gracza, czyli na lokalnej kopii jego avatara. U pozostałych klientów zachowanie sprawdza ten warunek przy pierwszym uruchomieniu i nie podejmuje dalszych działań. Inni gracze widzą jednak efekt, ponieważ otrzymują zmienioną pozę avatara. Zachowanie zawsze działa lokalnie, więc nie ma opcji Local Only.

## Avatary, propy i światy [#avatars-props-and-worlds]

| Zawartość | Dostępność |
| --- | --- |
| Avatary | Działa u gracza korzystającego z avatara, w głównym lub dowolnym innym komponencie Animator tego avatara. |
| Propy | Komponent Animator propa nie należy do hierarchii lokalnego gracza, więc zachowanie nie działa. |
| Światy | Aby zmienić wagi ze świata, użyj [Player API](/lua/api/player-api) w Lua. |
