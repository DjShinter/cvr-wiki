---
title: "Scripts de WASM para props"
description: "Disponibilidad de las llamadas en los props de CVR y ejemplos de detección de clics, lanzamiento de rayos desde la vista del jugador, acciones reservadas al propietario y sincronización de estado."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

Las consultas de física, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` y `Networking` están disponibles para los scripts a través del enlazador de props. El problema más habitual es la lectura de los controles, porque `UnityEngine.Input` devuelve `0` o `false` sin indicar ningún error y el juego nunca envía los eventos `OnMouse*` a los scripts. Para apuntar se usa `Camera.main` y, si la cámara no está disponible, se recurre a `GetViewPoint()`. Los clics se leen mediante `CVRInput.InteractRight` (botón izquierdo del mouse en modo escritorio) y `CVRInput.GripRight` (botón derecho), y la entrada solo se procesa si se cumple `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

El contenido de esta página se verificó con la versión actual del juego (public-scripting del 8 de diciembre de 2026, ID de compilación 27217775, correspondiente a la versión estable 2026.4.0 con soporte para scripts) y con el CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86). Los scripts de avatar usan el mismo enlazador, de modo que las funciones exclusivas de mundos tampoco están disponibles en avatares. Aun así, en avatares apenas funciona lo que la tabla indica como disponible para props. En esta versión del juego, los scripts de avatar carecen de contexto de propietario y cualquier miembro que comprueba el acceso lanza una excepción. Esto afecta a todos los miembros de Unity salvo a `Debug.Log*`, `Object.ToString` y `Object.GetHashCode`. En cuanto a la API de CVR, solo funcionan los métodos de lectura que omiten esa comprobación, `Networking` y `WasmUtils.GetOwnerContext`. La nota sobre el contexto de propietario en avatares figura en [Permisos](/wasm/permissions/).

## Resultados y errores de las llamadas [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` registra los enlaces de la API disponibles para props. Antes de iniciar el módulo, `WasmScripting.WasmVM` proporciona una implementación vacía para cada importación que el enlazador de props deja sin definir. Según el tipo de retorno, esa implementación devuelve `0`, `false`, un vector cero, una cadena vacía o, si la llamada devuelve un objeto, el identificador sin procesar `0`. Como el módulo solo interpreta el identificador `-1` como `null`, el supuesto objeto devuelto es distinto de `null`, pero el primer intento de usarlo falla. La implementación vacía no lanza ninguna excepción ni escribe en el registro, por lo que al invocar desde un prop una función exclusiva de mundos puede parecer que la llamada no ha hecho nada.

Si el miembro está enlazado y la comprobación de acceso deniega la llamada, el script recibe una excepción `WasmAccessDeniedException` y el anfitrión registra el error en `Player.log` ([Errores de compilación y depuración](/wasm/errors-and-debugging/)).

## Disponibilidad de la API en props [#capability-matrix-for-props]

La tabla agrupa como lecturas tanto los métodos que leen propiedades como los demás métodos de solo lectura. Estas operaciones admiten cualquier objeto de la escena, salvo los recursos de prefab, siempre que el alcance sea `Self` o `ExternalContent`. Las escrituras incluyen tanto los métodos que asignan valores a propiedades como los demás métodos de modificación, y solo admiten objetos del prop al que pertenece el script (alcance `Self`). La etiqueta de disponibilidad de cada miembro figura en su página de la [Referencia de tipos](/wasm/api/types/).

| Tipo | Disponible en props | Exclusivo de mundos (implementación vacía en props) | Sin enlace en ningún contexto |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Todas las consultas (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision` requiere que ambos colisionadores pertenezcan al prop del script. Se pueden leer `gravity` y los demás ajustes | Escritura en `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (el módulo del CCK no los incluye, por lo que el script no compila si los usa) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Leer cualquiera de estos valores supone una llamada al anfitrión | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, todos los métodos de lectura, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` y las demás conversiones. Solo se puede escribir en una cámara si está dentro del prop del script | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, búferes de comandos | `CVR.CVRCamera` ([Cámaras de CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lectura en cualquier objeto de la escena (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`) y escritura en los objetos del prop del script (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructores | Constructores de valores y objetos auxiliares (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`), además de `new PhysicMaterial(...)` y la sobrecarga de ocho argumentos de `new Texture2D(...)`, que el juego enlaza mediante las importaciones de compatibilidad con Unity 2022 | `new Material(...)`, `new Mesh()`, todas las demás sobrecargas de `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. El constructor con implementación vacía devuelve un objeto con identificador `0`, que no es nulo aunque no corresponda a un objeto real | |
| `UnityEngine.Rigidbody` | Lectura en cualquier cuerpo de la escena, incluidos `velocity`, `drag` y `angularDrag`, que el juego traduce a `linearVelocity`, `linearDamping` y `angularDamping` de Unity 6. La escritura y las llamadas a `AddForce` se limitan a los cuerpos del prop del script | | `linearVelocity`, `linearDamping` y los demás nombres de Unity 6 (el módulo del CCK no los incluye, por lo que el script no compila si los usa) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` en cualquier componente Animator de la escena. `SetFloat`, `SetBool`, `SetTrigger` se limitan a los componentes Animator del prop del script | | |
| `UnityEngine.Input` | | Todos los miembros, que en un prop devuelven `0`, `false` o una cadena vacía | |
| `CVR.CVRInput` | Todas las lecturas (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Las limitaciones se detallan en [Entrada de CVR](/wasm/api/cvr-input/) | Los métodos `Set*` solo modifican la copia local al script | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | Aunque `SetOriginPosition` y `SetOriginRotation` están enlazados, ambos lanzan `NotImplementedException` |
| `CVR.AvatarPoint` | Los diez métodos de lectura descritos en [Funciones del anfitrión de CVR](/wasm/api/cvr-bindings/#avatarpoint) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` se limita al cliente del jugador que generó el prop | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Eventos de Unity | `Start`, `Update`, `FixedUpdate`, eventos de activación y de colisión, `OnInputReady` y eventos de jugadores y props | | El juego no envía en ningún caso `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` ni ningún otro evento `OnMouse*` ([Eventos](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Todos los miembros | |

El script puede usar tanto la sobrecarga que recibe un rayo, `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, como las que reciben el origen y la dirección por separado. `Ray` y `RaycastHit` son estructuras simples que se copian a través de la memoria lineal. Si una consulta admite `QueryTriggerInteraction` en Unity, también lo admite en WASM y transmite su valor sin modificarlo.

## Orientación del rayo desde la vista del jugador [#aim-from-the-players-view]

`Camera.main` está disponible para los props y devuelve la cámara principal del juego, que muestra la vista del jugador local. En modo escritorio, el juego usa `Camera.main` para orientar su propio puntero (`ABI_RC.Core.InteractionSystem.ControllerRay`), ya que el vector hacia delante de la cámara pasa por la mira. Como la cámara queda fuera del prop, tiene alcance `ExternalContent`. Se pueden leer `transform.position` y `transform.forward`, pero cualquier intento de escribir en la cámara lanza una excepción.

Si la cámara no está disponible, la alternativa es `LocalPlayer.PlayerObject.GetViewPoint()`, que devuelve una transformación situada en el punto de vista del avatar. Como es hija del hueso de la cabeza, su dirección hacia delante gira con él. No está confirmado que la inclinación vertical de ese hueso reproduzca exactamente la de la cámara en modo escritorio, ya que depende del avatar y de la cinemática inversa. Si no hay un avatar humanoide, el punto de vista se sitúa 1,6 m por encima de la raíz del jugador y apunta hacia delante según la orientación de esa raíz, sin inclinación vertical. Cuando la dirección debe coincidir con la mira, se usa `Camera.main`.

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

En modo escritorio, la configuración predeterminada asigna el botón izquierdo del mouse a Interact y el derecho a Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, mediante las acciones de `DesktopControls`). A partir de esas acciones se actualizan tanto `CVRInput.InteractRight` y `CVRInput.GripRight` como los bits `CVRButton.InteractRight` y `CVRButton.GripRight`. En VR, esos mismos campos toman sus valores del gatillo y del agarre del mando derecho. El juego escribe `CVRInput` en cada VM, incluidas las de los props, una vez por fotograma de entrada.

Para detectar una pulsación, el script debe comparar el estado del botón en el fotograma actual con el del anterior, ya que, en el módulo actual del CCK, `WasPressedThisFrame` y `WasReleasedThisFrame` devuelven verdadero ante cualquier cambio y no distinguen entre pulsar y soltar el botón. Esta limitación se detalla en [Entrada de CVR](/wasm/api/cvr-input/#caveats-in-module-0086).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` carece de indicadores que señalen si hay un menú abierto o si el usuario está escribiendo. Para que el script ignore los clics dirigidos a un menú, se añade al prop un `CVRParameterStream` que escriba `IsAnyMenuOpen`, `ChatBoxIsTyping` y `GrippedObjectRight` en un componente Animator, de donde el script puede leerlos mediante `Animator.GetFloat`. El mismo flujo de parámetros también puede escribir `TriggerRightValue` y `GripRightValue`, cuyos valores proceden de los mismos campos del gestor de entradas que `CVRInput.InteractRight` y `CVRInput.GripRight`. Queda por confirmar si el propio juego ya pone estas entradas a cero mientras un menú tiene el foco.

En un prop, `UnityEngine.Input.GetMouseButton` carece de efecto. Como el enlazador de props no incluye ningún miembro de `Input`, la llamada siempre devuelve `false`.

## Lanzamiento de un rayo desde un prop [#raycasting-from-a-prop]

El ejemplo reúne las técnicas anteriores. La entrada solo se procesa en el cliente del jugador que generó el prop, donde el script lanza el rayo desde la vista de ese jugador y comprueba cada impacto antes de recorrer la jerarquía.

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

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

La comprobación de alcance permite tratar los casos límite. En la versión actual del juego, todos los objetos que siguen existiendo en la escena, incluidos los jugadores y los objetos del propio juego con la etiqueta `ABI_INTERNAL_OBJECT`, reciben el alcance `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), que permite leer sus transformaciones. En cambio, cualquier lectura rechaza una referencia con alcance `None`, como la de un recurso de prefab. Si un colisionador se destruye después del impacto, la siguiente llamada que intente usarlo lanza `WasmInvalidHandleException` y `GetScopeContext` devuelve `None` para ese colisionador. Comprobar el alcance supone una llamada al anfitrión y evita que un impacto inesperado provoque una excepción mientras se procesa la entrada. Como las escrituras siguen exigiendo el alcance `Self`, el script debe comprobar ese bit antes de mover el objeto alcanzado o cambiar su estado de activación.

La enumeración de alcances del juego también declara `GameInternal` (valor 4), aunque el código de la versión actual nunca lo asigna y la copia de la enumeración que incluye el módulo del CCK deja ese valor sin nombre. Algunos creadores de props han observado errores de acceso al usar la transformación de un jugador o de un objeto del juego alcanzado por un rayo. Como en la versión actual las lecturas no provocan ese error, si se produce conviene comprobar si la llamada intentaba escribir o si el objeto ya se había destruido.

## Acciones reservadas al propietario del prop [#owner-only-logic]

El script se ejecuta en todos los clientes que tienen cargado el prop. `WasmUtils.GetOwnerContext()` devuelve `CVRScriptOwnerContext.Self` en el cliente del jugador que lo generó y `Other` en los demás, de modo que el script solo debe leer la entrada, mover el prop y enviar mensajes con autoridad si el valor es `Self`. El propio juego rechaza `Prop.Destroy()` en los clientes con `Other`. La lista completa de comprobaciones figura en [Permisos](/wasm/permissions/).

## Sincronización del estado para quienes se incorporan más tarde [#syncing-state-and-late-joiners]

El juego sincroniza los props al margen de la red de scripts, por lo que esa sincronización no consume el presupuesto del script. El código no permite confirmar si detecta los movimientos de la raíz cuando solo el script la mueve. Algunos creadores indican que funciona si el prop también ejecuta un `CVRParameterStream` en el cliente del jugador que lo generó, así que conviene comprobarlo en una instancia antes de depender de ese comportamiento.

Cualquier otra decisión del script, como una selección, una puntuación o un orden, permanece en el cliente hasta que se transmite mediante `Networking.SendMessage`. Cada VM de un prop tiene su propio presupuesto, con una tasa sostenida de 8 KB/s, un límite de ráfaga de 32 KB y una cola de 256 KB. Como el anfitrión no guarda un historial de mensajes, un cliente que carga el prop más tarde no recibe lo que se envió antes. Esa copia debe solicitar el estado actual al jugador que lo generó desde `Start`, como en el [ejemplo del dado](/wasm/examples/prop/dice-roller/). En [Red](/wasm/networking/#props) se detallan los límites y las condiciones en las que se descartan mensajes sin aviso.

## ¿Por qué una llamada no surte efecto ni muestra un error? [#why-a-call-silently-does-nothing]

Las causas más probables se comprueban en este orden.

1. Comprobar si la llamada es exclusiva de mundos, en cuyo caso el enlazador de props le asigna una implementación vacía (`Input`, escritura en `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Comprobar si el código espera un evento que el juego nunca envía (`OnMouse*`).
3. Comprobar si el método de escritura apunta a un objeto fuera del prop del script. En ese caso se lanza una excepción que puede verse en `Player.log`.
4. Comprobar si el mensaje se descartó al superar el presupuesto de envío. `Networking.WillMessageBeDropped` permite saberlo antes de enviarlo.
5. Comprobar si el código se ejecuta en la copia del prop de otro jugador, donde la comprobación de propietario hace que termine antes de procesar la entrada.

Los fallos que se producen al compilar se tratan en [Solución de problemas](/wasm/troubleshooting/).

## Costo por fotograma [#cost-per-frame]

La VM de un prop dispone de 2 a 50 ms por llamada, que se descuentan de una reserva de 500 ms que se repone a un ritmo de 50 ms por segundo ([Límites](/wasm/limits/)). Acceder a cualquier miembro de Unity implica una llamada al anfitrión, incluso en el caso de los métodos de lectura de `RaycastHit`, por lo que conviene leer `hit.point` una sola vez y guardar el valor en una variable local. `Physics.OverlapSphere`, `OverlapBox` y `OverlapCapsule` reservan un arreglo nuevo en cada llamada. Como las consultas de solapamiento carecen de variantes NonAlloc, conviene usar un temporizador siempre que sea posible espaciar las llamadas. Para obtener muchos impactos por fotograma están enlazados `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` y `CapsuleCastNonAlloc`.

Conviene guardar `Camera.main`, `LocalPlayer.PlayerObject` y el punto de vista para reutilizarlos, y actualizar esos valores cada uno o dos segundos, ya que la cámara principal puede cambiar al pasar del modo escritorio a VR o viceversa. El modelo completo de costos se describe en [Rendimiento](/wasm/performance/).

## Temas relacionados [#related]

[Ejemplos de scripts para props](/wasm/examples/prop/) muestra qué patrones funcionan en este contexto y cuáles conviene evitar. El [Explorador de enlaces de la API](/wasm/api/bindings-surface/) permite buscar cualquier miembro, y [Creación de scripts con ayuda de IA](/wasm/ai-assisted-authoring/) ofrece una introducción técnica para los asistentes de código.
