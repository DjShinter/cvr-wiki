---
title: Mga halimbawa sa context ng avatar
description: "Saklaw at mga limitasyon ng WASM script sa avatar sa kasalukuyang build ng laro, kasama ang mga alternatibong paraang magagamit."
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

Tumatakbo ang script sa avatar sa bawat client na naglo-load ng avatar at nagpapahintulot na tumakbo ang mga script nito, kasama ang client ng gumagamit ng avatar. Sa default na content filter na Scripts ng isang manlalaro, tatakbo lamang ang script kung sariling avatar ng manlalaro iyon o avatar ng isa sa mga kaibigan nito, maliban kung ginagamit ang force show sa avatar (tingnan ang [Mga nagpapatakbo ng code](/wasm/runtime-lifecycle#who-runs-your-code)). Napakalimitado ng magagawa ng mga script sa avatar sa kasalukuyang build ng laro. Halos lahat ng tawag na may access sa Unity object ay pumapalya, kahit sa mga child ng mismong avatar. Basahin ang susunod na seksiyon bago mag-build ng anumang gagana sa avatar dahil karaniwang mas angkop na ilagay ang script sa prop na nakakabit sa avatar.

## Mga suportadong tawag sa avatar sa kasalukuyan [#what-runs-on-an-avatar-today]

Sa kasalukuyang build ng laro (public-scripting 27823568), itinuturing ng laro na walang may-ari ang script sa avatar at kabilang sa content ng iba ang bawat object, pati ang mga child ng mismong avatar. Dahil dito, naglalabas ng exception ang bawat tawag na nagbabasa o nagbabago ng Unity object. Saklaw nito ang `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` at halos lahat ng iba pang member ng Unity, pati ang mga tawag sa CVR gaya ng `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` at mga setter ng `LocalPlayer.CharacterController`. Nakasaad sa mensahe ng exception ang member at dahilan, halimbawa `requires Any owner context, this script runs as None.` kapag nagbabasa o `requires Self scope, the target object is ExternalContent.` kapag nagsusulat, at parehong teksto ang makikita sa log ng laro.

Gumagana pa rin ang mga sumusunod na tawag:

| Gumagana sa avatar | Mga detalye |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Isinusulat sa log ng laro. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` at iba pang getter ng `Player`, `Avatar`, `AvatarPoint`, `Prop` at `Portal` | Kasama ang `Player.GetAllPlayers`, `GetRemotePlayers` at `GetNetworkId`. Hindi kasama ang `GetUsername` at `GetUserId`. |
| `LocalPlayer.PlayerObject` at mga getter ng `LocalPlayer.CharacterController` | Naglalabas ng exception ang mga setter. |
| Pagbasa sa `CVRInput` | Laging input ng lokal na manlalaro sa client na iyon. |
| `Networking.SendMessage` at `Networking.OnReceiveMessage` | Tumatakbo ang mga ito, ngunit may limitasyong nakasaad sa ibaba. |
| `WasmUtils.GetObjectContext()` | Ibinabalik ang `Avatar`. Itinatakda ito kapag bina-build ng CCK ang script. |
| `WasmUtils.GetOwnerContext()` | Ibinabalik ang `None` sa lahat ng client, kaya hindi matutukoy kung ang lokal na manlalaro ang gumagamit ng avatar o nakakakita lamang nito. |

Para matukoy ang gumagamit ng avatar, paghambingin ang `Avatar.GetCurrentAvatar().GetWearer()` at `LocalPlayer.PlayerObject`. Parehong gumagana ang dalawang tawag sa avatar.

Limitado rin ang networking. Hindi kinikilala ang kopya ng avatar sa client ng gumagamit nito at ang mga kopya sa lahat ng ibang client bilang iisang object, kaya hindi nakararating sa ibang kopya ang mga mensaheng ipinapadala ng una, at hindi rin nito natatanggap ang mga mensaheng ipinapadala rito. Nakapagpapalitan ng mensahe ang mga kopya sa client ng dalawang manlalarong nakakakita sa avatar. Ipinaliliwanag sa [Networking](/wasm/networking/#batching-and-flushing) kung paano pinagtutugma ang mga kopya.

Minamarkahan sa bawat pahina ng [Reperensiya ng mga type](/wasm/api/types/) ang mga member na gumagana sa avatar. Subukan ang mga script sa avatar sa mismong laro, bukod sa pagsubok sa editor.

## Nilalayong paggana ng mga script sa avatar [#what-avatar-scripts-are-meant-to-do]

Inilalarawan sa module ng CCK ang mga script sa avatar na tumutukoy kung ang lokal na manlalaro ang gumagamit ng avatar (`Self`) o nakakakita lamang nito (`Other`), at nakapagbabago ng mga object sa loob ng sariling avatar. Sa kasalukuyang build ng laro, hindi pa ibinibigay ang context na ito sa mga script sa avatar. Kaya gumamit ng prop para sa anumang kailangang makita o gumamit ng networking, at limitahan ang mga script sa avatar sa mga tawag sa talahanayan sa itaas.

## Mga hindi suportadong operasyon sa avatar [#what-avatar-scripts-cannot-do]

Para lamang sa world ang `FileStorage`, `WorldPermissions`, `WorldSettings` at `World`. Nako-compile ang mga tawag sa avatar ngunit wala itong ginagawa at default na mga value ang ibinabalik. Hindi kailanman tumatakbo ang `OnWorldPermissionsChanged` sa mga kopya ng avatar sa client ng ibang manlalaro. Sa kasalukuyang build ng laro, natatanggap ng sariling kopya ng gumagamit ng avatar ang mga napiling pahintulot sa world, ngunit hindi pa rin ito makahihingi ng pahintulot o makagagamit ng `FileStorage` (tingnan ang [Mga pahintulot sa world](/wasm/world-permissions/#props-and-avatars)). Gayundin ang paglikha ng mga object (`Instantiate`, `AddComponent`, `new GameObject()` at iba pa) at mga type ng Unity na para lamang sa world, gaya ng `Graphics`, `ComputeShader` at `Input`. Naglalabas ng exception ang lahat ng iba pang tawag na may access sa Unity object, gaya ng inilarawan sa itaas, kaya limitahan ang mga script sa avatar sa mga tawag sa talahanayan.

Walang storage API para sa avatar, kaya mananatili ang state habang naka-load lamang ang avatar. Hindi kailanman tinatawag ang `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` at `OnGUI` sa anumang script (nakalista sa [Mga Event](/wasm/events/) ang mga event na maaaring gamitin).

## Mga paraan sa ilalim ng kasalukuyang limitasyon [#working-with-these-limits]

Hindi kailangan ng script para sa mga simpleng toggle. Nakapagpapakita at nakapagtatago ng mga object ang Advanced Settings ng avatar at sini-sync ng laro ang mga ito para sa lahat ng manlalarong nakakakita sa avatar.

Mas mainam na ilagay sa prop ang anumang kailangang makita o gumamit ng networking, at ikabit ang prop sa avatar gamit ang `CVR Attachment`. Sa prop, gumagana ang `SetActive` sa sariling mga child ng prop sa bawat client na nagpapatakbo ng script, natutukoy ng `WasmUtils.GetOwnerContext()` ang nag-spawn, at nakararating ang mga mensahe sa bawat kopya ng script. Ganito ang ginagawa sa halimbawang [Pag-toggle ng mga accessory](/wasm/examples/avatar/accessory-toggle/).

Kung mananatili ang script sa avatar, tandaan na tumatakbo ito sa bawat client na nagpapahintulot dito. Gamitin ang pagsusuri sa gumagamit ng avatar na nasa itaas upang matiyak na isang beses lamang mangyayari ang mga aksiyong kailangang gawin nang isang beses, at tumugon lamang sa `CVRInput` sa client ng gumagamit ng avatar, dahil input ng ibang manlalaro ang nagmumula sa client nito.

## Pagsubok sa script [#test-it]

I-upload ang avatar (o gamitin ang Build & Test sa CCK, na naglo-load nito sa lokal na client lamang), isuot ito at buksan ang log ng laro gaya ng inilalarawan sa [Mga log ng laro](/logs/). Bawat pumapalyang tawag ay nag-iiwan ng linya ng exception sa log. Para makita ang resulta sa ibang manlalaro, sumali sa instance gamit ang pangalawang client dahil hiwalay na tumatakbo ang script sa bawat isa. Sa client ng isang kaibigan makikita ang kopya ng script ng manlalarong nakakakita sa avatar. Sa client ng manlalarong hindi kaibigan makikita ang karaniwang resulta para sa karamihan, kung saan walang kopya ng script kapag ginagamit ang default na filter na Scripts.

## Halimbawa sa seksiyong ito [#example-in-this-section]

Ipinapakita sa [Pag-toggle ng mga accessory](/wasm/examples/avatar/accessory-toggle/) kung paano mag-toggle ng mga accessory sa kasalukuyang build ng laro, gamit ang toggle sa Advanced Settings na walang kailangang script o prop na may script na nakakabit sa avatar at nagsi-sync sa mga client na nagpapatakbo ng script nito.

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions/) ang modelo ng access, sa [Networking](/wasm/networking/) ang pagpapadala ng mensahe sa ibang client, at sa [CVR Input](/wasm/api/cvr-input/) ang mga tuntunin sa pagbasa at pagsulat ng input.
