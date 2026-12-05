---
title: Networking
description: Paano nagpapadala ng mensaheng binubuo ng mga byte ang mga CVR WASM script sa ibang manlalaro, at paano pinagba-batch, nililimitahan at dini-drop ng laro ang mga mensaheng iyon.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Gamitin ang `Networking.SendMessage` para makipag-usap ang script mo sa mga kopya nito sa ibang client. Inilalagay nito sa queue ang payload na binubuo ng mga byte para sa lahat ng ibang manlalaro o para sa isang listahan ng kanilang mga network ID. Bawat network tick, pinagsasama ng CVR ang laman ng queue ng bawat VM sa mga mensahe sa network para sa mga mod. Bawat VM ay may tuloy-tuloy na rate na 8 KB/s, burst na 32 KB, at queue na 256 KB. Kailangang mas mababa sa 8113 byte ang bawat mensahe.

Nasa parehong linker ang API, kaya magagamit ito ng mga world, prop at avatar. Sa kasalukuyang build ng laro, hindi nakakarating sa ibang kopya ng avatar ang mga mensahe mula sa kopyang nasa client ng gumagamit ng avatar (tingnan ang [Pagbuo at pagpapadala ng mga batch](#batching-and-flushing)).

## API ng guest

Nasa `WasmScripting.Networking` (`WasmScripting.Networking`) ang API ng guest.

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

Karaniwang ginagamit ang [BufferWriter at BufferReader](api/buffer-reader-writer.md) para i-pack ang mga payload.

## Mga import ng host

Nasa module na `CVR` ang lahat ng ito at galing sa `NetworkingBindings`. Wala sa mga ito ang tumatawag sa `CheckAccess`.

| Import | Signature | Tala |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | Ang `ids` ay array ng mga network ID na may type na `short`. Kapag 0 ang haba, magba-broadcast ito. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Tingnan ang [Mga limitasyon sa laki](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Placeholder ito na nagbabalik ng raw na handle na `0` sa build na ito. Ang nakukuha ng guest ay `Player` wrapper na walang tinutukoy na totoong manlalaro. Tingnan ang [Mga paraan ng pagpili ng awtoridad](#authority-patterns) para sa puwede mong gamitin. |
| `Networking_get_Ping_1` | `() -> i32` | Ping sa ms ng koneksiyon sa server ng laro. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Nagbabalik ng 0 sa build na ito. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Kasalukuyang Unix time sa ms na binawasan ng oras ng pagsisimula. Kasalukuyang oras lang ang resulta sa build na ito. |

Sa loob ng guest module pinoproseso ang flag na `loopback`, kaya hindi ito nakikita ng host.

## Mga mode ng pagpapadala

Galing sa enum na `SendType` ang mga mode.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Dalawang mode lang ang pinagkaiba ng host. Ipinapadala ang `Reliable` gamit ang reliable na pagpapadala, at parehong gumagamit ng unreliable na pagpapadala ang dalawa pa. Gamitin ang `Reliable` para sa mga event na paisa-isang nangyayari, gaya ng pagtatapos ng lap o pagpindot ng button. Gamitin ang `Unreliable` para sa state na madalas magbago at pinakabagong value lang ang kailangan. Magdagdag ng sarili mong sequence number kung mahalaga ang pagkakasunod-sunod ng unreliable na data.

## Pagpapadala

Tahimik na dini-drop ng `WasmNetworkManager.SendMessage` ang mensahe sa apat na sitwasyon. Maaaring hindi makapagpadala ang client sa sandaling iyon (false ang `TempNetworkManager.CanSendMessage()`), lumampas sa 8128 byte ang payload kasama ang 15 byte ng mga header, lumampas sa 262144 byte ang queue ng VM kapag idinagdag ang mensahe, o wala sa ibinigay na listahan ng mga target ang ID ng kilalang remote na manlalaro.

Tinatanggal ang sarili mong client ID sa listahan ng mga target. Kapag higit sa 28 manlalaro ang nasa listahan, hinahati ito sa ilang kopya ng mensahe sa queue.

## Pagbuo at pagpapadala ng mga batch

Tumatakbo ang `FlushMessages` sa phase na `Initialization` ng player loop ng Unity. Ganito ang ginagawa nito para sa bawat VM.

1. Binabawasan nito ang counter ng mga naipadalang byte sa rate na 8192 byte bawat segundo.
2. Hinihintay nito ang susunod na flush, `1 / MetaPort.SystemTickRate` segundo mula sa nakaraang flush.
3. Nililinis nito ang buong queue kung hindi makapagpadala ang client.
4. Pinagsasama nito sa iisang batch ang magkakasunod na mensahe sa queue na pareho ang reliability at mga target, hanggang 8128 byte (11 byte para sa header ng batch at 4 na byte bawat mensahe).
5. Pinipigil nito ang batch kung lalampas sa 32768 byte ang bibilangin sa counter at humihinto ito para sa tick na iyon.

Dala ng bawat batch ang `NetworkId` ng VM at sa VM lang na may parehong ID ito makakarating sa ibang client. Hash ng pangalan ng root object ng content ang ID (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` sa `Assembly-CSharp.dll`). Pareho ang pangalan ng root ng mga world at prop sa lahat ng client, kaya tugma ang mga kopya nila.

Sa kasalukuyang build ng laro, magkaiba ang ID ng avatar sa client ng gumagamit nito at sa mga client ng nakakakita rito. Ang root ng avatar ay ang parent nitong player object. Sa ibang client, user ID ng gumagamit ng avatar ang pangalan ng object na iyon. Sa sarili niyang client, `_PLAYERLOCAL` ang pangalan, at pag-load ng avatar ay napalitan na mula `Player` tungong `LocalPlayer` ang tag nito. Kaya hindi dumadaan ang code sa branch na gumagamit ng user ID. Dini-drop ng ibang client ang mga mensahe mula sa avatar ng gumagamit (o nakakarating ang mga ito sa sariling avatar script ng tatanggap, kung mayroon siya nito). Hindi rin nakakarating ang mga mensaheng ipinadala sa kopyang nasa client ng gumagamit. Pareho naman ang ID ng dalawang kopya sa mga client ng mga nakakakita sa avatar, kaya nakakapagpalitan sila ng mensahe. Kung kailangan mo ng avatar logic na gumagamit ng networking, ilagay ito sa nakakabit na prop, gaya ng ginawa sa halimbawang [Pag-toggle ng Accessory](/wasm/examples/avatar/accessory-toggle/).

## Pagtanggap

Sa client na tumatanggap, hinahanap ng laro ang VM gamit ang `NetworkId`, kinukuha ang katumbas na `Player` ng nagpadala, at tinatawag ang guest export na `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` nang isang beses bawat mensahe. Tina-trigger ng export na iyon ang `Networking.OnReceiveMessage` sa guest.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Binabalewala ang mga mensahe mula sa manlalarong hindi pa kilala ng client na tumatanggap.

## Mga limitasyon sa laki

Ito ang mga constant sa `WasmNetworkManager`.

| Constant | Value | Kahulugan |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Tuloy-tuloy na rate bawat VM |
| `MaxBytesSendSpike` | 32768 | Limitasyon sa burst para sa counter ng mga naipadalang byte |
| `MaxBytesQueued` | 262144 | Limitasyon sa queue bawat VM |
| `MaxBatchBytes` | 8128 | Pinakamalaking batch. Hanggang 8113 byte ang isang payload. |

Nagbabalik ng true ang `WillMessageBeDropped(size)` kung lalampas sa limitasyon ang queue o kung `size + 15 > 8128`. Para masuri ang burst counter, tingnan ang `NetworkCloggedPercentage()` at bawasan ang pagpapadala habang mataas ito (puwedeng lumampas sa 1 ang value).

Panatilihing maliit at unreliable ang mga mensaheng madalas ipadala. Hatiin ang anumang lampas sa humigit-kumulang 8 KB sa mga pirasong may tag na puwedeng buuin ulit ng tatanggap. Laktawan ang mga update na hindi kailangan habang tumataas ang `NetworkCloggedPercentage()`.

## Pagpili ng mga tatanggap

Gamitin ang network ID na may type na `short` mula sa `Player.GetNetworkId()` para tukuyin ang mga tatanggap. Makukuha mo ang listahan ng mga manlalaro sa `Player.GetAllPlayers()` o `Player.GetRemotePlayers()`. Kapag walang laman o null ang listahan ng mga ID, ipapadala ang mensahe sa lahat ng ibang manlalaro sa instance. Ipasa ang `loopback: true` kung gusto mong matanggap din ng nagpadala ang sarili niyang mensahe.

## Mga paraan ng pagpili ng awtoridad

Ang pinakasimpleng paraan ay pumili ng iisang awtoridad na magsusulat sa shared na state habang binabasa lang ito ng iba. Sa world, karaniwang maiisip mo agad ang may-ari ng instance, pero placeholder ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Nagbabalik ang host function sa `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) ng raw na handle na `0`, kaya ang nakukuha ng guest ay `Player` wrapper na walang tinutukoy na totoong manlalaro. Palaging false ang `GetInstanceOwner() == LocalPlayer.PlayerObject` sa lahat ng client. Sa `OnInstanceOwnerChange`, malalaman lang ng script kung sino ang may-ari kapag nagbago na ito.

Puwedeng pumili ang bawat client ng iisang awtoridad nang sarili nito. Inililista ng `Player.GetAllPlayers()` ang mga remote na manlalaro pati ang lokal na manlalaro. Ang server ang nag-a-assign ng mga network ID, kaya pareho ang mga ito sa lahat ng client. Piliin ang manlalarong may pinakamababang network ID para magkasundo ang lahat ng client kahit walang ipinadalang mensahe.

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

Gamitin ang `IsAuthority()` bilang kondisyon sa bawat lokal na pagsulat ng state. Sa tumatanggap na client, tanggapin lang ang state kapag `sender == GetAuthority()`. Sa `OnPlayerJoined` ipinapadala ng awtoridad ang kasalukuyang state sa bagong pasok. Sa `OnPlayerLeft`, maaaring nasa listahan pa rin ng `GetAllPlayers()` ang umaalis na manlalaro, kaya ipasa siya bilang `ignore`. Kung siya ang dating awtoridad, papasa agad sa pagsusuri ang manlalarong may susunod na pinakamababang ID at iba-broadcast ulit ang state na hawak niya. Sa ganitong paraan, pareho pa rin ang state ng lahat. Iba-iba ang pagkakasunod-sunod ng mga manlalarong ibinabalik ng `GetAllPlayers()` sa bawat client. Para magtakda ng team o pagkakasunod-sunod ng mga turn, mag-sort o maghambing ayon sa network ID. Makikita ang buong paraan sa mga halimbawang [Counter na Gumagamit ng Networking](examples/06-networked-counter.md), [Turn-Based na Laro](examples/world/turn-based.md) at [RPG na Gumagamit ng Networking](examples/world/networked-rpg.md).

Sa prop, ang nag-spawn nito ang may-ari. Suriin ito gamit ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Sa tumatanggap na client, ihambing ang nagpadala sa `Prop.GetCurrentProp().GetSpawner()`.

Sa pangalawang paraan, sariling state lang ang sinusulat ng bawat manlalaro. Magaan ito, pero puwedeng magdatingan nang wala sa ayos ang mga update, kaya isama ang timestamp o sequence number. Sa pangatlong paraan, ipadala ang bawat aksiyon gamit ang reliable na pagpapadala at hayaang ang bawat client ang magpatupad nito.

Anuman ang piliin mo, tatakbo ang mga prop at avatar script sa bawat client na nakapag-load ng content. Sa prop, suriin ang `WasmUtils.GetOwnerContext()` kung ang nag-spawn lang ang dapat magpadala. Sa avatar, `None` ang ibinabalik ng tawag na iyon sa kasalukuyang build ng laro, kaya ihambing ang `Avatar.GetCurrentAvatar().GetWearer()` sa `LocalPlayer.PlayerObject`.

## Mga prop

Pareho ang daloy ng networking para sa prop at world sa kasalukuyang build ng laro. Parehong code ng `WasmScripting.WasmNetworkManager` at parehong mga constant ang ginagamit ng mga VM nila. Dahil walang import na nagsasagawa ng pagsusuri ng access, puwedeng magpadala ang kopya ng nag-spawn at ang bawat kopya sa mga client na nakakakita sa prop.

| Tanong | Sagot sa kasalukuyang build ng laro |
| --- | --- |
| Budget | Bawat VM ang bilang, kaya may sariling budget ang bawat naka-load na instance ng prop. Tuloy-tuloy na 8192 byte bawat segundo, burst na 32768 byte, hanggang 262144 byte sa queue, at 8113 byte bawat mensahe. |
| Sino ang tumatanggap | Mga kopya ng parehong prop instance sa ibang client (dala ng batch ang `NetworkId` ng VM, na hash ng pangalan ng root ng content). |
| Mga manlalarong nahuling pumasok | Walang iniimbak na history ang host, kaya mga mensaheng ipinadala pagkatapos mag-load ng kopya ang makikita nito. Hingin ang kasalukuyang state sa nag-spawn sa loob ng `Start`. |
| Paggalaw ng prop | Hiwalay na sistema ang built-in na pag-sync ng prop ng laro. May sarili itong daloy at hindi ito dumadaan sa `WasmNetworkManager` o gumagamit ng budget na ito. Hindi pa kumpirmado kung nasasagap nito ang paggalaw ng root kapag script lang ang gumagalaw dito. Ayon sa ilang creator, nagsi-sync ito kapag nagpapatakbo rin ang prop ng `CVRParameterStream` sa client ng nag-spawn. Subukan mo muna bago umasa rito. |
| Tahimik na pag-drop | Bumabalik ang `SendMessage` nang walang error kapag hindi makapagpadala ang client, lampas sa 8113 byte ang mensahe, lalampas sa 262144 byte ang queue, o sarili mong ID o mga hindi kilalang ID lang ang nasa listahan. Nililinis ang queue kapag naputol ang koneksiyon. |

Dahil puwedeng magpadala ang bawat kopya, gamitin ang `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` bilang kondisyon sa pagpapadala ng mga mensahe mula sa awtoridad. Sa tumatanggap na client, ihambing ang nagpadala sa `Prop.GetCurrentProp().GetSpawner()`. Pareho itong ginagawa ng halimbawang [Pag-roll ng Dice](examples/prop/dice-roller.md).

## Source

| Source | Nilalaman |
| --- | --- |
| `NetworkingBindings` | Mga import ng host |
| `WasmNetworkManager` | Queue, batching, mga budget at daloy ng pagtanggap |
| `SendType` | Mga mode ng pagpapadala |
| `WasmScripting.Networking` | API ng guest |

## Kaugnay na mga page

Ipinapakita ng [BufferWriter at BufferReader](api/buffer-reader-writer.md) kung paano mag-pack ng payload. Nakalista sa [Mga Event](events.md) ang `OnPlayerJoined` at `OnPlayerLeft`, na ginagamit sa paglilipat ng awtoridad. Nasa [Mga Limitasyon](limits.md) ang lahat ng budget.
