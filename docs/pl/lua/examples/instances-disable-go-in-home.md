---
title: "Wyłączanie obiektu GameObject w instancji domowej"
description: "Ukrywanie obiektu GameObject w zawartości, gdy lokalny gracz przebywa w instancji domowej offline, z użyciem InstancesAPI.IsHomeInstance i powiązania Bound Object."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Skrypt ukrywa jeden obiekt GameObject podczas pobytu gracza w instancji domowej offline. Może to być np. tabliczka z napisem „odwiedź mój świat”, która w domu jest zbędna. Przykład pokazuje, jak uzyskać dostęp do innego obiektu przez powiązanie Bound Object, sprawdzić poprawność powiązania i odczytać stan instancji przez `InstancesAPI`.

Skrypt działa w avatarze, propie lub świecie, o ile ukrywany obiekt należy do tej samej zawartości, ponieważ `SetActive` działa tylko na obiektach należących do zawartości skryptu.

## Konfiguracja [#setup]

1. Dodaj komponent `CVR Lua ClientBehaviour` do dowolnego obiektu GameObject w zawartości.
2. Na liście Bound Objects naciśnij Add Bound Object, wpisz nazwę `TargetGameObject` i przeciągnij obiekt przeznaczony do ukrycia do pola wartości.
3. Utwórz CVR Lua Script z poniższym kodem i przeciągnij go do pola Script Asset.

## Kod [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## Działanie skryptu [#how-it-works]

`BoundObjects.TargetGameObject` ma wartość `nil`, gdy wpis jest pusty lub wskazuje obiekt spoza zawartości, do której należy skrypt. Skrypt najpierw sprawdza więc powiązanie i w razie problemu wypisuje komunikat. Bez tego sprawdzenia wywołanie `SetActive` na `nil` spowodowałoby błąd i zatrzymało skrypt.

`InstancesAPI.IsHomeInstance` ma wartość `true` tylko w instancji domowej offline, czyli kopii świata startowego gracza, którą gra wczytuje bez nawiązywania połączenia z serwerem, np. gdy ustawienie Home Instance Privacy (Settings, General) ma wartość Offline lub gra nie może utworzyć instancji online dla gracza. Przy każdym innym ustawieniu prywatności uruchomienie gry lub powrót do domu powoduje utworzenie instancji online świata startowego. W takiej instancji wartość wynosi `false`, tak samo jak w każdej innej instancji. Skrypt odczytuje ją raz, w `Start`, więc wynik odpowiada miejscu wczytania zawartości.

Zmiana zachodzi wyłącznie na klientach wykonujących skrypt. W świecie każdy gracz uruchamia go i sprawdza własny stan instancji domowej. W avatarze lub propie z włączonym przełącznikiem ograniczającym uruchamianie skryptu do właściciela skrypt wykonuje tylko właściciel, więc obiekt znika jedynie na jego ekranie.

## Testowanie [#test-it]

Ustaw świat zawierający obiekt jako świat startowy lub przenieś tam avatar albo prop. Ustaw Home Instance Privacy na Offline i wróć do domu. Obiekt jest ukryty, a konsola Lua wyświetla komunikat zawierający „Disabling”. W każdej instancji online, także utworzonej podczas powrotu do domu przy innym ustawieniu prywatności, obiekt pozostaje widoczny, a konsola wyświetla drugi komunikat. Jeśli pojawi się „Target GameObject not bound”, sprawdź wpis na liście Bound Objects i log skryptu, aby ustalić przyczynę.
