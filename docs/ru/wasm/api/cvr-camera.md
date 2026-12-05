---
title: Камеры CVR
description: "Какие заглушки CCK объявляет для управляемых камер CVR (CVR.CVRCamera, CVRPlayerCamera и CVRPortableCamera), почему они ничего не делают в текущей сборке и чем их заменить."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Чтобы получить камеру, через которую смотрит игрок, используйте `UnityEngine.Camera.main`. У неё есть привязки для предметов и миров (см. [ниже](#the-players-view-cameramain)). Для камер внутри своего контента используйте тип `UnityEngine.Camera`, у которого тоже есть привязки.

CCK по-прежнему включает `CVR.CVRCamera` с `PlayerCamera` и `PortableCamera`. Однако ни в CCK 4.0.3-Preview.2-WASM, ни в игре (ветка public-scripting от 2026-11-28, сборка 27001621) для них нет привязок хоста. Скрипты с этими типами компилируются, но хост не связывает их с реальными камерами. Пока привязки не вернутся, не используйте эти типы в своих скриптах.

## Что объявляют заглушки

В пространстве имён `CVR` в библиотеке `Assembly-CSharp.dll` из CCK находятся заглушки классов `CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` и перечисления `CVR.CVRCameraRenderingMode`. Они объявлены следующим образом.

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

Весь этот код находится внутри `#if !CVR_CLIENT` и используется только при компиляции в редакторе. Реализации вызовов, которые выполняет ваш модуль, поставляет модуль WASM из CCK.

## Состояние в этой сборке

В классах привязок CCK и игры нет функций `CVRCamera`, поэтому в модуле `CVR` нет функций хоста для камер. В ранних предварительных версиях привязки камер были написаны вручную. При переработке классов привязок для Preview.3 их не перенесли.

В игре остались классы-обёртки из пространства имён `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). При инициализации локального игрока `CVRWrappersHelper` назначает `CVRCamera.PlayerCamera` (камеры для режима без VR и для VR) и `CVRCamera.PortableCamera`. Привязки `LocalPlayer.CharacterController` используют обёртки из того же пространства имён. В будущей сборке на основе обёрток камер можно добавить привязки, но сейчас эти обёртки недоступны из WASM.

Если модуль импортирует функцию камеры, которой в игре нет, `WasmVM.FillNonLinkedWithEmptyStubs` подставляет заглушку, возвращающую нули. На практике считайте, что `PlayerCamera` и `PortableCamera` равны `null`, а запись через их методы ничего не меняет.

## Чем пользоваться

Для собственной камеры добавьте `Camera` в свой контент и управляйте ею через доступные члены `UnityEngine.Camera`. Они позволяют задавать плоскости отсечения, маску отсечения слоёв, параметры очистки, `targetTexture` и другие настройки. Менять значения можно только у камеры в области доступа вашего контента. `Camera.Render`, `RenderWithShader`, методы командного буфера и `RenderToCubemap` доступны только в мирах. См. [Каталог привязок](bindings-surface.mdx).

Чтобы скрыть голову локального игрока для камеры из вашего контента, вызовите `LocalPlayer.SetHeadHiddenCamera(camera, true)` (см. [Функции хоста CVR](cvr-bindings.md#localplayer)).

## Камера игрока Camera.main [#the-players-view-cameramain]

Привязка `UnityEngine.Camera.main` есть в обоих компоновщиках, поэтому обратиться к ней можно из скриптов миров и предметов. Она возвращает основную камеру игры, через которую локальный игрок смотрит в режиме без VR и в VR. Игра также направляет от этой камеры свой указатель для режима без VR (`ABI_RC.Core.InteractionSystem.ControllerRay` в `Assembly-CSharp.dll`). Привязка проверяет владельца с маской `Any` для статической цели. Скрипты миров и предметов проходят эту проверку. Скрипты аватаров не проходят её, как и другие проверки владельца. Причина описана на странице [Разрешения](../permissions.md).

Эта камера находится за пределами вашего контента, поэтому её дескриптор имеет область доступа `ExternalContent`. Из скрипта предмета можно читать `transform.position`, `transform.forward` и `fieldOfView`, а также вызывать `ScreenPointToRay` и `ViewportPointToRay`. При любой попытке записать значение возникает `WasmAccessDeniedException`, поскольку для записи нужна область доступа `Self`. Если нет включённой камеры с тегом основной камеры, `Camera.main` возвращает `null`. Проверяйте это перед использованием. Пока не подтверждено, меняется ли сам объект основной камеры при переключении между режимами с VR и без VR. Если вы храните ссылку на камеру, обновляйте её раз в одну-две секунды.

Можно также вызвать `Player.GetViewPoint()` у `LocalPlayer.PlayerObject`. Точка обзора следует за костью головы аватара. Если направление должно точно совпадать с прицелом в режиме без VR, используйте `Camera.main`, а точку обзора оставьте на случай, когда камера недоступна. См. [Руководство по скриптам для предметов](../prop-scripting.md#aim-from-the-players-view) и [Функции хоста CVR](cvr-bindings.md#avatarpoint).

## Связанные страницы

См. [Функции хоста CVR](cvr-bindings.md), [Доступный API UnityEngine](unity-surface.md) и [Недоступный API](not-exposed.md).
