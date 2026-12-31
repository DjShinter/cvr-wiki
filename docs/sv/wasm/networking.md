---
title: Nätverk
description: "Byte mellan WASM-skriptkopior i ChilloutVR på andra klienter: tillförlitlig och otillförlitlig leverans, gränser, skrivrätt och senare anslutande spelare."
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

Varje spelare i en instans kör en egen kopia av skriptet, och inget som ett skript ändrar delas automatiskt med de övriga. `Networking.SendMessage` skickar byte från den egna kopian till samma skript på andra spelares klienter, och via `Networking.OnReceiveMessage` tar kopian emot det som de andra skickar. Skriptet avgör vad som ska skickas, vem som får ändra respektive del av tillståndet och hur spelare som ansluter senare får det aktuella tillståndet. Nätverkskommunikationen fungerar på samma sätt i världar, props och avatarer och kräver ingen behörighet, med en begränsning för avatarer som beskrivs i [Avatarskript](#avatar-scripts).

## API [#the-api]

I spelet är medlemmarna statiska på `CVR.Networking` och även `SendType` finns i namnrymden `CVR`. I den kopia av API:t som följer med CCK och som Unity kompilerar skripten mot ligger båda i `WasmScripting`. Lägg därför `using CVR;` och `using WasmScripting;` överst i nätverksskript och undvik att kvalificera namnen med någon av namnrymderna.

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
| `SendMessage` | Lägger meddelandets byte i kön för övriga kopior. Överlagringen med `BufferWriter` skickar det som hittills skrivits till bufferten. Metoden saknar returvärde och kastar aldrig något undantag när ett meddelande kasseras. |
| `OnReceiveMessage` | Anropas en gång per mottaget meddelande med spelaren som skickade det. |
| `WillMessageBeDropped(size)` | `true` om ett meddelande på `size` byte är för stort eller för tillfället skulle få kön att överskrida sin storleksgräns. |
| `NetworkCloggedPercentage()` | Hur stor andel av utrymmet för en sändningstopp som förbrukats, från 0 till 1. |
| `Ping` | Den lokala spelarens ping till spelservern i millisekunder. |
| `GetServerStartTime()` | Returnerar 0 i den aktuella spelbuilden. |
| `GetServerUptime()` | Returnerar i den aktuella spelbuilden Unix-tiden i millisekunder enligt respektive spelares egen klocka. Tiden är alltså inte gemensam. |
| `GetInstanceOwner()` | Platshållare i den aktuella spelbuilden som returnerar ett objekt som inte motsvarar en verklig spelare. Se [Mönster för skrivrätt](#authority-patterns). |

Meddelandedata packas och läses med [BufferWriter och BufferReader](api/buffer-reader-writer.md). `BufferWriter.Position` anger antalet skrivna byte medan `Length` anger storleken på den underliggande bufferten, som vanligtvis är större. Meddelandets storlek bör därför mätas med `Position`.

## Sändning och mottagning [#sending-and-receiving]

Prenumerera i `Start`, avsluta prenumerationen i `OnDestroy` och inled varje meddelande med en byte som anger meddelandetypen, så att mottagaren vet vad som följer:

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

`OnReceiveMessage` är en kanal för hela innehållet. Varje skriptkomponent i en värld som prenumererar på händelsen får alla meddelanden som världen tar emot. Det är ytterligare ett skäl till att ange meddelandetypen i den första byten. Varje prop eller avatar har en egen kanal, skild från världens kanal.

Det minnesområde som `message` refererar till är bara giltigt medan händelsehanteraren körs, eftersom det underliggande minnet frigörs när hanteraren returnerar. Läs uppgifterna direkt eller spara en kopia med `message.ToArray()`. Om hanteraren kastar ett undantag fångas och loggas det, och eventuella övriga hanterare för samma meddelande hoppas över. Meddelanden från spelare som mottagarklienten ännu inte känner till kasseras innan de når skriptet.

## Meddelandets mottagare [#who-receives-a-message]

Ett meddelande går till samma innehåll på de övriga klienterna i instansen. För en värld gäller det världens skript, för en prop gäller det kopiorna av just den spawnade propen. Två exemplar av samma prop som spawnats var för sig är separata och får inte varandras meddelanden.

| `playerIds` | Mottagare |
| --- | --- |
| `null` eller en tom array | Alla övriga spelare i instansen som har läst in innehållet och kör dess skript. |
| Nätverks-ID:n från `Player.GetNetworkId()` | Bara de angivna spelarna. Avsändarens eget ID och ID:n för spelare som inte finns i instansen tas först bort. Om inget ID återstår kasseras meddelandet. Vid fler än 28 ID:n skickas flera kopior av meddelandet och varje kopia belastar avsändarens budget. |

En klient där innehållsfiltret Scripts tagit bort avatarens eller propens skript saknar en kopia som kan ta emot meddelanden och får därför inga (se [Klienter som kör skripten](runtime-lifecycle.md#who-runs-your-code)). Utforma propen eller avataren så att utseendet och funktionen fortfarande är acceptabla utan skriptet.

Den egna kopian får bara meddelandet om anropet anger `loopback: true`. Återsändningen till den egna klienten anropar händelsehanteraren direkt inifrån `SendMessage` med `LocalPlayer.PlayerObject` som avsändare, även om meddelandet kasseras för alla andra.

## Tillförlitlig och otillförlitlig leverans [#reliable-or-unreliable]

| `SendType` | Leverans i den aktuella spelbuilden |
| --- | --- |
| `Reliable` | Spelets tillförlitliga leverans. Använd den för händelser och tillstånd som måste komma fram, som knapptryckningar, omgångsresultat och det aktuella tillståndet för en ny spelare. |
| `Unreliable` | Otillförlitlig leverans där meddelanden kan gå förlorade. Använd den för täta uppdateringar där nästa uppdatering ersätter den förra, exempelvis en position som skickas flera gånger per sekund. |
| `UnreliableSequenced` | Skickas på exakt samma sätt som `Unreliable`, utan automatisk sekvensering. |

Om ordningen spelar roll vid otillförlitlig leverans behöver skriptet lägga till ett sekvensnummer i varje meddelande och ignorera meddelanden som är äldre än de uppgifter som redan tagits emot.

## Storleks- och sändningsgränser [#size-and-rate-limits]

Budgeten gäller per inläst kopia av innehåll, så världen, varje spawnad prop och varje avatar har en egen budget.

| Gräns | Värde | Vid överskridande |
| --- | --- | --- |
| Meddelandestorlek | 8113 byte meddelandedata | Meddelandet kasseras vid anrop till `SendMessage` utan felmeddelande eller loggrad. |
| Sändningstakt över tid | 8 KB per sekund | Meddelandena väntar i kön tills det finns sändningsutrymme igen. |
| Sändningstopp | 32 KB | Samma beteende. Sändningen pausas tills sändningsutrymmet fylls på igen. |
| Kö | 256 KB | Nya meddelanden kasseras vid anrop till `SendMessage` utan att något rapporteras. |

Meddelanden som väntar behåller sin inbördes ordning. En kö med många täta uppdateringar fördröjer därför även en händelse med tillförlitlig leverans som ligger bakom dem i kön. Med `WillMessageBeDropped(size)` går det att kontrollera villkoren på tabellens första och sista rad i förväg, men inte gränsen för sändningstoppar. Följ i stället värdet från `NetworkCloggedPercentage()` och hoppa över uppdateringar som kan vänta så länge värdet är högt. Kön töms också när klienten kopplas från och när innehållet tas ur minnet.

Håll meddelanden som skickas ofta små och använd otillförlitlig leverans. Skicka tillstånd när det ändras i stället för i varje bildruta och dela upp allt som överstiger cirka 8 KB i numrerade delar som mottagaren kan sätta ihop igen.

## Paketering och tömning av kön [#batching-and-flushing]

`SendMessage` lägger bara meddelandet i kön. Vid varje nätverkssteg (40 gånger per sekund om instansen inte körs med en annan frekvens) skickar spelet det som köats. Meddelanden som ligger i följd med samma leveransläge och mottagare packas i meddelandepaket på upp till ungefär 8 KB. Varje meddelande medför 4 extra byte och varje paket 11 extra byte som belastar budgeten.

Varje meddelandepaket adresseras till samma innehåll på övriga klienter genom namnet på innehållets rotobjekt. Världar och props har samma rotobjektsnamn på alla klienter, så kopiorna hittar varandra.

### Avatarskript [#avatar-scripts]

Kopior av avatarer hittar inte varandra på detta sätt i den aktuella spelbuilden. En avatar ligger under spelarobjektet för den som bär avataren. På andra klienter får spelarobjektet sitt namn från bärarens användar-ID medan det på bärarens egen klient heter `_PLAYERLOCAL`. Bärarens kopia får därför en annan adress än samtliga andra kopior. Meddelanden som bärarens avatar skickar når aldrig övriga kopior, och meddelanden som adresseras till bärarens kopia kommer aldrig fram. Kopior på två betraktares klienter har däremot samma adress och kan nå varandra.

Eftersom varje klient ger sitt eget spelarobjekt samma namn kommer meddelanden från bärarens kopia ändå fram någonstans. På respektive annan klient går meddelandena till avataren som den spelaren bär, om avataren har skript, även om det är en helt annan avatar. Ett avatarskript som prenumererar på `OnReceiveMessage` kan därför få meddelanden från andra spelares avatarer. Inled varje avatarmeddelande med en byte för meddelandetypen vars värde bara den aktuella avataren använder, kontrollera längden och ignorera allt som skriptet inte känner igen. Avatarlogik som behöver synkroniseras över nätverket kan läggas i en prop som avataren spawnar, som i exemplet [Visa och dölj tillbehör](/wasm/examples/avatar/accessory-toggle/).

## Mönster för skrivrätt [#authority-patterns]

Gemensamt tillstånd är enklast att hantera när en enda spelare har skrivrätt och alla övriga bara läser tillståndet. I en värld vore instansägaren det naturliga valet, men `Networking.GetInstanceOwner()` returnerar i den aktuella spelbuilden ett objekt som inte motsvarar en verklig spelare. Därför är `GetInstanceOwner() == LocalPlayer.PlayerObject` falskt på alla klienter. Inte heller `OnInstanceOwnerChange` löser problemet, eftersom händelsen bara utlöses när ägaren byts ut och skriptet inte får veta vem ägaren är innan dess.

En fungerande lösning är att varje klient gör samma val av spelare med skrivrätt på egen hand. `Player.GetAllPlayers()` listar alla andra spelare och den lokala spelaren, och eftersom nätverks-ID:n tilldelas av servern är de desamma på alla klienter. Genom att välja spelaren med lägst nätverks-ID kommer varje klient fram till samma resultat utan att skicka ett enda meddelande:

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

Kontrollera `IsAuthority()` inför varje skrivning och godta på mottagarsidan bara tillstånd när `sender == GetAuthority()`. I `OnPlayerLeft` kan spelaren som lämnar fortfarande finnas i listan, så skicka med spelaren som `ignore`. Om den som lämnar hade skrivrätt klarar spelaren med näst lägst ID direkt kontrollen och skickar sitt aktuella tillstånd, så att alla behåller samma tillstånd. Ordningen från `GetAllPlayers()` skiljer sig mellan klienter. Använd därför aldrig listpositionen för att fördela roller som lagtillhörighet eller turordning, utan sortera eller jämför efter nätverks-ID.

| Innehåll | Spelare med skrivrätt | Kontroll |
| --- | --- | --- |
| Värld | Spelaren med lägst nätverks-ID | Hjälpmetoderna ovan. |
| Prop | Spelaren som spawnade propen | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` på klienten hos spelaren som spawnade propen. Jämför vid mottagning `sender` med `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | Spelaren som bär avataren, med hänsyn till begränsningen för avatarer ovan | `WasmUtils.GetOwnerContext()` returnerar `None` för avatarer i den aktuella spelbuilden, så jämför `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`. |

Två andra mönster passar bättre för vissa typer av tillstånd. När varje spelare bara skriver sin egen post (sin poäng eller sin plats) behövs ingen särskild spelare med skrivrätt. Varje spelare skickar sitt eget värde och mottagarna godtar en post bara från spelaren som den tillhör. När spelarna skickar enskilda åtgärder (”lägg till en poäng”) används tillförlitlig leverans till spelaren med skrivrätt, som utför åtgärderna i den ordning de kommer in och skickar tillbaka resultatet. Exemplet i slutet av sidan använder det mönstret.

## Spelare som ansluter senare [#late-joiners]

Tidigare meddelanden skickas inte igen. En klient som ansluter, eller en kopia av en prop som läses in senare, får bara meddelanden som skickas efter inläsningen. Meddelanden som kommer fram till en klient innan innehållet har lästs in kasseras. Någon behöver därför skicka det aktuella tillståndet när en ny spelare tillkommer.

I en värld skickar spelaren med skrivrätt tillståndet i `OnPlayerJoined`, som körs på alla klienter som redan finns i instansen när någon ansluter, enligt hjälpmetoden ovan. Kopian av en prop på den nya spelarens klient läses ofta in en stund efter anslutningen och hinner därför inte ta emot meddelandet. Låt i stället den sena kopian skicka en begäran från `Start` till spelaren som spawnade propen, vars skript sedan svarar avsändaren. Propexemplet nedan använder detta mönster.

## Kontroll av mottagna meddelanden [#checking-what-you-receive]

Alla i instansen som har läst in innehållet kan skicka godtyckliga byte till det. Varje meddelande måste därför behandlas som indata som behöver kontrolleras.

| Kontroll | Orsak |
| --- | --- |
| Avsändare | Godta gemensamt tillstånd bara från spelaren med skrivrätt eller spelaren som spawnade propen, och en spelares egen post bara från den spelaren. |
| Längd och den byte som anger meddelandetypen | `BufferReader` kastar `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain.") när meddelandet är kortare än förväntat. Kontrollera `Remaining` före läsning eller omge läsanropen med `try`/`catch (Exception)`. |
| Varje enskilt värde | Begränsa tal till det intervall som används och avvisa index utanför arrayernas gränser. Allokera aldrig arrayer eller strängar utifrån ett antal i meddelandet utan att sätta en övre gräns. |
| Tillåtna åtgärder | Låt aldrig ett meddelande ge avsändaren tillgång till något som avsändaren annars inte skulle få tillgång till. |

## Testning [#testing]

En värld som körs med Build & Test fungerar offline. Spelet kopplar från klienten före inläsningen och placerar spelaren i en lokal testinstans (instansinformationen visar "You are currently in a local test instance."). Ingen annan kan därför ansluta och inga skickade meddelanden lämnar klienten. Testa nätverkskommunikationen i den uppladdade världen i stället.

Använd två klienter i samma instans, med ett annat konto på den andra klienten. Logga varje sändning och mottagning med avsändarens nätverks-ID (`sender.GetNetworkId()`). Testa sedan situationerna som kan få nätverksskript att sluta fungera, exempelvis när någon ansluter efter att tillståndet ändrats, när spelaren med skrivrätt lämnar och när en prop spawnats innan den andra klienten anslöt. För avatarskript behöver det också testas om kopian på bärarens klient alls deltar i kommunikationen.

## Exempel [#examples]

Det här världsskriptet håller reda på en gemensam poäng. Alla spelare kan trycka på knappen, medan spelaren med skrivrätt ändrar poängen, skickar den nya poängen till alla, ger nya spelare den aktuella poängen och lämnar över skrivrätten när spelaren lämnar instansen.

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

Det här propskriptet låter spelaren som spawnade propen växla mellan barnobjekt. Bara kopian hos den spelaren ändrar tillståndet, och en kopia som läses in senare begär det aktuella tillståndet från samma spelare.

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

Exemplen [Nätverkssynkroniserad räknare](examples/06-networked-counter.md), [Turbaserat spel](examples/world/turn-based.md), [Nätverkssynkroniserat rollspel](examples/world/networked-rpg.md) och [Tärningskast](examples/prop/dice-roller.md) använder samma mönster i större skript.

## Vidare läsning [#related]

[BufferWriter och BufferReader](api/buffer-reader-writer.md) beskriver hur data packas, [Händelser](events.md) tar upp `OnPlayerJoined` och `OnPlayerLeft`, [Guide till propskript](prop-scripting.md) beskriver spelaren som spawnade propen och övriga kopior av den, och [Begränsningar](limits.md) samlar alla budgetar på ett ställe.
