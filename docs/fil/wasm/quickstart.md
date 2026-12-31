---
title: Mabilisang pagsisimula
description: 'Pagsulat, pag-build at pagpapatakbo ng unang ChilloutVR WASM script na naglalagay ng mensaheng "Hello, world!" sa log ng laro.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

Sa gabay na ito, mula sa isang script na wala pang laman ay makakagawa ng mensahe sa log ng laro. Gagawa ng `WasmBehaviour`, ikakabit ito sa isang object sa world, gagamitin ang Build & Test at hahanapin ang mensahe sa log. Para sa may karanasan na sa pagsulat ng script sa Unity, ilang minuto lang ang kailangan bukod sa minsanang pag-download ng mga tool.

## Mga kinakailangan [#what-you-need]

Kailangan ang public-scripting beta branch ng ChilloutVR (puwede rin ang public-nightly). Sa default na branch, inaalis ng laro ang mga WASM script sa bawat world, prop at avatar na nilo-load nito, kaya hindi tatakbo ang script. Sa Unity, kailangan ng project na may ChilloutVR CCK at WASM scripting package nito, gamit ang editor na may bersiyon mula 2021.3.19f1 hanggang 2022.3.61f1 sa Windows o Linux. Itakda sa Windows ang build target. Hindi tinatanggap ng CCK ang mga editor na wala sa range na iyon at ipinapakita ang "Unity version '...' is not supported." Sa Linux, idagdag ang Windows Build Support ayon sa gabay sa [Linux](/linux). Nasa saradong testing pa ang WASM CCK, at nagbabago pa ang API nito sa pagitan ng mga release.

Dina-download ang mga compiler tool sa unang build, kaya kailangan ng koneksiyon sa internet at ilang minutong paghihintay. Ilang segundo na lamang ang kailangan sa mga susunod na build.

## Hakbang 1. Paggawa ng script [#step-1-create-the-script]

Sa Project window, piliin ang Create > CVR Wasm Behavior (C#) at pangalanang `HelloWorld` ang file. Buksan ito at magdagdag sa `Start` ng linyang magsusulat ng mensahe sa log.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

May tatlong mahalagang bahagi ang template. Sa pamamagitan ng `using WasmScripting;`, magagamit ang `WasmBehaviour` at ang mga attribute. Pinapalitan ng `: WasmBehaviour` ang `MonoBehaviour`, na hindi maaaring gamitin ng mga script. Kailangan ang `partial` dahil ginagawa ng build ang kabilang bahagi ng class. Pinadadali ng tag na `[HelloWorld]` sa simula ng mensahe ang paghahanap nito sa log, dahil hindi nakasaad sa log kung aling script ang nagsulat ng bawat linya.

## Hakbang 2. Pagkabit ng script sa content [#step-2-put-it-in-your-content]

Gumamit ng world sa unang pagsubok. Sa kasalukuyang build ng laro, hindi nag-spawn ng prop ang Build & Test (ipinapakita ng ChilloutVR ang "Loading local test prop" pero walang lumalabas), at naglalabas ng exception ang halos lahat ng tawag mula sa mga avatar script (tingnan ang [Mga script ng avatar](permissions.md#avatar-scripts)). Para subukan ang script ng prop, i-upload ang prop at i-spawn ito.

1. Pumili ng object sa scene ng world. Puwede ang object na walang laman.
2. Sa Inspector, piliin ang Add Component, hanapin ang `HelloWorld` at idagdag ito.

Wala nang ibang kailangang i-set up. Mahahanap ng CCK ang script sa pag-build.

## Hakbang 3. Pag-build at pagsubok [#step-3-build-and-test]

1. Buksan ang control panel ng CCK at piliin ang world.
2. Gawing Local Test ang build mode at pindutin ang Build & Test.
3. Sa unang build, maghintay habang ipinapakita sa progress bar ang "Installing .NET SDK", "Installing WASI SDK" at "Installing CCK Wasm Module". Susunod ang "Compiling Wasm", at magsisimula ang ChilloutVR kasama ang content.

Kung mabigo ang build, nakasaad ang dahilan sa mga pulang linya sa Unity Console. Ipinaliliwanag sa [Pag-build](build-pipeline.md#where-build-errors-appear) kung paano basahin ang mga ito.

## Hakbang 4. Paghahanap ng mensahe [#step-4-find-your-message]

Hindi kailangang sumali sa anumang instance. Aalis ang ChilloutVR sa kasalukuyang instance at ilo-load ang world sa lokal na test instance na walang ibang manlalaro, habang ipinapakita ang "Loading local test world". Tatakbo ang `Start` ng script sa sandaling ma-load ang world. Buksan ang log ng laro at hanapin ang `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

Sa Windows, ang log ay ang file na `Player.log` sa `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Sa Proton, nasa parehong folder ito sa loob ng Proton prefix ng laro, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. Sa laro, mabubuksan ang folder gamit ang Settings > Support > Open Logs Folder. Gumagawa ang laro ng bagong log sa bawat pagbukas, kaya suriin ito bago muling buksan ang laro. Nasa [Mga error ng compiler at pag-debug](errors-and-debugging.md) ang karagdagang gabay sa pagbasa ng log.

## Mga susunod na babasahin [#what-to-read-next]

Tinatalakay sa [Paggawa ng WASM script](authoring.md) ang mga tuntunin para sa mga script class at kung paano nagtutulungan ang mga script. Nakalista sa [Mga Event](events.md) ang lahat ng maaaring tugunan ng script, gaya ng `Update`, `OnPlayerJoined` at mga trigger. Ipinaliliwanag naman sa [Mga object na maaaring gamitin ng script](permissions.md) kung bakit naglalabas ng exception ang ilang tawag. Makikita sa [Lifecycle ng script](runtime-lifecycle.md) kung ano ang tumatakbo, kailan ito tumatakbo at sa aling mga client.

Unti-unting pinalalawak sa [Mga halimbawa ng WASM](/wasm/examples/) ang mga konseptong ito hanggang sa makabuo ng kumpletong sistema ng karera. Tinatalakay sa [Pag-aayos ng problema](troubleshooting.md) ang mga karaniwang problema sa unang pagsubok, gaya ng unang build na tila natitigil, type na nako-compile sa Unity pero hindi sa build, at script na matagumpay na nako-compile pero walang ginagawa.
