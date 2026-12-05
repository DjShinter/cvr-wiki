---
title: "Prop na Dice Roller"
description: Dice roller na prop na ang nag-spawn lang ang puwedeng mag-roll at iisa ang resultang nakikita ng lahat sa instance.
tags: [wasm, examples, prop]
source: docs/examples/prop/DiceRoller.cs
sourceHash: "4611e5432470"
---

Isa itong prop na dice na puwede mong baguhin ang bilang ng side. Ipinapakita nito kung paano panatilihing pareho ang state ng prop para sa lahat. Ang nag-spawn lang ang puwedeng mag-roll. Ipinapadala ang resulta gamit ang `Reliable`, at tinatanggap lang ng mga nakakakita sa prop ang mga mensahe mula sa nag-spawn nito. Kapag nahuling mag-load ang kopya ng prop sa isang client, hinihingi nito sa nag-spawn ang kasalukuyang numero sa ibabaw ng dice. Gamitin ang `WasmUtils.GetOwnerContext()` para matukoy kung sino ang nag-spawn.

## Pag-set up ng scene (root ng prop)

Kailangan mo ng root na GameObject ng prop na may `DiceRoller` component at child na `TextMeshProUGUI` para sa `faceLabel`, na nagpapakita ng numerong lumabas sa roll. Puwede ka ring magdagdag ng TMP para sa `statusLabel` na magpapakita ng status.

Magdagdag ng `Button` na ang `OnClick ()` ay tumatawag sa `Roll()`, o ng `CVRInteractable` na tumatawag dito sa operation na `MethodCall`. Ang `Roll` ay `public` at `[ExternallyVisible]`, gaya ng kailangan ng mga target ng UnityEvent (ipinapaliwanag ito sa [Pag-redirect ng mga Event ng Unity](../../unity-events-rewiring.md)).

## Mahahalagang bahagi ng code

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

Buong pangalan ang gamit sa `UnityEngine.Random` dahil isinasama rin ng `using System;` ang `System.Random` sa saklaw.

## Protocol ng mensahe

| Tag | Pangalan | Mula kanino, para kanino | Payload |
| --- | --- | --- | --- |
| 1 | `MSG_RESULT` | Mula sa nag-spawn, para sa lahat o sa isang humiling | Numero sa ibabaw ng dice bilang `int` |
| 2 | `MSG_REQUEST` | Mula sa nakakakita sa prop, para sa nag-spawn | Wala |

## Bakit ang nag-spawn ang may awtoridad

May kopya ng prop sa scene ng bawat nakakakita rito, pero ang nag-spawn lang ang dapat magbago ng state nito. Kung kanya-kanyang magro-roll ang mga client, iba-iba ang numerong makikita nila. Kapag ang nag-spawn lang ang nag-roll at nag-broadcast ng resulta, iisa ang makikita ng lahat. Sa pagtanggap, suriin kung sino ang nagpadala para hindi makapagpanggap ang ibang manlalaro na sila ang nag-roll.

## Pag-sync kapag nahuling mag-load ang prop

Kapag may pumasok sa instance pagkatapos ng roll, saka pa lang maglo-load ang kopya niya ng prop. Naipadala na ang resulta bago pa nagkaroon ng VM ang kopyang iyon. Sa `Start`, nagpapadala ang client na hindi nag-spawn ng `MSG_REQUEST` sa network ID ng nag-spawn. Sumasagot ang nag-spawn ng `MSG_RESULT` para lang sa nagpadala ng request. Mismong VM ng humiling ang nagpapadala ng request, kaya handa na itong tumanggap ng sagot pagdating ng request sa nag-spawn.

## Mga tip at karaniwang pagkakamali

Gamitin ang `WasmUtils.GetOwnerContext()` para malaman kung ang client na ito ang nag-spawn. Sa bawat natanggap na `MSG_RESULT`, tiyaking tugma ang nagpadala sa `Prop.GetCurrentProp().GetSpawner()`. Kapag nilaktawan mo ang check sa kahit anong mensaheng nagbabago ng state, mababago ito ng ibang manlalaro. I-validate rin ang payload. Binabalewala ng handler ang mga numerong wala sa `1..sides`. Angkop ang send type na `Reliable` sa mga event na paisa-isa, gaya ng mga roll. Dahil mismong user ang nagti-trigger ng roll, magpadala lang sa mismong roll at iwasang magpadala sa bawat `Update`. Kapag sumasagot ka sa request, gamitin ang `new short[] { sender.GetNetworkId() }` para sa humiling lang mapunta ang sagot.

Kailangan ng `prop.Destroy()` ang context ng may-ari na `Self`. Sa VM ng nag-spawn lang puwedeng tawagin ito. Magti-throw ito ng exception sa client ng ibang nakakakita sa prop.

Tingnan ang mga hangganan ng `Random.Range`. Sa int na overload, kasama ang `min` at hindi kasama ang `max`. Kaya 1 hanggang 6 ang ibinabalik ng `Random.Range(1, 7)`, at `sides + 1` ang gamit sa halimbawa.

## Validator

I-paste ang `DiceRoller.cs` sa [validator](../../validator.mdx) at piliin ang context na **Prop**. Pumapasa rin ang script sa **World** dahil wala itong ginagamit na para lang sa world.

## Mga puwedeng idagdag

| Puwedeng idagdag | Paano |
| --- | --- |
| Roller para sa maraming dice | Mag-roll ng N na dice at ipadala ang mga resulta bilang `byte[]`. Idinadagdag na ng `BufferWriter.Write(byte[])` ang haba. |
| Dice na may physics | Gumamit ng pisikal na dice para sa roll at basahin ang numero sa ibabaw kapag tumigil na ito. |
| Animation ng pag-ikot | Pagpalit-palitin ang numero sa label sa loob ng 200 ms bago ipakita ang resulta. |
| History ng mga roll | Itago ang huling 10 resulta sa ring buffer at ipakita ang mga ito sa pangalawang label. |

## Buong source code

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

## Kaugnay na mga page

Nasa [Context ng Prop](/wasm/examples/prop/) ang kabuuang listahan ng mga kayang gawin ng script at nasa [Mga Event](../../events.md#prop-events) ang mga signature ng prop event. Nasa [Networking](../../networking.md) ang detalye ng `SendType` at kung paano tukuyin ang tatanggap.
