---
title: "06: Counter na naka-sync sa network"
description: "Counter para sa lahat sa instance: may awtoridad ang manlalarong may pinakamababang network ID at nagpapadala ng Reliable update gamit ang BufferWriter."
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "23ef4113ad82"
---

Ginagamit sa halimbawang ito ang Counter para sa mga pag-click at ibinabahagi ang value nito sa lahat ng nasa instance. Isang manlalaro na may awtoridad ang nagbabago ng `count` at nagpapadala nito sa lahat. Inilalapat ng lahat ng iba pang client ang mga update na natatanggap mula sa manlalarong iyon. Ginagamit dito ang `Networking.SendMessage`, `Networking.OnReceiveMessage`, `BufferWriter` at `BufferReader`, pati ang paglipat ng awtoridad kapag umalis ang manlalarong may awtoridad. Para sa world ang halimbawa.

## Pag-set up ng scene [#scene-setup]

Sundin ang pag-set up ng scene sa [02: Counter para sa mga pag-click](02-click-counter.md), na may Canvas na nasa world space, isa o dalawang Button at isang `TextMeshProUGUI` para ipakita ang bilang. Idagdag ang component na `NetworkedCounter` bilang kapalit ng `ClickCounter`. I-drag ang label sa `Display` at ikonekta ang mga button sa `OnClicked` at `OnResetClicked`.

## Code ng script [#code]

Para sa world ang script na ito. Gumagana rin ito sa prop.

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

Maaari rin itong i-download bilang [/assets/examples/06_NetworkedCounter.cs](/assets/examples/06_NetworkedCounter.cs).

## Modelo ng awtoridad [#the-authority-pattern]

Dalawang karaniwang bug sa mga script na gumagamit ng networking ang pagbabago ng state ng lahat ng client, na nauuwi sa magkakasalungat na update at magkakaibang state sa mga client, at ang pagtanggap ng ibang client ng mga update mula sa mga client na walang awtoridad.

Iniiwasan ng script ang dalawang ito sa pamamagitan ng pagpapahintulot sa iisang client na magsulat sa state. Mukhang angkop ang `Networking.GetInstanceOwner()`, pero wala itong ibinabalik na aktuwal na manlalaro sa kasalukuyang build ng laro, kaya hindi kailanman true sa anumang client ang paghahambing nito sa `LocalPlayer.PlayerObject`. Bawat client ang tumutukoy kung sino ang may awtoridad. Sinusuri ng `GetAuthority` ang bawat manlalaro mula sa `Player.GetAllPlayers()` (ang mga remote na manlalaro pati ang lokal na manlalaro) at ibinabalik ang may pinakamababang network ID. Ang server ang nagtatalaga ng mga network ID at pare-pareho ang mga ito sa bawat client, kaya iisang manlalaro ang napipili ng lahat ng client nang walang ipinapadalang mensahe. Nagkakaiba ang pagkakasunod-sunod sa listahan sa bawat client, kaya pinaghahambing ng script ang mga ID sa halip na kunin ang unang entry.

Apat na bahagi ng code ang nakadepende sa modelong ito.

1. Limitado ang pagsusulat sa lokal na state. Agad na natatapos ang `OnClicked` at `OnResetClicked` maliban kung true ang `IsAuthority()`, kaya walang epekto ang pagpindot sa alinmang ibang client.
2. Sinusuri ang mga natatanggap na mensahe. Itinatapon ng `HandleMessage` ang bawat mensaheng may `sender` na iba sa ibinabalik ng `GetAuthority()`. Ang laro mismo ang nagtatakda ng `sender` kaya hindi maaaring magpanggap ang isang client na ibang manlalaro.
3. Nakukuha ng mga bagong sali ang value. Tumatakbo ang `OnPlayerJoined` sa bawat client kapag may sumali (kasama ang sariling client ng bagong saling manlalaro), at ipinapadala ng may awtoridad ang kasalukuyang bilang upang matanggap ito ng bagong sali.
4. Muling nagsi-sync ang bilang sa paglipat ng awtoridad. Tinatawag ng `OnPlayerLeft` ang `IsAuthority(player)` at ipinapasa bilang `ignore` ang umaalis na manlalaro, dahil maaaring nasa listahan pa rin ito habang tumatakbo ang event. Agad na ipinapadala ng client na nagkaroon ng awtoridad ang bilang nito upang iyon din ang maging value sa lahat ng client.

## Pag-pack ng mensahe [#packing-the-message]

Binubuo ang mensahe ng isang byte na tag na sinusundan ng bilang.

```text
[1 byte tag][4 bytes int count]
```

Isinusulat ng `BufferWriter` ang mga primitive na value sa isang byte buffer na hinihiram nito sa shared na pool. Ibinabalik ang buffer matapos maipadala ang mensahe dahil sa deklarasyong `using var`. Ang mga byte lamang na naisulat na ang ipinapadala ng `Networking.SendMessage(BufferWriter, ...)`. Sa client na tumatanggap, binabasa muli ng `BufferReader` ang mga value sa parehong pagkakasunod-sunod mula sa `Span<byte>` na natatanggap ng handler. Naglalabas ng `IndexOutOfRangeException` ang pagbabasa lampas sa dulo ng buffer. Inilalarawan sa [BufferReader at BufferWriter](../api/buffer-reader-writer.md) ang format.

Dahil sa byte na tag, puwedeng palawakin ang protocol nang hindi nasisira ang lumang code. Maaaring gamitin sa mga susunod na mensahe ang `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` at iba pa, at binabalewala ng handler ang mga tag na hindi nito kilala.

## Pagpili ng uri ng pagpapadala [#choosing-a-send-type]

Hiwalay na event ang bawat pagpindot sa button, kaya ipinapasa ng script ang `SendType.Reliable` upang matiyak na matatanggap ng bawat client ang bawat update sa tamang pagkakasunod-sunod. Kapag walang ipinasa na argument, ginagamit ng `SendMessage` ang `SendType.Unreliable`. Para sa tuloy-tuloy na stream, gaya ng posisyon sa bawat frame, angkop ang `Unreliable` o `UnreliableSequenced`.

## Mga limitasyon [#limits]

Iisa ang budget sa pagpapadala ng lahat ng script sa world o sa isang na-spawn na kopya ng prop. Humigit-kumulang 8 KB kada segundo ito, na may mga panandaliang pagtaas hanggang 32 KB. Itinatapon nang walang error ang mensaheng lampas sa 8113 byte. Hindi natatanggap ng nagpapadala ang sarili nitong mensahe maliban kung ipinasa ang `loopback: true`. Nakalista sa [Networking](../networking.md) ang mga limitasyon at patakaran sa pagtukoy ng tatanggap.

## Mga sinusuportahang uri ng content [#where-it-works]

Parehong magagamit ng world at prop ang `Networking`. Sa prop, nakikipagpalitan ng mensahe ang bawat kopya ng parehong na-spawn na prop sa iba pang kopya. Sa avatar, hindi kailanman nakakarating sa ibang manlalaro ang mga mensahe ng gumagamit ng avatar sa kasalukuyang build ng laro ([Mga halimbawa sa context ng avatar](avatar/index.md)).

## Pagsubok sa script [#test-it]

Sa sariling client lamang nilo-load ng Build & Test ang world, kaya i-upload ang world at sumali sa iisang instance mula sa dalawang client (gamit ang isa pang manlalaro o pangalawang account).

1. Mag-click sa parehong client. Iisa lamang sa dalawa, ang may awtoridad, ang nakapagbabago ng bilang, at pareho ang value na ipinapakita ng dalawang label.
2. Pasalihin ang pangatlong manlalaro o sumali muli gamit ang pangalawang client. Agad na ipapakita sa label ng bagong sali ang kasalukuyang bilang.
3. Paalisin ang manlalarong may awtoridad. Magkakaroon ng awtoridad ang natitirang client, mapapanatili ang bilang at gagana na ang pag-click sa client na iyon.

Kung magkaiba ang value sa mga label, suriin ang log ng laro ng bawat client ([Mga log ng laro](/logs/)) kung may mga exception sa `HandleMessage`.

## Mga opsyon sa pagpapalawak ng halimbawa [#extending-it]

Kung may sariling counter ang bawat manlalaro, hindi na kailangan ng awtoridad. Gumamit ng `Dictionary<short, int>` na may key mula sa `Player.GetNetworkId()` at hayaang magpadala ang bawat manlalaro ng sariling value.

Nagpapadala ang script sa lahat kapag may sumali, na maliit lamang ang gastos sa pagpapadala kung isang integer ang laman. Kung mas malaki ang state, ipapadala lamang ng may awtoridad ang `MSG_COUNT` sa `new short[] { player.GetNetworkId() }` sa loob ng `OnPlayerJoined(Player player)`. Maaaring naglo-load pa ang world ng bagong sali sa puntong iyon, kaya sa mas maaasahang bersiyon, ang bagong sali ang humihingi ng value mula sa sariling `Start` nito.

Kung mabilis ang pag-click ng mga manlalaro, magdagdag ng debounce gamit ang `Time.time` upang mabawasan ang bilang ng mensaheng ipinapadala para sa sunod-sunod na pag-click. Para makapag-click ang lahat, hayaang magpadala ang ibang client sa client na may awtoridad ng kahilingang nagsasabing nag-click ang manlalaro. Ilalapat ng may awtoridad ang pagbabago at ipapadala ang resulta.

Nasa [Mga event](../events.md) ang dokumentasyon ng `OnPlayerJoined`, `OnPlayerLeft` at delegate na `Networking.OnReceiveMessage`, at mas detalyadong ipinaliliwanag sa [Networking](../networking.md) ang modelo ng awtoridad.
