---
title: "Dynamics: Dynamic Bones, Magica Cloth and Wind"
description: "How the current game build runs secondary motion on avatars and props: Dynamic Bones, Magica Cloth 1 and 2, intercollision, the CVRWindZone wind system, networked gravity, teleport resets and the content filters that remove them."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
---

Secondary motion is everything that swings, bounces or flows on its own: hair, tails, ears, skirts and cloth. ChilloutVR runs three systems for it, Dynamic Bones, Magica Cloth 1 and Magica Cloth 2, and this page covers what the game does to them once your avatar or prop is loaded: which culling settings it overrides, how other players' hands touch your dynamics, how wind and gravity reach them, and what a viewer's content filter removes.

## Supported systems

None of the three ship with the CCK. You import the package from the Unity Asset Store into your project and use its components as normal; the CCK has no add-on module for them. The game brings its own copy of each system and runs your serialized components with it.

| System | Allowed on | Notes |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatars, props, worlds | The game runs them through its own job based implementation (`Zettai.DbJobsAvatarManager`). Multi root components apply their distribution curves to every root. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatars, props, worlds | Supported without any CCK module. Mesh cloth, bone cloth and bone spring all work. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` and its colliders) | avatars, props, worlds | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` and the Magica Cloth 1 wind components are allowed in worlds only. |
| Unity `Cloth` | worlds only | Removed from avatars and props. |

Magica Cloth 2 is a paid asset you buy separately. The game references it by its usual assembly name `MagicaClothV2`, so import the package as it comes and don't rename its assembly definition. The current game build doesn't record which Magica Cloth 2 version it ships, so the release notes are the place to check before you upgrade your project copy.

## Culling settings the game enforces

When an avatar or prop loads, the game rewrites the camera culling settings on Magica components, so what you set in the inspector is not always what runs.

| Component | Your own avatar | Every other copy (other players' avatars and all props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Camera culling `Off` | Camera culling `Keep` (pause while hidden), method `ManualRenderer`, with the cloth's own source renderers as the culling renderers |
| Magica Cloth 2, bone cloth and bone spring | Camera culling `Off` | Left as you set it |
| Magica Cloth 1, all cloth | Culling mode overridden | Mesh cloth gets its culling mode overridden; other cloth is left as you set it |

Your own avatar's cloth never pauses, so it keeps simulating while you look away or use a mirror. If you leave Magica Cloth 2 bone cloth on the default `AnimatorLinkage` culling mode, it follows the avatar's `Animator`, and the game sets remote avatar Animators to Cull Update Transforms. That maps to `Reset`, so bone cloth on other players' avatars resets when none of its renderers are visible.

:::note[Coming in public-nightly]
Since build 27773289 (2026-12-30), the game sets remote avatar Animators to Always Animate instead of Cull Update Transforms, the same mode your own avatar uses. Bone cloth left on `AnimatorLinkage` then follows Always Animate on other players' avatars too, so it no longer resets while the avatar's renderers are off screen.
:::

On avatars the game also switches off Magica's own teleport handling (Magica Cloth 2 `teleportMode` is set to none, and Magica Cloth 1 `ResetAfterTeleport` is cleared) because it resets cloth itself, see [Teleports](#teleports) below.

## Intercollision

Intercollision lets one player's colliders push another player's Dynamic Bones and Magica Cloth 2. It is handled by `CVRDynamicsManager` and is controlled entirely by each viewer's settings, so you can't force it on or off from your avatar. Magica Cloth 1 takes no part in it.

| Setting key | Values | Value after the settings migration | What it controls |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | on, off | on | Master switch. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Whose dynamics your colliders may touch. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Whose colliders may touch your dynamics. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Collisions between two other parties. With `Friends`, both have to be your friends. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Which colliders are shared, by the humanoid bone they sit under. |

The placement of a collider is the nearest humanoid bone found by walking up its parents (at most 20 levels). `Hands` shares colliders under the left or right hand bone, `HandAndFingers` adds the finger bones, and `Everything` shares all of them, including colliders that sit under no humanoid bone at all.

The game only treats a player's avatar as "you" or "a friend". Props count as their spawner's friend status, and a prop you spawned yourself counts as neither yours nor a friend's. With the default `Friends` relations your own hands therefore don't touch the cloth on your own props; that needs `Everyone`.

### Default hand colliders

So that hands work on every avatar, the game gives each humanoid avatar a Dynamic Bone collider and a Magica Cloth 2 capsule collider on both hand bones when it finds none under that hand. Their size comes from the measured hand bone lengths. If you already have a collider of that type anywhere under a hand, the game uses yours and marks it as a hand collider instead of adding one. Placing your own hand colliders is the way to control how big your hands feel to other people's dynamics.

### Which colliders are shared

Not every collider takes part. For Dynamic Bones, a collider is skipped when its `Bound` is `Inside`, when it is a plane collider, or when its size (largest axis of its world scale times the largest of its radius, second radius and height) is over `0.5`. For Magica Cloth 2, plane colliders are never shared.

To keep a Dynamic Bone collider private, put `NIC` inside square brackets in its GameObject's name, for example `HandCollider [NIC]`. The game matches the pattern `\[.*NIC.*\]` (case sensitive) when the collider starts and turns intercollision off for it, so it still affects your own bones but nobody else's. There is no such name tag for Magica Cloth 2 colliders.

### Global collisions for Magica Cloth 2

Since 2026.4.0, Magica Cloth 2 intercollision runs through a shared collider pool instead of adding every allowed collider to every cloth. Each cloth only receives colliders from avatars and props whose reference point is within 3 m of its own, and the game refreshes the pool about once a second. This is what keeps crowded instances with the global relation enabled from hitching. Dynamic Bone intercollision has no such distance limit.

## Wind

All wind in the game goes through one component, `ABI.CCK.Components.CVRWindZone` in `Assembly-CSharp.dll`. It isn't in the CCK. Instead, when a world or prop loads, the game adds a `CVRWindZone` next to every Unity `WindZone`, Magica Cloth 2 `MagicaWindZone` and Magica Cloth 1 wind component it finds, copies that component's settings into it, and then creates the missing counterparts on the same object. One zone then drives Unity's own wind (terrain trees and anything else that reads Unity Wind Zones), Magica Cloth 1, Magica Cloth 2 and Dynamic Bones together.

Wind sources are allowed on props and worlds only. Unity Wind Zones are no longer allowed on avatars, and neither are `MagicaWindZone` or `CVRWindZone`, so an avatar can't blow on its own hair. The Dynamic Bone wind setting that used to exist is gone: wind always applies to Dynamic Bones, and a viewer who doesn't want it removes wind zones from props with the wind zone content filter.

| `CVRWindZone` field | Default | Range | Notes |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Values below. |
| `windMain` | `5` | `0` to `30` | Strength. |
| `windTurbulence` | `1` | `0` to `1` | |
| `radius` | `10` | | Sphere modes. Multiplied by the zone's world scale on X (`lossyScale.x`), so scaling the object scales the sphere. |
| `boxSize` | `(10, 10, 10)` | | Box mode. |
| `directionAngleX`, `directionAngleY` | `0` | `-180` to `180` | Direction for the directional modes, relative to the object. The Unity Wind Zone the game creates for it is a child that takes these angles as its local rotation, so Unity's wind turns with the object as well. |
| `windPulseMagnitude` | `0.5` | `0` to `1` | Passed to Unity's wind. |
| `windPulseFrequency` | `0.5` | `0` to `10` | Passed to Unity's wind and Magica Cloth 1. |
| `attenuation` | ease in out from `1` to `0` | | Falloff across the area, from center to edge. |
| `isAddition` | `false` | | Additive zone, see below. |

| Mode | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` with `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` with `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` with `radius` |

When the game converts existing components, a Unity Wind Zone set to Directional becomes `GlobalDirectional` and one set to Spherical becomes `SphereRadial`, keeping strength, turbulence and both pulse values. A `MagicaWindZone` keeps its mode, strength, turbulence, direction, attenuation, size and additive flag. A Magica Cloth 1 directional wind becomes `GlobalDirectional` and an area wind becomes `BoxDirectional` or `SphereDirectional`. Values the source doesn't have stay at the defaults above.

### How Dynamic Bones combine zones

Dynamic Bones copy Magica Cloth 2's way of adding up wind. Each frame the game samples the wind at one point per set of Dynamic Bones (the center of that avatar's or prop's bones), not per bone:

1. Every zone that produces a noticeable force at that point is considered. A global zone counts as infinitely large.
2. Of the non additive zones, the one with the smallest volume supplies the base force, so a small gust zone inside a world wide breeze replaces the breeze.
3. Up to three additive zones add their force on top, in the order they were enabled. Further additive zones are ignored.

## Gravity

Gravity zones and changed world gravity bend your dynamics too. The direction is networked: your client puts the gravity it applies to you into your movement packet, and every other client applies that direction to the Dynamic Bones, Magica Cloth 1 and Magica Cloth 2 on its copy of your avatar. No client has to sample gravity for every avatar in the instance any more, and everyone sees your hair fall the same way. See [Gravity Zone](/cck/components/gravity-zone) for the zones themselves.

## Teleports

When you teleport without interpolation (respawning is one case), your client bumps a continuity counter that travels in your movement packet. Your own client and every remote client then reset the Dynamic Bones, Magica Cloth 1 and Magica Cloth 2 on your avatar while keeping their current pose, so hair and cloth snap to the new position instead of stretching across the map or jittering. This is why the game turns off Magica's own teleport detection on avatars.

## Disabling Dynamic Bones

When a `DynamicBone` that the game is already simulating gets disabled, for example by an animation that toggles the component or its GameObject, the game puts its bones back to the local position and rotation they had when the component set up. The root bone keeps its position and only gets its rotation back when it doesn't branch into several children. Before build 27541677 (2026-12-20) the bones stayed in their last simulated pose.

## Content filters

A viewer's content filter can strip dynamics from your avatar or prop before it appears. The filters and their defaults are listed on [Content Filtering](/cck/content-filtering); this is what each one takes out of the dynamics systems.

| `Removable` flag | Removes |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, Magica Cloth 2 bone cloth and bone spring, Magica Cloth 1 `MagicaBoneCloth` and `MagicaBoneSpring` |
| `DynamicMesh` | Magica Cloth 2 mesh cloth, Magica Cloth 1 `MagicaMeshCloth` |
| `DynamicBones` and `DynamicMesh` together | Magica Cloth 1 `MagicaMeshSpring`, `MagicaRenderDeformer` and `MagicaVirtualDeformer` |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` and every Magica Cloth 1 and 2 collider |
| `WindZone` | Unity `WindZone`, `MagicaWindZone` and `CVRWindZone` on props |

Before 2026.4.0 the Dynamic Mesh filter only removed Magica Cloth 2 mesh cloth when Dynamic Bones was filtered as well. Now each filter removes its own cloth type on its own.

Build your avatar so it still looks right with dynamics removed: a skirt that only reads as a skirt while the cloth is simulating will look broken to anyone who filters it out.

## Related

[Scaling and Culling](/avatars/scaling-and-culling) covers what happens to dynamics on remote avatars that are culled. [CVR Avatar](/cck/components/cvr-avatar) is the root component, and [CVR Pointer](/cck/components/cvr-pointer) explains why pointers shouldn't sit under Magica Cloth.
