---
title: Netværk
description: Sådan sender CVR WASM-scripts beskeder som byte til andre spillere, og sådan samler, begrænser og kasserer spillet beskederne.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Med `Networking.SendMessage` kan et script sende beskeder til sine kopier på andre klienter. Kaldet lægger en datapakke i kø til alle andre spillere eller til en liste med netværks-id'er. Ved hvert netværkstrin pakker CVR hver VM's kø i netværksbeskeder til mods. Hver VM kan sende 8 KB/s over tid og op til 32 KB ad gangen og have 256 KB i kø. En enkelt besked skal holde sig inden for 8113 byte.

API'et findes i begge linkere, så verdener, props og avatarer kan bruge det. I det nuværende klientbuild når beskeder fra den kopi af avataren, der kører hos spilleren, som bærer den, aldrig frem til de andre kopier (se [Samling og afsendelse af beskeder](#batching-and-flushing)).

## Gæstens API

På gæstesiden ligger API'et i `WasmScripting.Networking` (`WasmScripting.Networking`).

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

Du pakker normalt datapakker med [BufferWriter og BufferReader](api/buffer-reader-writer.md).

## Værtsimporter

Alle importerne ligger i modulet `CVR` og kommer fra `NetworkingBindings`. Ingen af dem kalder `CheckAccess`.

| Import | Signatur | Bemærkninger |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` er et array af netværks-id'er af typen `short`. Hvis længden er 0, sendes beskeden til alle andre spillere |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Se [Størrelsesgrænser](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Pladsholder, der returnerer den rå reference `0` i dette build. Gæsten får dermed en `Player`-wrapper uden en rigtig spiller. Se [Modeller for styring](#authority-patterns) for en løsning |
| `Networking_get_Ping_1` | `() -> i32` | Ping i ms for forbindelsen til spilserveren |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Returnerer 0 i dette build |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Den aktuelle Unix-tid i ms minus starttidspunktet. I dette build svarer det til den aktuelle Unix-tid |

Gæstemodulet håndterer selv flaget `loopback`. Værten ser det aldrig.

## Leveringsmåder

Leveringsmåderne er defineret i enumtypen `SendType`.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Værten skelner kun mellem pålidelig og upålidelig levering. `Reliable` giver pålidelig levering, og de to andre giver upålidelig levering. Brug `Reliable` til enkelthændelser som en afsluttet omgang eller et knaptryk. Brug `Unreliable` til hyppige tilstandsopdateringer, hvor kun den seneste værdi betyder noget. Tilføj dit eget sekvensnummer, hvis rækkefølgen er vigtig ved upålidelig levering.

## Afsendelse

`WasmNetworkManager.SendMessage` kasserer beskeden uden fejlmelding i fire tilfælde. Det sker, hvis klienten ikke kan sende lige nu (`TempNetworkManager.CanSendMessage()` returnerer falsk), hvis datapakken plus 15 byte til beskedhoveder overstiger 8128 byte, hvis VM'ens kø ville overstige 262144 byte, eller hvis du har angivet en modtagerliste, hvor ingen id'er tilhører en kendt spiller på en anden klient.

Dit eget klient-id fjernes fra modtagerlisten. Hvis listen har mere end 28 spillere, fordeles modtagerne på flere kopier af beskeden i køen.

## Samling og afsendelse af beskeder

`FlushMessages` kører i fasen `Initialization` i Unitys opdateringsløkke og udfører disse trin for hver VM.

1. Reducerer tælleren for sendte byte med 8192 byte pr. sekund.
2. Venter til næste afsendelse, `1 / MetaPort.SystemTickRate` sekunder efter den forrige.
3. Rydder hele køen, hvis klienten ikke kan sende.
4. Samler beskeder, der ligger efter hinanden i køen og har samme leveringspålidelighed og samme modtagere, i en gruppe på højst 8128 byte (11 byte til gruppens hoved plus 4 byte pr. besked).
5. Holder gruppen tilbage og stopper for dette netværkstrin, hvis afsendelsen ville få tælleren til at overstige 32768 byte.

Hver gruppe beskeder indeholder VM'ens `NetworkId` og leveres kun til den VM på hver anden klient, der har samme id. Id'et er en hashværdi beregnet ud fra navnet på indholdets rodobjekt (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` i `Assembly-CSharp.dll`). For verdener og props har rodobjektet samme navn på alle klienter, så kopierne kan finde hinanden.

For avatarer stemmer id'erne ikke overens i det nuværende klientbuild. Avatarens rodobjekt er det spillerobjekt, den ligger under. På andre klienter er objektet opkaldt efter bruger-id'et for den spiller, der bærer avataren. På spillerens egen klient hedder objektet `_PLAYERLOCAL`. Når avataren indlæses, er objektets tag allerede skiftet fra `Player` til `LocalPlayer`, så koden bruger aldrig bruger-id'et. Spillerens egen kopi får derfor et andet id end alle de andre kopier. De andre klienter kasserer beskeder fra spillerens egen avatar, medmindre de ender hos modtagerens eget avatarscript, hvis der er et. Beskeder til spillerens egen kopi kommer aldrig frem. Kopierne hos to spillere, der ser avataren, har derimod samme id og kan sende til hinanden. Hvis du har brug for netværksfunktioner til en avatar, kan du lægge dem i en prop, der er fastgjort til avataren, som i eksemplet [Skift tilbehør](/wasm/examples/avatar/accessory-toggle/).

## Modtagelse

På den modtagende klient slår spillet VM'en op efter `NetworkId`, finder afsenderens `Player` og kalder gæstens eksport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` én gang pr. besked. Eksporten udløser `Networking.OnReceiveMessage` i gæsten.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Beskeder fra en spiller, som modtageren endnu ikke kender, ignoreres.

## Størrelsesgrænser

`WasmNetworkManager` bruger disse konstanter.

| Konstant | Værdi | Betydning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Sendehastighed over tid pr. VM |
| `MaxBytesSendSpike` | 32768 | Loft for tælleren for sendte byte ved kortvarig spidsbelastning |
| `MaxBytesQueued` | 262144 | Loft for køen pr. VM |
| `MaxBatchBytes` | 8128 | Maksimal størrelse på en gruppe beskeder. En enkelt datapakke kan højst fylde 8113 byte |

`WillMessageBeDropped(size)` returnerer sandt, hvis køen ville blive for stor, eller hvis `size + 15 > 8128`. Kaldet tager ikke højde for tælleren for sendte byte. Brug `NetworkCloggedPercentage()` til at følge den tæller, og send mindre, så længe værdien er høj. Værdien kan overstige 1.

Hold hyppige beskeder små, og brug upålidelig levering til dem. Del beskeder på over ca. 8 KB op i mærkede stykker, som modtageren samler igen. Spring opdateringer over, som kan undværes, mens `NetworkCloggedPercentage()` stiger.

## Modtagernes adresser

Du angiver modtagerne med det netværks-id af typen `short`, du får fra `Player.GetNetworkId()`. Du kan hente spillerlisten med `Player.GetAllPlayers()` eller `Player.GetRemotePlayers()`. Hvis listen med id'er er tom eller null, får alle andre spillere i instansen beskeden. Afsenderen får kun sin egen besked tilbage, hvis du angiver `loopback: true`.

## Modeller for styring

Den enkleste model er at lade én styrende spiller skrive den fælles tilstand, mens alle andre kun læser den. Instansens ejer er et oplagt valg i en verden, men `Networking.GetInstanceOwner()` er en pladsholder i det nuværende klientbuild. Værtsfunktionen i `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) returnerer den rå reference `0`. Gæsten får derfor en `Player`-wrapper uden en rigtig spiller, og `GetInstanceOwner() == LocalPlayer.PlayerObject` er aldrig sandt på nogen klient. `OnInstanceOwnerChange` udløses først, når ejeren skifter. Indtil da har scriptet ingen måde at finde ejeren på.

Lad hver klient vælge den samme styrende spiller ud fra de oplysninger, den allerede har. `Player.GetAllPlayers()` returnerer både den lokale spiller og de andre spillere. Serveren tildeler netværks-id'erne, så de er ens på alle klienter. Vælg spilleren med det laveste netværks-id, så alle klienter når frem til samme valg uden at sende beskeder.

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

Brug `IsAuthority()` til at kontrollere, om klienten må skrive tilstanden, og acceptér kun tilstand på modtagersiden, når `sender == GetAuthority()`. I `OnPlayerJoined` sender den styrende spiller den aktuelle tilstand til den nye spiller. I `OnPlayerLeft` kan `GetAllPlayers()` stadig indeholde den spiller, der er ved at forlade instansen. Send derfor spilleren med som `ignore`. Hvis spilleren havde styringen, overtager spilleren med det næstlaveste id straks og sender den tilstand, vedkommendes klient har, så alle fortsat har samme tilstand. `GetAllPlayers()` returnerer spillerne i forskellig rækkefølge på hver klient. Brug derfor netværks-id'er til at sortere eller sammenligne spillerne, hvis du skal tildele hold eller fastlægge turrækkefølgen. Eksemplerne [Netværkssynkroniseret tæller](examples/06-networked-counter.md), [Turbaseret spil](examples/world/turn-based.md) og [Rollespil over netværket](examples/world/networked-rpg.md) viser hele mønstret.

For en prop er spilleren, der spawnede den, det naturlige valg som ejer. Kontrollér det med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, og sammenlign afsenderen med `Prop.GetCurrentProp().GetSpawner()` på modtagersiden.

I den anden model skriver hver spiller kun sin egen tilstand. Det kræver ikke meget, men opdateringer kan komme i en anden rækkefølge end forventet. Tilføj derfor et tidsstempel eller sekvensnummer. I den tredje model sender du enkelthandlinger med pålidelig levering og lader hver klient udføre dem selv.

Uanset hvilken model du vælger, kører scriptet på alle klienter, der har proppen eller avataren indlæst. I en prop kan du bruge `WasmUtils.GetOwnerContext()` til at sikre, at kun klienten hos spilleren, der spawnede proppen, sender. På en avatar returnerer kaldet `None` i det nuværende klientbuild. Sammenlign i stedet `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`.

## Props

Det nuværende klientbuild håndterer netværksbeskeder til props på samme måde som til verdener. En prop-VM bruger den samme kode i `WasmScripting.WasmNetworkManager` og de samme konstanter som en verdens-VM. Ingen af importerne foretager adgangskontrol, så både kopien hos spilleren, der spawnede proppen, og kopierne hos de spillere, der ser den, kan sende.

| Spørgsmål | Svar i det nuværende klientbuild |
| --- | --- |
| Budget | Pr. VM og dermed pr. indlæst propinstans. 8192 byte pr. sekund over tid, 32768 byte ved kortvarig spidsbelastning, 262144 byte i kø og 8113 byte pr. besked |
| Hvem modtager? | Kopier af samme propinstans på andre klienter. Gruppen af beskeder indeholder VM'ens `NetworkId`, en hashværdi af navnet på indholdets rodobjekt |
| Spillere, der kommer ind senere | Værten gemmer ingen historik. En kopi, der indlæses senere, får derfor kun beskeder, der sendes efter indlæsningen. Bed spilleren, der spawnede proppen, om tilstanden i `Start` |
| Flytning af proppen | Spillets egen synkronisering af props kører for sig uden om `WasmNetworkManager` og bruger ikke dette budget. Det er uvist, om den registrerer, at et script flytter rodobjektet. Indholdsskabere har set, at det virker, når proppen også kører en `CVRParameterStream` på den klient, der spawnede den. Test det, før du regner med det |
| Beskeder, der kasseres uden fejlmelding | `SendMessage` returnerer uden fejl, hvis klienten ikke kan sende, beskeden er større end 8113 byte, køen ville overstige 262144 byte, eller alle spiller-id'er på listen er dit eget eller ukendte. Køen ryddes, når forbindelsen afbrydes |

Alle kopier kan sende. Brug derfor `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` til at sikre, at beskeder om den fælles tilstand kommer fra ejeren, og sammenlign afsenderen med `Prop.GetCurrentProp().GetSpawner()` hos modtageren. Eksemplet [Terningekast](examples/prop/dice-roller.md) gør begge dele.

## Kilde

| Kilde | Indhold |
| --- | --- |
| `NetworkingBindings` | Værtsimporter |
| `WasmNetworkManager` | Kø, samling af beskeder, budgetter og modtagelse |
| `SendType` | Leveringsmåder |
| `WasmScripting.Networking` | Gæstens API |

## Se også

[BufferWriter og BufferReader](api/buffer-reader-writer.md) gennemgår, hvordan du pakker datapakker. [Hændelser](events.md) beskriver `OnPlayerJoined` og `OnPlayerLeft`, som bruges til at overdrage styringen. [Grænser](limits.md) samler alle budgetterne.
