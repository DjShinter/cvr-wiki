---
title: "UnityEngine-sidonnat"
description: "Unity-tyypit, joita voit käyttää ChilloutVR:n Luassa UnityEngine-, UnityEngine.AI- ja UnityEngine.UI-moduulien kautta."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Useimmat skriptin skenessä tekemät toiminnot kulkevat näiden kolmen moduulin kautta. `require("UnityEngine")` tuo käyttöön Unityn perustyypit matematiikasta ja GameObject-objekteista renderöintiin, animaatioon, fysiikkaan, ääneen ja hiukkasiin. `require("UnityEngine.AI")` tuo käyttöön navigointityypit ja `require("UnityEngine.UI")` uGUI-komponentit. Kääreet säilyttävät Unityn jäsenten nimet. Voit yleensä kirjoittaa arvoja vain oman sisältösi objekteihin.

[Sidontaluettelo](./bindings) kuvaa kääreiden toiminnan ja [Konteksti ja käyttöoikeudet](./context-and-permissions) kertoo, milloin voit käyttää niitä. Nykyinen koontiversio käyttää Unity 6:ta, joten kääreissä on uudempia Unityn jäseniä, kuten `PhysicsMaterial` (aiemmin `PhysicMaterial`), `transformHandle`, `GetEntityId` ja `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

Tämä on laajin moduuli, joten kukin rivi kuvaa kääreen pääpiirteet. Jos rivillä mainitaan kääreluokka, voit tarkistaa koontiversiossa käytettävissä olevat jäsenet suoraan siitä.

### Matematiikan ja geometrian perustyypit (tietuerakenteet)

Nämä tyypit ovat käytettävissä `_LUASTRUCT_Scripted<Name>`-kääreinä, ja ne välitetään arvoina. Moduulissa on niille myös konstruktoreita, kuten `UnityEngine.NewVector3(x, y, z)` ja `UnityEngine.NewQuaternion(...)`.

| Kääritty tyyppi | Jäsenet |
| --- | --- |
| `Vector2` | `x`, `y`, laskutoimitukset, pistetulo, lineaarinen interpolointi ja pituus. Katso `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Kaksiulotteinen kokonaislukuvektori. |
| `Vector3` | `x`, `y`, `z` ja kattavat vektorilaskutoimitukset (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Kolmiulotteinen kokonaislukuvektori. |
| `Vector4` | `x`, `y`, `z`, `w`, lineaarinen interpolointi, projektio, pistetulo ja etäisyys. |
| `Quaternion` | `x`, `y`, `z`, `w` sekä `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Perustoiminnot 4 × 4 -matriiseille. |
| `Color` | `r`, `g`, `b`, `a` sekä `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Väri, jossa kunkin kanavan arvo on yksi tavu. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Suorakulmio, jonka koordinaatit ja mitat ovat kokonaislukuja. |
| `RectOffset` | Vasen, oikea, ylä- ja alamarginaali. |
| `Bounds` | Koordinaattiakselien suuntainen rajauslaatikko (`center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`). |
| `BoundsInt` | Koordinaattiakselien suuntainen rajauslaatikko kokonaisluvuilla (AABB). |
| `BoneWeight` | Luilla muokattavan verkon luupainojen monikko. |
| `BoundingSphere` | Keskipiste ja säde. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Törmäyksen kosketuspiste (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Fysiikkanivelten parametrien tietuerakenteet. |
| `ArticulationDrive` | Nivelketjun toimilaitteen parametrit. |
| `SphericalHarmonicsL2` | Ympäristövalaistuksen valoluotaimen kertoimet. |
| `WheelHit` | WheelColliderin maakosketuksen näyte. |
| `LayerMask` | Tasojen bittimaskien aputoiminnot. |

### Staattiset aputoiminnot

Käytä niitä moduulin ainoan instanssin kautta, esimerkiksi `UnityEngine.Mathf.Sin(x)`.

| Kääritty tyyppi | Jäsenet |
| --- | --- |
| `Mathf` | Kaikki Unityn `Mathf`-tyypin staattiset jäsenet, esimerkiksi `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise` ja `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Katso `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Apumetodit tekstuurin piirtämiseen kohteeseen ja muuhun piirtämiseen. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Optimoi humanoidin Transformit tai pura niiden optimointi. |
| `AudioRenderer`, `AudioSettings` | Toistoasetukset. |
| `RenderSettings` | Skybox, ympäristövalaistus ja sumu. |
| `Compass` | Mobiililaitteen kompassi. Työpöytätilassa kompassi ei välttämättä anna tietoja. |

### GameObject-hierarkia, komponentit ja Transformit

| Kääritty tyyppi | Jäsenet lyhyesti |
| --- | --- |
| `UnityEngine.Object` | Kaikkien Unity-objektien kantaluokka. `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate`, joista viimeisen käyttöä rajoitetaan, sekä yhtäsuuruusvertailu. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Komponenttihaku käyttää yhteisiä [komponenttien hakumetodeja](./bindings#component-helpers). |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, lapsiobjektien läpikäynti, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. Katso `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Lisää jäsenet `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners`, `GetLocalCorners`. Katso `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Kantaluokkien rajapintoja. Yleisimpiä jäseniä ovat `gameObject`, `transform`, `enabled` ja yhtäsuuruusvertailu. |

### Renderöinti ja verkot

| Kääritty tyyppi | Huomautukset |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Voit vaihtaa materiaalin asettamalla `material`-ominaisuuden `SELF`-käyttöalueella. Katso `_LUAINSTANCE_ScriptedMeshRenderer` ja `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Katso `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Tekstuurien perustyypit. `width`, `height`, `format`, `filterMode`, `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) on uusi nykyisessä koontiversiossa. `Texture2D` lisää jäsenet `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG`, `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Katso kaikki jäsenet kääreestä `_LUAINSTANCE_ScriptedCamera`. Niihin kuuluvat `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` sekä monet renderöintiputken ominaisuudet, jotka ovat vain luettavissa. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Karsintaputken parametrien tietuerakenne. |

### Animaatio

| Kääritty tyyppi | Huomautukset |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Vanhanmallinen animaatiokomponentti (toisto, ristiinhäivytys, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Vanhanmallisen animaation tila. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Animator-ohjainten resurssit. Korvaavassa ohjaimessa on indeksoija `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Humanoidimuotoisen avatarin resurssi ja maski. |
| `Motion` | Sekoituspuun liikkeiden kantaluokka. |

Myös tietuerakenteilla `AnimatorClipInfo`, `AnimatorStateInfo` ja `AnimatorTransitionInfo` on kääreet. Animatorin kyselyt palauttavat nämä arvotyypit.

### Fysiikka

| Kääritty tyyppi | Huomautukset |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Physics-X:n nivelketjukääre. Toimilaitteen ja nivelen asetukset sekä `linearVelocity` ja `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` sekä tyyppikohtaiset mittakentät (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Fysiikkanivelten yhteiset jäsenet `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` sekä akselikohtaiset toimilaitteet. |
| `Collision`, `Collision2D` | Törmäystiedot (`relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`). |
| `Cloth` | Kankaan simulointikomponentti. |
| `ConstantForce`, `ConstantForce2D` | Kohdistaa objektiin jatkuvan vakiovoiman. |
| `PhysicsMaterial2D` | 2D-fysiikkamateriaali. |
| `PhysicsUpdateBehaviour2D` | 2D-vaikutinkomponenttien kantaluokka. |

### 2D-fysiikka

| Kääritty tyyppi | Huomautukset |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | 2D-nivelten kantaluokat. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | 2D-kenttien vaikutinkomponentit. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | 2D-törmäyttimien jäsenet `size`, `radius`, `edgeRadius`, `usedByComposite` sekä kosketuskyselyt. |

### Ääni

| Kääritty tyyppi | Huomautukset |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Alueen tilakaiun esiasetus. |
| `AudioBehaviour` | Kantaluokka. |

### Hiukkaset

`ParticleSystem`-kääreessä on seuraavat sisäiset tietuerakenteet. `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Kukin vastaa samannimistä Unityn moduulia ja tuo sen valinnat ja animaatiokäyrät käyttöön. Täydellinen jäsenluettelo löytyy kääreestä `_LUAINSTANCE_ScriptedParticleSystem`.

### Skenet, resurssit ja muut tyypit

| Kääritty tyyppi | Huomautukset |
| --- | --- |
| `Scene` | Skenen tietuerakenne (`name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`). |
| `TextMesh` | Vanhanmallinen 3D-teksti (`text`, `font`, `fontSize`, `color`, `alignment`). |
| `BillboardAsset` | Puun tai muun kohteen korvaava kuvataso (billboard). |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `NavMesh` | Staattiset globaalit navigointiverkon hakumetodit `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames` sekä linkkien apumetodit (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Käytä niitä muodossa `UnityEngineAI.NavMesh.*`. Katso `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Agenttikomponentti (`destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`). Katso `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Resurssi, joka sisältää lasketun navigointiverkon. |
| `NavMeshHit` | `SamplePosition`- ja `Raycast`-kutsujen palauttama tietuerakenne (`position`, `normal`, `distance`, `mask`, `hit`). |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Kääritty tyyppi | Kuvaus |
| --- | --- |
| `UIBehaviour` | uGUI:n kantaluokka, jossa on `IsActive` ja `IsDestroyed`. |
| `AnimationTriggers` | `Selectable`-tyypin laukaisinnimet (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Verkkoa muokkaavien käyttöliittymätehosteiden kantaluokka. |
| `BaseRaycaster` | Käyttöliittymän sädetestien kantaluokka. |
| `Button` | `onClick`-tapahtuma, `interactable`, siirtymä ja `OnSubmit`. Katso `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Tekstityylin tietuerakenne (`font`, `fontSize`, `fontStyle`, `alignment`). |
| `Graphic` | Renderöitävien käyttöliittymäelementtien kantaluokka (`color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`). |
| `GraphicRaycaster` | Canvasin sädetestaus (`ignoreReversedGraphics`, `blockingObjects`). |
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
