---
title: "Начало работы с Lua"
description: "Настройте проект CCK для редактирования скриптов Lua для ChilloutVR в VSCode с расширением LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

Скрипты Lua для ChilloutVR хранятся в обычных текстовых файлах. CCK поддерживает их редактирование в VSCode с расширением `sumneko.lua` (LuaLS). Установите VSCode и расширение, затем один раз для каждого проекта выберите в Unity *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

## Установка инструментов

1. Подготовьте рабочий проект CCK в Unity.
2. Установите [Visual Studio Code](https://code.visualstudio.com/) с расширением [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## Настройка проекта

Эту настройку достаточно выполнить один раз для каждого проекта.

1. Закройте все окна VSCode. Если файл настроек открыт, редактор может его перезаписать.
2. В редакторе Unity выберите *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

Этот пункт меню добавляет папку `LuaStubs/Common` из CCK в параметр `Lua.workspace.library` в файле проекта `.vscode/settings.json`. При повторном выборе пункта запись удаляется. Пока настройка включена, рядом с пунктом стоит галочка. После настройки CCK предлагает открыть страницу расширения и документацию по Lua.

:::note
В CCK 4.0.2 Preview.3 в папке `LuaStubs/Common` есть только файл `config.json` и пустая папка `library`. LuaLS видит папку, но получает мало определений API или вообще их не получает. Что доступно в API, смотрите в [справочнике по Lua API](/lua/api/) и [каталоге привязок](/lua/api/bindings/).
:::

## Открытие папки проекта

Откройте в VSCode всю папку проекта, в которой лежит `Assets`. Если открыть отдельный файл `*.lua`, LuaLS не прочитает настройки рабочей области из папки проекта. Без этих настроек автодополнение и статическая проверка кода не работают.

## Создание скрипта

В окне Project щёлкните правой кнопкой мыши по папке и выберите *Create* > *CVR Lua Script*. CCK создаст файл по шаблону с пустыми функциями `Start()` и `Update()`. Дальше переходите к странице [«Ваш первый скрипт»](/lua/hello-world/).
