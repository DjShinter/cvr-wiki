---
title: "UnityEngine-sidonnat"
description: "Unity-tyypit, jotka ovat ChilloutVR:n Luassa käytettävissä UnityEngine-, UnityEngine.AI- ja UnityEngine.UI-moduulien kautta."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Valtaosa Lua-skriptin skenessä tekemistä toimista käyttää näitä kolmea moduulia. `require("UnityEngine")` lataa Unityn perustyypit, kuten matemaattiset tietuerakenteet, GameObject-tyypin sekä renderöinnin, animaation, fysiikan, äänen ja hiukkasten tyypit. Navigointityypit saa käyttöön kutsulla `require("UnityEngine.AI")` ja uGUI-komponentit kutsulla `require("UnityEngine.UI")`. Jäsenillä on kääreissä samat nimet kuin Unityssa, ja arvoja voi yleensä kirjoittaa vain objekteihin, jotka kuuluvat skriptin omaan sisältöön.

Kääreiden toiminta kuvataan [sidontaluettelossa](./bindings) ja käyttöoikeussäännöt sivulla [Konteksti ja käyttöoikeudet](./context-and-permissions). Nykyinen build perustuu Unity 6:een, joten kääreissä on mukana uudempia Unityn jäseniä, kuten `PhysicsMaterial`, joka korvaa nimen `PhysicMaterial`, sekä `transformHandle`, `GetEntityId` ja `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

Tämä on moduuleista laajin, joten kukin taulukon rivi esittelee kääreen keskeiset jäsenet. Jos rivillä nimetään kääreluokka, luokasta saa tarkan luettelon kyseisen buildin jäsenistä.

### Matematiikan ja geometrian perustyypit (tietuerakenteet) [#core-math--geometry-structs]

Nämä tietuerakenteet välitetään arvoina `_LUASTRUCT_Scripted<Name>`-kääreiden kautta. Moduuli sisältää myös niiden konstruktoreita, kuten `UnityEngine.NewVector3(x, y, z)` ja `UnityEngine.NewQuaternion(...)`.

| Sidottu tyyppi | Jäsenet |
| --- | --- |
| `Vector2` | `x`, `y`, aritmeettiset operaatiot, pistetulo, lineaarinen interpolointi ja vektorin pituus. Katso `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Kaksiulotteinen vektori, jonka komponentit ovat kokonaislukuja. |
| `Vector3` | `x`, `y`, `z` ja kaikki vektorilaskennan jäsenet (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Kolmiulotteinen vektori, jonka komponentit ovat kokonaislukuja. |
| `Vector4` | Komponentit `x`, `y`, `z` ja `w` sekä lineaarinen interpolointi, projektio, pistetulo ja etäisyyden laskenta. |
| `Quaternion` | `x`, `y`, `z`, `w` sekä `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | 4 × 4 -matriisien perustoiminnot. |
| `Color` | `r`, `g`, `b`, `a` sekä `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Väri, jonka jokainen kanava mahtuu yhteen tavuun. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Suorakulmio, jonka koordinaatit ja mitat ovat kokonaislukuja. |
| `RectOffset` | Vasen ja oikea marginaali sekä ylä- ja alamarginaali. |
| `Bounds` | Koordinaattiakselien suuntainen rajauslaatikko (`center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`). |
| `BoundsInt` | Koordinaattiakselien suuntainen rajauslaatikko (AABB), jonka arvot ovat kokonaislukuja. |
| `BoneWeight` | Luustoon sidotun meshin luupainoista koostuva monikko. |
| `BoundingSphere` | Keskipiste ja säde. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Törmäyksen kosketuspisteen tiedot (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Tietuerakenteet fysiikkanivelten parametreille. |
| `ArticulationDrive` | Nivelketjun toimilaitteen parametrit. |
| `SphericalHarmonicsL2` | Ympäristövalon luotaimen kertoimet. |
| `WheelHit` | Wheel Collider -komponentin näyte pyörän ja alustan kosketuksesta. |
| `LayerMask` | Tasomaskien käsittelyn aputoiminnot. |

### Staattiset aputoiminnot [#static-helpers]

Staattiset aputoiminnot ovat käytettävissä moduulin ainoan instanssin kautta, esimerkiksi kutsulla `UnityEngine.Mathf.Sin(x)`.

| Sidottu tyyppi | Jäsenet |
| --- | --- |
| `Mathf` | Unityn `Mathf`-tyypin kaikki staattiset jäsenet, kuten `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` ja `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Katso `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Aputoiminnot tekstuurien piirtämiseen kohteeseen ja muihin piirto-operaatioihin. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Humanoidirigin Transformien optimointi ja optimoinnin purkaminen. |
| `AudioRenderer`, `AudioSettings` | Toistoasetukset. |
| `RenderSettings` | Skyboxin, ympäristövalaistuksen ja sumun asetukset. |
| `Compass` | Mobiililaitteen kompassi on käytettävissä Luasta, mutta työpöytätilassa se ei välttämättä toimi. |

### GameObject-hierarkia, komponentit ja Transformit [#gameobject-tree-components-transforms]

| Sidottu tyyppi | Keskeiset jäsenet |
| --- | --- |
| `UnityEngine.Object` | Kaikkien Unity-objektien kantaluokka, joka tarjoaa jäsenet `name`, `GetInstanceID`, `ToString`, `Destroy` ja `DestroyImmediate` sekä yhtäsuuruusvertailun. Viimeisen metodin käyttöä rajoitetaan. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Haku toimii yhteisten [komponenttien hakumetodien](./bindings#component-helpers) kautta. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, lapsiobjektien läpikäynti, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. Katso `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Kääre lisää jäsenet `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners` ja `GetLocalCorners`. Katso `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Kantaluokkien sidonnat, joissa keskeisiä ovat `gameObject`, `transform`, `enabled` ja yhtäsuuruusvertailu. |

### Renderöinti ja meshit [#rendering--mesh]

| Sidottu tyyppi | Huomautukset |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Materiaalin voi vaihtaa asettamalla `material`-ominaisuuden vain `SELF`-käyttöalueella. Tarkemmat jäsenluettelot ovat kääreissä `_LUAINSTANCE_ScriptedMeshRenderer` ja `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Katso `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Tekstuurien perustyyppien jäseniä ovat `width`, `height`, `format`, `filterMode` ja `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) on uusi nykyisessä buildissa. `Texture2D` tarjoaa lisäksi jäsenet `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG` ja `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Täydellinen jäsenluettelo on kääreessä `_LUAINSTANCE_ScriptedCamera`. Siinä ovat esimerkiksi `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` sekä useita renderöintiputken ominaisuuksia, joita voi vain lukea. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Tietuerakenne renderöinnin karsintaputken parametreille. |

### Animaatio [#animation]

| Sidottu tyyppi | Huomautukset |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Vanhan animaatiojärjestelmän komponentti, joka tarjoaa toiston, ristiinhäivytyksen ja IsPlaying-tarkistuksen. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Vanhan animaatiojärjestelmän animaatiotila. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Animator-ohjainten resurssityypit. Korvaava ohjain tarjoaa indeksoijan `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Humanoid-avatarin resurssi ja maski. |
| `Motion` | Sekoituspuussa käytettävien liikkeiden kantaluokka. |

Animator-kyselyiden palauttamilla arvotyyppisillä tietuerakenteilla `AnimatorClipInfo`, `AnimatorStateInfo` ja `AnimatorTransitionInfo` on myös kääreet.

### Fysiikka [#physics]

| Sidottu tyyppi | Huomautukset |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | PhysX:n nivelketjun kääre, joka kattaa toimilaitteen ja nivelen asetukset sekä jäsenet `linearVelocity` ja `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial` ja `bounds` sekä tyypistä riippuvat mittakentät (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Fysiikkanivelten tavalliset jäsenet `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion` ja `zMotion` sekä akselikohtaiset toimilaitteet. |
| `Collision`, `Collision2D` | Törmäyksen tiedot (`relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`). |
| `Cloth` | Komponentti kankaan simulointiin. |
| `ConstantForce`, `ConstantForce2D` | Kohdistavat objektiin jatkuvan vakiovoiman. |
| `PhysicsMaterial2D` | 2D-fysiikkamateriaali. |
| `PhysicsUpdateBehaviour2D` | 2D-fysiikan vaikutinkomponenttien kantaluokka. |

### 2D-fysiikka [#physics-2d]

| Sidottu tyyppi | Huomautukset |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | 2D-fysiikkanivelten kantaluokat. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Kenttiin perustuvat 2D-fysiikan vaikutinkomponentit. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-törmäyttimien kentät `size`, `radius`, `edgeRadius` ja `usedByComposite` sekä kosketuskyselyt. |

### Ääni [#audio]

| Sidottu tyyppi | Huomautukset |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Esiasetus alueella kuuluvalle tilakaiulle. |
| `AudioBehaviour` | Kantaluokka. |

### Hiukkaset [#particles]

`ParticleSystem`-kääre sisältää sisäiset tietuerakenteet `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails` ja `VelocityOverLifetimeModule`. Kukin vastaa samannimistä Unityn moduulia, jonka kytkimiä ja animaatiokäyriä voi käyttää kääreen kautta. Kaikki jäsenet on lueteltu kääreessä `_LUAINSTANCE_ScriptedParticleSystem`.

### Skenet, resurssit ja muut tyypit [#misc--scene--assets]

| Sidottu tyyppi | Huomautukset |
| --- | --- |
| `Scene` | Skenen tietuerakenne (`name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`). |
| `TextMesh` | Vanhan järjestelmän 3D-teksti (`text`, `font`, `fontSize`, `color`, `alignment`). |
| `BillboardAsset` | Tasokuva, jolla voi korvata puun tai muun kohteen 3D-mallin. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `NavMesh` | Navigointiverkon globaalit staattiset kyselytoiminnot `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas` ja `GetAreaNames` sekä linkkien apumetodit (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Jäsenet ovat käytettävissä muodossa `UnityEngineAI.NavMesh.*`, ja täydellinen luettelo on kääreessä `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Navigointiagentin komponentti (`destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`). Täydellinen jäsenluettelo on kääreessä `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Valmiiksi lasketun navigointiverkon sisältävä resurssi. |
| `NavMeshHit` | Tietuerakenne, jonka `SamplePosition` ja `Raycast` palauttavat (`position`, `normal`, `distance`, `mask`, `hit`). |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Sidottu tyyppi | Kuvaus |
| --- | --- |
| `UIBehaviour` | uGUI:n kantaluokka, jonka jäseniin kuuluvat `IsActive` ja `IsDestroyed`. |
| `AnimationTriggers` | `Selectable`-tyypin laukaisinten nimet samassa tietorakenteessa (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Meshiä muokkaavien käyttöliittymätehosteiden kantaluokka. |
| `BaseRaycaster` | Käyttöliittymän sädetestauskomponenttien kantaluokka. |
| `Button` | Tapahtuma `onClick` sekä `interactable`, siirtymä ja `OnSubmit`. Täydellinen jäsenluettelo on kääreessä `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Tekstin tyylin määrittävä tietuerakenne (`font`, `fontSize`, `fontStyle`, `alignment`). |
| `Graphic` | Piirrettävien käyttöliittymäelementtien kantaluokka (`color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`). |
| `GraphicRaycaster` | Canvas-komponentin sädetestaus (`ignoreReversedGraphics`, `blockingObjects`). |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Lapsiobjektien grafiikkaelementtien `maskable`-lippu. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Valittavien käyttöliittymäelementtien kantaluokka (`interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`). |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
