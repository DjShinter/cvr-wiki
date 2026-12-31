---
title: Netwerkcommunicatie
description: Berichten in bytes uitwisselen tussen kopieën van wereld-, prop- en avatarscripts op andere clients, ontvangers, verzending met en zonder aflevergarantie, netwerkbudgetten, beheer van de gedeelde toestand, spelers die later aansluiten en controle van ontvangen berichten.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "435f8db0950c"
---

Elke speler in een instantie voert een eigen kopie van het script uit. Wijzigingen door een script worden niet automatisch gedeeld. Met `Networking.SendMessage` verstuurt een lokale kopie bytes naar hetzelfde script op andere clients. Via `Networking.OnReceiveMessage` ontvangt de lokale kopie de berichten van anderen. Het script bepaalt welke gegevens worden verstuurd, wie welk deel van de toestand beheert en hoe spelers die later aansluiten de actuele toestand ontvangen. Deze API werkt op dezelfde manier in werelden, props en avatars en vereist geen rechten. Voor avatars geldt een beperking, beschreven onder [Avatarscripts](#avatar-scripts).

## API [#the-api]

In het spel zijn de API-elementen statisch gedefinieerd in `CVR.Networking`. Ook `SendType` staat in de naamruimte `CVR`. In de versie van de API waartegen Unity de scripts in de CCK compileert, staan beide in `WasmScripting`. Plaats daarom `using CVR;` en `using WasmScripting;` bovenaan een netwerkscript en vermeld geen van beide naamruimten bij de aanroepen zelf.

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

| API-element | Functie |
| --- | --- |
| `SendMessage` | Plaatst de bytes voor de andere kopieën in de wachtrij. De overload met `BufferWriter` verstuurt wat tot dan toe is geschreven. De functie geeft geen waarde terug en leidt bij een verworpen bericht nooit tot een uitzondering. |
| `OnReceiveMessage` | Wordt één keer per ontvangen bericht aangeroepen, met de speler die het bericht heeft verstuurd. |
| `WillMessageBeDropped(size)` | Geeft `true` terug als een bericht van `size` bytes te groot is of de wachtrij op dat moment zou overlopen. |
| `NetworkCloggedPercentage()` | Het verbruikte deel van het burstbudget, van 0 tot 1. |
| `Ping` | De ping van de client naar de spelserver in milliseconden. |
| `GetServerStartTime()` | Geeft in de huidige build 0 terug. |
| `GetServerUptime()` | Geeft in de huidige build de huidige Unix-tijd in milliseconden volgens de eigen klok van elke speler terug. De spelers hebben hiermee dus geen gemeenschappelijke klok. |
| `GetInstanceOwner()` | Heeft in de huidige build een voorlopige implementatie die een object zonder bijbehorende speler teruggeeft. Zie [Beheer van de gedeelde toestand](#authority-patterns). |

Gebruik [BufferWriter en BufferReader](api/buffer-reader-writer.md) om payloads samen te stellen en uit te lezen. `BufferWriter.Position` geeft het aantal geschreven bytes aan. `Length` geeft de grootte van de onderliggende buffer aan, die meestal groter is. Gebruik daarom `Position` om de berichtgrootte te bepalen.

## Verzending en ontvangst [#sending-and-receiving]

Registreer de afhandelingsfunctie in `Start`, meld die af in `OnDestroy` en begin elk bericht met een tag van één byte om de ontvanger aan te geven wat er volgt.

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

`OnReceiveMessage` vormt één kanaal voor alle scripts van de content. Elke scriptinstantie in een wereld die zich hiervoor registreert, ontvangt alle berichten voor die wereld. Ook daarom is de tag aan het begin van het bericht van belang. Elke prop of avatar heeft een eigen kanaal, los van dat van de wereld.

De span `message` is alleen geldig zolang de afhandelingsfunctie draait, omdat het spel na afloop het onderliggende geheugen vrijgeeft. Lees de benodigde gegevens direct uit of bewaar een kopie met `message.ToArray()`. Als de afhandelingsfunctie een uitzondering veroorzaakt, vangt het spel die op en legt die vast in het logbestand. De overige afhandelingsfuncties voor dat bericht worden overgeslagen. Een bericht van een speler die nog onbekend is op de ontvangende client wordt verworpen voordat het script het ontvangt.

## Ontvangers van een bericht [#who-receives-a-message]

Een bericht gaat naar dezelfde content op de andere clients in de instantie. Bij een wereld is dat het wereldscript en bij een prop zijn het de kopieën van die ene gespawnde prop. Twee afzonderlijke exemplaren van dezelfde prop ontvangen elkaars berichten niet.

| `playerIds` | Ontvangers |
| --- | --- |
| `null` of een lege array | Alle andere spelers in de instantie die de content hebben geladen en het script uitvoeren. |
| Netwerk-ID's uit `Player.GetNetworkId()` | Alleen die spelers. Het spel verwijdert eerst het ID van de afzender en de ID's van spelers buiten de instantie. Als er geen ID overblijft, wordt het bericht verworpen. Bij meer dan 28 ID's verstuurt het spel meerdere kopieën van het bericht, die elk meetellen voor het netwerkbudget. |

Als het contentfilter Scripts op een client een prop- of avatarscript heeft verwijderd, ontbreekt de kopie waaraan het spel het bericht kan afleveren. Die client ontvangt dus niets (zie [Uitvoering van scripts per client](runtime-lifecycle.md#who-runs-your-code)). Zorg dat de prop of avatar er ook zonder script goed genoeg uitziet en bruikbaar blijft.

De lokale kopie ontvangt het bericht alleen als de aanroep `loopback: true` meegeeft. In dat geval roept `SendMessage` de afhandelingsfunctie meteen aan met `LocalPlayer.PlayerObject` als afzender, zelfs als het bericht voor alle anderen wordt verworpen.

## Aflevergarantie [#reliable-or-unreliable]

| `SendType` | Aflevering in de huidige build |
| --- | --- |
| `Reliable` | Verzending met de aflevergarantie van het spel. Gebruik dit voor gebeurtenissen en toestanden die moeten aankomen, zoals het indrukken van een knop, de uitslag van een ronde of de huidige toestand voor een speler die aansluit. |
| `Unreliable` | Verzending zonder aflevergarantie, waarbij een bericht verloren kan gaan. Gebruik dit voor frequente updates waarbij de volgende update de vorige vervangt, zoals een positie die meerdere keren per seconde wordt verstuurd. |
| `UnreliableSequenced` | Werkt bij verzending precies zoals `Unreliable`. Het spel bewaakt de volgorde niet. |

Als de volgorde bij verzending zonder aflevergarantie van belang is, voorzie elk bericht dan van een volgnummer en negeer berichten die ouder zijn dan het laatst verwerkte bericht.

## Limieten voor berichtgrootte en verzendsnelheid [#size-and-rate-limits]

Elk geladen exemplaar van de content heeft een eigen budget, dus de wereld, elke gespawnde prop en elke avatar afzonderlijk.

| Limiet | Waarde | Gevolg van overschrijding |
| --- | --- | --- |
| Berichtgrootte | 8113 bytes aan payload | Het spel verwerpt het bericht bij de aanroep van `SendMessage`, zonder foutmelding of logregel. |
| Doorlopende verzendsnelheid | 8 KB per seconde | Berichten blijven in de wachtrij staan tot er weer ruimte beschikbaar is. |
| Burstbudget | 32 KB | De verzending ligt stil tot het budget weer is aangevuld. |
| Wachtrij | 256 KB | Het spel verwerpt nieuwe berichten bij de aanroep van `SendMessage` zonder melding. |

Berichten in de wachtrij behouden hun volgorde. Een opeenhoping van frequente updates vertraagt dus ook een later toegevoegd bericht met aflevergarantie. Met `WillMessageBeDropped(size)` zijn overschrijdingen van de limieten in de eerste en laatste rij vooraf te controleren, maar het burstbudget blijft buiten beschouwing. Houd daarvoor `NetworkCloggedPercentage()` in de gaten en sla niet-essentiële updates over zolang die waarde hoog is. Het spel leegt de wachtrij ook bij het verbreken van de verbinding en bij het ontladen van de content.

Houd frequente berichten klein en verstuur ze zonder aflevergarantie. Verstuur de toestand bij wijzigingen in plaats van in elk frame. Verdeel gegevens van meer dan ongeveer 8 KB over genummerde delen die de ontvanger weer samenvoegt.

## Berichtbundeling en verzending [#batching-and-flushing]

`SendMessage` plaatst een bericht alleen in de wachtrij. Eenmaal per netwerktick (40 keer per seconde, tenzij de instantie een andere frequentie gebruikt) verstuurt het spel de berichten uit de wachtrij. Opeenvolgende berichten met dezelfde aflevergarantie en dezelfde ontvangers komen samen in bundels van maximaal ongeveer 8 KB. Elk bericht kost 4 bytes extra en elke bundel 11 bytes extra, die meetellen voor het budget.

Elke bundel is bestemd voor dezelfde content op de andere clients, die het spel herkent aan de naam van het hoofdobject. Bij werelden en props is die naam op elke client gelijk, waardoor de kopieën elkaar bereiken.

### Avatarscripts [#avatar-scripts]

In de huidige build bereiken avatarkopieën elkaar op deze manier niet. Een avatar bevindt zich onder het spelerobject van de speler die de avatar draagt. Andere clients gebruiken het gebruikers-ID van die speler als naam van dat object. Op de eigen client van de speler heet het object `_PLAYERLOCAL`, waardoor de lokale avatarkopie een ander adres krijgt dan alle andere kopieën. Berichten vanuit de lokale avatar bereiken de andere kopieën nooit en berichten voor de lokale kopie komen nooit aan. De kopieën op de clients van twee andere spelers hebben wel hetzelfde adres en kunnen elkaar bereiken.

Elke client geeft het eigen spelerobject diezelfde naam. Berichten vanuit de lokale avatarkopie komen daardoor op elke andere client terecht bij de avatar die de betreffende speler zelf draagt, als die scripts heeft. Dat gebeurt ook met een andere avatar. Een avatarscript dat zich registreert voor `OnReceiveMessage` kan dus berichten van andermans avatars ontvangen. Begin elk avatarbericht met een tag die uitsluitend voor die avatar wordt gebruikt, controleer de lengte en negeer onbekende berichten. Plaats avatarlogica die netwerkcommunicatie vereist in een prop die door de avatar wordt gespawnd, zoals in het voorbeeld [Schakelaar voor accessoires](/wasm/examples/avatar/accessory-toggle/).

## Beheer van de gedeelde toestand [#authority-patterns]

Een gedeelde toestand is het eenvoudigst te beheren als één speler de toestand bepaalt en alle anderen die alleen uitlezen. In een wereld ligt de eigenaar van de instantie voor de hand, maar `Networking.GetInstanceOwner()` geeft in de huidige build een object zonder bijbehorende speler terug. Daardoor is `GetInstanceOwner() == LocalPlayer.PlayerObject` op elke client onwaar. Ook `OnInstanceOwnerChange` biedt geen uitkomst. Die gebeurtenis treedt pas op bij een wisseling van eigenaar en een script kan vóór die wisseling niet achterhalen wie de eigenaar is.

Laat elke client zelfstandig dezelfde speler aanwijzen. De lijst uit `Player.GetAllPlayers()` bevat alle andere spelers en de lokale speler. Omdat de server de netwerk-ID's toewijst, zijn die op elke client gelijk. Door de speler met het laagste netwerk-ID te kiezen, komen alle clients zonder onderling berichtenverkeer tot dezelfde keuze.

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

Controleer vóór iedere wijziging `IsAuthority()` en accepteer bij ontvangst alleen een toestand als `sender == GetAuthority()`. Tijdens `OnPlayerLeft` kan de vertrekkende speler nog in de spelerslijst staan. Geef die daarom mee als `ignore`. Als deze speler de toestand bepaalde, slaagt de controle direct bij de speler met het op één na laagste ID. Die verstuurt de lokaal bekende toestand zodat alle clients dezelfde toestand behouden. De volgorde van `GetAllPlayers()` verschilt per client. Gebruik dus geen lijstposities om spelers over teams te verdelen of de beurtvolgorde te bepalen, maar sorteer of vergelijk op netwerk-ID.

| Content | Speler die de toestand bepaalt | Controle |
| --- | --- | --- |
| Wereld | De speler met het laagste netwerk-ID | De bovenstaande hulpfuncties. |
| Prop | De speler die de prop heeft gespawnd | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` op de client van die speler. Vergelijk bij ontvangst `sender` met `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | De speler die de avatar draagt, met de hierboven beschreven beperking | `WasmUtils.GetOwnerContext()` geeft in de huidige build `None` terug voor avatars. Vergelijk daarom `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject`. |

Voor sommige toestanden zijn twee andere aanpakken geschikter. Als elke speler alleen de eigen gegevens wijzigt, bijvoorbeeld de eigen score of zitplaats, hoeft één speler de toestand niet te bepalen. Elke speler verstuurt de eigen waarde en de ontvangers accepteren wijzigingen alleen van de speler op wie die betrekking hebben. Bij afzonderlijke acties (bijvoorbeeld een punt toevoegen) kan het script de acties met aflevergarantie versturen naar de speler die de toestand bepaalt. Die past de acties toe in volgorde van ontvangst en stuurt het resultaat terug. Het voorbeeld onderaan de pagina gebruikt deze aanpak.

## Spelers die later aansluiten [#late-joiners]

Eerdere berichten worden niet opnieuw verstuurd. Een client die aansluit of een propkopie die later laadt, ontvangt alleen berichten die na het laden zijn verstuurd. Het spel verwerpt berichten voor content die op een client nog niet geladen is. Bij een nieuwe speler moet dus iemand de actuele toestand versturen.

In een wereld doet de speler die de toestand bepaalt dit in `OnPlayerJoined`. Die gebeurtenis treedt op alle clients op die al in de instantie zijn wanneer iemand aansluit, zoals de bovenstaande hulpfunctie laat zien. Op de client van een nieuwe speler laadt de propkopie vaak pas kort na het aansluiten, te laat voor dat bericht. Laat de later geladen kopie daarom vanuit `Start` een verzoek sturen naar de speler die de prop heeft gespawnd. Die stuurt de afzender een antwoord. Het onderstaande propvoorbeeld past deze aanpak toe.

## Controle van ontvangen berichten [#checking-what-you-receive]

Elke speler in de instantie die de content heeft geladen, kan willekeurige bytes naar de content sturen. Controleer daarom de invoer van elk bericht.

| Controle | Reden |
| --- | --- |
| Afzender | Accepteer de gedeelde toestand alleen van de speler die de toestand bepaalt of de prop heeft gespawnd. Accepteer de eigen gegevens van een speler alleen van die speler zelf. |
| Lengte en tag | `BufferReader` veroorzaakt een `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain.") als het bericht te kort is. Controleer vóór het uitlezen `Remaining` of plaats de leesbewerkingen binnen `try`/`catch (Exception)`. |
| Elke waarde | Begrens getallen tot het gebruikte bereik en verwerp indices buiten het bereik van de arrays. Gebruik bij het aanmaken van arrays of tekenreeksen nooit een lengte uit een bericht zonder die te begrenzen. |
| Toegestane gevolgen van het bericht | Laat een bericht nooit iets toekennen waarop de afzender geen aanspraak heeft. |

## Testprocedure [#testing]

Een wereld die via Build & Test wordt geladen, draait offline. Het spel verbreekt eerst de verbinding en opent een lokale testinstantie (in de instantiegegevens staat "You are currently in a local test instance."). Andere spelers kunnen niet aansluiten en geen enkel verzonden bericht verlaat de client. Test netwerkcommunicatie daarom in de geüploade wereld.

Gebruik twee clients in dezelfde instantie, waarvan de tweede met een ander account. Leg elke verzending en ontvangst vast in het logbestand, met het netwerk-ID van de afzender (`sender.GetNetworkId()`). Test vervolgens de situaties die problemen kunnen veroorzaken bij netwerkscripts: een speler die aansluit nadat de toestand is gewijzigd, de speler die de toestand bepaalt die vertrekt, een prop die vóór aankomst van de tweede client is gespawnd en bij avatarscripts of de lokale kopie van de avatar überhaupt deelneemt.

## Voorbeelden [#examples]

Dit wereldscript houdt één gedeelde score bij. Elke speler kan de knop indrukken. De speler die de toestand bepaalt, past de wijziging toe, verstuurt de nieuwe score naar iedereen, stuurt de actuele score naar nieuwe spelers en draagt de taak bij vertrek over.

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

Met dit propscript kan de speler die de prop heeft gespawnd wisselen tussen onderliggende objecten. Alleen de kopie op de client van die speler wijzigt de toestand. Een kopie die later laadt, vraagt de actuele toestand bij die speler op.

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

De voorbeelden [Gesynchroniseerde teller](examples/06-networked-counter.md), [Beurtspel](examples/world/turn-based.md), [RPG met netwerksynchronisatie](examples/world/networked-rpg.md) en [Dobbelsteen](examples/prop/dice-roller.md) gebruiken dezelfde aanpak in uitgebreidere scripts.

## Verwante onderwerpen [#related]

[BufferWriter en BufferReader](api/buffer-reader-writer.md) beschrijft hoe payloads worden samengesteld. [Gebeurtenissen](events.md) behandelt `OnPlayerJoined` en `OnPlayerLeft`. [Handleiding voor propscripts](prop-scripting.md) beschrijft de speler die een prop heeft gespawnd en de overige kopieën van een prop. [Limieten](limits.md) geeft een overzicht van alle budgetten.
