---
title: Kamery CVR
description: "Dlaczego kamery CVR.CVRCamera, CVRPlayerCamera i CVRPortableCamera z CCK są niedostępne w bieżącej kompilacji i czego użyć w zamian."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Żeby uzyskać widok gracza, użyj `UnityEngine.Camera.main`. To powiązanie jest dostępne dla rekwizytów i światów (zobacz [niżej](#the-players-view-cameramain)). Do kamer w twojej zawartości użyj typu `UnityEngine.Camera` udostępnionego przez powiązania WASM.

CCK nadal zawiera `CVR.CVRCamera` z właściwościami `PlayerCamera` i `PortableCamera`. W CCK 4.0.3-Preview.2-WASM brakuje jednak powiązań z hostem dla tych kamer. Gra też ich nie rejestruje (gałąź public-scripting z 2026-11-28, kompilacja 27001621). Skrypty korzystające z tych typów się kompilują, ale host nie łączy ich z kamerami gry. Poczekaj z użyciem tych typów, aż powiązania wrócą.

## Deklaracje w CCK

Puste implementacje w przestrzeni nazw `CVR` (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` i typ wyliczeniowy `CVR.CVRCameraRenderingMode` w bibliotece `Assembly-CSharp.dll` z CCK) zawierają poniższe deklaracje.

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

Całość znajduje się wewnątrz `#if !CVR_CLIENT`, więc służy wyłącznie do kompilacji w edytorze. Twój moduł w praktyce wywołuje funkcje z modułu WASM dostarczanego z CCK.

## Stan w bieżącej kompilacji

W klasach rejestrujących powiązania w CCK i w grze brakuje funkcji `CVRCamera`. Moduł `CVR` nie udostępnia funkcji hosta do obsługi kamer. We wcześniejszych wydaniach testowych kamery miały ręcznie napisane powiązania w starym układzie rejestracji. Przy przebudowie mechanizmu na potrzeby Preview.3 tych powiązań nie przeniesiono.

W grze nadal są klasy opakowujące w przestrzeni nazw `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Podczas inicjalizacji lokalnego gracza `CVRWrappersHelper` ustawia `CVRCamera.PlayerCamera` (kamery trybu desktopowego i VR) oraz `CVRCamera.PortableCamera`. Powiązania `LocalPlayer.CharacterController` korzystają z klas opakowujących z tej samej przestrzeni nazw. Przyszła kompilacja może wykorzystać klasy opakowujące kamery do utworzenia powiązań. Obecnie WASM nie ma do nich dostępu.

Jeśli moduł importuje funkcję kamery, której gra nie definiuje, `WasmVM.FillNonLinkedWithEmptyStubs` podstawia pustą implementację zwracającą zera. W praktyce przyjmij, że `PlayerCamera` i `PortableCamera` mają wartość `null`, a ich settery niczego nie zmieniają.

## Dostępne zamienniki

Dodaj komponent `Camera` do swojej zawartości i steruj kamerą za pomocą składowych udostępnionych przez powiązania `UnityEngine.Camera`. Obejmują one m.in. płaszczyzny odcinania, maskę widocznych warstw, flagi czyszczenia i `targetTexture`. Settery działają tylko wtedy, gdy kamera należy do twojego zakresu dostępu. `Camera.Render`, `RenderWithShader`, metody obsługi bufora poleceń i `RenderToCubemap` są dostępne tylko dla skryptów świata. Zobacz [Zakres powiązań](bindings-surface.mdx).

Żeby ukryć głowę lokalnego gracza w widoku z kamery należącej do twojej zawartości, wywołaj `LocalPlayer.SetHeadHiddenCamera(camera, true)` (zobacz [Funkcje hosta CVR](cvr-bindings.md#localplayer)).

## Widok gracza z Camera.main [#the-players-view-cameramain]

`UnityEngine.Camera.main` ma powiązania w obu linkerach, więc możesz odczytać tę właściwość w skryptach światów i rekwizytów. Zwraca główną kamerę gry, czyli widok lokalnego gracza w trybie desktopowym i VR. Gra wyznacza na jej podstawie również kierunek wskaźnika w trybie desktopowym (`ABI_RC.Core.InteractionSystem.ControllerRay` w `Assembly-CSharp.dll`). Powiązanie sprawdza maskę właściciela `Any` dla statycznego obiektu docelowego. Skrypty światów i rekwizytów przechodzą tę kontrolę. Skrypt awatara jej nie przechodzi, tak jak w przypadku każdego wywołania ze sprawdzaniem dostępu. Powód opisano na stronie [Uprawnienia i kontrola dostępu](../permissions.md) przy kontekście właściciela awatara.

Kamera należy do gry, więc jej uchwyt ma zakres `ExternalContent`. Ze skryptu rekwizytu możesz odczytać `transform.position`, `transform.forward` i `fieldOfView` albo wywołać `ScreenPointToRay` i `ViewportPointToRay`. Każdy setter zgłosi wyjątek `WasmAccessDeniedException`, bo wymaga zakresu `Self`. Jeśli żadna włączona kamera nie jest oznaczona jako główna, `Camera.main` zwraca `null`. Sprawdź tę wartość. Nie wiadomo, czy przełączenie między trybem desktopowym a VR podmienia obiekt głównej kamery. Jeśli zapamiętujesz referencję, odświeżaj ją co sekundę lub dwie.

Możesz też wywołać `Player.GetViewPoint()` na `LocalPlayer.PlayerObject`. Zwrócony punkt widoku porusza się razem z kością głowy awatara. Jeśli kierunek celowania ma pokrywać się z celownikiem trybu desktopowego, użyj `Camera.main`, a punkt widoku zachowaj jako opcję awaryjną. Zobacz [Pisanie skryptów do rekwizytów](../prop-scripting.md#aim-from-the-players-view) i [Funkcje hosta CVR](cvr-bindings.md#avatarpoint).

## Zobacz też

Zobacz [Funkcje hosta CVR](cvr-bindings.md), [Zakres API UnityEngine](unity-surface.md) oraz [Niedostępne API](not-exposed.md).
