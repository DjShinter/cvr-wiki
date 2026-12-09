---
title: Камеры CVR
description: "Заглушки CCK для камер под управлением CVR (CVR.CVRCamera, CVRPlayerCamera и CVRPortableCamera), причина их недоступности в текущей сборке и рабочие способы доступа к камерам."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Для доступа к камере, через которую смотрит игрок, используйте `UnityEngine.Camera.main`. Эта привязка доступна предметам и мирам (см. раздел [об основной камере](#the-players-view-cameramain)). Для камер внутри собственного контента скрипта используйте доступный через привязки тип `UnityEngine.Camera`.

В CCK по-прежнему объявлен класс `CVR.CVRCamera` со свойствами `PlayerCamera` и `PortableCamera`. Скрипты с этими типами компилируются, хотя в CCK 4.0.3-Preview.2-WASM для них нет привязок хоста, а игра (ветка public-scripting от 2026-12-08, сборка 27217775, стабильный выпуск 2026.4.0 с поддержкой скриптов) их не регистрирует. Пока хост не связывает эти типы с реальными камерами, не используйте их для реализации функций скрипта.

## Объявления в заглушках CCK [#what-the-stub-declares]

В пространстве имён `CVR` сборки `Assembly-CSharp.dll` из CCK объявлены заглушки классов `CVR.CVRCamera`, `CVR.CVRPlayerCamera` и `CVR.CVRPortableCamera`, а также перечисление `CVR.CVRCameraRenderingMode`.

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

Условие `#if !CVR_CLIENT` ограничивает этот код компиляцией для редактора. Реализации функций, которые скрипт вызывает в игре, предоставляет модуль WASM из CCK.

## Доступность в текущей сборке [#status-in-this-build]

Функций `CVRCamera` нет ни в классах привязок CCK, ни в классах привязок игры. Модуль `CVR` также не предоставляет функций хоста для камер. В ранних предварительных сборках использовались написанные вручную привязки камер, которые не перенесли при переработке классов привязок для Preview.3.

В игре по-прежнему есть обёртки в пространстве имён `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). При инициализации локального игрока `CVRWrappersHelper` задаёт значения `CVRCamera.PlayerCamera` для камер в режиме без VR и в режиме VR, а также значение `CVRCamera.PortableCamera`. Привязки `LocalPlayer.CharacterController` уже используют обёртки из этого пространства имён. Обёртки камер могут послужить основой для привязок в будущей сборке, но пока из WASM к ним доступа нет.

Когда модуль импортирует функцию камеры, которую игра не определяет, `WasmVM.FillNonLinkedWithEmptyStubs` подставляет вместо неё заглушку, возвращающую нулевые значения. Поэтому на практике считайте, что `PlayerCamera` и `PortableCamera` равны `null`, а вызовы методов записи не дают эффекта.

## Камеры в собственном контенте [#what-to-use-instead]

Добавьте `Camera` в контент и управляйте этой камерой через привязки `UnityEngine.Camera`, чтобы, например, задавать плоскости отсечения, маску отсечения слоёв, параметры очистки и `targetTexture`. Методы записи работают, только если камера находится в области доступа собственного контента скрипта. Вызовы `Camera.Render`, `RenderWithShader`, методы командного буфера и `RenderToCubemap` доступны только в мирах. См. [каталог привязок](bindings-surface.mdx).

Чтобы голова локального игрока не попадала в кадр камеры из собственного контента скрипта, вызовите `LocalPlayer.SetHeadHiddenCamera(camera, true)` (см. [функции хоста CVR](cvr-bindings.md#localplayer)).

## Основная камера игрока Camera.main [#the-players-view-cameramain]

Привязка `UnityEngine.Camera.main` есть в обоих компоновщиках, поэтому скрипты миров и предметов могут получить основную камеру игры, через которую локальный игрок смотрит в режиме без VR и в режиме VR. От этой же камеры игра направляет указатель в режиме без VR (`ABI_RC.Core.InteractionSystem.ControllerRay` в `Assembly-CSharp.dll`). Привязка проверяет владельца статической цели с маской `Any`. Для миров и предметов проверка проходит. При вызове из скрипта аватара она завершается отказом, как и при любом другом обращении с проверкой доступа. Ограничение для аватаров описано на странице [«Разрешения»](../permissions.md).

Основная камера не входит в собственный контент скрипта, поэтому у её дескриптора область доступа `ExternalContent`. Скрипт предмета может читать `transform.position`, `transform.forward` и `fieldOfView`, а также вызывать `ScreenPointToRay` и `ViewportPointToRay`. Однако каждый метод записи выбрасывает исключение `WasmAccessDeniedException`, поскольку для записи нужна область доступа `Self`. Если ни одна включённая камера не помечена как основная, `Camera.main` возвращает `null`. Проверяйте результат перед обращением к камере. Пока не подтверждено, заменяет ли игра объект основной камеры при переключении между режимами с VR и без VR, поэтому обновляйте кешированную ссылку раз в одну или две секунды.

Точку обзора можно получить также вызовом `Player.GetViewPoint()` у `LocalPlayer.PlayerObject`. Эта точка следует за костью головы аватара и может не совпадать с положением камеры. Если направление должно точно совпадать с прицелом в режиме без VR, используйте `Camera.main`, а точку обзора оставьте как запасной вариант. См. [руководство по скриптам для предметов](../prop-scripting.md#aim-from-the-players-view) и [функции хоста CVR](cvr-bindings.md#avatarpoint).

## См. также [#related]

См. [функции хоста CVR](cvr-bindings.md), [доступный API UnityEngine](unity-surface.md) и [API без привязок](not-exposed.md).
