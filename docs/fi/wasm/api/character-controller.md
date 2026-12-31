---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController lukee ja säätää paikallisen pelaajan liikettä: nopeudet, kitka, hypyt, painovoima, voimat, teleporttaus ja liikelukko."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

`CVR.LocalPlayer.CharacterController`-luokalla voi muuttaa paikallisen pelaajan liikkumista esimerkiksi heikon painovoiman alueilla ja toteuttaa hyppyalustoja, nopeutuksia, teleporttauksia sekä säätää uintia ja lentämistä. Staattisessa luokassa on 138 jäsentä, ja ne vaikuttavat aina koodirivin suorittavan peliasiakkaan paikalliseen pelaajaan.

## Saatavuus ja vaikutuksen kohde [#where-it-works-and-whom-it-moves]

Kaikki lukumetodit (`Get*`, `Is*`, `Was*`, `Has*` sekä `ConstrainVectorToPlane` ja `ConstrainDirectionToPlane`) toimivat maailman, propin ja avatarin skripteissä. Tilaa muuttavat jäsenet (kirjoitusmetodit, voimat, teleporttaukset, `PauseGroundConstraint` ja `Reset`) toimivat maailman ja propin skripteissä, mutta aiheuttavat pelin nykyisessä buildissa poikkeuksen avatarin skripteissä.

Kutsut muuttavat vain paikallista pelaajaa, mutta maailmaskriptit suoritetaan kaikilla peliasiakkailla ja propien skriptit kaikilla peliasiakkailla, jotka sallivat niiden suorittamisen. Siksi propin ilman ehtoa tehtävä `SetMaxWalkSpeed(6f)`-kutsu muuttaa jokaisen pelaajan nopeutta tämän omalla peliasiakkaalla, jos asiakas suorittaa propin skriptiä. Peli ei rajaa kutsuja maailmaan tai propin maailmaan tuoneeseen pelaajaan. Rajaa kutsut itse. Vertaa laukaisutapahtumassa arvoja ehdolla `player == LocalPlayer.PlayerObject`. Jos propin on tarkoitus vaikuttaa vain sen maailmaan tuoneeseen pelaajaan, tarkista ehto `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (maailmassa kutsu palauttaa arvon `Any`, ei `Self`).

Kun pelaaja poistuu maailmasta, peli kutsuu metodia `Reset()`, joten liikkumisasetusten muutokset eivät siirry seuraavaan maailmaan. Maailmassa muutokset säilyvät, kunnes skripti palauttaa arvot, kutsuu metodia `Reset()` tai jokin `CVRWorld`-komponentin kirjoitusmetodi suoritetaan (katso alta). Unityn tapaan etäisyydet ilmoitetaan metreinä, nopeudet metreinä sekunnissa ja ajat sekunteina.

## Maailman liikkumisasetukset [#the-worlds-movement-settings]

Maailman `CVRWorld`-komponentti kirjoittaa osan samoista arvoista (katso [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Kun Advanced Settings on käytössä, Base Movement Speed määrittää kävely-, uinti- ja lentonopeuden. Jump Height määrittää hyppyimpulssin, joka on 36:n ja korkeuden tulon neliöjuuri. Oletuskorkeus 1 antaa arvon 6 ja korkeus 2 noin 8,5. Kun Advanced Settings ei ole käytössä, komponentti kirjoittaa arvot 2 ja 6. Komponentti kirjoittaa arvot maailman latautuessa ja aina uudelleen, kun UnityEvent kutsuu metodia `ApplyMovementSettings` tai jotakin `CVRWorld`-komponentin kirjoitusmetodia, kuten `SetBaseMovementSpeed`, `SetJumpHeight` tai `SetGravity`. Tämä korvaa skriptin neljälle asetukselle antamat arvot.

`Reset()` palauttaa alla olevien taulukoiden pelin oletusarvot, ei `CVRWorld`-komponentin arvoja. Jos maailmassa on omat liikkumisasetukset, lue ne lukumetodeilla ennen muuttamista ja palauta arvot itse.

Nopeudet ovat perusnopeuksia. Pelaajan juostessa kävely- ja uintinopeus kerrotaan maailman Sprint Multiplier -arvolla (oletuksena 2). Kyykistyessä ja makuulle mentäessä käytetään Crouch- ja Prone-kertoimia (0,5 ja 0,3), paitsi koko kehon seurannassa. Strafe- ja In-Air Movement -kertoimet vaikuttavat sivuttaisliikkeeseen ja ilmassa liikkumiseen. Lentonopeus kerrotaan Fly Multiplier -arvolla (oletuksena 5, VR:ssä vain hyppypainikkeen ollessa pohjassa, ellei VR Fast Flight ole käytössä) ja juostessa lisäksi kertoimella 2,5. Esimerkiksi `SetMaxFlySpeed(10f)` antaa oletuskertoimilla työpöytätilassa lentonopeudeksi 50 m/s tai juostessa 125 m/s. Jos pelaaja ottaa pelin asetuksista käyttöön Scale Movement Speed with Avatar Scale -asetuksen, kaikki nopeudet kerrotaan lisäksi metodin `LocalPlayer.GetPlaySpaceScale()` palauttamalla arvolla, joka rajataan välille 0,05 ja 1. Pienellä avatarilla pelaaja liikkuu siis hitaammin.

## Törmäytin ja maakosketus [#collider-and-ground]

| Asetus | Luku | Kirjoitus | `Reset()` asettaa |
| --- | --- | --- | --- |
| Törmäyttimen keskipiste | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` |  |  |
| Törmäyttimen koko | `float GetColliderRadius()`, `float GetColliderHeight()` |  |  |
| Liikkeen keskipiste | `Vector3 GetWorldCenter()` |  |  |
| Liikekapseli | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | ei nollata |
| Kaltevuusraja asteina | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Kaltevuusrajan ohitus | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Askelman korkeus | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Reunalla seisomisen siirtymä | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Reunalla seisomisen lisäkorkeus | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Tasot, joihin pelaaja törmää | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | ei nollata |
| Pelaajan pitäminen maassa | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Maakosketuksen tila (vain luku) | Merkitys |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Koskettaa maata nyt tai edellisellä liikeaskeleella |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Koskettaa maata, jonka kaltevuus on sallitun rajan sisällä |
| `bool IsGrounded()`, `bool WasGrounded()` | Seisoo kävelykelpoisella maalla |
| `Vector3 GetLandedVelocity()` | Nopeus viimeksi laskeutuessa |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Maahan sitovan rajoitteen tila |

`void PauseGroundConstraint(float seconds = 0.1f)` antaa pelaajan irrota maasta määritetyksi ajaksi. Kutsu metodia juuri ennen pelaajan sinkaisemista tai työntämistä ylöspäin, sillä muutoin liikeohjain pitää pelaajan maassa.

| Tasorajoite | Merkitys |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Rajoittaa liikkeen annetun normaalin mukaiseen tasoon, esimerkiksi `Vector3.forward` sivulta katsottavaa näkymää varten |
| `void ResetPlaneConstraint()` | Poistaa rajoitteen. Myös `Reset()` poistaa sen |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Nykyinen rajoite |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Projisoivat skriptin vektorit kyseiselle tasolle |

## Liikkuvat alustat ja fysiikkaobjektit [#platforms-and-physics-objects]

| Asetus | Luku | Kirjoitus | `Reset()` asettaa |
| --- | --- | --- | --- |
| Liikkuminen alustan mukana | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Kääntyminen alustan mukana | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Alustan nopeuden säilyttäminen siltä poistuttaessa | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Rigidbody-objektien työntäminen | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Työntövoiman voimakkuus | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` antaa pelaajan kulkea tietyn törmäyttimen läpi tai palauttaa törmäykset sen kanssa.

## Nopeudet ja kitka [#speeds-and-friction]

| Asetus | Luku | Kirjoitus | `Reset()` asettaa |
| --- | --- | --- | --- |
| Kävelynopeus | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Hitain analoginen kävelynopeus | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Kiihtyvyys | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Jarrutushidastuvuus kävellessä | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Maakitka | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Putoamisnopeuden raja | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Jarrutushidastuvuus pudotessa | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Sivuttaiskitka pudotessa | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Liikkeen hallinta ilmassa | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Lentonopeus | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Jarrutushidastuvuus lentäessä | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Kitka lennossa | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Uintinopeus | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Jarrutushidastuvuus uidessa | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Kitka uidessa | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Noste | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Erillisen jarrutuskitkan käyttö | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Jarrutuskitka | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Erillisen jarrutushidastuvuuden käyttö | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Jarrutushidastuvuus | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Alaspäin kohdistuva voima pelaajan seistessä alustalla | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Alaspäin kohdistuvan voiman voimakkuus | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

Liikkeen nykyiset tiedot voi lukea metodeilla `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` ja `float GetFallingTime()`.

## Hyppääminen [#jumping]

| Asetus | Luku | Kirjoitus | `Reset()` asettaa |
| --- | --- | --- | --- |
| Hyppääminen sallittu | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Hyppyjen määrä ennen laskeutumista | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Hypyn voimakkuus | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Hyppykorkeutta lisäävän painalluksen enimmäiskesto | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Aika ennen laskeutumista, jolloin hyppypainallus vielä huomioidaan | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Aika maasta irtoamisen jälkeen, jolloin hyppypainallus vielä huomioidaan | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

Metodit `float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` ja `int GetJumpCurrentCount()` kertovat meneillään olevan hypyn tilasta. Salli pelaajalle kaksoishyppy kutsumalla metodia `SetJumpMaxCount(2)`.

## Voimat ja nopeus [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Välitä `forceMode` parametrina `UnityEngine.ForceMode`-luettelotyypin arvo muunnettuna tyyppiin `int`. Arvo `(int)ForceMode.Force` on 0, `Impulse` 1, `VelocityChange` 2 ja `Acceleration` 5. `LaunchCharacter` lisää arvon `launchVelocity` pelaajan nopeuteen. Kummallakin lipulla voi valita, että vastaava nopeuden osa (pysty- tai sivuttaissuuntainen) korvataan lisäyksen sijaan.

Seuraava hyppyalusta on laukaisutörmäyttimeen liitetty maailmaskripti, joka sinkoaa alustalle astuvan pelaajan ylöspäin tämän omalla peliasiakkaalla.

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

## Sijainti, kierto ja teleporttaus [#position-rotation-and-teleport]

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

`GetPosition()` palauttaa pelaajan sijainnin. Työpöytätilassa se on pelaajaobjektin sijainti ja VR:ssä lattian kohta VR-lasien alla. `GetRotation()` palauttaa työpöytätilassa pelaajaobjektin kierron ja VR:ssä lasien katselusuunnan.

| Kutsu | Toiminta |
| --- | --- |
| `TeleportTo` | Siirtää pelaajan kohtaan `position`, nollaa voimat, irrottaa pelaajan alustasta ja nollaa nopeuden, ellei `preserveVelocity` ole tosi. `updateGround` etsii maan uudessa sijainnissa. Arvolla `interpolate: false` muut pelaajat näkevät välittömän siirtymän. Arvolla `true` kiertoa vailla oleva ylikuormitus näyttää muille tasoitetun liikkeen, mutta kierron sisältävä ylikuormitus aiheuttaa aina välittömän siirtymän |
| `MoveTo`, `OffsetBy` | Siirtävät pelaajan kohtaan `position` tai verran `offset` ja säilyttävät nopeuden |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Asettavat liikeohjaimen arvot suoraan ilman metodien `TeleportTo` ja `MoveTo` tekemää VR-korjausta, joten VR:ssä pelaajan sijainti poikkeaa tavoitellusta pelialueen siirtymän verran |
| `SignalDiscontinuity()` | Ilmoittaa muiden pelaajien peliasiakkaille, ettei muulla tavalla tehtyä äkillistä siirtymää pidä tasoittaa |

`TeleportTo`, `MoveTo` ja `OffsetBy` hylkäävät kohteen, joka on yli 50 000 metrin päässä maailman origosta tai joka ei ole luku. Pelaajaa ei siirretä, vaan lokiin kirjoitetaan `Attempted to teleport further than the maximum allowed bounds.` tai `Attempted to move player further than the maximum allowed bounds.`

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

`SetOverrideGravity` korvaa pelaajaan vaikuttavan painovoiman, myös painovoima-alueiden vaikutuksen, kunnes kutsutaan metodia `ResetOverrideGravity()`. Parametri `alignmentMode` määrittää, miten pelaaja kääntyy painovoiman suuntaisesti. Arvo `0` kääntää automaattisesti, `1` ei koskaan, `2` välittömästi ja `3` parametrin `customAlignmentSpeed` määrittämällä nopeudella.

`SetImmobilized(true)` pitää pelaajan paikallaan liikelukolla, joka toimii rinnakkain pelin omien liikelukkojen kanssa. Kaikki saman peliasiakkaan skriptit, sekä maailman että ladattujen propien skriptit, käyttävät samaa lukkoa. Minkä tahansa niistä tekemä `SetImmobilized(false)`- tai `Reset()`-kutsu vapauttaa sen, joten prop voi vapauttaa maailman paikalleen lukitseman pelaajan. `GetImmobilize()` palauttaa arvon `1`, kun skriptien lukko on käytössä, arvon `2`, kun vain jokin muu pitää pelaajan paikallaan, ja arvon `0`, kun mikään ei pidä pelaajaa paikallaan. Jos maailman on pidettävä pelaaja paikallaan, tarkista `GetImmobilize()` ja aseta lukko uudelleen.

`Reset()` kirjoittaa yllä olevien taulukoiden arvot, poistaa korvaavan painovoiman ja tasorajoitteen sekä vapauttaa skriptien yhteisen liikelukon. Liikekapselin ja törmäystasojen asetukset säilyvät.

## Esimerkki [#example]

Seuraava heikon painovoiman alue on maailmaskripti laukaisutörmäyttimessä. Se muuttaa alueelle astuvan pelaajan hyppyä ja painovoimaa tämän omalla peliasiakkaalla ja palauttaa arvot pelaajan poistuessa.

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

Kokeile aluetta Build & Test -toiminnolla. Build & Test avaa paikallisen testi-instanssin, jossa on vain yksi pelaaja. Tarkista, että vaikutus kohdistuu toiseen pelaajaan vasta tämän astuessa itse alueelle, lähettämällä maailma ja liittymällä samaan instanssiin toisella peliasiakkaalla.

## Aiheesta lisää [#related]

[CVR-rajapinta](cvr-bindings.md#localplayer) käsittelee tyypin `LocalPlayer` muita toimintoja, kuten `Respawn()`. [CVR:n syötteet](cvr-input.md) ohjaa liikkumista syötteiden kautta liikeohjaimen sijaan, ja [Tapahtumat](../events.md) luettelee laukaisutapahtumat.
