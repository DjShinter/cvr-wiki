---
title: CVR-Kameras
description: "Die CCK-Stubs für die von CVR verwalteten Kameras (CVR.CVRCamera, CVRPlayerCamera und CVRPortableCamera), ihr Verhalten im aktuellen Spielbuild und die verfügbaren Alternativen."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Für die Sicht des Spielers verwendest du `UnityEngine.Camera.main`. Die Eigenschaft ist in Props und Welten gebunden (siehe [Spielersicht](#the-players-view-cameramain)). Für Kameras in deinen eigenen Inhalten verwendest du den gebundenen Typ `UnityEngine.Camera`.

Das CCK enthält weiterhin `CVR.CVRCamera` mit `PlayerCamera` und `PortableCamera`. In CCK 4.0.3-Preview.2-WASM und im Spielbuild public-scripting vom 28.11.2026 (Build 27001621) fehlen die Hostbindungen dafür. Skripte mit diesen Typen lassen sich kompilieren, greifen aber auf keine echten Kameras zu. Verwende die Typen erst wieder, wenn es dafür Bindungen gibt.

## Deklarationen der Stubs

Die folgenden Deklarationen stammen aus den CCK-Stubs im Namensraum `CVR` in `Assembly-CSharp.dll`. Dazu gehören `CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` und der Enum `CVR.CVRCameraRenderingMode`.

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

Der ganze Abschnitt steht unter `#if !CVR_CLIENT` und ist nur für die Kompilierung im Editor verfügbar. Die Funktionen, die dein Modul tatsächlich aufruft, stammen aus dem WASM-Modul des CCK.

## Stand im aktuellen Spielbuild

Die Binderklassen des CCK und des Spiels enthalten keine Funktionen für `CVRCamera`. Im Modul `CVR` fehlen Hostfunktionen für Kameras. Frühere Previews hatten manuell geschriebene Kamerabindungen. Bei der Überarbeitung des Binders für Preview.3 wurden sie nicht übernommen.

Im Spiel gibt es weiterhin Wrapperklassen im Namensraum `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Beim Einrichten des lokalen Spielers weist `CVRWrappersHelper` die Kameras für Desktop und VR an `CVRCamera.PlayerCamera` und die tragbare Kamera an `CVRCamera.PortableCamera` zu. Die Bindungen für `LocalPlayer.CharacterController` verwenden Wrapper aus demselben Namensraum. Ein späterer Build könnte auf dieselbe Weise Kameras anbinden. Für WASM sind diese Wrapper derzeit nicht verfügbar.

Importiert ein Modul eine Kamerafunktion, die das Spiel nicht definiert, setzt `WasmVM.FillNonLinkedWithEmptyStubs` dafür einen Stub ein, der Nullen zurückgibt. Geh also davon aus, dass `PlayerCamera` und `PortableCamera` den Wert `null` haben und ihre Setter wirkungslos bleiben.

## Kameras in eigenen Inhalten

Füge für eine eigene Kamera eine `Camera` in deinen Inhalt ein. Steuere sie über die gebundenen Member von `UnityEngine.Camera`, etwa für Clipping-Ebenen, Culling Mask, Clear Flags oder `targetTexture`. Setter funktionieren nur, wenn die Kamera in deinem eigenen Geltungsbereich liegt. `Camera.Render`, `RenderWithShader`, die Methoden für Befehlspuffer und `RenderToCubemap` sind Weltskripten vorbehalten. Siehe [Bindungsübersicht](bindings-surface.mdx).

Um den Kopf des lokalen Spielers für eine deiner Kameras auszublenden, ruf `LocalPlayer.SetHeadHiddenCamera(camera, true)` auf. Siehe [CVR-Hostfunktionen](cvr-bindings.md#localplayer).

## Spielersicht mit Camera.main [#the-players-view-cameramain]

`UnityEngine.Camera.main` ist in beiden Linkern gebunden und lässt sich in Welt- und Prop-Skripten aufrufen. Die Eigenschaft liefert die Hauptkamera des Spiels. Sie entspricht auf dem Desktop und in VR der Sicht des lokalen Spielers. Das Spiel richtet auch seinen Desktop-Pointer nach dieser Kamera aus (`ABI_RC.Core.InteractionSystem.ControllerRay` in `Assembly-CSharp.dll`). Die Bindung prüft bei einem statischen Ziel den Besitzer `Any`. Welten und Props bestehen diese Prüfung. Avatarskripte scheitern hier wie bei jedem Aufruf mit Zugriffsprüfung. Den Grund findest du unter [Berechtigungen](../permissions.md).

Die Kamera liegt außerhalb deines Inhalts, deshalb hat ihr Handle den Geltungsbereich `ExternalContent`. Aus einem Prop kannst du `transform.position`, `transform.forward` und `fieldOfView` lesen oder `ScreenPointToRay` und `ViewportPointToRay` aufrufen. Jeder Setter löst eine `WasmAccessDeniedException` aus, weil Setter den Geltungsbereich `Self` voraussetzen. Ohne aktivierte Kamera mit dem Tag MainCamera gibt `Camera.main` den Wert `null` zurück. Prüfe den Rückgabewert. Es ist außerdem unklar, ob das Spiel das Hauptkameraobjekt beim Wechsel zwischen Desktop und VR austauscht. Wenn du die Referenz zwischenspeicherst, aktualisiere sie alle ein bis zwei Sekunden.

Du kannst auch `Player.GetViewPoint()` auf `LocalPlayer.PlayerObject` aufrufen. Die Blickposition folgt dem Kopfknochen des Avatars und kann von der Kamerasicht abweichen. Verwende `Camera.main`, wenn die Zielrichtung genau zum Desktop-Fadenkreuz passen muss. Falls die Hauptkamera fehlt, kannst du auf die Blickposition zurückgreifen. Siehe [Leitfaden für Prop-Skripte](../prop-scripting.md#aim-from-the-players-view) und [CVR-Hostfunktionen](cvr-bindings.md#avatarpoint).

## Siehe auch

Siehe [CVR-Hostfunktionen](cvr-bindings.md), [Umfang der UnityEngine-API](unity-surface.md) und [Nicht verfügbare APIs](not-exposed.md).
