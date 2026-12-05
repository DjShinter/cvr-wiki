---
title: "Seguridad para creadores"
description: "Modelo de amenazas y reglas de diseño para scripts de Lua en ChilloutVR. Desconfía del cliente, limita el alcance y mantén los secretos fuera del script."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Cada cliente recibe tu script en texto plano y lo ejecuta en un equipo que controla el jugador. El jugador puede leer cualquier secreto que pongas en el script y alterar su estado. El entorno de ejecución impide que los scripts salgan del entorno aislado, pero tu diseño puede exponer datos.

## Modelo de amenazas

CVR ejecuta Lua en el cliente con [MoonSharp](https://moonsharp.org) y controla el acceso con la política de cuatro ejes que se describe en [Contexto y permisos](/lua/api/context-and-permissions/). Cada cliente que carga tu contenido recibe el script completo. Todas las variables residen en memoria que controla el jugador, así que puede leerlas, modificarlas o incluso sustituir el script. La versión actual del juego carece de un módulo de red para Lua, así que los scripts de clientes distintos tampoco tienen un canal para comunicarse.

Ten en cuenta estas reglas al diseñar tu script.

1. Nunca confíes en el cliente. Supón que todo lo que comunica el cliente se puede falsificar, como las entradas, los parámetros del Animator o los datos guardados. La [regla 0](#rule-0-never-trust-the-client) lo muestra con un ejemplo.
2. Usa el menor alcance posible. Otros scripts pueden leer tus variables globales y llamar a tus funciones globales con `CallGlobalFunction`. Usa `local`, como se explica en la [regla 1](#rule-1-scope).
3. Ajusta la comprobación a la acción. Puedes aplicar un efecto visual sin validación. Para conceder algo de valor necesitas una fuente fiable fuera del script, y Lua en el cliente carece de ella.

## Identidad y propiedad

Para una lista de usuarios permitidos o para comprobar si alguien es el propietario, usa `Player.UserID`. Los nombres de usuario de `Player.Username` pueden cambiar y son más fáciles de confundir.

Para ejecutar código reservado al propietario en avatares y objetos generables, comprueba las variables globales `IsWornByMe` e `IsSpawnedByMe`. Las operaciones reservadas al propietario, como `SetFlight`, `Respawn`, `SwitchAvatar` y las escrituras en el almacenamiento, ya lanzan una excepción cuando las intenta alguien que no es el propietario. Cada cliente evalúa estas comprobaciones en su propio equipo, así que un cliente modificado puede omitirlas.

## Persistencia

`Storage.Public` es un archivo JSON en texto plano que el usuario puede editar. `Storage.Private` está cifrado, pero también se guarda en el equipo del usuario. Solo se permiten escrituras si el jugador local es dueño del contenido (consulta [Almacenamiento](/lua/api/storage/)). El jugador puede borrar, copiar o restaurar sus archivos, así que lo que leas de cualquiera de los dos almacenes puede haber cambiado.

## Qué debes dejar fuera de un script

Deja fuera del script las claves, los tokens y las contraseñas. Cualquiera que extraiga el paquete de contenido puede leer los secretos escritos directamente en el código. La [regla 0](#rule-0-never-trust-the-client) muestra por qué ofuscarlos tampoco sirve.

Deja fuera también cualquier cosa que te incomodaría que se hiciera pública, como indicadores de depuración, modos de prueba ocultos o comentarios sobre otras personas.

## Qué puedes hacer

Usa un hash para verificar si el jugador introdujo el código correcto. Compara el hash de la entrada con uno guardado. Así el código queda fuera del script.

Limita el tamaño de las entradas y usa un formato fijo. Cuantos menos formatos de datos acepte una función, más fácil será validarlos.

Limita también la frecuencia de las operaciones costosas. Otro script puede llamar a cualquier función global.

## Regla 0. Nunca confíes en el cliente

:::caution
Un atacante con suficiente interés puede modificar su cliente. Da por hecho que los jugadores pueden leer y modificar cualquier script que se ejecute en su cliente.
:::

El ejemplo típico es una puerta que se abre con un teclado numérico.

### Guardar el código en una constante

La versión más simple guarda el código en una constante del script.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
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

### Ofuscar la constante

Ofuscar la constante, por ejemplo calculando `1234` con una larga cadena de operaciones aritméticas, solo da una apariencia de seguridad. A quien pueda modificar el script le basta con añadir una línea después de la expresión ofuscada.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

Cifrar el código tiene el mismo problema, porque la clave de cifrado también debe estar en el script.

### Comparar hashes

Guarda un hash criptográfico del código y calcula el hash de la entrada antes de comparar ambos valores. Como `require` solo carga los módulos de CVR, pega en tu script una biblioteca de hash escrita enteramente en Lua. Puedes usar uno de los módulos de [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

Así el código queda oculto para quien lea el script. Un cliente modificado aún puede omitir la comprobación y abrir la puerta localmente. Si hay algo de valor en juego, evita que dependa solo de una comprobación en el cliente.

## Regla 1. Alcance

Otros scripts pueden llamar a tus funciones globales y leer tus variables globales, como se explica en [Comportamiento de Lua](/lua/api/lua-behaviour/). Usa `local` para todo lo que deba quedar dentro de tu script.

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

Acostúmbrate a dar a cada función y variable el menor alcance que necesite.
