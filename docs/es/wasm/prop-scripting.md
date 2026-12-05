---
title: "Guía de scripts para objetos generables"
description: "Qué llamadas admite un script de WASM para objetos generables de CVR y cómo apuntar desde la vista del jugador, detectar clics, lanzar rayos, limitar acciones al propietario y sincronizar el estado."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Los scripts de objetos generables usan el enlazador de objetos generables, que da acceso a consultas de física, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` y `Networking`. El punto que más suele dar problemas es la entrada. Las lecturas de `UnityEngine.Input` devuelven `0` o `false` sin dar error, y el juego nunca envía los eventos `OnMouse*` a los scripts. Apunta desde `Camera.main` y recurre a `GetViewPoint()` si no hay cámara. Lee los clics mediante `CVRInput.InteractRight` (botón izquierdo del mouse en escritorio) y `CVRInput.GripRight` (botón derecho). Procesa la entrada solo si se cumple `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Todo lo que se describe en esta página se comprobó en la versión actual del juego (public-scripting del 2026-11-28, ID de compilación 27001621) y con CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86). Los scripts de avatar usan el mismo enlazador, así que la columna de funciones exclusivas de mundos también se aplica a los avatares. En un avatar apenas funciona lo que figura en la columna de funciones compatibles. En la versión actual del juego, los scripts de avatar carecen de contexto de propietario, por lo que cualquier miembro que compruebe el acceso lanza una excepción. Esto abarca todos los miembros de Unity salvo `Debug.Log*`, `Object.ToString` y `Object.GetHashCode`. En los avatares solo funcionan los métodos de lectura de CVR sin comprobación de acceso, `Networking` y `WasmUtils.GetOwnerContext` (consulta la nota sobre el propietario de los avatares en [Permisos](/wasm/permissions/)).

## Qué significa que una llamada no haga nada

`WasmScripting.BindingManager.BindProp` registra los enlaces disponibles para objetos generables. Antes de iniciar el módulo, `WasmScripting.WasmVM` asigna a cada importación que el enlazador deja sin definir una implementación vacía. Devuelve un resultado puesto a cero que puede ser `0`, `false`, un vector cero, una cadena vacía o el identificador sin procesar `0` en las llamadas que devuelven un objeto. El módulo solo interpreta el identificador `-1` como `null`, así que el objeto que devuelve una implementación vacía es distinto de `null` y falla en cuanto intentas usarlo. La implementación vacía no lanza excepciones ni escribe en el registro. Por eso una llamada exclusiva de mundos parece no hacer nada en un objeto generable.

Si el miembro está enlazado pero la comprobación de acceso rechaza la llamada, se lanza `WasmAccessDeniedException` en tu script y el anfitrión escribe el error en `Player.log` (consulta [Errores de compilación y depuración](/wasm/errors-and-debugging/)).

## Funciones disponibles en objetos generables

En la tabla, las lecturas abarcan los métodos de lectura de propiedades y los demás métodos de solo lectura. Admiten cualquier objeto de la escena salvo los recursos de prefab (alcance `Self` o `ExternalContent`). Las escrituras abarcan los métodos de escritura de propiedades y los de modificación. Solo admiten objetos dentro de tu propio objeto generable (alcance `Self`). Para consultar los miembros con su propia etiqueta de disponibilidad, revisa la página correspondiente en la [Referencia de tipos](/wasm/api/types/).

| Tipo | Funciona en un objeto generable | Exclusivo de mundos (implementación vacía en objetos generables) | Sin enlace en ningún contexto |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Todas las consultas (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision` requiere que ambos colisionadores estén dentro de tu objeto generable. Puedes leer `gravity` y los demás ajustes | Asignar un valor a `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (faltan en el módulo del CCK, así que el script no compila) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Cada lectura es una llamada al anfitrión | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, todos los métodos de lectura, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` y las demás conversiones. Solo puedes escribir en una cámara que esté dentro de tu objeto generable | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, búferes de comandos | `CVR.CVRCamera` (consulta [Cámaras de CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Lecturas en cualquier objeto de la escena (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Escrituras dentro de tu objeto generable (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Constructores | Valores y objetos auxiliares (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`) | `new Material(...)`, `new Mesh()`, todas las variantes de `new Texture2D(...)`, `new PhysicMaterial(...)` (ya no tiene enlace en ningún contexto), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Un constructor con implementación vacía devuelve un objeto con identificador `0`. Ese valor no es nulo, pero tampoco apunta a un objeto real | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` en cualquier Animator de la escena. `SetFloat`, `SetBool`, `SetTrigger` en los Animator de tu objeto generable | | |
| `UnityEngine.Input` | | Todos los miembros. Devuelven `0`, `false` o una cadena vacía | |
| `CVR.CVRInput` | Todas las lecturas (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Consulta las limitaciones en [Entrada de CVR](/wasm/api/cvr-input/) | Los métodos `Set*` solo modifican tu propia copia | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` y `SetOriginRotation` están enlazados, pero lanzan `NotImplementedException` |
| `CVR.AvatarPoint` | Los diez métodos de lectura (consulta [Funciones del anfitrión de CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` solo funciona en el cliente de quien lo generó | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Eventos de Unity | `Start`, `Update`, `FixedUpdate`, eventos de activación y colisión, `OnInputReady`, eventos de jugadores y objetos generables | | El juego nunca envía `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` ni los demás eventos `OnMouse*` (consulta [Eventos](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Todos los miembros | |

También funcionan las sobrecargas que reciben un rayo. Están disponibles tanto `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` como las variantes que reciben el origen y la dirección. `Ray` y `RaycastHit` son estructuras simples que se copian a través de la memoria lineal. Cada consulta que admite `QueryTriggerInteraction` en Unity también lo admite aquí y lo pasa sin cambios.

## Apunta desde la vista del jugador

`Camera.main` está enlazado para objetos generables y devuelve la cámara principal del juego, que muestra la vista del jugador local. El juego apunta su propio puntero de escritorio con `Camera.main` (`ABI_RC.Core.InteractionSystem.ControllerRay`). En escritorio, el vector hacia delante de la cámara pasa por la mira. Como la cámara está fuera de tu objeto generable, su alcance es `ExternalContent`. Puedes leer `transform.position` y `transform.forward`, pero cualquier escritura en la cámara lanza una excepción.

Si no hay cámara, usa `LocalPlayer.PlayerObject.GetViewPoint()`. Devuelve una transformación hija del hueso de la cabeza del avatar, situada en su punto de vista. Su vector hacia delante gira con ese hueso. Que la inclinación vertical del hueso coincida exactamente con la de la cámara en escritorio depende del avatar y de la cinemática inversa, y queda por confirmar. Si el avatar no es humanoide, el punto de vista se sitúa 1,6 m por encima de la raíz del jugador y apunta hacia delante según la orientación de esa raíz, sin inclinación vertical. Cuando necesites apuntar justo donde marca la mira, usa `Camera.main`.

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

## Detecta clics en escritorio y en VR

En escritorio, los controles predeterminados del juego asignan el botón izquierdo del mouse a Interact y el derecho a Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, con las acciones de `DesktopControls`). Esas acciones alimentan `CVRInput.InteractRight` y `CVRInput.GripRight`, junto con los bits `CVRButton.InteractRight` y `CVRButton.GripRight`. En VR, esos mismos campos reciben la entrada del gatillo y del agarre del mando derecho. El juego escribe `CVRInput` en todas las VM, incluidas las de objetos generables, una vez por fotograma de entrada.

Detecta las pulsaciones comparando el fotograma actual con el anterior. En el módulo actual del CCK, tanto `WasPressedThisFrame` como `WasReleasedThisFrame` devuelven verdadero ante cualquier cambio, así que no distinguen si pulsaste o soltaste el botón (consulta [Entrada de CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` no tiene ningún indicador para saber si hay un menú abierto o si el usuario está escribiendo. Para ignorar los clics dirigidos a un menú, añade un `CVRParameterStream` dentro del objeto generable que escriba `IsAnyMenuOpen`, `ChatBoxIsTyping` y `GrippedObjectRight` en un Animator. Lee esos valores desde el script con `Animator.GetFloat`. El mismo flujo puede escribir `TriggerRightValue` y `GripRightValue`, que el juego lee de los mismos campos del gestor de entradas que `CVRInput.InteractRight` y `CVRInput.GripRight`. Queda por confirmar si el juego ya pone estas entradas a cero cuando un menú tiene el foco.

`UnityEngine.Input.GetMouseButton` no hace nada en un objeto generable. El enlazador de objetos generables no enlaza ningún miembro de `Input`, así que la llamada siempre devuelve `false`.

## Lanza un rayo desde un objeto generable

En este ejemplo, solo la copia de quien generó el objeto procesa la entrada. El rayo sale desde la vista del jugador y el script comprueba cada impacto antes de recorrer la jerarquía.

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

La comprobación de alcance cubre los casos límite. En la versión actual del juego, todos los objetos que existen en la escena, incluidos los jugadores y los objetos del juego con la etiqueta `ABI_INTERNAL_OBJECT`, reciben el alcance `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Puedes leer sus transformaciones. Las lecturas rechazan cualquier referencia con alcance `None`, como la de un recurso de prefab. Si un colisionador se destruye después del impacto, la siguiente llamada que lo use lanza `WasmInvalidHandleException` y `GetScopeContext` devuelve `None` para ese colisionador. La comprobación cuesta una llamada al anfitrión y evita que un impacto inesperado lance una excepción en mitad del procesamiento de la entrada. Las escrituras siguen requiriendo el alcance `Self`, así que comprueba ese bit antes de mover el objeto alcanzado o cambiar su estado de activación.

La enumeración de alcances del juego también declara `GameInternal` (valor 4), aunque la versión actual del juego nunca lo asigna, y ese valor no tiene nombre en la copia de la enumeración del módulo del CCK. Algunos creadores de objetos generables han visto errores de acceso al usar la transformación de un jugador o de un objeto del juego alcanzado por un rayo. En la versión actual, las lecturas están permitidas. Si ves ese error, comprueba si la llamada era de escritura o si el objeto ya se había destruido.

## Acciones reservadas a quien generó el objeto

Un script se ejecuta en todos los clientes que tienen cargado el objeto generable. `WasmUtils.GetOwnerContext()` devuelve `CVRScriptOwnerContext.Self` en el cliente de quien lo generó y `Other` en los demás. Lee la entrada, mueve el objeto y envía mensajes con autoridad solo cuando el valor sea `Self`. El juego rechaza `Prop.Destroy()` en los clientes con `Other`. En [Permisos](/wasm/permissions/) tienes todas las comprobaciones.

## Sincroniza el estado con quienes llegan más tarde

El juego sincroniza los objetos generables por separado de la red de los scripts, sin consumir el presupuesto de tu script. El código no confirma si esa sincronización detecta que solo tu script mueve la raíz. Algunos creadores han comprobado que funciona cuando el objeto generable también ejecuta un `CVRParameterStream` en el cliente de quien lo generó. Pruébalo en una instancia antes de depender de ese comportamiento.

Cualquier otra decisión del script, como una selección, una puntuación o un orden, queda en el cliente hasta que la envías con `Networking.SendMessage`. Cada VM de un objeto generable tiene su propio presupuesto, con una tasa sostenida de 8 KB/s, un límite de ráfaga de 32 KB y una cola de 256 KB. El anfitrión no guarda un historial. Si un cliente carga el objeto más tarde, no recibe los mensajes anteriores. Haz que esa copia pida el estado actual a quien lo generó en `Start`, como en el [ejemplo del dado](/wasm/examples/prop/dice-roller/). Consulta [Red](/wasm/networking/#props) para ver los detalles y saber cuándo se descartan mensajes sin aviso.

## Por qué una llamada no hace nada ni avisa

Revisa las causas más probables en este orden.

1. La llamada es exclusiva de mundos, así que el enlazador de objetos generables le asigna una implementación vacía (`Input`, escritura en `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. El juego nunca envía el evento (`OnMouse*`).
3. El método de escritura apunta a un objeto fuera de tu objeto generable. La llamada lanza una excepción. Busca el error en `Player.log`.
4. El mensaje se descartó al superar el presupuesto de envío (`Networking.WillMessageBeDropped` te avisa de antemano).
5. El código se ejecuta en la copia de otro jugador y sale antes de procesar la entrada porque falla la comprobación de propietario.

Si el problema ocurre al compilar, consulta [Solución de problemas](/wasm/troubleshooting/).

## Costo por fotograma

La VM de un objeto generable dispone de 2 a 50 ms por llamada, que se descuentan de una reserva de 500 ms que se repone a razón de 50 ms por segundo (consulta [Límites](/wasm/limits/)). Cada acceso a un miembro de Unity supone una llamada al anfitrión, incluidos los métodos de lectura de `RaycastHit`. Lee `hit.point` una sola vez y guárdalo en una variable local. `Physics.OverlapSphere`, `OverlapBox` y `OverlapCapsule` reservan un arreglo nuevo en cada llamada. Las consultas de solapamiento carecen de variantes NonAlloc, así que ejecútalas con un temporizador siempre que puedas evitar hacerlas en cada fotograma. Si necesitas muchos impactos por fotograma, puedes usar `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` y `CapsuleCastNonAlloc`.

Guarda `Camera.main`, `LocalPlayer.PlayerObject` y el punto de vista para reutilizarlos. Actualízalos cada uno o dos segundos, porque la cámara principal puede cambiar cuando el jugador pasa de escritorio a VR o viceversa. En [Rendimiento](/wasm/performance/) se detalla el costo de estas operaciones.

## Temas relacionados

En [Ejemplos en el contexto de objeto generable](/wasm/examples/prop/) puedes ver qué patrones funcionan y cuáles conviene evitar. El [Explorador de enlaces de la API](/wasm/api/bindings-surface/) permite buscar cualquier miembro. [Creación de scripts con ayuda de IA](/wasm/ai-assisted-authoring/) ofrece un resumen técnico para asistentes de código.
