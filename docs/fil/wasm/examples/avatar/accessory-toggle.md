---
title: "Avatar: Pag-toggle ng mga accessory"
description: "Dalawang paraan ng pag-toggle ng mga accessory ng avatar sa kasalukuyang build ng laro: toggle sa Advanced Settings na walang script, o prop na isinusuot at may script na nagpapalit ng accessory at nagsi-sync sa mga client na nagpapatakbo ng script nito."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Ipinapakita sa halimbawang ito kung paano magpakita at magtago ng mga accessory sa avatar, gaya ng sumbrero, salamin at buntot. Sa kasalukuyang build ng laro, hindi ito magagawa ng script sa mismong avatar. Dalawang paraan ang gumagana: toggle sa Advanced Settings ng avatar na walang kailangang code, at prop na isinusuot sa avatar na may script para magpalit ng accessory gamit ang sprint button at mag-sync sa mga client na nagpapatakbo ng script nito.

## Mga limitasyon ng script sa avatar [#why-the-script-is-not-on-the-avatar]

May tatlong hadlang sa pag-toggle ng accessory gamit ang script sa avatar sa kasalukuyang build ng laro. Sapat na ang alinman sa mga ito upang hindi gumana ang script.

Una, pumapalya ang lahat ng tawag na nagbabasa o nagbabago ng Unity object mula sa script sa avatar, kahit sa mga child ng mismong avatar. Naglalabas ng exception ang `GameObject.SetActive`, `Renderer.enabled` at `transform`, at nakasaad sa mensahe ang dahilan, gaya ng `requires Self scope, the target object is ExternalContent.` kapag nagsusulat o `requires Any owner context, this script runs as None.` kapag nagbabasa.

Ikalawa, nagbabalik ang `WasmUtils.GetOwnerContext()` ng `None` sa lahat ng client, kaya hindi nito matutukoy kung ang lokal na manlalaro ang gumagamit ng avatar o nakakakita lamang nito. Para matukoy iyon, puwedeng paghambingin ang `Avatar.GetCurrentAvatar().GetWearer()` at `LocalPlayer.PlayerObject`.

Ikatlo, hindi nakararating ang mga mensahe sa network sa pagitan ng kopya ng avatar sa client ng gumagamit nito at ng mga kopya sa ibang client, sa alinmang direksiyon. Nakapagpapalitan ng mensahe ang mga kopya sa client ng dalawang manlalarong nakakakita sa avatar, ngunit hindi makalahok ang mismong gumagamit ng avatar na dapat magpasya kung aling accessory ang makikita.

Nakalista sa [Mga halimbawa sa context ng avatar](index.md#what-runs-on-an-avatar-today) ang mga tawag na gumagana pa rin sa script sa avatar.

## Toggle sa Advanced Settings na walang script [#without-a-script-advanced-settings-toggle]

Kung pagpapakita at pagtatago lamang ng mga object ang kailangan, gamitin ang paraang ito. Gumagana ito gaano man karami ang accessory, walang kailangang code, at suportado rin ito sa default na branch ng laro.

1. Piliin ang root ng avatar at buksan ang component na `CVR Avatar`.
2. I-expand ang Advanced Settings at magdagdag ng entry. Itakda ang type nito sa Toggle, bigyan ito ng pangalang gaya ng `Hat`, at hayaang naka-off ang Default Value kung dapat nakatago ang sumbrero sa simula.
3. Sa ilalim ng Autogeneration Options, idagdag ang sumbrero sa GameObject Targets.
4. Ulitin para sa bawat accessory, saka pindutin ang Create Controller upang maisulat ng CCK ang mga layer at parameter ng Animator.

Sa laro, makikita ang toggle sa Advanced Settings ng avatar sa Quick Menu. Sini-sync ng laro ang parameter kaya pare-pareho ang state na nakikita ng lahat, pati ng mga manlalarong sumali kalaunan. Kung iisang accessory lang ang dapat makita sa bawat pagkakataon, gumamit ng entry na Dropdown na may tig-isang opsyon para sa bawat accessory.

## Prop na isinusuot at may script para sa mga accessory [#with-a-script-a-wearable-accessory-prop]

Gumamit ng script kung kailangan ng logic, gaya ng pagpapalit ng accessory gamit ang button o timer, o bilang tugon sa ibang manlalaro. Sa prop, gumagana ang lahat ng kailangan para rito. Nagbabalik ang `WasmUtils.GetOwnerContext()` ng `Self` sa client ng nag-spawn at `Other` sa lahat ng ibang client, gumagana ang `SetActive` sa mga child ng mismong prop sa bawat client, at natatanggap ng bawat kopya ng iisang na-spawn na prop ang mga mensaheng ipinapadala ng ibang kopya.

Tanging mga manlalarong pinapahintulutan ng kanilang content filter na Scripts na patakbuhin ang script ng prop ang makakakita sa napiling accessory. Sa default na filter, kasama rito ang nag-spawn at mga kaibigan nito. Walang kopya ng script sa client ng ibang manlalaro, kaya makikita nila ang prop ayon sa orihinal na pagkaka-build nito, na naka-inactive ang lahat ng accessory. Kung dapat makita ng mga manlalarong hindi kaibigan ng nag-spawn ang accessory, gamitin ang toggle sa Advanced Settings na inilarawan sa itaas.

### Pag-set up ng scene (prop) [#scene-setup-prop]

1. Gumawa ng walang lamang GameObject bilang root ng prop at idagdag ang component na `CVR Spawnable`.
2. Ilagay ang mga accessory bilang mga child nito at hayaang naka-inactive ang mga ito. Ang script ang mag-a-activate sa napiling accessory.
3. Idagdag ang `CVR Attachment` sa root. Itakda ang Attachment Type sa Bone, ang Bone Type sa Head (o sa bone na dapat kabitan ng mga accessory) at magtakda ng maliit na Max Attachment Distance upang kumabit lamang ang prop kapag hawak ito malapit sa bone na iyon.
4. Magdagdag ng collider at `CVR Pickup Object` sa root upang mahawakan ang prop.
5. Magdagdag ng `CVR Interactable` na may action para sa trigger na `OnPickupDrop`, kung saan tinatawag ng operation na Method Call ang `CVRAttachment.Attach`, at isa pa para sa `OnPickupGrab` na tumatawag sa `CVRAttachment.DeAttach`. Ipinaliliwanag sa [CVR Attachment](/cck/components/cvr-attachment) ang mga field.
6. Idagdag ang component na `AccessoryToggle` sa root at i-drag ang mga accessory sa `Accessories`. Ang `Active Index` ang tumutukoy sa accessory na makikita sa pag-spawn, kung saan walang ipapakita kapag `-1` ang value.

Kapag na-spawn na ang prop, hawakan ito, itapat sa ulo at bitawan. Mula noon, susundan nito ang avatar sa bawat client.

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

### Manu-manong pagtukoy sa pagpindot [#why-the-press-is-detected-by-hand]

True ang `CVRInput.GetButtonDown` habang nakapindot ang button, samantalang sa `Input.GetButtonDown` ng Unity, true lamang ito sa mismong frame na pinindot ang button. Sa kasalukuyang module ng CCK, parehong nagbabalik ng true ang `CVRInput.WasPressedThisFrame` at `WasReleasedThisFrame` sa bawat pagbabago ng state ng button, sa pagpindot at muli sa pagbitaw, kaya dalawang beses magpapalit ng accessory sa isang pindot. Iniimbak ng script sa `_wasDown` ang state noong nakaraang frame at kumikilos lamang sa mismong frame ng pagpindot. Gayundin ang ginagawa ng `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` kahit walang field. Mas detalyado itong ipinaliliwanag sa [Mga limitasyon ng CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Pagbasa ng input sa client ng nag-spawn [#why-only-the-spawner-reads-input]

Laging mula sa lokal na manlalaro ang input sa `CVRInput`, kaya sa client ng manlalarong nakakakita sa prop, mula sa manlalarong iyon ang pagpindot sa sprint button. Agad na natatapos ang `Update` maliban kung nasa client ng nag-spawn tumatakbo ang script, kaya ang nag-spawn lamang ang may kontrol sa mga accessory.

### Pagsusuri sa nagpadala [#why-verify-the-sender]

Puwedeng magpadala ng `MSG_SET_INDEX` ang alinmang client. Tatanggapin lang ito ng bawat kopya mula sa manlalarong ibinalik ng `Prop.GetCurrentProp().GetSpawner()`, kaya hindi mapapalitan ng ibang manlalaro ang mga accessory.

### Kahilingan para sa kasalukuyang state [#why-viewers-ask-for-the-state]

Kapag sumali kalaunan ang isang manlalaro, saka pa lang maglo-load ang prop sa client nito, kaya hindi na nito aabutan ang huling broadcast. Para hindi na kailangang tantiyahin kung kailan handa ang client, nagpapadala ang kopya nito ng `MSG_REQUEST` sa nag-spawn mula sa `Start`, at sumasagot ang nag-spawn sa humiling lamang. Dahil sa sariling kopya ng manlalaro nanggagaling ang kahilingan, makararating lang ito kapag tumatakbo na ang kopyang iyon at handa nang tumanggap ng sagot.

## Pagsubok sa script [#test-it]

Sa kasalukuyang build ng laro, hindi nag-i-spawn ng prop ang Build & Test (lumalabas ang "Loading local test prop" sa ChilloutVR at walang prop na nakikita), kaya i-upload ang prop. Sapat nang i-spawn at ikabit ito sa lokal na client upang masuri kung nagpapalit ng accessory ang sprint button. Para subukan ang pag-sync, sumali sa isang instance gamit ang pangalawang client (ibang manlalaro o pangalawang account), at i-spawn at ikabit ang prop sa unang client. Kailangang kaibigan ng nag-spawn ang pangalawang manlalaro o naka-set sa Show ang filter na Scripts para sa mga prop sa client nito upang tumakbo ang script ng prop.

1. Pindutin ang sprint sa client ng nag-spawn. Magpapalit ang accessory sa parehong client.
2. Pindutin ang sprint sa pangalawang client. Walang pagbabago dahil input lamang ng nag-spawn ang sinusunod.
3. Paalisin at pasalihin muli ang pangalawang client. Hihingin ng kopya nito ang kasalukuyang accessory at ipapakita iyon.

Kung walang mangyari, buksan ang log ng laro (tingnan ang [Mga log ng laro](/logs/)) at hanapin ang mga exception mula sa script.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Basahin nang isang beses ang context ng may-ari sa `Start` at gawin itong batayan sa pagtugon sa input. Gumamit ng `Reliable` sa pagpapadala dahil madaling mapansin kapag may nawawalang update sa hitsura at magaan lang itong ipadala ulit, suriin ang nagpadala sa bawat `MSG_SET_INDEX` at limitahan ang index sa wastong range bago ito gamitin. Dinadala ng `[WasmSerialized]` sa `activeIndex` ang panimulang accessory na pinili sa Inspector papunta sa laro. Ang `Cycle` ay may `[ExternallyVisible]`, kaya puwede rin itong tawagin ng `CVR Interactable` o button sa UI ng prop, bagaman ang tawag lamang ng nag-spawn ang may epekto.

Huwag ilipat ang script na ito sa root ng avatar sa kasalukuyang build ng laro. Doon, naglalabas ng exception ang `SetActive`, palaging pumapalya ang pagsusuri sa may-ari at walang nakatatanggap ng mga mensahe ng gumagamit ng avatar. Pumapalya rin ang pag-toggle ng mga object sa labas ng prop dahil mga object lamang sa loob ng sariling prop ang mababago ng script. Magpadala ng mensahe kung kinakailangan lamang (mula lamang sa `Cycle` o bilang sagot sa kahilingan nagpapadala ang script, kahit kailan ay hindi sa bawat `Update`) at iwasan ang `Debug.Log` sa code na tumatakbo sa bawat frame.

## Validator ng Script [#validator]

I-paste ang script sa [validator](../../validator.mdx) at piliin ang context na Prop. Walang bahagi rito na para lamang sa world. Kapag lumipat sa context na Avatar, mamarkahan ng validator ang `GameObject.SetActive` bilang tawag na naglalabas ng exception. Ito mismo ang dahilan kung bakit nasa prop ang script.

## Mga karagdagang gamit [#extending-it]

Para sa mga outfit na may pangalan, palitan ang `int activeIndex` ng numero ng outfit na nakatugma sa mga grupo ng child. Para sa toggle gamit ang galaw ng kamay, basahin ang `CVRInput.GripLeft` at `CVRInput.GripRight` at tawagin ang `Cycle` kapag tumugma ang mga ito sa napiling kombinasyon. Para may tunog sa bawat accessory, mag-play ng tunog nang isang beses gamit ang child na `AudioSource` sa `Apply`.

## Buong source code [#full-source]

Para sa prop ang script. Mada-download din ito bilang [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

Nakalista sa [Mga halimbawa sa context ng avatar](/wasm/examples/avatar/) ang mga tawag na gumagana sa kasalukuyan sa script sa avatar, habang tinatalakay sa [Gabay sa pag-script ng prop](/wasm/prop-scripting/) ang input at ownership ng prop. Pareho ang paraan ng pag-sync batay sa kahilingan sa [Dice Roller](/wasm/examples/prop/dice-roller/). Para sa mga tuntunin sa pagbasa at pagsulat ng input, tingnan ang [CVR Input](../../api/cvr-input.md), at para sa modelo ng access, tingnan ang [Mga Pahintulot at Pagkontrol sa Access](../../permissions.md).
