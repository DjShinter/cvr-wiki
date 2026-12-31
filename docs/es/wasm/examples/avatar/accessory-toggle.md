---
title: "Visibilidad de los accesorios del avatar"
description: "Dos formas de mostrar y ocultar accesorios del avatar en la versión actual del juego, con una opción Toggle en Advanced Settings sin script o con un prop acoplable cuyo script alterna los accesorios y sincroniza la selección entre los clientes que lo ejecutan."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Este ejemplo permite mostrar y ocultar accesorios del avatar, como sombreros, gafas o una cola. En la versión actual del juego, un script del propio avatar no puede hacerlo. Hay dos métodos que funcionan: una opción Toggle en Advanced Settings del avatar que no requiere código y un prop que se lleva acoplado al avatar, cuyo script alterna los accesorios con el botón de correr y sincroniza la selección entre los jugadores que lo ejecutan.

## Limitaciones de los scripts de avatar [#why-the-script-is-not-on-the-avatar]

En la versión actual del juego hay tres limitaciones que impiden alternar accesorios mediante un script de avatar. Cada una basta por sí sola.

En primer lugar, toda llamada que lea o modifique un objeto de Unity falla en un script de avatar, incluso si se trata de sus propios objetos hijos. `GameObject.SetActive`, `Renderer.enabled` y `transform` lanzan una excepción cuyo mensaje indica el motivo, por ejemplo `requires Self scope, the target object is ExternalContent.` al escribir o `requires Any owner context, this script runs as None.` al leer.

En segundo lugar, `WasmUtils.GetOwnerContext()` devuelve `None` en todos los clientes, por lo que no permite distinguir a quien lleva el avatar de quien lo ve. La comparación de `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject` sí funciona.

En tercer lugar, los mensajes de red entre la copia del avatar de quien lo lleva y las copias de los demás jugadores nunca llegan a su destino, en ninguno de los dos sentidos. Las copias de dos jugadores que ven el avatar sí pueden comunicarse, pero quien lo lleva, que es quien debe decidir, queda fuera de la comunicación.

[Ejemplos de avatar](index.md#what-runs-on-an-avatar-today) recoge las llamadas que siguen funcionando en un script de avatar.

## Opción Toggle en Advanced Settings sin script [#without-a-script-advanced-settings-toggle]

Para mostrar y ocultar objetos basta con este método. Admite cualquier número de accesorios, no requiere código y también funciona en la rama predeterminada del juego.

1. Seleccionar la raíz del avatar y abrir el componente `CVR Avatar`.
2. Desplegar Advanced Settings y añadir una entrada. Seleccionar el tipo Toggle, asignarle un nombre como `Hat` y dejar Default Value desactivado si el sombrero debe estar oculto al principio.
3. Añadir el sombrero a GameObject Targets en Autogeneration Options.
4. Repetir el proceso con cada accesorio y pulsar Create Controller para que el CCK genere las capas y los parámetros del Animator.

En el juego, la opción aparece en Advanced Settings del avatar, en el Quick Menu. El juego sincroniza el parámetro, por lo que todos ven el mismo estado, incluso los jugadores que entran más tarde. Si solo debe verse un accesorio a la vez, se usa una entrada Dropdown con una opción por accesorio.

## Script en un prop de accesorios acoplable [#with-a-script-a-wearable-accessory-prop]

Un script permite añadir lógica, como alternar accesorios con un botón o un temporizador, o reaccionar a otros jugadores. Los props admiten todas las operaciones que faltan en los avatares. `WasmUtils.GetOwnerContext()` devuelve `Self` en el cliente de quien generó el prop y `Other` en todos los demás. `SetActive` funciona en los objetos hijos del prop en cada cliente y todas las copias del mismo prop generado reciben los mensajes que envían las otras.

Solo los jugadores cuyo filtro de contenido Scripts permite ejecutar el script del prop ven la selección. Con el filtro predeterminado, esto incluye a quien generó el prop y a sus amigos. Los demás no tienen una copia del script y ven el prop tal como se creó, con todos los accesorios inactivos. Si los accesorios deben ser visibles también para quienes no son amigos, se usa la opción Toggle de Advanced Settings descrita antes.

### Configuración del prop en la escena [#scene-setup-prop]

1. Crear un GameObject vacío como raíz del prop y añadir un componente `CVR Spawnable`.
2. Colocar los accesorios como hijos y dejarlos inactivos. El script activa el accesorio seleccionado.
3. Añadir un `CVR Attachment` a la raíz. Seleccionar Bone en Attachment Type y Head en Bone Type (o el hueso al que correspondan los accesorios), y asignar un valor pequeño a Max Attachment Distance para que solo se acople al sostenerlo junto a ese hueso.
4. Añadir un colisionador y un `CVR Pickup Object` a la raíz para poder agarrar el prop.
5. Añadir un `CVR Interactable` con una acción para el activador `OnPickupDrop` cuya operación Method Call invoque `CVRAttachment.Attach`, y otra para `OnPickupGrab` que invoque `CVRAttachment.DeAttach`. Los campos se explican en [CVR Attachment](/cck/components/cvr-attachment).
6. Añadir el componente `AccessoryToggle` a la raíz y arrastrar los accesorios a `Accessories`. `Active Index` indica el accesorio visible al generar el prop. Con `-1` no se muestra ninguno.

Una vez generado el prop, se agarra, se acerca a la cabeza y se suelta. A partir de ese momento sigue al avatar en todos los clientes.

### Fragmentos del script [#code-highlights]

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Detección manual de la pulsación [#why-the-press-is-detected-by-hand]

`CVRInput.GetButtonDown` devuelve verdadero mientras se mantiene pulsado el botón, a diferencia de `Input.GetButtonDown` de Unity, que solo lo hace en el fotograma de la pulsación. En el módulo actual del CCK, `CVRInput.WasPressedThisFrame` y `WasReleasedThisFrame` devuelven verdadero cada vez que cambia el estado del botón, tanto al pulsarlo como al soltarlo, por lo que una sola pulsación haría avanzar dos veces la selección. El script guarda el estado del fotograma anterior en `_wasDown` y solo actúa en el fotograma de la pulsación. `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` consigue lo mismo sin necesidad de un campo. En [Limitaciones de CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) se explica este comportamiento con más detalle.

### Lectura de entrada exclusiva de quien generó el prop [#why-only-the-spawner-reads-input]

`CVRInput` siempre contiene las entradas del jugador del cliente en que se ejecuta el script, de modo que, en el cliente de quien ve el prop, la pulsación de correr corresponde a ese jugador. `Update` termina de inmediato salvo si el script se ejecuta en el cliente de quien generó el prop, de manera que solo esa persona controla los accesorios.

### Verificación del remitente [#why-verify-the-sender]

Cualquier cliente puede enviar `MSG_SET_INDEX`. Cada copia solo lo acepta si procede del jugador que devuelve `Prop.GetCurrentProp().GetSpawner()`, lo que impide que otros jugadores cambien los accesorios.

### Solicitud de estado desde las copias remotas [#why-viewers-ask-for-the-state]

El cliente de un jugador que entra más tarde carga el prop después de la última difusión del estado y no ha recibido ese mensaje. Para evitar tener que calcular cuándo estará listo, su copia envía `MSG_REQUEST` a quien generó el prop desde `Start`, y este responde solo a ese jugador. Como la solicitud sale de la propia copia del jugador que acaba de entrar, solo puede llegar a destino una vez que dicha copia está en ejecución y puede recibir la respuesta.

## Pruebas [#test-it]

Build & Test no genera props en la versión actual del juego (ChilloutVR muestra "Loading local test prop" y no aparece nada), por lo que es necesario subir el prop. Basta con generarlo y acoplarlo en el propio cliente para comprobar que el botón de correr alterna los accesorios. Para comprobar la sincronización, hay que entrar en una instancia con un segundo cliente (otro jugador o una segunda cuenta), generar el prop en el primero y acoplarlo. Para que el segundo cliente ejecute el script del prop, el segundo jugador debe ser amigo de quien lo generó o tener el filtro Scripts de props en Show.

1. Pulsar el botón de correr en el cliente de quien generó el prop. El accesorio cambia en ambos clientes.
2. Pulsar el botón de correr en el segundo cliente. No cambia nada, porque solo cuentan las entradas de quien generó el prop.
3. Salir de la instancia desde el segundo cliente y volver a entrar. Su copia solicita el accesorio actual y lo muestra.

Si no ocurre nada, se puede abrir el registro del juego (véase [Registros del juego](/logs/)) y buscar excepciones del script.

## Recomendaciones y errores frecuentes [#tips-and-common-mistakes]

Conviene leer el contexto de propietario una sola vez en `Start` y condicionar a ese valor el procesamiento de entradas. Se recomienda usar `Reliable` para los envíos, ya que la pérdida de un cambio de apariencia es fácil de notar y reenviarlo cuesta poco. Se comprueba el remitente en cada `MSG_SET_INDEX` y se restringe el índice al intervalo válido antes de usarlo. El atributo `[WasmSerialized]` de `activeIndex` conserva en el juego el accesorio inicial seleccionado en el Inspector. Como `Cycle` lleva `[ExternallyVisible]`, también se puede llamar desde un `CVR Interactable` o desde un botón de la interfaz del prop, aunque la llamada solo surte efecto si procede de quien lo generó.

En la versión actual del juego, el script debe permanecer en el prop, ya que en la raíz del avatar `SetActive` lanza una excepción, la comprobación de propietario nunca se cumple y los mensajes de quien lleva el avatar no llegan a nadie. Activar o desactivar objetos fuera del prop también falla, porque un script de prop solo puede modificar los objetos de su propio prop. Conviene espaciar los envíos (este script solo envía desde `Cycle` o al responder a una solicitud, nunca en cada `Update`) y evitar `Debug.Log` en el código que se ejecuta en cada fotograma.

## Validador de scripts [#validator]

El script se puede pegar en el [Validador de scripts](../../validator.mdx) y seleccionar el contexto Prop. Ninguna de sus llamadas es exclusiva de mundos. Al cambiar al contexto Avatar, el validador señala que `GameObject.SetActive` lanza una excepción, motivo por el que el script está en un prop.

## Ampliaciones del ejemplo [#extending-it]

Para definir atuendos con nombre, se puede reemplazar `int activeIndex` por un número de atuendo asociado a grupos de objetos hijos. Para alternar accesorios con un gesto, se leen `CVRInput.GripLeft` y `CVRInput.GripRight` y se llama a `Cycle` al detectar la combinación elegida. Para asociar un sonido a cada accesorio, se reproduce una sola vez el sonido de un componente `AudioSource` de un objeto hijo desde `Apply`.

## Código fuente completo [#full-source]

El script está diseñado para un prop. También se puede descargar de [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## Páginas relacionadas [#related]

[Ejemplos de avatar](/wasm/examples/avatar/) enumera las llamadas disponibles en los scripts de avatar y la [Guía de scripts para props](/wasm/prop-scripting/) explica las entradas y la propiedad de los props. El [Lanzador de dados](/wasm/examples/prop/dice-roller/) usa el mismo mecanismo de sincronización por solicitud. Las reglas de lectura y escritura de entradas se detallan en [CVR Input](../../api/cvr-input.md) y el modelo de acceso en [Permisos](../../permissions.md).
