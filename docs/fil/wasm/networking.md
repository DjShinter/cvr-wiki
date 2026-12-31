---
title: Networking
description: "Mensaheng byte sa kopya ng WASM script sa ChilloutVR sa ibang client: reliable at unreliable na pagpapadala, limitasyon, awtoridad, mga sumali kalaunan."
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

Sariling kopya ng script ang pinapatakbo ng bawat manlalaro sa instance, at hindi awtomatikong nagsi-sync ang mga pagbabagong ginagawa ng script. Sa `Networking.SendMessage`, nakapagpapadala ang isang kopya ng mga byte sa kaparehong script sa client ng ibang manlalaro. Sa `Networking.OnReceiveMessage` naman natatanggap ang ipinadala ng ibang kopya. Ang creator ang magpapasya kung ano ang ipapadala, kung sino ang may-ari ng bawat bahagi ng state at kung paano makukuha ng manlalarong sumali kalaunan ang kasalukuyang state. Pareho ang paraan sa mga world, prop at avatar at walang kailangang pahintulot, ngunit may problema sa mga avatar na ipinaliliwanag sa [Mga script ng avatar](#avatar-scripts).

## API [#the-api]

Sa laro, mga static na member ng `CVR.Networking` ang mga member na ito, at ang `SendType` ay nasa namespace na `CVR` din. Nasa `WasmScripting` naman ang dalawa sa kopya ng API sa CCK na ginagamit ng Unity sa pag-compile ng mga script. Kaya ilagay ang `using CVR;` at `using WasmScripting;` sa simula ng script na gumagamit ng networking at huwag isama ang buong pangalan ng alinmang namespace sa pagtukoy sa mga type nito.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| Member | Gamit |
| --- | --- |
| `SendMessage` | Inilalagay sa queue ang mga byte na ipapadala sa ibang kopya. Sa overload na may `BufferWriter`, ipinapadala ang naisulat nang data. Walang ibinabalik na value at hindi naglalabas ng exception kapag itinatapon ang mensahe. |
| `OnReceiveMessage` | Tinatawag nang isang beses sa bawat mensaheng dumarating, kasama ang manlalarong nagpadala nito. |
| `WillMessageBeDropped(size)` | `true` kapag masyadong malaki ang mensaheng may `size` na byte o kung magpapalampas ito sa kasalukuyang kapasidad ng queue. |
| `NetworkCloggedPercentage()` | Bahagi ng nagamit na budget para sa burst, mula 0 hanggang 1. |
| `Ping` | Ping ng lokal na client sa server ng laro, sa millisecond. |
| `GetServerStartTime()` | Nagbabalik ng 0 sa kasalukuyang build ng laro. |
| `GetServerUptime()` | Nagbabalik ng kasalukuyang Unix time sa millisecond, batay sa sariling orasan ng bawat manlalaro sa kasalukuyang build ng laro. Kaya walang iisang orasang sinusunod ang lahat ng client. |
| `GetInstanceOwner()` | Placeholder sa kasalukuyang build ng laro. Nagbabalik ito ng object na hindi tumutukoy sa aktuwal na manlalaro. Tingnan ang [Mga paraan ng pagtatalaga ng awtoridad](#authority-patterns). |

Gamitin ang [BufferWriter at BufferReader](api/buffer-reader-writer.md) sa pagbuo at pagbabasa ng mga payload. Ang `BufferWriter.Position` ang bilang ng naisulat na byte. Ang `Length` naman ang laki ng buffer na ginagamit nito, na karaniwang mas malaki, kaya gamitin ang `Position` upang sukatin ang mensahe.

## Pagpapadala at pagtanggap [#sending-and-receiving]

Mag-subscribe sa `Start`, mag-unsubscribe sa `OnDestroy` at magsimula sa isang tag byte sa bawat mensahe upang malaman ng tatanggap kung anong data ang kasunod:

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

Iisang channel ang `OnReceiveMessage` para sa buong content. Natatanggap ng bawat behaviour na naka-subscribe sa isang world ang lahat ng mensaheng dumarating sa world, kaya mahalaga ring gumamit ng tag byte. May sariling channel ang prop o avatar na hiwalay sa channel ng world.

Magagamit lamang ang span na `message` habang tumatakbo ang handler, dahil nire-release ang memory nito kapag bumalik ang handler. Basahin agad ang kailangang data o magpanatili ng kopya gamit ang `message.ToArray()`. Kung naglabas ng exception ang handler, sinasalo ito at isinusulat sa log, at nilalaktawan ang iba pang handler para sa mensaheng iyon. Itinatapon ang mensahe bago makarating sa script kung hindi pa kilala ng tumatanggap na client ang manlalarong nagpadala nito.

## Mga tatanggap ng mensahe [#who-receives-a-message]

Napupunta ang mensahe sa parehong content sa ibang client sa instance. Sa world, sa script ng world ito napupunta, at sa prop, sa mga kopya ng partikular na prop na na-spawn. Magkahiwalay na instance ang dalawang prop na na-spawn mula sa iisang prop at hindi nakatatanggap ng mensahe mula sa isa't isa.

| `playerIds` | Mga tatanggap |
| --- | --- |
| `null` o array na walang laman | Lahat ng ibang manlalaro sa instance na may naka-load na content at nagpapatakbo ng script nito. |
| Mga network ID mula sa `Player.GetNetworkId()` | Ang mga manlalarong iyon lamang. Inaalis muna ang sariling ID ng nagpadala at ang mga ID ng manlalarong wala sa instance. Kung walang matitirang ID, itinatapon ang mensahe. Kapag mahigit 28 ID, nagpapadala ng ilang kopya ng mensahe at bawat kopya ay ibinabawas sa budget. |

Kapag inalis ng content filter na Scripts ang script ng avatar o prop sa isang client, walang kopya ng script na maaaring tumanggap ng mensahe roon kaya wala itong matatanggap (tingnan ang [Mga client na nagpapatakbo ng code](runtime-lifecycle.md#who-runs-your-code)). Gawin ang prop o avatar upang maayos pa rin ang hitsura at paggana nito kahit walang script.

Hindi natatanggap ng kopya sa client ng nagpadala ng script ang mensahe maliban kung ipinasa ang `loopback: true`. Agad na tinatawag ng loopback ang handler sa loob mismo ng `SendMessage`, gamit ang `LocalPlayer.PlayerObject` bilang nagpadala. Ginagawa ito kahit itapon ang mensahe para sa lahat ng ibang manlalaro.

## Reliable at unreliable na pagpapadala [#reliable-or-unreliable]

| `SendType` | Paraan ng pagpapadala sa kasalukuyang build ng laro |
| --- | --- |
| `Reliable` | Reliable na pagpapadala ng laro. Gamitin ito sa mga event at state na kailangang makarating, gaya ng pagpindot sa button, resulta ng round at state para sa bagong sumali. |
| `Unreliable` | Unreliable na pagpapadala, kung saan maaaring mawala ang mensahe. Gamitin ito sa madalas na update kung saan pinapalitan ng susunod na update ang nauna, gaya ng posisyong ipinapadala nang ilang beses bawat segundo. |
| `UnreliableSequenced` | Eksaktong kapareho ng pagpapadala sa `Unreliable`. Walang awtomatikong pagsasaayos ng pagkakasunod-sunod. |

Kung mahalaga ang pagkakasunod-sunod ng data sa unreliable na pagpapadala, maglagay ng counter sa bawat mensahe at balewalain ang anumang mas luma sa natanggap nang data.

## Mga limitasyon sa laki at rate [#size-and-rate-limits]

May sariling budget ang bawat naka-load na kopya ng content, ang world, bawat prop na na-spawn at bawat avatar.

| Limitasyon | Value | Epekto ng paglampas sa limitasyon |
| --- | --- | --- |
| Laki ng mensahe | 8113 byte ng payload | Itinatapon ang mensahe sa pagtawag sa `SendMessage`, nang walang error o linya sa log. |
| Tuloy-tuloy na rate | 8 KB bawat segundo | Naghihintay sa queue ang mga mensahe hanggang magkaroon muli ng puwang. |
| Burst | 32 KB | Ganoon din, pansamantalang humihinto ang pagpapadala hanggang madagdagan ang natitirang budget. |
| Queue | 256 KB | Itinatapon ang mga bagong mensahe sa pagtawag sa `SendMessage`, nang walang abiso. |

Nananatili ang pagkakasunod-sunod ng mga mensaheng naghihintay, kaya naaantala rin ang reliable na event na nakapila sa likod ng maraming update. Masusuri nang maaga ang una at huling hanay ng mga limitasyon gamit ang `WillMessageBeDropped(size)`, ngunit hindi nito sinusuri ang burst. Para rito, subaybayan ang `NetworkCloggedPercentage()` at laktawan ang mga update na hindi kailangan habang mataas ang value. Inaalis din ang laman ng queue kapag nag-disconnect ang client o na-unload ang content.

Panatilihing maliit ang mga mensaheng madalas ipadala at gumamit ng unreliable na mode para sa mga ito. Ipadala ang state kapag nagbago ito sa halip na sa bawat frame, at hatiin ang anumang lampas sa humigit-kumulang 8 KB sa mga bahaging may numero na muling pagdudugtungin ng tatanggap.

## Pagbuo at pagpapadala ng mga batch [#batching-and-flushing]

Inilalagay lamang ng `SendMessage` ang mensahe sa queue. Isang beses bawat network tick (40 beses bawat segundo maliban kung iba ang rate ng instance), ipinapadala ng laro ang laman ng queue. Pinagsasama nito ang magkakasunod na mensahe na pareho ang paraan ng pagpapadala at mga tatanggap sa mga batch na hanggang humigit-kumulang 8 KB. May karagdagang 4 na byte bawat mensahe at 11 byte bawat batch na kasama sa bilang na ibinabawas sa budget.

Para sa parehong content sa ibang client ang bawat batch. Tinutugma ito batay sa pangalan ng root object ng content. Pareho ang root ng world at prop sa lahat ng client, kaya natatagpuan ng mga kopya nito ang isa't isa.

### Mga script ng avatar [#avatar-scripts]

Hindi natatagpuan ng mga kopya ng avatar ang isa't isa sa paraang ito sa kasalukuyang build ng laro. Nasa ilalim ng player object ng gumagamit nito ang avatar. Sa ibang client, user ID ng gumagamit ng avatar ang pangalan ng player object, ngunit `_PLAYERLOCAL` ang pangalan nito sa client ng mismong gumagamit. Kaya iba ang address ng kopya sa client ng gumagamit ng avatar sa address ng lahat ng ibang kopya. Hindi nakararating sa ibang kopya ang mga mensaheng ipinapadala ng avatar mula sa client ng gumagamit nito, at hindi rin nakararating ang mga mensaheng para sa kopya sa client ng gumagamit. Pareho naman ang address ng mga kopya sa client ng dalawang manlalarong nakakakita sa avatar at maaari silang magpalitan ng mensahe.

Pareho ang pangalang ibinibigay ng bawat client sa sarili nitong player object, kaya may ibang napupuntahan ang ipinapadala ng kopya sa client ng gumagamit ng avatar. Sa bawat ibang client, napupunta ang mensahe sa avatar na ginagamit ng manlalaro roon kung may mga script ito, kahit ibang avatar iyon. Kaya maaaring makatanggap ang script ng avatar na naka-subscribe sa `OnReceiveMessage` ng mga mensahe mula sa avatar ng ibang manlalaro. Simulan ang bawat mensahe ng avatar sa tag na tanging ang partikular na avatar ang gumagamit, suriin ang haba at balewalain ang anumang hindi kilalang mensahe. Kung kailangan ng networking sa logic ng avatar, ilagay ito sa prop na sini-spawn ng avatar, gaya ng ginagawa sa halimbawang [Avatar: Pag-toggle ng mga accessory](/wasm/examples/avatar/accessory-toggle/).

## Mga paraan ng pagtatalaga ng awtoridad [#authority-patterns]

Pinakasimpleng pamahalaan ang shared na state kapag iisang manlalaro ang may awtoridad na magsulat nito at binabasa lamang ito ng iba. Sa world, natural na pagpipilian ang may-ari ng instance, ngunit nagbabalik ang `Networking.GetInstanceOwner()` ng object na hindi tumutukoy sa aktuwal na manlalaro sa kasalukuyang build ng laro, kaya false ang `GetInstanceOwner() == LocalPlayer.PlayerObject` sa bawat client. Hindi rin makatutulong ang `OnInstanceOwnerChange` dahil nangyayari lamang ito kapag nagpalit ng may-ari at walang paraan upang malaman ng script kung sino ang may-ari bago iyon.

Ang gumaganang paraan ay hayaang pumili ang bawat client ng iisang manlalarong may awtoridad nang hindi nakikipag-ugnayan sa iba. Kasama sa listahan ng `Player.GetAllPlayers()` ang lahat ng remote na manlalaro at ang lokal na manlalaro, at dahil server ang nagtatalaga ng mga network ID, pareho ang mga ito sa bawat client. Piliin ang manlalarong may pinakamababang network ID upang magkapareho ang resulta sa lahat ng client kahit walang ipinadalang mensahe:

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Suriin ang `IsAuthority()` bago ang bawat pagsulat ng state. Sa tumatanggap na client, tanggapin lamang ang state kapag `sender == GetAuthority()`. Sa `OnPlayerLeft`, maaaring nakalista pa rin ang manlalarong umaalis kaya ipasa siya bilang `ignore`. Kung siya ang may awtoridad, agad na papasa sa pagsusuri ang manlalarong may kasunod na pinakamababang ID at ipapadala nito ang state na hawak nito upang manatiling pareho ang state sa lahat ng client. Magkakaiba sa bawat client ang pagkakasunod-sunod ng mga manlalarong ibinabalik ng `GetAllPlayers()`, kaya huwag ibatay sa posisyon sa listahan ang pagtatalaga ng mga tungkulin gaya ng team o turn. Isaayos ang listahan o ihambing ang mga manlalaro ayon sa network ID.

| Content | Manlalarong dapat may awtoridad | Paraan ng pagsusuri |
| --- | --- | --- |
| World | Manlalarong may pinakamababang network ID | Ang mga helper function sa itaas. |
| Prop | Manlalarong nag-spawn nito | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` sa client ng nag-spawn. Sa pagtanggap ng mensahe, ihambing ang `sender` sa `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | Gumagamit ng avatar, ngunit tingnan ang problema sa avatar na inilarawan sa itaas | `WasmUtils.GetOwnerContext()` ay nagbabalik ng `None` para sa mga avatar sa kasalukuyang build ng laro, kaya ihambing ang `Avatar.GetCurrentAvatar().GetWearer()` sa `LocalPlayer.PlayerObject`. |

May dalawa pang paraang mas angkop sa ilang uri ng state. Kapag sariling entry lamang ang isinusulat ng bawat manlalaro (halimbawa, sariling score o upuan), hindi kailangan ng manlalarong may awtoridad. Ipinapadala ng bawat manlalaro ang sariling value at tinatanggap lamang ng iba ang entry mula sa manlalarong may-ari nito. Kapag mga indibidwal na aksiyon ang ipinapadala ng mga manlalaro ("magdagdag ng isang point"), ipadala ang mga ito sa reliable na mode sa may awtoridad, hayaang ilapat niya ang mga ito ayon sa pagkakasunod-sunod ng pagdating at hayaang ipadala niya ang resulta sa iba. Ganito ang ginagawa sa halimbawa sa dulo ng pahina.

## Mga manlalarong sumali kalaunan [#late-joiners]

Walang muling ipinapadalang lumang mensahe. Ang client na bagong sumali o kopya ng prop na na-load kalaunan ay tatanggap lamang ng mga mensaheng ipinadala matapos itong mag-load, at itinatapon ang mga mensaheng dumarating para sa content na hindi pa na-load ng client. Kaya kailangang may magpadala ng kasalukuyang state kapag may bagong sumali.

Sa world, ginagawa ito ng manlalarong may awtoridad sa `OnPlayerJoined`, na tumatakbo sa bawat client na nasa instance na kapag may bagong sumali, gaya ng ipinapakita ng helper function sa itaas. Sa client ng bagong sumali, kadalasang naglo-load ang kopya ng prop ilang sandali pagkatapos ng pagsali, kaya hindi na nito aabutan ang mensahe. Sa halip, hayaang humingi ng state ang kopyang huling nag-load. Magpadala ng kahilingan mula sa `Start` sa manlalarong nag-spawn ng prop at ipasagot ito sa nagpadala ng kahilingan. Ganito ang ginagawa sa halimbawa ng prop sa ibaba.

## Pagsusuri ng natanggap na mensahe [#checking-what-you-receive]

Maaaring magpadala ng anumang byte ang sinumang nasa instance na may naka-load na content, kaya ituring ang bawat mensahe bilang input na kailangang suriin.

| Dapat suriin | Dahilan |
| --- | --- |
| Nagpadala | Tanggapin lamang ang shared na state mula sa manlalarong may awtoridad o nag-spawn ng prop, at ang sariling entry ng isang manlalaro mula lamang sa mismong manlalarong iyon. |
| Haba at tag | Naglalabas ang `BufferReader` ng `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain.") kapag mas maikli ang mensahe kaysa sa inaasahan. Suriin ang `Remaining` bago magbasa, o ilagay ang mga tawag sa pagbasa sa loob ng `try`/`catch (Exception)`. |
| Bawat value | Limitahan ang mga numero sa range na ginagamit at tanggihan ang mga index na wala sa saklaw ng mga array. Huwag mag-allocate ng mga array o string batay sa bilang mula sa mensahe nang walang limitasyon. |
| Mga pinahihintulutang gawin ng mensahe | Huwag hayaang magbigay ang mensahe ng anumang hindi dapat ipagkaloob sa nagpadala nito. |

## Pagsubok [#testing]

Offline na tumatakbo ang world sa Build & Test. Dinidiskonekta muna ng laro ang client bago i-load ang world at inilalagay ang manlalaro sa lokal na test instance (nakasulat sa mga detalye ng instance ang "You are currently in a local test instance."). Kaya walang ibang makasasali at walang ipinadalang mensahe ang makalalabas sa client. Subukan ang networking sa na-upload na world.

Gumamit ng dalawang client sa iisang instance, na may ibang account sa pangalawang client. Isulat sa log ang bawat pagpapadala at pagtanggap kasama ang network ID ng nagpadala (`sender.GetNetworkId()`). Pagkatapos, subukan ang mga sitwasyong nagdudulot ng problema sa mga script na gumagamit ng networking: pagsali ng manlalaro matapos magbago ang state, pag-alis ng manlalarong may awtoridad, prop na na-spawn bago dumating ang pangalawang client at, para sa mga script ng avatar, kung kasali ba sa pagpapalitan ng mensahe ang kopya sa client ng gumagamit ng avatar.

## Mga halimbawa [#examples]

Nagpapanatili ang script na ito ng world ng iisang shared na score. Maaaring pindutin ng sinumang manlalaro ang button. Inilalapat ng manlalarong may awtoridad ang pagbabago at ipinapadala ang bagong score sa lahat, ibinibigay ang kasalukuyang score sa mga bagong sumali at ipinapasa ang awtoridad kapag umalis siya.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

Sa script na ito ng prop, maaaring magpalit-palit ang manlalarong nag-spawn ng prop sa mga child object nito. Tanging ang kopya sa client ng nag-spawn ang nagbabago sa state, at humihingi ng kasalukuyang state sa nag-spawn ang kopyang huling nag-load.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

Ginagamit sa mga halimbawang [06: Counter na naka-sync sa network](examples/06-networked-counter.md), [Larong turn-based](examples/world/turn-based.md), [RPG na naka-sync sa network](examples/world/networked-rpg.md) at [Prop na Dice Roller](examples/prop/dice-roller.md) ang parehong mga paraan sa mas malalaking script.

## Mga kaugnay na pahina [#related]

Nasa [BufferWriter at BufferReader](api/buffer-reader-writer.md) ang paraan ng pagbuo ng payload, nakalista sa [Mga Event](events.md) ang `OnPlayerJoined` at `OnPlayerLeft`, tinalakay sa [Gabay sa pag-script para sa mga prop](prop-scripting.md) ang manlalarong nag-spawn at ang ibang kopya ng prop, at nakalista sa [Mga limitasyon](limits.md) ang lahat ng budget.
