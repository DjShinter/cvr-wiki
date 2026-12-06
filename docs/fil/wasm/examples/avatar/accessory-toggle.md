---
title: "Avatar: Pag-toggle ng mga accessory"
description: "Dalawang paraan ng pag-toggle ng mga accessory ng avatar sa kasalukuyang build ng laro. Puwedeng gumamit ng toggle sa Advanced Settings na walang script o magkabit ng prop na may script para magpalit ng accessory at makita ng lahat ang parehong resulta."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Sa kasalukuyang build ng laro, walang maipapakita o maitatagong object ang script na nasa mismong avatar, kaya dalawang ibang paraan ng pag-toggle ng accessory ang ipinapakita rito. Para sa paraang walang code, toggle sa Advanced Settings ng `CVR Avatar` ang nagpapakita o nagtatago ng accessory, at ang laro ang nagsi-sync ng pagbabago. Sa paraang may script, nasa prop ang mga accessory at ikinakabit ang prop sa avatar. Nagpapalit ng accessory ang nag-spawn ng prop gamit ang sprint button, at ipinapadala ang napili gamit ang `Reliable`. Kapag saka pa lang nag-load ang kopya ng prop sa ibang client, humihingi ang kopyang iyon ng kasalukuyang state sa nag-spawn.

## Mga limitasyon ng script sa avatar [#why-the-script-is-not-on-the-avatar]

May tatlong limitasyon sa kasalukuyang build ng laro, at sapat na ang alinman sa mga ito upang hindi makapag-toggle ng accessory ang script sa avatar.

Una, dahil walang context ng may-ari ang root ng avatar, naglalabas ng `WasmAccessDeniedException` ang bawat member na nagsasagawa ng pagsusuri ng access. Kasama sa mga iyon ang `GameObject.SetActive`, `Renderer.enabled` at `transform`, kaya hindi mababago ng script ang mga child ng avatar.

Ikalawa, dahil `None` ang ibinabalik ng `WasmUtils.GetOwnerContext()` sa bawat client, hindi nito matutukoy kung ang lokal na manlalaro ang gumagamit ng avatar o nakakakita lang nito. Puwedeng paghambingin ang resulta ng `Avatar.GetCurrentAvatar().GetWearer()` at ang `LocalPlayer.PlayerObject` dahil walang pagsusuri ng access sa dalawang tawag na ito.

Ikatlo, hindi nakakarating sa ibang kopya ng avatar ang mga mensahe mula sa gumagamit nito. Galing sa pangalan ng root object ng bawat VM ang network ID nito. Sa mga client ng ibang manlalaro, nasa ilalim ang avatar ng player object na nakapangalan sa user ID ng gumagamit ng avatar. Sa client ng gumagamit, nasa ilalim ito ng `_PLAYERLOCAL`, kaya iba ang network ID ng kopyang iyon sa ID ng lahat ng ibang kopya. Dala ng mga batch mula sa gumagamit ang naiibang ID na ito, kaya itinatapon ang mga batch sa ibang client o napupunta sa script ng sariling avatar ng tumanggap kung may ganoong script. Nakakapagpalitan pa rin ng mensahe ang mga manlalarong nakakakita sa avatar dahil iisa ang ID ng mga kopya sa kanilang mga client.

Nakalista sa [Mga halimbawa sa context ng avatar](index.md#current-state-on-402-preview3-wasm44) ang lahat ng tawag na gumagana sa avatar.

## Toggle sa Advanced Settings na walang script [#without-a-script-advanced-settings-toggle]

Kung pagpapakita at pagtatago lang ng mga object ang kailangan, sapat na ang toggle sa Advanced Settings. Walang kailangang isulat na code, gaano man karami ang accessory.

Piliin ang root ng avatar, saka buksan ang `CVR Avatar` at i-expand ang **Advanced Settings**. Magdagdag ng entry na may type na **Toggle** at pangalan gaya ng `Hat`. Kung dapat nakatago ang sumbrero sa simula, hayaang naka-off ang **Default Value**. Sa ilalim ng **Autogeneration Options**, idagdag ang sumbrero sa **GameObject Targets**. Ulitin ang pag-set up ng entry para sa bawat accessory, saka pindutin ang **Create Controller** upang maisulat ng CCK ang mga layer at parameter ng Animator.

Lumalabas ang toggle sa Advanced Settings ng avatar sa Quick Menu. Dahil sini-sync ng laro ang parameter, pare-pareho ang state na nakikita ng lahat, pati ng mga manlalarong sumali kalaunan. Kung isang accessory lang ang dapat makita sa bawat pagkakataon, gumamit ng entry na **Dropdown** na may tig-isang opsyon para sa bawat accessory.

## Prop na may script para sa mga accessory [#with-a-script-a-wearable-accessory-prop]

Gumamit ng script kung ang pagpapalit ay kailangang sumunod sa logic, gaya ng pagpindot sa button, paggamit ng timer o pagtugon sa ibang manlalaro. Sa prop, `Self` ang context ng may-ari sa client ng nag-spawn at `Other` sa ibang client. Gumagana rin ang `SetActive` sa mga child ng prop sa bawat client, at iisa ang network ID ng lahat ng kopya ng prop.

### Pag-set up ng hierarchy ng prop sa scene [#scene-setup-prop-hierarchy]

Gumawa ng walang lamang root na may `CVR Spawnable` at gawing mga child nito ang mga accessory (mga sumbrero, salamin at buntot). Hayaang naka-inactive ang mga accessory sa pag-upload dahil ang script ang mag-a-activate sa tumutugma sa kasalukuyang index. Sa root, idagdag ang `CVR Attachment` at itakda ang **Attachment Type** sa Bone at ang **Bone Type** sa Head o sa bone na dapat kabitan ng mga accessory. Lagyan din ang root ng collider at `CVR Pickup Object` upang mahawakan ang prop at mabitawan sa napiling bone. Pagkatapos, idagdag sa root ang `AccessoryToggle` at punan ang `accessories[]`.

Kapag na-spawn na ang prop, hawakan at itapat ito sa bone upang kumabit. Kapag nakakabit na, susundan ng prop ang avatar sa bawat client.

### Pangunahing bahagi ng code [#code-highlights]

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Pagtukoy sa pagpindot sa button [#why-the-press-is-detected-by-hand]

Sa kasalukuyang module ng CCK, parehong nagbabalik ng true ang `WasPressedThisFrame` at `WasReleasedThisFrame` sa bawat pagbabago ng state ng button, sa pagpindot at sa pagbitaw. Kung iyon lang ang pagbabatayan, dalawang beses magpapalit ng accessory sa isang pindot. Kaya iniimbak ng script sa `_wasDown` ang state noong nakaraang frame at nagpapalit lang sa mismong frame ng pagpindot. Ipinaliliwanag ito nang mas detalyado sa [Mga limitasyon ng CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Pagbasa ng input sa client ng nag-spawn [#why-only-the-spawner-reads-input]

Sa bawat VM, mula sa lokal na user ang input na nasa `CVRInput`, kaya sa client ng manlalarong nakakakita sa prop, ang pagpindot ng manlalarong iyon sa sprint button ang mababasa ng script. Agad na natatapos ang `Update` kung iba sa `Self` ang context ng may-ari. Sa client lang ng nag-spawn nakukuha ang value na iyon, kaya tanging ang manlalarong iyon ang makapagpapalit ng accessory.

### Pagsusuri sa nagpadala [#why-verify-the-sender]

Maaaring magpadala ng `MSG_SET_INDEX` ang alinmang client, ngunit tatanggapin lang ito ng bawat kopya ng prop kung ang nagpadala ang manlalarong ibinalik ng `Prop.GetCurrentProp().GetSpawner()`. Sa gayon, hindi mapapalitan ng ibang manlalaro ang mga accessory.

### Kahilingan para sa kasalukuyang state ng prop [#why-viewers-ask-for-the-state]

Kapag may manlalarong sumali kalaunan, saka pa lang maglo-load ang prop sa client ng manlalaro, kaya hindi na naaabutan ng client ang huling broadcast. Upang hindi na tantiyahin ng nag-spawn kung kailan handa nang tumanggap ang bagong client, nagpapadala mula sa `Start` ang kopya ng prop ng `MSG_REQUEST` sa nag-spawn. Sumasagot ang nag-spawn sa humiling na manlalaro lamang. Dahil sa mismong VM ng humihiling na manlalaro galing ang kahilingan, makararating lang ito sa nag-spawn kapag handa na ang VM na tanggapin ang sagot.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Isang beses lang basahin ang context ng may-ari sa `Start` at iyon ang gawing batayan kung tutugon sa input. Gumamit ng `Reliable` sa pagpapadala dahil madaling mapansing may nawalang update sa hitsura ng avatar at magaan lang itong ipadala ulit. Sa bawat `MSG_SET_INDEX`, suriin ang nagpadala at limitahan ang index sa wastong range bago ito gamitin. Dinadala sa runtime ng `[WasmSerialized]` sa `activeIndex` ang panimulang accessory na pinili sa Inspector. Dahil may `[ExternallyVisible]` ang `Cycle`, puwede rin itong tawagin mula sa `CVR Interactable` o sa isang button sa UI ng prop, ngunit ang tawag lang mula sa nag-spawn ang may epekto.

Sa kasalukuyang build ng laro, huwag ilipat ang script sa root ng avatar. Doon, naglalabas ng exception ang `SetActive`, hindi kailanman pumapasa ang pagsusuri sa may-ari at itinatapon ang mga mensahe ng gumagamit ng avatar. Hindi rin puwedeng i-toggle ang mga object sa labas ng prop dahil tinatanggihan ang mga ito sa pagsusuri ng saklaw. Magpadala ng mensahe kung kinakailangan lang. Nagpapadala lang ang script mula sa `Cycle` o bilang tugon sa kahilingan, kaya hindi ito nagpapadala sa bawat `Update`. Iwasan ang `Debug.Log` sa mga bahaging madalas tumakbo dahil bawat log ay isang tawag sa host.

## Validator ng Script [#validator]

I-paste ang script sa [Validator ng Script](../../validator.mdx) at piliin ang context na **Prop**, dahil walang bahagi ng script na para lang sa world. Kapag pinili ang context na **Avatar**, mamarkahan ng validator ang `GameObject.SetActive` bilang tawag na naglalabas ng exception, kaya sa prop nakalagay ang script.

## Mga karagdagang gamit [#extending-it]

Para sa mga outfit na may pangalan, palitan ang `int activeIndex` ng numero ng outfit na tumutukoy sa isang grupo ng mga child. Kung galaw ng kamay ang gagamitin sa pag-toggle, basahin ang `CVRInput.GripLeft` at `CVRInput.GripRight` at tawagin ang `Cycle` kapag tumugma ang input sa napiling kombinasyon. Para may tunog ang bawat accessory, mag-play ng tunog nang isang beses gamit ang child na `AudioSource` sa `Apply`.

## Buong source code [#full-source]

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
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
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## Mga kaugnay na pahina [#related]

Nakasaad sa [Mga halimbawa sa context ng avatar](/wasm/examples/avatar/) kung aling mga tawag ang gumagana sa script ng avatar sa kasalukuyang build, habang saklaw ng [Gabay sa pag-script ng prop](/wasm/prop-scripting/) ang input at ownership ng prop. Gaya ng halimbawang ito, nagsisimula sa kahilingan ang pag-sync sa [Prop na Dice Roller](/wasm/examples/prop/dice-roller/). Ipinaliliwanag sa [CVR Input](../../api/cvr-input.md) ang mga tuntunin sa pagbasa at pagsulat ng input at sa [Mga Pahintulot at Pagkontrol ng Access](../../permissions.md) ang modelo ng access.
