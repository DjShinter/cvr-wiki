---
title: Netwerkcommunicatie
description: WASM-scripts in ChilloutVR versturen bytes naar andere spelers. Het spel bundelt de berichten, bewaakt het netwerkbudget en verwerpt berichten onder bepaalde voorwaarden.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Met `Networking.SendMessage` kan een script berichten sturen naar kopieën van datzelfde script op andere clients. De aanroep plaatst de bytes van het bericht in de wachtrij, bestemd voor alle andere spelers of voor spelers met de opgegeven netwerk-ID's. Eenmaal per netwerktick bundelt CVR de berichten uit de wachtrij van elke VM in netwerkberichten voor mods. Per VM geldt een doorlopende verzendsnelheid van 8 KB/s, met een burstbudget van 32 KB en een wachtrij van 256 KB. Een afzonderlijke payload blijft onder de 8113 bytes.

Omdat de API in beide linkers beschikbaar is, kunnen scripts in werelden, props en avatars haar aanroepen. Bij avatars geldt in de huidige build dat berichten vanaf de client van de speler die de avatar draagt, de andere kopieën van die avatar nooit bereiken (zie [Berichtbundeling en verzending](#batching-and-flushing)).

## Gast-API [#guest-api]

De gastmodule biedt de onderstaande netwerkfuncties via `WasmScripting.Networking` (`WasmScripting.Networking`).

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

Voor het samenstellen en uitlezen van payloads zijn [BufferWriter en BufferReader](api/buffer-reader-writer.md) de gebruikelijke hulpmiddelen.

## Hostimports [#host-imports]

De module `CVR` bevat de onderstaande imports uit `NetworkingBindings`. Ze werken zonder aanroep van `CheckAccess`.

| Import | Signatuur | Toelichting |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | De array `ids` bevat netwerk-ID's van het type `short`. Bij een lege array gaat het bericht naar alle andere spelers. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | De voorwaarden staan onder [Netwerkbudget](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | De voorlopige implementatie geeft in deze build de ruwe handle `0` terug, waardoor de gastmodule een `Player`-wrapper zonder bijbehorende speler ontvangt. Zie [Beheer van de gedeelde toestand](#authority-patterns) voor een aanpak die wel werkt. |
| `Networking_get_Ping_1` | `() -> i32` | Ping van de verbinding met de spelserver, uitgedrukt in milliseconden. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | De functie geeft in deze build 0 terug. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | De functie trekt de starttijd af van de huidige Unix-tijd in milliseconden. Omdat die starttijd in deze build 0 is, geeft de functie de huidige Unix-tijd terug. |

De gastmodule handelt de vlag `loopback` volledig zelf af. De vlag bereikt de host nooit.

## Verzendtypen [#delivery-modes]

De enum `SendType` bevat de volgende verzendtypen.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Voor de host telt alleen of een bericht met of zonder aflevergarantie moet worden verstuurd. Bij `Reliable` geldt die garantie, bij de andere twee waarden ontbreekt ze. Gebruik `Reliable` voor afzonderlijke gebeurtenissen, zoals het afronden van een ronde of het indrukken van een knop, en `Unreliable` voor frequente updates waarvan alleen de nieuwste waarde telt. Voeg bij verzending zonder aflevergarantie zelf een volgnummer toe als de volgorde van belang is.

## Verzending [#sending]

`WasmNetworkManager.SendMessage` verwerpt een bericht in vier gevallen zonder foutmelding. Dat gebeurt als de client op dat moment niets kan versturen (`TempNetworkManager.CanSendMessage()` geeft onwaar terug), als de payload inclusief 15 bytes aan headers groter is dan 8128 bytes, als de wachtrij van de VM boven 262144 bytes zou uitkomen of als de opgegeven ontvangerslijst geen ID van een bekende andere speler bevat.

De aanroep haalt het ID van de verzendende client uit de ontvangerslijst. Bevat de lijst meer dan 28 spelers, dan wordt die opgesplitst en komen er meerdere kopieën van het bericht in de wachtrij.

## Berichtbundeling en verzending [#batching-and-flushing]

`FlushMessages` draait in de fase `Initialization` van de Unity-playerloop. Voor elke VM doorloopt de functie de volgende stappen.

1. De teller voor verzonden bytes daalt met 8192 bytes per seconde.
2. De functie wacht tot het volgende verzendmoment, `1 / MetaPort.SystemTickRate` seconden na het vorige.
3. Als de client niets kan versturen, leegt de functie de volledige wachtrij.
4. De functie voegt opeenvolgende berichten met dezelfde aflevergarantie en dezelfde ontvangers samen tot één bundel van maximaal 8128 bytes, inclusief 11 bytes voor de bundelheader en 4 bytes per bericht.
5. Als verzending de teller boven 32768 meegetelde bytes zou brengen, stelt de functie de verzending van de bundel uit en stopt ze voor deze netwerktick.

Elke bundel bevat het `NetworkId` van de VM en gaat op andere clients uitsluitend naar de VM met hetzelfde ID. Het spel berekent dat ID door de naam van het hoofdobject van de content te hashen (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` in `Assembly-CSharp.dll`). Bij werelden en props heeft het hoofdobject op elke client dezelfde naam, zodat alle kopieën hetzelfde ID krijgen.

In de huidige build levert die berekening bij avatars verschillende ID's op. Het hoofdobject van een avatar is het spelerobject waaronder de avatar in de hiërarchie hangt. Op de clients van andere spelers draagt dat object het gebruikers-ID als naam, terwijl het op de client van de speler die de avatar draagt `_PLAYERLOCAL` heet. Zodra de avatar laadt, is de tag al gewijzigd van `Player` in `LocalPlayer`, waardoor het spel het gebruikers-ID op die client nooit als naam gebruikt. De lokale kopie krijgt daardoor een ander ID dan alle andere kopieën. Andere clients verwerpen berichten van de lokale kopie of leveren ze af bij het eigen avatarscript van de ontvanger, als dat bestaat. Berichten voor de kopie op de client van de speler die de avatar draagt, komen nooit aan. De avatarkopieën op de clients van twee andere spelers hebben wel hetzelfde ID en kunnen elkaar dus bereiken. Plaats avatarlogica die netwerkcommunicatie nodig heeft in een prop die aan de avatar is bevestigd, zoals in het voorbeeld [Schakelaar voor accessoires](/wasm/examples/avatar/accessory-toggle/).

## Ontvangst [#receiving]

Op de ontvangende client zoekt het spel eerst de VM op aan de hand van het `NetworkId` en bepaalt het welke `Player` bij de afzender hoort. Vervolgens roept het per bericht eenmaal de gastexport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` aan, die in de gastmodule `Networking.OnReceiveMessage` activeert.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Zolang de ontvangende client een speler nog niet kent, negeert die client berichten van die speler.

## Netwerkbudget [#size-budget]

`WasmNetworkManager` hanteert de onderstaande limieten.

| Constante | Waarde | Betekenis |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Doorlopende verzendsnelheid per VM |
| `MaxBytesSendSpike` | 32768 | Bovengrens van de teller voor verzonden bytes bij een burst |
| `MaxBytesQueued` | 262144 | Maximale omvang van de wachtrij per VM |
| `MaxBatchBytes` | 8128 | Maximale bundelgrootte, met maximaal 8113 bytes aan payload per bericht |

`WillMessageBeDropped(size)` geeft waar terug als de wachtrij zou overlopen of als `size + 15 > 8128`. De teller voor het burstbudget blijft bij deze controle buiten beschouwing. Raadpleeg daarvoor `NetworkCloggedPercentage()` en verstuur minder berichten zolang die waarde hoog blijft. Omdat de functie de waarde niet op 1 begrenst, kan die ook boven 1 uitkomen.

Houd frequente berichten klein en verstuur ze zonder aflevergarantie. Verdeel gegevens van meer dan ongeveer 8 KB over delen met een tag, zodat de ontvanger de delen weer kan samenvoegen, en sla niet-essentiële updates over zolang `NetworkCloggedPercentage()` stijgt.

## Adressering [#addressing]

Een bericht gebruikt het netwerk-ID van het type `short` dat `Player.GetNetworkId()` voor een speler teruggeeft. De spelerslijst is beschikbaar via `Player.GetAllPlayers()` of `Player.GetRemotePlayers()`. Als de lijst leeg of null is, gaat het bericht naar alle andere spelers in de instantie. De afzender ontvangt het eigen bericht alleen als de aanroep `loopback: true` meegeeft.

## Beheer van de gedeelde toestand [#authority-patterns]

De eenvoudigste aanpak is één speler de gedeelde toestand te laten bepalen, terwijl de anderen die alleen uitlezen. In een wereld ligt de eigenaar van de instantie voor de hand, maar `Networking.GetInstanceOwner()` heeft in de huidige build alleen een voorlopige implementatie. De hostfunctie in `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) geeft de ruwe handle `0` terug, waardoor de gastmodule een `Player`-wrapper zonder bijbehorende speler ontvangt en `GetInstanceOwner() == LocalPlayer.PlayerObject` op elke client onwaar is. Ook `OnInstanceOwnerChange` biedt geen uitkomst, omdat die gebeurtenis pas bij een wisseling van eigenaar afgaat en een script vóór die wisseling niet kan achterhalen wie de eigenaar is.

Laat elke client daarom zelfstandig dezelfde speler aanwijzen. `Player.GetAllPlayers()` neemt in het resultaat ook de lokale speler op. De server wijst de netwerk-ID's toe, zodat ze op elke client gelijk zijn. Door de speler met het laagste netwerk-ID te kiezen, komen alle clients zonder onderling berichtenverkeer bij dezelfde speler uit.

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

Sta een lokale wijziging alleen toe als `IsAuthority()` waar is en neem een ontvangen toestand alleen over als `sender == GetAuthority()`. Via `OnPlayerJoined` stuurt de speler die de toestand bepaalt de huidige toestand naar de speler die aansluit. Bij `OnPlayerLeft` kan de vertrekkende speler nog in `GetAllPlayers()` staan, dus geef die speler mee als `ignore`. Bepaalde de vertrekkende speler de toestand, dan voldoet de speler met het op één na laagste netwerk-ID meteen aan de controle. Die stuurt de toestand die lokaal bekend is opnieuw rond, zodat alle clients dezelfde toestand houden. Omdat `GetAllPlayers()` de spelers op elke client in een andere volgorde teruggeeft, zijn lijstposities ongeschikt om spelers over teams te verdelen of de beurtvolgorde te bepalen. Sorteer of vergelijk daarvoor op netwerk-ID. De voorbeelden [Gesynchroniseerde teller](examples/06-networked-counter.md), [Beurtspel](examples/world/turn-based.md) en [RPG met netwerksynchronisatie](examples/world/networked-rpg.md) werken deze aanpak volledig uit.

Bij een prop kan die selectie achterwege blijven, omdat de speler die de prop heeft gespawnd de aangewezen eigenaar is. Controleer het eigenaarschap met `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` en vergelijk bij ontvangst de afzender met `Prop.GetCurrentProp().GetSpawner()`.

Een tweede aanpak is elke speler alleen de eigen toestand te laten wijzigen. Dat kost weinig, maar updates kunnen in een andere volgorde aankomen dan ze zijn verstuurd. Neem daarom in elk bericht een tijdstempel of volgnummer op. Een derde mogelijkheid is afzonderlijke acties met aflevergarantie te versturen en elke client de acties zelf te laten toepassen.

Bij alle drie de aanpakken geldt dat prop- en avatarscripts draaien op elke client die de content heeft geladen. Mag alleen de speler die de prop heeft gespawnd berichten versturen, controleer dan in het propscript de eigenaarscontext met `WasmUtils.GetOwnerContext()`. Voor avatarscripts levert die aanroep in de huidige build `None` op. Vergelijk bij avatars daarom `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject`.

## Props [#props]

In de huidige build verloopt netwerkcommunicatie voor props op dezelfde manier als voor werelden. Een prop-VM gebruikt dezelfde code in `WasmScripting.WasmNetworkManager` en dezelfde constanten als een wereld-VM. Omdat de imports geen toegangscontrole uitvoeren, kunnen alle kopieën berichten sturen, zowel op de client van de speler die de prop heeft gespawnd als op die van andere spelers.

| Vraag | Antwoord in de huidige build |
| --- | --- |
| Budget | Per VM, dus per geladen propinstantie, geldt een doorlopende verzendsnelheid van 8192 bytes per seconde, een burstbudget van 32768 bytes, een wachtrij van 262144 bytes en een limiet van 8113 bytes per bericht. |
| Ontvangers | Het bericht gaat naar kopieën van dezelfde propinstantie op andere clients. In de bundel staat het `NetworkId` van de VM, dat is afgeleid van de naam van het hoofdobject van de content door die naam te hashen. |
| Spelers die later aansluiten | De host bewaart geen berichtgeschiedenis en verstuurt eerdere berichten dus niet opnieuw. Een kopie die later laadt, ontvangt alleen berichten die na het laden zijn verstuurd. Laat de kopie in `Start` bij de speler die de prop heeft gespawnd de huidige toestand opvragen. |
| Verplaatsing van de prop | Het spel synchroniseert props via een afzonderlijk systeem dat buiten `WasmNetworkManager` om werkt en dit netwerkbudget niet gebruikt. Of het systeem een verplaatsing van het hoofdobject ook doorgeeft als die uitsluitend via een script gebeurt, is nog niet bevestigd. Makers melden dat de verplaatsing wordt gesynchroniseerd als de prop ook een `CVRParameterStream` uitvoert op de client van de speler die de prop heeft gespawnd. Test dit voordat de prop ervan afhankelijk wordt. |
| Verworpen berichten zonder foutmelding | `SendMessage` keert zonder foutmelding terug als de client niets kan versturen, het bericht groter is dan 8113 bytes, de wachtrij boven 262144 bytes zou uitkomen of de opgegeven spelers-ID's alleen verwijzen naar de afzender of onbekende spelers. Bij het verbreken van de verbinding wordt de wachtrij geleegd. |

Omdat elke kopie berichten kan sturen, mag alleen de kopie waarvoor `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` geldt berichten versturen die de gedeelde toestand bepalen. Vergelijk bij ontvangst de afzender met `Prop.GetCurrentProp().GetSpawner()`. Het voorbeeld [Dobbelsteen](examples/prop/dice-roller.md) voert beide controles uit.

## Bron [#source]

| Bron | Inhoud |
| --- | --- |
| `NetworkingBindings` | Hostimports |
| `WasmNetworkManager` | Wachtrij, bundeling, netwerkbudgetten en ontvangst |
| `SendType` | Verzendtypen |
| `WasmScripting.Networking` | Gast-API |

## Verwante onderwerpen [#related]

[BufferWriter en BufferReader](api/buffer-reader-writer.md) beschrijft hoe scripts payloads samenstellen en uitlezen. [Gebeurtenissen](events.md) behandelt `OnPlayerJoined` en `OnPlayerLeft`, die bepalen wanneer de huidige toestand opnieuw wordt verstuurd en de rol zo nodig overgaat op een andere speler. [Limieten](limits.md) geeft een overzicht van alle budgetten.
