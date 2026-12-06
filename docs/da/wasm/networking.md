---
title: Netværk
description: Netværksbeskeder mellem kopier af et WASM-script i CVR og spillets regler for gruppering, afsendelsesgrænser og kassering.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Et script sender beskeder til sine kopier på andre klienter med `Networking.SendMessage`. Kaldet lægger beskedens byte i kø, enten til alle andre spillere eller til de spillere, hvis netværks-id'er står på modtagerlisten. Ved hvert netværkstrin samler CVR beskederne fra hver VM's kø i netværksbeskeder til mods. En VM kan sende 8 KB/s over tid og op til 32 KB ved kortvarig spidsbelastning, mens køen kan rumme op til 256 KB. Grænsen for en enkelt besked er 8113 byte.

Begge linkere stiller API'et til rådighed, så scripts i verdener, props og avatarer kan kalde det. I det nuværende klientbuild når beskeder fra den kopi, der kører hos spilleren, som bruger avataren, dog aldrig frem til avatarens øvrige kopier (se [Samling og afsendelse af beskeder](#batching-and-flushing)).

## Gæstens API [#guest-api]

Gæstens netværkskald er samlet i `WasmScripting.Networking` (`WasmScripting.Networking`).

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

Nyttedata pakkes og læses normalt med [BufferWriter og BufferReader](api/buffer-reader-writer.md).

## Værtsimporter [#host-imports]

Alle importerne findes i modulet `CVR` og kommer fra `NetworkingBindings`, hvor de kører uden at kalde `CheckAccess`.

| Import | Signatur | Bemærkninger |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` er et array med netværks-id'er af typen `short`. En længde på 0 sender beskeden til alle andre spillere |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Reglerne fremgår af [Størrelsesgrænser](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Pladsholderen returnerer den rå reference `0` i dette build, så gæsten får en `Player`-wrapper, der ikke svarer til nogen spiller. Se [Modeller for styring](#authority-patterns) for en anden fremgangsmåde |
| `Networking_get_Ping_1` | `() -> i32` | Forbindelsens ping til spilserveren, målt i ms |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Resultatet er 0 i dette build |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Funktionen trækker starttidspunktet fra den aktuelle Unix-tid i ms. Da starttidspunktet er 0 i dette build, får gæsten den aktuelle Unix-tid |

Flaget `loopback` håndteres udelukkende i gæstemodulet, så det når aldrig frem til værten.

## Leveringsmåder [#delivery-modes]

Enumtypen `SendType` angiver, hvordan en besked skal leveres.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Værten skelner kun mellem to leveringsmåder. Den bruger pålidelig levering for `Reliable` og upålidelig levering for de to andre værdier. Brug `Reliable` til enkelthændelser som et knaptryk eller en afsluttet omgang og `Unreliable` til hyppige tilstandsopdateringer, hvor kun den nyeste værdi tæller. Hvis rækkefølgen har betydning ved upålidelig levering, skal du selv tilføje et sekvensnummer.

## Afsendelse [#sending]

`WasmNetworkManager.SendMessage` kasserer beskeden uden at melde fejl, hvis klienten ikke kan sende på det tidspunkt (`TempNetworkManager.CanSendMessage()` returnerer falsk), hvis nyttedataene med 15 byte til beskedhoveder fylder mere end 8128 byte, eller hvis beskeden ville bringe VM'ens kø over 262144 byte. Det samme sker, hvis du angiver en modtagerliste, hvor ingen af id'erne svarer til en kendt spiller på en anden klient.

Klienten fjerner sit eget id fra modtagerlisten og fordeler lister med mere end 28 spillere på flere kopier af beskeden, som lægges i kø hver for sig.

## Samling og afsendelse af beskeder [#batching-and-flushing]

`FlushMessages` kører i fasen `Initialization` i Unitys opdateringsløkke og behandler hver VM i følgende rækkefølge.

1. Sænker tælleren for sendte byte med 8192 byte pr. sekund.
2. Venter, til der er gået `1 / MetaPort.SystemTickRate` sekunder siden sidste afsendelse.
3. Tømmer køen helt, hvis klienten ikke kan sende.
4. Samler beskeder, der står lige efter hinanden i køen, i en gruppe på højst 8128 byte, hvis de har samme krav til pålidelighed og samme modtagere. Gruppens hoved fylder 11 byte, og dertil kommer 4 byte pr. besked.
5. Udskyder gruppen og afslutter netværkstrinnet, hvis gruppen ville bringe tælleren over 32768 byte.

Hver gruppe beskeder indeholder VM'ens `NetworkId`, så andre klienter kun leverer gruppen til den VM, der har det samme id. Spillet beregner id'et som en hashværdi af navnet på indholdets rodobjekt i `ABI_RC.Systems.WasmScripting.WasmScriptingBridge` i `Assembly-CSharp.dll`. Da verdener og props bruger samme navn på rodobjektet på alle klienter, får deres kopier samme id.

I det nuværende klientbuild kan kopier af samme avatar få forskellige id'er, fordi avatarens rodobjekt er det spillerobjekt, den ligger under. På andre klienter er objektet opkaldt efter bruger-id'et for den spiller, der bruger avataren, mens det på spillerens egen klient hedder `_PLAYERLOCAL`. Når klienten indlæser avataren, er objektets tag allerede skiftet fra `Player` til `LocalPlayer`, og koden på den lokale klient vælger derfor aldrig bruger-id'et. Spillerens egen kopi af avataren får dermed et andet id end alle de øvrige kopier. De andre klienter kasserer beskeder fra spillerens egen kopi eller leverer dem til modtagerens eget avatarscript, hvis modtageren har et. Beskeder, der er adresseret til spillerens egen kopi, kommer heller aldrig frem. Kopierne på to klienter, der begge ser avataren, har samme id og kan derfor sende til hinanden. Hvis din avatar skal udveksle beskeder over netværket, kan du lægge den del af scriptet i en prop, der er fastgjort til avataren, som i eksemplet [Skift tilbehør](/wasm/examples/avatar/accessory-toggle/).

## Modtagelse [#receiving]

Den modtagende klient finder VM'en ud fra `NetworkId` og slår afsenderen op som en `Player`. For hver besked kalder klienten den eksporterede gæstefunktion `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`, som udløser `Networking.OnReceiveMessage` i gæsten.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Klienten ignorerer beskeder fra spillere, den endnu ikke kender.

## Størrelsesgrænser [#size-budget]

Konstanterne i `WasmNetworkManager` sætter grænserne for afsendelse og kø.

| Konstant | Værdi | Betydning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Antal byte pr. sekund, en VM kan sende over tid |
| `MaxBytesSendSpike` | 32768 | Tællerens øvre grænse for sendte byte ved kortvarig spidsbelastning |
| `MaxBytesQueued` | 262144 | Det højeste antal byte, en VM kan have i kø |
| `MaxBatchBytes` | 8128 | Største gruppe af beskeder med plads til højst 8113 byte nyttedata i en enkelt besked |

`WillMessageBeDropped(size)` returnerer sandt, hvis beskeden ville overskride køens grænse, eller hvis `size + 15 > 8128`. Funktionen ser bort fra tælleren for sendte byte, som du kan følge med `NetworkCloggedPercentage()`. Skru ned for afsendelsen, så længe værdien er høj. Der er ikke noget loft på 1, så en højere værdi er mulig.

Brug små beskeder med upålidelig levering til de hyppige opdateringer. Hvis en besked fylder mere end ca. 8 KB, så del den op, og mærk delene, så modtageren kan samle dem igen. Mens `NetworkCloggedPercentage()` stiger, kan du udelade de opdateringer, der ikke er nødvendige.

## Modtager-id'er [#addressing]

Modtagerne angives med de netværks-id'er af typen `short`, som `Player.GetNetworkId()` returnerer. Spillerne kan slås op med `Player.GetAllPlayers()` eller `Player.GetRemotePlayers()`. Hvis id-listen er tom eller har værdien null, sendes beskeden til alle andre spillere i instansen. Afsenderen får kun selv beskeden, hvis du angiver `loopback: true`.

## Modeller for styring [#authority-patterns]

Den enkleste model lader én spiller styre og skrive den fælles tilstand, som de andre spillere kun læser. I en verden ligger det lige for at vælge instansejeren, men i det nuværende klientbuild er `Networking.GetInstanceOwner()` en pladsholder. Værtsfunktionen i `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) returnerer den rå reference `0`, så gæsten får en `Player`-wrapper, der ikke svarer til nogen spiller. Sammenligningen `GetInstanceOwner() == LocalPlayer.PlayerObject` bliver derfor aldrig sand på nogen klient. Fordi `OnInstanceOwnerChange` først udløses, når ejeren skifter, kan scriptet heller ikke bruge hændelsen til at finde ejeren inden det første ejerskifte.

Hver klient kan selv nå frem til samme styrende spiller. Da `Player.GetAllPlayers()` returnerer både den lokale spiller og de øvrige spillere, og serveren tildeler de samme netværks-id'er på tværs af klienterne, kan alle klienter vælge spilleren med det laveste netværks-id uden at udveksle en eneste besked.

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

Kontrollér `IsAuthority()` før hver lokal skrivning, og lad kun modtageren acceptere en tilstandsopdatering, når `sender == GetAuthority()`. Ved `OnPlayerJoined` sender den styrende spillers klient den aktuelle tilstand til den nye spiller. Når `OnPlayerLeft` kører, kan `GetAllPlayers()` stadig returnere den spiller, der er ved at forlade instansen, så angiv spilleren som `ignore`. Hvis den afgående spiller havde styringen, opfylder spilleren med det næstlaveste id betingelsen med det samme og sender sin klients tilstand til de andre, så alle fortsat har den samme tilstand. Da `GetAllPlayers()` returnerer spillerne i forskellig rækkefølge på hver klient, skal scriptet fastlægge roller som hold og turrækkefølge ved at sortere eller sammenligne netværks-id'er frem for at bruge spillernes placering på listen. Hele modellen er vist i [Netværkssynkroniseret tæller](examples/06-networked-counter.md), [Turbaseret spil](examples/world/turn-based.md) og [Rollespil over netværket](examples/world/networked-rpg.md).

I et propscript er en særskilt udvælgelse overflødig, fordi spilleren, der spawnede proppen, allerede er dens naturlige ejer. Brug `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` til at kontrollere ejerskabet, og lad modtageren sammenligne afsenderen med `Prop.GetCurrentProp().GetSpawner()`.

I den anden model skriver hver spiller kun sin egen tilstand. Det er en billig løsning, men fordi rækkefølgen af opdateringerne kan give problemer, skal hver opdatering have et tidsstempel eller et sekvensnummer. I den tredje model sender scriptet enkelthandlinger med pålidelig levering, hvorefter hver klient selv udfører dem.

Propscripts og avatarscripts kører på alle klienter, der har indlæst indholdet, uanset hvilken model du vælger. Hvis kun spilleren, der spawnede proppen, skal sende, så kontrollér `WasmUtils.GetOwnerContext()` i propscriptet. Da samme kald returnerer `None` i et avatarscript i det nuværende klientbuild, skal avatarscriptet sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`.

## Props [#props]

Det nuværende klientbuild bruger samme netværkskode og konstanter i `WasmScripting.WasmNetworkManager` til VM'er i props og verdener. Da importerne kører uden adgangskontrol, kan alle kopier af proppen sende, både hos spilleren, der spawnede den, og hos dem, der ser den.

| Emne | Adfærd i det nuværende klientbuild |
| --- | --- |
| Grænser | Hver VM og dermed hver indlæst propinstans kan sende 8192 byte pr. sekund over tid og 32768 byte ved kortvarig spidsbelastning, have 262144 byte i kø og sende 8113 byte pr. besked |
| Modtagere | Kopier af samme propinstans på andre klienter. Gruppen af beskeder bærer VM'ens `NetworkId`, som er en hashværdi af navnet på indholdets rodobjekt |
| Spillere, der kommer til senere | Værten gemmer ingen historik og gensender derfor ingen tidligere beskeder. En kopi får kun beskeder, der sendes, efter at den er indlæst, så bed spilleren, der spawnede proppen, om tilstanden i `Start` |
| Flytning af proppen | Spillet synkroniserer selv props gennem et særskilt system, som kører uden om `WasmNetworkManager` og ikke tæller med i dette budget. Det er uvist, om systemet opfanger flytningen, hvis kun scriptet flytter rodobjektet. Indholdsskabere rapporterer, at flytningen bliver synkroniseret, når proppen også kører en `CVRParameterStream` på klienten hos spilleren, der spawnede den. Afprøv det, før du gør scriptet afhængigt af det |
| Beskeder, der kasseres uden fejlmeddelelse | `SendMessage` returnerer uden fejl, hvis klienten ikke kan sende, beskeden fylder mere end 8113 byte, eller køen ville overstige 262144 byte. Det samme gælder, hvis listen kun indeholder afsenderens eget spiller-id eller ukendte id'er. Klienten tømmer køen, hvis forbindelsen bliver afbrudt |

Fordi alle kopier kan sende, skal scriptet først kontrollere `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, når det vil sende ejerens tilstandsopdateringer. Lad også modtageren sammenligne afsenderen med `Prop.GetCurrentProp().GetSpawner()`. Begge kontroller er vist i eksemplet [Terningekast](examples/prop/dice-roller.md).

## Kilde [#source]

| Kilde | Indhold |
| --- | --- |
| `NetworkingBindings` | Værtsimporter |
| `WasmNetworkManager` | Beskedkø, gruppering, afsendelsesgrænser og modtagelse |
| `SendType` | Leveringsmåder |
| `WasmScripting.Networking` | Gæstens API |

## Relaterede sider [#related]

[BufferWriter og BufferReader](api/buffer-reader-writer.md) gennemgår pakningen af nyttedata. [Hændelser](events.md) beskriver `OnPlayerJoined` og `OnPlayerLeft`, som bruges ved overdragelse af styringen, og [Grænser](limits.md) samler alle budgetterne.
