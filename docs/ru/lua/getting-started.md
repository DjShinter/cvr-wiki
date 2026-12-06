---
title: "Начало работы с Lua"
description: "Настройка проекта CCK для редактирования скриптов ChilloutVR на Lua в VSCode с расширением LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Скрипты ChilloutVR на Lua хранятся в обычных текстовых файлах, а для работы с ними CCK поддерживает VSCode с расширением `sumneko.lua` (LuaLS). Установите редактор и расширение, затем один раз для каждого проекта выполните в Unity команду *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Установка инструментов [#install-the-tools]

1. Подготовьте в Unity рабочий проект с CCK.
2. Установите [Visual Studio Code](https://code.visualstudio.com/) и добавьте расширение [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Настройка проекта [#configure-the-project]

Настройка выполняется один раз для каждого проекта.

1. Закройте все окна VSCode, чтобы редактор не перезаписал файл настроек, пока тот открыт.
2. Выполните в редакторе Unity команду *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Этот пункт меню добавляет папку `LuaStubs/Common` из CCK в параметр `Lua.workspace.library` в файле `.vscode/settings.json` проекта. Повторный выбор этого пункта удаляет запись, а галочка рядом с ним показывает, что проект настроен. По завершении настройки CCK предлагает открыть страницу расширения и документацию по Lua.

:::note
В CCK 4.0.2 Preview.3 папка `LuaStubs/Common` содержит только файл `config.json` и пустую папку `library`. LuaLS подключает эту папку, но почти не получает из неё определений API. Сведения о доступном API приведены в [справочнике по Lua API](/lua/api/) и [каталоге привязок](/lua/api/bindings/).
:::

## Открытие папки проекта [#open-the-project-not-the-file]

Откройте в VSCode папку проекта, то есть папку, в которой находится `Assets`. При открытии отдельного файла `*.lua` LuaLS не загружает настройки рабочей области проекта, без которых не работают автодополнение и статическая проверка кода.

## Создание скрипта [#create-a-script]

Щёлкните правой кнопкой мыши по папке в окне Project и выберите *Create* > *CVR Lua Script*. CCK создаст файл по шаблону, в котором функции `Start()` и `Update()` оставлены пустыми. Затем перейдите к разделу [«Первый скрипт на Lua»](/lua/hello-world/).
