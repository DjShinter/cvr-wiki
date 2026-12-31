---
title: CVR-camera’s
description: "Camera.main toont het spelersbeeld, Camera-componenten dienen voor de rest. De CVR.CVRCamera-typen die de CCK toont zijn in deze build niet bruikbaar."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

Gebruik `UnityEngine.Camera.main` om vanuit het camerabeeld van de speler te richten of de kijkrichting uit te lezen. Plaats voor eigen camera's, bijvoorbeeld bij een beveiligingsmonitor of een spiegel, een `Camera` in de content en stuur die aan via de beschikbare API-elementen van Unity. De CCK toont in Unity ook de klasse `CVR.CVRCamera` met `PlayerCamera` en `PortableCamera`, maar de build van een script dat deze klasse gebruikt mislukt.

## Camerabeeld van de speler via Camera.main [#the-players-view-cameramain]

`Camera.main` werkt in wereldscripts en propscripts en geeft de hoofdcamera van het spel terug, waar de speler doorheen kijkt. Het spel gebruikt die camera ook als oorsprong voor de stralen die het vanuit het scherm uitzet. Elke client krijgt de camera van zijn eigen speler, waardoor elke kopie van een prop de kijkrichting van de speler op die computer volgt. In avatarscripts leidt de aanroep tot een uitzondering, net als elke aanroep met een toegangscontrole in de huidige spelbuild.

De camera valt buiten de eigen content van het script en is daarom alleen-lezen. Een propscript kan `transform.position`, `transform.forward` en `fieldOfView` uitlezen en `ScreenPointToRay` en `ViewportPointToRay` aanroepen. Elke setter op de camera leidt tot een uitzondering met de melding `... requires Self scope, the target object is ExternalContent.`

`Camera.main` geeft `null` terug wanneer er geen ingeschakelde camera als hoofdcamera is gemarkeerd. Controleer die waarde en haal de camera elke één à twee seconden opnieuw op. Zo blijft het script niet afhankelijk van dezelfde referentie.

Dit propscript laat het object twee meter voor de lokale speler zweven, in de kijkrichting van de speler:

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

Elke client verplaatst de prop naar een punt voor de eigen speler, waardoor elke speler de prop anders ziet. Verstuur het resultaat via [Netwerkcommunicatie](../networking.md) vanaf de kopie op de client van de speler die de prop heeft gespawnd als iedereen moet zien waar die speler op richt.

De kijkrichting van een speler is ook op te vragen via `Player.GetViewPoint()`. Dat kijkpunt volgt de bone van het hoofd van de avatar in plaats van de camera en werkt ook voor andere spelers. Gebruik bij voorkeur `Camera.main` wanneer de richting met het richtkruis in desktopmodus moet overeenkomen, en het kijkpunt voor andere spelers (zie [AvatarPoint](cvr-bindings.md#avatarpoint) en de [Handleiding voor propscripts](../prop-scripting.md)).

## Camera’s in eigen content [#cameras-in-your-own-content]

Een `Camera` in de eigen wereld of prop behoort tot de eigen content. Een script kan dus de instellingen Clipping Planes, Culling Mask, Clear Flags, Field of View en `targetTexture` aanpassen. Dat werkt ook in props. Alleen wereldscripts kunnen handmatig renderen: `Camera.Render`, `RenderWithShader`, `RenderToCubemap` en de methoden voor commandobuffers hebben in props geen effect (zie [API-elementen uitsluitend voor werelden](unity-surface.md#world-only-members)).

Roep `LocalPlayer.SetHeadHiddenCamera(camera, true)` aan om het hoofd van de lokale avatar uit het beeld van zo'n camera te houden (zie [LocalPlayer](cvr-bindings.md#localplayer)). De camera moet tot de eigen content behoren en de aanroep werkt in wereldscripts en propscripts.

## CVR.CVRCamera in de CCK [#cvrcvrcamera-in-the-cck]

De versie van de API die de CCK in Unity aanbiedt, declareert de volgende typen. Daardoor verschijnen ze bij de automatische aanvulling in de editor:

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

De API waarmee het script wordt gebouwd, CCK WASM-module 0.0.86, bevat geen van deze typen en het spel biedt er geen functionaliteit voor. Een script waarin ze voorkomen compileert in Unity, maar de build mislukt: `CVRCamera.PlayerCamera` geeft CS0103 (`The name 'CVRCamera' does not exist in the current context`), een variabele van een van deze typen geeft CS0246 en de volledige naam `CVR.CVRCamera` geeft CS0234. Gebruik `Camera.main` en camera's in eigen content.

## Verwante onderwerpen [#related]

Zie [CVR-API](cvr-bindings.md), [Beschikbare UnityEngine-API](unity-surface.md) en [Niet beschikbaar](not-exposed.md).
