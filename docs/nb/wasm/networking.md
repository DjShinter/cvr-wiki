---
title: Nettverk
description: Sending av meldinger i form av byte mellom kopier av verdensskript, propskript og avatarskript på andre spilleres klienter, med mottakere, pålitelig og upålitelig levering, størrelses- og hastighetsgrenser, styringsrett, spillere som blir med senere, og kontroll av mottatte data.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "435f8db0950c"
---

Hver spiller i en instans kjører sin egen kopi av skriptet ditt, og endringer fra skriptet synkroniseres ikke automatisk. `Networking.SendMessage` sender byte fra den lokale kopien til det samme skriptet på andre spilleres klienter, og `Networking.OnReceiveMessage` gir den lokale kopien meldingene de sender. Du bestemmer hva skriptene sender, hvilke spillere som styrer hvilke deler av tilstanden, og hvordan spillere som blir med senere, får gjeldende tilstand. Nettverksfunksjonene virker på samme måte i verdener, propper og avatarer, uten krav om tillatelse. For avatarer gjelder en begrensning som er beskrevet under [Avatarskript](#avatar-scripts).

## API-et [#the-api]

I spillet er medlemmene statiske på `CVR.Networking`, og `SendType` ligger også i navnerommet `CVR`. I CCKs kopi av API-et, som Unity kompilerer skriptene mot, ligger begge i `WasmScripting`. Legg derfor `using CVR;` og `using WasmScripting;` øverst i skript som bruker nettverk, og unngå å angi navnerommene eksplisitt ved bruk av typene.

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

| Medlem | Virkemåte |
| --- | --- |
| `SendMessage` | Legger bytene i kø for sending til de andre kopiene. Den overlastede varianten med `BufferWriter` sender det du har skrevet så langt. Metoden har ingen returverdi og kaster aldri unntak når en melding forkastes. |
| `OnReceiveMessage` | Kalles én gang per mottatt melding, med spilleren som sendte den. |
| `WillMessageBeDropped(size)` | Gir `true` hvis en melding på `size` byte er for stor eller ville fått køen til å overskride grensen akkurat nå. |
| `NetworkCloggedPercentage()` | Hvor mye av budsjettet for sendetopper som er brukt, fra 0 til 1. |
| `Ping` | Den lokale spillerens ping til spillserveren i millisekunder. |
| `GetServerStartTime()` | Returnerer 0 i gjeldende spillbuild. |
| `GetServerUptime()` | Returnerer gjeldende Unix-tid i millisekunder fra hver spillers egen klokke i gjeldende spillbuild. Klokken er dermed ikke felles for spillerne. |
| `GetInstanceOwner()` | En plassholder i gjeldende spillbuild. Returnerer et objekt som ikke svarer til en faktisk spiller. Se [Mønstre for styringsrett](#authority-patterns). |

Bruk [BufferWriter og BufferReader](api/buffer-reader-writer.md) til å pakke meldingsinnholdet og lese det ut igjen. `BufferWriter.Position` gir antallet byte som er skrevet, mens `Length` gir størrelsen på den underliggende bufferen, som vanligvis er større. Bruk derfor `Position` til å måle meldingens størrelse.

## Sending og mottak [#sending-and-receiving]

Registrer hendelsesbehandleren i `Start` og fjern den i `OnDestroy`. Innled hver melding med én byte som angir meldingskoden, slik at mottakeren vet hva som følger.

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

`OnReceiveMessage` er én felles kanal for hele innholdet. Alle skriptkomponenter i en verden som registrerer en hendelsesbehandler, får alle meldingene verdenen mottar. Det er enda en grunn til å innlede meldingene med en meldingskode. En prop eller avatar har sin egen kanal, uavhengig av verdenens kanal.

Utsnittet `message` er bare gyldig mens hendelsesbehandleren kjører, fordi det underliggende minnet frigjøres når behandleren returnerer. Les det du trenger med én gang, eller behold en kopi med `message.ToArray()`. Hvis hendelsesbehandleren kaster et unntak, fanger og logger spillet unntaket og hopper over eventuelle andre hendelsesbehandlere for meldingen. Meldinger fra spillere som klienten ennå ikke kjenner til, forkastes før de når skriptet.

## Mottakere av meldinger [#who-receives-a-message]

En melding går til det samme innholdet på de andre klientene i instansen. I en verden går den til verdensskriptet, og for en prop går den til kopiene av akkurat den proppen som er satt ut. Hvis samme prop settes ut to ganger, er de to separate og mottar ikke hverandres meldinger.

| `playerIds` | Mottakere |
| --- | --- |
| `null` eller en tom tabell | Alle andre spillere i instansen som har lastet inn innholdet og kjører skriptet. |
| Nettverks-ID-er fra `Player.GetNetworkId()` | Bare disse spillerne. Spillet fjerner først avsenderens egen ID og ID-er til spillere som ikke er i instansen. Hvis ingen ID-er gjenstår, forkastes meldingen. Ved mer enn 28 ID-er sendes flere kopier av meldingen, og hver kopi belaster nettverksbudsjettet. |

Hvis innholdsfilteret Scripts på en klient har fjernet avatarskriptet eller propskriptet ditt, har klienten ingen skriptkopi å levere meldingen til og mottar ingenting (se [Hvem som kjører koden](runtime-lifecycle.md#who-runs-your-code)). Bygg proppen eller avataren slik at den fortsatt ser grei ut og fungerer tilfredsstillende uten skriptet.

Den lokale kopien får bare meldingen hvis du angir `loopback: true`. Med dette valget kalles hendelsesbehandleren umiddelbart inne i `SendMessage`, med `LocalPlayer.PlayerObject` som avsender, selv om meldingen forkastes for alle andre.

## Pålitelig og upålitelig levering [#reliable-or-unreliable]

| `SendType` | Levering i gjeldende spillbuild |
| --- | --- |
| `Reliable` | Spillets pålitelige levering. Bruk denne til hendelser og tilstand som må fram, som et knappetrykk, et runderesultat eller tilstandsopplysninger som sendes til en spiller som nettopp har blitt med. |
| `Unreliable` | Upålitelig levering. En melding kan gå tapt. Bruk denne til hyppige oppdateringer der den neste erstatter den forrige, for eksempel en posisjon som sendes flere ganger i sekundet. |
| `UnreliableSequenced` | Sendes på nøyaktig samme måte som `Unreliable`, uten automatisk kontroll av rekkefølgen. |

Hvis rekkefølgen har betydning ved upålitelig levering, legg inn et sekvensnummer i hver melding og ignorer meldinger som er eldre enn den du allerede har mottatt.

## Størrelses- og hastighetsgrenser [#size-and-rate-limits]

Hver innlastede kopi av innholdet, altså verdenen, hver prop som er satt ut, og hver avatar, har sitt eget nettverksbudsjett.

| Grense | Verdi | Ved overskridelse |
| --- | --- | --- |
| Meldingsstørrelse | 8113 byte meldingsinnhold | Meldingen forkastes når du kaller `SendMessage`, uten feilmelding eller logglinje. |
| Sendehastighet over tid | 8 KB per sekund | Meldinger venter i køen til det er plass igjen. |
| Sendetopp | 32 KB | Også her stanser sendingen til budsjettet er fylt på. |
| Kø | 256 KB | Nye meldinger forkastes uten varsel når du kaller `SendMessage`. |

Meldinger i køen beholder rekkefølgen, så en kø med mange hyppige oppdateringer forsinker også en hendelse med pålitelig levering som ligger bak dem. `WillMessageBeDropped(size)` varsler på forhånd om grensene i første og siste rad, men tar ikke hensyn til sendetopper. Følg med på `NetworkCloggedPercentage()` og hopp over unødvendige oppdateringer mens verdien er høy. Spillet tømmer også køen når klienten kobles fra eller innholdet lastes ut.

Hold meldinger som sendes ofte, små og bruk upålitelig levering. Send tilstanden når den endres framfor for hvert bilde, og del alt som er større enn omtrent 8 KB, i nummererte deler som mottakeren setter sammen igjen.

## Puljer og utsending fra køen [#batching-and-flushing]

`SendMessage` legger bare meldingen i kø. Én gang per nettverkssteg (40 ganger i sekundet med mindre instansen kjører med en annen frekvens) sender spillet det som ligger i køen. Meldinger som følger etter hverandre og har samme leveringsmåte og mottakere, samles i puljer på opptil omtrent 8 KB. Hver melding bruker 4 ekstra byte og hver pulje 11 ekstra byte, som også teller med i nettverksbudsjettet.

Hver pulje adresseres til det samme innholdet på de andre klientene, ut fra navnet på innholdets rotobjekt. Verdener og propper har samme rotobjektnavn på alle klienter, så skriptkopiene finner hverandre.

### Avatarskript [#avatar-scripts]

I gjeldende spillbuild finner ikke avatarkopiene hverandre på denne måten. Avataren ligger under spillerobjektet til spilleren som bruker den. Andre klienter navngir dette objektet etter spillerens bruker-ID, mens spillerens egen klient kaller det `_PLAYERLOCAL`. Dermed får kopien på spillerens egen klient en annen adresse enn alle de andre kopiene. Meldinger som denne avatarkopien sender, når aldri de andre kopiene, og meldinger adressert til den kommer aldri fram. Kopiene på klientene til to spillere som ser avataren, har samme adresse og kan sende til hverandre.

Alle klienter gir sitt eget spillerobjekt det samme navnet, så meldingene fra avatarkopien hos spilleren som bruker avataren, når likevel en mottaker. På hver av de andre klientene går de til avataren som den lokale spilleren bruker, hvis den avataren har skript, selv om det er en annen avatar. Et avatarskript som registrerer en hendelsesbehandler for `OnReceiveMessage`, kan derfor motta meldinger fra andre spilleres avatarer. Innled alle avatarmeldinger med en meldingskode som bare avataren din bruker, kontroller lengden og ignorer alt du ikke kjenner igjen. Hvis du trenger nettverkssynkronisert avatarlogikk, legg den i en prop som avataren setter ut, slik eksemplet [Vis og skjul tilbehør](/wasm/examples/avatar/accessory-toggle/) gjør.

## Mønstre for styringsrett [#authority-patterns]

Det enkleste er å gi én spiller styringsrett over den delte tilstanden, mens alle andre bare leser den. I en verden er instanseieren et naturlig valg, men `Networking.GetInstanceOwner()` returnerer et objekt som ikke svarer til en faktisk spiller i gjeldende spillbuild. Dermed er `GetInstanceOwner() == LocalPlayer.PlayerObject` usann på alle klienter. Heller ikke `OnInstanceOwnerChange` hjelper, fordi hendelsen bare utløses når instansen skifter eier, og fordi skriptet ikke får vite hvem eieren er før det.

En løsning er å la hver klient velge den samme spilleren til å ha styringsrett på egen hånd. `Player.GetAllPlayers()` gir en liste over alle spillere på andre klienter og den lokale spilleren. Serveren tildeler nettverks-ID-er, så disse er like på alle klienter. Ved å velge spilleren med lavest nettverks-ID kommer alle klientene fram til samme valg uten å sende en eneste melding.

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

Kontroller `IsAuthority()` før hver skriving, og godta tilstand på mottakersiden bare når `sender == GetAuthority()`. I `OnPlayerLeft` kan spilleren som forlater instansen, fortsatt stå på listen, så oppgi denne spilleren som `ignore`. Hvis spilleren hadde styringsrett, består spilleren med nest lavest ID straks kontrollen og sender tilstanden den har, slik at alle fortsatt har samme tilstand. Rekkefølgen i `GetAllPlayers()` varierer mellom klienter. Fordel derfor aldri roller som lag eller turer ut fra plassen på listen, men sorter eller sammenlign etter nettverks-ID.

| Innhold | Hvem som bør ha styringsrett | Kontroll |
| --- | --- | --- |
| Verden | Spilleren med lavest nettverks-ID | Hjelpemetodene ovenfor. |
| Prop | Spilleren som satte den ut | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` på klienten til spilleren som satte ut proppen. Ved mottak sammenlignes `sender` med `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | Spilleren som bruker avataren, med forbeholdet om avatarer ovenfor | `WasmUtils.GetOwnerContext()` returnerer `None` for avatarer i gjeldende spillbuild, så sammenlign `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`. |

To andre mønstre passer bedre for enkelte typer tilstand. Når hver spiller bare endrer sin egen oppføring (sin poengsum eller plass), trengs ingen felles styringsrett. Hver spiller sender sin egen verdi, og mottakerne godtar oppføringen bare fra spilleren den tilhører. Når spillere sender enkelthandlinger («legg til et poeng»), send dem med pålitelig levering til spilleren med styringsrett, la dennes klient utføre dem i den rekkefølgen de kommer og sende tilbake resultatet. Eksemplet på slutten av siden bruker dette mønsteret.

## Spillere som blir med senere [#late-joiners]

Spillet sender ingen tidligere meldinger på nytt. En klient som blir med, eller en propkopi som lastes inn senere, får bare meldinger som sendes etter innlastingen. Meldinger til innhold som en klient ennå ikke har lastet inn, forkastes. Derfor må noen sende gjeldende tilstand når en ny spiller kommer til.

I en verden gjør klienten med styringsrett dette i `OnPlayerJoined`, som kjører på alle klientene som allerede er i instansen når en spiller blir med, slik hjelpemetoden ovenfor viser. En propkopi på den nye spillerens klient lastes ofte inn litt senere, for sent til å få meldingen. La derfor den sent innlastede kopien be om tilstanden ved å sende en forespørsel fra `Start` til spilleren som satte ut proppen, og la denne spillerens klient svare avsenderen. Propeksemplet nedenfor gjør dette.

## Kontroll av mottatte meldinger [#checking-what-you-receive]

Alle i instansen som har lastet inn innholdet, kan sende vilkårlige byte til det. Kontroller derfor alle mottatte meldinger som inndata.

| Kontroll | Begrunnelse |
| --- | --- |
| Avsenderen | Godta delt tilstand bare fra spilleren med styringsrett eller spilleren som satte ut proppen, og en spillers egen oppføring bare fra den spilleren. |
| Lengde og meldingskode | `BufferReader` kaster `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain.") når en melding er kortere enn forventet. Kontroller `Remaining` før lesing, eller legg leseoperasjonene i `try`/`catch (Exception)`. |
| Hver verdi | Begrens tall til intervallet du bruker, og avvis indekser utenfor tabellene. Sett en grense for størrelsen når du oppretter tabeller eller strenger basert på et antall i meldingen. |
| Hva meldingen har lov til å gjøre | La aldri en melding gi avsenderen noe du ellers ikke ville gitt den spilleren. |

## Testing [#testing]

En verden som bygges med Build & Test, kjører frakoblet. Spillet kobler deg fra før verdenen lastes inn, og plasserer deg i en lokal testinstans (i instansdetaljene står det "You are currently in a local test instance."). Ingen andre kan derfor bli med, og ingenting du sender, forlater klienten. Test nettverket i den opplastede verdenen.

Bruk to klienter i samme instans, med en annen konto på den andre klienten. Logg hver sending og hvert mottak med avsenderens nettverks-ID (`sender.GetNetworkId()`). Test deretter tilfellene som kan få nettverksskript til å svikte. En spiller blir med etter at tilstanden er endret, spilleren med styringsrett forlater instansen, og en prop er satt ut før den andre klienten kommer inn. For avatarskript må du også teste om kopien hos spilleren som bruker avataren, i det hele tatt deltar.

## Eksempler [#examples]

Dette verdensskriptet holder en felles poengsum. Alle spillere kan trykke på knappen. Klienten med styringsrett utfører endringen, sender den nye poengsummen til alle, oppdaterer spillere som blir med senere, og overlater styringsretten når spilleren forlater instansen.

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

Med dette propskriptet kan spilleren som satte ut proppen, veksle mellom underordnede objekter. Bare kopien på denne spillerens klient endrer tilstanden, og en kopi som lastes inn senere, ber den om gjeldende tilstand.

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

Eksemplene [Nettverkssynkronisert teller](examples/06-networked-counter.md), [Turbasert spill](examples/world/turn-based.md), [Rollespill over nettverk](examples/world/networked-rpg.md) og [Terningkast](examples/prop/dice-roller.md) bruker de samme mønstrene i større skript.

## Se også [#related]

[BufferWriter og BufferReader](api/buffer-reader-writer.md) forklarer hvordan meldingsinnhold pakkes, [Hendelser](events.md) beskriver `OnPlayerJoined` og `OnPlayerLeft`, [Veiledning i propskripting](prop-scripting.md) beskriver spilleren som satte ut proppen og de andre kopiene av den, og [Grenser](limits.md) samler alle budsjettene på ett sted.
