---
title: CVR-kameraer
description: "Brug Camera.main til spillerens udsyn og Camera-komponenter til resten. CVR.CVRCamera-typerne, som CCK viser, virker ikke i dette build."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

Brug `UnityEngine.Camera.main` for at sigte ud fra spillerens udsyn eller aflæse blikretningen. Til dine egne kameraer, f.eks. til en overvågningsskærm eller et spejl, skal du placere en `Camera`-komponent i dit indhold og styre den med de bundne Unity-medlemmer. CCK viser også klassen `CVR.CVRCamera` med `PlayerCamera` og `PortableCamera` i Unity, men buildet mislykkes, hvis et script bruger klassen.

## Spillerens udsyn via Camera.main [#the-players-view-cameramain]

`Camera.main` virker i verdensscripts og propscripts og returnerer spillets hovedkamera, som spilleren ser igennem. Spillet bruger også kameraet som udgangspunkt for sine egne stråler gennem skærmen. Hver klient får sin egen spillers kamera, så hver kopi af en prop følger udsynet for spilleren ved den pågældende computer. I avatarscripts udløser kaldet en undtagelse, ligesom alle kald med adgangskontrol i det aktuelle klientbuild.

Kameraet ligger uden for dit eget indhold og er derfor skrivebeskyttet. Et propscript kan aflæse `transform.position`, `transform.forward` og `fieldOfView` samt kalde `ScreenPointToRay` og `ViewportPointToRay`. Alle kameraets skrivemetoder udløser en undtagelse med meddelelsen `... requires Self scope, the target object is ExternalContent.`

`Camera.main` returnerer `null`, når intet aktiveret kamera er markeret som hovedkamera. Kontrollér returværdien, og hent kamerareferencen på ny med et eller to sekunders mellemrum, så den løbende opdateres.

Dette propscript lader sit objekt svæve to meter foran den lokale spiller i den retning, spilleren kigger, og drejer objektet efter blikretningen:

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

Hver klient flytter proppen hen foran sin egen spiller, så hver spiller ser proppen forskelligt. Send resultatet via [Netværk](../networking.md) fra kopien hos spilleren, der spawnede proppen, hvis alle skal se dennes sigteretning.

Du kan også finde en spillers blikretning med `Player.GetViewPoint()`, som følger avatarens hovedknogle i stedet for kameraet og også virker for andre spillere end den lokale. Brug helst `Camera.main`, når sigtet skal flugte med sigtekornet i skrivebordstilstand, og brug synspunktet for andre spillere (se [AvatarPoint](cvr-bindings.md#avatarpoint) og [Guiden til propscripts](../prop-scripting.md)).

## Kameraer i dit eget indhold [#cameras-in-your-own-content]

En `Camera`-komponent i din verden eller prop er en del af dit eget indhold, så scriptet kan indstille kameraets klippeplaner, culling mask, flag til rydning, synsvinkel og `targetTexture`. Det gælder også for props. Manuel rendering er forbeholdt verdener. `Camera.Render`, `RenderWithShader`, `RenderToCubemap` og metoderne til kommandobuffere har ingen virkning i props (se [Medlemmer forbeholdt verdener](unity-surface.md#world-only-members)).

Kald `LocalPlayer.SetHeadHiddenCamera(camera, true)` for at skjule din egen avatars hoved i visningen fra et sådant kamera (se [LocalPlayer](cvr-bindings.md#localplayer)). Kameraet skal ligge i dit eget indhold, og kaldet virker i verdensscripts og propscripts.

## CVR.CVRCamera i CCK [#cvrcvrcamera-in-the-cck]

CCK's udgave af API'et til Unity deklarerer disse typer, så de vises i editorens autofuldførelse:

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

API'et, som scriptet bygges med, CCK's WASM-modul 0.0.86, indeholder ingen af typerne, og spillet stiller heller ingen tilhørende funktioner til rådighed. Et script, der nævner typerne, kompileres i Unity, men buildet mislykkes. `CVRCamera.PlayerCamera` giver CS0103 (`The name 'CVRCamera' does not exist in the current context`), en variabel af en af disse typer giver CS0246, og det fulde navn `CVR.CVRCamera` giver CS0234. Brug i stedet `Camera.main` og dine egne kameraer.

## Relaterede sider [#related]

Se [CVR-API](cvr-bindings.md), [UnityEngine-grænsefladen](unity-surface.md) og [API'er uden bindinger](not-exposed.md).
