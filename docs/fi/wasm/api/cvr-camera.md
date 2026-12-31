---
title: CVR:n kamerat
description: "Pelaajan näkymä saadaan Camera.main-ominaisuudesta, muut näkymät Camera-komponenteilla. CCK:n CVR.CVRCamera-tyyppejä ei voi käyttää tässä buildissa."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

Käytä ominaisuutta `UnityEngine.Camera.main` pelaajan näkymän suunnasta tähtäämiseen tai katselusuunnan lukemiseen. Lisää esimerkiksi valvontamonitoria tai peiliä varten omaan sisältöön `Camera`-komponentti ja ohjaa sitä rajapinnassa käytettävissä olevilla Unityn jäsenillä. CCK näyttää Unityssa myös luokan `CVR.CVRCamera`, jolla on ominaisuudet `PlayerCamera` ja `PortableCamera`, mutta luokkaa käyttävän skriptin koonti epäonnistuu.

## Pelaajan näkymä ja Camera.main [#the-players-view-cameramain]

`Camera.main` toimii maailman ja propin skripteissä ja palauttaa pelin pääkameran, jonka kautta pelaaja näkee ympäristön. Peli lähettää omat näyttökoordinaatistosta lähtevät säteensä tästä kamerasta. Jokainen peliasiakas saa oman pelaajansa kameran, joten jokainen propin kopio seuraa kyseisen tietokoneen pelaajan näkymää. Avatarin skriptissä kutsu aiheuttaa poikkeuksen, kuten kaikki käyttöoikeustarkistuksen tekevät kutsut pelin nykyisessä buildissa.

Kamera kuuluu skriptin oman sisällön ulkopuolelle, joten sitä voi lukea, mutta ei muuttaa. Ominaisuuksien `transform.position`, `transform.forward` ja `fieldOfView` lukeminen sekä metodien `ScreenPointToRay` ja `ViewportPointToRay` kutsuminen onnistuu propista. Jokainen kameran kirjoitusmetodi aiheuttaa poikkeuksen viestillä `... requires Self scope, the target object is ExternalContent.`

`Camera.main` palauttaa arvon `null`, kun yksikään käytössä oleva kamera ei ole merkitty pääkameraksi. Tarkista tämä ja hae kamera uudelleen sekunnin tai kahden välein, jotta viite pysyy ajan tasalla.

Tämä propin skripti pitää objektinsa kaksi metriä paikallisen pelaajan näkymän edessä katselusuuntaan osoittaen.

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

Jokainen peliasiakas siirtää propin oman pelaajansa eteen, joten kaikki pelaajat näkevät sen eri tavalla. Jos kaikkien on nähtävä propin maailmaan tuoneen pelaajan tähtäyssuunta, lähetä tulos kyseisen pelaajan skripti-instanssista [verkkorajapinnan](../networking.md) kautta.

Toinen tapa selvittää pelaajan katselusuunta on `Player.GetViewPoint()`, joka seuraa avatarin pääluuta kameran sijaan ja toimii myös muille pelaajille. Käytä ominaisuutta `Camera.main`, kun tähtäyksen on vastattava työpöytätilan tähtäinristikkoa, ja katselupistettä muille pelaajille (katso [AvatarPoint](cvr-bindings.md#avatarpoint) ja [Propien skriptausopas](../prop-scripting.md)).

## Oman sisällön kamerat [#cameras-in-your-own-content]

Maailman tai propin oma `Camera` kuuluu skriptin omaan sisältöön, joten skripti voi muuttaa sen leikkaustasoja, karsintamaskia, tyhjennysasetuksia, kuvakulmaa ja ominaisuutta `targetTexture`. Tämä toimii myös propeissa. Renderöinnin käynnistäminen erikseen skriptillä toimii vain maailmoissa. Metodeilla `Camera.Render`, `RenderWithShader`, `RenderToCubemap` ja komentopuskurin metodeilla ei ole vaikutusta propeissa (katso [Vain maailmoissa käytettävät jäsenet](unity-surface.md#world-only-members)).

Piilota paikallisen avatarin pää tällaisen kameran kuvasta kutsulla `LocalPlayer.SetHeadHiddenCamera(camera, true)` (katso [LocalPlayer](cvr-bindings.md#localplayer)). Kameran on kuuluttava skriptin omaan sisältöön, ja kutsu toimii maailman ja propin skripteissä.

## CVR.CVRCamera CCK:ssa [#cvrcvrcamera-in-the-cck]

CCK:n Unity-versio rajapinnasta määrittelee seuraavat tyypit, joten ne näkyvät editorin automaattisessa täydennyksessä.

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

Skriptin koonnissa käytettävä rajapinta, CCK:n WASM-moduuli 0.0.86, ei sisällä yhtäkään näistä tyypeistä eikä peli tarjoa niille toteutusta. Tyyppeihin viittaava skripti kääntyy Unityssa, mutta koonti epäonnistuu. `CVRCamera.PlayerCamera` aiheuttaa virheen CS0103 (`The name 'CVRCamera' does not exist in the current context`), jonkin näistä tyypeistä käyttö muuttujan tyyppinä aiheuttaa virheen CS0246 ja täydellinen nimi `CVR.CVRCamera` aiheuttaa virheen CS0234. Käytä ominaisuutta `Camera.main` ja oman sisällön kameroita.

## Aiheesta lisää [#related]

Katso [CVR-rajapinta](cvr-bindings.md), [UnityEngine-rajapinta](unity-surface.md) ja [Puuttuvat rajapinnat](not-exposed.md).
