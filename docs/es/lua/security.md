---
title: "Seguridad para creadores"
description: "Modelo de amenazas y pautas de diseño para Lua en ChilloutVR: el cliente nunca es fiable, el alcance debe ser reducido y los secretos no deben publicarse."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

Cada cliente recibe el script en texto plano y lo ejecuta en un equipo bajo el control del jugador. Por tanto, el script no puede proteger secretos ni dar por válido su propio estado. El juego impide que los scripts accedan a archivos y a la red, y bloquea la mayoría de los cambios en el contenido ajeno. Un script solo puede modificar propiedades de objetos que pertenecen a su propio contenido, y la mayoría de los métodos que realizan cambios tienen la misma limitación. Algunos siguen funcionando en otros contenidos, como reproducir un `AudioSource`, aplicar una fuerza a un `Rigidbody`, modificar un material mediante `renderer.material` e invocar o detener otro script (véase la [regla 1](#rule-1-scope)). Aun así, el diseño del propio script puede exponer datos o dar por válido un valor que debería comprobarse.

## Modelo de amenazas [#threat-model]

El script se distribuye dentro del avatar, el prop o el mundo, de modo que todos los clientes que cargan ese contenido lo reciben íntegramente, tanto si lo ejecutan como si no. Todas las variables residen en memoria bajo el control del jugador, que puede leerlas, modificarlas o incluso sustituir el script por completo. La versión actual del juego carece de funciones de red para Lua, por lo que no existe un canal entre clientes que permita contrastar los datos de uno con los de otro.

De este modelo se desprenden tres pautas. La primera es desconfiar siempre del cliente, pues cualquier dato que comunique (entradas, parámetros del Animator, contenido del almacenamiento) se puede falsificar, como ilustra la [regla 0](#rule-0-never-trust-the-client). La segunda es reducir al mínimo el alcance del script. Otros scripts pueden leer sus variables globales e invocar sus funciones globales, de ahí que convenga usar `local` (véase la [regla 1](#rule-1-scope)). La tercera es ajustar la validación a la acción. Un efecto puramente visual no requiere validación, pero para conceder algo de valor hace falta una fuente fiable fuera del script, y Lua en el cliente carece de ella.

## Identidad y propiedad [#identity-and-ownership]

Para las listas de usuarios permitidos y las comprobaciones que reservan una acción al propietario, se usa `Player.UserID` en lugar de `Player.Username`, ya que los nombres de usuario pueden cambiar y se confunden con mayor facilidad.

Para ejecutar lógica exclusiva del propietario en avatares y props, se mantiene marcada la casilla de ejecución del componente, de manera que solo quien lleva el avatar o quien generó el prop ejecuta el script. Si la casilla está desmarcada, se comprueban las variables globales `IsWornByMe` e `IsSpawnedByMe`. Las llamadas exclusivas del propietario, como `SetFlight`, `Respawn`, `SwitchAvatar` y las escrituras en el almacenamiento, ya provocan un error para los demás jugadores (véase [Contexto y permisos](/lua/api/context-and-permissions/)). Cada cliente evalúa estas comprobaciones de forma local, por lo que un cliente modificado puede omitirlas.

## Persistencia [#persistence]

`Storage.Public` consiste en un archivo JSON en texto plano que el usuario puede editar. `Storage.Private` está cifrado, pero también reside en el equipo del usuario. Las escrituras solo se permiten cuando el jugador local es propietario del contenido (véase [Almacenamiento](/lua/api/storage/)). Ninguno de los dos almacenes sirve como prueba, ya que un jugador puede borrar, copiar o restaurar sus propios archivos.

## Datos que deben quedar fuera del script [#what-never-goes-in-a-script]

Los secretos escritos directamente en el código (claves, tokens y contraseñas) deben quedar siempre fuera del script, porque cualquiera que extraiga el paquete de recursos puede leerlos. Ofuscarlos tampoco resuelve el problema, como explica la [regla 0](#rule-0-never-trust-the-client).

También debe quedar fuera cualquier elemento cuya difusión pudiera resultar incómoda, como indicadores de depuración, modos de prueba ocultos o comentarios sobre otras personas.

## Validación de entradas y límites de frecuencia [#what-does-work]

Para comprobar si el jugador introdujo el código correcto, se usan hashes. Se compara el hash de la entrada con un hash guardado, de modo que el propio código de acceso nunca aparece en el script.

Las entradas deben ser pequeñas y tener un formato fijo. Cuantos menos formatos de datos acepte una función, más fácil será validarlos.

También conviene limitar la frecuencia de las llamadas. Otro script puede invocar cualquier función global, por lo que se debe limitar la frecuencia con la que se ejecutan las operaciones costosas. Cada llamada al script tiene además un límite de 1 segundo. Si lo supera, el script se detiene. Por tanto, es posible provocar la detención del script mediante una función que recorra en un bucle los datos que recibe del script que la invoca.

## Regla 0. El cliente como fuente no fiable [#rule-0-never-trust-the-client]

:::caution
Un atacante con suficiente interés puede modificar su cliente, por lo que siempre se debe partir de que los jugadores pueden leer y modificar los scripts que se ejecutan en el cliente.
:::

El caso típico es una puerta que se abre con un teclado numérico.

### Código guardado en una constante [#the-wrong-way]

La versión más sencilla incorpora el código de acceso al script como una constante.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

Cualquiera que extraiga el contenido puede leer `KEYCODE`.

### Ofuscación de la constante [#slightly-less-wrong]

Ofuscar la constante, por ejemplo, construyendo `1234` mediante una larga cadena de operaciones aritméticas, solo da una apariencia de seguridad. A un jugador que pueda modificar el script le basta con añadir una línea después de la expresión ofuscada.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

El cifrado presenta el mismo problema, ya que la clave también debe figurar en el script.

### Comparación de hashes [#better-compare-hashes]

Se guarda un hash criptográfico del código y se calcula el hash de la entrada antes de comparar ambos valores. Como `require` solo carga los módulos del juego, es necesario copiar al script una implementación de hash escrita íntegramente en Lua. Debe ser compatible con Lua 5.2 y utilizar la biblioteca `bit32`, porque el intérprete no admite los operadores bit a bit de Lua 5.3.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Así, el código de acceso queda oculto para quien lea el script. Un cliente modificado aún puede omitir la comprobación y abrir la puerta localmente, por lo que nada de valor debe depender únicamente de una comprobación en el cliente.

## Regla 1. Alcance [#rule-1-scope]

Cualquier script que obtenga una referencia al componente `CVR Lua ClientBehaviour` puede invocar sus funciones globales, leer sus variables globales, obtener la propia tabla de variables globales mediante `Globals` y detener el script definitivamente con `Crash` o `Destroy` (véase [Comportamiento de Lua](/lua/api/lua-behaviour/)). Ninguna de estas operaciones comprueba a quién pertenece el contenido desde el que se realiza la llamada, así que también pueden efectuarlas scripts de avatares, props y mundos ajenos, porque las búsquedas de componentes funcionan en cualquier objeto al que tenga acceso un script. Todo lo que deba permanecer dentro del script se declara con `local`.

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

Como práctica habitual, cada función y variable debe tener el menor alcance que necesite, y se debe comprobar el tipo y el intervalo de valores de cada argumento que recibe una función global. Como otro script puede detenerlo, conviene diseñar el comportamiento de forma que, si el script se detiene, los objetos queden en un estado seguro, por ejemplo una puerta que permanece cerrada.
