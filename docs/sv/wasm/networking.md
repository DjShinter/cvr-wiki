---
title: Nätverk
description: Så skickar CVR:s WASM-skript meddelanden som byte till andra spelare och så paketerar, begränsar och kasserar spelet meddelandena.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Med `Networking.SendMessage` skickar ett skript meddelanden till sina kopior på andra klienter. Anropet köar meddelandedata till alla andra spelare eller till de spelare vars nätverks-ID:n du anger i en lista. Vid varje nätverkssteg samlar CVR meddelandena i varje VM:s kö i moddens nätverksmeddelanden. Varje VM får skicka 8 KB/s över tid och upp till 32 KB i en sändningstopp. Kön rymmer 256 KB och meddelandedata får vara högst 8113 byte per meddelande.

API:t finns i båda länkarna, så världar, props och avatarer kan alla anropa det. I det aktuella spelbygget når meddelanden från bärarens egen kopia av en avatar aldrig de andra kopiorna (se [Paketering och tömning av kön](#batching-and-flushing)).

## API i modulen

I modulen finns API:t i `WasmScripting.Networking` (`WasmScripting.Networking`).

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

Du brukar packa meddelandedata med [BufferWriter och BufferReader](api/buffer-reader-writer.md).

## Värdimporter

Alla importer ligger i modulen `CVR` och kommer från `NetworkingBindings`. Importerna körs utan att anropa `CheckAccess`.

| Import | Signatur | Anmärkning |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` är en array med nätverks-ID:n av typen `short`. Om längden är 0 sänds meddelandet ut till alla andra spelare |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Se [Storleksgränser](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | En platshållare som returnerar det råa handtaget `0` i det här bygget. Modulen får därför ett `Player`-omslag utan någon spelare. Se [Mönster för skrivrätt](#authority-patterns) för en lösning |
| `Networking_get_Ping_1` | `() -> i32` | Ping i millisekunder för anslutningen till spelservern |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Returnerar 0 i det här bygget |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Aktuell Unix-tid i millisekunder minus starttiden. I det här bygget blir det därmed den aktuella tiden |

Modulen hanterar flaggan `loopback` själv. Värden får aldrig flaggan.

## Leveranslägen

Lägena kommer från uppräkningstypen `SendType`.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Värden skiljer bara mellan tillförlitlig och otillförlitlig leverans. `Reliable` ger tillförlitlig leverans och de andra två lägena ger otillförlitlig leverans. Använd `Reliable` för enskilda händelser, till exempel när en spelare avslutar ett varv eller trycker på en knapp. Använd `Unreliable` för täta tillståndsuppdateringar där bara det senaste värdet spelar roll. Lägg till ett eget sekvensnummer om ordningen spelar roll vid otillförlitlig leverans.

## Skicka meddelanden

`WasmNetworkManager.SendMessage` kasserar meddelandet utan felmeddelande i fyra fall. Klienten kan för tillfället inte skicka (`TempNetworkManager.CanSendMessage()` returnerar false), meddelandedata plus 15 byte för huvuden överskrider 8128 byte, VM:ens kö skulle överskrida 262144 byte eller du har angett en mottagarlista där inget ID tillhör en känd fjärrspelare.

Ditt eget klient-ID tas bort från mottagarlistan. En lista med fler än 28 spelare delas upp så att flera kopior av meddelandet läggs i kön.

## Paketering och tömning av kön

`FlushMessages` körs i fasen `Initialization` i Unitys uppdateringsloop och gör följande för varje VM.

1. Minskar räknaren för skickade byte med 8192 byte per sekund.
2. Väntar till nästa tömning, `1 / MetaPort.SystemTickRate` sekunder efter den föregående.
3. Tömmer hela kön om klienten för tillfället inte kan skicka.
4. Samlar intilliggande meddelanden med samma leveransläge och samma mottagare i ett meddelandepaket på högst 8128 byte (11 byte för pakethuvudet plus 4 byte per meddelande).
5. Håller kvar paketet om det skulle få räknaren att överskrida gränsen på 32768 byte och väntar till nästa nätverkssteg.

Varje paket innehåller VM:ens `NetworkId`. På andra klienter levereras det bara till VM:en med samma ID. ID:t är ett hashvärde av namnet på innehållets rotobjekt (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` i `Assembly-CSharp.dll`). Världar och props har samma rotnamn på alla klienter, så kopiornas ID:n stämmer överens.

För avatarer skiljer sig ID:t mellan klienterna i det aktuella spelbygget. Avatarens rot är spelarobjektet som avataren ligger under. Hos andra klienter har spelarobjektet samma namn som bärarens användar-ID, medan det på bärarens klient heter `_PLAYERLOCAL`. När avataren laddas har spelarobjektets tagg redan ändrats från `Player` till `LocalPlayer`. Kodgrenen som använder användar-ID:t körs därför aldrig. Bärarens kopia får ett annat ID än övriga kopior. Andra klienter kasserar meddelanden från bärarens avatar eller levererar dem till mottagarens eget avatarskript, om ett sådant finns. Meddelanden till bärarens kopia kommer aldrig fram. Kopior hos två åskådare har samma ID och kan skicka meddelanden till varandra. Om du behöver synkronisera avatarlogik över nätverket kan du lägga den i en prop som du fäster på avataren, som i exemplet [Visa och dölj tillbehör](/wasm/examples/avatar/accessory-toggle/).

## Ta emot meddelanden

På den mottagande klienten slår spelet upp VM:en med hjälp av `NetworkId`, letar upp avsändarens `Player` och anropar modulens export `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` en gång per meddelande. Exporten utlöser `Networking.OnReceiveMessage` i modulen.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Om mottagaren ännu inte känner till en spelare ignoreras spelarens meddelanden.

## Storleksgränser

Gränserna finns i `WasmNetworkManager`.

| Konstant | Värde | Betydelse |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Sändningstakt över tid per VM |
| `MaxBytesSendSpike` | 32768 | Övre gräns för räknaren för skickade byte vid en sändningstopp |
| `MaxBytesQueued` | 262144 | Största köstorlek per VM |
| `MaxBatchBytes` | 8128 | Största meddelandepaket. Ett enskilt meddelande rymmer högst 8113 byte meddelandedata |

`WillMessageBeDropped(size)` returnerar true om kön skulle bli för stor eller om `size + 15 > 8128`. Kontrollen avser kö- och meddelandestorlek. Kolla `NetworkCloggedPercentage()` för att se hur nära du ligger gränsen för en sändningstopp och dra ned på sändningstakten så länge värdet ligger högt. Värdet kan överstiga 1.

Håll täta meddelanden små och skicka dem med otillförlitlig leverans. Dela upp data som överskrider ungefär 8 KB i märkta delar som mottagaren kan sätta ihop igen. Hoppa över uppdateringar som kan vänta medan `NetworkCloggedPercentage()` stiger.

## Adressering

Du adresserar spelare med nätverks-ID:t av typen `short` från `Player.GetNetworkId()`. Använd `Player.GetAllPlayers()` eller `Player.GetRemotePlayers()` för att lista spelarna. Om ID-listan är tom eller null sänds meddelandet ut till alla andra spelare i instansen. Ange `loopback: true` om avsändaren också ska få meddelandet.

## Mönster för skrivrätt

Det enklaste mönstret är att ge en enda spelare skrivrätt till det gemensamma tillståndet. Alla andra läser det. Instansägaren är ett naturligt val i en värld, men `Networking.GetInstanceOwner()` är en platshållare i det aktuella spelbygget. Värdfunktionen i `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) returnerar det råa handtaget `0`. Modulen får därför ett `Player`-omslag utan någon spelare och `GetInstanceOwner() == LocalPlayer.PlayerObject` blir aldrig sant på någon klient. `OnInstanceOwnerChange` utlöses först när ägaren byts ut. Fram till dess får skriptet inget besked om vem som äger instansen.

Låt i stället varje klient välja samma spelare på egen hand. `Player.GetAllPlayers()` listar fjärrspelarna och den lokala spelaren. Servern tilldelar nätverks-ID:n, så de är desamma på alla klienter. Välj spelaren med lägst nätverks-ID så enas klienterna utan att skicka några meddelanden.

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

Skriv lokalt bara om `IsAuthority()` godkänner det. På mottagarsidan godtar du tillståndet bara om `sender == GetAuthority()`. I `OnPlayerJoined` skickar spelaren med skrivrätt det aktuella tillståndet till den som just anslöt. När `OnPlayerLeft` körs kan spelaren som lämnade fortfarande finnas med i `GetAllPlayers()`. Skicka därför spelaren som `ignore`. Om den spelaren hade skrivrätt klarar spelaren med näst lägst ID kontrollen direkt och sänder ut sitt tillstånd på nytt. Då fortsätter alla med samma tillstånd. `GetAllPlayers()` returnerar spelarna i olika ordning på olika klienter. Sortera eller jämför därför nätverks-ID:n när du till exempel delar in spelarna i lag eller bestämmer turordningen. Exemplen [Nätverkssynkroniserad räknare](examples/06-networked-counter.md), [Turbaserat spel](examples/world/turn-based.md) och [Nätverkssynkroniserat rollspel](examples/world/networked-rpg.md) visar hela mönstret.

För en prop är spelaren som spawnade propen den naturliga ägaren. Kontrollera det med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` och jämför avsändaren med `Prop.GetCurrentProp().GetSpawner()` på mottagarsidan.

Med det andra mönstret skriver varje spelare bara sitt eget tillstånd. Det kräver få resurser, men meddelanden kan komma i fel ordning. Lägg därför till en tidsstämpel eller ett sekvensnummer. Med det tredje mönstret skickar du enskilda åtgärder med tillförlitlig leverans och låter varje klient utföra dem själv.

Oavsett mönster körs prop- och avatarskript på varje klient som har innehållet laddat. Kontrollera `WasmUtils.GetOwnerContext()` i ett propskript om bara spelaren som spawnade propen ska skicka meddelanden. För en avatar returnerar anropet `None` i det aktuella spelbygget. Jämför då `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`.

## Props

En prop-VM använder samma kod i `WasmScripting.WasmNetworkManager` och samma gränser som en världs-VM i det aktuella spelbygget. Importerna körs utan åtkomstkontroll, så både kopian hos spelaren som spawnade propen och kopiorna hos andra spelare kan skicka meddelanden.

| Fråga | Svar i det aktuella spelbygget |
| --- | --- |
| Budget | Gränserna gäller per VM och därmed per laddad propinstans. 8192 byte per sekund över tid, 32768 byte vid en sändningstopp, 262144 byte i kön och 8113 byte per meddelande |
| Vem tar emot meddelandena? | Kopior av samma propinstans på andra klienter. Paketet innehåller VM:ens `NetworkId`, ett hashvärde av innehållsrotens namn |
| Spelare som ansluter senare | Värden sparar ingen historik. En kopia som laddas senare får bara meddelanden som skickas efter att den har laddats. Be spelaren som spawnade propen att skicka tillståndet i `Start` |
| Vad händer när propen flyttas? | Spelets egen synkronisering av props är ett separat system som går utanför `WasmNetworkManager` och dess budget. Det är oklart om systemet fångar upp en rot som flyttas enbart av ett skript. Skapare uppger att propen synkroniseras om den också kör en `CVRParameterStream` hos spelaren som spawnade den. Testa innan du förlitar dig på det |
| Meddelanden som kasseras utan fel | `SendMessage` returnerar utan fel om klienten för tillfället inte kan skicka, om meddelandet är större än 8113 byte, om kön skulle överskrida 262144 byte eller om alla angivna spelar-ID:n tillhör dig eller är okända. Kön töms när klienten kopplas från |

Eftersom varje kopia kan skicka meddelanden behöver du kontrollera `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` innan du skickar meddelanden som kräver skrivrätt. Jämför avsändaren med `Prop.GetCurrentProp().GetSpawner()` på mottagarsidan. Exemplet [Tärningskast](examples/prop/dice-roller.md) visar båda kontrollerna.

## Källor

| Källa | Innehåll |
| --- | --- |
| `NetworkingBindings` | Värdimporter |
| `WasmNetworkManager` | Kö, paketering, budgetar och mottagning |
| `SendType` | Leveranslägen |
| `WasmScripting.Networking` | API i modulen |

## Läs mer

I [BufferWriter och BufferReader](api/buffer-reader-writer.md) ser du hur du packar meddelandedata. [Händelser](events.md) beskriver `OnPlayerJoined` och `OnPlayerLeft`, som styr överlåtelsen av skrivrätt. [Begränsningar](limits.md) samlar budgetarna på ett ställe.
