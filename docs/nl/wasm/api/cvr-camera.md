---
title: CVR-camera’s
description: "De CCK-stubs voor de camera’s die CVR beheert (CVR.CVRCamera, CVRPlayerCamera en CVRPortableCamera), waarom ze in de huidige build niets doen en welke API je wel kunt gebruiken."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Gebruik `UnityEngine.Camera.main` om het camerabeeld van de speler op te vragen. Die eigenschap heeft een binding voor props en werelden (zie [het camerabeeld van de speler](#the-players-view-cameramain)). Voor camera’s in je eigen content gebruik je het gebonden type `UnityEngine.Camera`.

De CCK levert nog steeds `CVR.CVRCamera` met `PlayerCamera` en `PortableCamera`. CCK 4.0.3-Preview.2-WASM heeft er geen hostbindings voor en de build van het spel (public-scripting 2026-11-28, build 27001621) registreert er ook geen. Scripts die deze typen gebruiken compileren wel, maar de host koppelt ze niet aan de daadwerkelijke camera’s. Wacht met het bouwen van functies die ervan afhangen tot de bindings terug zijn.

## Declaraties in de stubs

Hieronder staan de CCK-stubs uit de naamruimte `CVR` voor `CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` en de enum `CVR.CVRCameraRenderingMode`. Ze staan in `Assembly-CSharp.dll` van de CCK.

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

Al deze declaraties staan binnen `#if !CVR_CLIENT` en zijn alleen beschikbaar bij het compileren voor de editor. De functies die je module aanroept, komen uit de WASM-module van de CCK.

## Status in deze build

De bindingklassen van de CCK en het spel bevatten geen functies voor `CVRCamera`. De module `CVR` heeft dan ook geen hostfuncties voor camera’s. Eerdere previews hadden handgeschreven camerabindings in de oude opzet. Toen de bindings voor Preview.3 werden herschreven, zijn die camerabindings niet overgenomen.

De wrapperklassen bestaan nog in de naamruimte `CVR.Wrappers` van het spel (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Bij de initialisatie van de lokale speler stelt `CVRWrappersHelper` de waarden van `CVRCamera.PlayerCamera` (desktop- en VR-camera’s) en `CVRCamera.PortableCamera` in. De bindings van `LocalPlayer.CharacterController` gebruiken wrappers uit dezelfde naamruimte. Een toekomstige build kan bindings voor de camerawrappers toevoegen. In de huidige build zijn die wrappers niet beschikbaar voor WASM.

Als een module een camerafunctie importeert die het spel niet definieert, maakt `WasmVM.FillNonLinkedWithEmptyStubs` er een stub voor die nullen teruggeeft. Ga er in de praktijk van uit dat `PlayerCamera` en `PortableCamera` `null` zijn en dat hun setters niets doen.

## Welke camera-API je kunt gebruiken

Plaats voor je eigen camera’s een `Camera` in je content en stuur die aan via de gebonden leden van `UnityEngine.Camera`, zoals Clipping Planes (Near en Far), Culling Mask, Clear Flags en `targetTexture`. Setters werken alleen als de camera in je eigen scope valt. `Camera.Render`, `RenderWithShader`, de methoden voor commandobuffers en `RenderToCubemap` werken alleen in werelden. Zie [Beschikbare bindings](bindings-surface.mdx).

Wil je het hoofd van de lokale speler verbergen voor een camera in je eigen content, roep dan `LocalPlayer.SetHeadHiddenCamera(camera, true)` aan (zie [CVR-hostfuncties](cvr-bindings.md#localplayer)).

## Camerabeeld van de speler via Camera.main [#the-players-view-cameramain]

`UnityEngine.Camera.main` heeft een binding in beide linkers, dus je kunt deze eigenschap vanuit wereldscripts en propscripts gebruiken. Je krijgt de hoofdcamera van het spel, die bepaalt wat de lokale speler op desktop en in VR ziet. Het spel richt de desktopaanwijzer ook vanuit die camera (`ABI_RC.Core.InteractionSystem.ControllerRay` in `Assembly-CSharp.dll`). De binding controleert eigenaar `Any` voor een statisch doelobject. In werelden en props slaagt die controle. In avatarscripts mislukt ze, net als elke aanroep met toegangscontrole. Zie [Rechten](../permissions.md) voor de beperking van de eigenaarscontext bij avatars.

De camera valt buiten je content en de referentie heeft daarom scope `ExternalContent`. Vanuit een prop kun je `transform.position`, `transform.forward` en `fieldOfView` uitlezen of `ScreenPointToRay` en `ViewportPointToRay` aanroepen. Elke setter geeft een `WasmAccessDeniedException`, want setters vereisen scope `Self`. Controleer de waarde van `Camera.main` op `null`. Dat krijg je als er geen ingeschakelde camera als hoofdcamera is gemarkeerd. Het is nog onduidelijk of het spel het cameraobject vervangt als de speler tussen desktop en VR wisselt. Haal de referentie daarom om de één à twee seconden opnieuw op als je die bewaart.

Je kunt ook `Player.GetViewPoint()` aanroepen op `LocalPlayer.PlayerObject`. Dat kijkpunt volgt de bone van het hoofd van de avatar. Gebruik `Camera.main` als je precies langs het richtkruis in desktopmodus wilt mikken en gebruik het kijkpunt als terugvaloptie. Zie [Scripts voor props](../prop-scripting.md#aim-from-the-players-view) en [CVR-hostfuncties](cvr-bindings.md#avatarpoint).

## Zie ook

Zie [CVR-hostfuncties](cvr-bindings.md), [Beschikbare UnityEngine-API](unity-surface.md) en [Niet beschikbaar](not-exposed.md).
