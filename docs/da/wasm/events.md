---
title: Hændelser
description: "Alle WASM-hændelser i ChilloutVR: signaturer, hvornår og hvor de udløses, Unity-hændelser, der aldrig udløses, og kørselsrækkefølge."
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

Dit script modtager en hændelse, når det har en metode med hændelsens navn og signatur, ligesom når Unity kalder `Update` på en `MonoBehaviour`. Her finder du alle de hændelser, spillet sender, hvornår og hvor de udløses, samt de Unity-hændelser, der kan kompileres, men aldrig kører i ChilloutVR.

## Modtagelse af hændelser [#how-your-script-receives-events]

Skriv en instansmetode med præcis det navn og de parametre, der står i tabellerne nedenfor. Den kan være `private`. Undlad at markere den med `override`, da det giver en kompileringsfejl. En metode med det rigtige navn, men andre parametertyper, kan også kompileres, men kaldet mislykkes under kørsel med en fejl i loggen. Kopiér derfor signaturerne nøjagtigt.

Hændelsesmetoder kan ligge i en basisklasse, som flere scripts deler. Gør dem i så fald `protected`, da en `private` metode i en basisklasse ikke kan kaldes under build, hvilket giver fejlen `CS0122`.

Hændelser synkroniseres ikke over netværket. Hver klient udløser dem for sin egen kopi af dit indhold, og tabellerne angiver, på hvilke klienter hændelserne udløses. Medmindre andet er angivet, udløses alle hændelser i verdensscripts, propscripts og avatarscripts. Avatarscripts kan dog ikke kalde det meste af API'et fra deres hændelsesmetoder (se [Avatarscripts](permissions.md#avatar-scripts)). Spillet springer hændelser over, som ingen scripts i dit indhold definerer, med én undtagelse. Så længe mindst ét script i indholdet er aktiveret, kalder spillet dit modul for `Update`, `LateUpdate`, `FixedUpdate` og de tre `Post`-hændelser, uanset om et script definerer dem.

## Livscyklushændelser [#lifecycle-events]

| Hændelse | Signatur | Tidspunkt |
| --- | --- | --- |
| `Awake` | `void Awake()` | Én gang, når objektet bliver aktivt første gang. Alle scripts i indholdet har allerede fået deres værdier fra Inspector. |
| `OnEnable` | `void OnEnable()` | Hver gang komponenten aktiveres på et aktivt objekt. |
| `Start` | `void Start()` | Én gang før det første `Update` i et aktiveret script. |
| `OnDisable` | `void OnDisable()` | Hver gang komponenten eller dens objekt deaktiveres, samt før `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | Når objektet destrueres, eller indholdet fjernes. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Én gang ved indlæsning i spillet, umiddelbart efter at værdierne fra Inspector er anvendt og før `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | I Unity-editoren under build, umiddelbart før værdierne fra Inspector gemmes. Aldrig i spillet. |

[Kørselsforløb](runtime-lifecycle.md) viser hele rækkefølgen, og hvad der sker, når indholdet fjernes. [Serialisering](serialization.md#running-code-around-serialization) indeholder et eksempel på de to serialiseringshændelser.

## Hændelser pr. billede [#frame-events]

| Hændelse | Signatur | Tidspunkt |
| --- | --- | --- |
| `Update` | `void Update()` | Én gang pr. billede. |
| `LateUpdate` | `void LateUpdate()` | Én gang pr. billede efter animationerne. |
| `FixedUpdate` | `void FixedUpdate()` | Ved hvert fysiktrin, nul eller flere gange pr. billede. Trinnets varighed afhænger af spillerens indstilling for billedfrekvens eller headsettets opdateringsfrekvens. Læs derfor `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | Når spillet og alle andre scripts er færdige med `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | Efter `LateUpdate`, når spillet har fastlagt alle spilleres positur for billedet. Aflæs de endelige knogle- og synspositioner her. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Efter hvert fysiktrin, når alle `FixedUpdate`-kald er afsluttet. |
| `OnInputReady` | `void OnInputReady()` | Én gang pr. billede, når spillet har indsamlet input. Læs `CVRInput` her. Tilsidesættelser af input, som du angiver her, anvendes kun fra verdensscripts (se [CVR Input](api/cvr-input.md)). |

Disse hændelser når hvert aktiveret script på et aktivt objekt på alle klienter.

## Fysikhændelser [#physics-events]

Unity sender disse hændelser til scripts på det GameObject, der har collideren, eller på det GameObject, der har den `Rigidbody`, collideren tilhører. Ligesom i Unity modtager deaktiverede scripts også hændelserne.

| Hændelse | Signatur | Udløses i det aktuelle spilbuild |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Ja, for collidere, der hverken tilhører en spiller eller en prop. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Ja, for de samme collidere, ved hvert fysiktrin, så længe collideren befinder sig i triggerzonen. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | Ja, for de samme collidere. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | Ja, for collidere, der hverken tilhører en spiller eller en prop. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | Ja, for de samme collidere. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | Ja, for de samme collidere. |
| `OnTriggerEnter2D`, `OnTriggerStay2D`, `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` og tilsvarende for de øvrige | Aldrig. |
| `OnCollisionEnter2D`, `OnCollisionStay2D`, `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` og tilsvarende for de øvrige | Aldrig. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Aldrig. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | Aldrig. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | Aldrig. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | Aldrig. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | Aldrig. |

Når en spillers collider eller en collider i en prop berører din collider, sender spillet i stedet de [spillerhændelser](#player-events) eller [prophændelser](#prop-events), der er beskrevet nedenfor. `OnTriggerEnter` eller `OnCollisionEnter` udløses derfor ikke for den pågældende collider.

## Renderingshændelser [#rendering-events]

| Hændelse | Signatur | Udløses i det aktuelle spilbuild |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | Ja, på objektet med rendereren, når et kamera begynder at se objektet. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | Ja, når ingen kameraer længere ser objektet. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | Ja, for hvert kamera, der skal til at rendere objektet. |
| `OnRenderObject` | `void OnRenderObject()` | Ja, efter at et kamera har renderet scenen. |
| `OnPreCull`, `OnPreRender`, `OnPostRender` | `void OnPreCull()` og tilsvarende for de øvrige | Aldrig. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | Aldrig. |

Renderingshændelser kører én gang pr. kamera, og flere kameraer kan rendere samme billede (spejle og det bærbare kamera). Hold derfor beregningerne i disse hændelsesmetoder på et minimum.

## Animations-, lyd- og transformhændelser [#animation-audio-and-transform-events]

| Hændelse | Signatur | Udløses i det aktuelle spilbuild |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | Ja, på objektet med `Animator`. Ligesom i Unity holder Animator derefter op med selv at anvende root motion. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | Aldrig. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | Aldrig. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | Aldrig. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | Aldrig. |

## Musehændelser [#mouse-events]

`OnMouseEnter`, `OnMouseOver`, `OnMouseExit`, `OnMouseDown`, `OnMouseUp`, `OnMouseUpAsButton` og `OnMouseDrag` kan kompileres, men udløses aldrig, uanset indholdstype, hverken på desktop eller i VR. Brug en `Button` i brugerfladen eller en CVR Interactable, der kalder en af dine metoder (se [Kald til scripts fra Unity-hændelser](unity-events-rewiring.md)), eller læs `CVRInput` og udfør selv et raycast (se [Vejledning i propscripts](prop-scripting.md#raycasting-from-a-prop)) for at reagere på klik.

## Spillerhændelser [#player-events]

| Hændelse | Signatur | Tidspunkt |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | På alle klienter, når en spiller slutter sig til instansen. Et verdensscript modtager også hændelsen for den lokale spiller og for alle spillere, der allerede var i instansen, fordi klienten indlæser verdenen, før den forbinder til instansen. Et propscript eller avatarscript modtager kun hændelsen for spillere, der kommer efter indlæsningen af indholdet. Hent de øvrige spillere med `Player.GetAllPlayers()` i `Start`, og spring spillere over, som du allerede har registreret. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | På alle klienter, når en spiller forlader instansen, og for den lokale spiller, når din klient afbryder forbindelsen til instansen. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | På alle klienter, når en spiller respawner. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | Når en spillers collider kommer ind i en trigger på samme GameObject som dit script, på hver klient, hvor Unity registrerer det. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | Ved hvert fysiktrin, så længe spilleren befinder sig i triggerzonen. Dit script skal også definere `OnTriggerStay(Collider)`, eventuelt som en tom metode, ellers udløses hændelsen aldrig. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | Når spilleren forlader triggerzonen. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | Når en spillers collider rammer en collider på scriptets GameObject. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | Så længe kontakten varer. Dit script skal også definere `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | Når kontakten ophører. |

De første tre hændelser når alle aktiverede scripts, der definerer dem. Trigger- og kollisionshændelser når kun scriptet på det GameObject, der blev berørt, og angiver ikke, hvilken af objektets collidere der blev berørt. Placér hver zone på sit eget GameObject, hvis du skal kunne skelne mellem dem. Den `Player`, du modtager, kan tilhøre en spiller, der allerede har forladt instansen, når du bruger den. Start derfor hændelsesmetoden med `if (player == null) return;`.

## Prophændelser [#prop-events]

| Hændelse | Signatur | Tidspunkt |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | På alle klienter, når en prop er færdig med at spawne i instansen. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | På alle klienter, når en prop fjernes. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | Når en collider i en prop kommer ind i en trigger på scriptets GameObject. `other` er proppens collider. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | Så længe collideren befinder sig i triggerzonen. Dit script skal også definere `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | Når collideren forlader triggerzonen. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | Når en collider i en prop rammer en collider på scriptets GameObject. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | Så længe kontakten varer. Dit script skal også definere `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | Når kontakten ophører. |

Et triggerscript til en verden eller en prop, der håndterer spillere, props og alt andet:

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

## Portalhændelser [#portal-events]

| Hændelse | Signatur | Tidspunkt |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | På alle klienter, når en portal dukker op i instansen. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | På alle klienter, når en portal lukkes. |

## Instansejer og netværksbeskeder [#instance-owner-and-network-messages]

| Hændelse | Signatur | Tidspunkt |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | På alle klienter, når spilserveren meddeler, at instansejeren er skiftet. |

Brug ikke `OnInstanceOwnerChange` eller `Networking.GetInstanceOwner()` til at vælge en klient, der skal styre tilstanden. `GetInstanceOwner()` returnerer ingen reel spiller i det aktuelle spilbuild, og hændelsen angiver kun de ændringer, spilserveren meddeler. Et script får derfor muligvis aldrig at vide, hvem ejeren er. [Netværk](networking.md#authority-patterns) viser en fremgangsmåde, der fungerer.

Der findes ingen hændelsesmetode til netværksbeskeder. Abonnér selv på `Networking.OnReceiveMessage`, og fjern abonnementet, når scriptet fjernes:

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

Delegaten kaldes for hver besked, dit indhold modtager, uanset om det script, der abonnerer, er aktiveret. [Netværk](networking.md) gennemgår afsendelse, begrænsninger og spillere, der kommer senere.

## Hændelse ved ændring af verdenstilladelser [#world-permissions-event]

| Hændelse | Signatur | Tidspunkt |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` eller `void OnWorldPermissionsChanged(WorldPermissions permissions)` | Verdensscripts. Én gang, når verdenen indlæses med spillerens gemte valg, og igen, hver gang spilleren anvender nye valg. I det aktuelle spilbuild modtager spillerens egen kopi af avataren også hændelsen. Props og andre spilleres kopier af avataren modtager den aldrig (se [Verdenstilladelser](world-permissions.md#props-and-avatars)). |

`OnWorldPermissionsChanged` når alle scripts i verdenen, også deaktiverede scripts. Modulet håndterer ikke undtagelser, der udløses i denne hændelse. En sådan undtagelse afbryder kaldet med en `TrapException` i loggen. Håndtér derfor undtagelser i selve hændelsesmetoden. [Verdenstilladelser](world-permissions.md) forklarer dialogen og dens felter.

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

## Hændelser, der aldrig kører [#events-that-never-run]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)` er tomme metoder på `WasmBehaviour`, så det har ingen effekt at definere dem. Editorcallbacks som `OnValidate`, `Reset` og `OnDrawGizmos` kører på komponenten i Unity-editoren, hvor dit script er en almindelig komponent, men aldrig i spillet.

## Kørselsrækkefølge [#execution-order]

`[DefaultExecutionOrder]` kan kompileres, men har ingen effekt i det aktuelle CCK. Under build får alle scripts samme kørselsrækkefølge, så du kan ikke regne med en bestemt rækkefølge for dine scripts inden for en enkelt hændelse. Det gælder hændelserne pr. billede, `Post`-hændelserne, `OnInputReady`, `OnInstanceOwnerChange` og de spiller-, prop- og portalhændelser, der når alle scripts. Det gælder også `Awake`, `OnEnable`, `Start`, `OnDisable`, `OnDestroy` samt trigger- og kollisionshændelser, som Unity kalder for hvert objekt. Der er heller ingen fast kørselsrækkefølge mellem dine scripts og spillets egne systemer eller andet indhold. Hvis ét script skal køre før et andet, så lad det første kalde det andet, eller udfør anden del i en `Post`-hændelse, som kører, når alle scripts er færdige med den tilsvarende fase. I dette eksempel til en verden eller en prop kalder styrescriptet selv de scripts, det styrer:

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

Hvis et script udløser en undtagelse i en af de fælles hændelser og ikke håndterer den, går de scripts, der endnu ikke har kørt, glip af hændelsen i det pågældende billede (se [Kørsel af scripts](architecture.md#when-your-script-throws)).

## Kald til dine metoder fra Unity-hændelser [#calling-your-methods-from-unity-events]

I en verden eller på en prop kan en `Button`, `Toggle` eller `Slider` i brugerfladen eller en CVR Interactable kalde en metode på dit script, når du opretter tilknytningen i Inspector. Metoden skal være `public`, have `[ExternallyVisible]` og tage enten nul argumenter eller ét argument af typen `int`, `float`, `string`, `bool` eller `UnityEngine.Object`. Animationshændelser kan ikke kalde metoden direkte. [Kald til scripts fra Unity-hændelser](unity-events-rewiring.md) forklarer opsætningen, og hvad du skal kontrollere, hvis kaldet ingen effekt har.

## Relaterede sider [#related]

[Kørselsforløb](runtime-lifecycle.md) angiver rækkefølgen af hændelserne fra indlæsning til fjernelse, [Scripts' adgang til indhold](permissions.md) forklarer, hvorfor et kald i en hændelsesmetode kan udløse en undtagelse, og [Ydeevne](performance.md) hjælper med at begrænse ressourceforbruget i hændelser pr. billede.
