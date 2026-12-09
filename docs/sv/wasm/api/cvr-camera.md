---
title: CVR-kameror
description: "CCK:s stubbar för CVR:s kameror (CVR.CVRCamera, CVRPlayerCamera och CVRPortableCamera), varför de saknar funktion i den aktuella spelbuilden och vilka kamerabindningar som går att använda."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

I props och världar ger bindningen för `UnityEngine.Camera.main` åtkomst till [spelarens vy](#the-players-view-cameramain). Kameror i skriptets eget innehåll kan styras genom bindningarna för `UnityEngine.Camera`.

CCK innehåller fortfarande `CVR.CVRCamera` med `PlayerCamera` och `PortableCamera`, trots att både CCK 4.0.3-Preview.2-WASM och den aktuella spelbuilden (public-scripting 2026-12-08, build 27217775, den stabila versionen 2026.4.0 med skriptstöd) saknar värdbindningar för dem. Skript som använder typerna går att kompilera, men utan värdbindningar får de ingen kontakt med spelets kameror. Funktioner som bygger på de här typerna får därför vänta tills bindningarna finns igen.

## Stubbarnas deklarationer [#what-the-stub-declares]

I CCK:s namnrymd `CVR` deklarerar stubbarna klasserna `CVR.CVRCamera`, `CVR.CVRPlayerCamera` och `CVR.CVRPortableCamera` samt uppräkningstypen `CVR.CVRCameraRenderingMode`. Alla deklarationer finns i CCK:s `Assembly-CSharp.dll`.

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

Deklarationerna ligger inom `#if !CVR_CLIENT` och används därför bara vid kompilering i Unity-redigeraren. Funktionerna som skriptets modul anropar vid körning kommer från CCK:s WASM-modul.

## Bindningsstöd i den aktuella spelbuilden [#status-in-this-build]

Varken CCK:s eller spelets bindningsklasser innehåller funktioner för `CVRCamera`, och modulen `CVR` saknar värdfunktioner för kamerorna. Tidigare förhandsbuilds hade handskrivna kamerabindningar i den gamla bindningskoden, men de följde inte med när koden skrevs om för Preview.3.

Spelet har fortfarande omslagen i namnrymden `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera` och `CVR.Wrappers.CVRCameraRenderingMode`). När den lokala spelaren initieras sätter `CVRWrappersHelper` värdena för `CVRCamera.PlayerCamera`, som omfattar kamerorna för både skrivbordsläge och VR, och för `CVRCamera.PortableCamera`. Bindningarna för `LocalPlayer.CharacterController` använder omslag i samma namnrymd. Kameraomslagen är ännu inte tillgängliga från WASM, men en framtida spelbuild skulle kunna använda dem för att binda kamerorna.

Om en modul importerar en kamerafunktion som spelet saknar ersätter `WasmVM.FillNonLinkedWithEmptyStubs` funktionen med en stubb som returnerar nollvärden. I praktiken innebär det att `PlayerCamera` och `PortableCamera` behandlas som `null` och att tilldelningar till dem saknar effekt.

## Kameror i eget innehåll [#what-to-use-instead]

En egen kamera skapas genom att lägga till en `Camera`-komponent i innehållet. Bindningarna för `UnityEngine.Camera` ger bland annat åtkomst till klippplanen, Culling Mask, Clear Flags och `targetTexture`. Skrivmetoderna fungerar bara när kameran ligger inom skriptets eget åtkomstomfång, och `Camera.Render`, `RenderWithShader`, metoderna för kommandobuffertar och `RenderToCubemap` är bara tillgängliga i världar. Se [Bindningsöversikten](bindings-surface.mdx).

Med `LocalPlayer.SetHeadHiddenCamera(camera, true)` kan ett skript dölja den lokala spelarens huvud för en kamera i skriptets eget innehåll. Se [CVR:s värdfunktioner](cvr-bindings.md#localplayer).

## Spelarens vy med Camera.main [#the-players-view-cameramain]

Eftersom både världslänkaren och proplänkaren binder `UnityEngine.Camera.main` kan världs- och propskript hämta spelets huvudkamera. Den ger den lokala spelarens vy i både skrivbordsläge och VR och är också utgångspunkt för spelets pekare i skrivbordsläge (`ABI_RC.Core.InteractionSystem.ControllerRay` i `Assembly-CSharp.dll`). Bindningen kontrollerar ägarmasken `Any` mot ett statiskt mål, vilket tillåter anrop från världs- och propskript. I avatarskript nekas anropet, precis som andra anrop med åtkomstkontroll, på grund av den begränsning i ägarkontexten som beskrivs i [Behörigheter](../permissions.md).

Eftersom huvudkameran ligger utanför skriptets eget innehåll får handtaget åtkomstomfånget `ExternalContent`. Ett propskript kan läsa `transform.position`, `transform.forward` och `fieldOfView` eller anropa `ScreenPointToRay` och `ViewportPointToRay`. Alla skrivmetoder kastar däremot `WasmAccessDeniedException`, eftersom de kräver åtkomstomfånget `Self`. Skriptet behöver kontrollera returvärdet från `Camera.main` före användning, eftersom det är `null` om ingen aktiverad kamera är taggad som huvudkamera. Det är ännu obekräftat om huvudkamerans spelobjekt byts ut när spelaren växlar mellan skrivbordsläge och VR, så en cachad referens bör uppdateras varje eller varannan sekund.

Ett annat sätt att få en utgångspunkt för siktet är att anropa `Player.GetViewPoint()` på `LocalPlayer.PlayerObject`. Vypunkten följer avatarens huvudben och kan därför avvika från kamerans vy. När siktet måste stämma exakt med hårkorset i skrivbordsläge är `Camera.main` förstahandsvalet, med vypunkten som reserv. Se [Guide till propskript](../prop-scripting.md#aim-from-the-players-view) och [CVR:s värdfunktioner](cvr-bindings.md#avatarpoint).

## Vidare läsning [#related]

Se även [CVR:s värdfunktioner](cvr-bindings.md), [Tillgängliga delar av UnityEngine](unity-surface.md) och [API:er som saknas](not-exposed.md).
