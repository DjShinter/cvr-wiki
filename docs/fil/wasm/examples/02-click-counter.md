---
title: "02: Counter para sa mga pag-click"
description: Button sa UI na nagdaragdag sa bilang na ipinapakita sa label ng TextMeshPro, na nakakonekta sa script sa listahang On Click ng button.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

Sa halimbawang ito, gagawa ng button sa world space na nagbibilang ng mga pag-click at nagpapakita ng kabuuang bilang sa label ng TextMeshPro. Ipinapakita kung paano tumatawag sa method ng script ang button sa UI o anumang ibang UnityEvent. Pinipili ang method sa listahang On Click ng button, at kailangang `public` ang method at may `[ExternallyVisible]`. Para sa world ang script at gumagana rin ito sa prop.

## Pag-set up ng scene [#scene-setup]

1. Gumawa sa world ng `Canvas` na nakatakda sa World Space para sa pag-render.
2. Magdagdag ng `Button` (`UnityEngine.UI.Button`) at label na `TextMeshProUGUI` bilang mga child. Opsyonal ang pangalawang `Button` para sa pag-reset.
3. Gumawa ng GameObject, idagdag ang component na `ClickCounter` at i-drag ang label sa `Display`.
4. Sa listahang On Click () ng button, magdagdag ng entry, i-drag dito ang GameObject na may `ClickCounter` at piliin ang `ClickCounter > OnClicked`. Gawin din ito sa button para sa pag-reset gamit ang `OnResetClicked`.

Walang reference ang script sa button. Hindi magagamit ng mga script ang `UnityEngine.UI.Button`, kaya hindi makakapagdagdag ng listener mula sa code. Sa Inspector itinatakda ang koneksiyon.

## Code ng script [#code]

Tumatakbo ang script na ito sa world o prop.

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

Puwede ring i-download ang script bilang [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## Pagtawag sa method kapag na-click ang button [#how-the-click-reaches-your-method]

Sa pag-build, binabago ng CCK ang bawat entry ng UnityEvent na nakaturo sa isa sa mga script upang matawag ng laro ang method ayon sa pangalan. Nagpapakita ang Unity Console ng linyang `[RewireUnityEvents]` para sa bawat entry na naproseso. Sa laro, tinatawag ng pag-click ang method gaya ng anumang ibang event.

May dalawang tuntunin para gumana ito. Kailangang `public` ang method upang lumabas ito sa dropdown ng Unity. Kailangan din ang `[ExternallyVisible]` dahil mga method lamang na may ganitong attribute ang ginagawang puwedeng tawagin ng CCK mula sa mga event. Walang mangyayari kapag na-click ang button na may entry para sa method na walang attribute na ito.

| Method | Pag-bind sa method |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Walang argument. Piliin ang method sa listahang On Click (). |
| `AddAmount(int)` | Piliin ang method at ilagay ang numero sa entry (static na argument), halimbawa `5`. |
| `SetLabel(string)` | Ganoon din, gamit ang static na string bilang argument. |

Puwedeng walang argument ang method o tumanggap ng iisang argument na may type na `int`, `float`, `string`, `bool` o `UnityEngine.Object`. Bukod sa static na value na inilagay sa entry, puwede ring manggaling sa mismong event ang argument, halimbawa ang `float` mula sa On Value Changed ng `Slider` o ang `string` mula sa input field. Nasa [Mga Event](../events.md#calling-your-methods-from-unity-events) ang buong hanay ng mga tuntunin.

## Mga sinusuportahang uri ng content [#where-it-works]

Sa world, bahagi ng scene ng world ang label, kaya puwedeng magsulat dito ang script. Ganoon din sa prop basta nasa loob ng prop ang label. Kapag sumulat sa `text` ng label na kabilang sa ibang content, maglalabas ng exception na nagsasabing hindi bahagi ng sariling content ang target. Sa avatar, naglalabas ng exception ang pagsusulat sa label sa kasalukuyang build ng laro ([Mga Halimbawa para sa Context ng Avatar](avatar/index.md)).

Hiwalay ang bilang sa bawat client. May sariling bilang ang bawat manlalaro at walang ibang manlalarong nakakakita sa pag-click nito. Ipinapakita sa [06: Counter na naka-sync sa network](06-networked-counter.md) kung paano ibahagi ang bilang.

## Pagsubok sa script [#test-it]

Gamitin ang Build & Test sa builder ng CCK. Sa laro, i-click ang button gamit ang laser o mouse at tingnan ang pagtaas ng bilang sa label, saka pindutin ang button para sa pag-reset. Kung walang nangyayari sa pag-click, tiyaking nakaturo pa rin sa `ClickCounter` ang entry sa On Click () at may `[ExternallyVisible]` ang method. Hanapin pagkatapos sa log ng laro ([Mga log ng laro](/logs/)) kung may exception.

## Mga karagdagang pagsubok [#things-to-try]

Magdagdag ng pangalawang `TextMeshProUGUI` na nagpapakita ng oras na lumipas mula sa huling pag-click, na kinukuwenta mula sa `Time.time` sa `Update`. Ituro ang On Value Changed (Single) ng `Slider` sa bagong `public` na method na may `[ExternallyVisible]` at signature na `void SetStep(float)`, at piliin ang dynamic na entry upang maipasa ang value ng slider. Para mapanatili ang bilang sa pagitan ng mga session, isama ang [05: Notepad na may storage ng file](05-file-storage-notepad.md).

Mas detalyadong tinatalakay sa [Pag-redirect ng mga UnityEvent](../unity-events-rewiring.md) ang hakbang sa pag-build.
