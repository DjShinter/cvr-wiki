---
title: Larong clicker
description: Larong clicker para sa isang manlalaro sa world kung saan naa-unlock ang mga object sa scene sa pag-abot sa takdang bilang ng click.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Ito ay single-player na clicker para sa world. Pinapataas ng isang button ang counter, at sa tuwing naaabot ng counter ang itinakdang bilang, lumilitaw ang katumbas na `GameObject` (pedestal, dekorasyon o pinto). Lokal ang buong state at walang networking kaya may sariling bilang ang bawat manlalaro. Sa Inspector itinatakda ang talahanayan ng mga tier, nasa mga field ang state ng script at nag-a-update lamang ang HUD kapag nagbago ang state. Wala sa script ang para lamang sa world, kaya tumatakbo rin ito sa prop.

## Pag-set up ng scene [#scene-setup]

1. Gumawa ng Canvas sa world space na may dalawang button, Click at Reset, at dalawang `TextMeshProUGUI` na label para sa bilang at pahiwatig.
2. Maglagay ng component na `Clicker` sa isang GameObject sa world at i-drag ang mga label sa `Count Label` at `Hint Label`.
3. Iugnay ang On Click () ng button na Click sa `OnClicked` at ang sa button na Reset sa `OnResetClicked`.
4. Punan ang array na `Tiers`. May `Threshold` ang bawat tier, isang `Unlock` na GameObject na ipapakita at isang `Label` para sa text ng pahiwatig.
5. Itakdang inactive ang mga GameObject ng mga tier. Ina-activate ng script ang mga ito kapag naabot ng counter ang itinakdang bilang sa bawat tier.

## Code ng halimbawa [#code]

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

Maaari din itong i-download bilang [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

Ang `Tier` ay isang `[Serializable]` na struct. Binubuo ng CCK ang code na nagse-save ng mga value nito mula sa Inspector, kaya ideklarang `partial` ang ganitong mga nested na type gaya ng mismong behaviour. Nako-compile pa rin ang script kahit walang `partial`, ngunit walang nabubuong code para sa pag-save ng struct. Kapag may entry na ang `Tiers`, hihinto ang CCK build nang may `InvalidCastException` habang sine-save nito ang mga value mula sa Inspector.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Nagsisimula sa `0` ang `count` sa bawat pag-load. Upang pumili ng panimulang bilang sa Inspector, ideklara ito bilang `[SerializeField] private int count;` dahil hindi ipinapakita ng Unity ang private na field na may `[WasmSerialized]`. Itakda ang mga tier sa Inspector sa halip na buuin ang mga ito sa code sa runtime, dahil ang mismong layunin ng talahanayan ay mailagay ang mga ito gamit ang drag and drop.

Baguhin lamang ang scene kapag nagbago ang tier. Maliit ang overhead ng pag-loop sa array ng mga tier sa bawat click, at tinatawag lamang ang `SetActive` kapag naiiba ang `newUnlocked` sa `unlockedIndex`, kaya isang `SetActive(...)` lamang ang kailangan sa bawat paglipat ng tier sa halip na sa bawat click. Hindi rin kailangan ng `StringBuilder` sa bawat click. Sapat ang isang string interpolation sa bawat event, at kaya pa rin nitong humawak ng libo-libong click bawat segundo.

Upang mapanatili ang data sa pagitan ng mga session, huwag isulat ang `count` sa `FileStorage` sa bawat click. Mag-save kapag nag-reset, kapag may na-unlock o gamit ang timer para sa maikling panahong walang input, gaya ng ginagawa ng [Larong idle](idle.md). Kung walang multiplayer mode, huwag i-sync ang bilang sa network. Karaniwang sariling progreso ng bawat manlalaro ang mga larong clicker, at may mga kaakibat na problema sa ownership ang networking.

## Pagsubok sa script [#test-it]

Gamitin ang Build & Test sa builder ng CCK. Mag-click hanggang lumampas sa unang takdang bilang ang counter at suriing lumilitaw ang object ng unang tier at lumilipat sa susunod na tier ang pahiwatig. Pindutin ang Reset upang muling itago ang lahat. Mula zero ang bilang sa bawat pag-load dahil walang sine-save.

## Validator ng Script [#validator]

I-paste ang `Clicker.cs` sa [Validator ng Script](../../validator.mdx) gamit ang context na **World**. Wala itong ginagamit na para lamang sa world, kaya tatakbo rin ito sa prop.

## Mga posibleng dagdag [#extending-it]

Maaaring magdagdag ng auto-clicker na nagpapataas ng bilang sa paglipas ng oras, gaya ng sa [Larong idle](idle.md). Para magkaroon ng halaga ang upgrade, ibawas ang halaga nito sa `count` kapag na-unlock ang upgrade at ibalik ito kapag nag-reset. Para sa audio feedback, magdagdag ng child na may `AudioSource` at mag-play ng clip sa `OnClicked` (may binding ang `AudioSource.Play()`).

## Buong source code [#full-source]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
