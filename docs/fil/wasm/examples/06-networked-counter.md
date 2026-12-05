---
title: "06: Counter na Naka-sync sa Network"
description: Counter na pare-pareho para sa lahat sa instance. Ang manlalarong may pinakamababang network ID ang may awtoridad at nagpapadala ng mga Reliable na update gamit ang BufferWriter at BufferReader.
tags: [wasm, examples, networking]
source: docs/examples/06_NetworkedCounter.cs
sourceHash: "b8708690e529"
---

Hango ito sa Click Counter, pero iisa ang bilang na nakikita ng lahat sa instance. Iisang manlalaro ang may awtoridad na magbago at mag-broadcast ng `count`. Ina-apply naman ng ibang client ang mga `Reliable` na update mula sa manlalarong iyon. Ginagamit dito ang `Networking.SendMessage`, `Networking.OnReceiveMessage`, pag-pack ng data gamit ang `BufferWriter` / `BufferReader`, at paglipat ng awtoridad sa pamamagitan ng `OnPlayerLeft`.

## Pag-set up ng scene (context ng world)

I-set up ang scene gaya ng sa [02: Click Counter](02-click-counter.md), na may Canvas, isa o dalawang Button at isang `TextMeshProUGUI` na magpapakita ng bilang. Ikabit ang mga button sa `OnClicked` at `OnResetClicked`, tapos idagdag ang component na `NetworkedCounter` kapalit ng `ClickCounter`.

## Code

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

Nasa `examples/06_NetworkedCounter.cs` ang source file.

## Paano pinipili at ginagamit ang awtoridad

Dalawa ang pinakamahirap ayusing bug sa mga script na gumagamit ng network. Kapag lahat puwedeng magbago ng state, puwedeng magbanggaan ang mga update, puwedeng magkakaiba ang state sa bawat client o puwedeng matabunan ng huling update ang mga nauna. Puwede ring tumanggap ang ibang client ng mga di-kailangang broadcast mula sa client na walang awtoridad.

Iniiwasan ng script ang dalawa sa pamamagitan ng pagbibigay ng karapatang magsulat sa iisang manlalaro. Mukhang natural na piliin ang `Networking.GetInstanceOwner()`, pero placeholder ito sa kasalukuyang build ng laro at wala itong ibinabalik na totoong manlalaro. Kaya laging false sa bawat client ang paghahambing nito sa `LocalPlayer.PlayerObject`. Sariling tinutukoy ng bawat client kung sino ang may awtoridad. Iniisa-isa ng `GetAuthority` ang nasa `Player.GetAllPlayers()` (ikaw at ang mga remote na manlalaro) at ibinabalik ang may pinakamababang network ID. Server ang nag-a-assign ng mga network ID at pare-pareho ang mga iyon sa lahat ng client, kaya iisang manlalaro ang napipili kahit walang ipinapadalang mensahe. Puwedeng magkaiba ang ayos ng listahan sa bawat client, kaya kinukumpara ng script ang mga ID imbes na kunin agad ang unang entry.

Apat na bahagi ng code ang umaasa rito.

1. May check bago magbago ng lokal na state. Agad nagre-return ang `OnClicked` at `OnResetClicked` kung false ang `IsAuthority()`, kaya walang epekto ang pagpindot sa ibang client.
2. Sinusuri ang mga natatanggap na mensahe. Binabalewala ng `HandleMessage` ang mensahe kung iba ang `sender` sa ibinalik ng `GetAuthority()`.
3. Natatanggap ng bagong sali ang kasalukuyang bilang. Sa `OnPlayerJoined`, bina-broadcast ito ng may awtoridad para makuha ng kakapasok na manlalaro.
4. Nagre-resync kapag lumipat ang awtoridad. Tinatawag ng `OnPlayerLeft` ang `IsAuthority(player)` at ipinapasa bilang `ignore` ang paalis na manlalaro, dahil puwede pa siyang nasa listahan habang tumatakbo ang event. Agad na nagba-broadcast ulit ang client na nagkaroon ng awtoridad para tumugma ang bilang ng lahat sa value nito.

## Serialization gamit ang BufferWriter at BufferReader

Ganito ang wire format.

```text
[1 byte tag][4 bytes int count]
```

Humihiram ang `BufferWriter` ng array mula sa shared array pool. Dahil sa deklarasyong `using var`, naibabalik ang array matapos maipadala ang mensahe. Ang mga byte lang na naisulat na (`writer.Span`) ang ipinapadala ng `Networking.SendMessage(BufferWriter, ...)`. Sa tumatanggap, ang `BufferReader` ay isang `ref struct` na direktang nagbabasa mula sa `Span<byte>` na ipinasa ng host, kaya walang kailangang kopyahin. Nasa [Buffer Reader at Writer](../api/buffer-reader-writer.md) ang format ng pag-pack ng data.

Dahil sa byte na tag, puwede mong dagdagan ang protocol nang hindi nasisira ang mga parser. Puwedeng gumamit ang mga susunod na mensahe ng `MSG_RESET = 2`, `MSG_SNAPSHOT = 3` at iba pang tag. Binabalewala ng handler ang mga tag na hindi nito kilala.

## Pagpili ng SendType

Hiwa-hiwalay na event ang bawat pindot, kaya `SendType.Reliable` ang ginagamit para matanggap ng bawat client ang lahat ng update ayon sa pagkakasunod. Para sa tuloy-tuloy na stream, gaya ng posisyon sa bawat frame, gamitin ang `SendType.Unreliable` o `SendType.UnreliableSequenced`.

## Modelo ng pahintulot

Walang pagsusuri ng access sa `Networking.SendMessage`, `Networking.OnReceiveMessage`, `Player.GetAllPlayers`, `Player.GetNetworkId` at `LocalPlayer.PlayerObject`. May mga binding ang mga ito para sa mga world at prop. May limitasyon sa dalas ng pagpapadala sa bawat VM. Nasa [Networking](../networking.md) ang mga limitasyon, uri ng pagpapadala at paraan ng pagtukoy sa mga tatanggap.

## Mga puwedeng idagdag

Kung may sariling counter ang bawat manlalaro, puwede itong gumana nang walang iisang may awtoridad. Gumamit ng `Dictionary<short, int>` na may `Player.GetNetworkId()` bilang key at ipa-broadcast sa bawat manlalaro ang sarili niyang value.

Nagba-broadcast ang script sa lahat kapag may sumali. Magaan ito kung iisang integer lang ang ipinapadala. Kung mas malaki ang state, sa `OnPlayerJoined(Player player)` ipadala ng may awtoridad ang `MSG_COUNT` sa `new short[] { player.GetNetworkId() }` lang. Baka naglo-load pa ang world ng bagong sali sa puntong iyon, kaya mas maaasahan kung ang bagong sali ang hihingi ng value mula sa sarili nitong `Start`.

Kung sunod-sunod ang pindot, magdagdag ng debounce gamit ang `Time.time` para mapagsama ang mabilis na mga pindot at mabawasan ang mga mensahe. Para naman sa optimistic UI, hayaang magpadala ang ibang client ng request na nagsasabing pumindot sila. Ia-apply ng may awtoridad ang pindot at iba-broadcast ang resulta.

Nasa [Mga event](../events.md) ang dokumentasyon ng `OnPlayerJoined`, `OnPlayerLeft` at delegate na `Networking.OnReceiveMessage`. Mas detalyado ang paliwanag ng awtoridad sa [Networking](../networking.md).
