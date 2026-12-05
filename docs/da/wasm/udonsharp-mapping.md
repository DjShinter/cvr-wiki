---
title: Fra UdonSharp til CVR WASM
description: "Opslag til dig, der flytter scripts fra VRChat. Se, hvad UdonSharps basisklasser, hændelser, netværk, ejerskab og input svarer til i CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Hvis du kommer fra VRChat, kan du bruge meget af det, du allerede ved om UdonSharp. UdonSharp kompilerer en afgrænset del af C# til VRChats Udon-bytecode, mens scripting i CVR WASM bruger NativeAOT til at kompilere en større del af C# til WebAssembly, der kører i Wasmtime. I begge systemer skriver du dit script som en underklasse af en basisklasse og får et API i stil med `Player`, hændelser for spillere, props og verdener og mulighed for at sende netværksbeskeder.

De største forskelle er synkroniseringen og understøttelsen af C#. Udon synkroniserer felter for dig. I WASM skal du selv sende beskeder for al delt tilstand. WASM understøtter generiske typer og metoder, LINQ, nedarvning, try/catch og binær serialisering, som Udon ikke understøtter. Brug tabellerne til at overføre dine scripts stykke for stykke.

Sammenligningen bygger på UdonSharp (https://github.com/vrchat-community/UdonSharp) og på stubklasserne `CVR` og `WasmScripting` (`Assembly-CSharp.dll`) fra CCK's Wasm-pakke.

## Overordnet arkitektur

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (skal være `partial`) |
| Kørselsmiljø | Udons egen stakbaserede VM | Wasmtime 34 med afbrydelse via epoker |
| Understøttede sprogfunktioner | En delmængde af C# uden generiske typer og metoder, LINQ og try/catch. Understøttelsen af delegater er stærkt begrænset. | Fuld C# via NativeAOT (generiske typer og metoder, LINQ, try/catch og async på én tråd) |
| Resultat af kompilering | Udon-assembly, gemt i et `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Antal scripts pr. objekt | Én `UdonSharpBehaviour` pr. komponent | Én VM pr. rodobjekt for en avatar, prop eller verden. Flere scriptkomponenter deler den. |
| Refleksion | Efterlignes med stubbe, som kompilatoren genererer | Slået fra som standard (`<IlcDisableReflection>true</IlcDisableReflection>`). Kan slås til for hvert projekt. |
| Tråde | Én tråd | Én tråd (WASM-tråde er slået fra) |

På CVR-siden går [Arkitektur](architecture.md), [Kørselsforløb](runtime-lifecycle.md) og [Skriv et WASM-script](authoring.md) i dybden med de enkelte punkter.

## Tilsvarende basisklasser

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

Husk `partial` på underklasser af `WasmBehaviour`. Kildegeneratoren opretter en anden del af klassen med den kode, der står for serialiseringen (se [Skriv et WASM-script](authoring.md#create-a-behaviour)).

## Begreber

| Begreb | UdonSharp | CVR WASM |
| --- | --- | --- |
| Den lokale spiller | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andre spillere | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Spillerens viste navn | `player.displayName` | `player.GetUsername()` |
| Vedvarende bruger-id | `player.userId` (udfaset i det offentlige API og kan ændre sig mellem sessioner) | `player.GetUserId()` kræver verdenstilladelsen `AccessUserIdentity` |
| Netværks-id | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Verden eller scene | `VRC.SDKBase.Utilities.IsValid(...)` | Fra et verdensscript har scenen altid adgangsområdet "Self". Læsemetoder for verdenen findes på `CVR.World`. |
| Er jeg ejer? | `Networking.IsOwner(gameObject)` eller `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Ejerskab pr. GameObject findes ikke. I en verden vælger hver klient selv den samme styrende spiller ved at tage den med lavest netværks-id (se [Modeller for styring](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerer ingen rigtig spiller i det nuværende klientbuild. I en prop bruger du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` for at se, om du spawnede proppen. |
| Overdrag ejerskab | `Networking.SetOwner(player, gameObject)` | Der er ingen indbygget pendant. Hvis spilleren med lavest netværks-id styrer, går styringen automatisk videre i `OnPlayerLeft`, når den styrende spiller forlader instansen. |
| Skriv til loggen | `Debug.Log(...)` | `Debug.Log(...)` (bundet manuelt af `WasmScripting.Bindings.Manual.DebugLinks`) |

Hele spiller-API'et står under [Player i CVR-værtsfunktioner](api/cvr-bindings.md#player). Reglerne for ejerskab og adgangsområder står under [Tilladelser og adgangskontrol](permissions.md).

## Tilbagekald ved hændelser

| UdonSharp-hændelse | Tilsvarende i CVR WASM | Bemærkninger |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samme navne | WASM har også `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate`, som kører efter Unitys og CVR's systemer (se [Kørselsrækkefølge](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samme navne | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parametertypen er forskellig |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Bemærk endelsen `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | Hændelsen får ét argument i CVR, så du får ikke at vide, hvilken trigger der udløste den. Brug Unitys `OnTriggerEnter(Collider)` til at håndtere hver trigger for sig (se [Spillerhændelser](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Samme metode | Unity-fysikhændelse med samme adfærd |
| `OnCollisionEnter(Collision)` | Samme metode | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ingen direkte pendant | I CVR kobler du interaktioner op via `CVRPointer` eller `CVRInteractable` med faste UnityEvent-lyttere |
| `OnPreSerialization`, `OnDeserialization` | Ingen pendant | Udon synkroniserer automatisk. I CVR sender og modtager du selv beskeder med `Networking.SendMessage` og `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` findes, men `Networking.GetInstanceOwner()` returnerer ingen rigtig spiller i det nuværende klientbuild. Lad spilleren med lavest netværks-id styre, og overdrag styringen i `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Brug `CVRInput`. Læs `CVRInput.GetButtonDown(CVRButton.Jump)` i `Update`, eller abonnér på `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Ingen direkte pendant | Læs `LocalPlayer.PlayerObject.GetCurrentHeight()`, og beregn selv forskellen |
| `OnStationEntered(VRCPlayerApi)` | Ingen direkte pendant | I CVR bruger du komponenter til stole og sæder. Der er intet indbygget stations-API. |
| `VRCPlayerApi.IsUserInVR()` | Ingen direkte binding. Brug `LocalPlayer.GetPlaySpaceOffset()` som fingerpeg. `PlayerSetup.GetPlayerPlaySpaceOffset` returnerer `Vector3.zero`, når `isUsingVr == false`. Værdien er derfor altid nul i skrivebordstilstand og forskellig fra nul, når en VR-spiller bevæger sig væk fra centrum af sit spilleområde. En VR-spiller, der står stille præcis i sporingsområdets centrum, giver også nul. |

Du finder hele CVR's hændelseskatalog under [Hændelser](events.md).

## Netværk

De to systemer adskiller sig mest på netværksområdet.

### Delt tilstand over netværket i Udon

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon håndterer netværksformatet, tidspunktet for serialisering og synkronisering for spillere, der kommer senere. I CVR skriver du selv den del.

### Delt tilstand over netværket i CVR

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

Du udformer protokollen, vælger SendType og kontrollerer, at afsenderen er den styrende spiller. CVR-holdet ser det som en fordel. Du kan forudsige forbruget af båndbredde og ved, hvornår der bliver sendt noget. Til gengæld skal du skrive mere kode. [Eksemplet med en synkroniseret tæller](examples/06-networked-counter.md) viser en komplet version. [BufferReader og BufferWriter](api/buffer-reader-writer.md) forklarer, hvordan du pakker data, og [Netværk](networking.md) gennemgår budgetterne og reglerne for, hvornår beskeder kasseres.

### Ejerskabsmodel

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omfang | Pr. `GameObject` | Intet indbygget ejerskab. Dit script vælger én styrende spiller for hele instansen. |
| Overtag ejerskab | `Networking.SetOwner(player, gameObject)` | Ejerskab kan ikke overtages. Styringen ligger hos spilleren med lavest netværks-id. |
| Afgiv ejerskab | Sker automatisk, når forbindelsen afbrydes | Sker automatisk, når forbindelsen afbrydes. Spilleren med det næstlaveste netværks-id overtager styringen i `OnPlayerLeft`. |
| Slå ejeren op | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Skriv selv hjælpemetoderne `GetAuthority()` og `IsAuthority()` ud fra `Player.GetAllPlayers()` |
| Hændelse ved overdragelse | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Send den spiller, der forlader instansen, som den spiller, opslaget skal se bort fra. |

CVR har en instansejer, men script-API'et kan ikke slå ejeren op i det nuværende klientbuild. `Networking.GetInstanceOwner()` er en pladsholder, der ikke returnerer en rigtig spiller, og `OnInstanceOwnerChange` udløses kun, når ejeren skifter. Du kan derfor ikke bruge dem til at afgøre, hvem der styrer. [Modeller for styring](networking.md#authority-patterns) viser den hjælpemetode, der vælger spilleren med lavest netværks-id. Netværks-id'er er ens på alle klienter, men rækkefølgen i `Player.GetAllPlayers()` kan variere. Brug derfor aldrig placeringen på listen til at fordele roller.

For props bruger du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` til at afgøre, om du selv spawnede proppen. Avatarscripts får ejerkonteksten `None` i det nuværende klientbuild (se [Tilladelser og adgangskontrol](permissions.md)).

### Egne hændelser på tværs af klienter

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Hvis du kun vil sende til den styrende spiller, skal du hente spilleren med din hjælpemetode `GetAuthority()` og give `new short[] { owner.GetNetworkId() }` som `playerIds`.

## Input

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (virker i U#, dog med VRC's begrænsninger) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| VRC-inputhændelser (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Læs `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` osv. i `Update` |
| Input angives via `UdonInputEventArgs.floatValue` | Skriv med `CVRInput.SetMovement(...)`. Det har kun effekt fra verdensscripts. |

[CVR Input](api/cvr-input.md) beskriver hukommelsesmodellen med dobbeltbuffer, og hvilke scripts der må skrive.

## Lagring

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Vedvarende lagring for en verden | Ingen indbygget løsning. Brug URL/VRCString med eksterne tjenester som omvej. | `WasmScripting.FileStorage` virker kun i verdener, har en kvote pr. verden og krypterer data på disken |
| Vedvarende lagring pr. spiller | Ingen indbygget løsning | Samme løsning som ovenfor. Opdel data i din gemmefil efter `Player.GetUserId()`. |
| Tilstand under sessionen | Felter med `[UdonSynced]` | `[WasmSerialized]` på private felter og `Networking.SendMessage` til synkronisering på tværs af klienter |

Med CVR's fillager kan du gemme data, der skal bevares i den enkelte verden. Se [Fillager](file-storage.md) og eksemplerne på et [passivt spil](examples/world/idle.md) og et [rollespil](examples/world/rpg.md).

## HTTP og ekstern I/O

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webforespørgsler | `VRCImageDownloader` / `VRCStringDownloader`, med begrænsninger og kun for tilladte domæner | Dette build har ingen HTTP-værtsfunktion. Verdenstilladelserne `HttpApiAllowed` og `HttpAllowedDomains` gemmes allerede. Se [Verdenstilladelser](world-permissions.md). |
| Indlæs teksturer fra en URL | `VRCImageDownloader.DownloadImage` | Endnu ikke muligt. Pak teksturerne sammen med verdenen. |
| Rå sockets | Ikke muligt | Ikke muligt |

## Sprogfunktioner

| Funktion | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generiske typer og metoder (`List<T>`, `Dictionary<K,V>`) | Delvist understøttet, kun de indbyggede | Fuldt understøttet via NativeAOT |
| LINQ | Ikke understøttet | Fuldt understøttet |
| `try` / `catch` / `finally` | Begrænset eller slået fra | Fuldt understøttet. Undtagelser passerer WASM-grænsen tilbage til værten. |
| `async` / `await` | Ikke understøttet | Understøttet på C#-niveau på én tråd. Fortsættelser kører i samme kald. |
| Egne klasser til andet end scriptkomponenter | Via `[System.Serializable]` med særlige regler | Via `[WasmSerialized]` på klassen. Felterne serialiseres efter de almindelige regler. |
| Interfaces | Ikke understøttet | Understøttet |
| Nedarvning | Kun direkte underklasser af `UdonSharpBehaviour`, uden abstrakte typer imellem | Vilkårlig arvekæde, også med abstrakte klasser undervejs |
| `struct` | Delvist understøttet | Fuldt understøttet, også readonly structs og record structs |
| Delegater / `Action` / `Func` | Ikke understøttet | Understøttet |
| Unsafe-kode og pointere | Ikke understøttet | WASM blokerer unsafe-kode, og rå pointere er ikke tilgængelige |
| Refleksion | Efterlignes kun for `GetProgramVariable` og `SendCustomEvent` | Slået fra som standard (`IlcDisableReflection=true`). Kan slås til for hvert projekt. |
| `Span<T>` / `ReadOnlySpan<T>` | Ikke understøttet | Fuldt understøttet og bruges i hele sandboxen |

Hvis du støder på en begrænsning i UdonSharp, virker den almindelige C#-version som regel i WASM. Det omvendte sker sjældnere.

## Attributter

| UdonSharp-attribut | Tilsvarende i CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ingen pendant. Send selv netværksbeskeder. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ikke relevant |
| `[FieldChangeCallback("PropertyName")]` | Indkapsl selv feltet i en egenskab, og læg den ekstra logik i skrivemetoden |
| `[RecursiveMethod]` | Overflødig, da WASM understøtter almindelig rekursion |
| `[SerializeField]` | Virker som i Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Understøttet, men fjernes fra WASM-modulet, medmindre du tilføjer `UNITY_EDITOR_ATTRIBUTES` til projektets præprocessorsymboler. Se [Tilgængelige attributter](api/available-attributes.md). |
| `[ExternallyVisible]` | Påkrævet på alle metoder, værten kalder ved navn. Det gælder faste UnityEvent-lyttere (Button.onClick osv.), `CVRInteractable` og animationshændelser. Uden attributten gør kaldet ingenting og skriver intet i loggen. Livscyklushændelser (`Start`, `Update`, ...) og spilhændelser (`OnPlayerJoined`, `OnPlayerLeft`, ...) findes ud fra navnene i enumtyperne og behøver den ikke. Se [Omlægning af Unity-hændelser](unity-events-rewiring.md#externallyvisible-is-required). |

## Typiske mønstre ved portering

### Tæller med manuel synkronisering

Sådan synkroniserer du tælleren i Udon.

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

I CVR styrer spilleren med lavest netværks-id.

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

I [eksemplet med en synkroniseret tæller](examples/06-networked-counter.md) finder du den fulde CVR-version til sammenligning.

### Pointtavle med spillerliste

Sådan henter du spillerlisten i Udon.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Sådan henter du den i CVR.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` virker i verdener, props og avatarer. Hvis du beholder en spillerliste, kan du holde den ajour med spilhændelserne `OnPlayerJoined` og `OnPlayerLeft`. Så undgår du at slå listen op løbende.

### Stationer og stole

Udon har indbyggede stationer (`VRCStation`). I CVR bruger du spillets egne komponenter til stole og sæder (CCK's `CVRSeat`) og forbinder dem til en `WasmBehaviour` via UnityEvents. Sædekomponenten står for, at spilleren sætter sig. Dit WASM-script lytter kun efter den relevante UnityEvent.

## Funktioner, der kræver tilpasning

| Funktion i Udon | Løsning i CVR |
| --- | --- |
| Udglatning af synkronisering i Udon | `[UdonSynced(UdonSyncMode.Linear)]` og `Smooth` interpolerer synkroniserede flydende kommatal. I CVR skal du selv interpolere ud fra den lokale tid og den modtagne tilstand. |
| VRChats interaktionslag (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR bruger CCK-komponenterne `CVRPointer` og `CVRInteractable`, som du forbinder via faste UnityEvent-lyttere. |
| Stationer | Brug CCK's sædekomponenter. CVR har ingen indbyggede stationer. |
| VRChats særskilte Quest-kompatibilitet | WASM-scripts leveres i samme udgave på alle platforme. |
| Indlæsning fra URL | CVR har foreløbig kun flagene for HTTP-verdenstilladelser. HTTP-bindingen findes endnu ikke, så pak det indhold, du ellers ville hente, sammen med verdenen. |
| `OnPlayerHeldItemPickupDrop` | Ingen pendant. |

## Funktioner i CVR uden en pendant i Udon

| Funktion | Hvad du får |
| --- | --- |
| `FileStorage` | Vedvarende gemmedata pr. verden. |
| Bred understøttelse af C# | Generiske typer og metoder, LINQ, async og fuld try/catch. |
| Hændelser for bestemte opdateringsfaser | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, som kører efter alle Unitys og CVR's systemer. |
| `BufferWriter` / `BufferReader` | Kompakt binær pakning af netværksbeskeder. |
| `WorldPermissions`-API'et | Brugeren godkender adgang til identitet, HTTP og lagerkvote. |
| `CVRInput` med skriveadgang (kun verdensscripts) | Styr den lokale spillers input fra dit script. |
| Én VM pr. rodobjekt | En verden kan have hundredvis af scriptkomponenter, der arbejder sammen og deler tilstand, uden omkostningen ved at køre en særskilt VM pr. komponent. |
| Serialisering med en kildegenerator | En mere kompakt løsning end Udons refleksionsbaserede synkronisering. |

## Kan du bruge et oversættelseslag?

En direkte oversættelse af kode fra UdonSharp til WASM er svær at bruge i praksis, fordi kørselsmiljøerne fungerer forskelligt. Udon har ejerskab pr. GameObject, og løsningen i WASM afhænger af, om du vil lade spilleren med lavest netværks-id styre, lade den spiller, der spawnede objektet, styre, eller fordele styringen mellem klienterne. For hvert felt med `[UdonSynced]` skal du beslutte, hvor ofte du vil sende til alle, om du vil sende delopdateringer eller øjebliksbilleder, og hvordan du håndterer spillere, der kommer senere. Det kan en oversætter ikke gætte. Udon har slået generiske typer og metoder, LINQ og try/catch fra, så Udon-kode bruger dem aldrig. Hvis du oversætter den anden vej, kan koden derfor holde op med at virke.

Du kan overføre koden i hånden med denne side og eksemplerne som hjælp. [Eksemplerne](/wasm/examples/) viser mønstre, du vil genkende fra Udon, som kliktællere, turbaserede spil, delt tilstand over netværket og fillager. [Scriptvalidatoren](validator.mdx) finder typiske fejl, når du flytter kode fra UdonSharp, såsom adgang til egenskaber (`player.displayName` i stedet for `player.GetUsername()`), ejerskabskald og typer uden bindinger.

## Se også

[Arkitektur](architecture.md) beskriver WASM-kørselsmiljøet, og [Tilladelser og adgangskontrol](permissions.md) gennemgår de to linkere, ejerkonteksten og adgangsområderne. [Hændelser](events.md) har hele hændelseskataloget med signaturer, og [Netværk](networking.md) viser, hvordan du sender og modtager beskeder. [Eksempler](/wasm/examples/) har løsninger, du kan afprøve til almindelige spilmekanikker, og [API'er uden bindinger](api/not-exposed.md) viser, hvad CVR's sandbox blokerer.
