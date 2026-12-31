---
title: "Powiązania UnityEngine"
description: "Typy Unity dostępne w Lua w ChilloutVR za pośrednictwem modułów UnityEngine, UnityEngine.AI i UnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

Większość operacji wykonywanych przez skrypt na scenie odbywa się za pośrednictwem trzech modułów. Wywołanie `require("UnityEngine")` udostępnia podstawowe typy Unity (struktury matematyczne, obiekty GameObject, renderowanie, animację, fizykę, dźwięk i systemy cząstek), `require("UnityEngine.AI")` udostępnia typy nawigacji, a `require("UnityEngine.UI")` komponenty uGUI. Składowe zachowują nazwy z Unity, więc ich działanie opisuje dokumentacja Unity. Skrypt może odczytywać składowe wszystkich dostępnych obiektów, ale metody zapisu i większość metod zmieniających stan działają tylko na obiektach należących do zawartości skryptu (wyjątki wymieniono na stronie [Kontekst i uprawnienia](./context-and-permissions#reading-and-changing-objects)).

Każdy typ Unity jest dostępny tylko częściowo. Tabele zawierają składowe przydatne w większości skryptów, bez wszystkich przeciążeń. Użycie niedostępnej składowej zgłasza błąd. Gra działa na Unity 6, więc Lua korzysta z nazw z Unity 6, takich jak `Rigidbody.linearVelocity`, `linearDamping` i `angularDamping` (starsze nazwy `velocity`, `drag` i `angularDrag` nadal działają jako aliasy), oraz z nowszych składowych, takich jak `GetEntityId` i `Time.timeAsRational`. [Katalog powiązań](./bindings) wyjaśnia działanie wartości, operatorów i konstruktorów, a [Kontekst i uprawnienia](./context-and-permissions) opisuje reguły dostępu.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

To największy moduł, dlatego każdy wiersz zawiera skrócony opis typu bez pełnego wykazu składowych. Cztery typy działają tylko w skryptach świata: `Mesh`, `MeshFilter`, `CharacterController` i `RenderSettings`. Każde ich użycie w skrypcie avatara lub propa zgłasza błąd.

### Podstawowe struktury matematyczne i geometryczne [#core-math--geometry-structs]

Są to typy wartościowe, więc ich odczyt zwraca kopię. Obiekty tych typów można tworzyć przez wywołanie typu, na przykład `UnityEngine.Vector3(x, y, z)`, albo za pomocą odpowiedniej funkcji, takiej jak `UnityEngine.NewVector3(x, y, z)` lub `UnityEngine.NewQuaternion(x, y, z, w)`.

| Typ | Składowe |
| --- | --- |
| `Vector2` | `x`, `y`, działania arytmetyczne, iloczyn skalarny, interpolacja liniowa i długość wektora. |
| `Vector2Int` | Wektor dwuwymiarowy o składowych całkowitych. |
| `Vector3` | `x`, `y`, `z`, pełny zestaw operacji matematycznych (`Cross`, `Dot`, `Lerp`, `Slerp`, `Project`, `Reflect`, `Distance`, `magnitude`, `normalized`). |
| `Vector3Int` | Wektor trójwymiarowy o składowych całkowitych. |
| `Vector4` | `x`, `y`, `z`, `w`, interpolacja liniowa, rzutowanie, iloczyn skalarny i obliczanie odległości. |
| `Quaternion` | `x`, `y`, `z`, `w`, `Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | Podstawowe operacje na macierzach 4 × 4. |
| `Color` | `r`, `g`, `b`, `a`, `Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | Kolor z jednym bajtem na kanał. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | Prostokąt o całkowitych współrzędnych i wymiarach. |
| `RectOffset` | Marginesy z lewej i prawej strony oraz u góry i u dołu. |
| `Bounds` | Prostopadłościan ograniczający o krawędziach równoległych do osi: `center`, `extents`, `size`, `Contains`, `Encapsulate`, `Expand`, `Intersects`, `SqrDistance`. |
| `BoundsInt` | Prostopadłościan ograniczający o całkowitych współrzędnych i krawędziach równoległych do osi. |
| `BoneWeight` | Krotka wag skórowania siatki. |
| `BoundingSphere` | Środek i promień. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | Punkt styku przy kolizji (`point`, `normal`, `separation`, `thisCollider`, `otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | Struktury parametrów połączeń w symulacji fizyki. |
| `ArticulationDrive` | Parametry napędu członu łańcucha przegubowego. |
| `SphericalHarmonicsL2` | Współczynniki sondy oświetlenia otoczenia. |
| `WheelHit` | Próbka danych o styku kolidera koła z podłożem. |
| `LayerMask` | Funkcje pomocnicze do obsługi masek bitowych warstw. |

### Statyczne funkcje i właściwości pomocnicze [#static-helpers]

Dostęp do tych składowych zapewnia jedyna instancja modułu, na przykład `UnityEngine.Mathf.Sin(x)`.

| Typ | Składowe |
| --- | --- |
| `Mathf` | Wszystkie składowe statyczne typu `Mathf` w Unity: `Sin`, `Cos`, `Lerp`, `Clamp`, `PerlinNoise`, `Approximately` itd. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast`, `SphereCast`, `BoxCast`, `Linecast`, `OverlapSphere`, `CheckSphere`, `gravity`, `AllLayers`. Metoda `IgnoreLayerCollision` działa tylko w skryptach świata. W wariancie z pozycją i kierunkiem metoda `Raycast` przyjmuje `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` i zwraca flagę trafienia oraz obiekt `RaycastHit`. |
| `Graphics` | Funkcje pomocnicze do kopiowania tekstur z użyciem materiału i rysowania. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | Włączanie i wyłączanie optymalizacji transformacji szkieletu humanoidalnego. |
| `AudioRenderer`, `AudioSettings` | Ustawienia odtwarzania. |
| `RenderSettings` | Tylko w skryptach świata. `skybox`, oświetlenie otoczenia (`ambientLight`, `ambientMode` i pokrewne składowe), mgła (`fog`, `fogColor`, `fogDensity` i pokrewne składowe). |
| `Compass` | Kompas urządzenia mobilnego. Jest dostępny, ale na komputerze może nie dawać efektu. |

### Hierarchia obiektów GameObject, komponenty i transformacje [#gameobject-tree-components-transforms]

| Typ | Wybrane składowe |
| --- | --- |
| `UnityEngine.Object` | Typ bazowy wszystkich obiektów Unity: `name`, `GetInstanceID`, `GetEntityId`, `ToString`, porównywanie równości. Metoda `Destroy` jest niedostępna, więc do ukrywania obiektów służy `SetActive(false)`. |
| `GameObject` | `name`, `tag`, `layer`, `activeSelf`, `activeInHierarchy`, `transform`, `SetActive`, `GetComponent(typeName)`, `GetComponentInChildren`, `GetComponents`, `TryGetComponent`. Metoda `AddComponent` jest niedostępna. Wyszukiwanie komponentów wymaga nazwy typu, patrz [funkcje pomocnicze komponentów](./bindings#component-helpers). Wywołanie `UnityEngine.GameObject(name)` tworzy obiekt. Metody `Instantiate` i `CreatePrimitive` działają tylko w skryptach świata. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | Dodatkowo `anchoredPosition`, `anchoredPosition3D`, `sizeDelta`, `pivot`, `anchorMin`, `anchorMax`, `offsetMin`, `offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | Składowe klas bazowych, głównie `gameObject`, `transform`, `enabled` i porównywanie równości. |

### Renderowanie i siatki [#rendering--mesh]

| Typ | Opis |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled`, `material`, `sharedMaterial`, `materials`, `sharedMaterials`, `bounds`, `sortingLayerName`, `sortingLayerID`, `sortingOrder`, `receiveShadows`, `shadowCastingMode`. Typ `SkinnedMeshRenderer` dodatkowo udostępnia `GetBlendShapeWeight`, `SetBlendShapeWeight`, `rootBone` i `bones`. Zmiana materiału działa tylko na rendererach należących do zawartości skryptu. |
| `Mesh` | Tylko w skryptach świata. `vertices`, `normals`, `tangents`, od `uv` do `uv8`, `colors`, `triangles`, `bounds`, `bindposes`, `boneWeights`, `blendShapeCount`, `GetBlendShapeName`, `SetVertices`, `SetTriangles`, `RecalculateNormals`, `RecalculateBounds`, `Clear`. Siatkę można utworzyć przez `UnityEngine.Mesh()`. Przykład [Generowanie siatki podczas działania gry](../examples/runtime-mesh-gen) pokazuje tworzenie sześcianu. |
| `MeshFilter` | Tylko w skryptach świata. `mesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `renderQueue`, `SetColor`, `SetFloat`, `SetInteger`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetInteger`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. W Lua nie można tworzyć materiałów. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width`, `height`, `format`, `filterMode`, `wrapMode`. Typ `Texture2D` dodatkowo udostępnia `SetPixel`, `SetPixels`, `GetPixel`, `GetPixels`, `ReadPixels` i `Apply`. W Lua można tworzyć wyłącznie obiekty typów `Cubemap` i `CubemapArray`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView`, `nearClipPlane`, `farClipPlane`, `orthographic`, `orthographicSize`, `clearFlags`, `backgroundColor`, `cullingMask`, `targetTexture`, `Render`, `ScreenPointToRay`, `WorldToScreenPoint`, `ScreenToWorldPoint`, `ViewportToWorldPoint` oraz wiele właściwości renderowania tylko do odczytu. Metoda `GetSkyboxMaterial` działa tylko w skryptach świata. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | Struktura parametrów odrzucania obiektów podczas renderowania. |

### Animacja [#animation]

| Typ | Opis |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | Komponent animacji starszego typu (odtwarzanie, płynne przejścia, IsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | Stan animacji starszego typu. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | Zasoby kontrolerów animacji. Kontroler do podmiany klipów ma indeksator `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | Zasób avatara humanoidalnego i maska avatara. |
| `Motion` | Typ bazowy ruchu używanego w Blend Tree. |

Dostępne są także struktury `AnimatorClipInfo`, `AnimatorStateInfo` i `AnimatorTransitionInfo`. Są to typy wartościowe zwracane przez zapytania do komponentu Animator.

### Fizyka [#physics]

| Typ | Opis |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | Człon łańcucha przegubowego: ustawienia napędu i połączeń, `linearVelocity`, `AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled`, `isTrigger`, `material`, `sharedMaterial`, `bounds`, pola określające wymiary zależnie od typu (`size`, `radius`, `center`, `height`). Typ `CharacterController` działa tylko w skryptach świata. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | Typowe składowe połączeń w symulacji fizyki: `connectedBody`, `anchor`, `breakForce`, `xMotion`, `yMotion`, `zMotion`, ustawienia napędu dla poszczególnych osi. |
| `Collision`, `Collision2D` | Dane kolizji: `relativeVelocity`, `contacts`, `impulse`, `gameObject`, `transform`, `rigidbody`. |
| `Cloth` | Komponent symulacji tkaniny. |
| `ConstantForce`, `ConstantForce2D` | Komponenty przykładające stałą siłę. |
| `PhysicsMaterial2D` | Materiał do symulacji fizyki 2D. |
| `PhysicsUpdateBehaviour2D` | Typ bazowy efektorów fizyki 2D. |

### Fizyka 2D [#physics-2d]

| Typ | Opis |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | Typy bazowe połączeń w fizyce 2D. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | Efektory pól sił 2D. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | Kolidery 2D: `size`, `radius`, `edgeRadius`, zapytania o kontakt. |

### Dźwięk [#audio]

| Typ | Opis |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | Sam komponent (`enabled`, `velocityUpdateMode`). Globalna głośność komponentu AudioListener jest niedostępna. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | Profil ustawień pogłosu strefy. |
| `AudioBehaviour` | Klasa bazowa. |

### System cząstek [#particles]

Typ `ParticleSystem` udostępnia następujące typy modułów: `Burst`, `ColliderData`, `CollisionModule`, `ColorBySpeedModule`, `ColorOverLifetimeModule`, `CustomDataModule`, `EmissionModule`, `EmitParams`, `ExternalForcesModule`, `ForceOverLifetimeModule`, `InheritVelocityModule`, `LifetimeByEmitterSpeedModule`, `LightsModule`, `LimitVelocityOverLifetimeModule`, `SubEmittersModule`, `MinMaxGradient`, `NoiseModule`, `Particle`, `PlaybackState`, `RotationBySpeedModule`, `RotationOverLifetimeModule`, `ShapeModule`, `SizeBySpeedModule`, `SizeOverLifetimeModule`, `TextureSheetAnimationModule`, `TrailModule`, `Trails`, `VelocityOverLifetimeModule`. Każdy odpowiada modułowi o tej samej nazwie w Unity i udostępnia jego przełączniki oraz krzywe.

### Scena, zasoby i inne typy [#misc--scene--assets]

| Typ | Opis |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | Tekst 3D starszego typu: `text`, `font`, `fontSize`, `color`, `alignment`. |
| `BillboardAsset` | Płaska reprezentacja drzewa lub innego modelu zastępczego, zwrócona przodem do kamery. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| Typ | Opis |
| --- | --- |
| `NavMesh` | Zapytania do siatki nawigacji: `SamplePosition`, `Raycast`, `CalculatePath`, `FindClosestEdge`, `AllAreas`, `GetAreaNames` oraz funkcje pomocnicze do obsługi połączeń (`IsLinkActive`, `SetLinkActive`, `IsLinkOccupied`, `IsLinkValid`, `GetLinkOwner`, `SetLinkOwner`). Dostęp przez `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | Komponent agenta nawigacji: `destination`, `speed`, `angularSpeed`, `acceleration`, `stoppingDistance`, `SetDestination`, `ResetPath`, `Warp`, `isStopped`, `remainingDistance`, `pathStatus`. |
| `NavMeshData` | Zasób zawierający wygenerowaną siatkę nawigacji. |
| `NavMeshHit` | Struktura wyniku operacji `SamplePosition` lub `Raycast`: `position`, `normal`, `distance`, `mask`, `hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| Typ | Opis |
| --- | --- |
| `UIBehaviour` | Klasa bazowa uGUI z metodami `IsActive` i `IsDestroyed`. |
| `AnimationTriggers` | Zestaw nazw wyzwalaczy animacji dla typu `Selectable` (`normalTrigger`, `highlightedTrigger`, `pressedTrigger`, `selectedTrigger`, `disabledTrigger`). |
| `BaseMeshEffect` | Klasa bazowa efektów modyfikujących siatkę interfejsu. |
| `BaseRaycaster` | Klasa bazowa mechanizmów rzutowania promieni na interfejs. |
| `Button` | `interactable`, ustawienia przejścia, `OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | Struktura opisująca styl tekstu: `font`, `fontSize`, `fontStyle`, `alignment`. |
| `Graphic` | Typ bazowy renderowanych elementów interfejsu: `color`, `raycastTarget`, `canvas`, `mainTexture`, `CrossFadeColor`, `CrossFadeAlpha`. |
| `GraphicRaycaster` | Rzutowanie promieni na elementy komponentu Canvas: `ignoreReversedGraphics`, `blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | Flaga `maskable` określająca maskowanie podrzędnych elementów graficznych. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | Typ bazowy elementów interfejsu, które można wybrać: `interactable`, `targetGraphic`, `transition`, `colors`, `spriteState`, `animationTriggers`, `navigation`, `Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

Właściwości zdarzeń uGUI (`onClick`, `onValueChanged`, `onEndEdit`, `onSubmit`) są niedostępne w Lua. Gra nie udostępnia w Lua obiektów tych zdarzeń, dlatego ich odczyt zgłasza błąd, a skrypt nie może przypisać do nich funkcji obsługi. Odczytuj `value`, `isOn` lub `text` w `Update`. W przypadku elementu, który gracz ma kliknąć, użyj komponentu [CVR Interactable](/cck/components/cvr-interactable) z akcją Lua Function Call.
