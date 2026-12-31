---
title: "BodyControl"
description: "Zachowanie stanu włączające lub wyłączające IK głowy, miednicy, ramion, nóg i lokomocji lokalnego gracza przy wejściu w stan komponentu Animator lub wyjściu z niego."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

BodyControl pozwala animacji avatara przejąć kontrolę nad częścią ciała, którą normalnie steruje system śledzenia. Przy wejściu w stan lub wyjściu z niego ustawia wagę IK danej części ciała lokalnego gracza. Dzięki temu emotka może poruszać ramionami, animacja pozycji siedzącej utrzymywać nogi w miejscu, a taniec blokować proceduralne kroki. Przywróć wagę w jednym z kolejnych stanów lub w zadaniach wyjścia, aby system śledzenia znów sterował daną częścią ciała.

## Pola [#fields]

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | pusta lista | Zadania wykonywane przy wejściu w stan. |
| `ExitTasks` | `List<BodyControlTask>` | pusta lista | Zadania wykonywane przy wyjściu ze stanu. |

Każdą część ciała można dodać do danej listy tylko raz. Edytor udostępnia do wyboru wyłącznie części, których jeszcze nie ma na liście, i usuwa duplikaty.

## Pola zadania [#task-fields]

Każdy wpis na obu listach ma następujące pola.

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Część ciała: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` lub `Locomotion`. |
| `targetWeight` | `float` (od 0 do 1) | `1` | Ustawiana waga IK. W panelu Inspector dostępna jest lista rozwijana. Opcja Enabled zapisuje `1`, a Disabled zapisuje `0`. |
| `transitionDuration` | `float` | `0` | Pole nieużywane w bieżącym buildzie gry. |
| `isBlend` | `bool` | `false` | Pole zarezerwowane dla trybu mieszania, który edytor ukrywa. W bieżącym buildzie gry zadanie z włączonym `isBlend` nie ma żadnego efektu. |

## Wpływ wag na części ciała [#what-each-part-controls]

Gra przechowuje wagi lokalnego gracza, a system IK odczytuje je w każdej klatce. Dana część ciała podąża za trackerem tylko przy aktywnym śledzeniu tej części i wadze większej od zera. Wartość `0` oddaje kontrolę nad nią animacji.

| Cel | Efekt przy wadze `0` |
| --- | --- |
| `Head` | System IK przestaje dopasowywać głowę do ruchu gogli. |
| `Pelvis` | Miednica przestaje podążać za trackerem. |
| `LeftArm`, `RightArm` | Ramię przestaje sięgać w kierunku kontrolera. |
| `LeftLeg`, `RightLeg` | Noga przestaje podążać za trackerem stopy. |
| `Locomotion` | Gra wyłącza proceduralne kroki, więc stopy pozostają tam, gdzie umieszcza je animacja. |

## Wejście w stan i wyjście ze stanu [#enter-and-exit]

Przy wejściu w stan oraz przy wyjściu z niego zadania wykonują się w kolejności z listy i natychmiast ustawiają wagę. Wagi nie wracają automatycznie do poprzednich wartości po zakończeniu stanu. Śledzenie danej części ciała pozostaje więc wyłączone, dopóki inne zadanie lub skrypt nie włączy go ponownie. Gra resetuje wszystkie wagi do `1` przy usunięciu bieżącego avatara, na przykład przy zmianie avatara, dzięki czemu pozostawione ustawienia wag nigdy nie przechodzą na kolejny avatar.

Skrypty Lua również mogą zapisywać te wagi za pomocą metod `SetBodyControl...Weight` z [Player API](/lua/api/player-api). Decyduje ostatni zapis.

## Zasady synchronizacji [#sync-rules]

BodyControl działa tylko wtedy, gdy powiązany komponent Animator znajduje się w hierarchii lokalnego gracza, czyli na jego avatarze u lokalnego klienta. U pozostałych klientów zachowanie sprawdza ten warunek przy pierwszym wywołaniu i nie wykonuje żadnej operacji. Inni gracze mimo to widzą efekt, ponieważ zachowanie zmienia pozę avatara u lokalnego klienta i właśnie tę pozę otrzymują pozostali gracze. Opcja Local Only nie występuje, ponieważ zachowanie zawsze działa lokalnie.

## Avatary, propy i światy [#avatars-props-and-worlds]

| Zawartość | Dostępność |
| --- | --- |
| Avatary | Tak, u gracza korzystającego z avatara, w głównym lub dowolnym innym komponencie Animator avatara. |
| Propy | Nie. Komponent Animator propa nie znajduje się w hierarchii lokalnego gracza. |
| Światy | Nie. Do zmiany tych wag ze świata użyj [Player API](/lua/api/player-api) w Lua. |
