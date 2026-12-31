---
title: "Prop na Dice Roller"
description: Prop para sa pag-roll ng dado kung saan ang nag-spawn ang nagro-roll at iisa ang resultang nakikita ng lahat sa instance.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "791d921ed5c1"
---

Dadong may naa-adjust na bilang ng mga mukha ang prop na ito, at isa itong maikling halimbawa ng pagpapanatili ng parehong state ng prop para sa lahat. Ang nag-spawn lamang ang maaaring mag-roll. Ipinapadala ang resulta bilang mensaheng `Reliable`, at mula lamang sa nag-spawn ng prop tumatanggap ng resulta ang bawat kopya. Kapag mas huling nag-load ang kopya ng prop sa client ng isang manlalaro, hinihingi nito sa nag-spawn ang kasalukuyang numero sa ibabaw ng dado.

## Pag-set up ng scene [#scene-setup]

1. Gumawa ng root ng prop na may component na `CVR Spawnable` at idagdag dito ang component na `DiceRoller`.
2. Magdagdag ng `Canvas` sa world space sa ilalim ng root na may `TextMeshProUGUI` para sa numero sa ibabaw ng dado, at i-drag ito sa `Face Label`. Opsyonal ang pangalawang label para sa `Status Label`.
3. Itakda ang `Sides` (default na `6`).
4. Maglagay ng kontrol para sa pag-roll ng manlalaro. Gumamit ng `Button` sa canvas na ang On Click () ay tumatawag sa `Roll()`, o ng `CVR Interactable` sa collider na may action na ang operation na Method Call ay tumatawag sa `DiceRoller.Roll`. Parehong kailangan sa `Roll` ang `public` at `[ExternallyVisible]` (ipinaliliwanag sa [Pag-redirect ng mga UnityEvent](../../unity-events-rewiring.md) kung bakit).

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

Buong pangalan ang ginagamit sa `UnityEngine.Random` dahil saklaw din ng `using System;` ang `System.Random`.

## Protocol ng mga mensahe [#message-protocol]

| Tag | Pangalan | Nagpapadala at tumatanggap | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Mula sa nag-spawn papunta sa lahat o sa isang humiling | Numero sa ibabaw ng dado bilang `int` |
| 2 | `MSG_REQUEST` | Mula sa manlalarong nakakakita sa prop papunta sa nag-spawn | Wala |

## Awtoridad ng nag-spawn [#why-the-spawner-decides]

Nasa scene ng bawat manlalarong nakakakita sa prop ang isang kopya nito, ngunit ang nag-spawn lamang ang dapat magbago ng state. Kung magro-roll nang magkakahiwalay ang bawat client, magkakaiba ang numerong makikita ng lahat. Kapag ang nag-spawn lamang ang nagro-roll at nagpapadala ng resulta, iisa ang nakikita ng lahat. Pinipigilan din ng pagsusuri sa nagpadala sa pagtanggap ng mensahe ang ibang manlalaro na magpanggap na may ibang resulta. Ang laro mismo ang nagtatakda kung sino ang nagpadala ng mensahe, at hindi ito nagmumula sa laman ng mensahe, kaya mapagkakatiwalaan ito.

## Mga manlalarong sumali kalaunan [#late-viewers]

Mas huling naglo-load ang prop sa client ng manlalarong sumali sa instance pagkatapos ng roll kaysa sa client ng nag-spawn, kaya naipadala na ang resulta bago pa umiral ang bagong kopya. Sa halip na tantiyahin kung kailan handa ang bagong kopya, ito mismo ang humihingi ng resulta. Sa `Start`, nagpapadala ang kopyang wala sa client ng nag-spawn ng `MSG_REQUEST` sa network ID ng nag-spawn, na sumasagot ng `MSG_RESULT` para lamang sa nagpadala. Dahil mula sa sariling kopya ng manlalarong nakakakita sa prop ipinapadala ang kahilingan, darating lamang ito kapag tumatakbo na ang kopyang iyon.

## Mga sinusuportahang uri ng content [#where-it-works]

Para sa prop ang script. Wala itong ginagamit na para lamang sa world, kaya maaari rin itong i-build at patakbuhin sa world. Gayunman, sa world, `Any` ang ibinabalik ng `WasmUtils.GetOwnerContext()` at false ang `IsSpawner()` sa bawat client, kaya walang makapagro-roll hangga't hindi pinapalitan ng sariling paraan ng pagtukoy sa may awtoridad ang pagsusuri kung sino ang nag-spawn, gaya ng sa [06: Counter na naka-sync sa network](../06-networked-counter.md). Hindi ito gumagana sa avatar sa kasalukuyang build ng laro ([Mga halimbawa sa context ng avatar](../avatar/index.md)). Sa prop, tumatakbo lamang ito para sa mga manlalarong pinapayagan ng content filter na Scripts na magpatakbo ng script ng prop. Bilang default, ito ang nag-spawn at mga kaibigan nito. Makikita ng iba ang dado nang walang script at hindi sila makakakita ng roll.

## Pagsubok sa script [#test-it]

Hindi nag-spawn ng prop ang Build & Test sa kasalukuyang build ng laro (ipinapakita ng ChilloutVR ang "Loading local test prop" at walang lumilitaw), kaya i-upload ang prop. Sapat na ang pag-spawn nito sa sariling client upang masubok kung gumagana ang pag-roll. Para sa pag-sync, sumali sa parehong instance gamit ang pangalawang client na ang manlalaro ay kaibigan ng nag-spawn, o kung saan nakatakda sa Show ang filter na Scripts para sa mga prop. Kung hindi, walang kopya ng script sa client na iyon.

1. I-spawn ang dado sa unang client at mag-roll. Iisang numero ang makikita sa dalawang client.
2. Mag-roll mula sa pangalawang client. Lalabas sa linya ng status nito ang "only the spawner can roll" at walang magbabago.
3. Ipasali ulit ang pangalawang client. Makikita sa kopya nito ang huling numero pagka-load pa lamang.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Tukuyin kung sino ang nag-spawn gamit ang `WasmUtils.GetOwnerContext()`, at sa bawat natatanggap na `MSG_RESULT`, tiyaking ang nagpadala ang manlalarong ibinabalik ng `Prop.GetCurrentProp().GetSpawner()`. Kapag nilaktawan ang pagsusuring ito sa anumang mensaheng nagbabago ng state, nabibigyan ng pagkakataon ang ibang manlalaro na baguhin ang state. Suriin din ang payload dahil itinatapon ng handler ang mga numerong wala sa `1..sides`. Angkop ang send type na `Reliable` sa mga event na paisa-isang nangyayari gaya ng roll. Manlalaro ang nagpapasimula ng roll kaya magpadala nang isang beses sa bawat roll sa halip na sa bawat `Update`. Sa pagsagot sa kahilingan, itakda ang tatanggap ng tugon gamit ang `new short[] { sender.GetNetworkId() }` sa halip na ipadala ito sa lahat.

Sa client lamang ng nag-spawn gumagana ang `Prop.Destroy()`. Naglalabas ito ng exception sa client ng ibang manlalarong nakakakita sa prop.

Suriin ang mga hangganan ng `Random.Range`. Kasama ang `min` at hindi kasama ang `max` sa overload para sa int, kaya mula 1 hanggang 6 ang ibinabalik ng `Random.Range(1, 7)`. Kaya `sides + 1` ang ginagamit sa halimbawa.

## Validator ng Script [#validator]

I-paste ang script sa [Validator ng Script](../../validator.mdx) at piliin ang context na Prop. Pumapasa rin ang script sa World dahil wala itong ginagamit na para lamang sa world.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Paraan |
| --- | --- |
| Pag-roll ng maraming dado | Mag-roll ng N na dado at ipadala ang mga resulta bilang `byte[]`. Awtomatikong idinadagdag ng `BufferWriter.Write(byte[])` ang haba. |
| Dadong gumagamit ng physics | Sa halip na mag-roll sa isang click, gumamit ng pisikal na dado at basahin ang numero sa ibabaw kapag tumigil na ito sa paggalaw. |
| Animation ng pag-ikot | Pagpalit-palitin ang numero sa label sa loob ng 200 ms bago ipakita ang resulta. |
| Tala ng mga roll | Itago ang huling 10 resulta sa ring buffer at ipakita ang mga ito sa pangalawang label. |

## Buong source code [#full-source]

Para sa prop ang script. Maaari din itong i-download bilang [/assets/examples/prop/DiceRoller.cs](/assets/examples/prop/DiceRoller.cs).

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

Nasa [Context ng prop](/wasm/examples/prop/) ang pangkalahatang saklaw ng script, nasa [Mga Event](../../events.md#prop-events) ang mga signature ng mga event ng prop, at nasa [Networking](../../networking.md) ang mga detalye ng `SendType` at pagtukoy sa mga tatanggap.
