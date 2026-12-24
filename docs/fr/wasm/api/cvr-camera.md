---
title: Caméras de CVR
description: "Les API d’accès aux caméras gérées par CVR dans la version actuelle, où les implémentations vides du CCK (CVR.CVRCamera, CVRPlayerCamera et CVRPortableCamera) sont dépourvues de liaisons hôtes."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Pour accéder à la vue du joueur, utilisez `UnityEngine.Camera.main`, accessible aux scripts de monde et de prop (voir la [section sur la vue du joueur](#the-players-view-cameramain)). Les caméras qui font partie du contenu se pilotent au moyen des membres exposés du type `UnityEngine.Camera`.

Le CCK fournit encore `CVR.CVRCamera` avec les propriétés `PlayerCamera` et `PortableCamera`. En l’absence de liaisons hôtes dans le CCK 4.0.3-Preview.2-WASM comme dans le jeu (build 27217775 du 8 décembre 2026, branche public-scripting, version stable 2026.4.0 avec prise en charge des scripts), les scripts qui utilisent ces types compilent, mais leurs appels n’atteignent pas les caméras du jeu. Attendez que ces liaisons soient rétablies avant de développer des fonctionnalités qui en dépendent.

## Déclarations du CCK [#what-the-stub-declares]

Dans l’espace de noms `CVR` du CCK, les classes `CVR.CVRCamera`, `CVR.CVRPlayerCamera` et `CVR.CVRPortableCamera` ont des implémentations vides. Leurs déclarations, ainsi que celle de l’énumération `CVR.CVRCameraRenderingMode`, figurent dans `Assembly-CSharp.dll`.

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

Ces déclarations figurent toutes sous la condition `#if !CVR_CLIENT`, qui les réserve à la compilation dans l’éditeur. À l’exécution, le module du script appelle les fonctions fournies par le module WASM du CCK.

## Disponibilité dans cette version [#status-in-this-build]

Les classes de liaison du CCK et du jeu sont dépourvues de fonctions `CVRCamera`, et le module `CVR` n’expose aucune fonction hôte pour ces caméras. Les anciennes versions de prévisualisation comportaient des liaisons de caméra écrites à la main que la réécriture des classes de liaison pour Preview.3 n’a pas reprises.

Le jeu conserve les enveloppes de caméra de l’espace de noms `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Lorsque le jeu initialise le joueur local, `CVRWrappersHelper` renseigne les propriétés `CVRCamera.PlayerCamera` pour le mode bureau et la VR, ainsi que `CVRCamera.PortableCamera`. Les liaisons de `LocalPlayer.CharacterController` s’appuient sur des enveloppes du même espace de noms. Une version ultérieure pourrait aussi s’appuyer sur les enveloppes de caméra pour exposer ces fonctions à WASM, qui n’y a actuellement pas accès.

Lorsqu’un module importe une fonction de caméra que le jeu ne définit pas, `WasmVM.FillNonLinkedWithEmptyStubs` fournit à sa place une implémentation vide qui renvoie des zéros. En pratique, considérez que `PlayerCamera` et `PortableCamera` valent `null` et que les appels à leurs méthodes d’écriture restent sans effet.

## Caméras du contenu [#what-to-use-instead]

Ajoutez un composant `Camera` au contenu et pilotez-le avec les membres exposés de `UnityEngine.Camera`, notamment pour régler les plans de découpage, le masque de calques, le mode d’effacement et `targetTexture`. Les accesseurs en écriture exigent que la caméra appartienne au contenu où s’exécute le script. Les appels à `Camera.Render`, à `RenderWithShader`, aux méthodes de gestion des tampons de commandes et à `RenderToCubemap` sont réservés aux mondes. La page [Liaisons disponibles](bindings-surface.mdx) répertorie les membres exposés.

Pour que la tête du joueur local n’apparaisse pas dans l’image d’une caméra du même contenu que le script, appelez `LocalPlayer.SetHeadHiddenCamera(camera, true)`, décrit sur la page [Fonctions hôtes de CVR](cvr-bindings.md#localplayer).

## Vue du joueur avec Camera.main [#the-players-view-cameramain]

Les deux éditeurs de liens exposent `UnityEngine.Camera.main` aux scripts de monde et de prop. Cette propriété renvoie la caméra principale du jeu, qui correspond à la vue du joueur local en mode bureau comme en VR. En mode bureau, cette caméra sert aussi de point de départ à la visée du pointeur du jeu (`ABI_RC.Core.InteractionSystem.ControllerRay` dans `Assembly-CSharp.dll`). La liaison contrôle le masque de propriétaire `Any` sur une cible statique, ce qui autorise les appels des scripts de monde et de prop. Comme pour tout appel soumis à un contrôle d’accès, le contexte de propriétaire des scripts d’avatar entraîne un refus, selon la règle décrite dans la page [Autorisations](../permissions.md).

La référence de la caméra a la portée `ExternalContent`, car la caméra ne fait pas partie du contenu où s’exécute le script. Un script de prop peut lire `transform.position`, `transform.forward` et `fieldOfView`, ou appeler `ScreenPointToRay` et `ViewportPointToRay`. Toute écriture sur cette caméra par un accesseur lève une exception `WasmAccessDeniedException`, car ces accesseurs exigent la portée `Self`.

Vérifiez si `Camera.main` renvoie `null`, ce qui arrive lorsqu’aucune caméra activée ne porte le tag de caméra principale. Il reste à confirmer si le jeu remplace l’objet de la caméra principale au passage du mode bureau à la VR ou inversement. Si la référence est mise en cache, actualisez-la toutes les secondes ou toutes les deux secondes.

Un script peut aussi appeler `Player.GetViewPoint()` sur `LocalPlayer.PlayerObject`. Le point de vue obtenu suit l’os de la tête de l’avatar, indépendamment de la caméra. Si la visée doit coïncider avec le réticule en mode bureau, privilégiez `Camera.main` et gardez le point de vue comme solution de secours. Le [Guide des scripts de props](../prop-scripting.md#aim-from-the-players-view) et la page [Fonctions hôtes de CVR](cvr-bindings.md#avatarpoint) détaillent ces possibilités.

## Pages associées [#related]

Les pages [Fonctions hôtes de CVR](cvr-bindings.md), [API UnityEngine disponible](unity-surface.md) et [API non exposées](not-exposed.md) complètent cette référence.
