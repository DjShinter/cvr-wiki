---
title: Nettverk
description: Meldinger fra WASM-skript til andre spillere i CVR, med grenser for trafikk og regler for når spillet samler meldinger i puljer eller forkaster dem.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Med `Networking.SendMessage` sender et skript meldinger til kopiene sine på andre klienter. Metoden kan legge meldingens byte i kø for alle andre spillere eller bare for spillerne på en liste med nettverks-ID-er. Én gang per nettverkssteg pakker CVR meldingene i hver VM-kø inn i nettverksmeldinger for modifikasjoner. Hver VM kan sende 8 KB/s over tid og opptil 32 KB ved en sendetopp. Køen rommer 256 KB, og hver melding må være under 8113 byte.

Begge lenkerne har dette API-et, så skript i verdener, propper og avatarer kan bruke det. I gjeldende spillbuild kommer meldinger fra avatarkopien på klienten til spilleren som bruker avataren, aldri frem til de andre kopiene. Se [Puljer og utsending fra køen](#batching-and-flushing).

## Gjeste-API [#guest-api]

På gjestesiden ligger API-et i `WasmScripting.Networking` (typen `WasmScripting.Networking`).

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

Bruk vanligvis [BufferWriter og BufferReader](api/buffer-reader-writer.md) til å pakke meldingsinnholdet og lese det ut igjen.

## Vertsimporter [#host-imports]

`CVR` er modulen for alle vertsimportene fra `NetworkingBindings`, og ingen av dem kaller `CheckAccess`.

| Import | Signatur | Merknader |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` er en tabell med nettverks-ID-er av typen `short`. Når lengden er 0, går meldingen til alle andre spillere |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Se [Nettverksbudsjett](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | I denne builden er funksjonen en plassholder som returnerer det rå håndtaket `0`, så gjesten får en `Player`-innpakning som ikke viser til en faktisk spiller. Se [Mønstre for styringsrett](#authority-patterns) for alternativer |
| `Networking_get_Ping_1` | `() -> i32` | Ping til spillserveren, målt i ms |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Gir 0 i denne builden |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Trekker starttiden fra gjeldende Unix-tid i ms. Siden starttiden er 0 i denne builden, er resultatet lik gjeldende Unix-tid |

Flagget `loopback` håndteres i sin helhet i gjestemodulen og sendes aldri til verten.

## Leveringsmåter [#delivery-modes]

Enumen `SendType` angir hvordan meldingen skal leveres.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Verten bruker pålitelig levering for `Reliable` og behandler begge de andre verdiene som upålitelig levering. Bruk `Reliable` til enkelthendelser som en fullført runde eller et knappetrykk, og `Unreliable` til hyppige tilstandsoppdateringer der bare siste verdi teller. Hvis rekkefølgen har betydning ved upålitelig levering, legger du til et eget sekvensnummer.

## Sending av meldinger [#sending]

`WasmNetworkManager.SendMessage` forkaster meldingen uten feilmelding hvis klienten for øyeblikket ikke kan sende (`TempNetworkManager.CanSendMessage()` er usann), hvis meldingsinnholdet sammen med 15 byte til meldingshoder overstiger 8128 byte, eller hvis meldingen ville fått VM-ens kø til å overstige 262144 byte. Det samme skjer hvis du angir en mottakerliste der ingen av ID-ene tilhører kjente spillere på andre klienter.

Metoden fjerner avsenderens egen klient-ID fra mottakerlisten. Hvis listen har mer enn 28 spillere, deler metoden den opp og legger én kopi av meldingen i kø for hver del.

## Puljer og utsending fra køen [#batching-and-flushing]

`FlushMessages` kjører i fasen `Initialization` i Unitys Player Loop. Metoden følger disse trinnene for hver VM.

1. Trekk 8192 byte per sekund fra telleren for sendte byte.
2. Vent til neste utsending, `1 / MetaPort.SystemTickRate` sekunder etter forrige utsending.
3. Tøm hele køen hvis klienten ikke kan sende.
4. Samle meldinger som ligger etter hverandre i køen og har samme leveringsmåte og mottakere, i én pulje på opptil 8128 byte (11 byte til puljehodet og 4 byte per melding).
5. Hold tilbake puljen og avslutt nettverkssteget hvis puljen ville fått telleren til å overstige 32768 byte.

Hver pulje inneholder VM-ens `NetworkId`, slik at spillet bare leverer puljen til VM-en med samme ID på de andre klientene. Spillet beregner ID-en ved å hashe navnet på innholdets rotobjekt (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` i `Assembly-CSharp.dll`). En verden eller prop har samme navn på rotobjektet hos alle klienter, så kopiene får samme ID.

I gjeldende spillbuild får avatarkopien hos spilleren som bruker avataren, en annen nettverks-ID enn kopiene på de andre klientene. Avatarens rotobjekt er spillerobjektet den ligger under. På andre klienter har dette objektet navn etter spillerens bruker-ID, mens det heter `_PLAYERLOCAL` på spillerens egen klient. Når avataren lastes inn der, har spillet allerede endret objektets tagg fra `Player` til `LocalPlayer`, så kodegrenen som velger bruker-ID-en, kjøres aldri.

De andre klientene forkaster meldinger fra avatarkopien hos spilleren som bruker avataren, eller leverer dem til mottakerens eget avatarskript hvis det finnes. Meldinger i motsatt retning når aldri frem til denne kopien. Kopiene hos to spillere som ser den samme avataren, har derimot samme ID og kan sende meldinger til hverandre. Hvis du trenger nettverkslogikk for en avatar, kan du legge den i en prop som er festet til avataren. Eksemplet [Vis og skjul tilbehør](/wasm/examples/avatar/accessory-toggle/) bruker denne løsningen.

## Mottak [#receiving]

På mottakerens klient bruker spillet `NetworkId` til å finne riktig VM og slår opp avsenderens `Player`-objekt. For hver melding kaller spillet gjesteeksporten `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`, som utløser `Networking.OnReceiveMessage` i gjesten.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Mottakerens klient ignorerer meldinger fra spillere den ennå ikke kjenner til.

## Nettverksbudsjett [#size-budget]

Konstantene i `WasmNetworkManager` setter grensene for trafikk, kø og meldingsstørrelse.

| Konstant | Verdi | Betydning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Antall byte hver VM kan sende per sekund over tid |
| `MaxBytesSendSpike` | 32768 | Høyeste verdi telleren for sendte byte kan nå ved en sendetopp |
| `MaxBytesQueued` | 262144 | Antall byte køen til hver VM kan romme |
| `MaxBatchBytes` | 8128 | Maksimal størrelse i byte per pulje, med opptil 8113 byte meldingsinnhold per melding |

`WillMessageBeDropped(size)` returnerer sann hvis meldingen ville gjort køen for stor, eller hvis `size + 15 > 8128`. Metoden tar ikke hensyn til telleren for sendte byte. Bruk `NetworkCloggedPercentage()` til å følge med på hvor mye av budsjettet for sendetopper som er brukt, og begrens sendingen så lenge verdien er høy. Funksjonen kan gi verdier over 1.

Send små meldinger med upålitelig levering når oppdateringene kommer ofte. Del meldinger som er større enn omtrent 8 KB, i merkede deler som mottakeren setter sammen igjen, og utelat oppdateringer som ikke er nødvendige, mens `NetworkCloggedPercentage()` stiger.

## Adressering [#addressing]

Mottakerne angis med nettverks-ID-er av typen `short`, som du henter med `Player.GetNetworkId()`. Bruk `Player.GetAllPlayers()` eller `Player.GetRemotePlayers()` for å gå gjennom spillerne. Hvis du angir en tom ID-liste eller null, går meldingen til alle andre spillere i instansen. Bruk `loopback: true` hvis avsenderen også skal få sin egen melding tilbake.

## Mønstre for styringsrett [#authority-patterns]

Det enkleste mønsteret er å gi én spiller rett til å endre den delte tilstanden, mens de andre bare kan lese den. I en verden er instanseieren et naturlig valg, men i gjeldende spillbuild er `Networking.GetInstanceOwner()` bare en plassholder. Vertsfunksjonen i `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) returnerer det rå håndtaket `0`, så gjesten får en `Player`-innpakning som ikke viser til en faktisk spiller. Derfor gir `GetInstanceOwner() == LocalPlayer.PlayerObject` aldri et sant resultat på noen klient. Skriptet kan heller ikke bruke `OnInstanceOwnerChange` til å finne den opprinnelige eieren, siden hendelsen først utløses når instansen skifter eier.

La hver klient velge spilleren som får styringsrett, etter samme regel. `Player.GetAllPlayers()` gir både spillerne på de andre klientene og den lokale spilleren, og fordi serveren tildeler nettverks-ID-ene, har hver spiller samme ID på alle klienter. Hvis alle klientene velger spilleren med lavest nettverks-ID, blir de enige uten å sende en eneste melding.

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

Bruk `IsAuthority()` for å kontrollere styringsretten hver gang skriptet skal skrive lokalt, og godta en mottatt tilstandsoppdatering bare når `sender == GetAuthority()`. I `OnPlayerJoined` sender klienten med styringsrett gjeldende tilstand til den nye spilleren. Når `OnPlayerLeft` kjører, kan spilleren som forlater instansen, fortsatt stå på listen fra `GetAllPlayers()`. Oppgi derfor denne spilleren som `ignore`, slik at spilleren med nest lavest ID straks overtar hvis den som forlot instansen, hadde styringsrett. Den nye klienten med styringsrett sender sin tilstand til alle, slik at verdiene fortsatt er like på alle klienter.

`GetAllPlayers()` gir spillerne i ulik rekkefølge på hver klient. Sorter eller sammenlign derfor etter nettverks-ID, og bruk aldri plassen på listen til å fordele roller, for eksempel når du deler inn i lag eller fastsetter turrekkefølgen. Se hele mønsteret i eksemplene [Nettverkssynkronisert teller](examples/06-networked-counter.md), [Turbasert spill](examples/world/turn-based.md) og [Rollespill over nettverk](examples/world/networked-rpg.md).

For en prop trengs ingen slik utvelgelse, siden spilleren som satte den ut, er den naturlige eieren. Bruk `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` til å avgjøre om den lokale spilleren satte ut proppen, og sammenlign avsenderen med `Prop.GetCurrentProp().GetSpawner()` på mottakersiden.

Et annet mønster er å la hver spiller skrive bare til sin egen tilstand. Det krever lite, men utfallet kan avhenge av hvilken rekkefølge oppdateringene kommer i, så ta med et tidsstempel eller sekvensnummer. Et tredje mønster er å sende enkelthandlinger med pålitelig levering, slik at hver klient kan utføre dem selv.

Propskript og avatarskript kjører på alle klienter som har lastet inn innholdet, uansett hvilket mønster du velger. Hvis bare spilleren som satte ut proppen, skal kunne sende, bruker du `WasmUtils.GetOwnerContext()` til å kontrollere om det var den lokale spilleren som satte den ut. I et avatarskript returnerer dette kallet `None` i gjeldende spillbuild, så sammenlign `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` for å se om den lokale spilleren bruker avataren.

## Propper [#props]

Nettverkstrafikken behandles på samme måte for propper og verdener i gjeldende spillbuild. VM-en til en prop bruker den samme koden i `WasmScripting.WasmNetworkManager` og de samme konstantene som VM-en til en verden. Siden ingen av vertsimportene kontrollerer tilgangen, kan både kopien hos spilleren som satte ut proppen, og kopiene hos dem som ser den, sende meldinger.

| Tema | Virkemåte i gjeldende spillbuild |
| --- | --- |
| Nettverksbudsjett | Hver VM, og dermed hver innlastede propinstans, har sitt eget budsjett på 8192 byte per sekund over tid, 32768 byte ved en sendetopp, 262144 byte i kø og 8113 byte per melding |
| Mottakere | Meldingen går til kopiene av samme propinstans på andre klienter. Puljen inneholder VM-ens `NetworkId`, en hashverdi av navnet på innholdets rotobjekt |
| Spillere som blir med senere | Verten lagrer ingen meldingshistorikk og sender derfor heller ingen tidligere meldinger på nytt. En kopi får bare meldingene som sendes etter at den er lastet inn. Be spilleren som satte ut proppen, om gjeldende tilstand i `Start` |
| Flytting av proppen | Spillet synkroniserer propper gjennom et eget system som går utenom `WasmNetworkManager` og dermed ikke belaster dette budsjettet. Det er ubekreftet om systemet fanger opp flytting av rotobjektet når bare et skript flytter det. Innholdsskapere har sett at flyttingen synkroniseres når proppen også kjører en `CVRParameterStream` hos spilleren som satte den ut. Test dette før du tar synkroniseringen for gitt |
| Meldinger som forkastes uten feilmelding | `SendMessage` returnerer uten feil hvis klienten ikke kan sende, meldingen overstiger 8113 byte, køen ville overstige 262144 byte eller alle ID-ene på mottakerlisten enten tilhører avsenderen eller er ukjente. Spillet tømmer køen hvis klienten kobles fra |

Siden alle kopiene kan sende, bruker du `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` til å sikre at bare klienten med styringsrett sender slike meldinger. På mottakersiden sjekker du at avsenderen er spilleren som `Prop.GetCurrentProp().GetSpawner()` returnerer. Begge kontrollene er med i eksemplet [Terningkast](examples/prop/dice-roller.md).

## Kilde [#source]

| Kilde | Innhold |
| --- | --- |
| `NetworkingBindings` | Vertsimporter |
| `WasmNetworkManager` | Meldingskø, puljer, nettverksbudsjetter og mottak |
| `SendType` | Leveringsmåter |
| `WasmScripting.Networking` | Gjeste-API |

## Se også [#related]

[BufferWriter og BufferReader](api/buffer-reader-writer.md) forklarer hvordan meldingsinnhold pakkes. I [Hendelser](events.md) finner du `OnPlayerJoined` og `OnPlayerLeft`, som brukes når styringsretten går fra én spiller til en annen. Alle budsjettene er samlet i [Grenser](limits.md).
