---
title: Caméras de CVR
description: "Camera.main donne la vue du joueur, les composants Camera servent aux autres usages. Les types CVR.CVRCamera du CCK sont inutilisables dans cette version."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

Pour viser depuis le point de vue du joueur ou connaître la direction de son regard, utilisez `UnityEngine.Camera.main`. Pour les caméras propres au contenu, par exemple celle d’un écran de surveillance ou d’un miroir, ajoutez un composant `Camera` au contenu et pilotez-le avec les membres exposés de l’API Unity. Le CCK présente aussi dans Unity une classe `CVR.CVRCamera` avec les propriétés `PlayerCamera` et `PortableCamera`, mais la compilation par le CCK échoue si le script utilise cette classe.

## Vue du joueur avec Camera.main [#the-players-view-cameramain]

`Camera.main` fonctionne dans les scripts de monde et de prop et renvoie la caméra principale du jeu, celle qui correspond à la vue du joueur. Le jeu lance également ses rayons à l’écran depuis cette caméra. Chaque client obtient la caméra de son propre joueur. Dans un prop, chaque copie du script suit donc la vue du joueur sur le client où elle s’exécute. Dans les scripts d’avatar, l’appel lève une exception, comme tout appel soumis à un contrôle d’accès dans la version actuelle du jeu.

La caméra est extérieure au contenu du script et accessible en lecture seule. Un script de prop peut lire `transform.position`, `transform.forward` et `fieldOfView` ou appeler `ScreenPointToRay` et `ViewportPointToRay`. Tout appel à un accesseur en écriture sur cette caméra lève une exception avec le message `... requires Self scope, the target object is ExternalContent.`

`Camera.main` renvoie `null` lorsqu’aucune caméra activée ne porte le tag de caméra principale. Vérifiez ce cas et recherchez de nouveau la caméra toutes les secondes ou toutes les deux secondes pour éviter de conserver indéfiniment la même référence.

Ce script de prop maintient son objet à deux mètres devant le joueur local, dans la direction de son regard, et l’oriente dans cette même direction :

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

Chaque client déplace le prop devant son propre joueur. Chaque joueur le voit donc à un endroit différent. Si tous doivent voir la direction visée par le joueur qui a fait apparaître le prop, transmettez le résultat sur le [réseau](../networking.md) depuis la copie du script sur le client de ce joueur.

Une autre méthode pour connaître la direction du regard d’un joueur est `Player.GetViewPoint()`, qui suit l’os de la tête de l’avatar plutôt que la caméra et fonctionne aussi pour les joueurs distants. Privilégiez `Camera.main` lorsque la visée doit coïncider avec le réticule en mode bureau et utilisez le point de vue pour les autres joueurs (voir [AvatarPoint](cvr-bindings.md#avatarpoint) et le [Guide des scripts de props](../prop-scripting.md)).

## Caméras propres au contenu [#cameras-in-your-own-content]

Un composant `Camera` placé dans le monde ou le prop auquel appartient le script fait partie du contenu propre au script. Il est donc possible de régler ses plans de découpage, son masque de calques, son mode d’effacement, son champ de vision et `targetTexture` depuis un script, y compris dans un prop. Le déclenchement manuel du rendu est réservé aux mondes. Les appels à `Camera.Render`, `RenderWithShader`, `RenderToCubemap` et aux méthodes de gestion des tampons de commandes restent sans effet dans les props (voir [Membres réservés aux mondes](unity-surface.md#world-only-members)).

Pour que la tête de l’avatar local n’apparaisse pas dans l’image rendue par une telle caméra, appelez `LocalPlayer.SetHeadHiddenCamera(camera, true)` (voir [LocalPlayer](cvr-bindings.md#localplayer)). La caméra doit appartenir au contenu du script et l’appel fonctionne dans les scripts de monde et de prop.

## CVR.CVRCamera dans le CCK [#cvrcvrcamera-in-the-cck]

La version de l’API fournie par le CCK dans Unity déclare les types suivants, qui apparaissent donc dans les suggestions d’autocomplétion de l’éditeur :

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

L’API utilisée pour compiler le script avec le CCK, celle du module WASM 0.0.86, ne contient aucun de ces types et le jeu n’expose aucune fonctionnalité correspondante. Un script qui les mentionne compile dans Unity, puis la compilation par le CCK échoue : `CVRCamera.PlayerCamera` produit l’erreur CS0103 (`The name 'CVRCamera' does not exist in the current context`), une variable de l’un de ces types produit l’erreur CS0246 et le nom qualifié complet `CVR.CVRCamera` produit l’erreur CS0234. Utilisez plutôt `Camera.main` et les caméras propres au contenu.

## Pages associées [#related]

Voir [API CVR](cvr-bindings.md), [API UnityEngine disponible](unity-surface.md) et [API non exposées](not-exposed.md).
