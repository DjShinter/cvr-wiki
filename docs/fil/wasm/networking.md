---
title: Networking
description: Pagpapadala ng mga mensahe bilang mga byte mula sa mga CVR WASM script patungo sa ibang manlalaro, kasama ang pagbuo ng mga batch, paggamit ng budget at mga dahilan ng pagtatapon ng mensahe.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Sa `Networking.SendMessage`, nakapagpapadala ang isang script ng mensahe sa mga kopya nito sa ibang client. Inilalagay ng function sa queue ang mga byte ng payload para sa lahat ng ibang manlalaro o para sa mga manlalarong nasa listahan ng mga network ID. Kada network tick, binubuo ng CVR ang mga mensahe sa network para sa mga mod mula sa laman ng queue ng bawat VM. Bawat VM ay may tuloy-tuloy na rate na 8 KB/s, hanggang 32 KB kada burst at hanggang 256 KB sa queue. Kailangang mas maliit sa 8113 byte ang bawat mensahe.

Dahil nasa dalawang linker ang API, magagamit ito ng mga script sa world, prop at avatar. Gayunman, sa kasalukuyang build ng laro, hindi nakararating sa ibang kopya ng avatar ang mga mensaheng ipinapadala ng kopyang nasa client ng gumagamit nito (tingnan ang [Pagbuo at pagpapadala ng mga batch](#batching-and-flushing)).

## API ng guest [#guest-api]

Nasa `WasmScripting.Networking` ang API ng guest. Makikita sa ibaba ang mga deklarasyon sa `WasmScripting.Networking`.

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

Karaniwang ginagamit ang [BufferReader at BufferWriter](api/buffer-reader-writer.md) sa pagbuo ng mga payload.

## Mga import ng host [#host-imports]

Nasa module na `CVR` ang lahat ng import mula sa `NetworkingBindings`, at wala sa mga ito ang tumatawag sa `CheckAccess`.

| Import | Signature | Tala |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | Array ng mga network ID ang `ids`, at `short` ang type ng bawat ID. Kapag 0 ang haba ng array, ibino-broadcast ang mensahe. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Tingnan ang [Mga limitasyon sa laki ng mensahe at queue](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Sa build na ito, `0` ang raw na handle na ibinabalik ng placeholder, kaya walang aktuwal na manlalarong tinutukoy ang `Player` wrapper na natatanggap ng guest. Tingnan sa [Mga paraan ng pagtatalaga ng awtoridad](#authority-patterns) kung ano ang magagamit bilang kapalit. |
| `Networking_get_Ping_1` | `() -> i32` | Ping ng koneksiyon sa server ng laro, sa ms. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | 0 ang ibinabalik sa build na ito. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Ibinabawas ang oras ng pagsisimula sa kasalukuyang Unix time sa ms. Sa build na ito, kasalukuyang oras lamang ang resulta. |

Ang guest module mismo ang humahawak sa flag na `loopback`, kaya hindi ito umaabot sa host.

## Mga mode ng pagpapadala [#delivery-modes]

Nakatakda sa enum na `SendType` ang mga mode ng pagpapadala.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Sa host, dalawang uri lamang ang kinikilala. Reliable ang pagpapadala kapag `Reliable` ang mode, samantalang parehong unreliable ang pagpapadala sa dalawa pang mode. Gamitin ang `Reliable` sa mga indibidwal na event gaya ng pagtatapos ng lap o pagpindot ng button, at ang `Unreliable` sa mga madalas na update na pinakabagong value lamang ang kailangan. Kung mahalaga ang pagkakasunod-sunod ng data na ipinadadala sa unreliable na mode, magdagdag ng sequence number sa script.

## Pagpapadala [#sending]

Sa apat na sitwasyon, itinatapon ng `WasmNetworkManager.SendMessage` ang mensahe nang walang abiso. Nangyayari ito kapag hindi makapagpadala ang client sa sandaling iyon (false ang `TempNetworkManager.CanSendMessage()`), kapag higit sa 8128 byte ang payload kasama ang 15 byte para sa mga header, kapag lalampas sa 262144 byte ang queue ng VM kung idaragdag ang mensahe, o kapag walang ID ng kilalang remote na manlalaro sa ibinigay na listahan ng mga tatanggap.

Inaalis sa listahan ng mga tatanggap ang ID ng client na nagpapadala. Kung mahigit 28 manlalaro ang nasa listahan, hinahati ang listahan at naglalagay sa queue ng isang kopya ng mensahe para sa bawat bahagi.

## Pagbuo at pagpapadala ng mga batch [#batching-and-flushing]

Tumatakbo ang `FlushMessages` sa phase na `Initialization` ng player loop ng Unity at sumusunod sa prosesong ito para sa bawat VM.

1. Binabawasan ang bilang sa counter ng mga naipadalang byte sa rate na 8192 byte bawat segundo.
2. Naghihintay hanggang sa oras ng susunod na flush, `1 / MetaPort.SystemTickRate` segundo matapos ang huling flush.
3. Inaalis ang lahat ng laman ng queue kung hindi makapagpadala ang client.
4. Pinagsasama sa isang batch ang magkakasunod na mensahe sa queue kung pareho ang uri ng pagpapadala at ang mga tatanggap, hanggang sa limitasyong 8128 byte (11 byte para sa header ng batch at 4 na byte bawat mensahe).
5. Ipinagpapaliban ang batch at humihinto sa tick na iyon kung lalampas sa 32768 byte ang kabuuang bilang sa counter kapag isinama ang batch.

Kasama sa bawat batch ang `NetworkId` ng VM, kaya sa VM na may katugmang ID lamang ito inihahatid sa ibang client. Hash ng pangalan ng root object ng content ang ID (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` sa `Assembly-CSharp.dll`). Iisa ang pangalan ng root ng isang world o prop sa lahat ng client, kaya tugma ang ID ng mga kopya nito.

Maaaring makalito ang mga nawawalang mensahe ng avatar sa kasalukuyang build ng laro, dahil may mga kopyang magkaiba ang ID. Ang player object na parent ng avatar ang nagsisilbing root nito. Sa ibang client, user ID ng gumagamit ng avatar ang pangalan ng player object, samantalang `_PLAYERLOCAL` ang pangalan nito sa client ng mismong gumagamit. Sa client na iyon, nagbago na ang tag ng player object mula `Player` tungong `LocalPlayer` bago pa mag-load ang avatar, kaya hindi nadaraanan ang branch ng code na gumagamit ng user ID. Dahil dito, iba ang ID ng kopyang nasa client ng gumagamit sa ID ng lahat ng ibang kopya.

Itinatapon ng ibang client ang mga mensaheng galing sa kopya ng gumagamit ng avatar, o kaya ay napupunta ang mga mensahe sa script ng sariling avatar ng tatanggap, kung mayroon nito. Hindi rin nakararating ang mga mensaheng para sa kopyang nasa client ng gumagamit. Magkatugma naman ang ID ng dalawang kopya sa mga client ng mga manlalarong nakakakita sa avatar, kaya nakapagpapalitan ang mga ito ng mensahe. Kung kailangan ng networking sa logic ng avatar, ilagay ang logic sa isang prop na nakakabit sa avatar, gaya sa halimbawang [Avatar: Pag-toggle ng mga accessory](/wasm/examples/avatar/accessory-toggle/).

## Pagtanggap [#receiving]

Sa tumatanggap na client, hinahanap ng laro ang VM batay sa `NetworkId` at tinutukoy kung aling `Player` ang nagpadala. Pagkatapos, tinatawag nito nang isang beses bawat mensahe ang guest export na `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`, na nagti-trigger ng `Networking.OnReceiveMessage` sa guest.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Hindi pinoproseso ng tumatanggap na client ang mga mensaheng galing sa manlalarong hindi pa nito kilala.

## Mga limitasyon sa laki ng mensahe at queue [#size-budget]

Nakatakda sa mga constant ng `WasmNetworkManager` ang mga limitasyon.

| Constant | Value | Kahulugan |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Tuloy-tuloy na rate ng pagpapadala bawat VM |
| `MaxBytesSendSpike` | 32768 | Pinakamataas na bilang sa counter ng mga naipadalang byte kapag may burst |
| `MaxBytesQueued` | 262144 | Pinakamaraming byte sa queue ng bawat VM |
| `MaxBatchBytes` | 8128 | Pinakamalaking batch, na may hanggang 8113 byte para sa isang payload |

True ang ibinabalik ng `WillMessageBeDropped(size)` kung lalampas sa limitasyon ang queue o kung `size + 15 > 8128`. Hindi sinusuri ng function na ito ang counter para sa burst. Para masubaybayan ang counter, tingnan ang `NetworkCloggedPercentage()` at bawasan ang pagpapadala habang mataas ang value. Maaaring lumampas sa 1 ang value dahil hindi ito nililimitahan sa 1.

Panatilihing maliit ang mga mensaheng madalas ipadala at gumamit ng unreliable na mode para sa mga ito. Kung lampas sa humigit-kumulang 8 KB ang mensahe, hatiin ito sa mga bahaging may tag upang mapagdugtong muli ng tatanggap. Laktawan ang mga update na hindi kailangan habang tumataas ang `NetworkCloggedPercentage()`.

## Pagpili ng mga tatanggap [#addressing]

Tinutukoy ang mga tatanggap sa pamamagitan ng network ID na may type na `short` mula sa `Player.GetNetworkId()`. Makukuha ang listahan ng mga manlalaro gamit ang `Player.GetAllPlayers()` o `Player.GetRemotePlayers()`. Kapag walang laman o null ang listahan ng mga ID, ibino-broadcast ang mensahe sa lahat ng ibang manlalaro sa instance. Matatanggap lamang ng nagpadala ang sarili nitong mensahe kapag ipinasa ang `loopback: true`.

## Mga paraan ng pagtatalaga ng awtoridad [#authority-patterns]

Sa pinakasimpleng paraan, iisang manlalaro ang may awtoridad na magsulat sa shared na state at binabasa lamang ito ng iba. Sa isang world, natural na pagpipilian ang may-ari ng instance, ngunit placeholder ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro. Ang host function sa `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) ay nagbabalik ng raw na handle na `0`, kaya walang aktuwal na manlalarong tinutukoy ang `Player` wrapper na natatanggap ng guest. Dahil dito, palaging false ang `GetInstanceOwner() == LocalPlayer.PlayerObject` sa anumang client. Sa `OnInstanceOwnerChange` naman, saka lamang malalaman ng script kung sino ang may-ari kapag nagpalit na ng may-ari ang instance.

Maaaring tukuyin ng bawat client ang iisang manlalarong may awtoridad nang hindi nakikipag-ugnayan sa ibang client. Kasama sa listahan ng `Player.GetAllPlayers()` ang mga remote na manlalaro at ang lokal na manlalaro, at dahil server ang nagtatalaga ng mga network ID, pareho ang mga ID sa lahat ng client. Kapag pinili ang manlalarong may pinakamababang network ID, iisa ang magiging resulta sa lahat ng client kahit walang mensaheng ipinadala.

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

Kailangang true ang `IsAuthority()` sa tuwing magsusulat ng state sa lokal na client, at sa tumatanggap na client, tanggapin lamang ang state kapag `sender == GetAuthority()`. Sa `OnPlayerJoined` ipinapadala ng manlalarong may awtoridad ang kasalukuyang state sa manlalarong bagong sumali. Sa `OnPlayerLeft`, maaaring nakalista pa rin sa `GetAllPlayers()` ang manlalarong umaalis, kaya ipasa ang manlalarong iyon bilang `ignore`. Kung siya ang may awtoridad, agad na papasa sa pagsusuri ang may kasunod na pinakamababang ID at muling ibo-broadcast ang state na hawak nito upang manatiling pareho ang state sa lahat ng client.

Iba-iba sa bawat client ang pagkakasunod-sunod ng mga manlalarong ibinabalik ng `GetAllPlayers()`, kaya huwag ibatay sa posisyon sa listahan ang pagtatalaga ng team o ang pagkakasunod-sunod ng mga turn. Isaayos ang listahan o ihambing ang mga manlalaro ayon sa network ID. Makikita ang buong paraan sa mga halimbawang [06: Counter na naka-sync sa network](examples/06-networked-counter.md), [Larong turn-based](examples/world/turn-based.md) at [RPG na naka-sync sa network](examples/world/networked-rpg.md).

Sa prop, sapat nang kilalaning may-ari ang manlalarong nag-spawn nito. Suriin kung `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, at sa tumatanggap na client, ihambing ang nagpadala sa `Prop.GetCurrentProp().GetSpawner()`.

Sa ikalawang paraan, sariling state lamang ang isinusulat ng bawat manlalaro. Magaan ito, ngunit maaaring magdatingan ang mga update sa ibang pagkakasunod-sunod, kaya isama ang timestamp o sequence number. Sa ikatlong paraan, ipadala ang mga indibidwal na aksiyon sa reliable na mode at hayaang ilapat ng bawat client ang mga natanggap na aksiyon.

Sa alinmang paraan, tumatakbo ang mga script ng prop at avatar sa bawat client na nag-load ng content. Kung sa prop ay ang nag-spawn lamang ang dapat magpadala, suriin ang `WasmUtils.GetOwnerContext()`. Sa avatar, `None` ang ibinabalik ng function na iyon sa kasalukuyang build ng laro, kaya ihambing ang `Avatar.GetCurrentAvatar().GetWearer()` sa `LocalPlayer.PlayerObject`.

## Mga prop [#props]

Iisa ang daloy ng networking para sa prop at world sa kasalukuyang build ng laro. Pareho ang mga constant at ang code ng `WasmScripting.WasmNetworkManager` na ginagamit ng mga VM ng prop at world. Dahil walang import na sumusuri ng access, maaaring magpadala kapwa ang kopya sa client ng nag-spawn at ang bawat kopya sa mga client ng mga manlalarong nakakakita sa prop.

| Tanong | Sagot sa kasalukuyang build ng laro |
| --- | --- |
| Budget | May sariling budget ang bawat VM, kaya may hiwalay na budget ang bawat naka-load na instance ng prop. Ang tuloy-tuloy na rate ay 8192 byte bawat segundo, na may hanggang 32768 byte kada burst, 262144 byte sa queue at 8113 byte bawat mensahe. |
| Mga tatanggap | Mga kopya ng iisang instance ng prop sa ibang client. Kasama sa batch ang `NetworkId` ng VM, na hash ng pangalan ng root ng content. |
| Mga manlalarong sumali kalaunan | Walang muling ipinapadalang mensahe dahil walang iniimbak na history ang host. Tanging mga mensaheng ipinadala matapos mag-load ang kopya ang matatanggap nito. Sa `Start`, humingi ng state sa manlalarong nag-spawn ng prop. |
| Paggalaw ng prop | May sariling sistema ang laro para sa pag-sync ng prop, na hindi dumaraan sa `WasmNetworkManager` at hindi gumagamit ng budget na ito. Hindi pa kumpirmado kung nasasaklaw ng sistema ang paggalaw ng root kapag script lamang ang gumagalaw dito. Ayon sa mga creator, nagsi-sync ang paggalaw kapag nagpapatakbo rin ang prop ng `CVRParameterStream` sa client ng nag-spawn, kaya subukan muna ang pag-sync bago ito asahan. |
| Pagtatapon ng mensahe nang walang abiso | Nagtatapos ang `SendMessage` nang walang error kung hindi makapagpadala ang client, kung higit sa 8113 byte ang mensahe, kung lalampas sa 262144 byte ang queue, o kung ID lamang ng lokal na manlalaro o mga hindi kilalang ID ang nasa listahan. Inaalis ang laman ng queue kapag naputol ang koneksiyon. |

Dahil maaaring magpadala ang bawat kopya, suriin muna kung `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` bago magpadala ng mensaheng dapat manggaling sa may awtoridad. Sa tumatanggap na client, ihambing ang nagpadala sa `Prop.GetCurrentProp().GetSpawner()`. Makikita ang dalawang pagsusuring ito sa halimbawang [Prop na Dice Roller](examples/prop/dice-roller.md).

## Pinagmulan [#source]

| Pinagmulan | Nilalaman |
| --- | --- |
| `NetworkingBindings` | Mga import ng host |
| `WasmNetworkManager` | Queue, pagbuo ng mga batch, mga budget at daloy ng pagtanggap |
| `SendType` | Mga mode ng pagpapadala |
| `WasmScripting.Networking` | API ng guest |

## Mga kaugnay na pahina [#related]

Nasa [BufferReader at BufferWriter](api/buffer-reader-writer.md) ang paraan ng pagbuo ng payload. Nakalista sa [Mga Event](events.md) ang `OnPlayerJoined` at `OnPlayerLeft` na ginagamit sa paglilipat ng awtoridad, at nasa [Mga limitasyon](limits.md) ang lahat ng budget.
