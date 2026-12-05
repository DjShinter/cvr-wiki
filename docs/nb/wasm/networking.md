---
title: Nettverk
description: Slik sender WASM-skript i CVR meldinger til andre spillere, og slik samler spillet meldingene i puljer, begrenser trafikken og forkaster meldinger.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Med `Networking.SendMessage` kan et skript sende meldinger til kopier av seg selv på andre klienter. Metoden legger meldingsinnholdet som byte i kø, enten til alle andre spillere eller til en liste med nettverks-ID-er. Ved hvert nettverkssteg pakker CVR køen til hver VM inn i nettverksmeldinger for modifikasjoner. Hver VM får sende 8 KB/s over tid og opptil 32 KB ved korte sendetopper, med en kø på 256 KB. En enkeltmelding må være under 8113 byte.

API-et finnes i begge lenkerne, så du kan bruke det i verdener, rekvisitter og avatarer. I det gjeldende spillbygget kommer meldinger fra den lokale avatarkopien aldri fram til de andre kopiene (se [Samling og utsending av puljer](#batching-and-flushing)).

## Gjeste-API

På gjestesiden bruker du `WasmScripting.Networking` (`WasmScripting.Networking`).

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

Du pakker vanligvis meldingsinnholdet med [BufferWriter og BufferReader](api/buffer-reader-writer.md).

## Vertsimporter

Disse importene ligger i modulen `CVR` og kommer fra `NetworkingBindings`. Ingen av dem kaller `CheckAccess`.

| Import | Signatur | Merknader |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` er en tabell med nettverks-ID-er av typen `short`. Lengde 0 sender til alle andre spillere |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Se [Nettverksbudsjett](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Plassholder som returnerer det rå håndtaket `0` i dette bygget. Gjesten får en `Player`-innpakning uten en faktisk spiller. Se [Mønstre for autoritet](#authority-patterns) for hvordan du velger en spiller |
| `Networking_get_Ping_1` | `() -> i32` | Ping i ms for tilkoblingen til spilltjeneren |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Returnerer 0 i dette bygget |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Gjeldende Unix-tid i ms minus starttiden. I dette bygget får du bare gjeldende tid |

Gjestemodulen håndterer flagget `loopback` selv. Verten får det aldri.

## Leveringsmåter

Leveringsmåtene er verdier i enumen `SendType`.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Verten skiller bare mellom pålitelig og upålitelig levering. `Reliable` sendes pålitelig, mens de to andre verdiene gir upålitelig levering. Bruk `Reliable` for enkelthendelser som en fullført runde eller et knappetrykk. Bruk `Unreliable` når tilstanden oppdateres ofte og bare den siste verdien teller. Legg til et sekvensnummer hvis rekkefølgen har noe å si ved upålitelig levering.

## Sending

`WasmNetworkManager.SendMessage` forkaster meldingen uten feilmelding i fire tilfeller. Det skjer hvis klienten ikke kan sende akkurat nå (`TempNetworkManager.CanSendMessage()` er usann), hvis meldingsinnholdet pluss 15 byte med meldingshoder overstiger 8128 byte, hvis VM-ens kø ville overskride 262144 byte, eller hvis du oppga en mottakerliste og ingen av ID-ene tilhører en kjent spiller på en annen klient.

Din egen klient-ID fjernes fra mottakerlista. Hvis lista har mer enn 28 spillere, legges flere kopier av meldingen i kø, hver med sin del av lista.

## Samling og utsending av puljer

`FlushMessages` kjører i fasen `Initialization` i Unitys Player Loop og gjør dette for hver VM.

1. Trekker 8192 byte per sekund fra telleren for sendte byte.
2. Venter til neste utsending, `1 / MetaPort.SystemTickRate` sekunder etter forrige utsending.
3. Tømmer hele køen hvis klienten ikke kan sende.
4. Pakker meldinger som ligger etter hverandre i køen med samme leveringsmåte og mottakere, i én pulje på opptil 8128 byte (11 byte med puljehode pluss 4 byte per melding).
5. Holder puljen tilbake hvis den ville fått telleren til å overstige 32768 medregnede byte, og venter til neste nettverkssteg.

Hver pulje inneholder VM-ens `NetworkId` og leveres bare til VM-en med samme ID på andre klienter. ID-en er en hashverdi av navnet på innholdets rotobjekt (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` i `Assembly-CSharp.dll`). Verdener og rekvisitter har samme navn på rotobjektet på alle klienter, så kopiene får samme ID.

I det gjeldende spillbygget avhenger ID-en til avatarkopien av hvilken klient den kjører på. Rotobjektet til avataren er spillerobjektet den ligger under. På andre klienter er spillerobjektet oppkalt etter bruker-ID-en til spilleren som bruker avataren. På den spillerens egen klient heter objektet `_PLAYERLOCAL`, og når avataren lastes inn, er merket allerede endret fra `Player` til `LocalPlayer`. Dermed brukes aldri kodegrenen som velger bruker-ID-en. Den lokale avatarkopien får dermed en annen ID enn de andre kopiene. Andre klienter forkaster meldinger fra denne kopien, eller leverer dem til sitt eget lokale avatarskript hvis de har et. Meldinger som er adressert til den opprinnelige avatarkopien, kommer aldri fram. Kopiene hos to andre spillere som ser avataren, har samme ID og kan sende meldinger til hverandre. Trenger du nettverkslogikk for en avatar, kan du legge den i en festet rekvisitt, som i eksemplet [Vis og skjul tilbehør](/wasm/examples/avatar/accessory-toggle/).

## Mottak

På mottakerklienten finner spillet VM-en etter `NetworkId`, slår opp avsenderen som en `Player` og kaller gjesteeksporten `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` én gang per melding. Eksporten utløser `Networking.OnReceiveMessage` i gjesten.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Mottakeren ignorerer meldinger fra spillere den ennå ikke kjenner til.

## Nettverksbudsjett

`WasmNetworkManager` bruker disse konstantene.

| Konstant | Verdi | Betydning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Byte per sekund over tid, per VM |
| `MaxBytesSendSpike` | 32768 | Øvre grense for telleren for sendte byte ved korte sendetopper |
| `MaxBytesQueued` | 262144 | Maksimal køstørrelse per VM |
| `MaxBatchBytes` | 8128 | Største tillatte pulje. Meldingsinnholdet i én melding kan være opptil 8113 byte |

`WillMessageBeDropped(size)` returnerer sann hvis meldingen ville fått køen til å overskride grensa, eller hvis `size + 15 > 8128`. Metoden sjekker bare køen og meldingsstørrelsen. Sjekk `NetworkCloggedPercentage()` for å se hvor mye du har sendt, og send sjeldnere så lenge verdien er høy. Verdien kan gå over 1.

Hold meldinger du sender ofte, små og bruk upålitelig levering. Del meldinger på over omtrent 8 KB i merkede deler som mottakeren setter sammen igjen. Hopp over oppdateringer du kan klare deg uten når `NetworkCloggedPercentage()` stiger.

## Adressering

Adresser spillere med nettverks-ID-en av typen `short` fra `Player.GetNetworkId()`. Du kan gå gjennom spillerne med `Player.GetAllPlayers()` eller `Player.GetRemotePlayers()`. En tom ID-liste eller null sender meldingen til alle andre spillere i instansen. Avsenderen får bare sin egen melding tilbake hvis du oppgir `loopback: true`.

## Mønstre for autoritet

Det enkleste mønsteret er å la én spiller ha autoritet til å skrive den delte tilstanden, mens de andre bare leser den. I en verden er instanseieren et naturlig valg, men `Networking.GetInstanceOwner()` er en plassholder i det gjeldende spillbygget. Vertsfunksjonen i `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) returnerer det rå håndtaket `0`, så gjesten får en `Player`-innpakning uten en faktisk spiller. Dermed blir `GetInstanceOwner() == LocalPlayer.PlayerObject` aldri sann på noen klient. `OnInstanceOwnerChange` utløses bare når eieren byttes, så skriptet får først da vite hvem som er eier.

La hver klient velge samme spiller med autoritet på egen hånd. `Player.GetAllPlayers()` lister både de andre spillerne og den lokale spilleren. Tjeneren tildeler nettverks-ID-ene, så de er like på alle klienter. Velg spilleren med lavest nettverks-ID. Da velger alle klientene samme spiller uten å sende meldinger.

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

Sjekk `IsAuthority()` før hver lokal skriving, og godta bare mottatt tilstand når `sender == GetAuthority()`. I `OnPlayerJoined` sender spilleren med autoritet den gjeldende tilstanden til den nye spilleren. I `OnPlayerLeft` kan spilleren som går ut, fortsatt stå i lista fra `GetAllPlayers()`, så send spilleren inn som `ignore`. Hvis den spilleren hadde autoritet, består spilleren med nest lavest ID sjekken med en gang og sender tilstanden sin på nytt. Slik beholder alle samme tilstand. `GetAllPlayers()` kan returnere spillerne i ulik rekkefølge på hver klient. Sorter eller sammenlign etter nettverks-ID når du fordeler spillerne på lag eller bestemmer turrekkefølgen. Eksemplene [Nettverkssynkronisert teller](examples/06-networked-counter.md), [Turbasert spill](examples/world/turn-based.md) og [Rollespill over nettverk](examples/world/networked-rpg.md) viser hele mønsteret.

For en rekvisitt er spilleren som satte den ut, den naturlige eieren. Sjekk det med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. På mottakersiden sammenligner du avsenderen med `Prop.GetCurrentProp().GetSpawner()`.

Det andre mønsteret er å la hver spiller skrive bare sin egen tilstand. Det krever lite, men oppdateringer kan komme i feil rekkefølge, så ta med et tidsstempel eller sekvensnummer. Det tredje mønsteret er å sende enkelthandlinger med pålitelig levering og la hver klient utføre dem selv.

Uansett hvilket mønster du velger, kjører rekvisittskript og avatarskript på alle klienter som har lastet inn innholdet. Sjekk `WasmUtils.GetOwnerContext()` i en rekvisitt hvis bare spilleren som satte den ut, skal sende. I en avatar returnerer kallet `None` i det gjeldende spillbygget. Sammenlign derfor `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`.

## Rekvisitter

I det gjeldende spillbygget håndteres nettverkstrafikken likt for rekvisitter og verdener. VM-en til en rekvisitt bruker samme kode i `WasmScripting.WasmNetworkManager` og samme konstanter som VM-en til en verden. Vertsimportene gjør ingen tilgangskontroll, så både kopien hos spilleren som satte ut rekvisitten, og alle kopiene hos spillere som ser den, kan sende.

| Spørsmål | Svar i gjeldende spillbygg |
| --- | --- |
| Nettverksbudsjett | Per VM, altså per innlastet rekvisittinstans. 8192 byte per sekund over tid, opptil 32768 byte ved korte sendetopper, 262144 byte i kø og 8113 byte per melding |
| Hvem mottar meldingen? | Kopier av samme rekvisittinstans på andre klienter. Puljen inneholder VM-ens `NetworkId`, som er en hashverdi av navnet på innholdsrota |
| Spillere som blir med senere | Verten lagrer ingen meldingshistorikk. En kopi som lastes inn senere, ser bare meldinger som ble sendt etter innlasting. Be spilleren som satte ut rekvisitten, om tilstanden i `Start` |
| Flytting av rekvisitten | Spillets egen synkronisering av rekvisitter går utenom `WasmNetworkManager` og belaster derfor ikke dette budsjettet. Det er ubekreftet om den fanger opp et rotobjekt som bare flyttes av et skript. Innholdsskapere melder at flyttingen synkroniseres når rekvisitten også kjører en `CVRParameterStream` på klienten til spilleren som satte den ut. Test før du baserer deg på det |
| Meldinger som forkastes uten feilmelding | `SendMessage` returnerer uten feil hvis klienten ikke kan sende, hvis meldingen er over 8113 byte, hvis køen ville overskride 262144 byte, eller hvis hver oppgitte spiller-ID enten er din egen eller ukjent. Køen tømmes hvis klienten kobles fra |

Siden hver kopi kan sende, må du sjekke `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` før du sender meldinger som krever autoritet. På mottakersiden sammenligner du avsenderen med `Prop.GetCurrentProp().GetSpawner()`. Eksemplet [Terningkast](examples/prop/dice-roller.md) gjør begge deler.

## Kilde

| Kilde | Innhold |
| --- | --- |
| `NetworkingBindings` | Vertsimporter |
| `WasmNetworkManager` | Kø, samling i puljer, budsjetter og mottak |
| `SendType` | Leveringsmåter |
| `WasmScripting.Networking` | Gjeste-API |

## Se også

[BufferWriter og BufferReader](api/buffer-reader-writer.md) viser hvordan du pakker meldingsinnhold. [Hendelser](events.md) beskriver `OnPlayerJoined` og `OnPlayerLeft`, som brukes når en spiller overtar autoriteten. [Grenser](limits.md) samler alle budsjettene på ett sted.
