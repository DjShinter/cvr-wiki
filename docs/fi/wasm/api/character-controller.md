---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController tarjoaa WASM-skripteille metodit, joilla voi lukea ja muuttaa paikallisen pelaajan liikkumiseen, hyppyihin, painovoimaan ja sijaintiin liittyviä arvoja."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

`CVR.LocalPlayer.CharacterController`-luokalla voi muuttaa paikallisen pelaajan liikkumista esimerkiksi alueilla, joilla painovoima on tavallista heikompi, sekä toteuttaa hyppyalustoja, teleporttauksia ja nopeuden lisäyksiä. Staattisen luokan 138 isäntäfunktiota kattavat törmäyttimen muodon, maakosketuksen, kävelyn, putoamisen, lentämisen ja uinnin säädöt sekä hypyt, voimat, teleporttaukset ja painovoiman korvaamisen.

Sidonnat ovat sekä maailmaskriptien että propien skriptien käytettävissä. Lukumetodit eivät tarkista käyttöoikeuksia, ja tilaa muuttavat metodit tarkistavat vain omistajuuden maskilla `Any`, joten tässä buildissa mikä tahansa propin skripti voi muuttaa paikallisen pelaajan liikkumista. Kun maailma poistetaan muistista, kaikki asetukset palautuvat oletusarvoihinsa.

## Rajapinta ja sidonnat [#where-it-lives]

| Kerros | Tyyppi |
| --- | --- |
| C#-rajapinta, jota vasten skripti käännetään | `CVR.LocalPlayer` |
| CCK:n isäntäsidonnat | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Pelin isäntäsidonnat | `LocalPlayerCharacterControllerBindings` |
| Pelin kääreluokka, jota sidonnat kutsuvat | `CVRCharacterController` |

`CVR`-moduulin tuontien nimet noudattavat muotoa `CharacterController_fn_<Method>_<n>`, joten metodin `TeleportTo` kaksi ylikuormitusta tuodaan nimillä `CharacterController_fn_TeleportTo_1` ja `CharacterController_fn_TeleportTo_2`.

## Käyttöoikeudet [#access]

| Jäsenryhmä | Omistaja | Käyttöalue | Vaikutus |
| --- | --- | --- | --- |
| Lukumetodit (`Get*`, `Is*`, `Was*`, `Has*`) sekä `ConstrainVectorToPlane` ja `ConstrainDirectionToPlane` | ei tarkistusta | ei tarkistusta | Toimivat kaikissa skripteissä |
| Muut jäsenet (kirjoitusmetodit, voimat, teleporttaukset ja `Reset`) | Any | Any | Toimivat maailman ja esineiden skripteissä jokaisella peliasiakkaalla. Käyttö on estetty avatarien skripteissä tässä koontiversiossa |

Molemmat linkittäjät sitovat koko luokan (`BindingManager.BindManualShared`), eikä pelin build rajaa tilaa muuttavia metodeja maailmaskripteihin tai propin maailmaan tuoneen pelaajan peliasiakkaaseen. Esimerkiksi propin skriptin `SetMaxWalkSpeed`-kutsu suoritetaan jokaisella peliasiakkaalla, jolla prop on ladattuna, ja muuttaa kullakin niistä paikallisen pelaajan liikeohjaimen nopeusasetusta. Rajaa vaikutus tarvittaessa propin maailmaan tuoneeseen pelaajaan tarkistamalla skriptissä ennen kutsua esimerkiksi ehto `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Kun maailma poistetaan muistista, `WorldManager.OnWorldUnloaded` kutsuu metodia `CVRCharacterController.Reset()` ja palauttaa myös muun globaalin tilan. Liikeohjaimen asetuksiin tehdyt muutokset eivät siksi siirry seuraavaan maailmaan. Metodia `Reset()` voi kutsua myös skriptistä.

## Törmäytin ja maakosketus [#collider-and-grounding]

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

## Liikkuvat alustat ja fysiikan vuorovaikutukset [#platforms-and-physics-interaction]

| Jäsenet |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Nopeudet ja kitka [#speeds-and-friction]

| Tila | Jäsenet |
| --- | --- |
| Kävely | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Putoaminen | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Lentäminen | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Uinti | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Erilliset jarrutusarvot | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Seistessä alaspäin kohdistuva voima | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Nopeuden luku | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Hyppääminen [#jumping]

| Jäsenet |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Voimat ja nopeus [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Välitä `forceMode`-parametrina valitun `UnityEngine.ForceMode`-arvon kokonaislukuvastine.

## Sijainti, kierto ja teleporttaus [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` kasvattaa paikallisen pelaajan sijainnin jatkuvuutta kuvaavaa versionumeroa, jotta muut järjestelmät eivät interpoloi sijaintia skriptillä tehdyn äkillisen siirron alku- ja loppukohdan välillä. `TeleportTo` hoitaa siirron liikeohjaimen omalla teleporttaustoiminnolla.

## Painovoima ja liikkeen lukitseminen [#gravity-and-immobilize]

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

Välitä `alignmentMode`-parametrina pelin `GravitySystem.PlayerAlignmentMode`-luettelotyypin arvo kokonaislukuna. Vaihtoehdot ovat `0` (Auto), `1` (Disabled), `2` (Instantly) ja `3` (Custom), joista viimeinen käyttää parametria `customAlignmentSpeed`.

`SetImmobilized` asettaa liikeohjaimeen nimetyn lukon, joka toimii rinnakkain muiden järjestelmien liikelukkojen kanssa.

`Reset()` palauttaa kaltevuusrajan sekä askelmien, reunoilla seisomisen, nopeuden, kitkan ja hyppyjen asetukset oletusarvoihinsa. Samalla se palauttaa tavallisen painovoiman ja vapauttaa liikelukon.

## Esimerkki [#example]

Kun pelaaja astuu esimerkin alueelle, skripti muuttaa hyppyimpulssia ja heikentää painovoimaa vain kyseisen pelaajan peliasiakkaalla. Kun pelaaja poistuu alueelta, skripti palauttaa oletusarvot.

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

## Aiheesta lisää [#related]

`CVR`-moduulin muut toiminnot on kuvattu sivulla [CVR:n isäntäfunktiot](cvr-bindings.md). Vaihtoehtoinen tapa ohjata liikkumista syötteillä on kuvattu sivulla [CVR:n syötteet](cvr-input.md). Käyttörajoituksista on lisätietoa sivulla [Käyttöoikeudet ja pääsynhallinta](../permissions.md).
