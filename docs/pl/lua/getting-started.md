---
title: "Pierwsze kroki z Lua"
description: "Skonfiguruj projekt CCK do edycji skryptów Lua dla ChilloutVR w VSCode z rozszerzeniem LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Skrypty Lua do ChilloutVR to zwykłe pliki tekstowe. CCK obsługuje ich edycję w VSCode z rozszerzeniem `sumneko.lua` (LuaLS). Zainstaluj oba narzędzia, a potem w Unity wybierz *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*. Zrób to raz dla każdego projektu.

## Zainstaluj narzędzia

1. Przygotuj działający projekt CCK w Unity.
2. Zainstaluj [Visual Studio Code](https://code.visualstudio.com/) z rozszerzeniem [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Skonfiguruj projekt

Wystarczy zrobić to raz dla danego projektu.

1. Zamknij wszystkie okna VSCode. Jeśli plik ustawień pozostanie otwarty, VSCode może go nadpisać.
2. W edytorze Unity wybierz *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

To polecenie dodaje folder CCK `LuaStubs/Common` do `Lua.workspace.library` w pliku projektu `.vscode/settings.json`. Ponowne wybranie polecenia usuwa ten wpis. Gdy projekt jest skonfigurowany, obok polecenia w menu widać znacznik zaznaczenia. Po konfiguracji CCK proponuje otwarcie strony rozszerzenia i dokumentacji Lua.

:::note
W CCK 4.0.2 Preview.3 folder `LuaStubs/Common` zawiera tylko plik `config.json` i pusty folder `library`. LuaLS widzi więc folder, ale ma do dyspozycji niewiele definicji API lub nie ma ich wcale. Dostępne API opisują [Dokumentacja API](/lua/api/) i [Katalog powiązań](/lua/api/bindings/).
:::

## Otwórz cały projekt w VSCode

Otwórz w VSCode folder projektu (ten, który zawiera `Assets`). Po otwarciu pojedynczego pliku `*.lua` LuaLS nie odczyta ustawień obszaru roboczego z folderu projektu. Bez nich podpowiadanie kodu i sprawdzanie go w edytorze nie zadziałają.

## Utwórz skrypt

Kliknij folder prawym przyciskiem myszy w oknie Project i wybierz *Create* > *CVR Lua Script*. CCK utworzy plik z szablonu, z pustymi funkcjami `Start()` i `Update()`. Dalej poprowadzi cię strona [Twój pierwszy skrypt](/lua/hello-world/).
