---
title: "Allowed Components"
description: "Which Unity, third party and CCK components avatars, props and worlds may contain in the current game build, which Unity Event and animation event calls survive, and what happens to everything else."
tags: [cck, avatars, props, worlds, components, unity-events, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentProfiles (Assembly-CSharp.dll)"
---

The game keeps an allow list of component types for each kind of content, and anything not on it is destroyed when the content loads. Check this page when something works in the editor but is simply gone in game, or before you build a prop or avatar around a component that only worlds may use.

The lists were taken from the public build 27800784 (December 31, 2026). The rows marked for the scripting build come from the scripting build (public-scripting, build 27800895). The per component badges on the [Components Reference](/cck/components/) come from the same list. Hard caps such as the 100 audio sources per avatar are on [Content Limits](/cck/content-limits).

## How the allow list works

Every component type the game accepts has one rule. The rule says which kinds of content may keep it (other players' avatars, your own avatar, props, worlds, and the avatar previews in the menu), which viewer filter category can strip it, and which count limit it falls under. A type without a rule is removed from every kind of content, every time it loads, on every client.

The game checks the exact type of each component. A script that derives from an allowed component is not allowed unless it has its own rule, which is why the legacy pointer subclasses are listed separately. Your own C# scripts never have a rule, so every custom `MonoBehaviour` is removed. WASM scripts are the exception on the scripting build: the CCK build turns each `WasmBehaviour` into a component the game allows, although each viewer's Scripts filter can still remove it from avatars and props (see [Viewer filter categories](#viewer-filter-categories)). Missing scripts (a component whose class no longer exists in the project) are skipped and do nothing.

When the game removes a component, it also removes every component on the same GameObject that needs it through `[RequireComponent]`. Removing a disallowed transform deletes the whole GameObject with its children. That matters for avatars: `RectTransform` is not allowed there, so any UI object on an avatar is deleted along with everything under it.

The content root itself (the `CVRAvatar` of an avatar or the `CVRSpawnable` of a prop) is never removed. A second `CVRAvatar` or `CVRSpawnable` further down is checked like any other component and removed.

## Finding out what was removed

Nothing tells the player that a component was removed; it is simply gone. To see what happened, open Settings, go to Experimental, and turn on Enable Verbose Logging under Content Filter. Load your content (a [local test build](/cck/testing-and-performance#testing-local-builds) is enough for an avatar or a world, but Build & Test does not spawn props, so upload a prop and spawn it) and search `Player.log` (see [Game Logs](/logs)) for these lines:

| Log line | What it means |
|----------|---------------|
| `Destroying <Type> on <GameObject>.` | The component has no rule for this kind of content, a viewer filter or count limit removed it, or it broke one of the rules on [Content Limits](/cck/content-limits), such as a camera without a target texture on an avatar. |
| `UnityEvent calls without a target are not allowed.` | A persistent call has no target object, so it was switched off. |
| `UnityEvent calls to <Namespace.Type> are not whitelisted.` | The target's type has no allowed calls at all. |
| `UnityEvent calls to <Namespace.Type>.<method> are not whitelisted.` | The type is a valid target, but this method or setter isn't. |
| `UnityEvent calls to <Namespace.Type>.<method> are not whitelisted for <Avatars, Props or Worlds>.` | The call is allowed, but not in this kind of content. |
| `UnityEvent calls to objects outside of the content are not allowed.` | The target sits outside your avatar, prop or world. |
| `Error filtering component of type <Type> on GameObject <name>. This component is now being destroyed.` | Checking the component failed, so the game removed it to be safe. This one is logged even with the setting off. |

The setting logs every avatar, prop and world that loads, including how long each one took to check, so turn it off again when you are done.

## CCK components

Linked names go to the component's page. The bracketed category is the viewer filter that can strip the component (see [Viewer filter categories](#viewer-filter-categories)).

| Allowed in | Components |
|------------|------------|
| Avatar root only | [CVR Avatar](/cck/components/cvr-avatar) |
| Prop root, and Worlds | [CVR Spawnable](/cck/components/cvr-spawnable) |
| Avatars, Props, Worlds | [CVR Animator Driver](/cck/components/cvr-animator-driver), [CVR Asset Info](/cck/components/cvr-asset-info), [CVR Audio Driver](/cck/components/cvr-audio-driver), [CVR Data Store](/cck/components/data-store), [CVR Distance Constrain](/cck/components/cvr-distance-constrain), [CVR Face Tracking](/cck/components/cvr-face-tracking), [CVR Leg](/cck/components/cvr-leg), [CVR Particle Sound](/cck/components/cvr-particle-sound) [Audio], [CVR Blitter](/cck/components/cvr-blitter) [Cameras], [CVR Blitter Controller](/cck/components/cvr-blitter-controller) [Cameras], [CVR Camera Helper](/cck/components/cvr-camera-helper), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) [Cameras], [CVR Line Renderer Helper](/cck/components/cvr-line-renderer-helper), [CVR Material Driver](/cck/components/cvr-material-driver), [CVR Material Updater](/cck/components/cvr-material-updater), [CVR Skybox Manipulator](/cck/components/cvr-skybox-manipulator), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) [Cameras], [Player Material Parser](/cck/components/player-material-parser), [CVR Pointer](/cck/components/cvr-pointer), [CVR Advanced Avatar Settings Pointer](/cck/components/cvr-advanced-avatar-settings-pointer), [CVR Toggle State Pointer](/cck/components/cvr-toggle-state-pointer), [CVR Movement Parent](/cck/components/cvr-movement-parent) [Movement parent] |
| Avatars, Props | [CVR Material Data Provider](/cck/components/cvr-material-data-provider) [Cameras], [CVR Render Controller](/cck/components/cvr-render-controller) [Cameras] |
| Local avatar, Props, Worlds | [CVR Parameter Stream](/cck/components/cvr-parameter-stream), [CVR Snapping Point](/cck/components/cvr-snapping-point) |
| Local avatar, Worlds | [CVR Haptic Area Chest](/cck/components/cvr-haptic-area-chest) |
| Local avatar only | [FPR Exclusion](/cck/components/fpr-exclusion), [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), [CVR Toggle State Trigger](/cck/components/cvr-toggle-state-trigger) |
| Props only | [CVR IK Angle Limit](/cck/components/cvr-ik-angle-limit), [CVR IK Hinge Limit](/cck/components/cvr-ik-hinge-limit), [CVR Movement Driver](/cck/components/cvr-movement-driver) |
| Props, Worlds | [CVR Attachment](/cck/components/cvr-attachment), [CVR Canvas Wrapper](/cck/components/cvr-canvas-wrapper), [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), [Damage](/cck/components/damage), [Fluid Volume](/cck/components/fluid-volume) [Fluid volumes], [Force Applicator](/cck/components/force-applicator), [CVR Global Material Property Updater](/cck/components/cvr-global-material-property-updater), [Gravity Zone](/cck/components/gravity-zone) [Gravity zones], [CVR Input Field Keyboard Handler](/cck/components/cvr-input-field-keyboard-handler), [CVR Interactable](/cck/components/cvr-interactable), [CVR Nav Controller](/cck/components/cvr-nav-controller), [Object Health](/cck/components/object-health), [Physics Influencer](/cck/components/physics-influencer), [CVR Pickup Object](/cck/components/cvr-pickup-object), [CVR Shared Physics Controller](/cck/components/cvr-shared-physics-controller), [CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger), [CVR Video Player](/cck/components/cvr-video-player) [Video players], [CVR Wheel Controller](/cck/components/cvr-wheel-controller), [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| Worlds only | [CVR Audio Material Parser](/cck/components/cvr-audio-material-parser), [CVR Avatar Pickup Marker](/cck/components/cvr-avatar-pickup-marker), [Combat System](/cck/components/combat-system), [CVR Content Placard](/cck/components/cvr-content-placard), [Control Point](/cck/components/control-point), [CVR Distance LOD](/cck/components/cvr-distance-lod), [Game Instance Controller](/cck/components/game-instance-controller), [CVR GI Material Updater](/cck/components/cvr-gi-material-updater), [CVR Global Shader Updater](/cck/components/cvr-global-shader-updater), [Gun Controller](/cck/components/gun-controller), [CVR Haptic Zone](/cck/components/cvr-haptic-zone), [CVR LTCGI Adapter](/cck/components/cvr-ltcgi-adapter), [CVR Mirror](/cck/components/cvr-mirror), [CVR Object Sync](/cck/components/cvr-object-sync), [CVR Portal Marker](/cck/components/cvr-portal-marker), [Score Board Controller](/cck/components/score-board-controller), [Spawnable Pickup Marker](/cck/components/spawnable-pickup-marker), [CVR Variable Buffer](/cck/components/cvr-variable-buffer), [CVR World](/cck/components/cvr-world) |
| Avatars, Props, Worlds on the scripting build only | [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) [Scripts], and WASM scripts (your `WasmBehaviour` components after the CCK build) [Scripts] |
| Not allowed | [CVR Action](/cck/components/cvr-action), [CVR Advanced Avatar Settings Trigger Helper](/cck/components/cvr-advanced-avatar-settings-trigger-helper), [CVR Builder Spawnable](/cck/components/cvr-builder-spawnable), [CVR Object Library](/cck/components/cvr-object-library), [CVR Timeline Sync](/cck/components/cvr-timeline-sync), [CVR Translatable](/cck/components/cvr-translatable), [CVR Warp Point](/cck/components/cvr-warp-point), [CVR World Modifiers](/cck/components/cvr-world-modifiers) |
| Editor only (removed by the CCK build) | [CCK Build Action](/cck/components/build-action), [CVR Description](/cck/components/cvr-description) |

On the public build, Lua and WASM scripts have no rule, so they are removed from every avatar, prop and world. They only run on the scripting build (public-scripting).

## Unity components

| Allowed in | Components |
|------------|------------|
| Avatars, Props, Worlds | `Transform`, `Animator`, `AimConstraint`, `LookAtConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint`, `MeshFilter`, `MeshRenderer`, `SkinnedMeshRenderer`, `LineRenderer`, `TrailRenderer`, `LightProbeProxyVolume`, `Skybox` |
| Avatars, Props, Worlds, with a viewer filter | `Camera` and `Projector` [Cameras], `Light` [Lights], `AudioSource` [Audio], `AudioChorusFilter`, `AudioDistortionFilter`, `AudioEchoFilter`, `AudioHighPassFilter`, `AudioLowPassFilter`, `AudioReverbFilter` [Audio filters], `ParticleSystem`, `ParticleSystemRenderer`, `ParticleSystemForceField` [Particles], `BoxCollider`, `CapsuleCollider`, `MeshCollider`, `SphereCollider` [Colliders] |
| Avatars, Props, Worlds (physics) | `Rigidbody`, `WheelCollider`, `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `ConstantForce` |
| Props, Worlds | `RectTransform`, `WindZone` [Wind zones], `NavMeshAgent`, `NavMeshObstacle`, `OffMeshLink` |
| Props, Worlds (UI) | `Canvas`, `CanvasGroup`, `CanvasRenderer`, `GraphicRaycaster`, `Button`, `Dropdown`, `Image`, `RawImage`, `InputField`, `Text`, `Toggle`, `Slider`, `Scrollbar`, `ScrollRect`, `Mask`, `RectMask2D`, `LayoutElement`, `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `ContentSizeFitter`, `TextMeshPro`, `TextMeshProUGUI`, `TMP_Dropdown`, `TMP_InputField`, `MPImage` (Modern Procedural UI Kit) |
| Worlds only (rendering) | `BillboardRenderer`, `FlareLayer`, `LensFlare`, `LightProbeGroup`, `LODGroup`, `OcclusionArea`, `OcclusionPortal`, `ReflectionProbe`, `SortingGroup`, `SpriteMask`, `SpriteRenderer`, `SpriteShapeRenderer`, `TextMesh`, `Grid`, `Tilemap`, `TilemapRenderer`, `PostProcessLayer`, `PostProcessVolume`, `VideoPlayer` |
| Worlds only (audio and physics) | `AudioReverbZone`, `ArticulationBody`, `CharacterController`, `Cloth`, `Terrain`, `TerrainCollider`, `Tree`, and every 2D physics type: `Rigidbody2D`, `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `CustomCollider2D`, `EdgeCollider2D`, `PolygonCollider2D`, `TilemapCollider2D`, `ConstantForce2D`, `AreaEffector2D`, `BuoyancyEffector2D`, `PlatformEffector2D`, `PointEffector2D`, `SurfaceEffector2D`, `DistanceJoint2D`, `FixedJoint2D`, `FrictionJoint2D`, `HingeJoint2D`, `RelativeJoint2D`, `SliderJoint2D`, `SpringJoint2D`, `TargetJoint2D`, `WheelJoint2D` |
| Worlds only (navigation) | `NavMeshLink`, `NavMeshModifier`, `NavMeshModifierVolume`, `NavMeshSurface` |
| Worlds only (UI) | `AspectRatioFitter`, `CanvasScaler`, `EventTrigger`, `GridLayoutGroup`, `Outline`, `Shadow`, `PositionAsUV1`, `Selectable`, `ToggleGroup`, `PhysicsRaycaster`, `Physics2DRaycaster`, `PanelEventHandler`, `PanelRaycaster`, `SVGImage`, `MPImageBasic`, `TextContainer`, `TMP_ScrollbarEventHandler`, `TMP_SelectionCaret`, `TMP_SpriteAnimator`, `TMP_SubMesh` and `TMP_SubMeshUI` |

On props a `Canvas` must be in World Space, and on avatars and props a `Camera` needs a Target Texture; [Content Limits](/cck/content-limits) has the details.

## Third party components

| Package | Avatars, Props, Worlds | Props, Worlds | Worlds only |
|---------|------------------------|---------------|-------------|
| Dynamic Bone | `DynamicBone` [Dynamic bones], `DynamicBoneCollider`, `DynamicBonePlaneCollider` [Dynamics colliders] | | |
| Magica Cloth 1 and 2 | `MagicaCloth` [Dynamic bones or Dynamic mesh, by cloth type], `MagicaBoneCloth`, `MagicaBoneSpring` [Dynamic bones], `MagicaMeshCloth` [Dynamic mesh], `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` [Dynamic bones and Dynamic mesh together], `MagicaCapsuleCollider`, `MagicaPlaneCollider`, `MagicaSphereCollider` [Dynamics colliders] | `MagicaWindZone` [Wind zones] | `MagicaAreaWind`, `MagicaDirectionalWind`, `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` |
| Final IK | `AimIK`, `BipedIK`, `CCDIK`, `FABRIK`, `FABRIKRoot`, `FullBodyBipedIK`, `GrounderBipedIK`, `GrounderIK`, `IKExecutionOrder`, `LimbIK`, `LookAtIK`, `RotationLimitAngle`, `RotationLimitHinge`, `RotationLimitPolygonal`, `RotationLimitSpline`, `TwistRelaxer`, `VRIK` | | `AimController`, `AimIKJ`, `AimPoser`, `Amplifier`, `ArmIK`, `BodyTilt`, `CCDIKJ`, `EditorIK`, `FBBIKArmBending`, `FBBIKHeadEffector`, `FingerRig`, `GenericPoser`, `GrounderFBBIK`, `GrounderQuadruped`, `GrounderVRIK`, `HandPoser`, `HitReaction`, `HitReactionVRIK`, `IKJBoneParams`, `Inertia`, `InteractionObject`, `InteractionSystem`, `InteractionTarget`, `InteractionTrigger`, `LegIK`, `LookAtController`, `OffsetPose`, `PenetrationAvoidance`, `RagdollUtility`, `Recoil`, `ShoulderRotator`, `TrigonometricIK`, `VRIKLODController`, `VRIKRootController` |
| Steam Audio | `SteamAudioSource` [Audio filters] | | `SteamAudioAmbisonicSource`, `SteamAudioBakedListener`, `SteamAudioBakedSource`, `SteamAudioDynamicObject`, `SteamAudioGeometry`, `SteamAudioListener`, `SteamAudioProbeBatch`, `SteamAudioStaticMesh` |
| Realistic Car Controller | | `RCC_CarControllerV3`, `RCC_DashboardInputs`, `RCC_DashboardObjects`, `RCC_Exhaust`, `RCC_Light`, `RCC_SuspensionArm`, `RCC_TrailerAttachPoint`, `RCC_TruckTrailer`, `RCC_UIDashboardObjects`, `RCC_WheelCollider` | Every other `RCC_` type on the list (AI, waypoints, dashboard display and buttons, skidmarks, stations, teleporter and so on) |
| Vegetation Studio Pro | | | `VegetationSystemPro`, `VegetationStudioManager`, `ColliderSystemPro`, `BiomeMaskArea`, `PersistentVegetationStorage`, `RuntimePrefabSpawner`, `RuntimeObjectInfo`, `VegetationItemInstanceInfo` and `UnityTerrain` |
| Environment packages | | | Azure Sky (`Azure*` controllers and `AzureWeatherZone`), AQUAS (`AQUAS_Camera`, `AQUAS_Caustics`, `AQUAS_Container`, `AQUAS_Reflection`, `AQUAS_ReflectNot` and `AQUAS_UnderwaterParameters`), The Vegetation Engine (`TVEManager` and the eight `TVEGlobal*` types) |

Since 2026.6.0, worlds keep only the Vegetation Studio Pro, AQUAS and The Vegetation Engine types in the table. Every other Vegetation Studio Pro type has no rule and is removed when the world loads, including `TerrainSystemPro`, `QualityManager`, `WindController` and the mask, touch react, mesh terrain and baking types. Without the other AQUAS types, buoyancy, ripples, bubbles, the projected grid and the underwater effects no longer work, and The Vegetation Engine loses `TVEElement` and `TVEPrefab`. The dropped AQUAS types and `MapMagicInfiniteTerrain` are no longer in the game at all, so a world that still uses them gets missing scripts there, which do nothing.

For Magica Cloth 2, the cloth type decides the category: Bone Cloth and Bone Spring count as dynamic bones, Mesh Cloth as dynamic mesh.

Cinemachine (including `GroupWeightManipulator`), Gaia and Procedural Worlds, Beautify, Dynamic Fog and Mist and Volumetric Fog and Mist have no rules in the current build, and since 2026.6.0 neither do most of Vegetation Studio Pro, AQUAS and The Vegetation Engine, so their components are removed from worlds like any other unlisted type. The player camera also no longer takes Beautify settings from the world's reference camera.

## Viewer filter categories

Every player decides, separately for friends and for everyone else, which of these categories are stripped from avatars and props. They set this in Settings, on the Content Filters tab, with one list for avatars and one for props. Worlds are never stripped this way. When the player force shows an avatar (Force Show under Avatar Visibility in the Quick Menu's player list), the cameras, lights, dynamic bones, dynamic mesh, dynamics colliders and scripts categories are not applied to it. Force showing a prop lifts none of them.

| Category | Menu setting | What it removes |
|----------|--------------|-----------------|
| Audio | Loud Audio | Every `AudioSource` and [CVR Particle Sound](/cck/components/cvr-particle-sound), however loud they are. When this category is filtered, audio filters are removed too. |
| Audio filters | Audio Filters | The six Unity audio filters and `SteamAudioSource`. |
| Long range audio | Long Range Audio | Nothing is removed. Audio sources and particle sounds on avatars and props are marked short range for the game's spatializer instead (see [Content Filtering](/cck/content-filtering#audio)). |
| Particles | Particle Systems | Particle systems, their renderers and force fields. |
| Cameras | Cameras | `Camera`, `Projector` and the render texture components marked Cameras above. |
| Lights | Lights | `Light`, and the Lights module of particle systems. |
| Colliders | Collider/Trigger (for props it sits under Prop Animator Triggers Interaction) | Box, capsule, mesh and sphere colliders, and on avatars also wheel colliders. |
| Dynamic bones | Bone Dynamics | Dynamic Bone, and Magica Cloth bone cloth and bone spring. |
| Dynamic mesh | Cloth Dynamics | Magica Cloth mesh cloth. A Magica Cloth 1 mesh spring, render deformer or virtual deformer is removed only when this category and dynamic bones are both filtered. |
| Dynamics colliders | Dynamics Colliders | The Dynamic Bone and Magica Cloth colliders. |
| Movement parent | Enable Movement Parent, on the Interactions tab | [CVR Movement Parent](/cck/components/cvr-movement-parent). |
| Video players, wind zones, fluid volumes, gravity zones | Video Players, Wind Zones, Fluid Volumes, Gravity Zones | The matching prop components. These categories exist for props only. |
| Scripts | Scripts | Lua scripts are kept but never started. On the scripting build, WASM scripts are removed, so they don't exist on that player's copy at all. |
| Custom shaders | Custom Shaders | Materials get their shaders replaced; nothing is removed. |

[Content Filtering](/cck/content-filtering#filter-settings) has the defaults and the collision settings on the Interactions tab.

## Unity Event targets

Persistent calls on the UnityEvents of these components are checked when the content loads: [CVR Attachment](/cck/components/cvr-attachment), [CVR Interactable](/cck/components/cvr-interactable) (Method Call operations and the seat events), [CVR Snapping Point](/cck/components/cvr-snapping-point), [CVR Video Player](/cck/components/cvr-video-player), [Combat System](/cck/components/combat-system), [Game Instance Controller](/cck/components/game-instance-controller), [Object Health](/cck/components/object-health), the uGUI and TextMeshPro controls, `MPImage`, `SVGImage`, `EventTrigger`, `MagicaAvatar`, `MagicaPhysicsManager`, `RCC_UIDashboardObjects`, the Final IK `InteractionObject` and `VRIK` footstep events and `AzureTimeController`.

A call survives only if it has a target, the target's exact type and method are in the table below for this kind of content, and the target object sits inside the same avatar, prop or world. Anything else is switched off (its call state set to Off), not deleted, and the verbose log says why (see [Finding out what was removed](#finding-out-what-was-removed)). Properties below are their setters, which is how the Unity Event dropdown shows them. Old Rigidbody names are upgraded on load: `drag` becomes `linearDamping` and `angularDrag` becomes `angularDamping`, and the GameObject `active` setter becomes `SetActive`.

| Target | Allowed calls |
|--------|---------------|
| `GameObject` | `SetActive`, `active`; `name` in worlds only |
| `Transform`, `RectTransform` | `LookAt`, `SetAsFirstSibling`, `SetAsLastSibling`, `SetSiblingIndex`; `SetParent` in worlds only |
| `Animator` | `applyRootMotion`, `enabled`, `feetPivotActive`, `playbackTime`, `speed`, `stabilizeFeet`, `Play`, `PlayInFixedTime`, `ResetTrigger`, `SetTrigger`, `StartPlayback`, `StopPlayback`, `Update`, `WriteDefaultValues` |
| `AudioSource` | `bypassEffects`, `bypassListenerEffects`, `bypassReverbZones`, `clip`, `dopplerLevel`, `enabled`, `ignoreListenerPause`, `ignoreListenerVolume`, `loop`, `maxDistance`, `minDistance`, `mute`, `panStereo`, `pitch`, `playOnAwake`, `reverbZoneMix`, `spatialBlend`, `spatializePostEffects`, `spread`, `time`, `timeSamples`, `volume`, `Pause`, `Play`, `PlayDelayed`, `PlayOneShot`, `Stop`, `UnPause`; `spatialize` in worlds only. `priority` can't be set from any content |
| `ParticleSystem` | `time`, `useAutoRandomSeed`, `Clear`, `Emit`, `Pause`, `Play`, `Simulate`, `Stop`, `TriggerSubEmitter` |
| `ParticleSystemRenderer` | `allowOcclusionWhenDynamic`, `allowRoll`, `cameraVelocityScale`, `enabled`, `lengthScale`, `material`, `maxParticleSize`, `mesh`, `minParticleSize`, `normalDirection`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `shadowBias`, `sharedMaterial`, `velocityScale` |
| `ParticleSystemForceField` | `endRange`, `gravityFocus`, `length`, `multiplyDragByParticleSize`, `multiplyDragByParticleVelocity`, `startRange`, `vectorField` |
| `MeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `material`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `sharedMaterial` |
| `SkinnedMeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `rootBone`, `sharedMaterial`, `sharedMesh`, `skinnedMotionVectors`, `updateWhenOffscreen` |
| `LineRenderer` | `enabled`, `endWidth`, `loop`, `material`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `useWorldSpace`, `widthMultiplier`, `Simplify` |
| `TrailRenderer` | `allowOcclusionWhenDynamic`, `autodestruct`, `emitting`, `enabled`, `endWidth`, `material`, `minVertexDistance`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `time`, `widthMultiplier`, `Clear` |
| `MeshFilter`, `LightProbeProxyVolume`, `ConstantForce` | `mesh`, `sharedMesh` on the mesh filter; `enabled` on the other two |
| Box, sphere, capsule and mesh colliders | `enabled`, `isTrigger`, `material`, `sharedMaterial`, plus `radius` (sphere, capsule), `height` and `direction` (capsule) and `convex` (mesh) |
| `WheelCollider` | `brakeTorque`, `enabled`, `forceAppPointDistance`, `isTrigger`, `mass`, `material`, `motorTorque`, `radius`, `sharedMaterial`, `sprungMass`, `steerAngle`, `suspensionDistance`, `wheelDampingRate`, `ResetSprungMasses` |
| `Rigidbody` | `angularDamping`, `detectCollisions`, `linearDamping`, `freezeRotation`, `isKinematic`, `mass`, `maxAngularVelocity`, `maxDepenetrationVelocity`, `sleepThreshold`, `solverIterations`, `solverVelocityIterations`, `useGravity`, `ResetCenterOfMass`, `ResetInertiaTensor`, `SetDensity`, `Sleep`, `WakeUp` |
| Fixed, hinge, spring, configurable and character joints | `autoConfigureConnectedAnchor`, `breakForce`, `breakTorque`, `connectedBody`, `connectedMassScale`, `enableCollision`, `enablePreprocessing`, `massScale`, plus `connectedAnchor` (fixed), `useLimits`, `useMotor`, `useSpring` (hinge), `damper`, `maxDistance`, `minDistance`, `spring`, `tolerance` (spring), `configuredInWorldSpace`, `projectionAngle`, `projectionDistance`, `swapBodies` (configurable), `enableProjection`, `projectionAngle`, `projectionDistance` (character) |
| `Cloth` | `bendingStiffness`, `collisionMassScale`, `damping`, `enableContinuousCollision`, `enabled`, `friction`, `selfCollisionDistance`, `selfCollisionStiffness`, `sleepThreshold`, `stiffnessFrequency`, `useGravity`, `useTethers`, `useVirtualParticles`, `worldAccelerationScale`, `worldVelocityScale`, `ClearTransformMotion`, `SetEnabledFading` |
| `Terrain` | 29 setters: `enabled`, `detailObjectDensity`, `detailObjectDistance`, `drawInstanced`, `drawTreesAndFoliage`, `treeBillboardDistance`, `treeDistance`, `terrainData`, `treeCrossFadeLength`, `treeMaximumFullLODCount`, `heightmapPixelError`, `heightmapMaximumLOD`, `basemapDistance`, `lightmapIndex`, `realtimeLightmapIndex`, `lightmapScaleOffset`, `realtimeLightmapScaleOffset`, `shadowCastingMode`, `reflectionProbeUsage`, `materialTemplate`, `drawHeightmap`, `allowAutoConnect`, `groupingID`, `patchBoundsMultiplier`, `treeLODBiasMultiplier`, `collectDetailPatches`, `editorRenderFlags`, `preserveTreePrototypeLayers`, `renderingLayerMask` |
| The six constraints | `constraintActive`, `enabled`, `locked`, `weight`, `RemoveSource`, plus `worldUpObject` (aim, look at) and `roll`, `useUpObject` (look at) |
| `NavMeshAgent` | `acceleration`, `agentTypeID`, `angularSpeed`, `areaMask`, `autoBraking`, `autoRepath`, `avoidancePriority`, `baseOffset`, `enabled`, `height`, `isStopped`, `radius`, `speed`, `stoppingDistance`, `updatePosition`, `updateRotation`, `updateUpAxis`, `ResetPath` |
| Final IK | `LookAtIK`, `CCDIK`, `LimbIK`, `FullBodyBipedIK`, `FABRIK`, `FABRIKRoot`: `enabled`, `Disable`, `UpdateSolverExternal`. `VRIK` adds `AutoDetectReferences`, `GuessHandOrientations`. `BipedIK`: `enabled`, `Disable`, `InitiateBipedIK`, `SetSpineWeight`, `SetToDefaults`, `UpdateBipedIK`, `UpdateSolverExternal`. `GrounderIK`, `GrounderBipedIK`: `enabled`, `ResetPosition`. Rotation limits: `enabled`, `Disable`, and `SetDefaultLocalRotation` except on the polygonal limit. `TwistRelaxer`: `enabled` |
| `Image` | `alphaHitTestMinimumThreshold`, `enabled`, `fillAmount`, `fillCenter`, `fillClockwise`, `fillOrigin`, `isMaskingGraphic`, `maskable`, `material`, `overrideSprite`, `pixelsPerUnitMultiplier`, `preserveAspect`, `raycastTarget`, `sprite`, `useSpriteMesh`, `CalculateLayoutInputHorizontal`, `CalculateLayoutInputVertical`, `DisableSpriteOptimizations`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetLayoutDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Text` | `alignByGeometry`, `enabled`, `font`, `fontSize`, `isMaskingGraphic`, `lineSpacing`, `maskable`, `material`, `raycastTarget`, `resizeTextForBestFit`, `resizeTextMaxSize`, `resizeTextMinSize`, `supportRichText`, `text`, and the same layout and dirty methods as `Image` except `DisableSpriteOptimizations` |
| `RawImage` | `enabled`, `isMaskingGraphic`, `maskable`, `material`, `raycastTarget`, `texture`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Canvas`, `GraphicRaycaster`, `CanvasGroup` | Canvas: `enabled`, `normalizedSortingGridSize`, `overridePixelPerfect`, `overrideSorting`, `pixelPerfect`, `planeDistance`, `referencePixelsPerUnit`, `scaleFactor`. Raycaster: `enabled`, `ignoreReversedGraphics`, `blockingObjects`, `blockingMask`. Canvas group (props and worlds only): `enabled`, `alpha`, `interactable`, `blocksRaycasts` |
| `Button`, `Toggle`, `Dropdown` | Button: `enabled`, `image`, `interactable`, `targetGraphic`. Toggle adds `group`, `isOn`, `SetIsOnWithoutNotify`. Dropdown: `alphaFadeSpeed`, `captionImage`, `captionText`, `enabled`, `image`, `interactable`, `itemImage`, `itemText`, `targetGraphic`, `value`, `Hide`, `RefreshShownValue`, `SetValueWithoutNotify`, `Show` |
| Layout | `ContentSizeFitter`: `enabled`, `SetLayoutHorizontal`, `SetLayoutVertical`. `HorizontalLayoutGroup`, `VerticalLayoutGroup`: the six `childControl`, `childForceExpand` and `childScale` setters, `enabled`, `spacing` and the four layout methods |
| `TMP_InputField` | `enabled`, `text`, `SetTextWithoutNotify`, `ForceLabelUpdate`, `MoveTextEnd`, `MoveTextStart` |
| CCK components with `enabled` only | Animator Driver, Material Driver, Material Updater, Movement Parent, Face Tracking, Particle Sound, Distance Constrain, Haptic Area Chest, every pointer and trigger component, Spawnable, Snapping Point, Global Material Property Updater, Nav Controller, Wheel Controller, Wheel Hub Controller, Combat System, Data Store, Timeline Sync |
| Other CCK components | Camera Helper: `TakeScreenshot`. Canvas Wrapper: `interactionDistance`, `UpdateColliderForRenderMode`. Input Field Keyboard Handler: `keyboardMode`. Skybox Manipulator: `SkyboxMaterial`, `UseCustomSkyboxMaterial`, `SkyboxMesh`, `UseCustomSkyboxMesh`, `CenterOnEye`, `OriginTransform`, `AlignToWorldSpace`, `LocalPosition`, `LocalRotation`, `LocalScale`. Audio Driver: `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound`. Parameter Stream: `CheckUpdate`. Pickup Object: `Drop`, `ResetLocation`, `ResetFlungStatus`, `IsPickupable`, `SetAutoHold`, `ForceRelease`, `ForcePickup`. Attachment: `Attach`, `DeAttach`. Interactable: `CustomTrigger`, `CustomTriggerAtIndex`, `CancelAllDelays`, `CancelDelayAtIndex`. Variable Buffer: `SetValue`. Object Health: `Respawn`, `Down`, `DealDamageManually`. Game Instance Controller: `EnemyScore`, `JoinTeamAutoBalance`, `LeaveTeam`, `OwnScore`, `StartGame`, `ToggleReady`, `TryJoinTeam`. Gun Controller: `GrantMagazineAmmo`, `GrantReserveAmmo`, `Reload`, `Shoot`, `ShootDown`, `ShootUp`. Video Player: `Next`, `Pause`, `Play`, `Previous`, `SetAudioMode`, `SetNetworkSync`, `SetUrl`. Shared Physics Controller: `SetDefaultUseGravity`, `SetDefaultIsKinematic`, `SetDefaultPlayerCollisionMode`. Leg: `SetUseTargetLocation`. All of these also allow `enabled` |
| Pickup markers and placards | Avatar Pickup Marker: `ShowAvatarDetailsPage`, `ChangeAvatar`, `SetGuid`. Spawnable Pickup Marker: `ShowSpawnableDetailsPage`, `SelectSpawnableForSpawn`, `SetGuid`. Content Placard: `SetAvatar`, `SetProp`, `SetWorld`, `SetGroup`, `SetProfile`, `Clear`, and `PrimaryAction`, `OpenDetails` in worlds only. All allow `enabled` |
| Worlds only | [CVR World](/cck/components/cvr-world): `ApplyMovementSettings`, `SetBaseMovementSpeed`, `SetSprintMultiplier`, `SetStrafeMultiplier`, `SetCrouchMultiplier`, `SetProneMultiplier`, `SetFlyMultiplier`, `SetInAirMovementMultiplier`, `SetJumpHeight`, `SetAirFriction`, `SetGravity`, `SetObjectGravity`, `SetPlayerGravityAlignmentMode`, `SetPlayerGravityCustomAlignmentValue`, `SetPlayerRemotePlayerVisibility`, `SetPlayerPropVisibility`. LTCGI Adapter: `SetGlobalState`, `SetVideoTexture`. `enabled` on Audio Material Parser, Custom Render Texture Updater and Global Shader Updater |
| Realistic Car Controller | `RCC_CarControllerV3`: `enabled`, `CheckGrounded`, `CreateWheelColliders`, `DetachTrailer`, `GearShiftDown`, `GearShiftTo`, `GearShiftUp`, `InitGears`, `KillEngine`, `KillOrStartEngine`, `PreviewSmokeParticle`, `Repair`, `SetCanControl`, `SetExternalControl`, `StartEngine`, `SetBehavior`. `RCC_WheelCollider`: `enabled`, `ApplyBrakeTorque`, `ApplyMotorTorque`, `CreateWheelColliders`, `SetBehavior`. `RCC_Light`, `RCC_Exhaust`: `enabled`, `CreateWheelColliders`, `SetBehavior`. `RCC_TruckTrailer`: `enabled`, `AttachTrailer`, `DetachTrailer`. The dashboard types and `RCC_TrailerAttachPoint`: `enabled` |
| Your WASM scripts, scripting build only | Calls to a `public` method of your `WasmBehaviour` that is marked `[ExternallyVisible]` and takes no parameter or one `int`, `float`, `string`, `bool` or `UnityEngine.Object`. The CCK build turns each such call into one the game allows (see [Unity Events Rewiring](/wasm/unity-events-rewiring)), and `enabled` stays settable |

A few types are on the list with no allowed calls at all, among them the Dynamic Bone and Magica Cloth components, `CanvasRenderer` and `PlayerMaterialParser`. TextMeshPro text components (`TextMeshPro`, `TextMeshProUGUI`) are not targets, so you can't set their text from a Unity Event; `TMP_InputField.text` is the only TextMeshPro text you can set this way.

## Animation events

Animation events in clips used by your animators are filtered when the content loads. An event survives only if its function name is one of these, and it then runs on the matching component on the animator's GameObject. Every other event is removed from the clip, so an animation event can't call your own scripts; on the scripting build that includes WASM scripts, which you call from a Unity Event instead.

| Component | Function names |
|-----------|----------------|
| [CVR Attachment](/cck/components/cvr-attachment) | `Attach`, `DeAttach` |
| [CVR Interactable](/cck/components/cvr-interactable) | `CustomTrigger` |
| [CVR Spawnable](/cck/components/cvr-spawnable) | `DestroyProp`, `DestroyThis` |
| [CVR Camera Helper](/cck/components/cvr-camera-helper) | `TakeScreenshot` |
| [CVR Audio Driver](/cck/components/cvr-audio-driver) | `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound` |

## Related

See [Content Limits](/cck/content-limits) for count caps, [Content Filtering](/cck/content-filtering) for the player's filter settings and the rest of what happens at load, and [Components Reference](/cck/components/) for each CCK component.
