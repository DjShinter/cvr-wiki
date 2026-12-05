---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController antaa WASM-skriptin lukea ja säätää paikallisen pelaajan liikkumista, hyppyjä, painovoimaa ja sijaintia."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

`CVR.LocalPlayer.CharacterController`-luokalla voit muuttaa paikallisen pelaajan liikkumista, esimerkiksi tehdä matalan painovoiman alueita, hyppyalustoja, teleporttauksia ja nopeuslisäyksiä. Staattisella luokalla on 138 isäntäfunktiota. Niillä voit käsitellä törmäyttimen muotoa ja maakosketusta, säätää kävelyä, putoamista, lentämistä ja uintia sekä hallita hyppyjä, voimia, teleporttauksia ja painovoiman ohitusta.

Luokka on sidottu sekä maailman että esineiden skripteille. Lukumetodit toimivat ilman käyttöoikeustarkistusta, ja muuttavat metodit tarkistavat vain omistajamaskin `Any`. Tässä koontiversiossa mikä tahansa esineen skripti voi siis muuttaa paikallisen pelaajan liikkumista. Oletusasetukset palautuvat, kun maailma puretaan muistista.

## Rajapinta ja sidonnat

| Kerros | Tyyppi |
| --- | --- |
| C#-rajapinta, jota vasten skripti käännetään | `CVR.LocalPlayer` |
| CCK:n isäntäsidonnat | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Pelin isäntäsidonnat | `LocalPlayerCharacterControllerBindings` |
| Pelin kääreluokka, jota sidonnat kutsuvat | `CVRCharacterController` |

Tuonnit ovat `CVR`-moduulissa ja noudattavat nimimuotoa `CharacterController_fn_<Method>_<n>`. Esimerkiksi metodin `TeleportTo` kaksi ylikuormitusta ovat `CharacterController_fn_TeleportTo_1` ja `CharacterController_fn_TeleportTo_2`.

## Käyttöoikeudet

| Jäsenryhmä | Omistaja | Käyttöalue | Vaikutus |
| --- | --- | --- | --- |
| Lukumetodit (`Get*`, `Is*`, `Was*`, `Has*`) sekä `ConstrainVectorToPlane` ja `ConstrainDirectionToPlane` | ei tarkistusta | ei tarkistusta | Toimivat kaikissa skripteissä |
| Muut jäsenet (kirjoitusmetodit, voimat, teleporttaukset ja `Reset`) | Any | Any | Toimivat maailman ja esineiden skripteissä jokaisella peliasiakkaalla. Käyttö on estetty avatarien skripteissä tässä koontiversiossa |

Molemmat linkittäjät sitovat koko luokan (`BindingManager.BindManualShared`). Tässä koontiversiossa muuttavia metodeja voivat käyttää maailman lisäksi myös esineet kaikilla peliasiakkailla. Tämä on tärkeää etenkin esineissä. Jos esineen skripti kutsuu metodia `SetMaxWalkSpeed`, kutsu suoritetaan jokaisella peliasiakkaalla, joka on ladannut esineen, ja se muuttaa kunkin pelaajan omaa liikeohjainta. Jos haluat vaikuttaa vain esineen maailmaan tuoneeseen pelaajaan, tarkista kutsun ehto itse esimerkiksi lausekkeella `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

`WorldManager.OnWorldUnloaded` kutsuu metodia `CVRCharacterController.Reset()` ja palauttaa myös muun globaalin tilan, joten säätösi eivät siirry seuraavaan maailmaan. Voit kutsua metodia `Reset()` myös skriptistä.

## Törmäytin ja maakosketus

| Jäsenet | Huomautukset |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Vain luettavissa |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` palauttaa rinteen kaltevuusrajaksi 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` palauttaa arvon 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` palauttaa arvot 0,5 ja 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Keskeytä maahan sitova rajoite ennen kuin sinkoat pelaajan ylöspäin |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` kertoo edellisen simulaatioaskeleen tilan |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Rajoita liike tasoon |

## Alustat ja fysiikan vuorovaikutus

| Jäsenet |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Nopeudet ja kitka

| Tila | Jäsenet |
| --- | --- |
| Kävely | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Putoaminen | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Lentäminen | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Uinti | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Erilliset jarrutusarvot | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Seistessä alaspäin kohdistuva voima | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Nopeuden luku | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Hyppääminen

| Jäsenet |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Voimat ja nopeus

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Anna parametrille `forceMode` luettelotyypin `UnityEngine.ForceMode` arvo kokonaislukuna.

## Sijainti, kierto ja teleporttaus

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void OffsetBy(Vector3 offset);
public static void MoveTo(Vector3 position);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`SignalDiscontinuity()` kasvattaa paikallisen pelaajan jatkuvuusversion numeroa, jotta muut järjestelmät eivät interpoloi itse tekemäsi äkillisen sijainninmuutoksen yli. `TeleportTo` käyttää liikeohjaimen omaa teleporttaustoimintoa.

## Painovoima ja liikkeen lukitseminen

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

`alignmentMode` on pelin `GravitySystem.PlayerAlignmentMode`-luettelotyypin arvo kokonaislukuna. Vaihtoehdot ovat `0` Auto, `1` Disabled, `2` Instantly ja `3` Custom (käyttää parametria `customAlignmentSpeed`).

`SetImmobilized` asettaa liikeohjaimeen nimetyn lukon, joten muut järjestelmät voivat samaan aikaan pitää pelaajan paikallaan omilla lukoillaan.

`Reset()` palauttaa rinteen kaltevuuden, askelmien, reunalla seisomisen, nopeuden, kitkan ja hyppyjen oletusarvot, poistaa painovoiman ohituksen ja vapauttaa liikelukon.

## Esimerkki

Tämä matalan painovoiman alue muuttaa alueelle tulevan pelaajan hyppyä ja painovoimaa vain hänen omalla peliasiakkaallaan. Kun pelaaja poistuu alueelta, oletusarvot palautuvat.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(new Vector3(0f, -3f, 0f), 0, 0f);
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.Reset(); // also clears the gravity override
    }
}
```

## Katso myös

[CVR:n isäntäfunktiot](cvr-bindings.md) kattaa muut `CVR`-moduulin toiminnot. [CVR:n syötteet](cvr-input.md) ohjaa liikkumista syötteiden kautta liikeohjaimen sijaan. Katso myös [Käyttöoikeudet](../permissions.md).
