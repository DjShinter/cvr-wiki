---
title: Netværk
description: "Bytebeskeder mellem kopier af ChilloutVR-WASM-scripts på andre klienter: pålidelig og upålidelig levering, grænser, styring og spillere, der kommer senere."
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

Hver spiller i en instans kører sin egen kopi af dit script, og ændringer i scriptet deles ikke automatisk. `Networking.SendMessage` sender byte fra din kopi til det samme script på andre spilleres klienter, og `Networking.OnReceiveMessage` giver din kopi de data, andre sender. Du bestemmer, hvilke data der sendes, hvem der ejer de enkelte dele af tilstanden, og hvordan spillere, der kommer senere, får den aktuelle tilstand. API'et fungerer på samme måde i verdener, props og avatarer og kræver ingen tilladelse. For avatarer gælder dog en begrænsning, som beskrives under [Avatarscripts](#avatar-scripts).

## API'et [#the-api]

I spillet er medlemmerne statiske på `CVR.Networking`, og `SendType` ligger også i navnerummet `CVR`. I den udgave af API'et fra CCK, som Unity kompilerer dine scripts mod, ligger begge i `WasmScripting`. Sæt derfor `using CVR;` og `using WasmScripting;` øverst i et script, der kommunikerer over netværket, og undlad altid at angive det fulde navnerum ved brug af typerne.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| Medlem | Funktion |
| --- | --- |
| `SendMessage` | Lægger beskedens byte i kø til de andre kopier. Overloaden med `BufferWriter` sender det, du har skrevet indtil videre. Kaldet returnerer ingen værdi og kaster aldrig en undtagelse, fordi en besked kasseres. |
| `OnReceiveMessage` | Kaldes én gang pr. modtaget besked med spilleren, der sendte den. |
| `WillMessageBeDropped(size)` | `true`, hvis en besked på `size` byte er for stor eller på det aktuelle tidspunkt ville overskride køens grænse. |
| `NetworkCloggedPercentage()` | Hvor stor en del af budgettet til kortvarig spidsbelastning der er brugt, fra 0 til 1. |
| `Ping` | Din ping til spilserveren i millisekunder. |
| `GetServerStartTime()` | Returnerer 0 i det nuværende klientbuild. |
| `GetServerUptime()` | Returnerer den aktuelle Unix-tid i millisekunder fra hver spillers eget ur i det nuværende klientbuild. Tiden er altså ikke fælles for spillerne. |
| `GetInstanceOwner()` | En pladsholder i det nuværende klientbuild, som returnerer et objekt, der ikke svarer til en rigtig spiller. Se [Modeller for styring](#authority-patterns). |

Pak og udpak nyttedata med [BufferWriter og BufferReader](api/buffer-reader-writer.md). `BufferWriter.Position` angiver antallet af skrevne byte, mens `Length` angiver størrelsen på den bagvedliggende buffer, som normalt er større. Brug derfor `Position` til at måle beskedens størrelse.

## Afsendelse og modtagelse [#sending-and-receiving]

Tilmeld hændelsesmetoden i `Start`, fjern tilmeldingen i `OnDestroy`, og indled hver besked med en mærkebyte, så modtageren ved, hvilke data der følger:

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` er én kanal for hele indholdet. Alle scriptkomponenter i en verden, som er tilmeldt hændelsen, får alle de beskeder, verdenen modtager. Det er endnu en grund til at bruge en mærkebyte. En prop eller avatar har sin egen kanal, adskilt fra verdenens.

Det span, der modtages som `message`, er kun gyldigt, mens hændelsesmetoden kører, fordi spillet frigiver den bagvedliggende hukommelse, når metoden returnerer. Læs de nødvendige data med det samme, eller gem en kopi med `message.ToArray()`. Hvis hændelsesmetoden kaster en undtagelse, fanger spillet den og skriver den til loggen. De øvrige hændelsesmetoder for den pågældende besked springes over. Spillet kasserer en besked fra en spiller, som klienten endnu ikke kender, før beskeden når scriptet.

## Modtagere [#who-receives-a-message]

En besked sendes til det samme indhold på de andre klienter i instansen. For en verden er det verdenens script, og for en prop er det kopierne af den ene spawnede prop. Hvis samme prop spawnes to gange, holdes de to instanser adskilt og modtager ikke hinandens beskeder.

| `playerIds` | Modtagere |
| --- | --- |
| `null` eller et tomt array | Alle andre spillere i instansen, som har indholdet indlæst og kører scriptet. |
| Netværks-id'er fra `Player.GetNetworkId()` | Kun de angivne spillere. Spillet fjerner først dit eget id og id'er for spillere, der ikke er i instansen. Hvis der ikke er nogen tilbage, kasserer det beskeden. Ved mere end 28 id'er sendes flere kopier af beskeden, og hver kopi tæller med i dit budget. |

En klient, hvor indholdsfilteret Scripts har fjernet dit avatar- eller propscript, har ingen kopi at levere beskeden til og modtager derfor intet (se [Klienter, der kører din kode](runtime-lifecycle.md#who-runs-your-code)). Byg proppen eller avataren, så den stadig ser passende ud og fungerer acceptabelt uden scriptet.

Din egen kopi får kun beskeden, hvis du angiver `loopback: true`. Med loopback kaldes din hændelsesmetode med det samme inde i `SendMessage` med `LocalPlayer.PlayerObject` som afsender. Det sker, selv hvis beskeden kasseres for alle andre.

## Pålidelig og upålidelig levering [#reliable-or-unreliable]

| `SendType` | Levering i det nuværende klientbuild |
| --- | --- |
| `Reliable` | Spillets pålidelige levering. Brug den til hændelser og tilstand, som skal nå frem, f.eks. et knaptryk, resultatet af en runde eller tilstanden til en spiller, der kommer senere. |
| `Unreliable` | Upålidelig levering, hvor en besked kan gå tabt. Brug den til hyppige opdateringer, hvor den næste erstatter den forrige, f.eks. en position, der sendes flere gange i sekundet. |
| `UnreliableSequenced` | Sendes på præcis samme måde som `Unreliable`. Spillet sørger ikke for rækkefølgen. |

Hvis rækkefølgen har betydning ved upålidelig levering, så medtag en tæller i hver besked, og ignorér data, der er ældre end dem, du allerede har.

## Størrelsesgrænser og afsendelseshastighed [#size-and-rate-limits]

Budgettet tilhører hver enkelt indlæst kopi af indholdet. Verdenen, hver spawnet prop og hver avatar har sit eget budget.

| Grænse | Værdi | Konsekvens ved overskridelse |
| --- | --- | --- |
| Beskedstørrelse | 8113 byte nyttedata | Beskeden kasseres ved kald til `SendMessage` uden fejlmeddelelse eller loglinje. |
| Afsendelseshastighed over tid | 8 KB pr. sekund | Beskederne venter i køen, til der igen er plads i budgettet. |
| Kortvarig spidsbelastning | 32 KB | Samme konsekvens. Afsendelsen sættes på pause, til der igen er plads i budgettet. |
| Kø | 256 KB | Nye beskeder kasseres ved kald til `SendMessage` uden fejlmeddelelse. |

Beskederne i køen beholder deres rækkefølge, så en ophobning af hyppige opdateringer forsinker også en pålidelig hændelse, der ligger efter dem i køen. `WillMessageBeDropped(size)` advarer på forhånd om overskridelser i den første og sidste række af tabellen, men ikke ved kortvarig spidsbelastning. Følg i det tilfælde `NetworkCloggedPercentage()`, og spring unødvendige opdateringer over, så længe værdien er høj. Spillet tømmer også køen, når forbindelsen afbrydes, eller indholdet fjernes fra hukommelsen.

Hold hyppige beskeder små, og brug upålidelig levering til dem. Send tilstanden, når den ændrer sig, frem for i hvert billede, og del alt på over ca. 8 KB op i nummererede dele, som modtageren samler igen.

## Samling og afsendelse af beskeder [#batching-and-flushing]

`SendMessage` lægger kun en besked i kø. Én gang pr. netværkstrin (40 gange i sekundet, medmindre instansen kører med en anden frekvens) sender spillet beskederne i køen. Beskeder, der ligger lige efter hinanden og har samme leveringsmåde og modtagere, samles i grupper på op til ca. 8 KB. Hver besked tilføjer 4 byte, og hver gruppe tilføjer 11 byte til den samlede størrelse. Disse byte tæller med i budgettet.

Hver gruppe beskeder adresseres til det samme indhold på de andre klienter ud fra navnet på indholdets rodobjekt. Verdener og props har samme rodobjektnavn på alle klienter, så deres kopier finder hinanden.

### Avatarscripts [#avatar-scripts]

Kopier af en avatar finder ikke hinanden på denne måde i det nuværende klientbuild. En avatar ligger under spillerobjektet for den spiller, der bruger avataren. På de andre klienter er objektet opkaldt efter spillerens bruger-id, mens spillerens egen klient kalder det `_PLAYERLOCAL`. Spillerens egen kopi af avataren får derfor en anden adresse end alle de øvrige kopier. Beskeder, som spillerens egen avatar sender, når aldrig frem til de øvrige kopier, og beskeder til spillerens egen kopi kommer aldrig frem. Kopier på klienterne hos to andre spillere, der ser avataren, har samme adresse og kan sende til hinanden.

Alle klienter giver deres eget spillerobjekt det samme navn, så beskederne fra spillerens egen kopi når alligevel frem et sted. På hver anden klient leveres de til avataren, som den pågældende spiller bruger, hvis den har scripts, også hvis det er en anden avatar. Et avatarscript, der er tilmeldt `OnReceiveMessage`, kan derfor modtage beskeder fra andre spilleres avatarer. Indled alle avatarbeskeder med et mærke, som kun din avatar bruger, kontrollér længden, og ignorér alt, du ikke genkender. Hvis din avatar har brug for logik med netværkssynkronisering, så læg den i en prop, som avataren spawner, som i eksemplet [Skift tilbehør](/wasm/examples/avatar/accessory-toggle/).

## Modeller for styring [#authority-patterns]

Den enkleste måde at håndtere fælles tilstand på er at lade én styrende spiller skrive tilstanden, mens alle andre kun læser den. I en verden ville instansejeren være det oplagte valg, men `Networking.GetInstanceOwner()` returnerer et objekt, der ikke svarer til en rigtig spiller i det nuværende klientbuild. Derfor er `GetInstanceOwner() == LocalPlayer.PlayerObject` falsk på alle klienter. `OnInstanceOwnerChange` hjælper heller ikke, fordi hændelsen kun udløses ved ejerskifte, og scriptet ikke får oplyst, hvem ejeren er inden da.

Hver klient kan selv vælge den samme styrende spiller. `Player.GetAllPlayers()` returnerer alle andre spillere samt den lokale spiller, og serveren tildeler netværks-id'erne, så de er ens på alle klienter. Vælg spilleren med det laveste netværks-id, så alle klienter når frem til samme resultat uden at sende en eneste besked:

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Kontrollér `IsAuthority()` før hver skrivning, og lad modtageren kun acceptere tilstanden, når `sender == GetAuthority()`. I `OnPlayerLeft` kan spilleren, der er ved at forlade instansen, stadig stå på spillerlisten, så angiv spilleren som `ignore`. Hvis den afgående spiller havde styringen, opfylder spilleren med det næstlaveste id straks betingelsen og sender sin aktuelle tilstand, så alle fortsat har samme tilstand. Rækkefølgen i `GetAllPlayers()` varierer mellem klienter, så tildel aldrig roller som hold eller turrækkefølge ud fra placeringen på listen. Sortér eller sammenlign i stedet efter netværks-id.

| Indhold | Valg af styrende spiller | Kontrol |
| --- | --- | --- |
| Verden | Spilleren med det laveste netværks-id | Hjælpefunktionerne ovenfor. |
| Prop | Spilleren, der spawnede proppen | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` på klienten hos spilleren, der spawnede proppen. Ved modtagelse sammenlignes `sender` med `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | Spilleren, der bruger avataren, dog med ovenstående begrænsning for avatarer | `WasmUtils.GetOwnerContext()` returnerer `None` for avatarer i det nuværende klientbuild. Sammenlign derfor `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`. |

To andre modeller passer bedre til visse typer tilstand. Når hver spiller kun skriver sin egen post (egne point eller sit eget sæde), er der ikke brug for en styrende spiller. Hver spiller sender sin egen værdi, og modtagerne accepterer kun en post fra den spiller, den tilhører. Når spillerne sender enkelthandlinger (f.eks. »tilføj et point«), så send dem med pålidelig levering til den styrende spiller, lad denne spiller udføre dem i den rækkefølge, de modtages, og sende resultatet tilbage. Det gør eksemplet sidst på siden.

## Spillere, der kommer senere [#late-joiners]

Ingen tidligere beskeder sendes igen. En klient, der kommer ind i instansen, eller en kopi af en prop, der indlæses senere, får kun de beskeder, som sendes efter indlæsningen. Beskeder til indhold, klienten endnu ikke har indlæst, kasseres. Derfor skal nogen sende den aktuelle tilstand, når en ny spiller kommer til.

I en verden gør den styrende spiller det i `OnPlayerJoined`, som kører på alle klienter, der allerede er i instansen, når en ny spiller kommer til, som vist i hjælpefunktionen ovenfor. På den nye spillers klient indlæses kopien af en prop ofte lidt efter, at spilleren er kommet ind, og går derfor glip af beskeden. Lad i stedet den nye kopi selv anmode om tilstanden. Send en anmodning fra `Start` til spilleren, der spawnede proppen, og lad denne spiller svare afsenderen. Eksemplet med en prop nedenfor viser det.

## Kontrol af modtagne data [#checking-what-you-receive]

Alle i instansen, som har indholdet indlæst, kan sende vilkårlige byte til det. Kontrollér derfor alle beskeder som input til dit script.

| Kontrol | Begrundelse |
| --- | --- |
| Afsenderen | Acceptér kun fælles tilstand fra den styrende spiller eller spilleren, der spawnede proppen, og en spillers egen post fra den pågældende spiller. |
| Længden og mærket | `BufferReader` kaster `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain."), når en besked er kortere end forventet. Kontrollér `Remaining` før læsning, eller omslut læsekald med `try`/`catch (Exception)`. |
| Hver enkelt værdi | Begræns tal til det interval, du bruger, og afvis indekser uden for dine arrays. Allokér ikke arrays eller strenge ud fra et antal angivet i beskeden uden at sætte en grænse. |
| Hvad beskeden må gøre | Lad aldrig en besked give adgang til noget, som du ellers ikke ville give afsenderen adgang til. |

## Test [#testing]

En verden, der køres med Build & Test, kører offline. Spillet afbryder din forbindelse inden indlæsningen og placerer dig i en lokal testinstans (i instansens oplysninger står der "You are currently in a local test instance."). Andre spillere kan derfor ikke komme ind, og ingen af de beskeder, du sender, forlader din klient. Test i stedet netværket i den uploadede verden.

Brug to klienter i samme instans med en anden konto på den anden klient. Skriv hver afsendelse og modtagelse til loggen sammen med afsenderens netværks-id (`sender.GetNetworkId()`). Test derefter de situationer, der kan give fejl i netværkssynkroniserede scripts. En spiller kommer til, efter at tilstanden er ændret, den styrende spiller forlader instansen, en prop er spawnet før den anden klient kom ind, og for avatarscripts, om kopien hos spilleren, der bruger avataren, overhovedet deltager i kommunikationen.

## Eksempler [#examples]

Dette verdensscript vedligeholder ét fælles pointtal. Alle spillere kan trykke på knappen. Den styrende spiller udfører ændringen, sender det nye pointtal til alle, giver nye spillere den aktuelle tilstand og overdrager styringen, når spilleren forlader instansen.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

Dette propscript lader spilleren, der spawnede proppen, skifte mellem underobjekter. Kun denne spillers kopi ændrer tilstanden, og en kopi, der indlæses senere, anmoder spilleren om tilstanden.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

Eksemplerne [Netværkssynkroniseret tæller](examples/06-networked-counter.md), [Turbaseret spil](examples/world/turn-based.md), [Rollespil over netværket](examples/world/networked-rpg.md) og [Terningekast](examples/prop/dice-roller.md) bruger de samme modeller i større scripts.

## Relaterede sider [#related]

[BufferWriter og BufferReader](api/buffer-reader-writer.md) gennemgår pakning af data. [Hændelser](events.md) beskriver `OnPlayerJoined` og `OnPlayerLeft`, [Scriptudvikling til props](prop-scripting.md) beskriver spilleren, der spawnede proppen, og proppens øvrige kopier, og [Grænser](limits.md) samler alle budgetterne.
