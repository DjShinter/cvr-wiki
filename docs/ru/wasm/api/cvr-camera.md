---
title: Камеры CVR
description: "Для обзора игрока используется Camera.main, для остальных задач подходят компоненты Camera в собственном контенте скрипта. Типы CVR.CVRCamera, которые CCK показывает в Unity, недоступны в этой сборке."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "db0a4525473f"
---

Чтобы определить направление взгляда игрока или прицеливаться от его точки обзора, используйте `UnityEngine.Camera.main`. Для собственных камер, например камер наблюдения или камеры зеркала, добавьте в контент компонент `Camera` и управляйте им через доступные члены API Unity. CCK также показывает в Unity класс `CVR.CVRCamera` со свойствами `PlayerCamera` и `PortableCamera`, однако сборка скрипта, который его использует, завершается ошибкой.

## Основная камера игрока Camera.main [#the-players-view-cameramain]

`Camera.main` работает в скриптах миров и предметов и возвращает основную камеру игры, через которую смотрит игрок. От этой же камеры игра направляет свои лучи через экран. Каждый клиент получает камеру своего игрока, поэтому каждая копия предмета следует за взглядом игрока на данном компьютере. В скриптах аватаров вызов выбрасывает исключение, как и любой вызов с проверкой доступа в текущей сборке игры.

Камера находится за пределами собственного контента скрипта, поэтому доступна только для чтения. Из скрипта предмета можно читать `transform.position`, `transform.forward` и `fieldOfView`, а также вызывать `ScreenPointToRay` и `ViewportPointToRay`. Любой метод записи свойств камеры выбрасывает исключение с сообщением `... requires Self scope, the target object is ExternalContent.`

`Camera.main` возвращает `null`, когда ни одна включённая камера не помечена как основная. Проверяйте результат и раз в одну или две секунды получайте ссылку на камеру заново, поскольку объект камеры может измениться.

Этот скрипт предмета удерживает свой объект в воздухе на расстоянии двух метров перед камерой локального игрока и поворачивает его в направлении взгляда:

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

Каждый клиент перемещает предмет перед своим игроком, поэтому разные игроки видят его в разных положениях. Если все должны видеть направление прицела игрока, разместившего предмет, отправляйте результат с его клиента через [сетевой обмен](../networking.md).

Направление взгляда игрока также можно получить через `Player.GetViewPoint()`. Эта точка следует за костью головы аватара, поэтому позволяет работать и с удалёнными игроками, но не обязательно совпадает с направлением камеры. Если направление должно совпадать с прицелом в режиме без VR, используйте `Camera.main`, а для других игроков используйте точку обзора (см. [AvatarPoint](cvr-bindings.md#avatarpoint) и [руководство по скриптам для предметов](../prop-scripting.md)).

## Камеры в собственном контенте скрипта [#cameras-in-your-own-content]

Компонент `Camera` внутри мира или предмета, к которому относится скрипт, входит в собственный контент скрипта. Из скрипта можно задавать его плоскости отсечения, маску отсечения, параметры очистки, угол обзора и `targetTexture`. Эти операции доступны и скриптам предметов. Ручной рендеринг доступен только в мирах: вызовы `Camera.Render`, `RenderWithShader`, `RenderToCubemap` и методов командного буфера в предметах ничего не делают (см. [Члены API, доступные только в мирах](unity-surface.md#world-only-members)).

Чтобы голова локального аватара не попадала в кадр такой камеры, вызовите `LocalPlayer.SetHeadHiddenCamera(camera, true)` (см. [LocalPlayer](cvr-bindings.md#localplayer)). Камера должна входить в собственный контент скрипта. Вызов работает в скриптах миров и предметов.

## CVR.CVRCamera в CCK [#cvrcvrcamera-in-the-cck]

Версия API из CCK для Unity объявляет следующие типы, поэтому редактор предлагает их при автодополнении кода:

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

В API, с которым собирается скрипт (модуль WASM CCK 0.0.86), этих типов нет, и игра не предоставляет для них реализаций. Скрипт с такими типами компилируется в Unity, но при сборке возникает ошибка: `CVRCamera.PlayerCamera` приводит к CS0103 (`The name 'CVRCamera' does not exist in the current context`), переменная одного из этих типов к CS0246, а полное имя `CVR.CVRCamera` к CS0234. Используйте `Camera.main` и собственные камеры.

## См. также [#related]

См. [API CVR](cvr-bindings.md), [Доступный API UnityEngine](unity-surface.md) и [Недоступный API](not-exposed.md).
