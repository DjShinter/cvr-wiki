---
title: "Primer script de Lua"
description: "Primer script de Lua en ChilloutVR: imprimir «Hello, world!» desde un prop, subirlo y localizar el mensaje en el juego, con los conceptos básicos."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

El primer ejemplo consiste en un prop con forma de cubo que escribe «Hello, world!» al generarse. Para ello, se añade al cubo un componente `CVR Lua ClientBehaviour`, se le asigna un nuevo recurso CVR Lua Script que llama a `print("Hello, world!")` en `Start()`, se sube el cubo como prop y se consulta el mensaje en el juego. A lo largo del proceso aparecen los conceptos básicos de Lua que hacen falta para escribir el script.

## Preparación del cubo [#set-up-the-cube]

1. Crear un cubo en el editor de Unity desde *GameObject* > *3D Object* > *Cube*.
2. Seleccionar el cubo, pulsar *Add Component* y añadir *CVR Spawnable*. Así el cubo se convierte en un prop.
3. Pulsar de nuevo *Add Component*, buscar `Lua` y seleccionar *CVR Lua ClientBehaviour* (en *ChilloutVR*). Este componente aloja y ejecuta el script.

El componente tiene dos secciones. Lua Script contiene la casilla «Run only for Prop's Spawner», marcada de forma predeterminada para que solo quien generó el prop ejecute el script, el campo Script Asset y una vista previa del código. En Bound Objects se indican los demás objetos que necesita el script, aunque este ejemplo no requiere ninguno.

## Creación del script [#create-the-script]

1. Crear una carpeta para organizar los scripts, por ejemplo `Lua/Hello World`. Es un paso opcional que facilita la organización.
2. Hacer clic con el botón derecho en la carpeta y seleccionar *Create* > *CVR Lua Script*.
3. Asignar al recurso el nombre `helloworld.lua` y arrastrarlo al campo Script Asset del componente.
4. Abrir en VSCode la carpeta del proyecto (la que contiene `Assets`) y después `helloworld.lua`. Si el editor aún no está configurado, el procedimiento se explica en [Primeros pasos con Lua](/lua/getting-started/).

## Contenido de la plantilla [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

La plantilla ya contiene dos elementos del lenguaje Lua, las funciones y los comentarios.

Una *función* comienza con la palabra clave `function` y un nombre sin espacios que no puede empezar por un dígito. Después del nombre se indican entre paréntesis los *argumentos*, si los hay, seguidos de las *instrucciones* que se ejecutan, y por último `end`. Las funciones pueden recibir argumentos de distintos tipos, como *números*, *cadenas* (texto) y *tablas* (listas o estructuras de pares de clave y valor), y pueden *devolver* un valor.

Dos guiones (`--`) introducen un *comentario*. El intérprete ignora los comentarios, que sirven únicamente para facilitar la lectura del código.

`Start` y `Update` son *eventos*, es decir, funciones con nombres especiales que el juego llama automáticamente. Al igual que un `MonoBehaviour` de Unity, el script se inicia cuando el juego carga el avatar, el prop o el objeto del mundo al que está asociado, y permanece hasta que se destruye ese objeto. El juego llama a `Start()` una vez al iniciar el script y a continuación llama a `Update()` en cada fotograma mientras el componente está habilitado. La página [Eventos](/lua/api/events/) recoge todas las funciones que el juego puede invocar.

## Mensaje en el registro [#print-the-message]

Se añade una llamada a `print` dentro de `Start()` y se elimina la función vacía `Update()`, que este script no necesita.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` es una función integrada. En ChilloutVR escribe el mensaje en el registro del script, que se puede consultar desde el juego.

Cuando el único argumento es una cadena literal, Lua permite omitir los paréntesis, de modo que `print "Hello, world!"` equivale a la misma llamada. Estos atajos se conocen como *azúcar sintáctico*.

Los argumentos son *posicionales*. El primer valor de la llamada corresponde al primer parámetro de la función, el segundo al segundo y así sucesivamente.

Al guardar el archivo y volver a Unity, la nueva línea aparece en la vista previa del componente, lo que confirma que Unity ha detectado el cambio.

## Subida y prueba [#upload-and-test]

1. Comprobar que el juego utiliza la rama public-scripting o public-nightly de Steam, ya que la rama predeterminada no ejecuta scripts.
2. Subir el cubo como prop con el CCK.
3. Generar el prop en el juego.
4. Abrir el menú principal y consultar la consola de Lua. La consola muestra los scripts en ejecución por el nombre del recurso de script. Al seleccionar `helloworld`, el registro muestra `print: Hello, world!`.

La misma línea aparece en el archivo `Player.log` del juego, precedida del prefijo `[Lua]` con la ruta y el nombre del cubo.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

La página [Registros del juego](/logs/) indica dónde se encuentra `Player.log`.

Como la opción «Run only for Prop's Spawner» está activada, solo el cliente de quien generó el prop ejecuta el script. Un amigo que ve el cubo no lo ejecuta y no recibe ningún mensaje en su registro. Si se desmarca la casilla, cada jugador cuyo filtro de contenido permita los scripts de ese prop ejecuta su propia copia y escribe su propio mensaje. Con los ajustes predeterminados solo ocurre con los amigos de quien generó el prop, ya que el filtro Scripts de los props bloquea los scripts de los props de otros jugadores que no son amigos.

## ¿No aparece ningún mensaje? [#if-nothing-shows-up]

Conviene comprobar que el campo Script Asset del componente tiene un recurso asignado, que la vista previa muestra el código y que el juego se ejecuta desde una rama compatible con scripts. Después, se puede buscar en la consola de Lua una entrada que comience por `Syntax Error:` (en `Player.log` aparece el mismo texto después del prefijo `[Lua] ...:`). Esto significa que el intérprete no pudo analizar el script y que no se ejecutó ninguna instrucción. Una entrada que comienza por `Script Runtime Exception (Deferred):` indica que el análisis fue correcto, pero se produjo un error durante un evento como `Start`, por ejemplo al llamar a una función cuyo nombre está mal escrito, como `prnt`. El mensaje indica la ruta del script y la línea del error, y el script permanece detenido hasta que se vuelva a generar el prop. Los scripts de los props propios pasan el filtro de contenido salvo que el filtro Scripts de los props esté configurado para bloquear los de todos los jugadores.
