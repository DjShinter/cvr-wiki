---
title: CVR-kameraer
description: "Bruk Camera.main for spillerens kamerabilde og Camera-komponenter for alt annet. CVR.CVRCamera-typene CCK viser, kan ikke brukes i denne builden."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

Bruk `UnityEngine.Camera.main` når du skal sikte fra spillerens synsvinkel eller finne ut hvor spilleren ser. For egne kameraer, for eksempel et overvåkingskamera eller et speilkamera, legger du en `Camera` i innholdet ditt og styrer den med Unity-medlemmene som har bindinger. CCK viser også klassen `CVR.CVRCamera` med `PlayerCamera` og `PortableCamera` i Unity, men skript som bruker klassen, kan ikke bygges.

## Spillerens kamerabilde med Camera.main [#the-players-view-cameramain]

`Camera.main` fungerer i verdensskript og propskript og returnerer spillets hovedkamera, som spilleren ser gjennom. Spillet sender sine egne stråler fra skjermposisjoner ut fra dette kameraet. Hver klient får sin egen spillers kamera, så hver kopi av en prop følger synsvinkelen til spilleren på den aktuelle klienten. I avatarskript kaster kallet et unntak, i likhet med alle kall med tilgangskontroll i den gjeldende spillbuilden.

Kameraet ligger utenfor skriptets eget innhold, så skriptet kan lese verdier fra det, men kan ikke endre det. Et propskript kan lese `transform.position`, `transform.forward` og `fieldOfView` eller kalle `ScreenPointToRay` og `ViewportPointToRay`. Alle settere på kameraet kaster et unntak med meldingen `... requires Self scope, the target object is ExternalContent.`

`Camera.main` returnerer `null` når ingen aktiverte kameraer har taggen for hovedkameraet. Sjekk dette, og hent kameraet på nytt hvert eller annethvert sekund i stedet for å beholde samme referanse for alltid.

Dette propskriptet holder objektet svevende to meter foran den lokale spilleren, slik at det peker dit spilleren ser.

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

Hver klient flytter proppen foran sin egen spiller, så spillerne ser den på ulike steder. Send resultatet over [Nettverk](../networking.md) fra kopien på klienten til spilleren som satte ut proppen, dersom alle skal se denne spillerens sikteretning.

En annen måte å finne ut hvor en spiller ser, er å bruke `Player.GetViewPoint()`. Metoden følger avatarens hodebein i stedet for kameraet og fungerer også for spillere på andre klienter. Bruk helst `Camera.main` når sikteretningen må samsvare med trådkorset i skrivebordsmodus, og synspunktet for andre spillere (se [AvatarPoint](cvr-bindings.md#avatarpoint) og [veiledningen for propskript](../prop-scripting.md)).

## Kameraer i eget innhold [#cameras-in-your-own-content]

En `Camera` i verdenen eller proppen din er en del av skriptets eget innhold. Du kan derfor endre kameraets klippeplan, Culling Mask, Clear Flags, synsvinkel og `targetTexture` fra et skript. Dette kan også gjøres i propper. Bare verdensskript kan starte gjengivelsen manuelt. `Camera.Render`, `RenderWithShader`, `RenderToCubemap` og kommandobuffermetodene har ingen virkning i propper (se [Medlemmer bare for verdensskript](unity-surface.md#world-only-members)).

Hvis du vil skjule hodet på den lokale avataren i bildet fra et slikt kamera, kall `LocalPlayer.SetHeadHiddenCamera(camera, true)` (se [LocalPlayer](cvr-bindings.md#localplayer)). Kameraet må ligge i skriptets eget innhold, og kallet fungerer i verdensskript og propskript.

## CVR.CVRCamera i CCK [#cvrcvrcamera-in-the-cck]

Versjonen av API-et som CCK bruker i Unity, deklarerer disse typene. De dukker derfor opp i editorens autofullføring.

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

API-et som skriptet bygges mot, CCK WASM-modul 0.0.86, inneholder ingen av typene, og spillet tilbyr ingen funksjonalitet for dem. Et skript som bruker navnene, kompileres i Unity, men byggingen mislykkes. `CVRCamera.PlayerCamera` gir CS0103 (`The name 'CVRCamera' does not exist in the current context`), en variabel av en av disse typene gir CS0246, og det fullstendige navnet `CVR.CVRCamera` gir CS0234. Bruk `Camera.main` og egne kameraer.

## Relaterte sider [#related]

Se [CVR-API](cvr-bindings.md), [Bindingsoversikt for UnityEngine](unity-surface.md) og [API-er som ikke er tilgjengelige](not-exposed.md).
