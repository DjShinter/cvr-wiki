---
title: "Primer script de Lua"
description: "Un primer script de Lua para ChilloutVR que escribe «Hello, world!» desde un prop y sirve para conocer los conceptos básicos del lenguaje."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

En este tutorial se prepara un cubo que escribe «Hello, world!» al generarse. Para ello, se añade al cubo un componente `CVRLuaClientBehaviour`, se le asigna un archivo nuevo creado con *CVR Lua Script* que llama a `print("Hello, world!")` en `Start()` y se sube el cubo como prop. El proceso sirve para explicar los conceptos de Lua que intervienen en el ejemplo.

## Componente de Lua [#the-component]

El componente `CVRLuaClientBehaviour` aloja el script y se encarga de ejecutarlo.

1. Crear un cubo en el editor de Unity desde *GameObject* > *3D Object* > *Cube*.
2. Seleccionar el cubo.
3. Pulsar *Add Component* en la parte inferior del panel Inspector, buscar `cvrlua` y seleccionar *CVR Lua Client Behaviour*.

## Creación del script [#the-script]

1. Crear una carpeta para organizar los scripts, por ejemplo `Lua/Hello World`. Este paso es opcional.
2. Hacer clic con el botón derecho en la carpeta y seleccionar *Create* > *CVR Lua Script*.
3. Guardar el archivo con el nombre `helloworld.lua` y asignarlo al campo Script del componente.
4. Abrir en VSCode la carpeta del proyecto, que contiene `Assets`, y abrir desde ella `helloworld.lua`. Si aún falta configurar el editor, el procedimiento se explica en [Primeros pasos con Lua](/lua/getting-started/).

## Contenido de la plantilla [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

La plantilla incluye dos elementos básicos de Lua, las funciones y los comentarios.

La definición de una *función* comienza con la palabra clave `function` seguida de un nombre, que debe escribirse sin espacios y sin un dígito inicial. Tras el nombre se indican entre paréntesis los *argumentos*, si los hay, y se escriben las *instrucciones* que debe ejecutar la función, hasta cerrarla con `end`. Una función puede recibir argumentos de distintos tipos, entre ellos *números*, *cadenas* (texto) y *tablas* (listas o estructuras de pares clave y valor), además de *devolver* un valor.

La secuencia de dos guiones (`--`) introduce un *comentario*. Como el intérprete lo ignora, su contenido solo va dirigido a quien lee el código.

Al igual que un `MonoBehaviour` de Unity, un comportamiento de Lua se inicia cuando CVR instancia el avatar, el prop o el objeto del mundo al que está asociado y deja de existir cuando se destruye ese objeto. CVR llama a `Start()` una vez al iniciar el script y, mientras el componente está activo, llama a `Update()` en cada fotograma. La página [Eventos](/lua/api/events/) recoge todas las funciones que CVR puede invocar.

## Mensaje en el registro [#print-the-message]

El mensaje se escribe con una llamada a `print` dentro de `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

En CVR, la función integrada `print` escribe el mensaje tanto en el registro del juego como en la consola de scripts del propio juego.

Cuando el único argumento es una cadena literal, Lua permite omitir los paréntesis. Así, `print "Hello, world!"` equivale a la llamada anterior. Estos atajos se conocen como *azúcar sintáctico*.

Los argumentos son *posicionales*, es decir, la función asigna el primer valor de la llamada al primer parámetro, el segundo al segundo y así sucesivamente.

## Subida del prop [#upload]

Al cubo se le añade un componente `CVRSpawnable` y se sube como prop. Al generarlo en el juego, el mensaje «Hello, world!» aparece en el registro del juego y en la consola de scripts.
