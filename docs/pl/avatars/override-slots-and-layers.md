---
title: "Sloty podmiany klipów i warstwy"
description: "Nazwy klipów podmienianych przez grę na potrzeby emotek, przełączników, animacji siedzenia i animacji śmierci w walce (od Emote1 do Emote8, od ToggleDefault do ToggleState7, LocSitting), ich nazwy w Quick Menu oraz cztery warstwy komponentu Animator używane przez grę."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "b9ef3ab8401c"
---

Emotki, osiem stanów przełącznika, animacje siedzenia i animacja śmierci w walce działają przez podmianę klipów w kontrolerze przypisanym do pola Animation Overrides komponentu [CVR Avatar](/cck/components/cvr-avatar). Gra rozpoznaje każdy slot po nazwie klipu w kontrolerze bazowym, dlatego slot działa tylko wtedy, gdy kontroler bazowy zawiera klip o dokładnie takiej nazwie. Domyślny kontroler `AvatarAnimator` z CCK zawiera je wszystkie.

## Konfiguracja kontrolera przez grę [#how-the-game-sets-up-your-controller]

Podczas wczytywania avatara gra przypisuje kontroler z pola Animation Overrides komponentu CVR Avatar do komponentu `Animator` na obiekcie głównym avatara. Puste sloty uzupełnia własnymi klipami o tych samych nazwach, jeśli takie klipy ma. Jeśli avatar nie ma kontrolera z podmianami, a do komponentu `Animator` przypisano zwykły Animator Controller, gra zastępuje go domyślnym kontrolerem avatara, przez co własne warstwy znikają.

Gra ustawia też kilka opcji komponentu `Animator` na obiekcie głównym, niezależnie od zapisanych wartości.

| Opcja | Wartość |
|--------|-------|
| Apply Root Motion | Wyłączona, więc ruch obiektu głównego zapisany w klipach nigdy nie porusza graczem |
| Update Mode | Normal (CCK nie pozwala zbudować avatara z innym trybem) |
| Keep Animator State On Disable | Włączona, więc stany i parametry są zachowywane po ukryciu avatara |
| Culling Mode | Always Animate, zarówno w lokalnym avatarze, jak i w jego kopiach u innych graczy |

Animacje nie mogą przesuwać ani obracać samego obiektu głównego (GameObject z CVR Avatar i komponentem `Animator`). Na lokalnym kliencie gra zapamiętuje lokalną pozycję i obrót obiektu głównego przed wykonaniem animacji przez `Animator`, po czym od razu je przywraca. Robi to również podczas wymuszonych przez grę aktualizacji komponentu `Animator`. U innych graczy pozycja i obrót obiektu głównego avatara są w każdej klatce przywracane do pozycji i obrotu gracza. Klip animujący pozycję lub obrót obiektu głównego nie daje więc widocznego efektu. Animuj w zamian obiekt podrzędny, na przykład szkielet. Skala obiektu głównego nie jest przywracana, więc animacje skalowania starszego typu nadal są wykrywane (zobacz [Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling#legacy-scaling-animations)). Przed wersją 2026.6.0 gra nie przywracała położenia obiektu głównego.

## Sloty emotek [#emote-slots]

| Slot | Domyślny klip |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, slot używany również do animacji śmierci w walce (patrz niżej) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

Na stronie akcji avatara w Quick Menu znajduje się kategoria Emotes z ośmioma przyciskami. Każdy przycisk wyświetla nazwę klipu przypisanego do danego slotu, a przy pustym slocie domyślną nazwę podaną w tabeli. Gracze widzą więc nazwę nadaną klipowi przez twórcę. Przycisk o jednej z domyślnych nazw zachowuje ikonę danej emotki, a każda inna nazwa otrzymuje ikonę własnej emotki. Naciśnięcie przycisku ustawia parametr podstawowy `Emote` na numer slotu na 0,1 s. Kontroler animacji musi mieć przejście reagujące na tę wartość (zobacz [Parametry komponentu Animator](/avatars/animator-parameters/)). Ruch gracza podczas odtwarzania emotki ustawia parametr `CancelEmote`, na który domyślny kontroler reaguje wyjściem ze stanu emotki. W trybie desktopowym klawisze cyfr od 1 do 8 odtwarzają te same osiem emotek.

## Sloty przełączników [#toggle-slots]

| Slot | Domyślna nazwa przycisku | Wartość `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

Na tej samej stronie Quick Menu znajduje się kategoria Toggles z ośmioma przyciskami. Wyświetlają one nazwy klipów zastępczych w slotach przełączników, a w pozostałych przypadkach nazwy domyślne. Przycisk ustawia parametr podstawowy `Toggle` na odpowiadającą mu wartość, która dociera do innych graczy w danych ruchu. Stany przełącznika działają niezależnie od Advanced Avatar Settings (AAS) i nie zajmują miejsca w budżecie synchronizacji AAS. W trybie desktopowym kombinacje Ctrl i klawiszy cyfr od 1 do 8 wybierają stany przełącznika od `0` do `7`.

## Animacje siedzenia: `LocSitting` [#seat-animations-locsitting]

Gdy w akcji Sit At Position komponentu [CVR Interactable](/cck/components/cvr-interactable) w świecie lub propie ustawiono Overwrite Sit Animation, gra na czas siedzenia podstawia ten klip do slotu `LocSitting` avatara. Po wstaniu przywraca jego własny klip `LocSitting`. Dzieje się tak we wszystkich kopiach avatara, ponieważ klienci innych graczy rozpoznają siedzenie na podstawie stanu siedzącego gracza i siedzenia, do którego jest przymocowany. Gra ponownie podstawia też klip, gdy avatar wczytuje się lub zmienia podczas siedzenia. Przed wersją 2026.4.0 animację siedzenia otrzymywała tylko lokalna kopia avatara.

## Animacja śmierci w walce: `Emote3` [#combat-death-animation-emote3]

W świecie z [Combat System](/cck/components/combat-system) inni gracze widzą animację śmierci na avatarze powalonego gracza. Ich klient podstawia własny klip śmierci gry do slotu `Emote3` tego avatara, odtwarza slot 3, a po upływie czasu z pola Respawn Time systemu Combat System przywraca własny klip `Emote3` avatara. Ani świat, ani avatar nie decydują o wyborze tego klipu, a lokalna kopia avatara go nie odtwarza. Podczas tej animacji kopie u innych graczy ignorują wartości `Grounded` i `Emote` w danych ruchu powalonego gracza.

## Warstwy używane przez grę [#layers-the-game-uses]

| Nazwa warstwy | Sposób użycia przez grę |
|------------|----------------------------|
| `Locomotion/Emotes` | Gra odczytuje odtwarzany na niej klip, aby ustalić, czy trwa odtwarzanie emotki |
| `LeftHand` | Ustawia wagę na `0` podczas odtwarzania emotki i na `1` po jej zakończeniu |
| `RightHand` | Tak samo jak `LeftHand` |
| `Toggles` | Gra jej nie używa. Nazwa jest jedynie częścią domyślnego kontrolera |

Klip na warstwie `Locomotion/Emotes` jest uznawany za emotkę, gdy jego nazwa zawiera `Emote` lub odpowiada jednej z ośmiu nazw emotek. Są to nazwy klipów zastępczych oraz domyślne nazwy (`Wave`, `Bow` itd.) pustych slotów. Każdy taki klip, także własny, wyłącza obie warstwy dłoni na czas odtwarzania, aby gesty dłoni nie zakłócały emotki. Po pierwszej emotce gra pozostawia obie warstwy dłoni z wagą `1`, nawet jeśli kontroler początkowo miał inne wagi.

Kopie avatara u innych graczy nie sprawdzają klipu. Klient gracza korzystającego z avatara przekazuje im w danych ruchu informację o odtwarzaniu emotki. Ich kopie avatara przełączają wtedy warstwy dłoni w ten sam sposób, przestają odtwarzać pozycję ciała ze śledzenia i odtwarzają emotkę za pomocą własnego komponentu `Animator` aż do jej zakończenia.

Aby umieścić klip na warstwie `Locomotion/Emotes` bez wyłączania warstw dłoni, nadaj mu nazwę, która nie zawiera `Emote` i nie odpowiada nazwie żadnej emotki. Zmiana nazwy klipu może łatwo zaburzyć to działanie, dlatego bezpieczniejszym wyborem jest umieszczenie go na osobnej warstwie.
