---
title: Larong Clicker
description: Larong clicker para sa isang manlalaro kung saan may mga object sa scene na naa-unlock kapag naabot ang takdang bilang ng click.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Tumataas ang counter sa bawat pindot sa button. Sa tuwing naaabot nito ang isang takdang bilang, lumilitaw ang katumbas na `GameObject` gaya ng pedestal, dekorasyon o pinto. Lokal ang buong state at walang networking, kaya may sariling bilang ang bawat manlalaro. Nasa Inspector ang setup ng table ng mga tier, nasa mga field na `[WasmSerialized]` ang state, at nag-a-update lang ang HUD kapag nagbago ang state.

## Pag-set up ng scene

Gumawa ng Canvas sa world na may dalawang button, "Click" (mula `onClick` papuntang `OnClicked`) at "Reset" (mula `onClick` papuntang `OnResetClicked`), at dalawang `TextMeshProUGUI` na may pangalang `countLabel` at `hintLabel`.

Ilagay ang `Clicker` component sa root ng world, i-assign ang dalawang TMP field, at punan ang array na `tiers[]` sa Inspector. Sa bawat tier, pumili ng `GameObject` na itatago o ipapakita, itakda ang bilang na kailangang maabot, at lagyan ito ng label na madaling basahin. Gawing inactive muna ang mga GameObject ng tier. Ia-activate ng script ang mga ito kapag naabot na ang kani-kanilang takdang bilang.

## Code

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

Nasa `examples/world/Clicker.cs` ang source file.

Ang `Tier` ay `[Serializable]` na struct na may `GameObject` at `string`, kaya gumagawa ang source generator ng CCK ng serialization code para rito. Ideklarang `partial` ang ganitong mga nested type para maidugtong ang bahaging binuo ng generator.

## Mga tip at karaniwang pagkakamali

Panatilihin sa `count` ang `[WasmSerialized]` para madala sa runtime ang panimulang value na itinakda mo sa Inspector. I-set up ang mga tier sa Inspector para ma-drag and drop mo ang mga object sa table. Iyon ang dahilan kung bakit may table para rito.

Galawin lang ang scene kapag nagbago ang tier. Mababang overhead lang sa guest ang pag-loop sa array ng mga tier sa bawat click. Tumatakbo lang ang mga tawag sa `SetActive` kapag magkaiba ang `newUnlocked` at `unlockedIndex`, kaya isang `SetActive(...)` lang ang kailangan sa bawat paglipat ng tier. Sapat na ang isang string interpolation kada event kahit libo-libo ang click bawat segundo, kaya hindi mo kailangang gumawa ng `StringBuilder` sa bawat click.

Kung gusto mong manatili ang data sa pagitan ng mga session, i-save ang `count` sa `FileStorage` kapag nag-reset, may na-unlock, o saglit na walang input, gaya sa [Idle](idle.md). Kung single-player ang laro, panatilihing lokal ang bilang. Karaniwang kanya-kanya ang progreso sa clicker, at kailangan pang asikasuhin kung sino ang may-ari kapag sini-sync mo ito sa network.

## Validator

I-paste ang `Clicker.cs` sa [validator](../../validator.mdx) gamit ang context na **World**. Gagana rin ito sa prop dahil wala itong ginagamit na para lang sa world.

## Mga puwedeng idagdag

Puwede kang magdagdag ng auto-clicker na kusang nagpapataas ng bilang habang tumatagal, gaya sa [Idle](idle.md). Para may bayad ang upgrade, ibawas ang halaga nito sa `count` kapag na-unlock ito at ibalik iyon kapag nag-reset. Para may tunog sa pagpindot, magdagdag ng child na `AudioSource` at magpatugtog ng clip sa `OnClicked` (may binding ang `AudioSource.Play()`).

## Buong source code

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
