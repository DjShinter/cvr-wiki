---
title: CVR:n kamerat
description: "CCK:n kameratyypit CVR.CVRCamera, CVRPlayerCamera ja CVRPortableCamera ovat nykyisessä buildissa pelkkiä tynkiä. Sivulla kuvataan, miksi ne eivät toimi ja mitkä kamerarajapinnat ovat käytettävissä."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Hae pelaajan näkymää vastaava kamera ominaisuudella `UnityEngine.Camera.main`, joka on käytettävissä propien skripteissä ja maailmaskripteissä (katso [pelaajan näkymä](#the-players-view-cameramain)). Ohjaa skriptin omaan sisältöön kuuluvia kameroita `UnityEngine.Camera`-tyypin sidonnoilla.

CCK:ssa on yhä `CVR.CVRCamera`-tyyppi ominaisuuksineen `PlayerCamera` ja `PortableCamera`. CCK:n versiossa 4.0.3-Preview.2-WASM ei kuitenkaan ole niille isäntäsidontoja, eikä peli rekisteröi niitä public-scripting-haaran 8.12.2026 päivätyssä buildissa (koontitunnus 27217775, skriptausta tukeva vakaa 2026.4.0-julkaisu). Vaikka näitä tyyppejä käyttävät skriptit kääntyvät, isäntä ei kytke kutsuja pelin kameroihin. Odota sidontojen palautumista ennen kuin toteutat näihin tyyppeihin perustuvia toimintoja.

## Tynkämäärittelyt [#what-the-stub-declares]

CCK määrittelee `CVR`-nimiavaruudessa tyngät `CVR.CVRCamera`, `CVR.CVRPlayerCamera` ja `CVR.CVRPortableCamera` sekä luettelotyypin `CVR.CVRCameraRenderingMode`. Ne ovat kaikki CCK:n `Assembly-CSharp.dll`-kokoonpanossa.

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

Ehto `#if !CVR_CLIENT` rajaa nämä määrittelyt editorissa tehtävään käännökseen. Skriptin moduuli käyttää varsinaisiin kutsuihin CCK:n WASM-moduulia.

## Kamerasidontojen tila nykyisessä buildissa [#status-in-this-build]

Sekä CCK:n että pelin sidontaluokista puuttuvat `CVRCamera`-funktiot, eikä `CVR`-moduuli tarjoa kameroille isäntäfunktioita. Aiemmissa esiversioissa kamerasidonnat oli kirjoitettu käsin vanhoihin sidontaluokkiin, mutta ne jäivät pois, kun sidontaluokat kirjoitettiin uudelleen Preview.3-versiota varten.

Pelin `CVR.Wrappers`-nimiavaruudessa on yhä kameroita varten määritellyt tyypit (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Kun peli alustaa paikallisen pelaajan, `CVRWrappersHelper` asettaa ominaisuudet `CVRCamera.PlayerCamera` (työpöytä- ja VR-kamerat) ja `CVRCamera.PortableCamera`. Saman nimiavaruuden kääreitä käytetään `LocalPlayer.CharacterController`-sidonnoissa. Kameroiden kääreisiin voisi lisätä sidonnat tulevassa buildissa, mutta tällä hetkellä kääreet eivät ole WASM-skriptien käytettävissä.

Kun moduuli tuo kamerafunktion, jota pelissä ei ole määritelty, `WasmVM.FillNonLinkedWithEmptyStubs` luo funktion tilalle nollia palauttavan tyngän. Oleta käytännössä, että ominaisuuksien `PlayerCamera` ja `PortableCamera` arvo on `null` ja ettei kirjoitusmetodien kutsuilla ole vaikutusta.

## Omien kameroiden ohjaus [#what-to-use-instead]

Lisää skriptin omaan sisältöön `Camera`-komponentti ja ohjaa sitä `UnityEngine.Camera`-tyypin sidotuilla jäsenillä. Niillä voi esimerkiksi säätää leikkaustasoja, Culling Mask ja Clear Flags -asetuksia sekä `targetTexture`-ominaisuutta. Kirjoitusmetodit toimivat vain kameroille, jotka kuuluvat skriptin omaan käyttöalueeseen. Metodeja `Camera.Render`, `RenderWithShader` ja `RenderToCubemap` sekä komentopuskurin metodeja voi käyttää vain maailmoissa. Lisätietoa on sivulla [Rajapinnan sidonnat](bindings-surface.mdx).

Piilota paikallisen pelaajan pää skriptin omaan sisältöön kuuluvalta kameralta kutsulla `LocalPlayer.SetHeadHiddenCamera(camera, true)` (katso [CVR:n isäntäfunktiot](cvr-bindings.md#localplayer)).

## Pelaajan näkymä ja Camera.main [#the-players-view-cameramain]

Molemmissa linkittäjissä on sidonta ominaisuudelle `UnityEngine.Camera.main`, joten sitä voi käyttää sekä maailmaskripteissä että propien skripteissä. Ominaisuus palauttaa pelin pääkameran, joka näyttää paikallisen pelaajan näkymän työpöytätilassa ja VR:ssä. Pelin oma työpöytätilan osoitin suunnataan samasta kamerasta (`ABI_RC.Core.InteractionSystem.ControllerRay` kokoonpanossa `Assembly-CSharp.dll`). Sidonta tekee staattiselle kohteelle omistajuustarkistuksen maskilla `Any`, ja tarkistus onnistuu maailmoissa ja propeissa. Avatarin skriptissä tarkistus epäonnistuu omistajakontekstin vuoksi, kuten kaikissa käyttöoikeudet tarkistavissa kutsuissa. Rajoitus on kuvattu sivulla [Käyttöoikeudet ja pääsynhallinta](../permissions.md).

Koska pääkamera ei kuulu skriptin omaan sisältöön, sen kahvan käyttöalue on `ExternalContent`. Propin skripti voi lukea ominaisuuksien `transform.position`, `transform.forward` ja `fieldOfView` arvot sekä kutsua metodeja `ScreenPointToRay` ja `ViewportPointToRay`. Kaikki kameran kirjoitusmetodit aiheuttavat `WasmAccessDeniedException`-poikkeuksen, sillä ne edellyttävät käyttöaluetta `Self`. Tarkista, palauttaako `Camera.main` arvon `null`, sillä näin käy, jos yksikään pääkameraksi merkitty kamera ei ole käytössä. Vielä ei ole varmistettu, vaihtuuko pääkameran objekti pelaajan siirtyessä työpöytätilasta VR:ään tai takaisin. Päivitä siksi välimuistiin tallennettu viite sekunnin tai parin välein.

Toinen tapa on hakea katselupiste kutsumalla metodia `Player.GetViewPoint()` objektilla `LocalPlayer.PlayerObject`. Koska katselupiste seuraa avatarin pääluuta, käytä `Camera.main`-ominaisuutta ensisijaisesti, kun tähtäyksen on osuttava tarkasti työpöytätilan tähtäinristikon osoittamaan kohtaan. Käytä katselupistettä varalla. Katso [Propien skriptausopas](../prop-scripting.md#aim-from-the-players-view) ja [CVR:n isäntäfunktiot](cvr-bindings.md#avatarpoint).

## Aiheesta lisää [#related]

Rajapintojen kattavuudesta on lisätietoa sivuilla [CVR:n isäntäfunktiot](cvr-bindings.md), [UnityEngine-rajapinta](unity-surface.md) ja [Puuttuvat rajapinnat](not-exposed.md).
