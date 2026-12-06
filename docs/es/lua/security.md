---
title: "Seguridad para creadores"
description: "Modelo de amenazas y pautas de diseño para los scripts de Lua de ChilloutVR. El cliente no es una fuente fiable, el alcance debe limitarse y los secretos deben quedar fuera del código."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

Cada cliente recibe el script en texto plano y lo ejecuta en un equipo bajo el control del jugador, por lo que el script no puede proteger secretos ni dar por válido su propio estado. El entorno de ejecución impide que los scripts salgan del entorno aislado, pero el diseño del propio script puede exponer datos.

## Modelo de amenazas [#threat-model]

CVR ejecuta Lua en el cliente con [MoonSharp](https://moonsharp.org) y restringe el acceso mediante la política de cuatro ejes descrita en [Contexto y permisos](/lua/api/context-and-permissions/). Cada cliente que carga el contenido recibe el script íntegro, y todas las variables quedan en memoria bajo el control del jugador, que puede leerlas, modificarlas o incluso sustituir el script. Además, la versión actual del juego carece de un módulo de red para Lua, por lo que los scripts no disponen de un canal alternativo para comunicarse entre clientes.

De este modelo se desprenden tres pautas de diseño.

1. Desconfiar siempre del cliente. Cualquier dato que comunique puede falsificarse, incluidas las entradas, los parámetros del Animator y los datos guardados. La [regla 0](#rule-0-never-trust-the-client) lo ilustra con un ejemplo.
2. Limitar el alcance al mínimo necesario. Otros scripts pueden leer las variables globales e invocar las funciones globales mediante `CallGlobalFunction`, de ahí que convenga usar `local`, como se explica en la [regla 1](#rule-1-scope).
3. Ajustar la validación a la acción. Un efecto visual no requiere validación, pero para conceder algo de valor hace falta una fuente fiable fuera del script, y Lua en el cliente carece de ella.

## Identidad y propiedad [#identity-and-ownership]

Para las listas de usuarios permitidos y las comprobaciones que reservan una acción al propietario, se usa `Player.UserID` en lugar de `Player.Username`, porque los nombres de usuario pueden cambiar y se confunden con mayor facilidad.

En avatares y props, la lógica reservada al propietario debe comprobar las variables globales `IsWornByMe` e `IsSpawnedByMe`. Las operaciones exclusivas del propietario, como `SetFlight`, `Respawn`, `SwitchAvatar` y las escrituras en el almacenamiento, ya lanzan una excepción si quien las intenta no es el propietario. Como cada cliente evalúa estas comprobaciones en local, un cliente modificado puede omitirlas.

## Persistencia [#persistence]

`Storage.Public` se guarda en un archivo JSON en texto plano que el usuario puede editar, mientras que `Storage.Private` está cifrado, aunque también reside en el equipo del usuario. Las escrituras solo se permiten si el jugador local es propietario del contenido, como se detalla en [Almacenamiento](/lua/api/storage/). Ambos almacenes carecen de valor como prueba, ya que el jugador puede borrar, copiar o restaurar sus archivos.

## Datos que deben quedar fuera del script [#what-never-goes-in-a-script]

Las claves, los tokens y las contraseñas deben quedar fuera del código, porque cualquiera que extraiga el paquete de recursos puede leer los secretos escritos directamente en el script. La [regla 0](#rule-0-never-trust-the-client) explica por qué ofuscarlos tampoco resuelve el problema.

También debe quedar fuera cualquier elemento cuya difusión pudiera resultar incómoda, como indicadores de depuración, modos de prueba ocultos o comentarios sobre otras personas.

## Validación de entradas y límites de frecuencia [#what-does-work]

Para comprobar si el jugador introdujo el código correcto, se calcula el hash de la entrada y se compara con un hash guardado. Así, el código propiamente dicho queda fuera del script.

Las entradas deben ser pequeñas y ajustarse a un formato fijo, ya que cuantos menos formatos de datos acepte una función, más fácil será validarlos.

También conviene limitar la frecuencia con la que se ejecutan las operaciones costosas, porque otro script puede invocar cualquier función global.

## Regla 0. El cliente como fuente no fiable [#rule-0-never-trust-the-client]

:::caution
Un atacante con suficiente interés puede modificar su cliente, por lo que siempre se debe partir de que los jugadores pueden leer y modificar los scripts que se ejecutan en el cliente.
:::

El caso típico es el de una puerta que se abre con un teclado numérico.

### Código guardado en una constante [#the-wrong-way]

La versión más sencilla incorpora el código de acceso al script como una constante.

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

El valor de `KEYCODE` queda al alcance de cualquiera que extraiga el contenido.

### Ofuscación de la constante [#slightly-less-wrong]

Ofuscar la constante, por ejemplo, construyendo `1234` mediante una larga cadena de operaciones aritméticas, solo ofrece una apariencia de seguridad. A quien pueda modificar el script le basta con añadir una línea después de la expresión ofuscada.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

El cifrado presenta el mismo problema, ya que la clave también tendría que figurar en el script.

### Comparación de hashes [#better-compare-hashes]

La comprobación requiere guardar un hash criptográfico del código y calcular el hash de la entrada antes de comparar ambos valores. Como `require` solo carga los módulos de CVR, hay que incorporar al script una biblioteca de hash escrita íntegramente en Lua, como uno de los módulos de hash de [plc](https://github.com/philanc/plc/tree/master).

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

El código queda oculto para quien lea el script, pero un cliente modificado todavía puede saltarse la comprobación y abrir la puerta localmente. Por eso, nada de valor debe depender únicamente de una comprobación en el cliente.

## Regla 1. Alcance [#rule-1-scope]

Como se explica en [Comportamiento de Lua](/lua/api/lua-behaviour/), otros scripts pueden llamar a las funciones globales y leer las variables globales. Todo lo que deba quedar dentro del script se declara con `local`.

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

Como regla general, cada función y cada variable deben tener el menor alcance que necesiten.
