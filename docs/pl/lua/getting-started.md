---
title: "Pierwsze kroki z Lua"
description: "Konfiguracja projektu CCK do edycji skryptów Lua dla ChilloutVR w VSCode z rozszerzeniem LuaLS oraz tworzenie pierwszego zasobu skryptu."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

Skrypty Lua dla ChilloutVR to zwykłe pliki tekstowe edytowane poza Unity. CCK obsługuje edytor VSCode wraz z rozszerzeniem `sumneko.lua` (LuaLS). Zainstaluj oba narzędzia, a następnie w każdym projekcie jednokrotnie wybierz w Unity *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Instalacja narzędzi [#install-the-tools]

Potrzebny jest działający projekt CCK w Unity oraz edytor [Visual Studio Code](https://code.visualstudio.com/) z rozszerzeniem [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

Do testowania skryptów w grze potrzebna jest również gałąź public-scripting lub public-nightly na Steam, ponieważ domyślna gałąź nie uruchamia skryptów.

## Konfiguracja projektu [#configure-the-project]

Każdy projekt wymaga jednorazowej konfiguracji.

1. Zamknij wszystkie okna VSCode, ponieważ edytor może nadpisać plik ustawień, jeśli plik pozostaje otwarty.
2. W edytorze Unity wybierz *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Polecenie dodaje folder CCK `LuaStubs/Common` do ustawienia `Lua.workspace.library` w pliku projektu `.vscode/settings.json`. Działa jak przełącznik. Ponowne wybranie polecenia usuwa wpis, a znak wyboru w menu jest widoczny, gdy projekt jest skonfigurowany. Po konfiguracji CCK proponuje otwarcie strony rozszerzenia i dokumentacji Lua.

:::note
W CCK 4.0.3 Preview.2 folder `LuaStubs/Common` zawiera tylko plik `config.json` i pusty folder `library`. LuaLS otrzymuje więc dostęp do folderu, ale bez definicji API, przez co funkcja autouzupełniania nie zna API gry. Faktycznie dostępne API opisują [Dokumentacja API](/lua/api/) i [Katalog powiązań](/lua/api/bindings/).
:::

## Otwieranie projektu w VSCode [#open-the-project-not-the-file]

Otwórz w VSCode cały folder projektu (folder nadrzędny względem `Assets`) zamiast pojedynczych plików `*.lua`. LuaLS odczytuje z tego folderu ustawienia obszaru roboczego, bez których autouzupełnianie i analiza statyczna kodu nie będą działać.

## Tworzenie skryptu [#create-a-script]

W oknie Project kliknij folder prawym przyciskiem myszy i wybierz *Create* > *CVR Lua Script*. Nowy plik, początkowo o nazwie `NewLuaScript.lua`, powstaje z szablonu CCK z pustymi funkcjami `Start()` i `Update()`. Przeciągnij go do pola Script Asset komponentu `CVR Lua ClientBehaviour`. Pole przyjmuje tylko pliki `.lua`.

Podczas importowania pliku Unity zapisuje tekst skryptu w zasobie i to właśnie ten tekst trafia do przesyłanej zawartości. Po edycji skryptu w VSCode wróć do Unity, aby edytor odczytał zmiany przed rozpoczęciem budowania. W panelu Inspector komponentu można szybko sprawdzić aktualnie zapisany tekst skryptu.

Następny etap opisuje poradnik [Pierwszy skrypt Lua](/lua/hello-world/).
