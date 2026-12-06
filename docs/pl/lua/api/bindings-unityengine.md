---
title: "Powiązania UnityEngine"
description: "Typy Unity, z których skrypty Lua w ChilloutVR mogą korzystać za pośrednictwem modułów UnityEngine, UnityEngine.AI i UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

Większość operacji na scenie skrypty wykonują za pośrednictwem trzech modułów. Wywołanie `require("UnityEngine")` daje dostęp do podstawowych typów Unity, w tym struktur matematycznych, obiektów GameObject oraz typów związanych z renderowaniem, animacją, fizyką, dźwiękiem i systemami cząstek. Z kolei `require("UnityEngine.AI")` udostępnia typy nawigacji, a `require("UnityEngine.UI")` komponenty uGUI. Składowe udostępniane przez klasy opakowujące zachowują nazwy z Unity, a zapis zazwyczaj wymaga, by obiekt docelowy znajdował się w zawartości, do której należy skrypt.

[Katalog powiązań](./bindings) omawia działanie klas opakowujących, a strona [Kontekst i uprawnienia](./context-and-permissions) opisuje zasady dostępu. Bieżący build gry korzysta z Unity 6, więc klasy opakowujące udostępniają nowsze elementy API Unity, w tym `PhysicsMaterial` (dawniej `PhysicMaterial`), `transformHandle`, `GetEntityId` i `Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

To największy z modułów, dlatego wiersze tabel przedstawiają skrócone opisy poszczególnych powiązań. Gdy opis wskazuje klasę opakowującą, to jej definicja w danym buildzie gry wyznacza pełny wykaz dostępnych składowych.

### Podstawowe struktury matematyczne i geometryczne [#core-math--geometry-structs]

Moduł udostępnia struktury jako `_LUASTRUCT_Scripted<Name>` i przekazuje je przez wartość. Zawiera też ich konstruktory, między innymi `UnityEngine.NewVector3(x, y, z)` i `UnityEngine.NewQuaternion(...)`.

| Udostępniony typ | Składowe |
| --- | --- |
| `Vector2` | Składowe `x`, `y` oraz arytmetyka, iloczyn skalarny, interpolacja liniowa i długość wektora. Szczegóły w `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | Wektor o dwóch składowych całkowitych. |
| `Vector3` | Składowe `x`, `y`, `z` i pełny zestaw funkcji oraz właściwości matematycznych (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Wektor o trzech składowych całkowitych. |
| `Vector4` | Składowe `x`, `y`, `z`, `w` oraz interpolacja liniowa, rzutowanie, iloczyn skalarny i obliczanie odległości. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Podstawowe operacje na macierzach o wymiarach 4 × 4. |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Kolor, w którym na każdy kanał przypada jeden bajt. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Prostokąt opisany liczbami całkowitymi. |
| `RectOffset` | Marginesy po lewej i prawej stronie oraz u góry i u dołu. |
| `Bounds` | Prostopadłościan ograniczający o krawędziach równoległych do osi, ze składowymi `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Prostopadłościan ograniczający o całkowitych współrzędnych i krawędziach równoległych do osi. |
| `BoneWeight` | Krotka wag kości używanych do deformacji siatki. |
| `BoundingSphere` | Środek i promień sfery ograniczającej. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Dane punktu styku podczas kolizji (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Struktury opisujące parametry połączeń w symulacji fizyki. |
| `ArticulationDrive` | Parametry napędu w łańcuchu przegubowym. |
| `SphericalHarmonicsL2` | Współczynniki sondy oświetlenia otoczenia. |
| `WheelHit` | Dane o styku kolidera koła z podłożem. |
| `LayerMask` | Funkcje pomocnicze do pracy z maskami bitowymi warstw. |

### Statyczne funkcje i właściwości pomocnicze [#static-helpers]

Te składowe są dostępne przez jedyną instancję modułu, na przykład w wywołaniu `UnityEngine.Mathf.Sin(x)`.

| Udostępniony typ | Składowe |
| --- | --- |
| `Mathf` | Pełny zestaw składowych statycznych Unity dla typu `Mathf`, w tym `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `OverlapSphere`, `CheckSphere`, `gravity`. Szczegóły w `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | Funkcje pomocnicze do kopiowania i rysowania obrazu. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Włączanie i wyłączanie optymalizacji transformacji szkieletów humanoidalnych. |
| `AudioRenderer`, `AudioSettings` | Konfiguracja odtwarzania dźwięku. |
| `RenderSettings` | Ustawienia skyboksu, oświetlenia otoczenia i mgły. |
| `Compass` | Dostęp do kompasu urządzenia mobilnego. Na komputerze wywołania mogą nie dawać efektu. |

### Hierarchia obiektów GameObject, komponenty i transformacje [#gameobject-tree-components-transforms]

| Udostępniony typ | Wybrane składowe |
| --- | --- |
| `UnityEngine.Object` | Typ bazowy wszystkich obiektów Unity udostępnia `name`, `GetInstanceID`, `ToString`, `Destroy`, `DestroyImmediate` (z ograniczeniami dostępu) oraz sprawdzanie równości obiektów. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `AddComponent(typeName)`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Do [wyszukiwania komponentów](./bindings#component-helpers) służą wspólne funkcje pomocnicze. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localScale`, `parent`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, przechodzenie po obiektach podrzędnych, `DetachChildren`, `SetParent`, `SetSiblingIndex`, `InverseTransformPoint`, `TransformDirection`. Szczegóły w `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | Dodatkowe składowe to `anchoredPosition`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`, `GetWorldCorners`, `GetLocalCorners`. Szczegóły w `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Powiązania klas bazowych obejmują głównie `gameObject`, `transform`, `enabled` i sprawdzanie równości obiektów. |

### Renderowanie i siatki [#rendering--mesh]

| Udostępniony typ | Opis |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `bounds`, `sortingLayer`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Przypisanie wartości do `material` podmienia materiał, dlatego zapis jest ograniczony do zakresu `SELF`. Szczegóły w `_LUAINSTANCE_ScriptedMeshRenderer` i `_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices`, `normals`, `tangents`, `uv`, `uv2`…`uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Szczegóły w `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | Podstawowe typy tekstur ze składowymi `width`, `height`, `format`, `filterMode`, `wrapMode`. Typ `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) dodano w bieżącym buildzie gry. Typ `Texture2D` udostępnia ponadto `SetPixel`, `SetPixels`, `GetPixel`, `Apply`, `EncodeToPNG`, `EncodeToJPG`, `LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | Pełny wykaz składowych zawiera `_LUAINSTANCE_ScriptedCamera`, w tym `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` oraz wiele właściwości potoku renderowania dostępnych tylko do odczytu. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struktura z parametrami wyboru obiektów pomijanych podczas renderowania. |

### Animacja [#animation]

| Udostępniony typ | Opis |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Komponent animacji starszego typu, obsługujący odtwarzanie, płynne przejścia i sprawdzanie stanu odtwarzania (IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Stan odtwarzania animacji starszego typu. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Zasoby kontrolerów animacji. Kontroler do podmiany klipów udostępnia indeksator `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Zasób avatara humanoidalnego i jego maska. |
| `Motion` | Typ bazowy ruchu używanego w Blend Tree. |

Zapytania do komponentu Animator zwracają między innymi struktury `AnimatorClipInfo`, `AnimatorStateInfo` i `AnimatorTransitionInfo`. Powiązania udostępniają je jako typy wartościowe.

### Fizyka [#physics]

| Udostępniony typ | Opis |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Powiązanie dla członu łańcucha przegubowego w silniku PhysX. Udostępnia ustawienia napędu i połączeń, `linearVelocity` oraz `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds` oraz pola określające wymiary zależnie od typu (`size`, `radius`, `center`, `height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Typowe składowe połączeń w symulacji fizyki, w tym `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion` oraz ustawienia napędu dla poszczególnych osi. |
| `Collision`, `Collision2D` | Dane o kolizji, w tym `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Komponent do symulowania ruchu tkaniny. |
| `ConstantForce`, `ConstantForce2D` | Komponenty przykładające stałą siłę. |
| `PhysicsMaterial2D` | Materiał do symulacji fizyki 2D. |
| `PhysicsUpdateBehaviour2D` | Typ bazowy efektorów fizyki 2D. |

### Fizyka 2D [#physics-2d]

| Udostępniony typ | Opis |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Typy bazowe połączeń w symulacji fizyki 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Efektory działające w polach sił 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Kolidery 2D ze składowymi `size`, `radius`, `edgeRadius`, `usedByComposite` oraz metodami sprawdzania kontaktów. |

### Dźwięk [#audio]

| Udostępniony typ | Opis |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | Profil ustawień pogłosu dla strefy. |
| `AudioBehaviour` | Klasa bazowa komponentów dźwięku. |

### System cząstek [#particles]

Powiązanie `ParticleSystem` udostępnia zagnieżdżone struktury `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Struktury odpowiadają modułom o tych samych nazwach w Unity i dają dostęp do ich przełączników oraz krzywych animacji. Pełny wykaz składowych zawiera `_LUAINSTANCE_ScriptedParticleSystem`.

### Scena, zasoby i inne typy [#misc--scene--assets]

| Udostępniony typ | Opis |
| --- | --- |
| `Scene` | Struktura sceny ze składowymi `name`, `path`, `buildIndex`, `rootCount`, `GetRootGameObjects`. |
| `TextMesh` | Komponent tekstu 3D starszego typu, ze składowymi `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Płaska reprezentacja drzewa lub innego modelu 3D, ustawiona przodem do kamery. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Udostępniony typ | Opis |
| --- | --- |
| `NavMesh` | Globalne składowe statyczne do wykonywania zapytań do siatki nawigacji (`SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `allAreas`, `GetAreaNames`) oraz obsługi połączeń (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Dostęp zapewnia `UnityEngineAI.NavMesh.*`, a szczegóły zawiera `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | Komponent agenta nawigacji udostępnia `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. Szczegóły w `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | Zasób zawierający wygenerowaną siatkę nawigacji. |
| `NavMeshHit` | Struktura wyniku operacji `SamplePosition` lub `Raycast`, ze składowymi `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Udostępniony typ | Opis |
| --- | --- |
| `UIBehaviour` | Klasa bazowa uGUI udostępnia metody `IsActive` i `IsDestroyed`. |
| `AnimationTriggers` | Nazwy wyzwalaczy animacji dla stanów elementu typu `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Klasa bazowa efektów modyfikujących siatkę w interfejsie. |
| `BaseRaycaster` | Klasa bazowa mechanizmów rzutowania promieni na elementy interfejsu. |
| `Button` | Zdarzenie `onClick`, właściwość `interactable`, ustawienia przejścia i `OnSubmit`. Szczegóły w `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | Struktura opisująca styl tekstu, ze składowymi `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Klasa bazowa rysowanych elementów interfejsu udostępnia `color`, `material`, `raycastTarget`, `canvas`, `SetVerticesDirty`, `SetLayoutDirty`. |
| `GraphicRaycaster` | Rzutuje promienie na elementy w obrębie komponentu Canvas i udostępnia `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flaga `maskable` określa możliwość maskowania podrzędnych elementów graficznych. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | Klasa bazowa elementów interfejsu, które można wybrać. Udostępnia `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
