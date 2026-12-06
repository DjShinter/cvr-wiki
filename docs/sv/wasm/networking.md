---
title: Nätverk
description: Nätverksmeddelanden mellan spelares WASM-skript i CVR, med regler för paketering, sändningsgränser och kassering.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Med `Networking.SendMessage` skickar ett skript meddelanden till kopior av skriptet på andra klienter. Anropet köar meddelandet som en följd av byte för utskick till alla andra spelare eller till de spelare vars nätverks-ID:n finns i mottagarlistan. Vid varje nätverkssteg samlar CVR meddelandena i varje VM:s kö i nätverksmeddelanden för modden. Sändningsgränserna per VM är 8 KB/s över tid och 32 KB vid en sändningstopp. Kön rymmer 256 KB och varje meddelande rymmer högst 8113 byte meddelandedata.

Både världslänkaren och proplänkaren tillhandahåller API:t, så det går att anropa från skript i världar, props och avatarer. I den aktuella spelbuilden når meddelanden från avatarkopian på bärarens klient aldrig de andra kopiorna (se [Paketering och tömning av kön](#batching-and-flushing)).

## Modulens nätverks-API [#guest-api]

Modulen använder `WasmScripting.Networking` för att skicka och ta emot nätverksmeddelanden. Nätverks-API:t i `WasmScripting.Networking` har följande deklarationer.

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

[BufferWriter och BufferReader](api/buffer-reader-writer.md) används vanligen för att packa och läsa meddelandedata.

## Värdimporter [#host-imports]

Importerna i modulen `CVR` kommer från `NetworkingBindings`, och ingen av dem anropar `CheckAccess`.

| Import | Signatur | Funktion |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` är mottagarlistan, en array med nätverks-ID:n av typen `short`. Om arrayen är tom sänds meddelandet ut till alla andra spelare |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Se [Storleksgränser](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Platshållare som i den aktuella spelbuilden returnerar det råa handtaget `0`, så modulen får ett `Player`-omslag som saknar en motsvarande spelare. Se [Mönster för skrivrätt](#authority-patterns) för ett fungerande alternativ |
| `Networking_get_Ping_1` | `() -> i32` | Ping i millisekunder, uppmätt på anslutningen till spelservern |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Ger värdet 0 i den aktuella spelbuilden |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Aktuell Unix-tid i millisekunder med starttiden avdragen. Eftersom starttiden är 0 i den aktuella spelbuilden blir resultatet den aktuella Unix-tiden |

Modulen hanterar flaggan `loopback` internt och skickar den aldrig vidare till värden.

## Leveranslägen [#delivery-modes]

Uppräkningstypen `SendType` anger vilka leveranslägen som finns.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Värden skiljer bara på två typer av leverans. Med `Reliable` är leveransen tillförlitlig, medan båda de övriga lägena ger otillförlitlig leverans. `Reliable` passar för enskilda händelser, som ett avslutat varv eller ett knapptryck, medan `Unreliable` passar för täta tillståndsuppdateringar där bara det senaste värdet spelar roll. Om ordningen spelar roll vid otillförlitlig leverans behöver skriptet lägga till ett eget sekvensnummer.

## Sändning av meddelanden [#sending]

`WasmNetworkManager.SendMessage` kasserar meddelandet utan att rapportera fel om klienten för tillfället inte kan skicka (`TempNetworkManager.CanSendMessage()` returnerar false). Detsamma gäller om meddelandedata tillsammans med 15 byte för huvudena överstiger 8128 byte, om VM:ens kö skulle överstiga 262144 byte eller om anropet anger en mottagarlista där inget ID tillhör en annan spelare som klienten känner till.

Avsändarens klient-ID tas bort ur mottagarlistan. Om listan innehåller fler än 28 spelare delas den upp och en kopia av meddelandet läggs i kön för varje del.

## Paketering och tömning av kön [#batching-and-flushing]

Unity kör `FlushMessages` i uppdateringsloopens fas `Initialization`, där varje VM:s kö behandlas i följande ordning.

1. Räknaren för skickade byte minskas med 8192 byte per sekund.
2. Nästa tömning påbörjas först när `1 / MetaPort.SystemTickRate` sekunder har gått sedan den föregående tömningen.
3. Om klienten inte kan skicka kasseras allt i kön.
4. Meddelanden som ligger i följd i kön och har samma tillförlitlighet och mottagare samlas i ett meddelandepaket på högst 8128 byte, med 11 byte för pakethuvudet och ytterligare 4 byte per meddelande.
5. Om paketets storlek skulle få räknaren att överstiga 32768 byte hålls paketet kvar i kön och sändningen avbryts för det aktuella nätverkssteget.

Varje meddelandepaket innehåller den sändande VM:ens `NetworkId` och levereras bara till en VM med samma ID på andra klienter. `ABI_RC.Systems.WasmScripting.WasmScriptingBridge` i `Assembly-CSharp.dll` beräknar ID:t som ett hashvärde utifrån namnet på innehållets rotobjekt. För världar och props har rotobjektet samma namn på alla klienter, så kopiorna får samma ID.

I den aktuella spelbuilden får avatarkopian på bärarens klient ett annat ID än kopiorna på andra klienter. Som rotobjekt räknas det spelarobjekt som är avatarens förälder. På andra klienter får spelarobjektet sitt namn från bärarens användar-ID, medan det på bärarens klient heter `_PLAYERLOCAL`. När avataren läses in har spelarobjektets tagg på bärarens klient redan ändrats från `Player` till `LocalPlayer`, så kodgrenen som använder användar-ID:t körs aldrig där. Andra klienter kasserar därför meddelanden från bärarens avatarkopia eller levererar dem till mottagarens eget avatarskript om det finns ett sådant. Meddelanden till bärarens kopia kommer aldrig fram. Två andra spelares klienter kan däremot utbyta meddelanden mellan sina kopior eftersom de har samma ID. Avatarlogik som behöver synkroniseras över nätverket kan läggas i en prop som fästs på avataren, som i exemplet [Visa och dölj tillbehör](/wasm/examples/avatar/accessory-toggle/).

## Mottagning av meddelanden [#receiving]

På mottagarklienten använder spelet `NetworkId` för att hitta rätt VM och hämtar det `Player`-objekt som motsvarar avsändaren. För varje meddelande anropar spelet sedan modulens exporterade funktion `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`, som utlöser `Networking.OnReceiveMessage` i modulen.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Mottagarklienten ignorerar meddelanden från spelare som den ännu inte känner till.

## Storleksgränser [#size-budget]

Konstanterna i `WasmNetworkManager` anger gränserna för sändning och köstorlek.

| Konstant | Värde | Betydelse |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Högsta sändningstakt per VM över tid |
| `MaxBytesSendSpike` | 32768 | Högsta värde på räknaren för skickade byte vid en sändningstopp |
| `MaxBytesQueued` | 262144 | Högsta antal byte i kön per VM |
| `MaxBatchBytes` | 8128 | Högsta antal byte per meddelandepaket, vilket ger högst 8113 byte meddelandedata i ett enskilt meddelande |

`WillMessageBeDropped(size)` returnerar true om meddelandet skulle få kön att överskrida sin storleksgräns eller om `size + 15 > 8128`. Funktionen tar inte hänsyn till räknaren för skickade byte. Med `NetworkCloggedPercentage()` kan skriptet se hur räknaren ligger till i förhållande till gränsen för en sändningstopp och sänka sändningstakten så länge värdet är högt. Värdet begränsas inte till 1 och kan alltså vara högre.

Meddelanden som skickas ofta bör vara små och använda otillförlitlig leverans. Data som överstiger ungefär 8 KB behöver delas upp i märkta delar så att mottagaren kan sätta ihop dem igen. Medan `NetworkCloggedPercentage()` stiger kan skriptet hoppa över uppdateringar som kan vänta.

## Adressering [#addressing]

Mottagarna anges med nätverks-ID:n av typen `short` från `Player.GetNetworkId()`. Spelarna kan listas med `Player.GetAllPlayers()` eller `Player.GetRemotePlayers()`. En tom ID-lista eller null gör att meddelandet sänds ut till alla andra spelare i instansen. Avsändaren får bara tillbaka sitt eget meddelande om anropet anger `loopback: true`.

## Mönster för skrivrätt [#authority-patterns]

Det enklaste mönstret är att låta en enda spelare skriva det gemensamma tillståndet och låta alla andra bara läsa det. Instansägaren ligger nära till hands i en värld, men i den aktuella spelbuilden är `Networking.GetInstanceOwner()` en platshållare. Värdfunktionen i `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) returnerar det råa handtaget `0`, så modulen får ett `Player`-omslag som saknar en motsvarande spelare och `GetInstanceOwner() == LocalPlayer.PlayerObject` blir aldrig sant på någon klient. Skriptet kan inte heller använda `OnInstanceOwnerChange` för det första valet, eftersom händelsen bara utlöses vid ett ägarbyte och skriptet inte får veta vem som äger instansen före bytet.

Ett fungerande alternativ är att låta klienterna välja samma spelare oberoende av varandra. `Player.GetAllPlayers()` listar både den lokala spelaren och alla andra spelare, och eftersom servern tilldelar nätverks-ID:n är de desamma på alla klienter. Genom att välja spelaren med lägst nätverks-ID kommer klienterna fram till samma val utan att skicka meddelanden.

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

Skriptet får bara skriva lokalt om `IsAuthority()` godkänner det, och mottagarklienten ska bara godta tillstånd från en avsändare som uppfyller `sender == GetAuthority()`. I `OnPlayerJoined` skickar skriptet på klienten med skrivrätt det aktuella tillståndet till spelaren som just anslöt. När `OnPlayerLeft` körs kan spelaren som lämnade fortfarande finnas kvar i listan från `GetAllPlayers()`, så den spelaren behöver skickas med som `ignore`. Om spelaren som lämnade hade skrivrätt klarar spelaren med näst lägst nätverks-ID kontrollen direkt och sänder ut sitt tillstånd på nytt, så att tillståndet förblir synkroniserat mellan klienterna. Eftersom `GetAllPlayers()` returnerar spelarna i olika ordning på olika klienter får listpositionen aldrig styra lagindelning, turordning eller annan rollfördelning. Det går att fördela rollerna genom att sortera eller jämföra nätverks-ID:n. Exemplen [Nätverkssynkroniserad räknare](examples/06-networked-counter.md), [Turbaserat spel](examples/world/turn-based.md) och [Nätverkssynkroniserat rollspel](examples/world/networked-rpg.md) visar mönstret i sin helhet.

För props behövs inget sådant val, eftersom spelaren som spawnade propen är dess naturliga ägare. På sändarsidan kontrollerar skriptet ägaren med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, medan det på mottagarsidan jämför avsändaren med `Prop.GetCurrentProp().GetSpawner()`.

I det andra mönstret skriver varje spelare bara sitt eget tillstånd. Det kräver få resurser, men eftersom resultatet kan bero på i vilken ordning meddelandena kommer fram behöver de en tidsstämpel eller ett sekvensnummer. I det tredje mönstret skickas enskilda åtgärder med tillförlitlig leverans så att varje klient kan utföra dem lokalt.

Oavsett vilket mönster som används körs prop- och avatarskript på alla klienter som har läst in innehållet. Om bara spelaren som spawnade propen ska kunna skicka meddelanden kontrollerar propskriptet den lokala ägarkontexten med `WasmUtils.GetOwnerContext()`. Eftersom anropet returnerar `None` för avatarer i den aktuella spelbuilden får avatarskriptet i stället jämföra `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`.

## Props [#props]

I den aktuella spelbuilden använder virtuella maskiner för props och världar samma nätverkskod i `WasmScripting.WasmNetworkManager` och omfattas av samma gränser. Eftersom ingen av importerna gör en åtkomstkontroll kan både propkopian på klienten som spawnade propen och kopiorna på andra klienter skicka meddelanden.

| Område | Beteende i den aktuella spelbuilden |
| --- | --- |
| Sändningsgränser | Per VM, alltså per inläst propinstans, gäller 8192 byte per sekund över tid, 32768 byte vid en sändningstopp, 262144 byte i kön och 8113 byte per meddelande |
| Mottagare | Kopior av samma propinstans på andra klienter. Varje meddelandepaket innehåller VM:ens `NetworkId`, ett hashvärde av namnet på propens rotobjekt |
| Spelare som ansluter senare | Värden sparar ingen historik och skickar därför inte om tidigare meddelanden. En kopia som läses in senare får bara de meddelanden som skickas efter att den har lästs in. I `Start` kan skriptet begära det aktuella tillståndet från spelaren som spawnade propen |
| Förflyttning av propen | Spelet synkroniserar props i ett separat system som varken använder `WasmNetworkManager` eller belastar dess budget. Det är inte bekräftat att systemet registrerar förflyttningen när bara ett skript flyttar propens rotobjekt. Skapare uppger att propen synkroniseras om en komponent av typen `CVRParameterStream` också körs på klienten hos spelaren som spawnade propen. Beteendet behöver därför testas innan det används |
| Kassering utan felmeddelande | `SendMessage` returnerar utan att rapportera fel om klienten för tillfället inte kan skicka, om meddelandet är större än 8113 byte, om kön skulle överstiga 262144 byte eller om varje angivet spelar-ID antingen tillhör avsändaren eller är okänt. Kön rensas när klienten kopplas från |

Eftersom alla kopior kan skicka behöver sändarskriptet kontrollera `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` innan det skickar ett meddelande som kräver skrivrätt. Mottagarskriptet jämför sedan avsändaren med `Prop.GetCurrentProp().GetSpawner()`. Exemplet [Tärningskast](examples/prop/dice-roller.md) använder båda kontrollerna.

## Källor [#source]

| Källa | Innehåll |
| --- | --- |
| `NetworkingBindings` | Värdimporter |
| `WasmNetworkManager` | Meddelandekö, paketering, sändningsgränser och mottagning |
| `SendType` | Leveranslägen |
| `WasmScripting.Networking` | Modulens nätverks-API |

## Vidare läsning [#related]

[BufferWriter och BufferReader](api/buffer-reader-writer.md) beskriver hur meddelandedata packas, medan [Händelser](events.md) går igenom `OnPlayerJoined` och `OnPlayerLeft` som används vid överlåtelse av skrivrätt. Samtliga gränser finns i [Begränsningar](limits.md).
