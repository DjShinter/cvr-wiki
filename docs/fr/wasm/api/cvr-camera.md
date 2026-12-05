---
title: Caméras de CVR
description: "Les implémentations vides du CCK pour les caméras gérées par CVR (CVR.CVRCamera, CVRPlayerCamera et CVRPortableCamera), les raisons pour lesquelles elles restent sans effet dans la version actuelle et les API à utiliser à la place."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Pour obtenir la vue du joueur, utilisez `UnityEngine.Camera.main`, qui dispose d’une liaison pour les props et les mondes (voir [ci-dessous](#the-players-view-cameramain)). Pour les caméras de votre propre contenu, utilisez les membres exposés du type `UnityEngine.Camera`.

Le CCK fournit toujours `CVR.CVRCamera` avec `PlayerCamera` et `PortableCamera`. Ni le CCK 4.0.3-Preview.2-WASM ni le jeu (branche public-scripting du 2026-11-28, build 27001621) n’enregistrent de liaisons hôtes pour ces types. Les scripts qui les utilisent compilent, mais aucun appel ne parvient aux caméras du jeu. Attendez le retour des liaisons avant d’utiliser ces types dans vos scripts.

## Déclarations du CCK

Dans le CCK, les implémentations vides de l’espace de noms `CVR` (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` et l’énumération `CVR.CVRCameraRenderingMode`, dans `Assembly-CSharp.dll`) contiennent les déclarations suivantes.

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

La condition `#if !CVR_CLIENT` réserve ces déclarations à la compilation dans l’éditeur. Votre module appelle les fonctions fournies par le module WASM du CCK.

## État dans cette version

Les classes de liaison du CCK et du jeu ne contiennent aucune fonction `CVRCamera`, et le module `CVR` n’expose aucune fonction hôte pour ces caméras. Des versions antérieures contenaient des liaisons de caméra écrites à la main. La réécriture des liaisons pour Preview.3 ne les a pas reprises.

Le jeu contient toujours des classes d’enveloppe dans l’espace de noms `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Lors de l’initialisation du joueur local, `CVRWrappersHelper` affecte `CVRCamera.PlayerCamera` (caméras en mode bureau et en VR) et `CVRCamera.PortableCamera`. Les liaisons de `LocalPlayer.CharacterController` utilisent des enveloppes du même espace de noms. Une prochaine version pourrait exposer les enveloppes de caméra à WASM, mais la version actuelle ne le fait pas.

Si un module importe une fonction de caméra absente du jeu, `WasmVM.FillNonLinkedWithEmptyStubs` la remplace par une implémentation vide qui renvoie des zéros. En pratique, considérez `PlayerCamera` et `PortableCamera` comme `null` et leurs méthodes d’écriture comme sans effet.

## API à utiliser

Pour piloter vos propres caméras, ajoutez un composant `Camera` à votre contenu et utilisez les membres exposés de `UnityEngine.Camera`, notamment ceux qui règlent les plans de découpage, le masque de calques, le mode d’effacement et `targetTexture`. Les méthodes d’écriture exigent que la caméra appartienne à votre contenu. `Camera.Render`, `RenderWithShader`, les méthodes de gestion des tampons de commandes et `RenderToCubemap` sont réservés aux mondes. Consultez la page [Liaisons disponibles](bindings-surface.mdx).

Pour masquer la tête du joueur local dans une caméra de votre contenu, appelez `LocalPlayer.SetHeadHiddenCamera(camera, true)`. Consultez la page [Fonctions hôtes de CVR](cvr-bindings.md#localplayer).

## Vue du joueur avec Camera.main

Les deux éditeurs de liens exposent `UnityEngine.Camera.main` aux scripts de monde et de prop. Cette propriété renvoie la caméra principale du jeu, qui correspond à la vue du joueur local en mode bureau et en VR. En mode bureau, le jeu utilise aussi cette caméra pour orienter son pointeur (`ABI_RC.Core.InteractionSystem.ControllerRay` dans `Assembly-CSharp.dll`). La liaison vérifie le masque de propriétaire `Any` pour une cible statique. Les scripts de monde et de prop passent ce contrôle. Les scripts d’avatar échouent à ce contrôle, comme à tout contrôle d’accès, en raison de leur contexte de propriétaire décrit dans la page [Autorisations](../permissions.md).

La caméra est extérieure à votre contenu, donc sa référence a la portée `ExternalContent`. Depuis un prop, vous pouvez lire `transform.position`, `transform.forward` et `fieldOfView`, ou appeler `ScreenPointToRay` et `ViewportPointToRay`. Toute méthode d’écriture sur cette caméra lève une exception `WasmAccessDeniedException`, car elle exige la portée `Self`. Vérifiez la valeur renvoyée par `Camera.main`. Elle vaut `null` si aucune caméra active ne porte le tag de caméra principale. On ignore si le jeu remplace la caméra principale quand le joueur passe du mode bureau à la VR ou inversement. Si vous gardez sa référence en cache, actualisez-la toutes les secondes ou toutes les deux secondes.

Vous pouvez aussi appeler `Player.GetViewPoint()` sur `LocalPlayer.PlayerObject`. Le point de vue suit l’os de la tête de l’avatar. Pour aligner précisément la visée sur le réticule en mode bureau, utilisez `Camera.main` et gardez le point de vue comme solution de secours. Consultez le [Guide des scripts de props](../prop-scripting.md#aim-from-the-players-view) et la page [Fonctions hôtes de CVR](cvr-bindings.md#avatarpoint).

## Voir aussi

Consultez les pages [Fonctions hôtes de CVR](cvr-bindings.md), [API UnityEngine disponible](unity-surface.md) et [API non exposées](not-exposed.md).
