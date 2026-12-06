---
title: Larong clicker
description: Sa larong clicker na ito para sa isang manlalaro sa world, may mga object sa scene na naa-unlock sa mga takdang bilang ng click.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Tumataas ang counter sa bawat pindot sa button. Sa tuwing naaabot nito ang isang takdang bilang, lumilitaw ang katumbas na `GameObject`, gaya ng pedestal, dekorasyon o pinto. Dahil lokal ang buong state at walang komunikasyon sa network, may sariling bilang ang bawat manlalaro. Sa Inspector itinatakda ang talahanayan ng mga tier at nasa mga field na may `[WasmSerialized]` ang state. Nag-a-update lamang ang HUD kapag nagbago ang state.

## Pag-set up ng scene [#scene-setup]

Gumawa ng Canvas sa world na may dalawang button, "Click" (itakda ang `onClick` na tumawag sa `OnClicked`) at "Reset" (itakda ang `onClick` na tumawag sa `OnResetClicked`). Magdagdag din ng dalawang `TextMeshProUGUI` na pinangalanang `countLabel` at `hintLabel`.

Idagdag ang component na `Clicker` sa root ng world at i-assign ang dalawang TMP field at punan ang array na `tiers[]` sa Inspector. Sa bawat tier, i-assign ang `GameObject` na ia-activate o ide-deactivate, itakda ang bilang na kailangang maabot at maglagay ng label na madaling basahin. Itakdang inactive sa simula ang mga GameObject ng mga tier upang ang script ang mag-activate sa mga ito sa pag-abot ng kani-kanilang takdang bilang.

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

Makikita ang source file sa `examples/world/Clicker.cs`.

Ang `Tier` ay struct na may `[Serializable]`. Dahil may `GameObject` at `string` ito, gumagawa ang source generator ng CCK ng code para sa serialization nito. Ideklarang `partial` ang ganitong mga nested na type upang maidugtong ang bahaging binuo ng generator.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Panatilihin sa field na `count` ang `[WasmSerialized]` upang magamit sa runtime ang panimulang value mula sa Inspector. Itakda rin sa Inspector ang mga tier dahil ang layunin ng talahanayan ay mailagay ang mga ito gamit ang drag and drop. Mawawala ang bentaheng iyon kung bubuuin ang mga tier sa code sa runtime.

Baguhin lamang ang scene kapag nagbago ang tier. Mababang overhead sa guest ang pag-loop sa array ng mga tier sa bawat click, at tinatawag lamang ang `SetActive` kapag magkaiba ang `newUnlocked` at `unlockedIndex`. Kaya isang `SetActive(...)` lamang ang kailangan sa bawat paglipat ng tier, sa halip na sa bawat click. Hindi rin kailangang gumawa ng `StringBuilder` sa bawat click dahil sapat ang isang string interpolation kada event kahit libo-libo ang click bawat segundo.

Upang mapanatili ang data sa pagitan ng mga session, i-save ang `count` sa `FileStorage` kapag nag-reset, may na-unlock o lumipas ang maikling panahong walang input, gaya ng sa [Larong idle](idle.md). Iwasang magsulat sa bawat click. Gamitin lamang ang pag-sync ng bilang sa network kung may multiplayer mode. Karaniwang para sa bawat manlalaro ang progreso sa clicker, at kapag may pag-sync, kailangan ding pamahalaan ang ownership.

## Validator ng Script [#validator]

I-paste ang `Clicker.cs` sa [Validator ng Script](../../validator.mdx) at piliin ang context na **World**. Tatakbo rin ang script sa prop dahil wala itong ginagamit na para lamang sa world.

## Mga posibleng dagdag [#extending-it]

Maaaring magdagdag ng auto-clicker na kusang nagpapataas ng bilang habang lumilipas ang oras, gaya ng sa [Larong idle](idle.md). Kung may bayad ang upgrade, ibawas ang halaga nito sa `count` kapag na-unlock ang upgrade at ibalik ang ibinawas kapag nag-reset. Para magpatunog sa bawat pindot, magdagdag ng child na may `AudioSource` at magpatugtog ng clip sa `OnClicked` (may binding ang `AudioSource.Play()`).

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
