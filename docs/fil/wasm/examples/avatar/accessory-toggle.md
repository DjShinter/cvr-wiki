---
title: "Avatar: Pag-toggle ng Accessory"
description: "Dalawang paraan para mag-toggle ng mga accessory ng avatar sa kasalukuyang build ng laro. Gumamit ng toggle sa Advanced Settings na walang script, o ng nasusuot na prop na may script na nagpapalit ng accessory at nagsi-sync nito sa lahat ng nakakakita."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Sa kasalukuyang build ng laro, walang kayang ipakita o itago ang script na nasa mismong avatar. Ipinapakita rito ang dalawang paraang gumagana ngayon. Kung walang code, toggle sa Advanced Settings ng component na `CVR Avatar` ang nagpapalit ng accessory at ang laro ang nagsi-sync nito. Kung may code, ilagay ang mga accessory sa prop na kumakabit sa avatar mo. Kapag ikaw ang nag-spawn ng prop, pindutin ang sprint button para lumipat sa susunod na accessory. Ipinapadala ang pinili gamit ang `Reliable`. Kapag may kopyang huling nag-load, hihingin nito sa nag-spawn ang kasalukuyang state.

## Bakit nasa prop ang script

Tatlong limitasyon sa kasalukuyang build ng laro ang pumipigil sa avatar script na mag-toggle ng mga accessory. Sapat na ang kahit isa sa mga ito para pumalya ang toggle.

Una, walang context ng may-ari ang root ng avatar. Kaya nagti-throw ng `WasmAccessDeniedException` ang bawat miyembrong nagsasagawa ng pagsusuri ng access. Sinusuri ang `GameObject.SetActive`, `Renderer.enabled` at `transform`, kaya walang mababagong sariling child ang script.

Pangalawa, `None` ang ibinabalik ng `WasmUtils.GetOwnerContext()` sa bawat client, kaya wala itong maitutulong para matukoy kung sino ang may suot ng avatar. Gumagana ang paghahambing ng `Avatar.GetCurrentAvatar().GetWearer()` at `LocalPlayer.PlayerObject` dahil parehong walang pagsusuri ng access ang mga tawag na iyon.

Pangatlo, hindi nakakarating sa ibang kopya ng avatar ang mga mensahe mula sa nakasuot nito. Nakukuha ng bawat VM ang network ID mula sa pangalan ng root object nito. Sa ibang client, nasa ilalim ang avatar mo ng player object na ipinangalan sa user ID mo. Sa sarili mong client, nasa ilalim ito ng `_PLAYERLOCAL`, kaya iba ang ID ng kopya mo sa ID ng mga kopya ng iba. Dala ng mga batch na ipinapadala ng nakasuot ang ID na iyon. Binabalewala ang mga batch sa ibang client o napupunta ang mga ito sa script ng sariling avatar ng tumanggap, kung mayroon siya. Nakakapagpadala pa rin ng mensahe sa isa't isa ang mga nakakakita sa avatar dahil pare-pareho ang ID ng mga kopya nila.

Nasa [Mga Halimbawa para sa Context ng Avatar](index.md#current-state-on-402-preview3-wasm44) ang lahat ng tawag na gumagana sa avatar.

## Toggle sa Advanced Settings na walang script

Gamitin ito kung gusto mo lang magpakita at magtago ng mga object. Gumagana ito kahit ilan pa ang accessory at wala kang kailangang isulat na code.

Piliin ang root ng avatar at buksan ang component na `CVR Avatar`. I-expand ang **Advanced Settings** at magdagdag ng entry. Itakda ang type sa **Toggle**, bigyan ito ng pangalan gaya ng `Hat` at hayaang naka-off ang **Default Value** kung dapat nakatago ang sumbrero sa simula. Sa ilalim ng **Autogeneration Options**, idagdag ang sumbrero sa **GameObject Targets**. Ulitin ito sa bawat accessory, tapos pindutin ang **Create Controller** para gawin ng CCK ang mga layer at parameter ng Animator.

Sa laro, makikita mo ang toggle sa Advanced Settings ng avatar sa Quick Menu. Sini-sync ng laro ang parameter, kaya pare-pareho ang nakikita ng lahat, pati ng mga manlalarong nahuling sumali. Kung dapat isa lang ang nakikitang accessory sa bawat pagkakataon, gumamit ng **Dropdown** na may isang option para sa bawat accessory.

## Nasusuot na accessory prop na may script

Gumamit ng script kung kailangan mo ng logic, gaya ng pagpapalit gamit ang button o timer, o pag-react sa ibang manlalaro. Sa prop, `Self` ang context ng may-ari sa client ng nag-spawn at `Other` sa ibang client. Gumagana ang `SetActive` sa sariling mga child ng prop sa bawat client, at iisa ang network ID ng lahat ng kopya nito.

### Pag-set up ng scene (hierarchy ng prop)

Gumawa ng bakanteng root na may component na `CVR Spawnable` at ilagay sa ilalim nito bilang mga child ang mga accessory (sumbrero, salamin o buntot). Hayaang naka-inactive ang mga ito sa pag-upload dahil ang script ang mag-a-activate ng accessory na tumutugma sa napiling index. Magdagdag ng `CVR Attachment` sa root, itakda ang **Attachment Type** sa Bone at ang **Bone Type** sa Head (o sa bone na dapat kabitan ng mga accessory), at lagyan ito ng collider at `CVR Pickup Object` para mahawakan mo ito at mabitawan sa bone na iyon. Idagdag ang component na `AccessoryToggle` sa root at punan ang `accessories[]`.

Pagka-spawn ng prop, hawakan ito at ilapit sa bone para kumabit. Mula roon, susunod ito sa avatar mo sa bawat client.

### Mahahalagang bahagi ng code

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

### Bakit mismong script ang sumusuri sa pagpindot

Sa kasalukuyang module ng CCK, parehong nagbabalik ng true ang `WasPressedThisFrame` at `WasReleasedThisFrame` tuwing nagbabago ang state ng button, sa pagpindot at ulit sa pagbitaw. Kaya dalawang beses magpapalit ng accessory sa isang tap. Itinatago ng script sa `_wasDown` ang state noong nakaraang frame at kumikilos lang sa frame kung kailan pinindot ang button. Mas detalyado ito sa [Mga limitasyon ng CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Bakit ang nag-spawn lang ang nagbabasa ng input

Sa bawat VM, hawak ng `CVRInput` ang input ng user sa client na iyon. Kaya sa client ng ibang nakakakita sa avatar, sa user na iyon galing ang pagpindot sa sprint. Agad nagre-return ang `Update` kung iba sa `Self` ang context ng may-ari. Sa client lang ng nag-spawn pumapasa ang check na iyon, kaya ikaw lang ang may kontrol sa mga accessory.

### Bakit sinusuri ang nagpadala

Kahit anong client ay puwedeng magpadala ng `MSG_SET_INDEX`. Tinatanggap lang ito ng bawat kopya kung galing ito sa `Prop.GetCurrentProp().GetSpawner()`, kaya hindi mapapalitan ng ibang manlalaro ang mga accessory mo.

### Bakit humihingi ng state ang mga nakakakita sa prop

Kung may nahuling sumali, malalampasan niya ang huli mong broadcast dahil saka pa lang maglo-load ang prop sa client niya. Mula sa `Start`, nagpapadala ang kopya niya ng `MSG_REQUEST` sa nag-spawn. Sa manlalarong humingi lang ipinapadala ang sagot. Galing mismo sa VM ng manlalaro ang request, kaya makakarating lang ito kapag kaya na ng VM na iyon na tumanggap ng sagot.

## Mga tip at karaniwang pagkakamali

Basahin nang isang beses ang context ng may-ari sa `Start` at gamitin ito para matukoy kung kikilos sa input. Gumamit ng `Reliable` sa pagpapadala dahil madaling mapansin kapag may nawalang cosmetic update at magaan lang itong ipadala ulit. Suriin ang nagpadala sa bawat `MSG_SET_INDEX` at limitahan ang index sa tamang range bago mo gamitin. Dahil sa `[WasmSerialized]` sa `activeIndex`, dala hanggang runtime ang panimulang accessory na pinili mo sa Inspector. May `[ExternallyVisible]` ang `Cycle`, kaya puwede rin itong tawagin ng `CVR Interactable` o ng button sa UI ng prop. Ang tawag lang ng nag-spawn ang may epekto.

Iwan sa prop ang script sa kasalukuyang build ng laro. Sa root ng avatar, nagti-throw ng exception ang `SetActive`, laging bagsak ang pagsusuri sa may-ari at binabalewala ang mga mensahe ng nakasuot. Pumapalya rin ang pag-toggle ng object sa labas ng prop dahil tinatanggihan ito ng pagsusuri ng saklaw. Bawasan ang pagpapadala. Nagpapadala lang ang script mula sa `Cycle` at bilang sagot sa request, kaya walang padala sa bawat `Update`. Iwasan ang `Debug.Log` sa code na madalas tumakbo dahil host call ang bawat log.

## Validator

I-paste ang script sa [validator](../../validator.mdx) at piliin ang context na **Prop**. Walang bahagi ng script na para lang sa world. Kung lilipat ka sa context na **Avatar**, mamarkahan ng validator ang `GameObject.SetActive` bilang tawag na nagti-throw ng exception. Kaya nasa prop ang script.

## Mga puwedeng idagdag

Para sa mga outfit na may pangalan, palitan ang `int activeIndex` ng numero ng outfit na nakatugma sa mga grupo ng child. Para sa toggle gamit ang galaw ng kamay, basahin ang `CVRInput.GripLeft` at `CVRInput.GripRight` at tawagin ang `Cycle` sa kombinasyong pipiliin mo. Para may tunog ang bawat accessory, mag-play ng one-shot na child na `AudioSource` sa `Apply`.

## Buong source code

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

## Kaugnay na dokumentasyon

Nasa [Mga Halimbawa para sa Context ng Avatar](/wasm/examples/avatar/) ang mga tawag na gumagana ngayon sa avatar script. Tinatalakay sa [Gabay sa Pag-script ng Prop](/wasm/prop-scripting/) ang input at pagmamay-ari ng prop. Ganito rin ang pag-sync sa [Dice Roller](/wasm/examples/prop/dice-roller/), kung saan humihingi muna ng state ang client. Nasa [CVR Input](../../api/cvr-input.md) ang mga tuntunin sa pagbasa at pagsulat ng input, at nasa [Mga pahintulot](../../permissions.md) ang modelo ng access.
