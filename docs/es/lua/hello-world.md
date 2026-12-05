---
title: "Tu primer script de Lua"
description: "Crea tu primer script de Lua para ChilloutVR, aprende los conceptos básicos y escribe \"Hello, world!\" desde un objeto generable."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Para tu primer script, harás que un cubo escriba «Hello, world!» al generarse. Añade un componente `CVRLuaClientBehaviour` al cubo, asígnale un script creado con CVR Lua Script que llame a `print("Hello, world!")` en `Start()` y sube el cubo como objeto generable. A medida que avances, conocerás los conceptos básicos de Lua.

## El componente

El componente `CVRLuaClientBehaviour` contiene y ejecuta el script.

1. En el editor de Unity, crea un cubo desde *GameObject* > *3D Object* > *Cube*.
2. Selecciona el cubo.
3. Pulsa *Add Component* al pie del Inspector, busca `cvrlua` y selecciona *CVR Lua Client Behaviour*.

## El script

1. Crea una carpeta para tus scripts, por ejemplo `Lua/Hello World`. Es opcional, pero te ayuda a organizar los archivos.
2. Haz clic derecho en la carpeta y selecciona *Create* > *CVR Lua Script*.
3. Ponle el nombre `helloworld.lua` y asígnalo al campo Script del componente.
4. Abre la carpeta del proyecto (la que contiene `Assets`) en VSCode y luego abre `helloworld.lua`. Si todavía tienes que configurar VSCode, consulta [Primeros pasos con Lua](/lua/getting-started/).

## Qué contiene la plantilla

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

La plantilla ya contiene funciones y comentarios, dos elementos básicos de Lua.

Una *función* empieza con la palabra clave `function` y un nombre sin espacios que no puede empezar por un dígito. Después del nombre van los *argumentos* entre paréntesis, si los hay. A continuación van las *instrucciones* que se ejecutan y, al final, `end`. Una función puede recibir argumentos de varios tipos, como *números*, *cadenas* (texto) y *tablas* (listas o estructuras de pares clave-valor). También puede *devolver* un valor.

Dos guiones (`--`) marcan el inicio de un *comentario*. El intérprete omite los comentarios. Sirven para quien lee el código.

Como ocurre con un `MonoBehaviour` de Unity, un comportamiento de Lua comienza cuando CVR instancia tu avatar, tu objeto generable o un objeto del mundo, y termina cuando ese objeto se destruye. CVR llama una vez a `Start()` al iniciar el script y después llama a `Update()` en cada fotograma mientras el componente está activo. En [Eventos](/lua/api/events/) puedes consultar todas las funciones que CVR puede llamar.

## Escribe el mensaje

Añade una llamada a `print` dentro de `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` es una función integrada. En CVR escribe el mensaje en el registro del juego y en la consola de scripts del juego.

Si el único argumento es un literal de cadena, Lua permite omitir los paréntesis y hacer la misma llamada con `print "Hello, world!"`. A estos atajos se les llama *azúcar sintáctico*.

Los argumentos son *posicionales*. El primer valor que pasas corresponde al primer parámetro de la función, el segundo al segundo, y así sucesivamente.

## Sube el cubo

Añade `CVRSpawnable` al cubo y súbelo como objeto generable. Cuando lo generes en el juego, verás «Hello, world!» en el registro del juego y en la consola de scripts.
