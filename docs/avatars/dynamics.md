---
title: "Dynamics: Dynamic Bones, Magica Cloth and Wind"
description: "How the current game build runs secondary motion on avatars and props: Dynamic Bones, Magica Cloth 1 and 2, intercollision, wind zones, networked gravity, teleport resets and the content filters that remove them."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
---

Secondary motion is everything that swings, bounces or flows on its own: hair, tails, ears, skirts and cloth. ChilloutVR runs three systems for it, Dynamic Bones, Magica Cloth 1 and Magica Cloth 2. This page covers what the game does to them once your avatar or prop is loaded: which culling settings it overrides, how other players' hands touch your dynamics, how wind and gravity reach them, and what a viewer's content filter removes.

## Supported systems

None of the three ship with the CCK. You import the package from the Unity Asset Store into your project and use its components as normal; the CCK has no add-on module for them. The game brings its own copy of each system and runs your saved components with it.

| System | Allowed on | Notes |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatars, props, worlds | The game runs them with its own implementation, so a few details differ from the Asset Store version: multi root components apply their distribution curves to every root. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatars, props, worlds | Mesh cloth, bone cloth and bone spring all work. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` and its colliders) | avatars, props, worlds | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` and the Magica Cloth 1 wind components are allowed in worlds only. |
| Unity `Cloth` | worlds only | Removed from avatars and props. |

Magica Cloth 2 is a paid asset you buy separately. The game references it by its usual assembly name `MagicaClothV2`, so import the package as it comes and don't rename its assembly definition. Check the release notes for the Magica Cloth 2 version the game ships before you upgrade your project copy.

## Culling settings the game enforces

When an avatar or prop loads, the game rewrites the camera culling settings on Magica components, so what you set in the inspector is not always what runs.

| Component | Your own avatar | Every other copy (other players' avatars and all props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Camera culling `Off` | Camera culling `Keep` (pause while hidden), method `ManualRenderer`, with the cloth's own source renderers as the culling renderers |
| Magica Cloth 2, bone cloth and bone spring | Camera culling `Off` | Left as you set it |
| Magica Cloth 1, all cloth | Culling mode overridden | Mesh cloth gets its culling mode overridden; other cloth is left as you set it |

Your own avatar's cloth never pauses, so it keeps simulating while you look away or use a mirror. If you leave Magica Cloth 2 bone cloth on the default `AnimatorLinkage` culling mode, it follows the avatar's `Animator`, and the game sets every avatar `Animator`, other players' copies included, to Always Animate. Magica maps that to culling `Off`, so bone cloth on other players' avatars keeps simulating while none of its renderers are visible. Distance, view and rank culling still deactivate the whole avatar, cloth included (see [Scaling and Culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

On avatars the game also switches off Magica's own teleport handling (Magica Cloth 2 `teleportMode` is set to none, and Magica Cloth 1 `ResetAfterTeleport` is cleared) because it resets cloth itself, see [Teleports](#teleports) below.

## Intercollision

Intercollision lets one player's colliders push another player's Dynamic Bones and Magica Cloth 2. It is controlled entirely by each viewer's settings under Settings > Interactions > Dynamic Bone Interaction, so you can't force it on or off from your avatar. Magica Cloth 1 takes no part in it.

| Setting (key) | Values | Default | What it controls |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | on, off | on | Master switch. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Whose dynamics your colliders may touch. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Whose colliders may touch your dynamics. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Collisions between two other parties. With Friends, both have to be your friends. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Which colliders are shared, by the humanoid bone they sit under. |

The placement of a collider is the nearest humanoid bone found by walking up its parents (at most 20 levels). Hands shares colliders under the left or right hand bone, HandAndFingers adds the finger bones, and Everything shares all of them, including colliders that sit under no humanoid bone at all.

The game only treats a player's avatar as "you" or "a friend". Props count as their spawner's friend status, and a prop you spawned yourself counts as neither yours nor a friend's. With the default Friends relations your own hands therefore don't touch the cloth on your own props; that needs Everyone.

### Default hand colliders

So that hands work on every avatar, the game gives each humanoid avatar a Dynamic Bone collider and a Magica Cloth 2 capsule collider on both hand bones when it finds none under that hand. Their size comes from the measured hand bone lengths. If you already have a collider of that type anywhere under a hand, the game uses yours and marks it as a hand collider instead of adding one. Placing your own hand colliders is the way to control how big your hands feel to other people's dynamics.

### Which colliders are shared

Not every collider takes part. For Dynamic Bones, a collider is skipped when its `Bound` is `Inside`, when it is a plane collider, or when its size (largest axis of its world scale times the largest of its radius, second radius and height) is over `0.5`. For Magica Cloth 2, plane colliders are never shared.

To keep a Dynamic Bone collider private, put `NIC` inside square brackets in its GameObject's name, for example `HandCollider [NIC]`. The game matches the pattern `\[.*NIC.*\]` (case sensitive) when the collider starts and turns intercollision off for it, so it still affects your own bones but nobody else's. There is no such name tag for Magica Cloth 2 colliders.

### Global collisions for Magica Cloth 2

Since 2026.4.0, Magica Cloth 2 intercollision runs through a shared collider pool instead of adding every allowed collider to every cloth. Each cloth only receives colliders from avatars and props whose reference point is within 3 m of its own, and the game refreshes the pool about once a second. This is what keeps crowded instances with Global Interaction enabled from hitching. Dynamic Bone intercollision has no such distance limit.

## Wind

Place one wind source in a prop or world, a Unity `WindZone` or a Magica Cloth 2 `MagicaWindZone` (the Magica Cloth 1 wind components work in worlds only), and it blows on everything: Unity's own wind (terrain trees and anything else that reads Unity Wind Zones), Magica Cloth 1, Magica Cloth 2 and Dynamic Bones. When the content loads, the game adds the matching wind for the other systems to that object, with the settings in the table below, so you don't need one of each. Wind from a Magica source also turns Unity's wind with the object.

Wind sources are allowed on props and worlds only. Unity Wind Zones and `MagicaWindZone` are not allowed on avatars, so an avatar can't blow on its own hair. The Dynamic Bone wind setting that used to exist is gone: wind always applies to Dynamic Bones, and a viewer who doesn't want it removes wind zones from props with the Wind Zones content filter.

| You place | Becomes | Copied from your component | Not copied |
|-----------|---------|----------------------------|------------|
| Unity `WindZone`, Directional | Global directional | Main, Turbulence, Pulse Magnitude, Pulse Frequency. The direction is the object's forward. | |
| Unity `WindZone`, Spherical | Sphere radial | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. The zone always gets a radius of `10`, and the game sets the Unity zone's own Radius to `10` as well. |
| `MagicaWindZone` | The same mode: global, sphere, box or sphere radial | Main, turbulence, direction angles, attenuation, the additive flag, and the radius or box size | Pulse magnitude and frequency |
| Magica Cloth 1 directional wind | Global directional | Main, turbulence, frequency, direction | Pulse magnitude |
| Magica Cloth 1 area wind | Box directional or sphere directional | Main, turbulence, frequency, direction, area radius and size | Attenuation |

Values that aren't copied keep the game's defaults: strength `5` (range `0` to `30`), turbulence `1`, radius `10`, box size `10` on each axis, direction angles `0`, pulse magnitude `0.5`, pulse frequency `0.5`, an attenuation curve that eases from `1` at the centre to `0` at the edge, and not additive. Dynamic Bones measure a sphere zone as its radius times the object's X scale and a box zone in the object's local space, so scaling the object scales the area.

| Mode | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Global directional | Directional | Global | Directional wind |
| Sphere directional | Directional | Sphere | Area wind with the radius |
| Box directional | Directional | Box | Area wind with the box size |
| Sphere radial | Spherical | Sphere radial | Area wind with the radius |

### How Dynamic Bones combine zones

Dynamic Bones copy Magica Cloth 2's way of adding up wind. Each frame the game samples the wind at one point per set of Dynamic Bones (the center of that avatar's or prop's bones), not per bone:

1. Every zone that produces a noticeable force at that point is considered. A global zone counts as infinitely large.
2. Of the non additive zones, the one with the smallest volume supplies the base force, so a small gust zone inside a world wide breeze replaces the breeze.
3. Up to three additive zones add their force on top, in the order they were enabled. Further additive zones are ignored.

## Gravity

Gravity zones and changed world gravity bend your dynamics too. The direction is networked: your client puts the gravity it applies to you into your movement data, and every other client applies that direction to the Dynamic Bones, Magica Cloth 1 and Magica Cloth 2 on its copy of your avatar, so everyone sees your hair fall the same way. See [Gravity Zone](/cck/components/gravity-zone) for the zones themselves.

## Teleports

When you teleport without interpolation (respawning is one case), your own client and every remote client reset the Dynamic Bones, Magica Cloth 1 and Magica Cloth 2 on your avatar while keeping their current pose, so hair and cloth snap to the new position instead of stretching across the map or jittering. This is why the game turns off Magica's own teleport detection on avatars.

## Disabling Dynamic Bones

When a `DynamicBone` that the game is already simulating gets disabled, for example by an animation that toggles the component or its GameObject, the game puts its bones back to the local position and rotation they had when the component set up. The root bone keeps its position and only gets its rotation back when it doesn't branch into several children. Before build 27541677 (2026-12-20) the bones stayed in their last simulated pose.

## Content filters

A viewer's content filter can strip dynamics from your avatar or prop before it appears. Each entry under Removables in Settings > Content Filters can be set to Hide, Friends or Show; [Content Filtering](/cck/content-filtering) lists the defaults. This is what each one takes out of the dynamics systems.

| Filter | Removes |
|--------|---------|
| Bone Dynamics | `DynamicBone`, Magica Cloth 2 bone cloth and bone spring, Magica Cloth 1 `MagicaBoneCloth` and `MagicaBoneSpring` |
| Cloth Dynamics | Magica Cloth 2 mesh cloth, Magica Cloth 1 `MagicaMeshCloth` |
| Bone Dynamics and Cloth Dynamics together | Magica Cloth 1 `MagicaMeshSpring`, `MagicaRenderDeformer` and `MagicaVirtualDeformer` |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` and every Magica Cloth 1 and 2 collider |
| Wind Zones (props only) | Unity `WindZone` and `MagicaWindZone`, along with the wind the game added for them |

Before 2026.4.0 the Cloth Dynamics filter only removed Magica Cloth 2 mesh cloth when Bone Dynamics was filtered as well. Now each filter removes its own cloth type on its own.

Build your avatar so it still looks right with dynamics removed: a skirt that only reads as a skirt while the cloth is simulating will look broken to anyone who filters it out. To check, set Bone Dynamics and Cloth Dynamics to Hide with Filter Own Avatar left on (it applies the filters to your own avatar and is on by default), reload your avatar and look at it in a mirror.

## Related

[Scaling and Culling](/avatars/scaling-and-culling) covers what happens to dynamics on remote avatars that are culled. [CVR Avatar](/cck/components/cvr-avatar) is the root component, and [CVR Pointer](/cck/components/cvr-pointer) explains why pointers shouldn't sit under Magica Cloth.
