---
title: CVR:n kamerat
description: "CVR:n hallitsemien kameroiden CCK-tyngät (CVR.CVRCamera, CVRPlayerCamera ja CVRPortableCamera), miksi ne eivät toimi nykyisessä koontiversiossa ja mitä voit käyttää niiden tilalla."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Kun tarvitset pelaajan näkymän, käytä ominaisuutta `UnityEngine.Camera.main`. Se on sidottu esineille ja maailmoille (katso [pelaajan näkymä](#the-players-view-cameramain)). Käytä oman sisältösi kameroille sidottua `UnityEngine.Camera`-tyyppiä.

CCK sisältää edelleen `CVR.CVRCamera`-tyypin ja sen ominaisuudet `PlayerCamera` ja `PortableCamera`. Niille ei kuitenkaan ole isäntäsidontoja CCK:n versiossa 4.0.3-Preview.2-WASM eikä pelin public-scripting-koontiversiossa 2026-11-28 (koontitunnus 27001621). Näitä tyyppejä käyttävät skriptit kääntyvät, mutta isäntä ei yhdistä niitä oikeisiin kameroihin. Odota sidontojen paluuta ennen kuin rakennat toimintoja niiden varaan.

## Tyngän määrittelyt

CCK:n `CVR`-nimiavaruuden tyngät (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` ja luettelotyyppi `CVR.CVRCameraRenderingMode`, kaikki kokoonpanossa `Assembly-CSharp.dll`) sisältävät alla olevat määrittelyt.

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

Kaikki nämä määrittelyt ovat ehdon `#if !CVR_CLIENT` sisällä, joten niitä käytetään vain editorissa käännettäessä. Moduulisi varsinaiset kutsut kohdistuvat CCK:n WASM-moduuliin.

## Tila tässä koontiversiossa

CCK:n ja pelin sidontaluokista puuttuvat `CVRCamera`-funktiot, eikä `CVR`-moduulissa ole kameroiden isäntäfunktioita. Aiemmissa esiversioissa vanhoissa sidontaluokissa oli käsin kirjoitetut kamerasidonnat. Ne jäivät pois, kun sidontaluokat kirjoitettiin uudelleen Preview.3-versiota varten.

Pelin `CVR.Wrappers`-nimiavaruudessa on yhä kameroiden kääreluokat (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Kun peli alustaa paikallisen pelaajan, `CVRWrappersHelper` asettaa ominaisuudet `CVRCamera.PlayerCamera` (työpöytä- ja VR-kamerat) ja `CVRCamera.PortableCamera`. `LocalPlayer.CharacterController`-sidonnat käyttävät saman nimiavaruuden kääreitä. Kameroiden kääreitä voitaisiin käyttää sidonnoissa tulevassa koontiversiossa. Nykyisessä koontiversiossa niitä ei ole julkaistu WASM-skriptien käyttöön.

Jos moduuli tuo kamerafunktion, jota peli ei määrittele, `WasmVM.FillNonLinkedWithEmptyStubs` määrittelee sen nollia palauttavaksi tyngäksi. Käytännössä voit olettaa, että `PlayerCamera` ja `PortableCamera` ovat `null` ja että niiden kirjoitusmetodeilla ei ole vaikutusta.

## Mitä voit käyttää tilalla

Lisää omaan sisältöösi `Camera`-komponentti ja ohjaa sitä sidotuilla `UnityEngine.Camera`-jäsenillä, kuten leikkaustasoilla, Culling Mask- ja Clear Flags -asetuksilla sekä `targetTexture`-ominaisuudella. Kirjoitusmetodit toimivat vain omalla käyttöalueellasi oleville kameroille. `Camera.Render`, `RenderWithShader`, komentopuskurin metodit ja `RenderToCubemap` toimivat vain maailmoissa. Katso [Rajapinnan sidonnat](bindings-surface.mdx).

Jos haluat piilottaa paikallisen pelaajan pään omistamaltasi kameralta, kutsu metodia `LocalPlayer.SetHeadHiddenCamera(camera, true)` (katso [CVR:n isäntäfunktiot](cvr-bindings.md#localplayer)).

## Pelaajan näkymä ja Camera.main

`UnityEngine.Camera.main` on sidottu kummassakin linkittäjässä, joten sekä maailman että esineiden skriptit voivat käyttää sitä. Se palauttaa pelin pääkameran, joka näyttää paikallisen pelaajan näkymän sekä työpöytätilassa että VR:ssä. Peli suuntaa myös oman työpöytätilan osoittimensa pääkamerasta (`ABI_RC.Core.InteractionSystem.ControllerRay`, `Assembly-CSharp.dll`). Sidonta tarkistaa omistajamaskin `Any` staattiselle kohteelle, ja tarkistus onnistuu maailmoissa ja esineissä. Avatarin skriptissä tarkistus epäonnistuu kuten muissakin käyttöoikeustarkistuksen tekevissä kutsuissa. Syy on avatarin omistajakontekstissa, josta kerrotaan sivulla [Käyttöoikeudet](../permissions.md).

Kamera on sisältösi ulkopuolella, joten sen kahvan käyttöalue on `ExternalContent`. Esineen skriptistä voit lukea ominaisuuksia `transform.position`, `transform.forward` ja `fieldOfView` sekä kutsua metodeja `ScreenPointToRay` ja `ViewportPointToRay`. Kameran kirjoitusmetodit aiheuttavat `WasmAccessDeniedException`-poikkeuksen, koska ne vaativat käyttöalueen `Self`. `Camera.main` palauttaa arvon `null`, jos yhtään pääkameraksi merkittyä kameraa ei ole käytössä. Tarkista siis palautusarvo. Vielä ei tiedetä, vaihtuuko pääkameraobjekti, kun pelaaja vaihtaa työpöytätilan ja VR:n välillä. Jos tallennat viitteen välimuistiin, päivitä se sekunnin tai parin välein.

Voit myös kutsua metodia `Player.GetViewPoint()` oliolle `LocalPlayer.PlayerObject`. Katselupiste seuraa avatarin pääluuta. Kun tähtäyksen on vastattava tarkasti työpöytätilan tähtäinristikkoa, käytä `Camera.main`-ominaisuutta ja pidä katselupiste varalla. Katso [Esineiden skriptausopas](../prop-scripting.md#aim-from-the-players-view) ja [CVR:n isäntäfunktiot](cvr-bindings.md#avatarpoint).

## Katso myös

Katso [CVR:n isäntäfunktiot](cvr-bindings.md), [UnityEngine-rajapinta](unity-surface.md) ja [Rajapinnasta puuttuvat jäsenet](not-exposed.md).
