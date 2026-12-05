---
title: Cámaras de CVR
description: "Las implementaciones vacías del CCK para las cámaras administradas de CVR (CVR.CVRCamera, CVRPlayerCamera y CVRPortableCamera), por qué no funcionan en la versión actual y qué API puedes usar."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Para obtener la vista del jugador, usa `UnityEngine.Camera.main`, que está enlazada para objetos generables y mundos (consulta [la sección sobre la vista del jugador](#the-players-view-cameramain)). Para las cámaras de tu propio contenido, usa el tipo enlazado `UnityEngine.Camera`.

El CCK todavía incluye `CVR.CVRCamera` con `PlayerCamera` y `PortableCamera`. En CCK 4.0.3-Preview.2-WASM y en la versión public-scripting 2026-11-28 del juego (ID de compilación 27001621) faltan los enlaces del anfitrión para esos tipos. Los scripts que los usan compilan, pero el anfitrión aún no los conecta con las cámaras reales. Espera a que se recuperen esos enlaces antes de usarlos en tus scripts.

## Declaraciones de las implementaciones vacías

El CCK declara lo siguiente en sus implementaciones vacías del espacio de nombres `CVR` (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` y la enumeración `CVR.CVRCameraRenderingMode`, en `Assembly-CSharp.dll` del CCK).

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

Todas estas declaraciones están dentro de `#if !CVR_CLIENT`, así que solo están disponibles para la compilación en el editor. Las llamadas de tu módulo se resuelven a través del módulo WASM del CCK.

## Estado en esta versión

Las clases de enlace del CCK y del juego carecen de funciones de `CVRCamera`, y el módulo `CVR` tampoco ofrece funciones del anfitrión para las cámaras. En versiones preliminares anteriores, la estructura antigua de enlaces incluía enlaces de cámara escritos a mano. Al reescribir el sistema de enlaces para Preview.3, esos enlaces quedaron fuera.

El juego todavía tiene clases envolventes en el espacio de nombres `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Al configurar al jugador local, `CVRWrappersHelper` asigna `CVRCamera.PlayerCamera` (cámaras de escritorio y VR) y `CVRCamera.PortableCamera`. Los enlaces de `LocalPlayer.CharacterController` usan clases envolventes del mismo espacio de nombres. Una versión futura podría enlazar las cámaras a través de esas clases. Por ahora, WASM carece de acceso a ellas.

Si un módulo importa una función de cámara que el juego no define, `WasmVM.FillNonLinkedWithEmptyStubs` la sustituye por una implementación vacía que devuelve ceros. En la práctica, trata `PlayerCamera` y `PortableCamera` como `null` y ten en cuenta que sus métodos de escritura no hacen nada.

## Cómo controlar tus cámaras

Añade una `Camera` a tu contenido y contrólala con los miembros enlazados de `UnityEngine.Camera`. Puedes ajustar los planos de recorte, la máscara de descarte, los indicadores de borrado y `targetTexture`, entre otros. Los métodos de escritura solo funcionan con cámaras de tu propio alcance. `Camera.Render`, `RenderWithShader`, los métodos del búfer de comandos y `RenderToCubemap` son exclusivos de los mundos. Consulta [Enlaces de la API](bindings-surface.mdx).

Para ocultar la cabeza del jugador local en una cámara de tu contenido, llama a `LocalPlayer.SetHeadHiddenCamera(camera, true)` (consulta [Funciones del anfitrión de CVR](cvr-bindings.md#localplayer)).

## La vista del jugador con Camera.main

`UnityEngine.Camera.main` está enlazada en ambos enlazadores, así que puedes acceder a ella desde un script de mundo o de un objeto generable. Devuelve la cámara principal del juego, que corresponde a la vista del jugador local tanto en escritorio como en VR. El juego también usa esa cámara para apuntar con el puntero en modo escritorio (`ABI_RC.Core.InteractionSystem.ControllerRay` en `Assembly-CSharp.dll`). El enlace comprueba el propietario `Any` sobre un destino estático. Los scripts de mundo y de objetos generables superan la comprobación. En los scripts de avatar falla, como ocurre con cualquier llamada que comprueba el acceso, por la limitación del contexto de propietario que se explica en [Permisos](../permissions.md).

La cámara es externa a tu contenido, así que su referencia tiene alcance `ExternalContent`. Desde un objeto generable puedes leer `transform.position`, `transform.forward` y `fieldOfView`, o llamar a `ScreenPointToRay` y `ViewportPointToRay`. Los métodos de escritura lanzan `WasmAccessDeniedException` al usarlos con esta cámara porque requieren el alcance `Self`. `Camera.main` devuelve `null` si no hay ninguna cámara habilitada con la etiqueta de cámara principal. Comprueba ese valor antes de usarla. Aún queda por confirmar si el objeto de la cámara principal se reemplaza al pasar de escritorio a VR o viceversa. Si guardas la referencia, actualízala cada uno o dos segundos.

También puedes llamar a `Player.GetViewPoint()` en `LocalPlayer.PlayerObject`. El punto de vista sigue el hueso de la cabeza del avatar. Si necesitas apuntar exactamente donde marca la mira en modo escritorio, usa `Camera.main` y recurre al punto de vista si la cámara no está disponible. Consulta la [Guía de scripts para objetos generables](../prop-scripting.md#aim-from-the-players-view) y las [Funciones del anfitrión de CVR](cvr-bindings.md#avatarpoint).

## Temas relacionados

Consulta [Funciones del anfitrión de CVR](cvr-bindings.md), [API disponible de UnityEngine](unity-surface.md) y [API no expuesta](not-exposed.md).
