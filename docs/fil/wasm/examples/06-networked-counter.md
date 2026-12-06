---
title: "06: Counter na naka-sync sa network"
description: Counter na may iisang bilang para sa lahat ng manlalaro sa instance. Ang manlalarong may pinakamababang network ID ang may awtoridad at nagpapadala ng mga Reliable na update na naka-pack gamit ang BufferWriter at BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Pinalalawak ng halimbawang ito ang Counter para sa mga pag-click upang iisang bilang ang makita ng lahat sa instance. Ang manlalarong may awtoridad lang ang nagbabago at nagba-broadcast ng `count`, at inilalapat ng bawat ibang client ang mga `Reliable` na update na natatanggap mula sa manlalarong iyon. Ipinapakita ng script ang pagpapadala at pagtanggap gamit ang `Networking.SendMessage` at `Networking.OnReceiveMessage`, ang pag-pack ng data gamit ang `BufferWriter` / `BufferReader` at ang paglipat ng awtoridad sa `OnPlayerLeft`.

## Pag-set up ng scene sa context ng world [#scene-setup-world-context]

Sundin ang pag-set up ng scene sa [02: Counter para sa mga pag-click](02-click-counter.md). Maglagay ng Canvas, isa o dalawang Button at isang `TextMeshProUGUI` na magpapakita ng bilang. Ikabit ang mga button sa `OnClicked` at `OnResetClicked`, saka idagdag ang component na `NetworkedCounter` kapalit ng `ClickCounter`.

## Halimbawang code [#code]

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;
using CVR;

public partial class NetworkedCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    private const byte MSG_COUNT = 1;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;
        count++;
        Broadcast();
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        if (!IsAuthority()) return;
        count = 0;
        Broadcast();
        Refresh();
    }

    // The authority sends the count to everyone when someone joins, and the next
    // authority takes over (and resends) when the current one leaves.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) Broadcast();
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) Broadcast();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, playerIds: null, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        r.Read(out int newCount);

        Player owner = GetAuthority();
        if (owner == null || sender == null || sender != owner) return;

        count = newCount;
        Refresh();
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Shared clicks: {count}";
    }
}
```

Makikita ang source code ng halimbawa sa `examples/06_NetworkedCounter.cs`.

## Modelo ng awtoridad [#the-authority-pattern]

Sa mga script na gumagamit ng networking, pinakamahirap ayusin ang dalawang bug na kaugnay ng awtoridad. Kapag puwedeng magsulat sa state ang lahat ng client, maaaring magsalungatan ang mga update, magkaiba ang state sa bawat client o mag-unahan ang mga client sa pagsulat hanggang manaig ang huling update. Ang isa pang bug ay kapag tinatanggap ng ibang client ang mga hindi kailangang mensaheng bina-broadcast ng client na walang awtoridad.

Upang maiwasan ang dalawang bug, iisang manlalaro lang ang pinahihintulutang magsulat sa state. Mukhang angkop gamitin ang `Networking.GetInstanceOwner()`, ngunit placeholder ito sa kasalukuyang build ng laro at wala itong ibinabalik na aktuwal na manlalaro, kaya laging false ang resulta kapag inihambing ito sa `LocalPlayer.PlayerObject` sa alinmang client. Bawat client ang tumutukoy kung sino ang may awtoridad. Sinusuri ng `GetAuthority` ang listahan mula sa `Player.GetAllPlayers()`, na kinabibilangan ng mga remote na manlalaro at ng lokal na manlalaro, at ibinabalik ang may pinakamababang network ID. Ang server ang nagtatalaga ng mga network ID at pare-pareho ang mga ito sa lahat ng client, kaya iisang manlalaro ang napipili nang walang ipinadadalang mensahe. Nagkakaiba ang pagkakasunod-sunod sa listahan depende sa client, kaya mga ID ang pinaghahambing ng script sa halip na kunin ang unang entry.

Apat na bahagi ng code ang nakadepende sa kung sino ang may awtoridad.

1. Sa client na may awtoridad lang puwedeng baguhin ang lokal na state. Agad na natatapos ang `OnClicked` at `OnResetClicked` kapag false ang `IsAuthority()`, kaya walang epekto ang pagpindot sa ibang client.
2. Sinusuri ng `HandleMessage` ang bawat natatanggap na mensahe at itinatapon ito kung hindi tugma ang `sender` sa manlalarong ibinalik ng `GetAuthority()`.
3. Sa `OnPlayerJoined`, bina-broadcast ng client na may awtoridad ang kasalukuyang bilang upang matanggap ito ng bagong saling manlalaro.
4. Muling nagsi-sync ang bilang kapag lumipat ang awtoridad. Tinatawag ng `OnPlayerLeft` ang `IsAuthority(player)` at ipinapasa bilang `ignore` ang umaalis na manlalaro dahil maaaring nasa listahan pa rin ito habang tumatakbo ang event. Agad na muling bina-broadcast ng client na nagkaroon ng awtoridad ang sarili nitong value upang iyon din ang maging bilang sa lahat ng client.

## Serialization gamit ang BufferWriter at BufferReader [#serialization-with-bufferwriter-and-bufferreader]

Ito ang wire format ng mensahe.

```text
[1 byte tag][4 bytes int count]
```

Humihiram ang `BufferWriter` ng array mula sa shared na array pool, at ibinabalik ang array matapos maipadala ang mensahe dahil sa deklarasyong `using var`. Ang mga byte lang na naisulat na (`writer.Span`) ang ipinadadala ng `Networking.SendMessage(BufferWriter, ...)`. Sa client na tumatanggap, direktang binabasa ng `BufferReader`, isang `ref struct`, ang `Span<byte>` na ipinapasa ng host kaya walang kinokopyang data. Inilalarawan sa [BufferReader at BufferWriter](../api/buffer-reader-writer.md) ang format ng pag-pack ng data.

Puwedeng palawakin ang protocol nang hindi nasisira ang mga parser dahil isang byte ang nagsisilbing tag. Puwedeng magtakda ng `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` at iba pang tag para sa mga susunod na uri ng mensahe, dahil nilalaktawan ng handler ang mga tag na hindi nito kilala.

## Pagpili ng SendType [#sendtype-choice]

Bawat pagpindot sa button ay isang hiwalay na event, kaya ginagamit ang `SendType.Reliable` upang matanggap ng lahat ng client ang bawat update sa tamang pagkakasunod-sunod. Kung tuloy-tuloy ang stream, gaya ng pagpapadala ng posisyon sa bawat frame, gamitin ang `SendType.Unreliable` o `SendType.UnreliableSequenced`.

## Modelo ng pahintulot [#permission-model]

May mga binding para sa world at prop ang `Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` at `LocalPlayer.PlayerObject`, at wala sa mga ito ang nagsasagawa ng pagsusuri ng access. May limitasyon sa dalas ng pagpapadala sa bawat VM, na nakatala sa [Networking](../networking.md) kasama ng mga uri ng pagpapadala at mga paraan ng pagtukoy sa tatanggap.

## Mga karagdagang gamit [#extending-it]

Kung may sariling counter ang bawat manlalaro, hindi kailangan ang awtoridad. Gumamit ng `Dictionary<short, int>` na ang key ay mula sa `Player.GetNetworkId()` at ipa-broadcast sa bawat manlalaro ang value ng sariling counter.

Kapag may sumali, nagba-broadcast sa lahat ang script. Magaan ito kung isang integer lang ang ipinapadala. Kung mas malaki ang state, gamitin ang `OnPlayerJoined(Player player)` upang mula sa client na may awtoridad ay maipadala ang `MSG_COUNT` sa `new short[] { player.GetNetworkId() }` lamang. Maaaring naglo-load pa ang world sa client ng bagong sali sa puntong iyon, kaya mas maaasahang mula sa sariling `Start` ng client na iyon manggaling ang kahilingan para sa value.

Kung mabilis at sunod-sunod ang pagpindot, magdagdag ng debounce gamit ang `Time.time` upang mapagsama ang mga pindot sa mas kaunting mensahe. Para naman sa optimistic UI, hayaang magpadala ang ibang client ng kahilingan sa client na may awtoridad upang iproseso ang pagpindot. Ilalapat ng client na may awtoridad ang pagbabago at iba-broadcast nito ang resulta.

Tinalakay sa [Mga Event](../events.md) ang `OnPlayerJoined`, `OnPlayerLeft` at ang delegate na `Networking.OnReceiveMessage`, habang mas detalyadong ipinaliliwanag ang modelo ng awtoridad sa [Networking](../networking.md).
