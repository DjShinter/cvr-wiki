---
title: CVR-kameror
description: "Kamerastubbarna i CCK (CVR.CVRCamera, CVRPlayerCamera och CVRPortableCamera), varför de saknar funktion i det aktuella spelbygget och vad du kan använda i stället."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Använd `UnityEngine.Camera.main` för att komma åt spelarens vy från props och världar (se [nedan](#the-players-view-cameramain)). För kameror i ditt eget innehåll använder du den bundna typen `UnityEngine.Camera`.

CCK innehåller fortfarande `CVR.CVRCamera` med `PlayerCamera` och `PortableCamera`. CCK 4.0.3-Preview.2-WASM saknar värdbindningar för dem, och spelbygget (public-scripting 2026-11-28, bygge 27001621) registrerar inga sådana bindningar heller. Skript som använder typerna går att kompilera, men de saknar koppling till kamerorna i spelet. Vänta med att bygga funktioner på de typerna tills bindningarna finns igen.

## Vad stubbarna deklarerar

Här är deklarationerna i CCK:s stubbar i namnrymden `CVR` (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` och uppräkningstypen `CVR.CVRCameraRenderingMode`, i CCK:s `Assembly-CSharp.dll`).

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

Allt detta ligger innanför `#if !CVR_CLIENT` och finns bara för kompilering i redigeraren. Det din modul faktiskt anropar kommer från CCK:s WASM-modul.

## Status i det här bygget

Bindningsklasserna i både CCK och spelet saknar funktioner för `CVRCamera`, och modulen `CVR` saknar värdfunktioner för kamerorna. Tidigare förhandsversioner hade handskrivna kamerabindningar. De följde inte med när bindningskoden skrevs om för Preview.3.

Spelet har fortfarande omslagsklasser i namnrymden `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera` och `CVR.Wrappers.CVRCameraRenderingMode`). När den lokala spelaren initieras tilldelar `CVRWrappersHelper` värden till `CVRCamera.PlayerCamera` (kamerorna för skrivbordsläge och VR) och `CVRCamera.PortableCamera`. Bindningarna för `LocalPlayer.CharacterController` använder omslag från samma namnrymd. Ett framtida bygge skulle kunna använda kameraomslagen för kamerabindningar. I dag är de otillgängliga från WASM.

Om en modul importerar en kamerafunktion som spelet saknar lägger `WasmVM.FillNonLinkedWithEmptyStubs` in en stubb som returnerar nollvärden. Räkna därför med att `PlayerCamera` och `PortableCamera` är `null` och att tilldelningar till dem inte får någon effekt.

## Vilka kameror du kan använda

Lägg en `Camera` i ditt innehåll för att skapa en egen kamera. Styr den via de bundna medlemmarna i `UnityEngine.Camera` för till exempel klippplan, Culling Mask, Clear Flags och `targetTexture`. Du kan bara sätta värden när kameran ligger inom ditt eget åtkomstomfång. `Camera.Render`, `RenderWithShader`, metoderna för kommandobuffertar och `RenderToCubemap` fungerar bara i världar. Se [Bindningsöversikten](bindings-surface.mdx).

Anropa `LocalPlayer.SetHeadHiddenCamera(camera, true)` om du vill dölja den lokala spelarens huvud för en kamera som du äger (se [CVR:s värdfunktioner](cvr-bindings.md#localplayer)).

## Spelarens vy med Camera.main [#the-players-view-cameramain]

`UnityEngine.Camera.main` är bunden i båda länkarna och kan därför anropas från både världs- och propskript. Den returnerar spelets huvudkamera, som ger den lokala spelarens vy i skrivbordsläge och VR. Spelet riktar också sin pekare i skrivbordsläget utifrån den kameran (`ABI_RC.Core.InteractionSystem.ControllerRay` i `Assembly-CSharp.dll`). Bindningen kontrollerar ägarmasken `Any` mot ett statiskt mål. Kontrollen går igenom i världar och props. I avatarskript nekas anropet, precis som alla anrop med åtkomstkontroll, på grund av begränsningen för avatarskriptens ägarkontext som beskrivs under [Behörigheter](../permissions.md).

Kameran ligger utanför ditt innehåll, så handtaget har åtkomstomfånget `ExternalContent`. Från en prop kan du läsa `transform.position`, `transform.forward` och `fieldOfView` eller anropa `ScreenPointToRay` och `ViewportPointToRay`. Om du försöker sätta ett värde kastas `WasmAccessDeniedException` eftersom ändringar kräver åtkomstomfånget `Self`. `Camera.main` returnerar `null` om det saknas en aktiverad kamera som är taggad som huvudkamera. Kontrollera därför värdet innan du använder det. Det är oklart om huvudkamerans spelobjekt byts ut när spelaren växlar mellan skrivbordsläge och VR. Om du sparar referensen, uppdatera den varje eller varannan sekund.

Du kan också anropa `Player.GetViewPoint()` på `LocalPlayer.PlayerObject`. Blickpunkten följer avatarens huvudben. Använd därför `Camera.main` när siktet måste stämma med hårkorset i skrivbordsläget och ha blickpunkten i reserv. Se [Skript för props](../prop-scripting.md#aim-from-the-players-view) och [CVR:s värdfunktioner](cvr-bindings.md#avatarpoint).

## Relaterat

Se [CVR:s värdfunktioner](cvr-bindings.md), [UnityEngine-bindningar](unity-surface.md) och [Otillgängliga API:er](not-exposed.md).
