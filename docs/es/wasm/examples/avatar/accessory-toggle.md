---
title: Visibilidad de los accesorios del avatar
description: "Dos formas de mostrar y ocultar accesorios del avatar en la versión actual del juego, con una opción Toggle en Advanced Settings sin código o con un prop acoplable cuyo script alterna los accesorios y sincroniza todas las copias."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

En la versión actual del juego, un script en el propio avatar no puede mostrar ni ocultar objetos, por lo que el ejemplo recurre a dos métodos. Sin código, se puede usar una opción Toggle de Advanced Settings en el componente `CVR Avatar` para cambiar la visibilidad del accesorio y dejar que el juego la sincronice. Con un script, los accesorios van en un prop que se acopla al avatar y permite a quien lo generó pasar de un accesorio a otro con el botón de esprintar. La selección se envía mediante `Reliable`, y los clientes que cargan su copia del prop más tarde solicitan el estado actual a quien lo generó.

## Limitaciones de los scripts de avatar [#why-the-script-is-not-on-the-avatar]

En la versión actual del juego, cada una de estas tres limitaciones basta por sí sola para impedir que un script del avatar cambie los accesorios.

En primer lugar, como la raíz del avatar carece de contexto de propietario, cualquier miembro que compruebe el acceso lanza `WasmAccessDeniedException`. Esto ocurre con `GameObject.SetActive`, `Renderer.enabled` y `transform`, por lo que el script no puede modificar ni siquiera sus propios objetos hijos.

En segundo lugar, `WasmUtils.GetOwnerContext()` devuelve `None` en todos los clientes, un resultado que no permite distinguir a quien lleva el avatar de quien lo ve. La comparación de `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject` sí permite distinguirlos, ya que ninguna de las dos llamadas comprueba el acceso.

Por último, los mensajes de quien lleva el avatar nunca llegan a las demás copias. Cada VM obtiene su ID de red a partir del nombre del objeto raíz. En los clientes remotos, el avatar está bajo un objeto de jugador que lleva el ID de usuario como nombre, mientras que en el cliente de quien lo lleva está bajo `_PLAYERLOCAL`. Por eso la copia local tiene un ID distinto al de las copias remotas. Los lotes que envía quien lleva el avatar incluyen ese ID, así que los demás clientes los descartan o, si el avatar del propio destinatario tiene un script, el lote llega a ese script. Los jugadores que ven el avatar sí pueden comunicarse entre ellos, porque sus copias comparten el mismo ID.

[Ejemplos de avatar](index.md#current-state-on-402-preview3-wasm44) recoge todas las llamadas que funcionan en un avatar.

## Opción Toggle en Advanced Settings [#without-a-script-advanced-settings-toggle]

Para mostrar y ocultar objetos sin añadir lógica, basta con esta opción, que admite cualquier número de accesorios y no requiere código.

Tras seleccionar la raíz del avatar, se abre el componente `CVR Avatar`, se despliega **Advanced Settings** y se añade una entrada de tipo **Toggle** con un nombre como `Hat`. Si el sombrero debe estar oculto al principio, se deja **Default Value** desactivado. En **Autogeneration Options** se añade el sombrero a **GameObject Targets**. Una vez repetida la configuración para cada accesorio, se pulsa **Create Controller** para que el CCK genere las capas y los parámetros del Animator.

En el juego, la opción se encuentra en Advanced Settings del avatar, en el Quick Menu. Como el juego sincroniza el parámetro, todos ven el mismo estado, incluso quienes entran más tarde. Si solo debe verse un accesorio a la vez, se usa una entrada de tipo **Dropdown** con una opción por accesorio.

## Script en un prop acoplable [#with-a-script-a-wearable-accessory-prop]

Un script permite añadir lógica, por ejemplo, para pasar de un accesorio a otro mediante un botón o un temporizador, o para reaccionar a otros jugadores. En un prop, el contexto de propietario es `Self` en el cliente de quien lo generó y `Other` en el resto. Además, `SetActive` funciona con los objetos hijos del prop en todos los clientes y todas las copias comparten el mismo ID de red.

### Jerarquía del prop en la escena [#scene-setup-prop-hierarchy]

La raíz del prop es un GameObject vacío con un componente `CVR Spawnable` y con los accesorios (sombreros, gafas o una cola) como hijos. Al subir el prop, los accesorios deben estar desactivados, ya que el script activa el que corresponde al índice actual. En la raíz se añade un `CVR Attachment` con **Attachment Type** en Bone y **Bone Type** en Head, o en el hueso al que correspondan los accesorios. También se añade un colisionador y un `CVR Pickup Object` para poder agarrar el prop y soltarlo sobre ese hueso. Por último, se añade el componente `AccessoryToggle` a la raíz y se rellena el arreglo `accessories[]`.

Una vez generado el prop, se agarra y se mantiene junto al hueso para acoplarlo. A partir de ese momento sigue al avatar en todos los clientes.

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

### Detección de la pulsación en el script [#why-the-press-is-detected-by-hand]

En el módulo actual del CCK, tanto `WasPressedThisFrame` como `WasReleasedThisFrame` devuelven verdadero cuando cambia el estado del botón, tanto al pulsarlo como al soltarlo. Así, un solo toque haría avanzar dos veces la selección. Para evitarlo, el script guarda en `_wasDown` el estado del fotograma anterior y solo actúa en el fotograma en que se pulsa el botón. El comportamiento se detalla en [Limitaciones de CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Lectura de la entrada en el cliente que generó el prop [#why-only-the-spawner-reads-input]

En cada VM, `CVRInput` contiene la entrada del jugador local. Si otro jugador pulsa el botón de esprintar, la pulsación se registra en su propia copia. `Update` termina de inmediato si el contexto de propietario no es `Self`. Como solo el cliente de quien generó el prop tiene ese contexto, solo esa persona puede controlar los accesorios.

### Verificación del remitente [#why-verify-the-sender]

Aunque cualquier cliente puede enviar `MSG_SET_INDEX`, cada copia solo acepta el mensaje si procede del jugador que devuelve `Prop.GetCurrentProp().GetSpawner()`. Así se impide que otros jugadores cambien los accesorios.

### Solicitud de estado desde las copias remotas [#why-viewers-ask-for-the-state]

Si un jugador entra después del último envío, su cliente carga el prop sin haber recibido ese mensaje. Para sincronizarse sin tener que adivinar cuándo estará lista la copia, esta envía `MSG_REQUEST` desde `Start` a quien generó el prop, que responde solo a ese jugador. Como la solicitud parte de la propia VM del jugador que acaba de entrar, cuando llega al destinatario la VM de origen ya puede recibir la respuesta.

## Recomendaciones y errores frecuentes [#tips-and-common-mistakes]

Basta con leer el contexto de propietario una vez en `Start` y usar ese valor para decidir si se procesa la entrada. Conviene usar `Reliable`, ya que un cambio de accesorio perdido se nota enseguida y cuesta poco reenviarlo. Para cada `MSG_SET_INDEX`, se comprueba el remitente y se ajusta el índice al intervalo válido antes de usarlo. El atributo `[WasmSerialized]` de `activeIndex` conserva durante la ejecución el accesorio inicial elegido en el Inspector. Como `Cycle` lleva `[ExternallyVisible]`, también se puede llamar desde un `CVR Interactable` o desde un botón de la interfaz del prop, aunque solo surte efecto la llamada de quien lo generó.

En la versión actual del juego, el script debe permanecer en el prop, ya que en la raíz del avatar `SetActive` lanza una excepción, la comprobación del contexto de propietario siempre falla y se descartan los mensajes de quien lleva el avatar. La comprobación de alcance también impide activar o desactivar objetos fuera del prop. Conviene limitar la frecuencia de envío. El script solo envía mensajes desde `Cycle` y al responder a una solicitud, nunca en cada `Update`. También conviene evitar `Debug.Log` en el código que se ejecuta con frecuencia, ya que cada mensaje requiere una llamada al anfitrión.

## Validador de scripts [#validator]

El script se puede pegar en el [Validador de scripts](../../validator.mdx) con el contexto **Prop**, ya que no usa ninguna API exclusiva de mundos. Al cambiar a **Avatar**, el validador indica que `GameObject.SetActive` lanza una excepción, de ahí que el script se ejecute en un prop.

## Ampliaciones del ejemplo [#extending-it]

Para definir atuendos con nombre, se puede sustituir `int activeIndex` por un número de atuendo asociado a un grupo de objetos hijos. Para cambiar de accesorio con un gesto, se leen `CVRInput.GripLeft` y `CVRInput.GripRight` y se llama a `Cycle` cuando se detecta la combinación elegida. Para asociar un sonido a cada accesorio, se usa un `AudioSource` en un objeto hijo y se reproduce el sonido una sola vez en `Apply`.

## Código fuente completo [#full-source]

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

[Ejemplos de avatar](/wasm/examples/avatar/) reúne las llamadas disponibles actualmente para los scripts de avatar, mientras que la [Guía de scripts para props](/wasm/prop-scripting/) explica cómo se gestionan la entrada y la propiedad de los props. El [Lanzador de dados](/wasm/examples/prop/dice-roller/) usa el mismo mecanismo de sincronización por solicitud. Las reglas de lectura y escritura de la entrada están en [CVR Input](../../api/cvr-input.md), y el modelo de acceso se describe en [Permisos](../../permissions.md).
