---
title: Kamery CVR
description: "Camera.main udostępnia widok gracza, a do reszty służą komponenty Camera. Typy CVR.CVRCamera widoczne w CCK są niedostępne w tym buildzie."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

Do celowania z perspektywy gracza i odczytu kierunku jego spojrzenia służy `UnityEngine.Camera.main`. W przypadku własnych kamer, na przykład kamery monitoringu lub lustra, dodaj komponent `Camera` do tworzonej zawartości i steruj nim za pomocą dostępnych w powiązaniach składowych Unity. CCK udostępnia też w Unity klasę `CVR.CVRCamera` z właściwościami `PlayerCamera` i `PortableCamera`, ale skrypt, który z niej korzysta, nie przechodzi procesu budowania.

## Widok gracza z Camera.main [#the-players-view-cameramain]

`Camera.main` działa w skryptach światów i propów. Zwraca główną kamerę gry, przez którą gracz obserwuje świat. Gra wyznacza z niej także własne promienie wychodzące z ekranu. Każdy klient otrzymuje kamerę swojego lokalnego gracza, więc w propie każda kopia skryptu podąża za widokiem gracza przy danym komputerze. W skryptach avatarów wywołanie zgłasza wyjątek, podobnie jak każde wywołanie sprawdzające dostęp w bieżącym buildzie gry.

Kamera nie należy do zawartości skryptu, więc można ją odczytywać, ale nie zmieniać. W propie działa odczyt `transform.position`, `transform.forward` i `fieldOfView` oraz wywoływanie `ScreenPointToRay` i `ViewportPointToRay`. Każda metoda zapisu zgłasza wyjątek z komunikatem `... requires Self scope, the target object is ExternalContent.`

`Camera.main` zwraca `null`, gdy żadna włączona kamera nie ma tagu głównej kamery. Sprawdzaj ten przypadek i ponownie wyszukuj kamerę co sekundę lub dwie, zamiast przechowywać jedną referencję bez końca.

Poniższy skrypt propa umieszcza jego obiekt dwa metry przed lokalnym graczem i kieruje go zgodnie z kierunkiem spojrzenia gracza.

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

Każdy klient przemieszcza prop przed swoim lokalnym graczem, więc każdy gracz widzi go inaczej. Jeśli wszyscy mają widzieć kierunek celowania gracza, który przywołał prop, prześlij wynik z jego kopii skryptu za pomocą [komunikacji sieciowej](../networking.md).

Kierunek spojrzenia gracza można też odczytać przez `Player.GetViewPoint()`, który podąża za kością głowy avatara niezależnie od kamery i działa również dla innych graczy. Gdy kierunek celowania ma pokrywać się z celownikiem w trybie desktopowym, użyj `Camera.main`, a dla innych graczy korzystaj z punktu widoku (zobacz [AvatarPoint](cvr-bindings.md#avatarpoint) i [Skrypty WASM w propach](../prop-scripting.md)).

## Kamery w zawartości, do której należy skrypt [#cameras-in-your-own-content]

Komponent `Camera` w obrębie świata lub propa, do którego należy skrypt, jest częścią tej samej zawartości. Skrypt może więc ustawiać płaszczyzny odcinania, maskę renderowania, flagi czyszczenia obrazu, pole widzenia i `targetTexture`. Dotyczy to również propów. Ręczne renderowanie jest dostępne tylko w światach. `Camera.Render`, `RenderWithShader`, `RenderToCubemap` i metody obsługi bufora poleceń nie mają żadnego efektu w propach (zobacz [Składowe dostępne tylko w światach](unity-surface.md#world-only-members)).

Aby ukryć głowę lokalnego avatara w obrazie z takiej kamery, wywołaj `LocalPlayer.SetHeadHiddenCamera(camera, true)` (zobacz [LocalPlayer](cvr-bindings.md#localplayer)). Kamera musi należeć do zawartości skryptu, a wywołanie działa w skryptach światów i propów.

## CVR.CVRCamera w CCK [#cvrcvrcamera-in-the-cck]

Wersja API dostarczana przez CCK do Unity deklaruje poniższe typy, więc pojawiają się one w podpowiedziach edytora kodu.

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

API używane podczas budowania skryptu (moduł WASM CCK 0.0.86) nie zawiera żadnego z tych typów, a gra nie udostępnia ich działania. Skrypt odwołujący się do nich przechodzi kompilację w Unity, ale budowanie kończy się błędem. Odwołanie `CVRCamera.PlayerCamera` powoduje błąd CS0103 (`The name 'CVRCamera' does not exist in the current context`), zmienna jednego z tych typów powoduje błąd CS0246, a pełna nazwa `CVR.CVRCamera` powoduje błąd CS0234. Korzystaj z `Camera.main` i kamer należących do tworzonej zawartości.

## Powiązane tematy [#related]

Zobacz [API CVR](cvr-bindings.md), [Zakres API UnityEngine](unity-surface.md) i [Niedostępne API](not-exposed.md).
