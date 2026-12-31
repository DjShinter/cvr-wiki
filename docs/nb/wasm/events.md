---
title: Hendelser
description: Alle hendelser et WASM-skript i ChilloutVR kan motta, med signatur, tidspunkt, klienter og innholdstyper, Unity-hendelser som aldri utløses, og reglene for kjørerekkefølgen.
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "e9b3b6bbe564"
---

Skriptet mottar en hendelse hvis det har en metode med hendelsens navn og signatur, på samme måte som Unity kaller `Update` på en `MonoBehaviour`. Her finner du alle hendelsene spillet sender, når og hvor de utløses, og hvilke Unity-hendelser som kompilerer, men aldri kjøres i ChilloutVR.

## Mottak av hendelser i skript [#how-your-script-receives-events]

Skriv en instansmetode med nøyaktig det navnet og de parameterne som står i tabellene nedenfor. Metoden kan være `private`. Nøkkelordet `override` fører til kompileringsfeil. En metode med riktig navn, men andre parametertyper, kompilerer også, men kallet mislykkes under kjøring med en feilmelding i loggen. Kopier derfor signaturene nøyaktig.

Hendelsesmetodene kan ligge i en basisklasse som flere skript deler. Bruk `protected` i basisklassen, siden metoder som er `private` der, ikke kan kalles under byggingen, som da mislykkes med `CS0122`.

Hendelser synkroniseres ikke over nettverket. Hver klient utløser dem for sin egen kopi av innholdet. Tabellene viser hvilke klienter som utløser hver hendelse. Med mindre annet er angitt, utløses alle hendelser i verdensskript, propskript og avatarskript. Avatarskript kan imidlertid ikke kalle det meste av API-et inne i hendelsesmetodene (se [Avatarskript](permissions.md#avatar-scripts)). Spillet hopper over hendelser som ingen skript i innholdet definerer, med ett unntak. Så lenge minst ett skript i innholdet er aktivert, kaller spillet modulen for `Update`, `LateUpdate`, `FixedUpdate` og de tre `Post`-hendelsene, uavhengig av om et skript definerer dem.

## Livssyklushendelser [#lifecycle-events]

| Hendelse | Signatur | Når hendelsen utløses |
| --- | --- | --- |
| `Awake` | `void Awake()` | Én gang, når objektet først blir aktivt. Alle skript i innholdet har allerede fått verdiene fra Inspector. |
| `OnEnable` | `void OnEnable()` | Hver gang komponenten aktiveres på et aktivt objekt. |
| `Start` | `void Start()` | Én gang, før første `Update` på et aktivert skript. |
| `OnDisable` | `void OnDisable()` | Hver gang komponenten eller objektet den sitter på, deaktiveres, og før `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | Når objektet ødelegges eller innholdet fjernes. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Én gang i spillet ved innlasting, rett etter at verdiene fra Inspector er satt, og før `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | I Unity-editoren under bygging, rett før verdiene fra Inspector lagres. Aldri i spillet. |

[Livssyklusen til et WASM-skript](runtime-lifecycle.md) viser hele rekkefølgen og hva som skjer når innholdet fjernes. [Serialisering](serialization.md#running-code-around-serialization) har et eksempel på de to serialiseringshendelsene.

## Hendelser per bilde [#frame-events]

| Hendelse | Signatur | Når hendelsen utløses |
| --- | --- | --- |
| `Update` | `void Update()` | Én gang per bilde. |
| `LateUpdate` | `void LateUpdate()` | Én gang per bilde, etter animasjon. |
| `FixedUpdate` | `void FixedUpdate()` | For hvert fysikksteg, null eller flere ganger per bilde. Steglengden avhenger av spillerens innstilling for bildefrekvens eller hodesettets oppdateringsfrekvens. Les derfor `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | Etter at spillet og alle andre skript er ferdige med `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | Etter `LateUpdate`, når spillet har beregnet alle spillernes positur for bildet. Les de endelige posisjonene til bein og synspunkt her. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Etter hvert fysikksteg, når alle `FixedUpdate`-kall er ferdige. |
| `OnInputReady` | `void OnInputReady()` | Én gang per bilde, når spillet har samlet inn inndata. Les `CVRInput` her. Overstyringer du angir her, gjelder bare fra verdensskript (se [CVR Input](api/cvr-input.md)). |

Disse hendelsene når alle aktiverte skript på aktive objekter, på hver klient.

## Fysikkhendelser [#physics-events]

Unity sender disse hendelsene til skript på GameObject-et med collideren, eller på GameObject-et med `Rigidbody`-komponenten som collideren tilhører. Som i Unity mottar også deaktiverte skript hendelsene.

| Hendelse | Signatur | Utløses i gjeldende spillbuild |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Ja, for collidere som verken tilhører en spiller eller en prop. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Ja, for de samme colliderne, for hvert fysikksteg så lenge de er inne i triggervolumet. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Ja, for de samme colliderne. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Ja, for collidere som verken tilhører en spiller eller en prop. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Ja, for de samme colliderne. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Ja, for de samme colliderne. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` med tilsvarende signatur for de andre | Aldri. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` med tilsvarende signatur for de andre | Aldri. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Aldri. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Aldri. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Aldri. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Aldri. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Aldri. |

Når collideren til en spiller eller en collider i en prop berører din collider, sender spillet i stedet [spillerhendelsene](#player-events) eller [hendelsene for propper](#prop-events) nedenfor. `OnTriggerEnter` og `OnCollisionEnter` utløses ikke for slike berøringer.

## Gjengivelseshendelser [#rendering-events]

| Hendelse | Signatur | Utløses i gjeldende spillbuild |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Ja, på objektet med gjengivelseskomponenten, når et kamera begynner å se objektet. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Ja, når objektet ikke lenger er synlig for noe kamera. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Ja, for hvert kamera som skal til å gjengi objektet. |
| `OnRenderObject` | `void OnRenderObject()` | Ja, etter at et kamera har gjengitt scenen. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` med tilsvarende signatur for de andre | Aldri. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Aldri. |

Gjengivelseshendelser kjøres én gang per kamera, og flere kameraer kan bidra til samme bilde (speil, det bærbare kameraet). Begrens derfor arbeidet i disse hendelsesmetodene til et minimum.

## Animasjons-, lyd- og Transform-hendelser [#animation-audio-and-transform-events]

| Hendelse | Signatur | Utløses i gjeldende spillbuild |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Ja, på objektet med `Animator`-komponenten. Som i Unity slutter Animator da å bruke rotbevegelse automatisk. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Aldri. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Aldri. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Aldri. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Aldri. |

## Musehendelser [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` og `OnMouseDrag` kompilerer, men utløses aldri, uansett innholdstype og om spilleren er i skrivebordsmodus eller VR. Bruk en `Button` i brukergrensesnittet eller en CVR Interactable som kaller en av metodene dine for å reagere på klikk (se [Skriptkall fra Unity-hendelser](unity-events-rewiring.md)), eller les `CVRInput` og utfør en raycast selv (se [veiledningen i propskripting](prop-scripting.md#raycasting-from-a-prop)).

## Spillerhendelser [#player-events]

| Hendelse | Signatur | Når hendelsen utløses |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | På hver klient når en spiller kommer inn i instansen. Et verdensskript mottar også hendelsen for den lokale spilleren og alle spillerne som allerede var i instansen, fordi klienten laster inn verdenen før den kobler til instansen. Et propskript eller avatarskript mottar den bare for spillere som kommer inn etter at innholdet er lastet inn. Hent de andre med `Player.GetAllPlayers()` i `Start`, og hopp over spillere du allerede har registrert. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | På hver klient når en spiller forlater instansen, og for den lokale spilleren når klienten kobler fra instansen. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | På hver klient når en spiller gjenopplives. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Når en spillers collider kommer inn i et triggervolum på samme GameObject som skriptet, på hver klient der Unity registrerer det. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | For hvert fysikksteg så lenge spilleren er inne i triggervolumet. Skriptet må også definere `OnTriggerStay(Collider)`, selv om metoden er tom, ellers utløses aldri denne hendelsen. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Når spilleren forlater triggervolumet. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Når en spillers collider treffer en collider på skriptets GameObject. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Så lenge kontakten varer. Skriptet må også definere `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Når kontakten opphører. |

De tre første hendelsene når alle aktiverte skript som definerer dem. Trigger- og kollisjonshendelsene når bare skriptet på GameObject-et som ble berørt, og angir ikke hvilken av colliderne på objektet som ble berørt. Legg hver sone på et eget GameObject hvis du trenger å skille dem. Spilleren som den mottatte `Player`-verdien viser til, kan allerede ha forlatt instansen når skriptet bruker den. Start derfor hendelsesbehandleren med `if (player == null) return;`.

## Hendelser for propper [#prop-events]

| Hendelse | Signatur | Når hendelsen utløses |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | På hver klient når en prop er ferdig med å bli satt ut i instansen. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | På hver klient når en prop fjernes. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Når en collider i en prop kommer inn i et triggervolum på skriptets GameObject. `other` er proppens collider. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Så lenge collideren er inne i triggervolumet. Skriptet må også definere `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Når collideren forlater triggervolumet. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Når en collider i en prop treffer en collider på skriptets GameObject. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Så lenge kontakten varer. Skriptet må også definere `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Når kontakten opphører. |

Dette skriptet håndterer triggerhendelser for spillere, propper og alle andre objekter i en verden eller prop.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## Portalhendelser [#portal-events]

| Hendelse | Signatur | Når hendelsen utløses |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | På hver klient når en portal dukker opp i instansen. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | På hver klient når en portal lukkes. |

## Instanseier og nettverksmeldinger [#instance-owner-and-network-messages]

| Hendelse | Signatur | Når hendelsen utløses |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | På hver klient når spillserveren melder at instanseieren er endret. |

Unngå å bruke `OnInstanceOwnerChange` eller `Networking.GetInstanceOwner()` til å velge hvilken klient som skal ha styringsrett. I gjeldende spillbuild returnerer `GetInstanceOwner()` ingen faktisk spiller, og hendelsen melder bare om endringene som spillserveren kunngjør. Skriptet får derfor kanskje aldri vite hvem eieren er. [Nettverk](networking.md#authority-patterns) viser en fremgangsmåte som fungerer.

Det finnes ingen hendelsesmetode for nettverksmeldinger. Abonner selv på `Networking.OnReceiveMessage`, og avslutt abonnementet når skriptet fjernes.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

Delegaten kalles for hver melding innholdet mottar, uavhengig av om skriptet som abonnerer, er aktivert. [Nettverk](networking.md) beskriver sending, begrensninger og spillere som kommer inn senere.

## Hendelse for verdenstillatelser [#world-permissions-event]

| Hendelse | Signatur | Når hendelsen utløses |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` eller `void OnWorldPermissionsChanged(WorldPermissions permissions)` | Verdensskript. Én gang når verdenen lastes inn med spillerens lagrede valg, og hver gang spilleren tar nye valg i bruk. I gjeldende spillbuild mottar også avatarkopien på klienten til spilleren som bruker avataren, hendelsen. Propper og avatarkopier på andre spilleres klienter mottar den aldri (se [Verdenstillatelser](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` når alle skript i verdenen, både aktiverte og deaktiverte. Modulen fanger ikke opp unntak som kastes i denne hendelsen. Et slikt unntak avslutter kallet med en `TrapException` i loggen. Fang derfor opp unntak inne i hendelsesmetoden. [Verdenstillatelser](world-permissions.md) forklarer dialogen og feltene i den.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## Hendelser som aldri kjøres [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)` er tomme på `WasmBehaviour`, så det har ingen virkning å definere dem. Callbacker for editoren, som `OnValidate`, `Reset` og `OnDrawGizmos`, kjøres på komponenten i Unity-editoren, der skriptet er en vanlig komponent, men aldri i spillet.

## Kjørerekkefølge [#execution-order]

`[DefaultExecutionOrder]` kompilerer, men har ingen virkning i gjeldende CCK. Under bygging får alle skript samme verdi for kjørerekkefølgen, så du kan ikke regne med at skriptene kjøres i en bestemt rekkefølge innenfor én hendelse. Dette gjelder hendelsene per bilde, `Post`-hendelsene, `OnInputReady`, `OnInstanceOwnerChange` og spiller-, prop- og portalhendelsene som går til alle skript. Det gjelder også `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` og trigger- og kollisjonshendelsene, som Unity kaller per objekt. Rekkefølgen mellom skriptene dine og spillets egne systemer eller annet innhold er heller ikke fastsatt. Hvis et skript må kjøres før et annet, la det første kalle det andre, eller utfør den andre delen i en `Post`-hendelse, som kjøres etter at alle skriptene er ferdige med den tilsvarende fasen. I denne verdenen eller proppen kjører styringsskriptet selv skriptene som følger etter.

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

Hvis et skript kaster et unntak i en av de felles hendelsene og ikke fanger det opp, går skriptene som ennå ikke har fått sin tur, glipp av den hendelsen for dette bildet (se [Kjøring av skript](architecture.md#when-your-script-throws)).

## Skriptkall fra Unity-hendelser [#calling-your-methods-from-unity-events]

I en verden eller prop kan en `Button`, `Toggle` eller `Slider` i brukergrensesnittet eller en CVR Interactable kalle en metode i skriptet når du kobler den til i Inspector. Metoden må være `public`, ha attributtet `[ExternallyVisible]` og være uten argumenter eller ta imot ett argument av typen `int`, `float`, `string`, `bool` eller `UnityEngine.Object`. Animasjonshendelser kan ikke kalle metoden direkte. [Skriptkall fra Unity-hendelser](unity-events-rewiring.md) forklarer oppsettet og hva du skal sjekke hvis kallet ikke har noen virkning.

## Relaterte emner [#related]

[Livssyklusen til et WASM-skript](runtime-lifecycle.md) viser rekkefølgen på hendelsene fra innlasting til fjerning. [Tillatelser og tilgangskontroll](permissions.md) forklarer hvorfor et kall i en hendelse kan kaste et unntak, og [Ytelse](performance.md) beskriver hvordan du holder ressursbruken nede i hendelsene per bilde.
