---
title: CVR-kameror
description: "Camera.main används för spelarens vy och Camera-komponenter för resten. CVR.CVRCamera-typerna som CCK visar går inte att använda i denna build."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

`UnityEngine.Camera.main` används för att sikta utifrån spelarens vy eller läsa av spelarens blickriktning. För egna kameror, exempelvis till en övervakningsskärm eller en spegel, läggs en `Camera`-komponent till i innehållet och styrs med de Unity-medlemmar som har bindningar. CCK visar även klassen `CVR.CVRCamera` med `PlayerCamera` och `PortableCamera` i Unity, men det går inte att bygga skript som använder klassen.

## Spelarens vy med Camera.main [#the-players-view-cameramain]

`Camera.main` fungerar i världs- och propskript och returnerar spelets huvudkamera, den kamera som spelaren ser genom och från vilken spelet självt skickar strålar ut från skärmen. Varje klient får sin egen spelares kamera, så varje kopia av en prop följer vyn för spelaren vid den aktuella datorn. I avatarskript kastar anropet ett undantag, precis som alla anrop med åtkomstkontroll i den aktuella spelbuilden.

Kameran ligger utanför skriptets eget innehåll och kan därför läsas av men inte ändras. I ett propskript går det att läsa av `transform.position`, `transform.forward` och `fieldOfView` eller anropa `ScreenPointToRay` och `ViewportPointToRay`. Alla skrivmetoder på kameran kastar ett undantag med meddelandet `... requires Self scope, the target object is ExternalContent.`

`Camera.main` returnerar `null` när ingen aktiverad kamera är taggad som huvudkamera. Kontrollera returvärdet och hämta kameran på nytt varje eller varannan sekund så att referensen inte behålls på obestämd tid.

Det här propskriptet håller sitt objekt svävande två meter framför den lokala spelarens vy, riktat åt det håll spelaren tittar.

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

Varje klient flyttar propen framför den egna spelaren, så varje spelare ser den på olika sätt. Om alla ska se siktet hos spelaren som spawnade propen kan resultatet skickas från den spelarens kopia via [Nätverk](../networking.md).

Med `Player.GetViewPoint()` går det också att läsa av en spelares blickriktning. Metoden följer avatarens huvudben i stället för kameran och fungerar även för andra spelare. Använd i första hand `Camera.main` när siktet måste stämma exakt med hårkorset i skrivbordsläge och använd vypunkten för andra spelare (se [AvatarPoint](cvr-bindings.md#avatarpoint) och [Guide till propskript](../prop-scripting.md)).

## Kameror i eget innehåll [#cameras-in-your-own-content]

En `Camera`-komponent i skriptets egen värld eller prop ingår i skriptets eget innehåll. Ett skript kan därför ställa in klippplan, Culling Mask, Clear Flags, Field of View och `targetTexture`, även om skriptet körs i en prop. Manuell rendering fungerar bara i världar. `Camera.Render`, `RenderWithShader`, `RenderToCubemap` och metoderna för kommandobuffertar får ingen effekt i props (se [Medlemmar som bara fungerar i världar](unity-surface.md#world-only-members)).

Anropa `LocalPlayer.SetHeadHiddenCamera(camera, true)` för att dölja den lokala avatarens huvud i bilden från en sådan kamera (se [LocalPlayer](cvr-bindings.md#localplayer)). Kameran måste ingå i skriptets eget innehåll och anropet fungerar i världs- och propskript.

## CVR.CVRCamera i CCK [#cvrcvrcamera-in-the-cck]

CCK:s version av API:t för Unity deklarerar följande typer, så de visas i kodredigerarens autokomplettering.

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

API:t som skriptet byggs mot, CCK:s WASM-modul 0.0.86, saknar samtliga typer och spelet har inget stöd för dem. Ett skript som använder namnen går att kompilera i Unity men misslyckas vid bygget. `CVRCamera.PlayerCamera` ger CS0103 (`The name 'CVRCamera' does not exist in the current context`), en variabel av någon av typerna ger CS0246 och det fullständiga namnet `CVR.CVRCamera` ger CS0234. Använd `Camera.main` och kameror i eget innehåll i stället.

## Vidare läsning [#related]

Se [CVR-API](cvr-bindings.md), [Tillgängliga delar av UnityEngine](unity-surface.md) och [API:er som saknas](not-exposed.md).
