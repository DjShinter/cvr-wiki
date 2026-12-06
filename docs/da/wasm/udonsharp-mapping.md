---
title: Portering fra UdonSharp til CVR WASM
description: "Opslag til portering fra VRChat til CVR WASM med tilsvarende basisklasser, hændelser og løsninger til netværk, ejerskab og input."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Kender du UdonSharp fra VRChat, kan du bruge det meste af din erfaring, når du skriver scripts til CVR WASM. UdonSharp kompilerer en begrænset del af C# til VRChats Udon-bytecode, mens CVR WASM bruger NativeAOT til at kompilere en større del af C# til WebAssembly, som køres i Wasmtime. I begge systemer nedarver scriptklassen fra en basisklasse, og scriptet får adgang til et API i stil med `Player`, hændelser for spillere, props og verdener og mulighed for at sende netværksbeskeder.

Systemerne adskiller sig især på to områder. Udon synkroniserer felter automatisk, mens et WASM-script selv skal sende netværksbeskeder om al delt tilstand. WASM understøtter desuden generiske typer og metoder, LINQ, nedarvning, try/catch og binær serialisering, som Udon ikke understøtter. Tabellerne viser, hvad funktionerne svarer til i det andet system, så et script kan porteres del for del.

Sammenligningen bygger på UdonSharp (https://github.com/vrchat-community/UdonSharp) og på stubklasserne under `CVR` og `WasmScripting` (`Assembly-CSharp.dll`), der følger med CCK's Wasm-pakke.

## Overordnet arkitektur [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (underklassen skal erklæres som `partial`) |
| Kørselsmiljø | Udons egen VM med stakbaseret afvikling | Wasmtime 34 med afbrydelse via epoker |
| C#-understøttelse | En delmængde af C# uden generiske typer og metoder, LINQ eller try/catch og med meget begrænset understøttelse af delegater | Fuld C# via NativeAOT med generiske typer og metoder, LINQ, try/catch og async på én tråd |
| Resultat af kompilering | Udon-assembly gemt i et `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Fordeling af scripts på komponenter og VM'er | Én `UdonSharpBehaviour` pr. komponent | Flere scriptkomponenter deler én VM pr. rodobjekt, hvad enten indholdet er en avatar, en prop eller en verden |
| Refleksion | Kompilatoren efterligner refleksion med stubbe | Slået fra som standard (`<IlcDisableReflection>true</IlcDisableReflection>`), men kan slås til for det enkelte projekt |
| Tråde | Én tråd | Én tråd, da WASM-tråde er slået fra |

[Arkitektur](architecture.md), [Kørselsforløb](runtime-lifecycle.md) og [Skriv et WASM-script](authoring.md) uddyber punkterne for CVR WASM.

## Tilsvarende basisklasser [#base-class-mapping]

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

Husk at angive `partial` på underklasser af `WasmBehaviour`, så kildegeneratoren kan tilføje en separat del af klassen med koden til serialisering (se [Skriv et WASM-script](authoring.md#create-a-behaviour)).

## Begreber [#concepts]

| Begreb | UdonSharp | CVR WASM |
| --- | --- | --- |
| Den lokale spiller | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Spillere på andre klienter | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Spillerens visningsnavn | `player.displayName` | `player.GetUsername()` |
| Vedvarende bruger-id | `player.userId` er udfaset i det offentlige API og kan ændre sig fra session til session | `player.GetUserId()` kræver verdenstilladelsen `AccessUserIdentity` |
| Netværks-id | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Verden og scene | `VRC.SDKBase.Utilities.IsValid(...)` | Scenen har altid adgangsområdet "Self" set fra et verdensscript, og læsemetoderne til verdensdata findes på `CVR.World`. |
| Kontrol af ejerskab | `Networking.IsOwner(gameObject)` eller `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | I en verden vælger hver klient selv spilleren med lavest netværks-id som styrende spiller, så alle vælger den samme (se [Modeller for styring](networking.md#authority-patterns)). Der er intet ejerskab pr. GameObject, og `Networking.GetInstanceOwner()` returnerer ingen gyldig reference til en spiller i det nuværende klientbuild. På en prop viser `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, om den lokale spiller spawnede proppen. |
| Overdragelse af ejerskab | `Networking.SetOwner(player, gameObject)` | Der er ingen indbygget løsning til overdragelse. Når spilleren med lavest netværks-id styrer, overgår styringen automatisk til den næste i `OnPlayerLeft`, når den styrende spiller forlader instansen. |
| Logning | `Debug.Log(...)` | `Debug.Log(...)` har en manuel binding i `WasmScripting.Bindings.Manual.DebugLinks` |

Det fulde spiller-API er beskrevet under [Player i CVR-værtsfunktioner](api/cvr-bindings.md#player), mens reglerne for ejerskab og adgangsområder står under [Tilladelser og adgangskontrol](permissions.md).

## Callbacks for hændelser [#event-callbacks]

| Hændelse i UdonSharp | Hændelse eller løsning i CVR WASM | Bemærkninger |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samme navne | WASM har desuden `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate`, som kører efter Unitys og CVR's systemer (se [Kørselsrækkefølge](events.md#execution-order)). |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samme navne | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Hændelsesmetoderne har forskellige parametertyper |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Navnet i CVR ender på `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR sender kun ét argument, som ikke angiver, hvilken trigger der udløste hændelsen. Brug Unitys `OnTriggerEnter(Collider)` til at håndtere hændelsen for hver trigger for sig (se [Spillerhændelser](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Samme metode | Unitys fysikhændelse opfører sig ens i begge systemer |
| `OnCollisionEnter(Collision)` | Samme metode | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ingen direkte pendant | I CVR forbindes interaktioner via `CVRPointer` eller `CVRInteractable` med faste hændelseslyttere i UnityEvents. |
| `OnPreSerialization`, `OnDeserialization` | Ingen pendant | Udon synkroniserer automatisk, mens CVR-scriptet selv sender og modtager beskeder med `Networking.SendMessage` og `OnReceiveMessage`. |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | CVR har `OnInstanceOwnerChange(CVR.Player)`, men `Networking.GetInstanceOwner()` returnerer ingen gyldig reference til en spiller i det nuværende klientbuild. Lad derfor spilleren med lavest netværks-id styre, og overdrag styringen i `OnPlayerLeft`. |
| `OnInputJump(bool, UdonInputEventArgs)` | Med `CVRInput` kan scriptet læse `CVRInput.GetButtonDown(CVRButton.Jump)` i `Update` eller abonnere på `OnInputReady`. |
| `OnAvatarEyeHeightChanged` | Ingen direkte pendant | Læs højden med `LocalPlayer.PlayerObject.GetCurrentHeight()`, og beregn ændringen ud fra den forrige værdi. |
| `OnStationEntered(VRCPlayerApi)` | Ingen direkte pendant | CVR bruger komponenter til stole og sæder og har intet indbygget API til stationer. |
| `VRCPlayerApi.IsUserInVR()` | Der er ingen direkte binding, men `LocalPlayer.GetPlaySpaceOffset()` kan give en indikation. Da `PlayerSetup.GetPlayerPlaySpaceOffset` returnerer `Vector3.zero`, når `isUsingVr == false`, er værdien altid nul i skrivebordstilstand. I VR er værdien forskellig fra nul, når spilleren bevæger sig væk fra sporingsområdets centrum, men også her er den nul, hvis spilleren står stille præcis i midten. |

[Hændelser](events.md) indeholder CVR's fulde hændelseskatalog.

## Netværk [#networking]

De to systemer adskiller sig mest i måden, scripts kommunikerer over netværket på.

### Synkronisering af tilstand i Udon [#networked-state-udons-approach]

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

Udon bestemmer formatet på netværket, hvornår felterne serialiseres, og hvordan spillere, der kommer senere, får den aktuelle tilstand. I CVR skal du selv skrive koden til alle tre dele.

### Synkronisering af tilstand i CVR [#networked-state-cvrs-approach]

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

Når du selv udformer protokollen, vælger SendType og kontrollerer, at afsenderen er den styrende spiller, kan du forudsige båndbreddeforbruget og se præcis, hvornår scriptet sender noget. CVR-holdet betragter det som en fordel, selv om det kræver mere standardkode. [Eksemplet med en synkroniseret tæller](examples/06-networked-counter.md) viser en komplet løsning. Læs under [BufferReader og BufferWriter](api/buffer-reader-writer.md), hvordan data pakkes, og under [Netværk](networking.md), hvilke budgetter der gælder, og hvornår beskeder kasseres.

### Ejerskabsmodel [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omfang | Pr. `GameObject` | Der er intet indbygget ejerskab på objektniveau, så scriptet vælger én styrende spiller for hele instansen. |
| Overtagelse af ejerskab | `Networking.SetOwner(player, gameObject)` | Ejerskab kan ikke overtages. Den spiller, der har lavest netværks-id, har styringen. |
| Afgivelse af ejerskab | Sker automatisk, når spilleren mister forbindelsen | Når den styrende spiller mister forbindelsen, overtager spilleren med det næstlaveste netværks-id automatisk styringen i `OnPlayerLeft`. |
| Opslag af ejer | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Implementér hjælpemetoderne `GetAuthority()` og `IsAuthority()` ved hjælp af spillerlisten fra `Player.GetAllPlayers()`. |
| Hændelse ved overdragelse | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | Ved `OnPlayerLeft(Player player)` angives den spiller, der forlader instansen, så opslaget kan se bort fra spilleren. |

Selv om CVR har en instansejer, kan script-API'et ikke slå ejeren op i det nuværende klientbuild. `Networking.GetInstanceOwner()` er en pladsholder, som ikke returnerer en gyldig reference til en spiller, og `OnInstanceOwnerChange` udløses kun ved et ejerskifte. Ingen af delene kan derfor bruges til at afgøre, hvem der styrer tilstanden. [Modeller for styring](networking.md#authority-patterns) gennemgår hjælpemetoden, som vælger spilleren med lavest netværks-id. Netværks-id'erne er ens på alle klienter, men rækkefølgen i `Player.GetAllPlayers()` kan variere, så brug aldrig listens rækkefølge til at fordele roller.

I et propscript viser `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, om den lokale spiller spawnede proppen. I det nuværende klientbuild får avatarscripts ejerkonteksten `None` (se [Tilladelser og adgangskontrol](permissions.md)).

### Selvdefinerede hændelser på tværs af klienter [#custom-events-across-clients]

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

Hvis beskeden kun skal sendes til den styrende spiller, så hent spilleren med hjælpemetoden `GetAuthority()`, og angiv `new short[] { owner.GetNetworkId() }` som `playerIds`.

## Input [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` virker i U#, dog med VRChats begrænsninger | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Inputhændelser i VRChat (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Læs `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` osv. i `Update`. |
| Input kan angives med `UdonInputEventArgs.floatValue` | Indstil bevægelsesinput med `CVRInput.SetMovement(...)`, som kun har virkning, når metoden kaldes fra et verdensscript. |

[CVR Input](api/cvr-input.md) forklarer, hvordan hukommelsesmodellen med dobbeltbuffer fungerer, og hvilke scripts der har skriveadgang.

## Lagring [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Vedvarende lagring pr. verden | Udon har intet indbygget lager. Som omvej kan data gemmes via URL/VRCString og eksterne tjenester. | `WasmScripting.FileStorage` er forbeholdt verdener, krypterer data på disken og har en kvote for hver verden. |
| Vedvarende lagring pr. spiller | Ingen indbygget løsning | Samme fillager som ovenfor. Brug `Player.GetUserId()` til at holde hver spillers data adskilt i gemmefilen. |
| Tilstand i løbet af en session | Felter med `[UdonSynced]` | `[WasmSerialized]` på private felter og `Networking.SendMessage` til synkronisering mellem klienter |

CVR's fillager gør det muligt at bevare data i den enkelte verden. Læs om mulighederne under [Fillager](file-storage.md), og se, hvordan de bruges i eksemplerne med et [passivt spil](examples/world/idle.md) og et [rollespil](examples/world/rpg.md).

## HTTP og ekstern I/O [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webforespørgsler | `VRCImageDownloader` og `VRCStringDownloader` er underlagt begrænsninger og virker kun med tilladte domæner. | Klientbuildet har ingen HTTP-værtsfunktion, selv om det allerede gemmer verdenstilladelserne `HttpApiAllowed` og `HttpAllowedDomains`. Se [Verdenstilladelser](world-permissions.md). |
| Indlæsning af teksturer fra en URL | `VRCImageDownloader.DownloadImage` | Indlæsning fra en URL er endnu ikke mulig, så pak teksturerne sammen med verdenen. |
| Rå sockets | Ikke muligt | Ikke muligt |

## Sprogfunktioner [#language-features]

| Funktion | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generiske typer og metoder (`List<T>`, `Dictionary<K,V>`) | Kun indbyggede generiske typer og metoder. Egne generiske typer og metoder understøttes ikke. | NativeAOT giver fuld understøttelse. |
| LINQ | Ikke understøttet | Fuldt understøttet |
| `try` / `catch` / `finally` | Begrænset eller slået fra | Fuldt understøttet, og undtagelser kan sendes fra WASM tilbage til værten. |
| `async` / `await` | Ikke understøttet | C# understøtter dem på én tråd, hvor fortsættelser kører inden for samme kald. |
| Egne klasser, der ikke er scriptkomponenter | Brug `[System.Serializable]`, som er underlagt særlige regler. | Angiv `[WasmSerialized]` på klassen, så dens felter serialiseres efter de almindelige regler. |
| Interfaces | Ikke understøttet | Understøttet |
| Nedarvning | Kun direkte nedarvning fra `UdonSharpBehaviour`, uden abstrakte klasser som mellemled | Fri nedarvning, også med abstrakte klasser som mellemled |
| `struct` | Delvist understøttet | Fuldt understøttet, herunder readonly structs og record structs |
| Delegater / `Action` / `Func` | Ikke understøttet | Understøttet |
| Unsafe-kode og pointere | Ikke understøttet | WASM blokerer unsafe-kode og giver ingen adgang til rå pointere. |
| Refleksion | Efterlignes kun for `GetProgramVariable` og `SendCustomEvent` | Slået fra som standard (`IlcDisableReflection=true`), men kan slås til for det enkelte projekt |
| `Span<T>` / `ReadOnlySpan<T>` | Ikke understøttet | Begge typer er fuldt understøttet og bruges i hele sandboxen. |

Hvis UdonSharps begrænsninger står i vejen for en løsning, virker den almindelige C#-version som regel i WASM. Omvendt er det sjældnere, at kode, der virker i UdonSharp, rammer en begrænsning i WASM.

## Attributter [#attributes]

| UdonSharp-attribut | Tilsvarende i CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Der er ingen tilsvarende attribut, så scriptet skal selv sende netværksbeskeder. |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ikke relevant |
| `[FieldChangeCallback("PropertyName")]` | Indkapsl feltet i en egenskab, og lad skrivemetoden udføre de ekstra handlinger, når værdien ændres. |
| `[RecursiveMethod]` | Attributten er unødvendig, fordi WASM understøtter almindelig rekursion. |
| `[SerializeField]` | Samme adfærd som i Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Attributterne understøttes, men fjernes fra WASM-modulet, medmindre `UNITY_EDITOR_ATTRIBUTES` er angivet som præprocessorsymbol i projektet. Se [Tilgængelige attributter](api/available-attributes.md). |
| `[ExternallyVisible]` | Påkrævet på alle metoder, værten kalder ved navn, f.eks. gennem faste hændelseslyttere i UnityEvents (Button.onClick osv.), fra `CVRInteractable` eller ved animationshændelser. Uden attributten har kaldet ingen virkning, og der skrives intet om det til loggen. Livscyklushændelser (`Start`, `Update`, ...) og spilhændelser (`OnPlayerJoined`, `OnPlayerLeft`, ...) behøver ikke attributten, da værten finder dem ved at sammenligne metodenavnene med navnene i enumtyperne. Se [Omlægning af Unity-hændelser](unity-events-rewiring.md#externallyvisible-is-required). |

## Typiske mønstre ved portering [#common-porting-patterns]

### Tæller med manuel synkronisering [#manual-sync-counter]

I Udon synkroniserer scriptet tælleren manuelt.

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

I CVR ligger styringen hos én spiller, nemlig den med lavest netværks-id.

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

Til sammenligning viser [eksemplet med en synkroniseret tæller](examples/06-networked-counter.md) den fulde CVR-version.

### Pointtavle med spillerliste [#player-list-scoreboard]

Udon-scriptet henter spillerlisten i et array.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR-scriptet henter spillerlisten og læser navnene, hvis listen findes.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` virker i både verdener, props og avatarer. Hvis scriptet beholder en kopi af spillerlisten, kan spilhændelserne `OnPlayerJoined` og `OnPlayerLeft` holde den ajour, så scriptet slipper for at slå listen op løbende.

### Stationer og stole [#station--chair]

Udon har indbyggede stationer (`VRCStation`), mens CVR bruger sine egne stole- og sædekomponenter (CCK's `CVRSeat`). Forbind sædekomponenten med en `WasmBehaviour` via UnityEvents, så sædekomponenten håndterer, at spilleren sætter sig, mens WASM-scriptet kun lytter efter den relevante UnityEvent.

## Udon-funktioner, der kræver tilpasning [#things-that-dont-port-cleanly]

| Funktion i Udon | Mulighed i CVR |
| --- | --- |
| Udglatning ved synkronisering i Udon | `[UdonSynced(UdonSyncMode.Linear)]` og `Smooth` interpolerer synkroniserede flydende kommatal. CVR har ingen tilsvarende funktion, så scriptet skal selv interpolere ud fra tidspunktet på den lokale klient og den tilstand, klienten har modtaget. |
| VRChats interaktioner med objekter (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR bruger CCK-komponenterne `CVRPointer` og `CVRInteractable`, som forbindes via faste hændelseslyttere i UnityEvents. |
| Stationer | CVR har ingen indbyggede stationer. Brug sædekomponenterne fra CCK. |
| Særskilt Quest-kompatibilitet i VRChat | Den samme udgave af WASM-scriptet leveres på alle platforme. |
| Indlæsning fra en URL | CVR har foreløbig kun flagene for HTTP-verdenstilladelser, så indhold, scriptet ellers ville hente via en HTTP-binding, skal pakkes sammen med verdenen. |
| `OnPlayerHeldItemPickupDrop` | Ingen tilsvarende hændelse. |

## CVR-funktioner uden en pendant i Udon [#things-cvr-has-that-udon-doesnt]

| Funktion | Anvendelse |
| --- | --- |
| `FileStorage` | Gemmedata bevares særskilt for hver verden. |
| Bred understøttelse af C# | Generiske typer og metoder, LINQ, async og fuld understøttelse af try/catch. |
| Hændelser efter bestemte opdateringsfaser | Med `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate` kan kode køre efter alle Unitys og CVR's systemer. |
| `BufferWriter` / `BufferReader` | Pakker netværksbeskeder i et kompakt binært format. |
| `WorldPermissions`-API'et | Brugeren godkender, adgang til brugeridentitet og HTTP samt størrelsen på lagerkvoten. |
| `CVRInput` med skriveadgang (kun verdensscripts) | Verdensscriptet kan styre den lokale spillers input. |
| Én VM pr. rodobjekt | Hundredvis af scriptkomponenter i en verden kan samarbejde om en delt tilstand, uden at hver komponent skal køre sin egen VM. |
| Serialisering med en kildegenerator | Giver en mere kompakt løsning end Udons refleksionsbaserede synkronisering. |

## Automatisk og manuel portering [#is-a-translation-layer-feasible]

En direkte, automatisk oversættelse af kode fra UdonSharp til WASM er upraktisk, fordi de to kørselsmiljøer er bygget forskelligt op. WASM har ingen direkte pendant til Udons ejerskab pr. GameObject, og erstatningen afhænger af, om én spiller med lavest netværks-id skal styre, om styringen skal ligge hos den spiller, der spawnede objektet, eller om klienterne skal fordele styringen indbyrdes. For hvert felt med `[UdonSynced]` skal der træffes valg, som et oversættelsesværktøj ikke kan udlede af koden. Det gælder, hvor ofte opdateringer skal sendes til alle, om de skal indeholde delopdateringer eller øjebliksbilleder af hele tilstanden, og hvordan spillere, der kommer senere, får den aktuelle tilstand. Udon-kode bruger aldrig generiske typer og metoder, LINQ eller try/catch, fordi Udon har slået dem fra. Bruger WASM-koden dem, kan den derfor holde op med at virke ved portering den anden vej.

Brug denne side som opslag ved manuel portering, og sammenlign med [eksemplerne](/wasm/examples/), som viser mønstre, der også kendes fra Udon, f.eks. kliktællere, turbaserede spil, delt tilstand over netværket og fillager. [Scriptvalidatoren](validator.mdx) peger på de mest almindelige fejl ved portering fra UdonSharp, bl.a. forkert adgang til egenskaber (`player.displayName` i stedet for `player.GetUsername()`), kald til ejerskabsfunktioner og brug af typer uden bindinger.

## Relaterede sider [#related]

[Arkitektur](architecture.md) beskriver opbygningen af WASM-kørselsmiljøet, mens [Tilladelser og adgangskontrol](permissions.md) gennemgår opdelingen mellem de to linkere og kontrollen af ejerskab og adgangsområde. [Hændelser](events.md) indeholder det fulde hændelseskatalog med signaturer, og [Netværk](networking.md) beskriver afsendelse og modtagelse af netværksbeskeder. Under [Eksempler](/wasm/examples/) er der løsninger til almindelige spilmekanikker, som kan afprøves med det samme, og [API'er uden bindinger](api/not-exposed.md) gennemgår, hvad sandboxen i CVR blokerer.
