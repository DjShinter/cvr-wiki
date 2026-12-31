---
title: "Scripts de WASM para props"
description: "Scripts WASM de props en ChilloutVR: funciones, propiedad, qué pasa si sale quien generó el prop y ejemplos de orientación, clics, rayos y sincronización."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a3f527bf71e1"
---

Un script de prop se ejecuta en todos los clientes que tienen cargado el prop y permiten sus scripts (de forma predeterminada, los de quien lo generó y sus amigos). Tiene acceso a las consultas de física, `Camera.main`, el punto de vista del jugador, `CVRInput` y `Networking`, y puede modificar objetos de su propio prop. La principal dificultad está en el procesamiento de entradas: las lecturas de `UnityEngine.Input` devuelven `0` o `false` sin indicar ningún error, y el juego nunca envía los eventos `OnMouse*` a los scripts. Para apuntar se usa `Camera.main`, con `GetViewPoint()` como alternativa. Los clics se leen mediante `CVRInput.InteractRight` (botón izquierdo del mouse en modo escritorio) y `CVRInput.GripRight` (botón derecho), y la entrada solo se procesa en la copia de quien generó el prop.

Todo lo descrito en esta página se ha comprobado con la versión actual del juego (public-scripting del 31 de diciembre de 2026, ID de compilación 27800895) y el CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86). Los scripts de avatar disponen del mismo conjunto de llamadas que los de props, pero la versión actual del juego no les asigna propietario. Por eso, en un avatar casi todas las llamadas a Unity lanzan una excepción (solo funcionan `Debug.Log*`, `Object.ToString` y `Object.GetHashCode`), y de la API de CVR solo funcionan los métodos de lectura, `Networking` y `WasmUtils.GetOwnerContext` (véase [Permisos](/wasm/permissions/)).

## Propiedad del prop [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` indica en qué cliente se ejecuta cada copia.

| Copia | `GetOwnerContext()` | Operaciones permitidas |
| --- | --- | --- |
| Cliente de quien generó el prop | `CVRScriptOwnerContext.Self` | Todas las operaciones descritas más abajo, además de las llamadas reservadas al propietario, como `Prop.Destroy()`. |
| Cualquier otro cliente | `CVRScriptOwnerContext.Other` | Las mismas lecturas y escrituras en su propia copia del prop. Las llamadas reservadas al propietario lanzan una excepción con el mensaje `requires Self owner context, this script runs as Other`. |

Todas las copias ejecutan `Start`, `Update` y los demás eventos, y cada una puede mover, activar o desactivar los objetos de su propia copia del prop. Esos cambios solo se aplican en el cliente local, salvo que se transmitan mediante la sincronización de props del juego o se envíen con `Networking`. Por ello, solo la copia de quien generó el prop debe leer entradas, modificar el estado compartido y enviar mensajes con autoridad. Las demás copias aplican los cambios que esta les envíe. `Prop.GetCurrentProp().GetSpawner()` devuelve un `Player` que representa a quien generó el prop y con el que las demás copias comparan el remitente de los mensajes.

La propiedad se determina cuando se carga cada copia y permanece fija durante su ejecución. Esto tiene consecuencias cuando se va el jugador que generó el prop.

## Salida del jugador que generó el prop [#when-the-spawner-leaves]

El juego elimina los props de un jugador cuando el servidor se lo indica. Si un prop sigue presente después de que se vaya el jugador que lo generó, las copias restantes siguen ejecutándose como `Other`: ninguna adquiere la propiedad, el código reservado al propietario deja de ejecutarse en todos los clientes y `GetSpawner()` devuelve un jugador que al compararlo resulta igual a `null`. Las copias siguen recibiendo `OnPlayerLeft` con ese jugador, por lo que este evento permite inmovilizar el prop u ocultar los controles que han dejado de funcionar.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## Disponibilidad de la API en props [#what-works-in-a-prop]

Las lecturas incluyen tanto los métodos de lectura de propiedades como los demás métodos de solo lectura. Funcionan en cualquier objeto de la escena salvo los recursos de tipo prefab. Las escrituras incluyen tanto los métodos de escritura de propiedades como los demás métodos de modificación. Solo funcionan en los objetos del propio prop y lanzan una excepción en los demás. Las llamadas exclusivas de mundos se compilan y cargan en un prop, pero no producen efecto alguno: devuelven `0`, `false`, un valor vacío o un objeto distinto de `null` que falla al intentar usarlo por primera vez, sin excepción ni mensaje en el registro. La etiqueta de disponibilidad de cada miembro figura en su página de la [Referencia de tipos](/wasm/api/types/).

| Tipo | Disponible en props | Exclusivo de mundos (sin efecto en props) | No disponible |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Todas las consultas: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. `IgnoreCollision` requiere que ambos colisionadores pertenezcan al prop. Lectura de `gravity` y los demás ajustes | Escritura en `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (el módulo del CCK no los incluye, por lo que el script no compila) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Cada lectura implica una llamada independiente al juego | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, todos los métodos de lectura, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` y las demás conversiones. Los métodos de escritura solo funcionan en cámaras del propio prop | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, búferes de comandos | `CVR.CVRCamera` (véase [Cámaras de CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lectura en cualquier objeto de la escena (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Escritura en los objetos del propio prop (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructores | Valores y objetos auxiliares: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, además de `new PhysicMaterial(...)` y un constructor de texturas, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (se pasa `false` en `createUninitialized`, ya que el juego rechaza las texturas sin inicializar) | `new Material(...)`, `new Mesh()`, todas las demás sobrecargas de `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Devuelven un objeto distinto de `null` que no corresponde a ningún objeto real | |
| `UnityEngine.Rigidbody` | Lectura en cualquier cuerpo de la escena, incluidos `velocity`, `drag` y `angularDrag`, que el juego traduce a `linearVelocity`, `linearDamping` y `angularDamping` de Unity 6. Escritura y llamadas a `AddForce` en los cuerpos del propio prop | | `linearVelocity`, `linearDamping` y los demás nombres de Unity 6 (el módulo del CCK no los incluye, por lo que el script no compila) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` en cualquier componente Animator de la escena. `SetFloat`, `SetBool`, `SetTrigger` en los componentes Animator del propio prop | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, todos los métodos de lectura y métodos de escritura como `volume`, `pitch`, `spatialBlend` y `spread` en las fuentes de audio del propio prop | Escritura en `priority` y `spatialize`. Se pueden leer ambas propiedades | `SetSpatializerFloat` (devuelve `false` en todos los contextos) |
| `UnityEngine.Input` | | Todos los miembros. Devuelven `0`, `false` o una cadena vacía | |
| `CVR.CVRInput` | Todas las lecturas: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Véanse las limitaciones en [Entrada de CVR](/wasm/api/cvr-input/) | Los métodos `Set*` solo modifican la copia local | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` y `SetOriginRotation` lanzan `NotImplementedException` |
| `CVR.AvatarPoint` | Los diez métodos de lectura (véase [API de CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` solo en el cliente de quien generó el prop | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Eventos de Unity | `Start`, `Update`, `FixedUpdate`, activadores, colisiones, `OnInputReady` y eventos de jugadores y props | | El juego nunca envía `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` ni los demás eventos `OnMouse*` (véase [Eventos](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Todos los miembros (véase [Permisos del mundo](world-permissions.md#props-and-avatars)) | |

También funcionan las sobrecargas que reciben un rayo. Están disponibles tanto `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` como las variantes que reciben el origen y la dirección por separado, y cualquier consulta que admite `QueryTriggerInteraction` en Unity también lo admite en WASM y transmite su valor sin modificarlo.

`Player.GetUserId()` no figura en la tabla porque su respuesta depende del mundo. Solo devuelve identificadores de usuario reales si el mundo actual ha recibido permiso para acceder a ellos. En caso contrario, devuelve el identificador compuesto por ceros.

## Orientación del rayo desde la vista del jugador [#aim-from-the-players-view]

`Camera.main` funciona en props y devuelve la cámara principal del juego, que corresponde a la vista del jugador local. El juego la usa para orientar su propio puntero en modo escritorio, donde el vector hacia delante de la cámara pasa por la mira. Como la cámara queda fuera del prop, se pueden leer `transform.position` y `transform.forward`, pero cualquier escritura en ella lanza una excepción.

La alternativa es `LocalPlayer.PlayerObject.GetViewPoint()`, un punto situado en el hueso de la cabeza, en la posición del punto de vista del avatar, por lo que su vector hacia delante gira con ese hueso. Si no hay un avatar humanoide, el punto de vista se sitúa 1,6 m por encima de la raíz del jugador y apunta hacia delante según la orientación de esa raíz, sin inclinación vertical. Cuando la dirección debe coincidir con la mira, se usa `Camera.main`.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## Detección de clics en escritorio y en VR [#read-clicks-on-desktop-and-in-vr]

En modo escritorio, las asignaciones predeterminadas del juego vinculan el botón izquierdo del mouse a Interact y el derecho a Grab. Estas acciones alimentan `CVRInput.InteractRight` y `CVRInput.GripRight`, así como los bits `CVRButton.InteractRight` y `CVRButton.GripRight`. En VR, esos mismos campos reciben los valores del gatillo y del agarre del mando derecho. Todos los scripts, incluidos los de props, reciben valores actualizados de `CVRInput` una vez por fotograma de entrada.

El script debe detectar las pulsaciones comparando el fotograma actual con el anterior. En el módulo actual del CCK, tanto `WasPressedThisFrame` como `WasReleasedThisFrame` devuelven verdadero ante cualquier cambio, por lo que no permiten distinguir una pulsación de una liberación (véase [Entrada de CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` carece de indicadores que señalen si hay un menú abierto o si el usuario está escribiendo. Para ignorar los clics dirigidos a un menú, se añade al prop un `CVRParameterStream` que escriba `IsAnyMenuOpen`, `ChatBoxIsTyping` y `GrippedObjectRight` en un componente Animator, de donde el script puede leerlos con `Animator.GetFloat`. El mismo flujo de parámetros también puede escribir `TriggerRightValue` y `GripRightValue`, que proceden de las mismas entradas que `CVRInput.InteractRight` y `CVRInput.GripRight`. El juego no pone estas entradas a cero mientras hay un menú abierto, por lo que un clic en el menú también se recibe en `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` no tiene efecto en un prop y siempre devuelve `false`.

## Lanzamiento de un rayo desde un prop [#raycasting-from-a-prop]

Este ejemplo reúne las técnicas anteriores. Solo se procesa la entrada en la copia de quien generó el prop, el rayo se orienta desde la vista del jugador y el script comprueba cada impacto antes de recorrer la jerarquía.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Es necesario escribir el nombre completo `UnityEngine.Object`, como en el ejemplo. El proceso de compilación del CCK añade `using System;` y algunos otros espacios de nombres a todos los scripts, por lo que usar solo `Object` resulta ambiguo y la compilación falla.

La comprobación de alcance sirve para tratar casos límite. En la versión actual del juego, todos los objetos que siguen existiendo en la escena, incluidos los jugadores y los objetos del propio juego, indican `ExternalContent` como alcance, por lo que se permite leer su transformación. Un recurso de tipo prefab indica `None` y cualquier lectura lanza una excepción. Si un colisionador se destruye después de obtener el impacto, `GetScopeContext` sigue devolviendo su alcance anterior y la siguiente llamada al colisionador lanza una excepción (el registro indica `NullReferenceException`). La expresión `o == null` es verdadera para un objeto destruido, por eso `Readable` la comprueba primero. La comprobación cuesta una llamada y evita que un impacto sobre un objeto inesperado provoque una excepción mientras se procesa la entrada. Las escrituras siguen exigiendo `Self`, por lo que se comprueba ese bit antes de mover el objeto alcanzado o cambiar su estado de activación.

Algunos creadores de props indican que han encontrado errores de acceso al usar la transformación de un jugador o de un objeto alcanzado por un rayo. La versión actual del juego no produce ese error en las lecturas, por lo que, si aparece, conviene comprobar si la llamada era una escritura. Si el objeto se ha destruido después del impacto, se produce una excepción `NullReferenceException`.

## Sincronización del estado y de jugadores que entran más tarde [#syncing-state-and-late-joiners]

La sincronización de props del juego funciona de forma independiente de la red de scripts y no consume el presupuesto del script. Antes de depender de ella para transmitir los movimientos que realiza el script, conviene comprobarla con dos clientes. Si los demás jugadores necesitan ver dónde está el prop, también se puede enviar la posición con `Networking`.

Cualquier otro dato que determine el script (una selección, una puntuación, un orden) permanece en un solo cliente hasta que se envía con `Networking.SendMessage`. Cada prop generado tiene su propio presupuesto, con una tasa sostenida de 8 KB/s, un límite de ráfaga de 32 KB y una cola de 256 KB, y sus mensajes solo llegan a las copias de ese prop. Los mensajes no se vuelven a enviar: un cliente que carga el prop más tarde no recibe nada de lo enviado anteriormente. Esa copia debe solicitar el estado actual a quien generó el prop desde `Start`, y la copia de quien lo generó debe aceptar las solicitudes y responder al remitente. En [Red](networking.md#late-joiners) hay un ejemplo completo de prop, y el [Lanzador de dados](/wasm/examples/prop/dice-roller/) aplica el mismo patrón en un script más extenso.

## ¿Por qué una llamada no surte efecto ni muestra un error? [#why-a-call-silently-does-nothing]

Las causas más probables se comprueban en este orden.

1. Comprobar si la llamada es exclusiva de mundos, por lo que no produce efecto en un prop (`Input`, los métodos de escritura de `Physics.gravity`, `AudioSource.priority` y `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`), o si el juego no la ofrece en ningún contexto (`AudioSource.SetSpatializerFloat`).
2. Comprobar si el juego nunca envía el evento (`OnMouse*`).
3. Comprobar si el método de escritura tiene como destino un objeto fuera del propio prop. En ese caso se lanza una excepción que se puede consultar en `Player.log`.
4. Comprobar si el mensaje se descartó por los límites de red (`Networking.WillMessageBeDropped` permite saberlo de antemano).
5. Comprobar si el código se ejecuta en una copia donde la comprobación del propietario hace que termine antes de tiempo, o si quien generó el prop se ha ido y ninguna copia conserva la propiedad.

Los fallos que se producen al compilar se tratan en [Solución de problemas](/wasm/troubleshooting/).

## Costo por fotograma [#cost-per-frame]

Un script de prop dispone de 2 a 50 ms por llamada, que se descuentan de una reserva de 500 ms que se repone a un ritmo de 50 ms por segundo (véase [Límites](/wasm/limits/)). Cada acceso a un miembro de Unity implica una llamada al juego, incluidos los métodos de lectura de `RaycastHit`, por lo que conviene leer `hit.point` una sola vez y guardarlo en una variable local. `Physics.OverlapSphere`, `OverlapBox` y `OverlapCapsule` reservan un arreglo nuevo en cada llamada y aquí carecen de variantes NonAlloc, por lo que conviene ejecutarlos con un temporizador en lugar de hacerlo en cada fotograma cuando sea posible. Para obtener muchos impactos por fotograma, funcionan `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` y `CapsuleCastNonAlloc`.

Conviene guardar `Camera.main`, `LocalPlayer.PlayerObject` y el punto de vista para reutilizarlos, pero actualizar esos valores cada uno o dos segundos, ya que la cámara principal puede cambiar al pasar del modo escritorio a VR o viceversa. En [Rendimiento](/wasm/performance/) hay más detalles.

## Pruebas de un script de prop [#testing-a-prop-script]

El modo de pruebas del CCK en el editor ejecuta todos los scripts como propietario: allí `GetOwnerContext()` siempre devuelve `Self`, por lo que el código de las demás copias nunca se ejecuta. Esas partes se prueban en el juego con el prop subido y un segundo cliente con otra cuenta en la misma instancia. Las dos cuentas deben ser amigas, o el filtro Scripts de props de la segunda cuenta debe estar en Show, ya que con el filtro predeterminado los clientes de desconocidos no reciben una copia del script del prop.

1. Generar el prop en el primer cliente y comprobar que la copia del segundo cliente sigue a quien lo generó.
2. Generar el prop antes de que entre el segundo cliente y comprobar que la copia que se carga más tarde solicita el estado y lo recibe.
3. Si el prop contempla la salida de quien lo generó, salir de la instancia con ese jugador mientras el segundo cliente aún tiene cargado el prop.

Conviene registrar `WasmUtils.GetOwnerContext()` en `Start` con una etiqueta para que el archivo `Player.log` de cada cliente indique a qué copia corresponde.

## Temas relacionados [#related]

[Ejemplos de scripts para props](/wasm/examples/prop/) muestra qué patrones funcionan y cuáles conviene evitar, con ejemplos. El [Explorador de enlaces de la API](/wasm/api/bindings-surface/) permite buscar cualquier miembro, [Red](networking.md) describe los mensajes entre copias y [Creación de scripts con ayuda de IA](/wasm/ai-assisted-authoring/) ofrece una introducción técnica para los asistentes de código.
