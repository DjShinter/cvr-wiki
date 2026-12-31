---
title: LocalPlayer.CharacterController
description: "Sa CVR.LocalPlayer.CharacterController, mababasa at mababago ang mga setting ng paggalaw ng lokal na manlalaro, gaya ng bilis, friction, pagtalon, gravity, puwersa, teleport at pagpigil sa paggalaw. Kasama ang bawat signature at mga value na ibinabalik ng Reset()."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "1618d0a92b50"
---

Binabago ng `CVR.LocalPlayer.CharacterController` ang paggalaw ng manlalaro sa computer na ito para sa mga feature gaya ng mga zone na mahina ang gravity, mga jump pad, speed boost, teleport at pag-aayos ng paglangoy at paglipad. Isa itong static na class na may 138 member, at palaging sa lokal na manlalaro ng client na nagpapatakbo ng linya ng code umiiral ang epekto nito.

## Saklaw ng paggamit at apektadong manlalaro [#where-it-works-and-whom-it-moves]

Gumagana sa mga script ng world, prop at avatar ang lahat ng getter (`Get*`, `Is*`, `Was*`, `Has*`, pati ang `ConstrainVectorToPlane` at `ConstrainDirectionToPlane`). Ang lahat ng may binabago (mga setter, puwersa, teleport, `PauseGroundConstraint`, `Reset`) ay gumagana sa mga script ng world at prop at naglalabas ng exception sa mga script ng avatar sa kasalukuyang build ng laro.

Lokal na manlalaro lamang ang binabago ng mga tawag, pero tumatakbo ang mga script ng world sa bawat client at ang mga script ng prop sa bawat client na pumapayag na patakbuhin ang mga ito. Kaya binabago ng `SetMaxWalkSpeed(6f)` na walang kondisyon sa isang prop ang bawat manlalarong nagpapatakbo ng script ng prop sa kani-kanilang client. Hindi nililimitahan ng laro ang mga tawag na ito sa world o sa nag-spawn ng prop. Lagyan ng kondisyon ang mga tawag. Sa trigger event, gamitin ang paghahambing na `player == LocalPlayer.PlayerObject`, at sa prop na dapat makaapekto lamang sa nag-spawn nito, suriin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (sa world, `Any` ang ibinabalik ng tawag na iyon at hindi `Self`).

Tinatawag ng laro ang `Reset()` kapag umalis ang manlalaro sa world, kaya hindi nadadala sa susunod na world ang mga pagbabago. Sa loob ng world, mananatili ang mga ito hanggang sa ibalik ang mga dating value, tawagin ang `Reset()`, o tumakbo ang isang setter ng `CVRWorld` (tingnan sa ibaba). Nasa metro ang mga distansiya, metro bawat segundo ang bilis at segundo ang oras, gaya sa buong Unity.

## Mga setting ng paggalaw sa world [#the-worlds-movement-settings]

Isinusulat din ng component na `CVRWorld` ng world ang ilan sa parehong mga value (tingnan ang [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Kapag naka-enable ang Advanced Settings, itinatakda ng Base Movement Speed ang bilis ng paglakad, paglangoy at paglipad. Itinatakda naman ng Jump Height ang jump impulse, na katumbas ng square root ng 36 na minultiply sa taas. Sa default na taas na 1, 6 ang impulse, at sa taas na 2, humigit-kumulang 8.5 ito. Kapag hindi naka-enable ang Advanced Settings, 2 at 6 ang isinusulat ng component. Isinusulat ang mga ito kapag nag-load ang world at sa tuwing tinatawag ng UnityEvent ang `ApplyMovementSettings` o isa sa mga setter ng `CVRWorld` gaya ng `SetBaseMovementSpeed`, `SetJumpHeight` o `SetGravity`, kaya napapalitan ang anumang itinakda ng script para sa apat na value na iyon.

Hindi ibinabalik ng `Reset()` ang mga value ng `CVRWorld`. Isinusulat nito ang mga default na value ng laro sa mga talahanayan sa ibaba. Sa world na may sariling mga setting ng paggalaw, basahin muna ang mga value gamit ang mga getter bago baguhin ang mga ito at ibalik ang mga dating value kapag tapos na.

Mga base na bilis ang mga ito. Habang nag-i-sprint ang manlalaro, minumultiply ang bilis ng paglakad at paglangoy sa Sprint Multiplier ng world (2 bilang default). Sa pag-crouch at pagdapa, Crouch at Prone multiplier (0.5 at 0.3) ang ginagamit sa halip, maliban kung gumagamit ng full body tracking. Umiiral ang Strafe at In-Air Movement multiplier habang gumagalaw nang patagilid o nasa ere ang manlalaro. Minumultiply ang bilis ng paglipad sa Fly Multiplier (5 bilang default; sa VR, habang nakapindot lamang ang jump control, maliban kung naka-enable ang VR Fast Flight) at sa karagdagang 2.5 habang nag-i-sprint. Kaya sa default na mga multiplier, nakalilipad ang manlalaro sa desktop nang 50 m/s gamit ang `SetMaxFlySpeed(10f)`, o 125 m/s habang nag-i-sprint. Para sa manlalarong nag-enable ng Scale Movement Speed with Avatar Scale sa mga setting ng laro, minumultiply din ang bawat bilis sa `LocalPlayer.GetPlaySpaceScale()`, na nililimitahan sa pagitan ng 0.05 at 1, kaya mas mabagal ang paggalaw kapag maliit ang avatar.

## Collider at pagsayad sa lupa [#collider-and-ground]

| Setting | Pagbasa | Pagsulat | Itinatakda ng `Reset()` |
| --- | --- | --- | --- |
| Gitna ng collider | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Laki ng collider | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Sentro ng paggalaw | `Vector3 GetWorldCenter()` | | |
| Movement capsule | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | Hindi nire-reset |
| Slope limit sa digri | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Override sa slope limit | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Taas ng hakbang | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Perch offset | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Karagdagang taas ng perch | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Mga layer na nakakabangga ng manlalaro | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | Hindi nire-reset |
| Pagpapanatili sa manlalaro sa lupa | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| State ng pagsayad sa lupa (read-only) | Kahulugan |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Nakasayad sa lupa ngayon o sa nakaraang hakbang ng paggalaw |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Nakasayad sa lupa na pasok sa slope limit |
| `bool IsGrounded()`, `bool WasGrounded()` | Nakatayo sa lupang puwedeng lakaran |
| `Vector3 GetLandedVelocity()` | Velocity sa huling paglapag |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | State ng ground constraint |

Pinapayagan ng `void PauseGroundConstraint(float seconds = 0.1f)` na makaalis sa lupa ang manlalaro sa loob ng itinakdang tagal. Tawagin ito bago mismo ilunsad o itulak pataas ang manlalaro, dahil kung hindi ay pananatilihin ng controller ang manlalaro sa lupa.

| Plane constraint | Kahulugan |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Nililimitahan ang paggalaw sa plane na may ganoong normal, halimbawa, `Vector3.forward` para sa side view |
| `void ResetPlaneConstraint()` | Inaalis ang limitasyon. Ginagawa rin ito ng `Reset()` |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Kasalukuyang limitasyon |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | I-project ang mga vector sa plane na iyon |

## Mga platform at physics object [#platforms-and-physics-objects]

| Setting | Pagbasa | Pagsulat | Itinatakda ng `Reset()` |
| --- | --- | --- | --- |
| Paggalaw kasabay ng platform na tinatayuan | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Pag-ikot kasabay ng platform | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Pagpapanatili ng velocity ng platform kapag umalis dito | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Pagtulak sa mga Rigidbody | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Lakas ng pagtulak | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

Pinapadaan ng `void IgnoreCollision(Collider collider, bool ignore)` ang manlalaro sa isang collider o pinapagana muli ang collision dito.

## Bilis at friction [#speeds-and-friction]

| Setting | Pagbasa | Pagsulat | Itinatakda ng `Reset()` |
| --- | --- | --- | --- |
| Bilis ng paglakad | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Pinakamababang bilis ng paglakad gamit ang analog input | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Acceleration | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Pagpreno habang naglalakad | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Friction sa lupa | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Limitasyon ng bilis ng pagbagsak | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Pagpreno habang bumabagsak | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Sideways friction habang bumabagsak | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Kontrol sa ere | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Bilis ng paglipad | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Pagpreno habang lumilipad | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Friction habang lumilipad | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Bilis ng paglangoy | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Pagpreno habang lumalangoy | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Friction habang lumalangoy | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Buoyancy | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Paggamit ng hiwalay na friction sa pagpreno | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Friction sa pagpreno | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Paggamit ng hiwalay na deceleration sa pagpreno | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Deceleration sa pagpreno | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Pagtulak pababa sa tinatayuan ng manlalaro | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Lakas ng pagtulak pababa | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

Mababasa ang kasalukuyang paggalaw gamit ang `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` at `float GetFallingTime()`.

## Pagtalon [#jumping]

| Setting | Pagbasa | Pagsulat | Itinatakda ng `Reset()` |
| --- | --- | --- | --- |
| Pinapayagang pagtalon | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Bilang ng talon bago lumapag | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Lakas ng pagtalon | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Pinakamahabang tagal ng pagpindot na nagdaragdag sa taas ng talon | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Tagal bago lumapag kung kailan tinatanggap pa ang pagpindot sa jump control | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Tagal mula sa pag-alis sa lupa kung kailan tinatanggap pa ang pagpindot sa jump control | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

Nagbibigay ng impormasyon tungkol sa kasalukuyang pagtalon ang `float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` at `int GetJumpCurrentCount()`. Para makatalon nang dalawang beses ang manlalaro, tawagin ang `SetJumpMaxCount(2)`.

## Puwersa at velocity [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Ipasa ang `forceMode` bilang `UnityEngine.ForceMode` na na-cast sa `int`. Ang `(int)ForceMode.Force` ay 0, `Impulse` ay 1, `VelocityChange` ay 2 at `Acceleration` ay 5. Idinadagdag ng `LaunchCharacter` ang `launchVelocity` sa velocity ng manlalaro, at kapag nakatakda ang bawat flag, pinapalitan nito ang kaukulang bahagi ng velocity (pataas at pababa, o patagilid) sa halip na idagdag ito.

Inilulunsad ng jump pad na ito, isang script ng world sa trigger collider, ang sinumang tumapak dito sa sariling client ng manlalaro.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class JumpPad : WasmBehaviour
{
    public float launchSpeed = 12f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject) return;
        // Let go of the ground first, or the controller snaps the player back down.
        LocalPlayer.CharacterController.PauseGroundConstraint(0.2f);
        LocalPlayer.CharacterController.LaunchCharacter(transform.up * launchSpeed, true, false);
    }
}
```

## Posisyon, rotation at teleport [#position-rotation-and-teleport]

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void MoveTo(Vector3 position);
public static void OffsetBy(Vector3 offset);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

Ang `GetPosition()` ay ang posisyon ng manlalaro. Sa desktop, ito ang posisyon ng player object, at sa VR, ang point sa sahig sa ilalim ng headset. Ang `GetRotation()` ay ang rotation ng player object sa desktop at ang direksiyong hinaharap ng headset sa VR.

| Tawag | Gamit |
| --- | --- |
| `TeleportTo` | Inilalagay ang manlalaro sa `position`, inaalis ang mga puwersa at ang platform na tinayuan, at itinatakda sa zero ang velocity maliban kung true ang `preserveVelocity`. Hinahanap ng `updateGround` ang lupa sa bagong puwesto. Sa `interpolate: false`, makikita ng ibang manlalaro ang agarang paglipat. Sa `true`, makikita nilang may interpolation ang paglipat gamit ang overload na walang rotation, samantalang palaging agaran ang paglipat sa overload na may rotation |
| `MoveTo`, `OffsetBy` | Inililipat ang posisyon ng manlalaro sa `position` o ayon sa `offset` at pinananatili ang velocity |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Direktang itinatakda ang controller nang walang correction para sa VR na ginagawa ng `TeleportTo` at `MoveTo`, kaya sa VR nalilihis ang posisyon ng manlalaro nang katumbas ng playspace offset nito |
| `SignalDiscontinuity()` | Sinasabihan ang mga client ng ibang manlalaro na huwag i-interpolate ang paggalaw ng agarang paglipat na ginawa sa ibang paraan |

Tinatanggihan ng `TeleportTo`, `MoveTo` at `OffsetBy` ang target na mahigit 50,000 m mula sa origin ng world o may value na hindi numero. Isinusulat ang `Attempted to teleport further than the maximum allowed bounds.` o `Attempted to move player further than the maximum allowed bounds.` sa log sa halip na ilipat ang manlalaro.

## Gravity at pagpigil sa paggalaw [#gravity-and-immobilize]

```csharp
public static bool HasOverrideGravity();
public static Vector3 GetOverrideGravity();
public static int GetOverrideGravityAlignmentMode();
public static void SetOverrideGravity(Vector3 gravity, int alignmentMode, float customAlignmentSpeed);
public static void ResetOverrideGravity();
public static int GetImmobilize();
public static void SetImmobilized(bool isImmobilized);
public static void Reset();
```

Pinapalitan ng `SetOverrideGravity` ang gravity na nararamdaman ng manlalaro, pati ang gravity mula sa mga gravity zone, hanggang sa tawagin ang `ResetOverrideGravity()`. Itinatakda ng `alignmentMode` kung paano iniikot ang manlalaro upang umayon sa gravity: `0` para sa awtomatikong pag-ayon, `1` para sa walang pag-ayon, `2` para sa agarang pag-ayon, at `3` para sa pag-ayon sa bilis na `customAlignmentSpeed`.

Pinananatili ng `SetImmobilized(true)` ang manlalaro sa puwesto gamit ang lock na umiiral kasabay ng mga lock ng laro mismo, kaya hindi nito napapalitan ang mga iyon. Iisang lock ang pinagsasaluhan ng lahat ng script sa client na ito, mula sa world at sa bawat na-load na prop. Binibitawan ito ng `SetImmobilized(false)` mula sa alinman sa mga iyon o ng `Reset()` ng anumang script, kaya maaaring mapalaya ng prop ang manlalarong pinipigilan ng world na gumalaw. Nagbabalik ang `GetImmobilize()` ng `1` kapag aktibo ang lock na iyon, `2` kapag ibang sistema lamang ang pumipigil sa paggalaw ng manlalaro, at `0` kapag wala nang pumipigil. Kung kailangang pigilan pa rin ng world ang paggalaw ng manlalaro, suriin ang `GetImmobilize()` at itakda muli ang lock.

Isinusulat ng `Reset()` ang mga value sa mga talahanayan sa itaas, inaalis ang gravity override at ang plane constraint at binibitawan ang shared na lock ng mga script na pumipigil sa paggalaw. Hindi nito binabago ang movement capsule o mga collision layer.

## Halimbawa [#example]

Ang zone na mahina ang gravity sa ibaba ay isang script ng world sa trigger collider. Binabago nito ang pagtalon at gravity ng sinumang pumasok dito sa sariling client ng manlalarong iyon at ibinabalik ang mga ito sa paglabas.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;
    public Vector3 gravity = new Vector3(0f, -3f, 0f);

    float savedJumpImpulse;
    bool inside;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || inside) return;   // each client only changes its own player
        inside = true;
        savedJumpImpulse = LocalPlayer.CharacterController.GetJumpImpulse();   // what CVRWorld or another script set
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(gravity, 0, 0f);   // 0 = Auto alignment
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !inside) return;
        inside = false;
        LocalPlayer.CharacterController.SetJumpImpulse(savedJumpImpulse);   // put back the value from before
        LocalPlayer.CharacterController.ResetOverrideGravity();
    }
}
```

Subukan ang zone gamit ang Build & Test. Sa lokal na test instance ng world na binuksan gamit ang Build & Test, iisa lamang ang manlalaro. Kaya para masuri kung naaapektuhan lamang ang pangalawang manlalaro kapag siya mismo ang pumasok sa zone, i-upload ang world at sumali sa parehong instance mula sa pangalawang client.

## Mga kaugnay na pahina [#related]

Saklaw ng [CVR API](cvr-bindings.md#localplayer) ang natitirang bahagi ng `LocalPlayer`, kabilang ang `Respawn()`. Sa [CVR Input](cvr-input.md), input ang ginagamit sa pagkontrol ng paggalaw sa halip na ang controller. Nakalista sa [Mga Event](../events.md) ang mga trigger event.
