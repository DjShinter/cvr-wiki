---
title: "Desactivación de un GameObject en la instancia de inicio"
description: "Cómo ocultar un GameObject del contenido cuando el jugador local está en una instancia de inicio sin conexión, mediante InstancesAPI.IsHomeInstance y un Bound Object."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Este script oculta un GameObject mientras el jugador se encuentra en una instancia de inicio sin conexión. Por ejemplo, permite ocultar un cartel que invita a visitar el mundo del creador cuando el jugador ya está allí. Muestra cómo acceder a otro objeto mediante un Bound Object, comprobar que se ha vinculado correctamente y consultar el estado de la instancia con `InstancesAPI`.

Funciona en avatares, props y mundos siempre que el objeto que se va a ocultar forme parte del mismo contenido, porque `SetActive` solo funciona en los objetos del contenido al que pertenece el script.

## Configuración [#setup]

1. Añadir un componente `CVR Lua ClientBehaviour` a cualquier GameObject del contenido.
2. En Bound Objects, pulsar Add Bound Object, escribir `TargetGameObject` como nombre y arrastrar el objeto que se va a ocultar al campo del valor.
3. Crear un CVR Lua Script con el código siguiente y arrastrarlo al campo Script Asset.

## Código [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## Funcionamiento [#how-it-works]

`BoundObjects.TargetGameObject` vale `nil` si la entrada está vacía o apunta a un objeto ajeno al contenido. Por eso el script comprueba primero su valor y muestra un mensaje en lugar de fallar. Sin esta comprobación, llamar a `SetActive` en `nil` produciría un error y detendría el script.

`InstancesAPI.IsHomeInstance` solo vale `true` en una instancia de inicio sin conexión, es decir, en la copia del mundo de inicio que el juego carga sin conectarse a un servidor. Esto ocurre, por ejemplo, cuando Home Instance Privacy (Settings, General) está en Offline o cuando el juego no puede crear una instancia en línea para el jugador. Con cualquier otro ajuste de privacidad, al iniciar el juego o regresar al mundo de inicio se crea una instancia en línea de ese mundo, donde el valor es `false`, igual que en cualquier otra instancia. El script lo consulta una sola vez, en `Start`, por lo que el resultado refleja la instancia en la que se cargó el contenido.

El cambio solo se produce en los clientes que ejecutan el script. En un mundo, cada jugador lo ejecuta y comprueba el estado de su propia instancia de inicio. En un avatar o un prop con la casilla de ejecución exclusiva del propietario marcada, solo el propietario lo ejecuta, por lo que el objeto se oculta únicamente en su pantalla.

## Pruebas [#test-it]

Para probar el script, se establece como mundo de inicio uno que contenga el objeto, o se lleva el avatar o el prop al mundo de inicio. Al configurar Home Instance Privacy en Offline y regresar al mundo de inicio, el objeto se oculta y la consola de Lua muestra el mensaje «Disabling». En cualquier instancia en línea, incluida la que se crea al regresar al mundo de inicio con otro ajuste de privacidad, el objeto permanece visible y la consola muestra el otro mensaje. Si aparece «Target GameObject not bound», conviene revisar la entrada de Bound Objects y consultar el registro del script para identificar la causa.
