---
title: "Gesty dłoni"
description: "Wartości GestureLeft i GestureRight w ChilloutVR dla poszczególnych kontrolerów VR, trybu desktopowego i gamepada oraz wygląd dłoni modelu Lookalike."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

Gra zapisuje gest każdej dłoni w parametrach `GestureLeft` i `GestureRight` jako wartość zmiennoprzecinkową od `-1` do `6`. Wartość `-1` oznacza otwartą dłoń, `0` pozycję neutralną, zakres od `0` do `1` pięść o zmiennym stopniu zaciśnięcia, a od `2` do `6` kolejno kciuk w górę, pistolet, wskazanie palcem, znak zwycięstwa i rock and roll. Przyciski i stopnie zgięcia palców odpowiadające poszczególnym wartościom zależą od typu kontrolera.

## Wartości gestów [#gesture-values]

Poniższa tabela przedstawia wartości gestów i ich nazwy w CCK:

| Wartość | Gest |
| --- | --- |
| `-1` | Hand open (otwarta dłoń) |
| `0` | Neutral (pozycja neutralna) |
| Od `0` do `1` | Fist, analog (pięść o zmiennym stopniu zaciśnięcia) (`1` oznacza pełne zaciśnięcie) |
| `2` | Thumbs up (kciuk w górę) |
| `3` | Hand gun (pistolet) |
| `4` | Finger point (wskazanie palcem) |
| `5` | Victory (znak zwycięstwa lub pokoju) |
| `6` | Rock and roll |

Parametry `GestureLeftIdx` i `GestureRightIdx` przechowują te same wartości po zaokrągleniu do liczb całkowitych (zob. [Parametry komponentu Animator](/avatars/animator-parameters/)). Skrypty Lua odczytują je przez `Player.Core` (zob. [PlayerAPI](/lua/api/player-api#gesture-values)).

## Rozpoznawanie gestów na poszczególnych urządzeniach [#per-device-behaviour]

W VR gra wybiera jeden z trzech schematów dla każdej dłoni, zależnie od typu kontrolera. Kontrolery Valve Index i śledzenie dłoni XR wykorzystują stopień zgięcia palców, kontrolery Vive i Windows Mixed Reality korzystają z panelu dotykowego, a pozostałe kontrolery (np. typu Touch) działają według schematu domyślnego.

### Schemat domyślny (kontrolery typu Touch) [#default-touch-style-controllers]

Schemat domyślny obowiązuje na kontrolerach innych niż Index, Vive lub Mixed Reality oraz poza trybem śledzenia dłoni. Gra sprawdza, czy kciuk dotyka drążka analogowego lub jednego z dwóch przycisków na wierzchu kontrolera, czy gracz dotyka lub choć częściowo naciska spust oraz czy dotyka lub choć częściowo zaciska chwyt.

| Dotyk kciuka | Spust | Chwyt | Gest |
| --- | --- | --- | --- |
| nie | nie | nie | `-1` otwarta dłoń |
| tak | tak | tak | pięść o stopniu zaciśnięcia zależnym od wartości chwytu |
| nie | tak | `> 0.5` | `2` kciuk w górę |
| nie | nie | `> 0.5` | `3` pistolet |
| tak | nie | `> 0.5` | `4` wskazanie palcem |
| tak | nie | nie | `5` znak zwycięstwa |
| tak | `> 0.5` | nie | `6` rock and roll |

Każda inna kombinacja daje `0`. Gest pięści o zmiennym stopniu zaciśnięcia wymaga aktywności wszystkich trzech sygnałów sterowania, a stopień zaciśnięcia zależy od osi chwytu, a nie od spustu.

### Vive i Windows Mixed Reality [#vive-and-windows-mixed-reality]

Gra przelicza położenie kciuka na panelu dotykowym (`Primary2DAxis`) na kąt i dobiera gest według sektora. W martwej strefie na środku panelu (30% jego promienia) stopień zaciśnięcia pięści zależy od wartości spustu. Zaciśnięcie chwytu powyżej `0.5` bez kliknięcia panelu daje `-1`.

| Sektor panelu dotykowego | Lewa dłoń | Prawa dłoń |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` i `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| w martwej strefie, bez kliknięcia | wartość spustu | wartość spustu |
| chwyt `> 0.5`, bez kliknięcia | `-1` | `-1` |

### Kontrolery Index i śledzenie dłoni XR [#index-and-xr-hand-tracking]

Gra porównuje stopień zgięcia każdego z pięciu palców (od `0` dla wyprostowanego do `1` dla całkowicie zgiętego) z progami `0.5` i `0.75`:

| Stopień zgięcia palców | Gest |
| --- | --- |
| Wszystkie pięć poniżej `0.5` | `-1` otwarta dłoń |
| Kciuk poniżej `0.5`, pozostałe cztery co najmniej `0.75` | `2` kciuk w górę |
| Kciuk i wskazujący poniżej `0.5`, pozostałe trzy co najmniej `0.75` | `3` pistolet |
| Wskazujący poniżej `0.5`, pozostałe cztery co najmniej `0.75` | `4` wskazanie palcem |
| Wskazujący i środkowy poniżej `0.5`, kciuk, serdeczny i mały co najmniej `0.75` | `5` znak zwycięstwa |
| Środkowy poniżej `0.5`, pozostałe cztery co najmniej `0.75` | `6` |
| Wskazujący i mały poniżej `0.75`, środkowy co najmniej `0.5`, kciuk i serdeczny co najmniej `0.75` | `6` rock and roll |
| Każdy inny układ z co najmniej jednym palcem zgiętym do `0.75` lub więcej | wartość spustu (pięść o zmiennym stopniu zaciśnięcia) |
| Pozostałe układy | pozostaje poprzednia wartość |

Na kontrolerach Index powyższe reguły obowiązują, gdy włączone jest rozpoznawanie gestów Finger Gesture Recognition (Settings > Controls > VR Finger Tracking, domyślnie włączone) lub tryb gestów na podstawie śledzenia szkieletu dłoni. Ten drugi tryb jest początkowo wyłączony. Aby go przełączyć, naciśnij główny przycisk lewego kontrolera (przy wyłączonym trybie obsługi jedną ręką) lub użyj przypisania `ControllerToggleGestures` w SteamVR. Włączenie trybu wyłącza również śledzenie poszczególnych palców. HUD pokazuje powiadomienie przy każdym przełączeniu, chyba że w Settings > User Interface > HUD Notifications wyłączono Skeletal Input Change. Gdy oba sposoby rozpoznawania gestów są wyłączone, pozostaje ostatnia wartość gestu.

Przy śledzeniu dłoni XR reguły z tabeli obowiązują, gdy aktywny jest tryb gestów na podstawie śledzenia szkieletu dłoni oraz opcja Enable Hand Gestures (Settings > Experimental > OpenXR Hand Tracking, domyślnie włączona). W tym przypadku tryb gestów jest początkowo włączony, a przełącza go zetknięcie kciuka z małym palcem prawej dłoni zwróconej wnętrzem do gogli. Gest zachowuje ostatnią wartość również wtedy, gdy wnętrze danej dłoni jest zwrócone ku goglom lub gdy gracz nadal trzyma zetknięte palce po rozpoczęciu takiego gestu w tej pozycji, ponieważ gra interpretuje te gesty jako naciśnięcia przycisków.

W SteamVR można też przypisać `ControllerLockGestures`, które blokuje gesty obu dłoni aż do ponownego naciśnięcia.

### Tryb desktopowy i gamepad [#desktop-and-gamepad]

Przy domyślnym przypisaniu klawiszy przytrzymaj Left Shift dla lewej dłoni lub Right Shift dla prawej dłoni i naciśnij klawisz z cyfrą od 1 do 8. Wartość gestu to cyfra pomniejszona o dwa. Klawisz 1 oznacza otwartą dłoń (`-1`), 2 pozycję neutralną (`0`), 3 zaciśniętą pięść (`1`), 4 kciuk w górę, 5 pistolet, 6 wskazanie palcem, 7 znak zwycięstwa, a 8 rock and roll. Gest pozostaje aktywny do wybrania kolejnego, więc Shift i 2 przywracają pozycję neutralną danej dłoni. Na gamepadzie przytrzymaj lewy lub prawy przycisk naramienny i wybierz kierunek na krzyżaku. Osiem kierunków, zgodnie z ruchem wskazówek zegara od góry, odpowiada cyfrom od 1 do 8. To najszybszy sposób testowania animacji gestów bez gogli.

## Gesty dłoni przy ukrytym avatarze [#when-a-viewer-doesnt-see-your-avatar]

Gdy klient innego gracza nie wyświetla avatara (z powodu blokady, filtrowania, trwającego wczytywania lub ukrycia ze względu na odległość), pokazuje w jego miejscu model [Lookalike](/avatars/lookalikes) albo postać zastępczą. Żaden z tych modeli nie odczytuje parametrów `GestureLeft` ani `GestureRight`. Oba przejmują ułożenie palców avatara z sieciowych danych IK, więc odzwierciedlają wpływ animacji gestów i śledzenia palców na palce avatara. Dzieje się tak tylko wtedy, gdy klient oglądającego odbiera dane palców, czyli gdy obserwowany gracz znajduje się dostatecznie blisko i w jego polu widzenia. Jeśli gra ukrywa avatar ze względu na odległość lub limit liczby wyświetlanych avatarów i zastępuje go modelem Lookalike, klient oglądającego żąda wyłącznie danych ciała, więc palce przestają odzwierciedlać ruchy avatara.
