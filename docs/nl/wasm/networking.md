---
title: Netwerkcommunicatie
description: Hoe CVR WASM-scripts berichten als bytes naar andere spelers sturen en hoe het spel die bundelt, begrenst en zo nodig laat vallen.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Met `Networking.SendMessage` stuurt een script berichten naar zijn kopieën op andere clients. De aanroep zet een payload van bytes in de wachtrij voor alle andere spelers of voor een lijst met netwerk-ID's. CVR verpakt de wachtrij van elke VM eenmaal per netwerktick in mod-netwerkberichten. Elke VM krijgt 8 KB/s aan doorlopende bandbreedte, een burstbudget van 32 KB en een wachtrij van 256 KB. De payload van één bericht moet kleiner zijn dan 8113 bytes.

De API zit in beide linkers en is dus beschikbaar voor werelden, props en avatars. In de huidige build bereiken berichten uit de avatarkopie op de client van de speler die de avatar draagt nooit de andere kopieën (zie [Berichten bundelen en versturen](#batching-and-flushing)).

## Gast-API

Aan de gastkant gebruik je `WasmScripting.Networking` (`WasmScripting.Networking`):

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

Voor het inpakken en uitlezen van payloads gebruik je meestal [BufferWriter en BufferReader](api/buffer-reader-writer.md).

## Hostimports

Deze imports zitten allemaal in de module `CVR` en komen uit `NetworkingBindings`. Geen ervan roept `CheckAccess` aan.

| Import | Signatuur | Toelichting |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` is een array met netwerk-ID's van het type `short`. Bij een lengte van 0 gaat het bericht naar alle andere spelers. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Zie [Netwerkbudget](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Geeft in deze build als tijdelijke invulling de ruwe handle `0` terug. De gast krijgt daardoor een `Player`-wrapper zonder bijbehorende speler. Zie [Wie beheert de gedeelde toestand?](#authority-patterns) voor een werkbare aanpak. |
| `Networking_get_Ping_1` | `() -> i32` | Ping van de verbinding met de spelserver, in ms. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Geeft in deze build 0 terug. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | De huidige Unix-tijd in ms min de starttijd. In deze build krijg je dus de huidige Unix-tijd. |

De gastmodule handelt de vlag `loopback` zelf af. De host krijgt die vlag nooit te zien.

## Verzendtypen

De verzendtypen komen uit de enum `SendType`:

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

De host kent twee vormen van bezorging. Met `Reliable` wordt een bericht betrouwbaar bezorgd, bij de andere twee waarden zonder bezorggarantie. Gebruik `Reliable` voor afzonderlijke gebeurtenissen, bijvoorbeeld als een speler een ronde afrondt of een knop indrukt. Gebruik `Unreliable` voor veelvuldige updates waarvan alleen de nieuwste waarde telt. Voeg zelf een volgnummer toe als de volgorde van zulke berichten van belang is.

## Versturen

`WasmNetworkManager.SendMessage` laat een bericht in vier gevallen vallen zonder foutmelding. De client kan op dat moment niets versturen (`TempNetworkManager.CanSendMessage()` is false), de payload met 15 bytes aan headers is groter dan 8128 bytes, de wachtrij van de VM zou boven 262144 bytes uitkomen, of in de opgegeven lijst met ontvangers staat geen enkel ID van een bekende andere speler.

Je eigen client-ID wordt uit de lijst met ontvangers gehaald. Een lijst met meer dan 28 spelers wordt opgesplitst, zodat er meerdere kopieën van het bericht in de wachtrij komen.

## Berichten bundelen en versturen

`FlushMessages` draait in de fase `Initialization` van de Unity-playerloop en doorloopt voor elke VM de volgende stappen:

1. Verlaagt de teller van verzonden bytes met 8192 bytes per seconde.
2. Wacht tot het volgende verzendmoment, `1 / MetaPort.SystemTickRate` seconden na het vorige.
3. Maakt de hele wachtrij leeg als de client niets kan versturen.
4. Voegt opeenvolgende berichten met dezelfde bezorggarantie en dezelfde ontvangers samen tot één bundel van maximaal 8128 bytes (11 bytes voor de bundelheader plus 4 bytes per bericht).
5. Houdt de bundel tegen als de teller door verzending boven 32768 meegetelde bytes zou uitkomen en stopt voor deze tick.

Elke bundel bevat het `NetworkId` van de VM. Op andere clients ontvangt alleen de VM met datzelfde ID de bundel. Het ID is een hash van de naam van het hoofdobject van de content (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` in `Assembly-CSharp.dll`). Bij werelden en props heeft het hoofdobject op elke client dezelfde naam. Hun kopieën krijgen daardoor hetzelfde ID.

Bij avatars komen de ID's in de huidige build niet altijd overeen. Het hoofdobject van een avatar is het spelerobject waar de avatar onder hangt. Op andere clients is dat object vernoemd naar het gebruikers-ID van de speler die de avatar draagt. Op diens eigen client heet het `_PLAYERLOCAL`. Tegen de tijd dat de avatar laadt, is de tag al van `Player` in `LocalPlayer` veranderd. Daardoor volgt het spel nooit het pad dat het gebruikers-ID gebruikt. De eigen kopie krijgt dus een ander netwerk-ID dan alle andere kopieën. Andere clients laten berichten van die eigen kopie vallen, of leveren ze af bij het script op hun eigen avatar als dat er is. Berichten aan de kopie op de client van de speler die de avatar draagt komen nooit aan. De kopieën op de clients van twee andere spelers delen wel een ID en kunnen elkaar bereiken. Heb je netwerkcommunicatie nodig voor je avatarlogica, zet die dan in een gekoppelde prop, zoals in het voorbeeld [Accessoires aan- en uitzetten](/wasm/examples/avatar/accessory-toggle/).

## Ontvangen

Op de ontvangende client zoekt het spel de VM op aan de hand van `NetworkId`. Het zoekt de bijbehorende `Player` voor de afzender op en roept per bericht eenmaal de gastexport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` aan. Die activeert `Networking.OnReceiveMessage` in de gastmodule:

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

De ontvangende client negeert berichten van spelers die hij nog niet kent.

## Netwerkbudget

`WasmNetworkManager` gebruikt deze constanten:

| Constante | Waarde | Betekenis |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Doorlopende verzendsnelheid per VM. |
| `MaxBytesSendSpike` | 32768 | Bovengrens voor de teller van verzonden bytes bij een burst. |
| `MaxBytesQueued` | 262144 | Maximale omvang van de wachtrij per VM. |
| `MaxBatchBytes` | 8128 | Maximale bundelgrootte. De grootste payload van één bericht is 8113 bytes. |

`WillMessageBeDropped(size)` geeft true terug als de wachtrij zou overlopen of als `size + 15 > 8128`. De aanroep laat de teller voor het burstbudget buiten beschouwing. Controleer daarvoor `NetworkCloggedPercentage()` en stuur minder berichten zolang de waarde hoog blijft. Die waarde kan ook boven 1 uitkomen.

Houd berichten die je vaak verstuurt klein en verstuur ze zonder bezorggarantie. Splits gegevens van meer dan ongeveer 8 KB op in delen met een tag, zodat de ontvanger ze weer kan samenvoegen. Sla updates die kunnen wachten over zolang `NetworkCloggedPercentage()` blijft stijgen.

## Ontvangers kiezen

Je spreekt een speler aan met het netwerk-ID van het type `short` dat `Player.GetNetworkId()` teruggeeft. Gebruik `Player.GetAllPlayers()` of `Player.GetRemotePlayers()` om de spelers op te vragen. Bij een lege lijst of null gaat het bericht naar alle andere spelers in de instantie. De afzender ontvangt het eigen bericht alleen als je `loopback: true` meegeeft.

## Wie beheert de gedeelde toestand?

Het eenvoudigste patroon is één beheerder die de gedeelde toestand wijzigt, terwijl iedereen die toestand alleen uitleest. In een wereld ligt de eigenaar van de instantie voor de hand, maar `Networking.GetInstanceOwner()` heeft in de huidige build nog geen echte implementatie. De hostfunctie in `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) geeft de ruwe handle `0` terug. De gast krijgt daardoor een `Player`-wrapper zonder bijbehorende speler. De vergelijking `GetInstanceOwner() == LocalPlayer.PlayerObject` levert op elke client false op. Ook `OnInstanceOwnerChange` geeft pas informatie bij een wissel van eigenaar. Vóór die eerste wissel kan een script niet achterhalen wie de eigenaar is.

Laat elke client zelf dezelfde beheerder kiezen. `Player.GetAllPlayers()` geeft zowel de andere spelers als de lokale speler terug. De server deelt de netwerk-ID's uit, dus die zijn op alle clients gelijk. Kies de speler met het laagste netwerk-ID. Zo komen alle clients bij dezelfde speler uit zonder een bericht te versturen:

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

Controleer `IsAuthority()` vóór elke lokale wijziging. Neem een ontvangen toestand alleen over als `sender == GetAuthority()`. Via `OnPlayerJoined` stuurt de beheerder de huidige toestand naar een speler die erbij komt. Bij `OnPlayerLeft` kan de vertrekkende speler nog in `GetAllPlayers()` staan. Geef die daarom mee als `ignore`. Was die speler de beheerder, dan voldoet de speler met het eerstvolgende netwerk-ID meteen aan de controle en stuurt die de laatst bekende toestand opnieuw naar iedereen. Zo blijven alle clients gelijklopen. `GetAllPlayers()` geeft spelers op elke client in een andere volgorde terug. Sorteer of vergelijk op netwerk-ID als je spelers over teams verdeelt of de beurtvolgorde bepaalt. De voorbeelden [Gesynchroniseerde teller](examples/06-networked-counter.md), [Beurtspel](examples/world/turn-based.md) en [RPG met netwerksynchronisatie](examples/world/networked-rpg.md) werken dit patroon volledig uit.

Bij een prop is de speler die de prop heeft gespawnd de aangewezen eigenaar. Controleer dat met `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` en vergelijk bij ontvangst de afzender met `Prop.GetCurrentProp().GetSpawner()`.

Een tweede patroon is dat elke speler alleen de eigen toestand wijzigt. Dat kost weinig, maar updates kunnen in de verkeerde volgorde aankomen. Stuur daarom een tijdstempel of volgnummer mee. Een derde patroon is om afzonderlijke acties betrouwbaar te versturen en ze op elke client toe te passen.

Prop- en avatarscripts draaien op elke client die de content heeft geladen. Controleer in een propscript `WasmUtils.GetOwnerContext()` als alleen de speler die de prop heeft gespawnd berichten mag sturen. In een avatarscript geeft die aanroep in de huidige build `None` terug. Vergelijk daar `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject`.

## Props

Een prop-VM gebruikt in de huidige build dezelfde `WasmScripting.WasmNetworkManager` en dezelfde constanten als een wereld-VM. De imports voeren geen toegangscontrole uit. Daardoor kunnen zowel de kopie bij de speler die de prop heeft gespawnd als de kopieën bij alle andere spelers berichten versturen.

| Vraag | Antwoord in de huidige build |
| --- | --- |
| Budget | Per VM, dus per geladen instantie van een prop. Je krijgt 8192 bytes per seconde doorlopend, een burstbudget van 32768 bytes, 262144 bytes aan wachtrijruimte en 8113 bytes per bericht. |
| Wie ontvangt het bericht? | Kopieën van dezelfde propinstantie op andere clients. De bundel bevat het `NetworkId` van de VM, een hash van de naam van het hoofdobject van de content. |
| Spelers die later aansluiten | De host houdt geen geschiedenis bij. Een kopie die later laadt, ziet dus alleen berichten die na het laden worden verstuurd. Vraag in `Start` de huidige toestand op bij de speler die de prop heeft gespawnd. |
| De prop verplaatsen | Het spel synchroniseert props via een eigen systeem buiten `WasmNetworkManager`. Dat systeem spreekt dit netwerkbudget niet aan. Het is nog niet bevestigd of dat systeem een hoofdobject synchroniseert dat alleen door een script wordt verplaatst. Makers melden dat het werkt als de prop ook een `CVRParameterStream` uitvoert op de client van de speler die hem heeft gespawnd. Test dit voordat je erop vertrouwt. |
| Berichten die zonder foutmelding wegvallen | `SendMessage` keert zonder foutmelding terug als de client niets kan versturen, het bericht groter is dan 8113 bytes, de wachtrij boven 262144 bytes zou uitkomen of alle opgegeven speler-ID's van jezelf of onbekend zijn. Bij het verbreken van de verbinding wordt de wachtrij leeggemaakt. |

Elke kopie kan berichten versturen. Verstuur een toestand die alle clients moeten overnemen daarom alleen als `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Vergelijk op de ontvangende client de afzender met `Prop.GetCurrentProp().GetSpawner()`. Het voorbeeld [Dobbelsteen](examples/prop/dice-roller.md) doet beide.

## Bron

| Bron | Inhoud |
| --- | --- |
| `NetworkingBindings` | Hostimports |
| `WasmNetworkManager` | Wachtrij, bundelen, budgetten en ontvangst |
| `SendType` | Verzendtypen |
| `WasmScripting.Networking` | Gast-API |

## Zie ook

In [BufferWriter en BufferReader](api/buffer-reader-writer.md) lees je hoe je payloads inpakt. [Gebeurtenissen](events.md) beschrijft `OnPlayerJoined` en `OnPlayerLeft`, waarmee je de overdracht tussen beheerders regelt. In [Limieten](limits.md) staan alle budgetten bij elkaar.
