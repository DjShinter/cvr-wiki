---
title: "Pierwsze kroki z Lua"
description: "Konfiguracja projektu CCK do edycji skryptów Lua dla ChilloutVR w VSCode z rozszerzeniem LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Skrypty Lua dla ChilloutVR to zwykłe pliki tekstowe, a CCK obsługuje ich edycję w VSCode z rozszerzeniem `sumneko.lua` (LuaLS). Zainstaluj edytor i rozszerzenie, a następnie w Unity wybierz *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* raz dla każdego projektu.

## Instalacja narzędzi [#install-the-tools]

1. Przygotuj w Unity działający projekt CCK.
2. Zainstaluj edytor [Visual Studio Code](https://code.visualstudio.com/) wraz z rozszerzeniem [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Konfiguracja projektu [#configure-the-project]

Każdy projekt wymaga tylko jednorazowej konfiguracji.

1. Zamknij wszystkie okna VSCode, ponieważ edytor może nadpisać plik ustawień, jeśli pozostanie on otwarty.
2. W edytorze Unity wybierz polecenie *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Polecenie dodaje folder CCK `LuaStubs/Common` do ustawienia `Lua.workspace.library` w pliku projektu `.vscode/settings.json`. Ponowne wybranie polecenia usuwa wpis, a znak wyboru w menu oznacza, że projekt jest skonfigurowany. Po zakończeniu konfiguracji CCK proponuje otwarcie strony rozszerzenia i dokumentacji Lua.

:::note
W CCK 4.0.2 Preview.3 folder `LuaStubs/Common` zawiera jedynie plik `config.json` i pusty folder `library`, więc LuaLS ma dostęp do folderu, ale otrzymuje niewiele definicji API lub nie otrzymuje ich wcale. Pełny zakres dostępnego API przedstawiają [Dokumentacja API](/lua/api/) i [Katalog powiązań](/lua/api/bindings/).
:::

## Otwieranie projektu w VSCode [#open-the-project-not-the-file]

Otwórz w VSCode folder projektu, w którym znajduje się `Assets`. Gdy w edytorze otwarty jest tylko pojedynczy plik `*.lua`, LuaLS nie odczyta ustawień obszaru roboczego potrzebnych do podpowiadania kodu i jego analizy statycznej.

## Tworzenie skryptu [#create-a-script]

W oknie Project kliknij folder prawym przyciskiem myszy i wybierz *Create* > *CVR Lua Script*. CCK utworzy plik na podstawie szablonu z pustymi funkcjami `Start()` i `Update()`. Kolejne kroki opisuje poradnik [Pierwszy skrypt Lua](/lua/hello-world/).
