---
title: "Avatar: Mostrar y ocultar accesorios"
description: "Dos formas de mostrar y ocultar accesorios del avatar en la versión actual del juego: una opción de tipo Toggle en Advanced Settings o un objeto generable con un script que alterna entre los accesorios y mantiene todas las copias sincronizadas."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

En la versión actual del juego, un script que se ejecuta en el propio avatar no puede mostrar ni ocultar objetos. Este ejemplo usa dos métodos que sí funcionan. Si no quieres escribir código, agrega una opción de tipo Toggle en Advanced Settings del componente `CVR Avatar`. La opción muestra u oculta el accesorio y el juego se encarga de sincronizarlo. Si necesitas un script, coloca los accesorios en un objeto generable que se acople al avatar. Quien lo generó pasa de un accesorio a otro con el botón de esprintar, la elección se envía por `Reliable` y, si a otro jugador se le carga la copia más tarde, su cliente pide el estado actual a quien generó el objeto.

## Por qué el script va fuera del avatar

En la versión actual del juego hay tres motivos por los que un script del avatar no puede alternar los accesorios. Cualquiera de ellos bastaría para impedirlo.

Primero, la raíz del avatar carece de contexto de propietario. Por eso, cada miembro que hace una comprobación de acceso lanza `WasmAccessDeniedException`. Esto incluye `GameObject.SetActive`, `Renderer.enabled` y `transform`, así que el script no puede modificar ni sus propios objetos hijos.

Segundo, `WasmUtils.GetOwnerContext()` devuelve `None` en todos los clientes y, por tanto, no sirve para distinguir a quien lleva el avatar de quien lo ve. Puedes comparar `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject`, porque ninguna de esas llamadas hace una comprobación de acceso.

Tercero, los mensajes de quien lleva el avatar nunca llegan a las demás copias. Cada VM obtiene un ID de red a partir del nombre de su objeto raíz. En los demás clientes, tu avatar cuelga de un objeto de jugador que lleva tu ID de usuario como nombre. En tu cliente cuelga de `_PLAYERLOCAL`, así que tu copia acaba con un ID distinto al de las demás. Los lotes de mensajes que envía quien lleva el avatar incluyen ese ID. Los demás clientes los descartan, o bien los recibe un script del avatar del propio destinatario si tiene alguno. Los demás jugadores sí pueden enviarse mensajes entre ellos porque sus copias comparten un ID.

En [Ejemplos de avatar](index.md#current-state-on-402-preview3-wasm44) se enumeran las llamadas que funcionan en un avatar.

## Sin script, con una opción Toggle en Advanced Settings

Usa esta opción si solo quieres mostrar y ocultar objetos. Sirve para cualquier cantidad de accesorios y no requiere código.

Selecciona la raíz del avatar y abre el componente `CVR Avatar`. Despliega **Advanced Settings** y agrega una entrada de tipo **Toggle**. Dale un nombre como `Hat` y deja **Default Value** desactivado si quieres que el sombrero empiece oculto. En **Autogeneration Options**, agrega el sombrero a **GameObject Targets**. Repite el proceso para cada accesorio y pulsa **Create Controller** para que el CCK genere las capas y los parámetros del Animator.

En el juego, la opción aparece en Advanced Settings del avatar en el Quick Menu. El juego sincroniza el parámetro para que todos vean el mismo estado, incluso quienes entren más tarde. Si quieres que solo se vea un accesorio a la vez, usa una entrada de tipo **Dropdown** con una opción por accesorio.

## Con un script en un objeto generable acoplable

Usa un script si quieres añadir lógica, por ejemplo, para pasar de un accesorio a otro con un botón o un temporizador, o para reaccionar a otros jugadores. En un objeto generable, el contexto de propietario es `Self` en el cliente de quien lo generó y `Other` en los demás. `SetActive` funciona con los hijos del objeto en todos los clientes y todas sus copias comparten un ID de red.

### Configuración de la escena (jerarquía del objeto generable)

Crea una raíz vacía con un componente `CVR Spawnable` y coloca los accesorios (sombreros, gafas, una cola) como hijos. Déjalos desactivados al subir el objeto. El script activa el que corresponda al índice actual. Agrega un `CVR Attachment` a la raíz, pon **Attachment Type** en Bone y **Bone Type** en Head (o en el hueso correspondiente). Agrega un colisionador y un `CVR Pickup Object` para poder agarrar el objeto y soltarlo sobre el hueso. Agrega el componente `AccessoryToggle` a la raíz y rellena el arreglo `accessories[]`.

Una vez generado el objeto, agárralo y mantenlo junto al hueso para acoplarlo. A partir de ese momento seguirá a tu avatar en todos los clientes.

### Fragmentos del código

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

### Por qué el script detecta la pulsación por su cuenta

En el módulo actual del CCK, tanto `WasPressedThisFrame` como `WasReleasedThisFrame` devuelven verdadero cada vez que cambia el estado del botón, al pulsarlo y al soltarlo. Por eso una sola pulsación haría avanzar dos veces la selección. El script guarda el estado del fotograma anterior en `_wasDown` y solo actúa en el fotograma en que se pulsa el botón. Consulta [Limitaciones de CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) para más detalles.

### Por qué solo se lee la entrada de quien generó el objeto

En cada VM, `CVRInput` contiene la entrada del usuario de ese cliente. Si otro jugador pulsa el botón de esprintar, su copia recibe esa pulsación. `Update` termina de inmediato si el contexto de propietario no es `Self`. Como solo el cliente de quien generó el objeto tiene ese contexto, solo tú puedes controlar tus accesorios.

### Por qué se verifica el remitente

Cualquier cliente puede enviar `MSG_SET_INDEX`. Cada copia solo lo acepta de `Prop.GetCurrentProp().GetSpawner()`, así que otros jugadores no pueden cambiar tus accesorios.

### Por qué los demás clientes solicitan el estado

Si otro jugador entra después de tu último envío, su cliente carga el objeto sin haber recibido el estado. Su copia envía `MSG_REQUEST` a quien generó el objeto desde `Start`, y este responde solo a ese jugador. La solicitud sale de la propia VM de quien se acaba de incorporar, así que esta ya está lista para recibir la respuesta.

## Consejos y errores comunes

Lee el contexto de propietario una vez en `Start` y úsalo para decidir si procesas la entrada. Envía los mensajes con `Reliable`: si se pierde un cambio de accesorio, se nota enseguida y reenviarlo cuesta poco. Comprueba el remitente de cada `MSG_SET_INDEX` y limita el índice al intervalo válido antes de usarlo. El atributo `[WasmSerialized]` de `activeIndex` hace que el accesorio inicial que elijas en el Inspector se conserve al ejecutar el script. Como `Cycle` tiene el atributo `[ExternallyVisible]`, un `CVR Interactable` o un botón de la interfaz del objeto también pueden llamarlo, aunque solo surte efecto la llamada de quien lo generó.

En la versión actual del juego, deja este script en el objeto generable. En la raíz del avatar, `SetActive` lanza una excepción, la comprobación de propietario nunca se cumple y los mensajes de quien lleva el avatar se descartan. Tampoco puedes activar ni desactivar objetos externos al objeto generable porque la comprobación de alcance los rechaza. Envía mensajes solo cuando haga falta. Este script envía desde `Cycle` y al responder a una solicitud, nunca en cada `Update`. Evita `Debug.Log` en el código que se ejecuta con frecuencia, porque cada registro supone una llamada al anfitrión.

## Validador de scripts

Pega el script en el [Validador de scripts](../../validator.mdx) y selecciona el contexto **Prop**. El script no usa ninguna llamada exclusiva de los mundos. Si cambias al contexto **Avatar**, el validador indica que `GameObject.SetActive` lanza una excepción. Por eso el script va en un objeto generable.

## Cómo ampliar el ejemplo

Si quieres definir atuendos con nombre, sustituye `int activeIndex` por un número de atuendo que corresponda a un grupo de objetos hijos. Para cambiar de accesorio con un gesto, lee `CVRInput.GripLeft` y `CVRInput.GripRight` y llama a `Cycle` cuando se produzca la combinación que elijas. Para reproducir un sonido por accesorio, usa un `AudioSource` hijo para reproducirlo una sola vez en `Apply`.

## Código fuente completo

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

## Páginas relacionadas

En [Ejemplos de avatar](/wasm/examples/avatar/) se enumeran las llamadas disponibles para los scripts de avatar. La [Guía de scripts para objetos generables](/wasm/prop-scripting/) explica cómo funcionan la entrada y la propiedad de estos objetos. El [Lanzador de dados](/wasm/examples/prop/dice-roller/) se sincroniza mediante el mismo sistema de solicitudes. Consulta [CVR Input](../../api/cvr-input.md) para las reglas de lectura y escritura de entradas y [Permisos](../../permissions.md) para el modelo de acceso.
