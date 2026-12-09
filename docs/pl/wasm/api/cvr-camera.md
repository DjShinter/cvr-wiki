---
title: Kamery CVR
description: "Puste implementacje typów kamer CVR.CVRCamera, CVRPlayerCamera i CVRPortableCamera w CCK, przyczyna ich niedostępności w bieżącym buildzie oraz dostępne API kamer."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Aby pobrać kamerę odpowiadającą za widok gracza, użyj właściwości `UnityEngine.Camera.main`, dostępnej w skryptach propów i światów (zobacz [opis głównej kamery](#the-players-view-cameramain)). Do obsługi kamer należących do tej samej zawartości co skrypt służy typ `UnityEngine.Camera`, udostępniany przez powiązania WASM.

CCK nadal dostarcza klasę `CVR.CVRCamera` z właściwościami `PlayerCamera` i `PortableCamera`, lecz ani CCK 4.0.3-Preview.2-WASM, ani gra (public-scripting 2026-12-08, build 27217775, stabilne wydanie 2026.4.0 z obsługą skryptów) nie rejestrują dla nich powiązań hosta. Skrypty korzystające z tych typów można skompilować. Z ich wykorzystaniem w funkcjach skryptu poczekaj do przywrócenia powiązań, ponieważ host nie łączy ich jeszcze z kamerami gry.

## Deklaracje w CCK [#what-the-stub-declares]

Poniższe deklaracje pochodzą z pustych implementacji w przestrzeni nazw `CVR` w bibliotece CCK (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` oraz typ wyliczeniowy `CVR.CVRCameraRenderingMode` w `Assembly-CSharp.dll`).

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

Dyrektywa `#if !CVR_CLIENT` obejmuje wszystkie te deklaracje, więc kompilator uwzględnia je wyłącznie w edytorze. Wywołania ze skryptu trafiają do funkcji modułu WASM dostarczanego z CCK.

## Powiązania kamer w bieżącym buildzie [#status-in-this-build]

W klasach powiązań CCK i gry brakuje funkcji `CVRCamera`, a moduł `CVR` nie udostępnia funkcji hosta do obsługi kamer. Wcześniejsze wydania testowe miały ręcznie napisane powiązania kamer, których nie przanizmu powiązań na potrzeby Preview.3.

Gra nadal ma warstwę klas opakowujących w przestrzeni nazw `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Podczas inicjalizacji lokalnego gracza `CVRWrappersHelper` przypisuje kamery trybu desktopowego i VR do `CVRCamera.PlayerCamera` oraz ustawia `CVRCamera.PortableCamera`. Powiązania `LocalPlayer.CharacterController` również korzystają z klas opakowujących z tej przestrzeni nazw. W przyszłym buildzie takie klasy mogłyby posłużyć do utworzenia powiązań kamer, lecz obecnie są one niedostępne dla modułu WASM.

Gdy moduł WASM importuje funkcję kamery, której gra nie definiuje, `WasmVM.FillNonLinkedWithEmptyStubs` zastępuje ją pustą implementacją zwracającą zera. Przyjmij więc, że `PlayerCamera` i `PortableCamera` mają wartość `null`, a ich metody zapisu nie wywołują żadnego efektu.

## Obsługa kamer przez UnityEngine.Camera [#what-to-use-instead]

Dodaj komponent `Camera` do zawartości, w której działa skrypt, i steruj jego ustawieniami za pomocą składowych udostępnianych przez powiązania `UnityEngine.Camera`. Pozwalają one zmieniać między innymi płaszczyzny odcinania, maskę widocznych warstw, flagi czyszczenia obrazu oraz `targetTexture`. Metody zapisu działają wyłącznie na kamerach w zakresie dostępu odpowiadającym zawartości skryptu, a z `Camera.Render`, `RenderWithShader`, metod obsługi bufora poleceń i `RenderToCubemap` mogą korzystać wyłącznie skrypty światów. Wykaz dostępnych składowych zawiera strona [Zakres powiązań API](bindings-surface.mdx).

Aby ukryć głowę lokalnego gracza w obrazie z kamery należącej do tej samej zawartości co skrypt, wywołaj `LocalPlayer.SetHeadHiddenCamera(camera, true)` (zobacz [Funkcje hosta CVR](cvr-bindings.md#localplayer)).

## Widok lokalnego gracza z Camera.main [#the-players-view-cameramain]

Oba linkery udostępniają właściwość `UnityEngine.Camera.main`, więc mogą ją odczytywać skrypty światów i propów. Zwraca główną kamerę gry, która odpowiada za widok lokalnego gracza zarówno w trybie desktopowym, jak i w VR. Na podstawie tej kamery gra wyznacza też kierunek wskaźnika w trybie desktopowym (`ABI_RC.Core.InteractionSystem.ControllerRay` w `Assembly-CSharp.dll`). Powiązanie sprawdza właściciela z maską `Any` dla statycznego celu wywołania. To sprawdzenie przechodzą skrypty światów i propów. W skrypcie avatara wywołanie kończy się odmową dostępu, podobnie jak wszystkie wywołania sprawdzające dostęp. Wynika to z kontekstu właściciela skryptu avatara opisanego na stronie [Uprawnienia i kontrola dostępu](../permissions.md).

Ponieważ główna kamera gry znajduje się poza zawartością, w której działa skrypt, jej uchwyt ma zakres `ExternalContent`. Skrypt propa może odczytać `transform.position`, `transform.forward` i `fieldOfView` lub wywołać `ScreenPointToRay` i `ViewportPointToRay`. Każda metoda zapisu zgłasza wyjątek `WasmAccessDeniedException`, ponieważ wymaga zakresu `Self`. Sprawdź, czy `Camera.main` zwraca `null`, co się zdarza, gdy żadna włączona kamera nie jest oznaczona jako główna. Nie potwierdzono, czy przy przełączaniu między trybem desktopowym a VR gra podmienia obiekt głównej kamery, dlatego odświeżaj zapamiętaną referencję co sekundę lub dwie.

Można też wywołać `Player.GetViewPoint()` na `LocalPlayer.PlayerObject`. Zwrócony punkt widoku podąża za kością głowy avatara niezależnie od kamery, więc jeśli kierunek celowania ma się dokładnie pokrywać z celownikiem w trybie desktopowym, użyj `Camera.main`, a punkt widoku zachowaj jako rozwiązanie zastępcze. Oba sposoby opisują strony [Skrypty WASM w propach](../prop-scripting.md#aim-from-the-players-view) i [Funkcje hosta CVR](cvr-bindings.md#avatarpoint).

## Powiązane tematy [#related]

Dostępność poszczególnych funkcji i typów opisują strony [Funkcje hosta CVR](cvr-bindings.md), [Zakres API UnityEngine](unity-surface.md) i [Niedostępne API](not-exposed.md).
