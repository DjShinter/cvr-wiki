---
title: Sammenligning af UdonSharp og CVR WASM
description: "Opslag for VRChat-skabere, der vil overføre scripts: sammenligning af basisklasser, hændelser, netværk, ejerskab og input i UdonSharp og CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Hvis du kommer fra VRChat, kan du bruge det meste af din viden om UdonSharp i CVR. UdonSharp kompilerer en begrænset del af C# til VRChats Udon-bytecode, mens CVR WASM kompilerer næsten hele C# til WebAssembly, som spillet kører i en sandbox med en tidsgrænse pr. kald. I begge tilfælde arver scriptklassen fra en basisklasse, og begge systemer tilbyder et API svarende til `Player`, hændelser for spillere, props og verdener samt netværksbeskeder.

Der er to væsentlige forskelle. Udon synkroniserer felter automatisk, mens deling af tilstand i WASM kræver, at scriptet sender beskeder. WASM understøtter desuden generiske typer og metoder, LINQ, nedarvning, try/catch og binær serialisering, som Udon ikke understøtter. Tabellerne nedenfor sammenligner de to systemer, så du kan overføre dine scripts stykke for stykke.

Sammenligningen bygger på UdonSharp (https://github.com/vrchat-community/UdonSharp) og på de klasser i `CVR` og `WasmScripting`, som scripts til CVR kompileres mod. De følger med CCK's WASM-modul.

## Overordnet arkitektur [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Basisklasse | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (skal være `partial`) |
| Kørselsmiljø | Udon-VM (specialudviklet, stakbaseret) | WebAssembly i en sandbox med en tidsgrænse pr. kald (se [Grænser](limits.md#compute-budget)) |
| Understøttelse af sproget | En del af C#, uden generiske typer og metoder, delegater (med få undtagelser), LINQ eller try/catch | Næsten hele C#, kompileret på forhånd (generiske typer og metoder, LINQ, try/catch, async på én tråd) |
| Resultat af kompilering | Udon-assemblerkode, gemt i et `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Antal scripts pr. objekt | Én `UdonSharpBehaviour` pr. komponent | Ét scriptmodul pr. indholdselement (verden, prop eller avatar), som alle dets scriptkomponenter deler sammen med ét tidsbudget og én netværkskanal |
| Refleksion | Emuleres via stubbe, som kompilatoren genererer | Som standard slået fra, aktivér `enableReflection` på `CCKWasmProjectDescriptor`, hvis et større modul er acceptabelt |
| Tråde | Én tråd | Én tråd uden separate arbejdstråde |

[Arkitektur](architecture.md), [Kørselsforløb](runtime-lifecycle.md) og [Udvikling af et WASM-script](authoring.md) uddyber disse punkter for CVR.

## Basisklasser [#base-class-mapping]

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

Husk `partial`. Det er påkrævet på klasser, der arver fra `WasmBehaviour`, fordi CCK genererer den anden del af klassen, som gendanner værdierne fra Inspector og fordeler hændelser (se [Udvikling af et WASM-script](authoring.md#create-a-behaviour)).

## Begreber [#concepts]

| Begreb | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokal spiller | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Andre spillere | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Spillerens visningsnavn | `player.displayName` | `player.GetUsername()` |
| Vedvarende bruger-id | `player.userId` (udfaset i den offentlige version, kan ændre sig mellem sessioner) | `player.GetUserId()`, kræver verdenstilladelsen `AccessUserIdentity` |
| Netværks-id | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Ødelagte objekter | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` eller `obj.IsDestroyed()`. Et verdensscript kan ændre alt i sin egen verdensscene. |
| Kontrol af ejerskab | `Networking.IsOwner(gameObject)` eller `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Intet ejerskab pr. GameObject. I en verden vælger hver klient selv samme styrende spiller, nemlig spilleren med lavest netværks-id (se [Mønstre for styring](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i det nuværende klientbuild. I en prop bruges `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (spilleren, der spawnede proppen) |
| Overdragelse af ejerskab | `Networking.SetOwner(player, gameObject)` | Ingen direkte pendant. Når spilleren med lavest netværks-id styrer, overdrages styringen automatisk i `OnPlayerLeft`, når spilleren forlader instansen. |
| Skrivning til loggen | `Debug.Log(...)` | `Debug.Log(...)`, skriver til spillets `Player.log` (se [Kompileringsfejl og fejlfinding](errors-and-debugging.md#where-the-log-is)) |

Det fulde spiller-API findes under [Player på siden om CVR-API'et](api/cvr-bindings.md#player), og reglerne for ejerskab og adgangsområde er beskrevet under [Tilladelser](permissions.md).

## Hændelsesmetoder [#event-callbacks]

| UdonSharp-hændelse | Tilsvarende i CVR WASM | Bemærkninger |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Samme navne | WASM tilbyder desuden `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`, så kode kan køre efter Unitys og CVR's systemer (se [Kørselsrækkefølge](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Samme navne | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Parametertypen er forskellig |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Bemærk endelsen `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR sender kun ét argument, så hændelsen angiver ikke, hvilken collider spilleren bevægede sig ind i. Unitys `OnTriggerEnter(Collider)` udløses aldrig for spilleres collidere. Anbring hver triggerzone på sit eget GameObject med sit eget script (se [Spillerhændelser](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Samme | Unitys fysikhændelse med samme adfærd |
| `OnCollisionEnter(Collision)` | Samme | |
| `OnPickup`, `OnDrop` (VRCPickup) | Ingen direkte pendant | Interaktion i CVR tilknyttes via `CVRPointer` / `CVRInteractable` og faste hændelseslyttere i UnityEvents |
| `OnPreSerialization`, `OnDeserialization` | Ingen pendant | Udon synkroniserer automatisk, mens CVR kræver eksplicit brug af `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | `OnInstanceOwnerChange(CVR.Player)` findes, men `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i det nuværende klientbuild. Lad derfor spilleren med lavest netværks-id styre, og overdrag styringen i `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`, læs `CVRInput.GetButtonDown(CVRButton.Jump)` i `Update`, eller abonnér på `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Ingen direkte pendant | Læs `LocalPlayer.PlayerObject.GetCurrentHeight()`, og beregn selv forskellen |
| `OnStationEntered(VRCPlayerApi)` | Ingen direkte pendant | CVR bruger komponenter til stole og sæder, uden et indbygget stations-API |
| `VRCPlayerApi.IsUserInVR()` | Ingen direkte pendant. `LocalPlayer.GetPlaySpaceOffset()` kan give en indikation. I skrivebordstilstand angiver spillet altid en forskydning på nul, mens en spiller i VR får en værdi forskellig fra nul efter at have bevæget sig i sit spilleområde. For en VR-spiller, der står stille i sporingsområdets nøjagtige centrum, er værdien dog også nul. |

Det fulde katalog over CVR-hændelser findes under [Hændelser](events.md).

## Netværk [#networking]

Netværk er det område, hvor de to systemer adskiller sig mest.

### Netværkssynkroniseret tilstand i Udon [#networked-state-udons-approach]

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

Udon står selv for netværksformatet, tidspunktet for serialisering og synkronisering med spillere, der kommer senere. I CVR skal den del skrives i scriptet.

### Netværkssynkroniseret tilstand i CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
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

Du udformer protokollen, vælger SendType og kontrollerer, at afsenderen er den styrende spiller. CVR-udviklerne ser det som en fordel, at båndbreddeforbruget er forudsigeligt, og at der ikke foregår synkronisering i baggrunden uden din viden. Det kræver dog mere standardkode. [Eksemplet med en synkroniseret tæller](examples/06-networked-counter.md) viser en komplet version, [BufferReader og BufferWriter](api/buffer-reader-writer.md) beskriver pakning af data, og [Netværk](networking.md) gennemgår budgetterne og reglerne for, hvornår beskeder kasseres.

### Ejerskabsmodel [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Omfang | Pr. `GameObject` | Intet indbygget ejerskab. Scriptet vælger én styrende spiller for hele instansen |
| Overtagelse af ejerskab | `Networking.SetOwner(player, gameObject)` | Ejerskab kan ikke overtages. Spilleren med lavest netværks-id styrer |
| Frigivelse af ejerskab | Automatisk ved afbrydelse af forbindelsen | Automatisk ved afbrydelse af forbindelsen. Spilleren med næstlavest netværks-id overtager styringen i `OnPlayerLeft` |
| Opslag | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Egne hjælpefunktioner `GetAuthority()` / `IsAuthority()` med opslag i `Player.GetAllPlayers()` |
| Hændelse ved overdragelse | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, hvor spilleren, der forlader instansen, angives som den spiller, opslaget skal se bort fra |

CVR har en instansejer, men script-API'et kan ikke slå ejeren op i det nuværende klientbuild. `Networking.GetInstanceOwner()` er en pladsholder, som ikke returnerer en faktisk spiller, og `OnInstanceOwnerChange` udløses kun ved et ejerskifte. Ingen af dem kan derfor bruges til at vælge den styrende spiller. [Mønstre for styring](networking.md#authority-patterns) beskriver den hjælpefunktion, der i stedet finder det laveste netværks-id. Netværks-id'erne er ens på alle klienter, men rækkefølgen i `Player.GetAllPlayers()` varierer, så tildel aldrig roller efter placeringen på listen.

For props afgør `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, om det er din prop, dvs. om du spawnede den. Avatarscripts får ejerkonteksten `None` i den nuværende klient (se [Tilladelser](permissions.md)).

### Brugerdefinerede hændelser på tværs af klienter [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Hvis beskeden kun skal sendes til den styrende spiller, skal du hente spilleren fra hjælpefunktionen `GetAuthority()` og angive `new short[] { owner.GetNetworkId() }` som `playerIds`.

## Input [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (virker i U#, selv om VRC begrænser brugen) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, sammenholdt med `WasButtonDown` for at registrere et tryk (`WasPressedThisFrame` udløses også, når knappen slippes, i det nuværende CCK-modul) |
| VRC-inputhændelser (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Læs `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` osv. fra `Update` |
| Input angivet via `UdonInputEventArgs.floatValue` | Skriv værdien med `CVRInput.SetMovement(...)`, som kun har virkning i verdensscripts |

[CVR Input](api/cvr-input.md) beskriver, hvornår inputværdier opdateres, og hvilke scripts der må skrive dem.

## Lagring [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Vedvarende gemmedata for en verden | Ingen indbygget lagring. URL/VRCString kan bruges som omvej via eksterne tjenester | `WasmScripting.FileStorage`, kun til verdensscripts, efter at spilleren har givet tilladelse, og inden for en kvote, spilleren selv vælger |
| Vedvarende lagring pr. spiller | Ingen indbygget lagring | Indbygget i ovenstående funktion, da filerne ligger på hver spillers egen computer, så gemmedata allerede er adskilt pr. spiller |
| Tilstand under sessionen | Felter med `[UdonSynced]` | Almindelige felter, som hver klient har sin egen kopi af, samt `Networking.SendMessage` til deling af værdierne |

CVR's fillager er en væsentlig fordel, når data skal gemmes på tværs af besøg i en verden. Se [Fillager](file-storage.md) og eksemplerne på [idle-spil](examples/world/idle.md) og [rollespil](examples/world/rpg.md).

## HTTP og ekstern I/O [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Webforespørgsler | `VRCImageDownloader` / `VRCStringDownloader`, med begrænsninger og afhængigt af domænet | Det nuværende klientbuild har intet HTTP-API til scripts. Verdenstilladelserne `HttpApiAllowed` og `HttpAllowedDomains` findes, men deres værdier gemmes blot. Se [Verdenstilladelser](world-permissions.md). |
| Indlæsning af teksturer fra en URL | `VRCImageDownloader.DownloadImage` | Endnu ikke muligt. Pak teksturerne sammen med verdenen |
| Rå sockets | Ikke muligt | Ikke muligt |

## Sprogfunktioner [#language-features]

| Funktion | UdonSharp | CVR WASM |
| --- | --- | --- |
| Generiske typer og metoder (`List<T>`, `Dictionary<K,V>`) | Delvist, kun indbyggede generiske typer og metoder, ingen brugerdefinerede | Fuldt understøttet (via NativeAOT) |
| LINQ | Understøttes ikke | Fuldt understøttet |
| `try` / `catch` / `finally` | Begrænset eller deaktiveret | Fuldt understøttet. Fang `Exception`, og læs `e.GetBaseException()`, da fejl fra spillet og debugbuilds ændrer undtagelsestypen (se [Undtagelser i dit script](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | Understøttes ikke | Kan kompileres, men alt kører på én tråd, så opgaverne afvikles ikke parallelt |
| Egne klasser (ud over scriptkomponenter) | Via `[System.Serializable]` med særlige regler | Markér klassen eller structen med `[System.Serializable]` og `partial`. Alle dens felter skal selv kunne serialiseres, ellers springes hele typen over (se [Serialisering](serialization.md#your-own-classes-and-structs)). `[WasmSerialized]` på en klasse kan også bygges, men Unity hverken viser eller gemmer så feltet. |
| Interfaces | Understøttes ikke | Understøttes |
| Nedarvning | Kun klasser, der arver direkte fra `UdonSharpBehaviour` (uden mellemliggende abstrakte typer) | Vilkårlig nedarvningskæde, herunder mellemliggende abstrakte typer |
| `struct` | Delvist | Fuldt understøttet, også readonly structs og record structs |
| Delegater / `Action` / `Func` | Understøttes ikke | Understøttes |
| Unsafe-kode og pointere | Understøttes ikke | Tilladt. Pointere peger ind i scriptets egen hukommelse |
| Refleksion | Emuleres kun for `GetProgramVariable` / `SendCustomEvent` | Som standard slået fra. Aktivér med `enableReflection` på `CCKWasmProjectDescriptor` |
| `Span<T>` / `ReadOnlySpan<T>` | Understøttes ikke | Fuldt understøttet. Netværksbeskeder og filindhold modtages som spans |

Som tommelfingerregel virker den almindelige C#-udgave af koden sandsynligvis i WASM, hvis du støder på en begrænsning i UdonSharp. Det omvendte gælder sjældnere.

## Attributter [#attributes]

| UdonSharp-attribut | Tilsvarende i CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Ingen pendant. Send selv netværksbeskeder |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Ikke relevant |
| `[FieldChangeCallback("PropertyName")]` | Indkapsl selv feltet i en egenskab, og lad skrivemetoden udføre de ekstra handlinger |
| `[RecursiveMethod]` | Unødvendig, da WASM understøtter almindelig rekursion |
| `[SerializeField]` | Virker som i Unity. Det private felt vises i Inspector, og værdien når frem til scriptet |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Understøttes, men fjernes fra WASM-modulet, medmindre `UNITY_EDITOR_ATTRIBUTES` tilføjes som præprocessorsymbol i projektet. Se [Tilgængelige attributter](api/available-attributes.md). |
| `[ExternallyVisible]` | Påkrævet på alle metoder, som spillet kalder ved navn, dvs. fra faste hændelseslyttere i UnityEvent (Button.onClick osv.) og Method Call-handlinger i `CVRInteractable`. Metoden skal være offentlig og tage enten intet argument eller ét argument af typen `int`, `float`, `string`, `bool` eller `Object`. Uden attributten har kaldet ingen virkning og giver ingen fejl. Animationshændelser kan ikke kalde scripts direkte, fordi spillet fjerner alle animationshændelser på nær dem på en kort, indbygget liste. Giv hændelsen funktionsnavnet `CustomTrigger`, og anbring en `CVRInteractable` på samme objekt som Animator med en On Custom Trigger-handling, der udfører en Method Call. Spillet finder livscyklushændelser (`Start`, `Update`, ...) og spilhændelser (`OnPlayerJoined`, `OnPlayerLeft`, ...) ud fra navnene, uden at de kræver attributten. Se [Kald af scripts fra Unity-hændelser](unity-events-rewiring.md#externallyvisible-is-required). |

## Typiske mønstre ved portering [#common-porting-patterns]

### Tæller med manuel synkronisering [#manual-sync-counter]

I Udon ser koden sådan ud.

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

I CVR styrer én spiller, nemlig den med lavest netværks-id.

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

[Eksemplet med en synkroniseret tæller](examples/06-networked-counter.md) gennemgår mønsteret med en styrende spiller trin for trin.

### Pointtavle med spillerliste [#player-list-scoreboard]

I Udon ser koden sådan ud.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

I CVR ser koden sådan ud.

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` virker i verdener, props og avatarer. Hvis scriptet gemmer en spillerliste, kan spilhændelserne `OnPlayerJoined` / `OnPlayerLeft` holde den ajour uden løbende opslag.

### Stationer og stole [#station--chair]

Udon har indbyggede stationer (`VRCStation`). Brug i CVR de særlige komponenter til stole og sæder (`CVRSeat` fra CCK), og knyt dem til en `WasmBehaviour` via UnityEvents. Sædekomponenten håndterer, at spilleren sætter sig, mens WASM-scriptet kun lytter efter den relevante UnityEvent.

## Udon-funktioner, der kræver tilpasning [#things-that-dont-port-cleanly]

| Funktion i Udon | Mulighed i CVR |
| --- | --- |
| Udglatning ved synkronisering i Udon | `[UdonSynced(UdonSyncMode.Linear)]` og `Smooth` interpolerer synkroniserede flydende kommatal. CVR har ingen tilsvarende funktion, så scriptet skal selv interpolere ud fra tiden på den lokale klient og den modtagne tilstand. |
| VRChats interaktionssystem (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR bruger CCK-komponenterne `CVRPointer` / `CVRInteractable`, som tilknyttes via faste hændelseslyttere i UnityEvents. |
| Stationer | Ingen indbygget funktion i CVR. Brug sædekomponenterne fra CCK. |
| VRChats særskilte Quest-kompatibilitet | Den samme udgave af WASM-scriptet leveres på alle platforme uden platformspecifikke varianter. |
| Indlæsning fra en URL | CVR har endnu intet HTTP-API til scripts, kun flagene for verdenstilladelserne. Tilpas foreløbig scriptet, så det bruger indhold, der er pakket sammen med verdenen, i stedet for at hente det. |
| `OnPlayerHeldItemPickupDrop` | Ingen pendant. |

## CVR-funktioner uden en pendant i Udon [#things-cvr-has-that-udon-doesnt]

| Funktion | Anvendelse |
| --- | --- |
| `FileStorage` | Vedvarende gemmedata for hver verden. |
| Bred understøttelse af C# | Generiske typer og metoder, LINQ, async og fuld understøttelse af try/catch. |
| Hændelser efter bestemte opdateringsfaser | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, som kører efter alle Unitys og CVR's systemer. |
| `BufferWriter` / `BufferReader` | Kompakt binær pakning af netværksbeskeder. |
| `WorldPermissions`-API'et | Funktioner, som spilleren godkender for hver verden, nemlig adgang til faktiske bruger-id'er, fillager og dets lagerkvote. |
| `CVRInput` med skriveadgang (kun verdensscripts) | Styr den lokale spillers input fra kode. |
| Ét scriptmodul pr. indholdselement (frem for pr. komponent) | Scriptkomponenterne i en verden deler tilstand direkte uden et særskilt program pr. komponent. |
| Værdier fra Inspector indlejres under build | Feltværdier fra Inspector når scriptet uden refleksion. |

## Automatisk og manuel portering [#is-a-translation-layer-feasible]

En direkte automatisk oversættelse af kode fra UdonSharp til WASM er upraktisk, fordi de to kørselsmiljøer fungerer grundlæggende forskelligt. WASM har ingen direkte pendant til Udons ejerskab pr. GameObject. Den rette løsning afhænger af, om én spiller med lavest netværks-id skal styre, om styringen skal ligge hos spilleren, der spawnede proppen, eller om den skal fordeles mellem klienterne. For hvert felt med `[UdonSynced]` skal der træffes valg, som et oversættelsesværktøj ikke kan udlede af koden (hvor ofte der sendes til alle, om der sendes delopdateringer eller øjebliksbilleder, og hvordan spillere, der kommer senere, håndteres). Udon har desuden slået generiske typer og metoder, LINQ og try/catch fra, så kode til Udon aldrig bruger dem. Det kan derfor give problemer at portere kode den anden vej.

Manuel portering er til gengæld praktisk med denne side som opslagsværk og eksemplerne ved siden af. [Eksemplerne](/wasm/examples/) viser mønstre, som du vil kunne genkende fra Udon (kliktæller, turbaserede spil, fælles tilstand over netværket og fillager). [Scriptvalidatoren](validator.mdx) gør opmærksom på de hyppigste fejl ved portering fra UdonSharp, herunder adgang til egenskaber (`player.displayName` frem for `player.GetUsername()`), kald til ejerskabsfunktioner og brug af typer uden bindinger.

## Relaterede sider [#related]

[Arkitektur](architecture.md) beskriver opbygningen af WASM-kørselsmiljøet, og [Tilladelser](permissions.md) gennemgår, hvad scripts i verdener, props og avatarer må kalde og tilgå. [Hændelser](events.md) indeholder det fulde hændelseskatalog med signaturer, og [Netværk](networking.md) beskriver afsendelse og modtagelse af beskeder. Under [Eksempler](/wasm/examples/) findes løsninger til almindelige spilmekanikker, som er klar til at blive afprøvet, og [API'er uden bindinger](api/not-exposed.md) viser, hvad sandboxen i CVR blokerer.
