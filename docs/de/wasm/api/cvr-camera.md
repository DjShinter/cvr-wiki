---
title: CVR-Kameras
description: "Die CCK-Stubs CVR.CVRCamera, CVRPlayerCamera und CVRPortableCamera, die fehlenden Bindungen im aktuellen Spiel-Build und die verfügbaren Kamera-APIs."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

In Prop- und Weltskripten lässt sich die Sicht des lokalen Spielers über `UnityEngine.Camera.main` abrufen (siehe [Sicht des Spielers](#the-players-view-cameramain)). Kameras, die zum selben Inhalt wie das Skript gehören, lassen sich über den gebundenen Typ `UnityEngine.Camera` steuern.

Das CCK liefert `CVR.CVRCamera` weiterhin mit `PlayerCamera` und `PortableCamera` aus. In CCK 4.0.3-Preview.2-WASM fehlen dafür jedoch die Hostbindungen, und auch der Spiel-Build (public-scripting vom 8. Dezember 2026, Build 27217775, stabile Version 2026.4.0 mit Skripting) registriert keine. Skripte mit diesen Typen lassen sich zwar kompilieren, doch ohne die Anbindung an die Kameras im Spiel bleiben die Aufrufe wirkungslos. Diese Typen eignen sich erst wieder für Kamerafunktionen, wenn die Hostbindungen verfügbar sind.

## Deklarationen der CCK-Stubs [#what-the-stub-declares]

Im Namensraum `CVR` deklariert `Assembly-CSharp.dll` des CCK die Stubs `CVR.CVRCamera`, `CVR.CVRPlayerCamera` und `CVR.CVRPortableCamera` sowie das Enum `CVR.CVRCameraRenderingMode` mit den folgenden API-Elementen.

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

Die Deklarationen stehen unter `#if !CVR_CLIENT` und werden daher nur für die Kompilierung im Editor berücksichtigt. Die Funktionen, die ein Modul tatsächlich aufruft, stammen aus dem WASM-Modul des CCK.

## Bindungen im aktuellen Spiel-Build [#status-in-this-build]

Die Binderklassen des CCK und des Spiels enthalten keine Funktionen für `CVRCamera`, und das Modul `CVR` stellt keine Hostfunktionen für Kameras bereit. In früheren Preview-Builds gab es manuell geschriebene Kamerabindungen für den alten Binder. Beim Umbau des Binders für Preview.3 entfielen diese Bindungen.

Im Spiel sind die Wrapperklassen im Namensraum `CVR.Wrappers` weiterhin vorhanden (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Bei der Einrichtung des lokalen Spielers weist `CVRWrappersHelper` die Desktop- und VR-Kameras `CVRCamera.PlayerCamera` und die tragbare Kamera `CVRCamera.PortableCamera` zu. Die Bindungen für `LocalPlayer.CharacterController` verwenden Wrapper aus demselben Namensraum. Ein späterer Build könnte die Kameras über ihre Wrapper anbinden. Derzeit sind diese Wrapper für WASM nicht zugänglich.

Importiert ein Modul eine im Spiel nicht definierte Kamerafunktion, setzt `WasmVM.FillNonLinkedWithEmptyStubs` einen Stub ein, der Nullen zurückgibt. Daher sind `PlayerCamera` und `PortableCamera` in der Praxis als `null` zu behandeln, und ihre Setter bleiben wirkungslos.

## Kamera-API für eigene Inhalte [#what-to-use-instead]

Eine `Camera` im selben Inhalt wie das Skript lässt sich über die gebundenen API-Elemente von `UnityEngine.Camera` steuern. Dazu zählen etwa die Einstellungen für die Clipping-Ebenen, Culling Mask und Clear Flags sowie `targetTexture`. Die Setter greifen nur bei Kameras im eigenen Geltungsbereich des Skripts. `Camera.Render`, `RenderWithShader`, die Methoden für Befehlspuffer und `RenderToCubemap` sind nur in Welten verfügbar. Weitere Details enthält die [Bindungsübersicht](bindings-surface.mdx).

`LocalPlayer.SetHeadHiddenCamera(camera, true)` blendet den Kopf des lokalen Spielers für eine Kamera im eigenen Inhalt aus. Der Aufruf ist unter [CVR-Hostfunktionen](cvr-bindings.md#localplayer) beschrieben.

## Sicht des Spielers über Camera.main [#the-players-view-cameramain]

Da `UnityEngine.Camera.main` in beiden Linkern gebunden ist, lässt sich die Eigenschaft in Welt- und Prop-Skripten abfragen. Sie liefert die Hauptkamera des Spiels, die im Desktop-Modus und in VR der Sicht des lokalen Spielers entspricht. Von dieser Kamera geht auch der Strahl des Desktop-Pointers aus (`ABI_RC.Core.InteractionSystem.ControllerRay` in `Assembly-CSharp.dll`). Die Bindung prüft ein statisches Ziel mit der Besitzervorgabe `Any`, was in Welten und Props zulässig ist. Avatarskripte scheitern daran ebenso wie an anderen Aufrufen mit Zugriffsprüfung, da für Avatare die unter [Berechtigungen](../permissions.md) beschriebene Einschränkung für den Besitzer gilt.

Da die Hauptkamera nicht zum selben Inhalt wie das Skript gehört, hat ihr Handle den Geltungsbereich `ExternalContent`. Aus einem Prop-Skript lassen sich `transform.position`, `transform.forward` und `fieldOfView` lesen sowie `ScreenPointToRay` und `ViewportPointToRay` aufrufen. Jeder Aufruf eines Setters löst eine `WasmAccessDeniedException` aus, da Setter den Geltungsbereich `Self` voraussetzen. Der Rückgabewert von `Camera.main` sollte geprüft werden, weil die Eigenschaft `null` liefert, wenn keine aktivierte Kamera das Tag MainCamera trägt. Da bislang offen ist, ob das Spiel die Hauptkamera beim Wechsel zwischen Desktop-Modus und VR austauscht, sollte eine zwischengespeicherte Referenz alle ein bis zwei Sekunden aktualisiert werden.

Auch `Player.GetViewPoint()` auf `LocalPlayer.PlayerObject` liefert eine Blickposition. Sie folgt dem Kopfknochen des Avatars und kann deshalb von der Kamerasicht abweichen. Muss die Zielrichtung mit dem Desktop-Fadenkreuz übereinstimmen, ist `Camera.main` vorzuziehen. Die Blickposition dient dann als Rückfalloption. Weitere Details stehen im [Leitfaden für Prop-Skripte](../prop-scripting.md#aim-from-the-players-view) und unter [CVR-Hostfunktionen](cvr-bindings.md#avatarpoint).

## Verwandte Themen [#related]

Weitere Referenzen sind [CVR-Hostfunktionen](cvr-bindings.md), [Umfang der UnityEngine-API](unity-surface.md) und [Nicht verfügbare APIs](not-exposed.md).
