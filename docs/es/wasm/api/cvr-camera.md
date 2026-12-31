---
title: Cámaras de CVR
description: "Camera.main proporciona la vista del jugador y los componentes Camera del propio contenido permiten controlar las demás cámaras. Los tipos CVR.CVRCamera que muestra el CCK en Unity no se pueden usar en esta versión."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "db0a4525473f"
---

Para apuntar desde la vista del jugador o consultar hacia dónde mira, se usa `UnityEngine.Camera.main`. Para las cámaras del propio contenido, como la de un monitor de seguridad o la de un espejo, se añade un componente `Camera` al contenido y se controla mediante los miembros enlazados de Unity. El CCK también muestra en Unity una clase `CVR.CVRCamera` con `PlayerCamera` y `PortableCamera`, pero los scripts que la usan fallan al compilarse con el CCK.

## Vista del jugador con Camera.main [#the-players-view-cameramain]

`Camera.main` funciona en scripts de mundo y de prop y devuelve la cámara principal del juego, a través de la cual ve el jugador. El juego también proyecta desde ella sus propios rayos de pantalla. Cada cliente obtiene la cámara de su jugador local, así que cada copia de un prop sigue la vista del jugador de ese equipo. En scripts de avatar la llamada lanza una excepción, como toda llamada con comprobación de acceso en la versión actual del juego.

La cámara queda fuera del contenido donde se ejecuta el script y solo se puede leer. Un script de prop puede leer `transform.position`, `transform.forward` y `fieldOfView`, así como llamar a `ScreenPointToRay` y `ViewportPointToRay`. Cualquier método de escritura sobre esa cámara lanza una excepción con el mensaje `... requires Self scope, the target object is ExternalContent.`

`Camera.main` devuelve `null` si ninguna cámara habilitada lleva la etiqueta de cámara principal. Conviene comprobar ese valor y volver a consultar la cámara cada uno o dos segundos en lugar de conservar indefinidamente una referencia.

Este script de prop mantiene su objeto flotando a dos metros por delante de la vista del jugador local, orientado hacia donde mira:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LookPointer : WasmBehaviour
{
    Camera view;
    float refreshAt;

    void Update()
    {
        if (view == null || Time.time > refreshAt)
        {
            view = Camera.main;          // the local player's view, or null
            refreshAt = Time.time + 2f;
        }
        if (view == null) return;

        Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        transform.SetPositionAndRotation(ray.origin + ray.direction * 2f, Quaternion.LookRotation(ray.direction));
    }
}
```

Cada cliente mueve el prop frente a su jugador local, así que cada jugador lo ve de forma distinta. Si todos deben ver hacia dónde apunta quien lo generó, se envía el resultado por [Red](../networking.md) desde la copia de ese jugador.

También se puede consultar hacia dónde mira un jugador con `Player.GetViewPoint()`, que sigue el hueso de la cabeza del avatar en lugar de la cámara y funciona también con jugadores remotos. Se prefiere `Camera.main` cuando hace falta apuntar exactamente donde indica la mira en modo escritorio, y se usa el punto de vista para los demás jugadores (véanse [AvatarPoint](cvr-bindings.md#avatarpoint) y la [Guía de scripts para props](../prop-scripting.md)).

## Cámaras del propio contenido [#cameras-in-your-own-content]

Un componente `Camera` dentro del mundo o del prop donde se ejecuta el script pertenece al propio contenido. Desde el script se pueden ajustar sus planos de recorte, máscara de descarte, indicadores de borrado, campo de visión y `targetTexture`. Los scripts de prop también pueden hacerlo. El renderizado mediante llamadas explícitas está reservado a los scripts de mundo. `Camera.Render`, `RenderWithShader`, `RenderToCubemap` y los métodos del búfer de comandos no tienen efecto en props (véase [Miembros exclusivos de mundos](unity-surface.md#world-only-members)).

Para que la cabeza del avatar local no aparezca en la imagen de una de estas cámaras, se llama a `LocalPlayer.SetHeadHiddenCamera(camera, true)` (véase [LocalPlayer](cvr-bindings.md#localplayer)). La cámara debe pertenecer al propio contenido y la llamada funciona en scripts de mundo y de prop.

## CVR.CVRCamera en el CCK [#cvrcvrcamera-in-the-cck]

La copia de la API del CCK para Unity declara estos tipos, por lo que aparecen en las sugerencias de autocompletado del editor:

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

La API con la que el CCK compila el script, la del módulo WASM 0.0.86 del CCK, carece de todos estos tipos y el juego no ofrece funciones para ellos. Un script que los mencione compila en Unity, pero falla al compilarse con el CCK. `CVRCamera.PlayerCamera` da el error CS0103 (`The name 'CVRCamera' does not exist in the current context`), una variable de uno de estos tipos da CS0246 y el nombre completo `CVR.CVRCamera` da CS0234. En su lugar se usan `Camera.main` y las cámaras del propio contenido.

## Temas relacionados [#related]

Véanse [API de CVR](cvr-bindings.md), [API disponible de UnityEngine](unity-surface.md) y [API no expuesta](not-exposed.md).
