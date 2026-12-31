---
title: Mga Setting ng World
description: "Sa CVR.WorldSettings, maitatago ng world script ang prop o ibang manlalaro para sa lokal na manlalaro sa show o tahimik na silid, at ang makikita nito."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

Sa `CVR.WorldSettings`, puwedeng itago ng world script ang mga prop o ibang manlalaro para sa manlalarong nasa computer na ito, halimbawa sa isang sinehan, habang may palabas o sa isang puzzle na kailangang lutasin nang mag-isa. Ang nakikita lamang sa client na iyon ang binabago ng dalawang method, at pareho silang gumagana sa world script lamang.

## Mga member [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

Kasama rin sa kopya ng class sa CCK ang `SetPropUsability`, `SetPenVisibility` at `SetPenUsability`, pero nasa comment ang mga ito kaya hindi magagamit sa script.

Sa prop o avatar script, nako-compile ang dalawang tawag pero walang epekto. Walang getter o event ang mga ito, kaya subaybayan sa sariling mga field ng script ang mga itinakdang value. Walang epekto o mensaheng lalabas kapag tinawag ang alinman gamit ang kasalukuyan nitong value.

## Visibility ng mga prop [#prop-visibility]

Apat ang binabago ng `SetPropVisibility(false)` sa client na ito. Kung may mga prop na na-spawn ang manlalaro, dine-delete ang mga ito para sa lahat, at ipinapakita sa HUD ang "Your props were removed" kasama ang "This world hides props for you". Dini-disable ang mga prop ng lahat ng ibang manlalaro pero nananatiling naka-load ang mga ito, kaya agad silang lilitaw muli kalaunan. Hinaharang ang pag-spawn at ibinibigay ng laro ang dahilang "This world hides props for you". Hindi dina-download ang mga prop na isi-spawn ng ibang manlalaro habang nakatago ang mga prop hanggang ipakita muli ang mga ito.

Ine-enable muli ng `SetPropVisibility(true)` ang mga prop at pinapayagang ma-download at lumitaw ang mga naghihintay na prop. Hindi na babalik ang mga na-delete na prop ng manlalaro. Kailangang i-spawn muli ang mga iyon.

## Visibility ng mga manlalaro [#player-visibility]

Dini-disable ng `SetPlayerVisibility(false)` ang lahat ng ibang manlalaro sa client na ito, kasama ang avatar at boses. Nananatiling nakatago rin ang mga manlalarong sasali o magpapalit ng avatar kalaunan. Ipinapakita sa HUD ang "Player visibility changed by world!" kasama ang "Other players are now hidden for you". Ibinabalik sila ng `SetPlayerVisibility(true)`, kasama ang mensaheng "Other players are now visible for you".

Nakikita at naririnig pa rin ng ibang manlalaro ang manlalarong ito dahil sa client na ito lamang may epekto ang setting. Hindi apektado ang mga prop.

## Mga apektadong manlalaro [#who-it-affects]

Tumatakbo ang world script sa bawat client, kaya kung walang kondisyong sinusuri bago ang tawag, itatago ang mga prop o manlalaro para sa lahat sa instance, sa kani-kanilang computer. Para sa isang manlalaro lamang ang epekto, gawin ang pagpapasya sa client ng manlalarong iyon, halimbawa kapag pumasok ang lokal na manlalaro sa isang trigger.

Ang world script na ito ay nasa trigger collider. Itinatago nito ang ibang manlalaro para sa sinumang nasa loob ng zone at ipinapakita silang muli kapag umalis ang manlalarong iyon.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## Paggamit nang walang script [#without-a-script]

May dalawang public na method ang component na `CVRWorld` ng world na may parehong epekto, ang `SetPlayerPropVisibility(bool)` at `SetPlayerRemotePlayerVisibility(bool)`. Tinatanggap ng laro ang dalawa sa mga UnityEvent sa world, kaya puwedeng tawagin ang mga ito ng button o interactable nang walang code.

## Pag-reset ng mga setting [#when-it-resets]

Muling ipinapakita ang mga prop at manlalaro kapag umalis ang manlalaro sa world, kaya walang setting na madadala sa susunod na world. Sa loob ng world, mananatili ang mga itinakdang value hanggang baguhin muli ang mga ito, kaya palaging ibalik ang visibility kapag natapos ang eksenang nangailangan nito, pati sa `OnDisable` gaya ng nasa itaas.

## Pag-test [#testing]

Naglalagay ang Build & Test ng world sa isang lokal na test instance na iisa lamang ang manlalaro, kaya walang ikalawang client na makakasali roon. I-upload ang world at sumali sa parehong instance mula sa ikalawang client. Suriin na isang beses lumalabas ang mensahe sa HUD sa bawat pagbabago, na nawawala at bumabalik ang isang prop na na-spawn sa ikalawang client, at nakikita pa rin ng ikalawang client ang una habang nakatago ang mga manlalaro sa unang client. Walang ganitong makikita sa Play Mode ng Unity dahil sa laro lamang umiiral ang mga prop, manlalaro at HUD.

## Mga kaugnay na pahina [#related]

Tingnan ang [CVR API](cvr-bindings.md#worldsettings) para sa ibang bahagi ng API ng ChilloutVR at ang [Mga Event](../events.md) para sa `OnPlayerTriggerEnter` at `OnPlayerTriggerExit`.
