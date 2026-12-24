---
title: Cámaras de CVR
description: "El CCK declara CVR.CVRCamera, CVRPlayerCamera y CVRPortableCamera para las cámaras que gestiona CVR. La versión actual carece de enlaces para esos tipos, por lo que se usa la API de Unity para acceder a las cámaras."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Los scripts de props y mundos pueden acceder a [la vista del jugador](#the-players-view-cameramain) mediante `UnityEngine.Camera.main`. Para controlar las cámaras del contenido donde se ejecuta el script, está disponible el tipo enlazado `UnityEngine.Camera`.

El CCK aún incluye `CVR.CVRCamera` con `PlayerCamera` y `PortableCamera`, aunque CCK 4.0.3-Preview.2-WASM carece de enlaces del anfitrión para esos tipos y el juego tampoco los registra en la compilación public-scripting del 8 de diciembre de 2026 (ID 27217775), que corresponde a la versión estable 2026.4.0 con soporte para scripts. Los scripts que usan esos tipos compilan, pero deben evitar depender de ellos hasta que se restablezcan los enlaces con las cámaras reales.

## Declaraciones de las implementaciones vacías [#what-the-stub-declares]

Las implementaciones vacías del CCK están en el espacio de nombres `CVR` e incluyen `CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` y la enumeración `CVR.CVRCameraRenderingMode`. Estas son sus declaraciones en `Assembly-CSharp.dll` del CCK.

```csharp
public abstract class CVRCamera
{
    public static CVRPlayerCamera   PlayerCamera   { get; internal set; }
    public static CVRPortableCamera PortableCamera { get; internal set; }
    public Camera GetCamera();

    public virtual float GetNearClipPlane();   public virtual void SetNearClipPlane(float v);
    public virtual float GetFarClipPlane();    public virtual void SetFarClipPlane(float v);
    public virtual bool GetAllowHDR();         public virtual void SetAllowHDR(bool v);
    public virtual DepthTextureMode GetDepthTextureMode(); public virtual void SetDepthTextureMode(DepthTextureMode v);
    public virtual bool GetUseOcclusionCulling(); public virtual void SetUseOcclusionCulling(bool v);
    public virtual bool GetAllowMSAA();        public virtual void SetAllowMSAA(bool v);
    public virtual LayerMask GetCullingMask(); public virtual void SetCullingMask(LayerMask v);
    public virtual CameraClearFlags GetClearFlags(); public virtual void SetClearFlags(CameraClearFlags v);
    public virtual Color GetBackgroundColor(); public virtual void SetBackgroundColor(Color v);
    public virtual bool GetLayerCullSpherical(); public virtual void SetLayerCullSpherical(bool v);
    public virtual float[] GetLayerCullDistances(); public virtual void SetLayerCullDistances(float[] arr);
    public virtual void CopyFrom(Camera source);
    public virtual void ResetToDefault();
    public virtual void CopyPostProcessing(Camera sourceCamera);
    public virtual void ClearPostProcessing();
    public Vector3 GetEyePosition(Camera.StereoscopicEye eye);
    public Quaternion GetEyeRotation(Camera.StereoscopicEye eye);
}

public sealed class CVRPlayerCamera : CVRCamera { public CVRCameraRenderingMode GetRenderingMode(); }
public sealed class CVRPortableCamera : CVRCamera { public bool IsActive(); }
public enum CVRCameraRenderingMode { Normal, FakeMultiPass, MockHMD }
```

El bloque `#if !CVR_CLIENT` limita estas declaraciones a la compilación en el editor. Las funciones a las que llama el script proceden del módulo WASM del CCK.

## Estado en esta versión [#status-in-this-build]

Las clases de enlace del CCK y del juego carecen de funciones de `CVRCamera`, y el módulo `CVR` tampoco expone funciones del anfitrión para las cámaras. Algunas versiones preliminares anteriores incluían enlaces de cámara escritos a mano que quedaron fuera al reescribir el sistema de enlaces para Preview.3.

El juego conserva las clases envolventes en el espacio de nombres `CVR.Wrappers`, que reúne `CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera` y `CVR.Wrappers.CVRCameraRenderingMode`. Durante la configuración del jugador local, `CVRWrappersHelper` asigna `CVRCamera.PlayerCamera` para las cámaras de escritorio y de VR, además de `CVRCamera.PortableCamera`. Los enlaces de `LocalPlayer.CharacterController` usan clases envolventes del mismo espacio de nombres. Aunque una versión futura podría enlazar las cámaras a través de sus clases envolventes, WASM aún carece de acceso a ellas.

Si un módulo importa una función de cámara que el juego no define, `WasmVM.FillNonLinkedWithEmptyStubs` proporciona una implementación vacía que devuelve ceros. En la práctica, el script debe tratar `PlayerCamera` y `PortableCamera` como `null` y dar por hecho que sus métodos de escritura carecen de efecto.

## Control de las cámaras del contenido [#what-to-use-instead]

Una vez añadido el componente `Camera` al contenido, el script puede controlar la cámara mediante los miembros enlazados de `UnityEngine.Camera` y ajustar los planos de recorte, la máscara de descarte, los indicadores de borrado o `targetTexture`, entre otras opciones. Los métodos de escritura solo funcionan si la cámara está dentro del alcance propio del script, y `Camera.Render`, `RenderWithShader`, los métodos del búfer de comandos y `RenderToCubemap` están reservados a scripts de mundo. La disponibilidad de los miembros se detalla en [Enlaces de la API](bindings-surface.mdx).

La llamada a `LocalPlayer.SetHeadHiddenCamera(camera, true)` oculta la cabeza del jugador local en una cámara del propio contenido. La función se describe en [Funciones del anfitrión de CVR](cvr-bindings.md#localplayer).

## La vista del jugador con Camera.main [#the-players-view-cameramain]

Ambos enlazadores incluyen `UnityEngine.Camera.main`, de modo que los scripts de mundo y de prop pueden acceder a la cámara principal del juego. Esa cámara ofrece la vista del jugador local tanto en modo escritorio como en VR. En modo escritorio, el juego también proyecta desde ella el rayo del puntero (`ABI_RC.Core.InteractionSystem.ControllerRay` en `Assembly-CSharp.dll`). Los scripts de mundo y de prop superan la comprobación de acceso, en la que el enlace aplica la máscara de propietario `Any` a un destino estático. En los scripts de avatar, esta llamada falla igual que cualquier otra que compruebe el acceso, debido a la limitación del contexto de propietario descrita en [Permisos](../permissions.md).

Como la cámara principal queda fuera del contenido donde se ejecuta el script, su referencia tiene alcance `ExternalContent`. Un script de prop puede leer `transform.position`, `transform.forward` y `fieldOfView`, así como llamar a `ScreenPointToRay` y `ViewportPointToRay`. En cambio, cualquier método de escritura lanza `WasmAccessDeniedException` con esta cámara, porque requiere el alcance `Self`. Antes de usar la referencia, se debe comprobar el valor devuelto por `Camera.main`, que es `null` si ninguna cámara habilitada lleva la etiqueta de cámara principal. Aún no se ha confirmado si el objeto de la cámara principal se sustituye al cambiar entre el modo escritorio y VR, por lo que, si se guarda la referencia, conviene actualizarla cada uno o dos segundos.

Otra opción es llamar a `Player.GetViewPoint()` en `LocalPlayer.PlayerObject`. El punto de vista sigue el hueso de la cabeza del avatar, por lo que para apuntar exactamente donde indica la mira en modo escritorio se prefiere `Camera.main`. Si la cámara no está disponible, se recurre al punto de vista. El procedimiento y la función se describen en la [Guía de scripts para props](../prop-scripting.md#aim-from-the-players-view) y en [Funciones del anfitrión de CVR](cvr-bindings.md#avatarpoint).

## Temas relacionados [#related]

La disponibilidad de las funciones se detalla en [Funciones del anfitrión de CVR](cvr-bindings.md), [API disponible de UnityEngine](unity-surface.md) y [API no expuesta](not-exposed.md).
