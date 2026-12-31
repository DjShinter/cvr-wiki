---
title: "UnityEngine-sidonnat"
description: "Unity-tyypit, joita ChilloutVR:n Lua voi käyttää UnityEngine-, UnityEngine.AI- ja UnityEngine.UI-moduulien kautta."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Suurin osa skriptin toiminnasta skenessä tapahtuu näiden kolmen moduulin kautta. `require("UnityEngine")` tarjoaa Unityn perustyypit (matemaattiset tietuerakenteet, GameObject-objektit sekä renderöinnin, animaation, fysiikan, äänen ja hiukkasten tyypit), `require("UnityEngine.AI")` navigointityypit ja `require("UnityEngine.UI")` uGUI-komponentit. Jäsenten nimet vastaavat Unityn nimiä, joten niiden toiminta selviää Unityn omasta dokumentaatiosta. Skripti voi lukea kaikkien sellaisten objektien jäseniä, joihin sillä on pääsy. Kirjoitusmetodit ja useimmat tilaa muuttavat metodit toimivat kuitenkin vain skriptin omaan sisältöön kuuluvissa objekteissa ([Konteksti ja käyttöoikeudet](./context-and-permissions#reading-and-changing-objects) luettelee poikkeukset).

Kustakin Unity-tyypistä on käytettävissä vain osa. Taulukoissa esitellään useimpien skriptien tarvitsemat jäsenet, ja osa metodien ylikuormituksista on jätetty pois. Jos jäsen ei ole käytettävissä, sen käyttö aiheuttaa virheen. Peli käyttää Unity 6:ta, joten Luassa on käytössä sen mukaiset nimet, kuten `Rigidbody.linearVelocity`, `linearDamping` ja `angularDamping` (vanhat nimet `velocity`, `drag` ja `angularDrag` toimivat edelleen rinnakkaisniminä), sekä uudempia jäseniä, kuten `GetEntityId` ja `Time.timeAsRational`. [Sidontaluettelo](./bindings) kuvaa arvojen, operaattorien ja konstruktorien toiminnan, ja [Konteksti ja käyttöoikeudet](./context-and-permissions) esittelee käyttöoikeussäännöt.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Tämä on moduuleista laajin, joten kukin taulukon rivi esittelee tyypin keskeiset jäsenet. Neljä tyyppiä toimii vain maailmaskripteissä: `Mesh`, `MeshFilter`, `CharacterController` ja `RenderSettings`. Avatarin tai propin skriptissä niiden käyttö aiheuttaa aina virheen.

### Matematiikan ja geometrian perustyypit (tietuerakenteet) [#core-math--geometry-structs]

Nämä ovat arvotyyppejä, joten arvoa luettaessa saadaan siitä kopio. Luo instanssi kutsumalla tyyppiä esimerkiksi muodossa `UnityEngine.Vector3(x, y, z)` tai vastaavalla funktiolla, kuten `UnityEngine.NewVector3(x, y, z)` tai `UnityEngine.NewQuaternion(x, y, z, w)`.

| Sidottu tyyppi | Jäsenet |
| --- | --- |
| `Vector2` | `x` ja `y` sekä laskutoimitukset, pistetulo, lineaarinen interpolointi ja pituus. |
| `Vector2Int` | Kaksiulotteinen kokonaislukuvektori. |
| `Vector3` | `x`, `y` ja `z` sekä kattavat matemaattiset toiminnot (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Kolmiulotteinen kokonaislukuvektori. |
| `Vector4` | `x`, `y`, `z` ja `w` sekä lineaarinen interpolointi, projektio, pistetulo ja etäisyys. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse` ja `RotateTowards`. |
| `Matrix4x4` | 4x4-matriisin perustoiminnot. |
| `Color` | `r`, `g`, `b`, `a`; `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Väri, jonka kanavien arvot ovat tavun kokoisia. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Kokonaislukukoordinaatteihin perustuva suorakulmio. |
| `RectOffset` | Vasen, oikea, ylä- ja alamarginaali. |
| `Bounds` | Koordinaattiakselien suuntainen rajauslaatikko (`center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`). |
| `BoundsInt` | Kokonaislukukoordinaatteihin perustuva koordinaattiakselien suuntainen rajauslaatikko (AABB). |
| `BoneWeight` | Luustoon sidotun meshin luupainojen monikko. |
| `BoundingSphere` | Keskipiste ja säde. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Törmäyksen kosketuspiste (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Fysiikkanivelten parametrien tietuerakenteet. |
| `ArticulationDrive` | Nivelketjun ohjausparametrit. |
| `SphericalHarmonicsL2` | Ympäristövalon luotaimen kertoimet. |
| `WheelHit` | WheelCollider-komponentin kosketustiedot maasta. |
| `LayerMask` | Tasojen bittimaskien aputoiminnot. |

### Staattiset aputoiminnot [#static-helpers]

Näitä käytetään moduulin ainoan instanssin kautta, esimerkiksi muodossa `UnityEngine.Mathf.Sin(x)`.

| Sidottu tyyppi | Jäsenet |
| --- | --- |
| `Mathf` | Kaikki Unityn `Mathf`-tyypin staattiset jäsenet, esimerkiksi `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` ja `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity` ja `AllLayers`. `IgnoreLayerCollision` toimii vain maailmaskripteissä. Kun `Raycast`-kutsulle annetaan sijainti ja suunta, se ottaa argumentit `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` ja palauttaa osumaa ilmaisevan lipun sekä `RaycastHit`-tietuerakenteen. |
| `Graphics` | Tekstuurien kohteeseen piirtämisen ja muiden piirtotoimintojen apumetodit. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Humanoidirigin Transform-komponenttien optimointi ja optimoinnin purkaminen. |
| `AudioRenderer`, `AudioSettings` | Toistoasetukset. |
| `RenderSettings` | Vain maailmaskripteissä. `skybox`, ympäristövalo (`ambientLight`, `ambientMode` ja niihin liittyvät jäsenet) sekä sumu (`fog`, `fogColor`, `fogDensity` ja niihin liittyvät jäsenet). |
| `Compass` | Mobiililaitteen kompassi. Saatavilla, mutta ei välttämättä toimi tietokoneella. |

### GameObject-hierarkia, komponentit ja Transformit [#gameobject-tree-components-transforms]

| Sidottu tyyppi | Keskeiset jäsenet |
| --- | --- |
| `UnityEngine.Object` | Kaikkien Unity-objektien kantatyyppi, jonka jäseniä ovat `name`, `GetInstanceID`, `GetEntityId` ja `ToString` sekä yhtäsuuruusvertailu. `Destroy` ei ole käytettävissä, joten piilota objektit kutsulla `SetActive(false)`. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents` ja `TryGetComponent`. `AddComponent` ei ole käytettävissä. Komponenttihakuun annetaan tyypin nimi. Katso [komponenttien aputoiminnot](./bindings#component-helpers). `UnityEngine.GameObject(name)` luo objektin. `Instantiate` ja `CreatePrimitive` toimivat vain maailmaskripteissä. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Lisäksi `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin` ja `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Kantaluokkien jäsenet, lähinnä `gameObject`, `transform` ja `enabled` sekä yhtäsuuruusvertailu. |

### Renderöinti ja mesh [#rendering--mesh]

| Sidottu tyyppi | Huomioita |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows` ja `shadowCastingMode`. Tyypillä `SkinnedMeshRenderer` on lisäksi jäsenet `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` ja `bones`. Materiaalia voi muuttaa vain skriptin omaan sisältöön kuuluvissa renderöijissä. |
| `Mesh` | Vain maailmaskripteissä. `vertices`, `normals`, `tangents`, `uv`:sta `uv8`:aan, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds` ja `Clear`. Luo mesh kutsulla `UnityEngine.Mesh()`. Esimerkissä [Meshin luominen ajon aikana](../examples/runtime-mesh-gen) luodaan kuutio. |
| `MeshFilter` | Vain maailmaskripteissä. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword` ja `DisableKeyword`. Materiaaleja ei voi luoda Luasta. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode` ja `wrapMode`. Tyypillä `Texture2D` on lisäksi jäsenet `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` ja `Apply`. Luasta voi luoda vain tyyppejä `Cubemap` ja `CubemapArray`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint` ja `ViewportToWorldPoint` sekä useita vain luettavia renderöintiominaisuuksia. `GetSkyboxMaterial` toimii vain maailmaskripteissä. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Karsintaprosessin parametrien tietuerakenne. |

### Animaatio [#animation]

| Sidottu tyyppi | Huomioita |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Vanhan animaatiojärjestelmän komponentti (play, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Vanhan animaatiojärjestelmän tila. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Animator-ohjainten resurssit. Korvaavien animaatioleikkeiden ohjaimessa on indeksoija `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Humanoid-avatarin resurssi ja maski. |
| `Motion` | Blend Tree -liikkeiden kantatyyppi. |

Myös tietuerakenteet `AnimatorClipInfo`, `AnimatorStateInfo` ja `AnimatorTransitionInfo` ovat käytettävissä sidontojen kautta. Animator-kyselyt palauttavat näitä arvotyyppejä.

### Fysiikka [#physics]

| Sidottu tyyppi | Huomioita |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Nivelketjun ohjaimen ja nivelten asetukset sekä `linearVelocity` ja `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial` ja `bounds` sekä tyyppikohtaiset kokokentät (`size`, `radius`, `center`, `height`). `CharacterController` toimii vain maailmaskripteissä. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Fysiikkanivelten tavalliset jäsenet (`connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`) sekä akselikohtaiset ohjaimet. |
| `Collision`, `Collision2D` | Törmäyksen tiedot (`relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`). |
| `Cloth` | Kankaan simulointikomponentti. |
| `ConstantForce`, `ConstantForce2D` | Kohdistaa jatkuvan voiman. |
| `PhysicsMaterial2D` | 2D-fysiikkamateriaali. |
| `PhysicsUpdateBehaviour2D` | 2D-fysiikan vaikutuskomponenttien kantatyyppi. |

### 2D-fysiikka [#physics-2d]

| Sidottu tyyppi | Huomioita |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | 2D-nivelten kantatyypit. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | 2D-fysiikan alueelliset vaikutuskomponentit. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-törmäyttimien jäsenet `size`, `radius` ja `edgeRadius` sekä kosketuskyselyt. |

### Ääni [#audio]

| Sidottu tyyppi | Huomioita |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Itse komponentin jäsenet (`enabled`, `velocityUpdateMode`). Kuuntelijan globaali äänenvoimakkuus ei ole käytettävissä. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Alueen tilakaiun esiasetus. |
| `AudioBehaviour` | Kantaluokka. |

### Hiukkaset [#particles]

Tyypin `ParticleSystem` mukana ovat seuraavat moduulityypit: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` ja `VelocityOverLifetimeModule`. Kukin vastaa samannimistä Unityn moduulia ja tarjoaa sen vaihtovalinnat ja käyrät käyttöön.

### Muut tyypit, skene ja resurssit [#misc--scene--assets]

| Sidottu tyyppi | Huomioita |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Vanhan järjestelmän 3D-teksti (`text`, `font`, `fontSize`, `color`, `alignment`). |
| `BillboardAsset` | Puun tai muun 3D-kohteen korvaava tasokuva. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `NavMesh` | Navigointiverkon kyselyt `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas` ja `GetAreaNames` sekä linkkien aputoiminnot (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Käyttö muodossa `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Navigointiagentin komponentti (`destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`). |
| `NavMeshData` | Valmiiksi lasketun navigointiverkon resurssi. |
| `NavMeshHit` | Metodien `SamplePosition` ja `Raycast` palauttama tietuerakenne (`position`, `normal`, `distance`, `mask`, `hit`). |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `UIBehaviour` | uGUI:n kantaluokka, jonka jäseniä ovat `IsActive` ja `IsDestroyed`. |
| `AnimationTriggers` | Tyypin `Selectable` laukaisimien nimet samassa tietorakenteessa (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Meshiä muokkaavien käyttöliittymätehosteiden kantaluokka. |
| `BaseRaycaster` | Käyttöliittymän sädetestauskomponenttien kantaluokka. |
| `Button` | `interactable`, siirtymä ja `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Tekstin tyylin tietuerakenne (`font`, `fontSize`, `fontStyle`, `alignment`). |
| `Graphic` | Renderöitävien käyttöliittymäelementtien kantaluokka (`color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`). |
| `GraphicRaycaster` | Canvas-komponentin sädetestaus (`ignoreReversedGraphics`, `blockingObjects`). |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Lapsiobjektien grafiikan `maskable`-lippu. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Valittavien käyttöliittymäelementtien kantatyyppi (`interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`). |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

uGUI:n tapahtumaominaisuuksia (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) ei voi käyttää Luasta, koska pelissä ei ole näiden tapahtumaobjektien Lua-vastineita. Ominaisuuden lukeminen aiheuttaa virheen, eikä skripti voi lisätä tapahtumalle kuuntelijoita. Lue `value`, `isOn` tai `text` funktiossa `Update` ja toteuta pelaajan napsauttamat kohteet [CVR Interactable](/cck/components/cvr-interactable) -komponentilla käyttäen Lua Function Call -toimintoa.
