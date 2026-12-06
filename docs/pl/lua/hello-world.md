---
title: "Pierwszy skrypt Lua"
description: "Podstawy Lua na przykładzie skryptu dla ChilloutVR, który po przywołaniu propa wypisuje komunikat „Hello, world!”."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Sześcian z przykładu wypisuje komunikat „Hello, world!” po przywołaniu w grze. Dodaj do niego komponent `CVRLuaClientBehaviour`, przypisz mu nowy plik typu CVR Lua Script z wywołaniem `print("Hello, world!")` w `Start()`, a następnie prześlij sześcian jako prop. Przykład objaśnia podstawowe pojęcia Lua potrzebne do napisania skryptu.

## Komponent skryptu [#the-component]

Za przypisanie skryptu do obiektu i jego uruchamianie odpowiada komponent `CVRLuaClientBehaviour`.

1. W edytorze Unity wybierz *GameObject* > *3D Object* > *Cube*, aby utworzyć sześcian.
2. Zaznacz nowy sześcian.
3. U dołu panelu Inspector kliknij *Add Component*, wpisz `cvrlua` w polu wyszukiwania i wybierz *CVR Lua Client Behaviour*.

## Plik skryptu [#the-script]

1. Utwórz osobny folder na skrypty, na przykład `Lua/Hello World`, aby zachować porządek w projekcie. Ten krok jest opcjonalny.
2. Z menu kontekstowego folderu wybierz *Create* > *CVR Lua Script*.
3. Nadaj plikowi nazwę `helloworld.lua` i przypisz go w polu Script komponentu.
4. W VSCode otwórz folder projektu zawierający `Assets`, a następnie plik `helloworld.lua`. Jeśli edytor wymaga jeszcze konfiguracji, wykonaj kroki z poradnika [Pierwsze kroki z Lua](/lua/getting-started/).

## Zawartość szablonu [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Szablon pokazuje już, jak w Lua zapisuje się funkcje i komentarze.

Definicja *funkcji* zaczyna się od słowa kluczowego `function`, po którym następuje nazwa bez spacji i bez cyfry na początku. Po nazwie podaje się w nawiasach listę *argumentów* (może być pusta), potem *instrukcje* do wykonania, a na końcu słowo `end`. Funkcja może przyjmować argumenty różnych typów, takie jak *liczby*, *ciągi znaków* (tekst) czy *tablice* (listy lub struktury z parami klucz i wartość), a także *zwracać* wartość.

Dwa łączniki (`--`) otwierają *komentarz*. Interpreter pomija jego treść, która służy osobom czytającym kod.

Tak jak komponent `MonoBehaviour` w Unity, komponent skryptu Lua zaczyna działać, gdy CVR tworzy instancję avatara, propa lub obiektu świata, i działa aż do zniszczenia tej instancji. Przy uruchomieniu skryptu CVR wywołuje `Start()` jednorazowo, a następnie wywołuje `Update()` w każdej klatce, w której komponent jest aktywny. Wszystkie funkcje, które CVR może wywołać, opisuje strona [Zdarzenia](/lua/api/events/).

## Wypisywanie komunikatu [#print-the-message]

Umieść wywołanie funkcji `print` w funkcji `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

W CVR wbudowana funkcja `print` zapisuje komunikat w logu gry i wyświetla go w konsoli skryptów.

Jeśli jedynym argumentem jest literał tekstowy, Lua pozwala pominąć nawiasy, więc `print "Hello, world!"` oznacza to samo wywołanie. Takie uproszczenie zapisu to *cukier składniowy*.

Argumenty są *pozycyjne*, więc pierwsza przekazana wartość trafia do pierwszego parametru funkcji, druga do drugiego i tak dalej.

## Przesyłanie propa [#upload]

Dodaj do sześcianu komponent `CVRSpawnable` i prześlij sześcian jako prop. Po przywołaniu propa w grze komunikat „Hello, world!” pojawi się w logu gry i w konsoli skryptów.
