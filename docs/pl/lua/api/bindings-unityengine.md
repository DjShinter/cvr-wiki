---
title: "Powiązania UnityEngine"
description: "Typy Unity dostępne w Lua w ChilloutVR przez moduły UnityEngine, UnityEngine.AI i UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Skrypt wykonuje większość operacji na scenie za pośrednictwem tych trzech modułów. `require("UnityEngine")` udostępnia podstawowe typy Unity (struktury matematyczne, obiekty GameObject, renderowanie, animacja, fizyka, dźwięk i cząstki). `require("UnityEngine.AI")` udostępnia typy związane z nawigacją, a `require("UnityEngine.UI")` udostępnia komponenty uGUI. Składowe zachowują nazwy z Unity. Zapis zwykle wymaga, żeby obiekt należał do twojej zawartości.

[Katalog powiązań](./bindings) opisuje działanie klas opakowujących. Na stronie [Kontekst i uprawnienia](./context-and-permissions) znajdziesz zasady dostępu. Obecna kompilacja gry działa na Unity 6, więc klasy opakowujące udostępniają nowsze składowe Unity, takie jak `PhysicsMaterial` (zamiast `PhysicMaterial`), `transformHandle`, `GetEntityId` oraz `Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

To największy moduł, więc każdy wiersz opisuje najważniejsze składowe danego typu. Jeśli wiersz podaje nazwę klasy opakowującej, pełną listę składowych dla danej kompilacji gry znajdziesz w tej klasie.

### Podstawy matematyki i geometrii (struktury)

Struktury są udostępniane jako `_LUASTRUCT_Scripted<Name>` i przekazywane przez wartość. Moduł udostępnia też ich konstruktory, na przykład `UnityEngine.NewVector3(x, y, z)` oraz `UnityEngine.NewQuaternion(...)`.

| Udostępniony typ | Składowe |
| --- | --- |
| `Vector2` | `x`, `y`. Działania arytmetyczne, iloczyn skalarny, interpolacja liniowa i długość. Zobacz `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Dwuwymiarowy wektor o składowych całkowitych. |
| `Vector3` | `x`, `y`, `z`. Pełny zestaw operacji matematycznych (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Trójwymiarowy wektor o składowych całkowitych. |
| `Vector4` | `x`, `y`, `z`, `w`. Interpolacja liniowa, rzutowanie, iloczyn skalarny i odległość. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Podstawowe operacje na macierzach 4x4. |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Kolor z jednym bajtem na kanał. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Prostokąt o współrzędnych całkowitych. |
| `RectOffset` | Marginesy z lewej, z prawej, u góry i u dołu. |
| `Bounds` | Prostopadłościan ograniczający wyrównany do osi. `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Prostopadłościan ograniczający wyrównany do osi, o współrzędnych całkowitych. |
| `BoneWeight` | Krotka wag kości siatki z deformacją szkieletową. |
| `BoundingSphere` | Środek i promień. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Punkt kontaktu podczas kolizji (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Struktury parametrów połączeń fizycznych. |
| `ArticulationDrive` | Parametry napędu połączenia w łańcuchu przegubowym. |
| `SphericalHarmonicsL2` | Współczynniki sondy oświetlenia otoczenia. |
| `WheelHit` | Dane kontaktu kolidera koła z podłożem. |
| `LayerMask` | Funkcje pomocnicze do obsługi masek bitowych warstw. |

### Statyczne funkcje i właściwości pomocnicze

Dostęp uzyskasz przez pojedynczą instancję modułu, na przykład `UnityEngine.Mathf.Sin(x)`.

| Udostępniony typ | Składowe |
| --- | --- |
| `Mathf` | Wszystkie składowe statyczne typu Unity `Mathf`, na przykład `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Zobacz `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Funkcje pomocnicze do kopiowania obrazu i rysowania. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Włącza i wyłącza optymalizację transformacji szkieletu humanoidalnego. |
| `AudioRenderer`, `AudioSettings` | Ustawienia odtwarzania dźwięku. |
| `RenderSettings` | Skybox, oświetlenie otoczenia i mgła. |
| `Compass` | Kompas urządzenia mobilnego. Jest dostępny, ale na komputerze może nic nie robić. |

### Hierarchia obiektów GameObject, komponenty i transformacje

| Udostępniony typ | Wybrane składowe |
| --- | --- |
| `UnityEngine.Object` | Typ bazowy wszystkich obiektów Unity. Udostępnia `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (z ograniczeniami dostępu) oraz porównywanie obiektów. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Metody [wyszukiwania komponentów](./bindings#component-helpers) przyjmują nazwę typu. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, iterowanie po obiektach potomnych, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. Zobacz `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Dodaje `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners`, `GetLocalCorners`. Zobacz `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Składowe klas bazowych, głównie `gameObject`, `transform`, `enabled` oraz porównywanie obiektów. |

### Renderowanie i siatki

| Udostępniony typ | Opis |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Zapis do `material` podmienia materiał i wymaga zakresu `SELF`. Zobacz `_LUAINSTANCE_ScriptedMeshRenderer`, `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Zobacz `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Podstawowe typy tekstur. `width`, `height`, `format`, `filterMode`, `wrapMode`. `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) to nowy typ w obecnej kompilacji gry. `Texture2D` dodaje `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG`, `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Pełną listę składowych znajdziesz w `_LUAINSTANCE_ScriptedCamera`. Obejmuje ona `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` oraz wiele właściwości potoku renderowania dostępnych tylko do odczytu. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struktura parametrów odrzucania obiektów podczas renderowania. |

### Animacja

| Udostępniony typ | Opis |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Komponent animacji starszego typu (play, crossfade, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Stan animacji starszego typu. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Zasoby kontrolerów animacji komponentu Animator. Kontroler zastępujący klipy ma indeksator `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Zasób awatara humanoidalnego i maska awatara. |
| `Motion` | Typ bazowy ruchu w Blend Tree. |

Struktury `AnimatorClipInfo`, `AnimatorStateInfo` i `AnimatorTransitionInfo` też mają klasy opakowujące. To typy wartościowe zwracane przez zapytania do komponentu Animator.

### Fizyka

| Udostępniony typ | Opis |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Klasa opakowująca łańcuch przegubowy Physics-X. Ustawienia napędu i połączeń, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, pola rozmiaru zależne od typu (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Standardowe składowe połączeń fizycznych. `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, napęd dla poszczególnych osi. |
| `Collision`, `Collision2D` | Dane kolizji. `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Komponent symulacji tkaniny. |
| `ConstantForce`, `ConstantForce2D` | Przykłada stałą siłę. |
| `PhysicsMaterial2D` | Materiał fizyczny 2D. |
| `PhysicsUpdateBehaviour2D` | Klasa bazowa efektorów 2D. |

### Fizyka 2D

| Udostępniony typ | Opis |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Klasy bazowe połączeń fizycznych 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Efektory pól sił 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Kolidery 2D. `size`, `radius`, `edgeRadius`, `usedByComposite`, zapytania o kontakty. |

### Dźwięk

| Udostępniony typ | Opis |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Zestaw ustawień pogłosu w strefie. |
| `AudioBehaviour` | Klasa bazowa. |

### Cząstki

Klasa opakowująca `ParticleSystem` udostępnia struktury zagnieżdżone `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Każda odpowiada modułowi Unity o tej samej nazwie i udostępnia jego przełączniki oraz krzywe animacji. Pełną listę składowych znajdziesz w `_LUAINSTANCE_ScriptedParticleSystem`.

### Scena, zasoby i inne typy

| Udostępniony typ | Opis |
| --- | --- |
| `Scene` | Struktura opisująca scenę. `name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`. |
| `TextMesh` | Tekst 3D starszego typu. `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Płaska reprezentacja drzewa lub innego modelu 3D, zwrócona do kamery. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Udostępniony typ | Opis |
| --- | --- |
| `NavMesh` | Globalne metody statyczne do odpytywania siatki nawigacji. `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames` oraz metody obsługi połączeń (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Dostępne jako `UnityEngineAI.NavMesh.*`. Zobacz `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Komponent agenta nawigacji. `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. Zobacz `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Zasób wygenerowanej siatki nawigacji. |
| `NavMeshHit` | Struktura zwracana przez `SamplePosition` lub `Raycast`. `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| Udostępniony typ | Opis |
| --- | --- |
| `UIBehaviour` | Klasa bazowa uGUI z metodami `IsActive` i `IsDestroyed`. |
| `AnimationTriggers` | Zestaw nazw wyzwalaczy komponentu `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Klasa bazowa efektów interfejsu, które modyfikują siatkę. |
| `BaseRaycaster` | Klasa bazowa do rzutowania promieni na elementy interfejsu. |
| `Button` | Zdarzenie `onClick`, `interactable`, ustawienia przejścia, `OnSubmit`. Zobacz `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struktura stylu tekstu. `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Klasa bazowa renderowanych elementów interfejsu. `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`. |
| `GraphicRaycaster` | Rzutuje promienie na elementy komponentu Canvas. `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | `maskable` to flaga dla potomnych elementów graficznych. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Klasa bazowa elementów interfejsu, które można zaznaczyć. `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
