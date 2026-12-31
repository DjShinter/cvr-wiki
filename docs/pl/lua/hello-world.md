---
title: "Pierwszy skrypt Lua"
description: "Pierwszy skrypt Lua dla ChilloutVR: prop wypisujący komunikat \"Hello, world!\", przesyłanie go do gry, odczyt komunikatu i podstawowe pojęcia języka."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

Pierwszy skrypt powstanie na propie w kształcie sześcianu, który po przywołaniu wypisze komunikat „Hello, world!”. W tym celu wystarczy dodać do sześcianu komponent `CVR Lua ClientBehaviour`, przypisać mu nowy zasób CVR Lua Script z wywołaniem `print("Hello, world!")` w `Start()`, przesłać sześcian jako prop i odczytać komunikat w grze. Przykład objaśnia też podstawowe pojęcia Lua.

## Przygotowanie sześcianu [#set-up-the-cube]

1. W edytorze Unity utwórz sześcian, wybierając *GameObject* > *3D Object* > *Cube*.
2. Zaznacz sześcian, kliknij *Add Component* i dodaj *CVR Spawnable*. Dzięki temu sześcian stanie się propem.
3. Ponownie kliknij *Add Component*, wyszukaj `Lua` i wybierz *CVR Lua ClientBehaviour* (w kategorii *ChilloutVR*). Ten komponent zawiera i uruchamia skrypt.

Komponent ma dwie sekcje. Lua Script zawiera domyślnie włączony przełącznik „Run only for Prop's Spawner”, dzięki któremu skrypt działa wyłącznie u gracza, który przywołał prop. W tej sekcji znajduje się również pole Script Asset i podgląd treści skryptu. W sekcji Bound Objects wskazuje się pozostałe obiekty potrzebne skryptowi. Ten skrypt ich nie potrzebuje.

## Tworzenie skryptu [#create-the-script]

1. Utwórz folder na skrypty, na przykład `Lua/Hello World`. Folder jest opcjonalny, ale pomaga zachować porządek w projekcie.
2. Kliknij folder prawym przyciskiem myszy i wybierz *Create* > *CVR Lua Script*.
3. Nadaj plikowi nazwę `helloworld.lua` i przeciągnij go do pola Script Asset komponentu.
4. Otwórz w VSCode folder projektu (folder nadrzędny wobec `Assets`), a następnie plik `helloworld.lua`. Jeśli VSCode wymaga jeszcze konfiguracji, przejdź do poradnika [Pierwsze kroki z Lua](/lua/getting-started/).

## Zawartość szablonu [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Szablon zawiera już dwa elementy języka Lua: funkcje i komentarze.

Definicja *funkcji* zaczyna się od słowa kluczowego `function` i nazwy (bez spacji i bez cyfry na początku). Po nazwie następują w nawiasach opcjonalne *argumenty*, dalej *instrukcje* do wykonania, a na końcu `end`. Funkcje mogą przyjmować argumenty różnych typów, na przykład *liczby*, *ciągi znaków* (tekst) i *tablice* (listy lub struktury zawierające pary klucz i wartość), a także *zwracać* wartość.

Dwa łączniki (`--`) rozpoczynają *komentarz*. Interpreter go pomija, więc komentarze służą wyłącznie osobom czytającym kod.

`Start` i `Update` to *zdarzenia*, czyli funkcje o specjalnych nazwach, które gra wywołuje automatycznie. Podobnie jak `MonoBehaviour` w Unity, skrypt zaczyna działać po wczytaniu avatara, propa lub obiektu świata i istnieje aż do zniszczenia tego obiektu. Gra wywołuje `Start()` raz, przy uruchomieniu skryptu, a następnie `Update()` w każdej klatce, gdy komponent jest włączony. Pełny wykaz funkcji wywoływanych przez grę zawiera strona [Zdarzenia](/lua/api/events/).

## Wypisywanie komunikatu [#print-the-message]

Dodaj wywołanie `print` wewnątrz `Start()` i usuń pustą funkcję `Update()`, ponieważ ten skrypt jej nie potrzebuje.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` to funkcja wbudowana. W ChilloutVR zapisuje komunikat w logu skryptu, który można odczytać w grze.

Jeśli jedynym argumentem jest literał tekstowy, Lua pozwala pominąć nawiasy. Wyrażenie `print "Hello, world!"` oznacza więc to samo wywołanie. Takie uproszczenia zapisu określa się jako *cukier składniowy*.

Argumenty są *pozycyjne*. Pierwsza przekazana wartość trafia do pierwszego parametru funkcji, druga do drugiego i tak dalej.

Zapisz plik i wróć do Unity. Nowy wiersz w podglądzie skryptu w komponencie potwierdza, że Unity wczytało zmianę.

## Przesyłanie i testowanie propa [#upload-and-test]

1. Upewnij się, że w Steam wybrana jest gałąź public-scripting lub public-nightly. Domyślna gałąź nie uruchamia skryptów.
2. Prześlij sześcian jako prop za pomocą CCK.
3. Przywołaj prop w grze.
4. Otwórz menu główne i sprawdź konsolę Lua. Konsola wyświetla działające skrypty według nazw ich zasobów, więc wybierz `helloworld`. W jego logu pojawi się `print: Hello, world!`.

Ten sam wpis pojawia się w pliku `Player.log` gry po prefiksie `[Lua]` wraz ze ścieżką i nazwą sześcianu.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

Lokalizację pliku `Player.log` podaje strona [Logi gry](/logs/).

Gdy przełącznik „Run only for Prop's Spawner” jest włączony, skrypt działa wyłącznie na kliencie gracza, który przywołał prop. Znajomy widzący sześcian nie uruchamia skryptu, więc w jego logu nic się nie pojawia. Po wyłączeniu przełącznika każdy gracz, którego filtr zawartości zezwala na skrypty na propach przywołanych przez właściciela tego propa, uruchamia własną kopię skryptu i otrzymuje komunikat. Domyślnie dotyczy to tylko znajomych gracza przywołującego prop, ponieważ filtr Scripts dla propów blokuje skrypty na propach osób spoza listy znajomych.

## Dlaczego komunikat się nie pojawia? [#if-nothing-shows-up]

Sprawdź, czy pole Script Asset komponentu jest uzupełnione, czy podgląd zawiera właściwy kod i czy gra działa na gałęzi obsługującej skrypty. Następnie poszukaj w konsoli Lua wpisu zaczynającego się od `Syntax Error:` (w `Player.log` ten sam tekst znajduje się po prefiksie `[Lua] ...:`). Oznacza on, że analiza składni skryptu zakończyła się błędem i żaden jego fragment się nie wykonał. Wpis zaczynający się od `Script Runtime Exception (Deferred):` oznacza, że składnia była poprawna, ale podczas obsługi zdarzenia, na przykład `Start`, wystąpił błąd, choćby wskutek literówki w nazwie wywoływanej funkcji, takiej jak `prnt`. Komunikat podaje ścieżkę skryptu i numer wiersza. Skrypt pozostaje zatrzymany do ponownego przywołania propa. Skrypty na własnych propach przechodzą przez filtr zawartości, chyba że filtr Scripts dla propów blokuje je u wszystkich graczy.
