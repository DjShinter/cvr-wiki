---
title: CVR-Kameras
description: "Camera.main für die Spielersicht, Camera-Komponenten für alles Weitere. Die im CCK angezeigten CVR.CVRCamera-Typen sind in diesem Build nicht nutzbar."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

Die Kamerasicht und Blickrichtung des Spielers lassen sich über `UnityEngine.Camera.main` ermitteln. Für eigene Kameras, etwa für einen Überwachungsmonitor oder einen Spiegel, wird eine `Camera` im Inhalt platziert und über die verfügbaren Unity-API-Elemente gesteuert. Das CCK zeigt in Unity auch die Klasse `CVR.CVRCamera` mit `PlayerCamera` und `PortableCamera` an. Der Build eines Skripts, das diese Klasse verwendet, schlägt jedoch fehl.

## Sicht des Spielers über Camera.main [#the-players-view-cameramain]

`Camera.main` funktioniert in Welt- und Prop-Skripten und liefert die Hauptkamera des Spiels, durch die der Spieler die Welt sieht. Auch die vom Spiel verwendeten Strahlen durch die Bildschirmebene gehen von dieser Kamera aus. Da jeder Client die Kamera des lokalen Spielers erhält, folgt jede Kopie eines Props der Sicht des Spielers am jeweiligen Rechner. In Avatarskripten löst der Aufruf wie alle Aufrufe mit Zugriffsprüfung im aktuellen Spiel-Build eine Ausnahme aus.

Da die Kamera nicht zum Inhalt des Skripts gehört, lässt sie sich nur lesen. Auch aus einem Prop können `transform.position`, `transform.forward` und `fieldOfView` abgefragt sowie `ScreenPointToRay` und `ViewportPointToRay` aufgerufen werden. Jeder Setter löst eine Ausnahme mit der Meldung `... requires Self scope, the target object is ExternalContent.` aus.

`Camera.main` liefert `null`, wenn keine aktivierte Kamera das Tag MainCamera trägt. Der Rückgabewert sollte daher geprüft und die Kamera alle ein bis zwei Sekunden erneut abgefragt werden, damit keine möglicherweise veraltete Referenz dauerhaft verwendet wird.

Dieses Prop-Skript lässt sein Objekt zwei Meter vor dem lokalen Spieler schweben und richtet es in dessen Blickrichtung aus.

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

Jeder Client bewegt das Prop vor den eigenen Spieler, sodass es für jeden Spieler anders erscheint. Soll das Prop für alle der Blickrichtung des Spielers folgen, der es gespawnt hat, muss dessen Kopie des Skripts das Ergebnis über das [Netzwerk](../networking.md) übertragen.

Alternativ lässt sich die Blickrichtung eines Spielers über `Player.GetViewPoint()` ermitteln. Der Punkt folgt dem Kopfknochen des Avatars anstelle der Kamera und lässt sich auch für andere Spieler abfragen. Wenn die Zielrichtung mit dem Desktop-Fadenkreuz übereinstimmen muss, empfiehlt sich `Camera.main`. Für andere Spieler eignet sich die Blickposition des Avatars (siehe [AvatarPoint](cvr-bindings.md#avatarpoint) und den [Leitfaden für Prop-Skripte](../prop-scripting.md)).

## Kameras in eigenen Inhalten [#cameras-in-your-own-content]

Eine `Camera` innerhalb der Welt oder des Props gehört zum Inhalt des Skripts. Daher lassen sich ihre Clipping-Ebenen, Culling Mask, Clear Flags, Field of View und `targetTexture` per Skript einstellen. Das gilt auch für Props. Das manuelle Rendern ist Welten vorbehalten. `Camera.Render`, `RenderWithShader`, `RenderToCubemap` und die Methoden für Befehlspuffer bleiben in Props ohne Wirkung (siehe [Nur in Welten verfügbare API-Elemente](unity-surface.md#world-only-members)).

Mit `LocalPlayer.SetHeadHiddenCamera(camera, true)` lässt sich der Kopf des eigenen Avatars im Bild einer solchen Kamera ausblenden (siehe [LocalPlayer](cvr-bindings.md#localplayer)). Die Kamera muss zum Inhalt des Skripts gehören und der Aufruf funktioniert in Welt- und Prop-Skripten.

## CVR.CVRCamera im CCK [#cvrcvrcamera-in-the-cck]

Die Unity-Fassung der CCK-API deklariert die folgenden Typen, sodass diese in der Autovervollständigung des Editors erscheinen.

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

Die API, gegen die das Skript beim Build erstellt wird (CCK-WASM-Modul 0.0.86), enthält keinen dieser Typen. Auch das Spiel stellt keine entsprechenden Funktionen bereit. Ein Skript, das diese Typen verwendet, lässt sich in Unity kompilieren, schlägt aber beim Build fehl. `CVRCamera.PlayerCamera` führt zu CS0103 (`The name 'CVRCamera' does not exist in the current context`), eine Variable eines dieser Typen zu CS0246 und der vollqualifizierte Name `CVR.CVRCamera` zu CS0234. Stattdessen eignen sich `Camera.main` und eigene Kameras.

## Verwandte Themen [#related]

Siehe [CVR-API](cvr-bindings.md), [Umfang der UnityEngine-API](unity-surface.md) und [Nicht verfügbare APIs](not-exposed.md).
