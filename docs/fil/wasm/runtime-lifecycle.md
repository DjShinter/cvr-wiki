---
title: Lifecycle ng script
description: "Pagsisimula ng WASM script sa ChilloutVR: ayos ng constructor, Awake, OnEnable at Start, tumatakbo bawat frame at epekto ng pag-alis o pag-reload."
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "1db24a98b7f5"
---

Sinusunod ng WASM script ang karaniwang pagkakasunod-sunod sa Unity (`Awake`, `OnEnable`, `Start`, pagkatapos ay mga event sa bawat frame), na may ilang hakbang muna para ilapat ang mga value sa Inspector. Tumatakbo ang mga script ng world sa bawat client. Ang mga script ng avatar at prop ay tumatakbo lamang sa mga client kung saan pinapayagan ang mga ito ng content filter na Scripts. Saklaw ng pahinang ito ang lifecycle ng script mula sa pag-load hanggang sa pagtanggal nito, pati ang paraan ng pagsubok.

## Pagsisimula ng mga script [#when-your-scripts-start]

| Content | Kailan nagsisimula ang module |
| --- | --- |
| World | Habang nilo-load ang scene ng world, bago tumakbo ang `Awake` sa alinmang object sa scene. |
| Prop | Habang nilo-load ang prop, bago ito lumabas. |
| Avatar | Habang nilo-load ang avatar para sa isang manlalaro, bago ito lumabas. |

Sa unang pag-load ng module, kino-compile ito ng client at inilalagay sa cache ang na-compile na kopya, kaya mas mabilis ang pagsisimula sa mga susunod na pag-load ng parehong content.

Sa pagsisimula ng module, ginagawa ng laro nang sabay-sabay ang lahat ng script sa content, nasa active man o inactive na object ang mga ito. Susunod ang mga karaniwang callback ng Unity habang nagiging active ang mga object.

1. Ginagawa ng laro ang bawat script object gamit ang `new`, na nagpapatakbo sa constructor at mga field initializer nito. Wala pa ang mga value mula sa Inspector.
2. Isa-isang inilalapat ng laro sa bawat script ang mga value sa Inspector na na-save sa build, at agad na tinatawag ang `OnAfterDeserialize` ng script pagkatapos mailapat ang sarili nitong mga value. Maaaring wala pa ang mga value ng ibang script sa puntong ito, kaya huwag basahin ang mga field ng ibang script sa `OnAfterDeserialize`.
3. Sa bawat active na object, tumatakbo ang `Awake`, kasunod ang `OnEnable` kung naka-enable ang component.
4. Tumatakbo ang `Start` bago ang unang `Update` ng script kung naka-enable ang component.
5. Nagsisimula ang mga event sa bawat frame.

Dahil tapos na ang hakbang 1 at 2 para sa lahat ng script bago tumakbo ang alinmang `Awake`, ligtas nang gamitin sa `Awake` ang mga reference sa ibang script, dahil nasa mga field na ng mga ito ang mga value mula sa Inspector. Dumaraan sa hakbang 1 at 2 ang script sa isang inactive na object sa pag-load, pero tatakbo lang ang `Awake` nito sa unang pagkakataong maging active ang object. Tumatakbo ang `Awake` sa component na naka-disable sa isang active na object, pero maghihintay ang `OnEnable` at `Start` hanggang sa ma-enable ang component. Ang pag-disable at muling pag-enable ay tumatawag sa `OnDisable` at `OnEnable`, at hindi na muling tinatawag ang `Awake` o `Start`.

Kailangang mag-ingat sa constructor, mga field initializer at `OnAfterDeserialize`, dahil anumang exception sa mga ito ay magpapatigil sa buong module (tingnan ang [Pagpapatakbo ng mga script](architecture.md#when-your-script-throws)). Panatilihing simple ang mga ito at ilagay ang pangunahing logic sa `Awake` o `Start`.

Nagsusulat ng mensahe sa bawat hakbang ang script na ito para makita ang pagkakasunod-sunod sa log ng laro.

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Mga event sa bawat frame [#every-frame]

Natatanggap ng bawat naka-enable na script sa isang active na object ang mga event sa bawat frame na may depinisyon sa script.

| Event | Kailan |
| --- | --- |
| `FixedUpdate` | Zero o higit pang beses sa bawat frame, sa physics step. Depende ang haba ng step sa setting ng frame rate ng manlalaro o refresh rate ng headset, kaya basahin ang `Time.fixedDeltaTime` sa halip na ipagpalagay na 0.02 s ito. |
| `PostFixedUpdate` | Pagkatapos ng bawat physics step, kapag tapos na ang laro at lahat ng ibang script sa kani-kanilang `FixedUpdate`. |
| `Update` | Isang beses sa bawat frame. |
| `PostUpdate` | Kapag tapos na ang laro at lahat ng ibang script sa `Update`. |
| `LateUpdate` | Isang beses sa bawat frame, pagkatapos ng animation. |
| `PostLateUpdate` | Pagkatapos ng `LateUpdate`, kapag naitakda na ng laro ang pose ng bawat manlalaro para sa frame. Dito basahin ang mga huling posisyon ng bone at view. |
| `OnInputReady` | Isang beses sa bawat frame, kapag nakalap na ng laro ang input para sa frame na iyon. |

Dumarating sa pagitan ng mga ito ang mga event sa laro gaya ng `OnPlayerJoined`, `OnPropSpawned` o mensahe sa network tuwing tini-trigger ng laro ang mga ito. Ang mga event sa bawat frame at karamihan ng mga event sa laro ay natatanggap lamang ng mga naka-enable na script sa mga active na object. Natatanggap ng bawat script sa world ang `OnWorldPermissionsChanged`, at nakakarating din sa mga naka-disable na script ang mga trigger at collision event, gaya sa Unity. Nakalista sa [Mga Event](events.md) ang bawat event at kung kailan ito nangyayari.

Walang takdang pagkakasunod-sunod ang pagpapatakbo ng mga script sa loob ng iisang event. Nako-compile ang `[DefaultExecutionOrder]` pero wala itong epekto sa kasalukuyang CCK (tingnan ang [Pagkakasunod ng pagpapatakbo](events.md#execution-order)).

## Mga client na nagpapatakbo ng code [#who-runs-your-code]

Nilo-load ng bawat client sa instance ang world at lahat ng prop at avatar na hindi bina-block ng mga filter ng manlalaro nito. Tumatakbo ang mga script ng world sa bawat client. Tumatakbo lamang ang mga script ng avatar at prop kung pinapayagan ng content filter na Scripts ng manlalaro. Hiwalay na itinatakda ito para sa mga avatar at para sa mga prop sa Content Filters tab ng Settings. Bilang default, pinapayagan nitong tumakbo ang mga script ng sariling avatar at mga prop ng manlalaro, pati ng mga avatar at prop ng mga kaibigan nito, kaya walang kopya ng script ang manlalarong hindi kaibigan ng gumagamit ng avatar o ng nag-spawn ng prop. Kapag ginamit ng manlalaro ang Force Show sa isang avatar sa self moderation, tatakbo sa client nito ang mga script ng avatar anuman ang setting ng filter. Walang ganitong epekto kapag ginamit ang Force Show sa isang prop. Hindi kailanman sinasala ang mga world.

Walang abiso sa creator o sa manlalaro kapag inalis ang isang script. Sa client na iyon, gagana ang avatar o prop nang wala ang script at wala itong matatanggap o maipapadalang mensahe sa network, kaya buuin ang content sa paraang maayos pa rin ang hitsura at paggana nito kahit wala ang script. Kapag naka-on ang Enable Verbose Logging sa ilalim ng Content Filter (Experimental settings), may mga linyang makikita sa log ng manlalaro gaya ng `Destroying WasmRuntimeBehaviour on <name>.` at `Destroying WasmVMAnchor on <name>.`

Walang pagbabagong ginawa sa kopya ng isang client ang nakararating sa ibang client maliban kung ipinadala ito gamit ang [Networking](networking.md). Ipinapakita ng `WasmUtils.GetOwnerContext()` kung anong context ang kinalalagyan ng kopya.

| Content | `GetOwnerContext()` sa client ng may-ari | Sa lahat ng ibang client |
| --- | --- | --- |
| World | `Any` | `Any` |
| Prop | `Self` sa client ng nag-spawn | `Other` |
| Avatar | `None` sa kasalukuyang build ng laro, pati sa gumagamit ng avatar | `None` |

Para sa prop, hayaang ang kopya sa client ng nag-spawn ang magpasya at magpaalam sa iba. Para sa world, iisang script ang pinapatakbo ng bawat client, kaya magtakda ng awtoridad. Karaniwang pinipili ang manlalarong may pinakamababang network ID, dahil pareho ang magiging resulta ng pagtukoy rito sa bawat client (tingnan ang [Mga pattern ng awtoridad](networking.md#authority-patterns)). Hindi nagbabalik ng aktuwal na manlalaro ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro, kaya huwag itong gawing batayan.

Muling nilo-load mula sa simula ang content para sa manlalarong sumali kalaunan. Nagsisimula ang kopya nito sa hakbang 1 sa itaas gamit ang mga value sa Inspector, at hindi ang kasalukuyang state ng ibang client, kaya hayaang humingi ang mga bagong dating ng kasalukuyang state sa may awtoridad. Sa world, nangyayari rin ang `OnPlayerJoined` para sa bawat manlalarong nasa instance na, dahil nilo-load ng client ang world bago ito kumonekta sa instance. Nilo-load ang prop o avatar kapag naroon na ang mga manlalarong iyon, kaya hindi nito matatanggap ang `OnPlayerJoined` para sa kanila. Buuin ang unang listahan ng mga manlalaro mula sa `Player.GetAllPlayers()` sa `Start`. Sa parehong sitwasyon, laktawan ang mga manlalarong nasa listahan na.

## Mga script na ginagawa sa runtime [#scripts-created-while-running]

Maaaring kumopya ng mga object ang script ng world gamit ang `Instantiate`. Ginagawa ang bawat script sa kopya at inilalapat dito ang mga value sa Inspector na na-save sa build, sa halip na ang kasalukuyang mga value ng field ng orihinal. Pagkatapos ay tumatakbo ang `Awake`, `OnEnable` at `Start` gaya ng sa ibang script. Ang orihinal ay dapat na object sa content, at hindi prefab asset mula sa project.

Naglalabas ng exception ang `gameObject.AddComponent<MyScript>()` na gumagamit ng sariling script class sa mga script ng world at prop sa kasalukuyang build ng laro (gumagana lamang ito sa test mode ng CCK sa editor). Ikabit ang script sa object sa Unity habang naka-disable ang component nito, at i-enable ito kapag kailangan. Tatakbo ang `OnEnable` sa puntong iyon, at ang `Start` bago ang susunod na `Update` nito.

## Paghinto ng mga script [#when-scripts-stop]

Tinatawag ng `SetActive(false)` sa isang object o `enabled = false` sa isang script ang `OnDisable`, at humihinto ang mga event sa bawat frame para sa script hanggang sa ma-enable ito muli. Sa pagtatapos ng frame, tinatawag ng `Destroy` sa isang object sa content (sa mga script ng world at prop) ang `OnDisable` at `OnDestroy` sa mga script ng object.

Inaalis ang buong content sa mga sumusunod na sitwasyon.

| Content | Kailan inaalis |
| --- | --- |
| Prop | Kapag dinelete ang prop ng nag-spawn nito, ng script na tumatawag sa `Prop.Destroy()` o ng laro, at kapag umalis ang lokal na manlalaro sa instance. |
| Avatar | Kapag nagpalit ng avatar ang gumagamit nito o umalis sa instance. Sa client ng manlalarong nakakakita sa avatar, inaalis din ito kapag nanatili itong nakatago dahil sa distansiya o limitasyon ng manlalaro sa bilang ng ipinapakitang avatar sa loob ng 60 segundo (ang default). Muli itong nilo-load mula sa hakbang 1 kapag ipinakita ulit. |
| World | Kapag umalis ang manlalaro sa world, sumali sa ibang instance o nag-reload ng world. |

Sinisira ng Unity ang mga object ng content, at inaalis ng laro ang module sa parehong hakbang. Sa puntong ito, gamitin ang `OnDisable` at `OnDestroy` para sa paglilinis sa loob ng mismong module. Itinatapon ang mga mensaheng nasa queue pa para ipadala kapag inalis ang module, kaya ipaalam nang mas maaga sa ibang manlalaro ang anumang mahalagang impormasyon. Kasabay ng module, nawawala ang mga value ng field at ang mga `static` field. Para mapanatili ang data sa susunod na pagbisita, kailangang i-save ito ng script ng world gamit ang [Storage ng file](file-storage.md).

Kapag inalis sa memory ang world, nire-reset din ng laro ang mga global na setting na maaaring binago ng mga script ng world, gaya ng `Time.timeScale`, gravity, mga setting ng shadow, mga global na value ng shader at data ng NavMesh (tingnan ang [Mga limitasyon](limits.md#guards)). Kapag nilo-load muli ang world, nagsisimula ang module nito sa hakbang 1 gamit ang mga value sa Inspector, gaya ng unang pag-load. Nananatili sa pagitan ng mga pagbisita ang mga pagpiling ginawa ng manlalaro sa prompt para sa mga pahintulot sa world (tingnan ang [Mga pahintulot sa world](world-permissions.md)).

## Pagsubok sa lifecycle [#testing-the-lifecycle]

Gamitin ang Build & Test sa control panel ng CCK para i-build ang world o avatar at i-load ito sa ChilloutVR sa lokal na client, kung saan tatakbo ito ayon sa aktuwal na mga tuntunin ng laro. Sa kasalukuyang build ng laro, hindi nag-spawn ng prop ang Build & Test, kaya i-upload at i-spawn ang prop para masubukan ang script nito. Pinapatakbo rin ng test mode ng CCK sa Unity Editor ang mga script. Sa Builder tab ng control panel ng CCK, i-click ang maliit na button na may arrow sa kanan ng Selected Content dropdown at piliin ang Test in PlayMode. Piliin ang Exit PlayMode sa parehong menu para huminto. Lumalabas sa Unity Console ang output ng `Debug.Log` ng mga script, pero tumatakbo roon ang bawat script bilang may-ari na may buong access, kaya hindi lumalabas sa editor ang access error o exception na inilalabas ng avatar script sa laro.

Sa lokal na client lamang umiiral ang content na ginawa gamit ang Build & Test. Sa test world, mag-isa ang manlalaro sa lokal na test instance, at hindi natatanggap ng ibang manlalaro ang test avatar. Para sa anumang pagsubok na nakadepende sa kung sino ang nagpapatakbo ng code, i-upload ang content at sumali sa parehong instance mula sa pangalawang client, halimbawa gamit ang pangalawang account o sa tulong ng kaibigan. Para sa prop na na-spawn, `Self` ang ibinabalik sa client ng nag-spawn at `Other` sa pangalawang client. Sa pangalawang client lamang makikita ang nakikita ng manlalarong sumali kalaunan. Sa default na filter na Scripts, pinapatakbo ng client ng kaibigan ang mga script ng avatar at prop ng lokal na manlalaro, samantalang hindi ito ginagawa ng client ng hindi kaibigan. Subukan ang ibang mga kopya mula sa client ng kaibigan (o client na may filter na Scripts na naka-set sa Show), at suriin ang nakikita ng ibang manlalaro mula sa client ng hindi kaibigan o client na may filter na Scripts na naka-set sa Hide.

Kunin ang log ng laro bago muling buksan ang laro, dahil pinapalitan ito sa bawat pagbukas. Ipinaliliwanag sa [Mga error ng compiler at pag-debug](errors-and-debugging.md) kung saan ito makikita at kung anong mga linya ang hahanapin.

## Mga kaugnay na pahina [#related]

Nasa [Mga Event](events.md) ang bawat event at ang signature nito. Tinatalakay sa [Pagpapatakbo ng mga script](architecture.md) kung ano ang pinagsasaluhan ng mga script at kung ano ang nangyayari sa mga exception, sa [Serialization](serialization.md) kung aling mga value sa Inspector ang napupunta sa mga field, at sa [Networking](networking.md) kung paano mapananatiling magkaka-sync ang mga client.
