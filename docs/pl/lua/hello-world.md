---
title: "Twój pierwszy skrypt Lua"
description: "Napisz pierwszy skrypt Lua do ChilloutVR, który wypisuje \"Hello, world!\" z rekwizytu, i poznaj przy tym podstawowe pojęcia."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Twój pierwszy skrypt wypisze "Hello, world!" po przywołaniu sześcianu. Dodasz do sześcianu komponent `CVRLuaClientBehaviour`, przypiszesz mu nowy CVR Lua Script, który wywołuje `print("Hello, world!")` w `Start()`, a potem prześlesz sześcian jako rekwizyt. Po drodze poznasz podstawy Lua potrzebne do napisania skryptu.

## Komponent

Komponent `CVRLuaClientBehaviour` przechowuje i uruchamia skrypt.

1. W edytorze Unity utwórz sześcian, wybierając *GameObject* > *3D Object* > *Cube*.
2. Zaznacz sześcian.
3. Kliknij *Add Component* na dole panelu Inspector, wyszukaj `cvrlua` i wybierz *CVR Lua Client Behaviour*.

## Skrypt

1. Jeśli chcesz trzymać skrypty razem, utwórz dla nich folder, na przykład `Lua/Hello World`.
2. Kliknij folder prawym przyciskiem myszy i wybierz *Create* > *CVR Lua Script*.
3. Nadaj plikowi nazwę `helloworld.lua` i przypisz go w polu Script w komponencie.
4. Otwórz w VSCode folder projektu (ten, który zawiera `Assets`), a w nim plik `helloworld.lua`. Jeśli potrzebujesz skonfigurować VSCode, zajrzyj do [Pierwszych kroków z Lua](/lua/getting-started/).

## Co jest w szablonie

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

W szablonie od razu zobaczysz dwie rzeczy typowe dla kodu Lua, funkcje i komentarze.

Definicję *funkcji* zacznij od słowa kluczowego `function` i nazwy. Nazwa nie może zawierać spacji ani zaczynać się od cyfry. Po nazwie podaj w nawiasach zero lub więcej *argumentów*, potem zapisz *instrukcje* do wykonania, a na końcu wpisz `end`. Funkcje mogą przyjmować argumenty różnych typów, na przykład *liczby*, *ciągi znaków* (tekst) i *tablice* (listy lub struktury z parami klucz i wartość). Mogą też *zwracać* wartość.

Dwa łączniki (`--`) rozpoczynają *komentarz*. Interpreter pomija komentarze, więc służą one osobom czytającym kod.

Podobnie jak `MonoBehaviour` w Unity, komponent Lua zaczyna działać, gdy CVR tworzy instancję twojego awatara, rekwizytu lub obiektu świata, i istnieje do chwili zniszczenia tego obiektu. CVR wywołuje `Start()` raz przy uruchomieniu skryptu, a potem wywołuje `Update()` w każdej klatce, gdy komponent jest aktywny. Na stronie [Zdarzenia](/lua/api/events/) znajdziesz wszystkie funkcje, które CVR może wywołać.

## Wypisz komunikat

Dodaj wywołanie `print` wewnątrz `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` to wbudowana funkcja. W CVR zapisuje komunikat w logu gry i wyświetla go w konsoli skryptów w grze.

Gdy jedynym argumentem jest literał tekstowy, Lua pozwala pominąć nawiasy. Zapis `print "Hello, world!"` oznacza więc to samo wywołanie. Takie skróty nazywa się *cukrem składniowym*.

Argumenty są *pozycyjne*. Pierwsza przekazana wartość trafia do pierwszego parametru funkcji, druga do drugiego i tak dalej.

## Prześlij rekwizyt

Dodaj do sześcianu komponent `CVRSpawnable` i prześlij go jako rekwizyt. Gdy przywołasz rekwizyt w grze, "Hello, world!" pojawi się w logu gry i w konsoli skryptów.
