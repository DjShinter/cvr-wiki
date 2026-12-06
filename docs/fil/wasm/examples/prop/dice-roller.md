---
title: "Prop na Dice Roller"
description: Sa prop na ito, ang nag-spawn lamang ang maaaring mag-roll ng dado at iisa ang resultang nakikita ng lahat sa instance.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Maaaring baguhin ang bilang ng mga mukha ng dado sa prop na ito. Isa itong maikling halimbawa ng pagpapanatili ng iisang state ng prop para sa lahat. Ang nag-spawn lamang ang maaaring mag-roll, at sa `Reliable` ipinapadala ang resulta. Mga mensahe lamang mula sa nag-spawn ang tinatanggap ng client ng bawat manlalarong nakakakita sa prop. Kapag mas huling nag-load ang kopya ng prop sa isang client, hinihingi nito sa nag-spawn ang kasalukuyang numerong nasa ibabaw ng dado. Tinutukoy ng script kung ang lokal na manlalaro ang nag-spawn gamit ang `WasmUtils.GetOwnerContext()`.

## Pag-set up ng scene (root ng prop) [#scene-setup-prop-root]

Sa root na GameObject ng prop, idagdag ang component na `DiceRoller` at gumamit ng child na may `TextMeshProUGUI` para sa `faceLabel`, kung saan lilitaw ang numerong lumabas sa roll. Kung kailangan ng feedback sa manlalaro, maaari ring gumamit ng hiwalay na TMP para sa `statusLabel`.

Magdagdag ng `Button` na ang `OnClick ()` ay tumatawag sa `Roll()`, o gumamit ng `CVRInteractable` at ipadaan ang tawag sa operation na `MethodCall`. Ang method na `Roll` ay kailangang `public` at may `[ExternallyVisible]` upang magamit bilang target ng UnityEvent. Ipinaliliwanag ang kinakailangang ito sa [Pag-redirect ng mga Event ng Unity](../../unity-events-rewiring.md).

## Mahahalagang bahagi ng code [#code-highlights]

```csharp
[ExternallyVisible]
public void Roll()
{
    if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
    int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
    ApplyResult(face);
    SendResult(face, null);
}

private bool IsSpawner()
{
    // Ownership context is "Self" on the spawner's client for prop VMs.
    return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
}
```

Buong pangalan ng type ang ginagamit sa `UnityEngine.Random` dahil sakop din ng `using System;` ang `System.Random`.

## Protocol ng mga mensahe [#message-protocol]

| Tag | Pangalan | Nagpapadala at tumatanggap | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Mula sa nag-spawn papunta sa lahat o sa isang humiling | Numero sa ibabaw ng dado bilang `int` |
| 2 | `MSG_REQUEST` | Mula sa manlalarong nakakakita sa prop papunta sa nag-spawn | Walang payload |

## Awtoridad ng nag-spawn [#why-spawner-authoritative]

May kopya ng prop sa scene ng bawat manlalarong nakakakita rito, pero ang nag-spawn lamang ang dapat magbago ng state. Kung magkakanya-kanya ng roll ang mga client, magkakaiba ang makikita nilang numero. Kapag ang nag-spawn lamang ang nagro-roll at nagbo-broadcast ng resulta, iisa ang numerong nakikita ng lahat. Pinipigilan ng pagsusuri sa nagpadala ang ibang manlalaro na magpadala ng pekeng resulta.

## Muling pag-sync para sa mga manlalarong sumali kalaunan [#late-viewer-re-sync]

Kapag may sumali sa instance pagkatapos ng roll, mas huling naglo-load ang kopya ng prop sa client nito kaysa sa client ng nag-spawn. Na-broadcast na ang resulta bago pa umandar ang VM ng bagong kopya, kaya ang client na nangangailangan ng resulta ang humihingi nito kapag handa nang tumanggap ang VM. Sa `Start`, nagpapadala ang client na hindi nag-spawn ng `MSG_REQUEST` sa network ID ng nag-spawn ng prop. Sumasagot ang nag-spawn ng `MSG_RESULT` sa nagpadala lamang. Dahil sa VM ng humihiling nagmumula ang mensahe, darating lamang ito sa nag-spawn kapag handa nang tumanggap ng sagot ang VM na iyon.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Gamitin ang `WasmUtils.GetOwnerContext()` upang matukoy kung ang lokal na manlalaro ang nag-spawn. Sa bawat natatanggap na `MSG_RESULT`, tiyaking ang manlalarong ibinabalik ng `Prop.GetCurrentProp().GetSpawner()` ang nagpadala. Kapag may mensaheng nakapagbabago ng state nang hindi sinusuri ang nagpadala, maaari itong gamitin ng ibang manlalaro upang baguhin ang state ng prop. Suriin din ang payload dahil itinatapon ng handler ang resultang wala sa `1..sides`. Angkop ang send type na `Reliable` para sa mga event na paisa-isang nangyayari, gaya ng roll. Dahil manlalaro ang nagpapasimula ng roll, magpadala ng isang mensahe sa bawat roll. Iwasang magpadala sa bawat `Update`. Sa pagsagot sa kahilingan, gamitin ang `new short[] { sender.GetNetworkId() }` upang sa humiling lamang ipadala ang tugon.

Kailangan ng `prop.Destroy()` ang context ng may-ari na `Self`, kaya VM lamang ng nag-spawn ang maaaring tumawag dito. Naglalabas ito ng exception sa client ng ibang manlalarong nakakakita sa prop.

Suriin ang mga hangganan ng `Random.Range`. Kasama ang `min` at hindi kasama ang `max` sa overload para sa integer, kaya mula 1 hanggang 6 ang ibinabalik ng `Random.Range(1, 7)`. Ito ang dahilan kung bakit `sides + 1` ang ginagamit sa halimbawa.

## Validator ng Script [#validator]

I-paste ang `DiceRoller.cs` sa [Validator ng Script](../../validator.mdx) at piliin ang context na **Prop**. Pumapasa rin ang script sa **World** dahil wala itong ginagamit na binding na para lamang sa world.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Paraan |
| --- | --- |
| Pag-roll ng maraming dado | Mag-roll ng N na dado at ipadala ang mga resulta bilang `byte[]`. Awtomatikong idinadagdag ng `BufferWriter.Write(byte[])` ang haba ng array. |
| Dadong gumagamit ng physics | Gumamit ng pisikal na dado sa halip na mag-roll sa isang click, at basahin ang numero sa ibabaw kapag tumigil na ang dado. |
| Animation ng pag-ikot | Pagpalit-palitin ang numerong nasa label sa loob ng 200 ms bago ipakita ang resulta. |
| Tala ng mga roll | Itago sa ring buffer ang huling 10 resulta at ipakita ang mga ito sa ikalawang label. |

## Buong source code [#full-source]

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class DiceRoller : WasmBehaviour
{
    public TextMeshProUGUI faceLabel;
    public TextMeshProUGUI statusLabel;
    public int sides = 6;

    [WasmSerialized] private int lastRoll = 0;

    private const byte MSG_RESULT = 1;
    private const byte MSG_REQUEST = 2;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        Refresh();
        // A viewer whose copy of the prop just loaded asks the spawner for the current face.
        if (!IsSpawner()) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    // Called from a Unity Button.onClick on the prop.
    [ExternallyVisible]
    public void Roll()
    {
        if (!IsSpawner()) { SetStatus("only the spawner can roll"); return; }
        int face = UnityEngine.Random.Range(1, Mathf.Max(2, sides + 1));
        ApplyResult(face);
        SendResult(face, null);
    }

    private void ApplyResult(int face)
    {
        lastRoll = face;
        Refresh();
        SetStatus($"rolled {face}");
    }

    private void SendResult(int face, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_RESULT);
        w.Write(face);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (IsSpawner() && lastRoll > 0) SendResult(lastRoll, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_RESULT) return;

        // Accept results only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int face);
        if (face < 1 || face > sides) return;
        ApplyResult(face);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }

    private bool IsSpawner()
    {
        // Ownership context is "Self" on the spawner's client for prop VMs.
        return WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    private void Refresh()
    {
        if (faceLabel != null) faceLabel.text = lastRoll > 0 ? $"{lastRoll}" : "-";
    }

    private void SetStatus(string s)
    {
        if (statusLabel != null) statusLabel.text = s;
    }
}
```

## Mga kaugnay na pahina [#related]

Nasa [Mga halimbawa sa context ng prop](/wasm/examples/prop/) ang pangkalahatang saklaw ng prop script, at nasa [Mga Event](../../events.md#prop-events) ang mga signature ng mga event ng prop. Inilalarawan sa [Networking](../../networking.md) ang `SendType` at kung paano tukuyin ang mga tatanggap.
