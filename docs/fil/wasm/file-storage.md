---
title: Storage ng file
description: "Pag-save ng data ng world script sa ChilloutVR sa pagitan ng pagbisita: API, quota at epekto kapag puno, patakaran ng pangalan at lokasyon ng test file."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1fc588844907"
---

Sa tulong ng `FileStorage`, maaaring mag-save ang script ng world ng mga file sa computer ng manlalaro at basahin muli ang mga ito sa susunod na pagbisita, halimbawa para sa progreso ng laro, mga setting o pinakamataas na score. Sa script ng world lamang ito gumagana, kapag pinayagan na ng manlalaro at hanggang sa quota na pinili niya. Nananatili ang mga file sa sariling computer ng bawat manlalaro. May kanya-kanyang kopya ang mga manlalaro at walang ibinabahagi o sini-sync, kaya gamitin ang [Networking](networking.md) upang ipadala ang data na kailangan ng iba.

## Mga kinakailangan [#before-you-can-use-it]

Kailangang script ng world ang gumagamit nito. Sa prop o avatar, nako-compile ang bawat tawag sa `FileStorage` ngunit wala itong ginagawa. Ibinabalik ng `FileExists` ang `false`, ng `ReadFile` ang file na walang laman, ng `GetFiles` ang array na walang laman at ng mga tawag para sa laki ang 0. Binabalewala ang mga pagsulat at walang exception sa alinman sa mga ito.

Kailangan ding pinayagan ng manlalaro ang File Storage. Hangga't hindi ito pinapayagan, naglalabas ng exception ang bawat tawag maliban sa `GetTotalCapacity()`, na may mensaheng nagsisimula sa `File Storage API is currently not permitted.` Humingi ng pahintulot gamit ang `WorldPermissions.Request` at simulang gamitin ang storage kapag iniulat ng `OnWorldPermissionsChanged` ang `FileStorageApiAllowed`. Tinalakay sa [Mga pahintulot sa world](world-permissions.md) ang prompt, mga sagot na bahagi lamang ng kahilingan ang pinapayagan at kung paano ito i-test.

Sa kasalukuyang build ng laro, hingin din ang `FileStorageReadRawFiles`. Kung wala ito, hindi makagagawa ng file na wala pa. Ang unang `WriteFile` sa bagong pangalan ay naglalabas ng `ArgumentNullException`. Sapat ang `FileStorageApiAllowed` para basahin at patungan ang mga umiiral nang file. Nasa [Mga pagkakaiba sa kasalukuyang build ng laro](#differences-in-the-current-game-build) ang mga detalye.

## API [#api]

Static ang lahat ng member ng `WasmScripting.FileStorage`. Mga string ang pangalan ng file at mga byte ang nilalaman. Malayang pumili ng format ng data.

| Member | Ginagawa nito sa kasalukuyang build ng laro |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Binabasa ang buong file. Naglalabas ng exception kung walang file na katumbas ng pangalan, kaya tawagin muna ang `FileExists`. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Nagbabasa ng `length` na byte simula sa `offset`. Ibinabalik ang file na walang laman kung lampas sa dulo ang range, pati kung 0 ang `length` at higit sa 0 ang `offset`. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Pinapalitan ang laman ng file ng `bytes`, o gumagawa ng file. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Para sana sa pagsulat sa isang offset. Kapag 0 ang `offset`, pinapatungan ang simula ng file at pinananatili ang nalalabing laman. Sa anumang `offset` na higit sa 0, idinaragdag ang `bytes` sa dulo. Naglalabas ng exception kung wala pang file na katumbas ng pangalan. |
| `void DeleteFile(string fileName)` | Para sana sa pagbura ng file. Para sa file na na-save ng script, naglalabas ang kasalukuyang build ng laro ng `IOException` ("The process cannot access the file ... because it is being used by another process", dahil bukas pa sa laro ang file mula sa paghahanap sa pangalan nito) at nananatili ang file. Kapag pinayagan ang Read User Files, nabubura nito ang file na inilagay ng manlalaro sa folder. |
| `void RenameFile(string oldFileName, string newFileName)` | Walang ginagawa kung walang file na katumbas ng lumang pangalan. Naglalabas ng `IOException` na may mensaheng "Target file already exists." kung ginagamit na ang bagong pangalan. Para sa naka-save na file, nagsusulat ito ng kopya sa bagong pangalan (kailangan dito ang Read User Files sa build na ito) at saka naglalabas ng `IOException` habang binubura ang luma, kaya nananatili ang parehong pangalan. |
| `bool FileExists(string fileName)` | Ibinabalik ang `false` sa halip na maglabas ng exception kung walang file na katumbas ng pangalan, kaya tawagin ito bago ang `ReadFile`, `GetFileSize` o `DeleteFile`. Naglalabas pa rin ng exception para sa mga pangalang hindi pinapayagan ng [mga tuntunin sa pangalan ng file](#file-names) (nagtatapos sa `.wasmdata` o wala nang natira matapos alisin ang mga character). |
| `string[] GetFiles()` | Mga pangalan ng lahat ng naka-save na file, pati ng bawat file na inilagay ng manlalaro sa folder. |
| `int GetFileSize(string fileName)` | Laki sa disk, kasama ang data, header na 129 byte at pangalan ng file. |
| `long GetTotalSize()` | Bilang ng byte na ginagamit ng world, ayon sa paraan ng pagbibilang para sa quota. Naglalabas ng `DirectoryNotFoundException` hangga't hindi nalilikha ng ibang tawag ang folder ng world. Nalilikha ito sa anumang tawag sa `FileExists`. |
| `long GetTotalCapacity()` | Quota sa byte. Gumagana kahit walang pahintulot at nagbabalik ng 0 para sa world na hindi pa nasasagot ng manlalaro ang kahilingan. |

May dalawang member ang `CVRFile`, ang `Bytes` at `int Length`. Sa laro, ang `Bytes` ay isang `Span<byte>` na tumutukoy sa memory na pag-aari ng `CVRFile`. Nire-release ang memory kapag inalis na ng garbage collector ang object, kaya kopyahin ito gamit ang `file.Bytes.ToArray()` kung kailangan pa ang data matapos ang mabilisang pagbasa. Sa kopya ng CCK na ginagamit ng Unity sa pag-compile ng mga script, idineklara ang `Bytes` bilang `byte[]`, kaya idagdag ang `using System.Linq;` upang ma-compile ang linyang iyon sa parehong environment.

Ang mga type ng exception sa pahinang ito ang mga pangalang nakalagay sa log ng laro. Sinasalo ng script ang mga ito bilang `Exception` at makukuha ang mensahe ng laro gamit ang `e.GetBaseException().Message` (ipinapaliwanag ang dahilan sa [Mga error ng compiler at pag-debug](errors-and-debugging.md#exceptions-in-your-script)), kaya ilagay ang code para sa storage sa loob ng `try`/`catch`.

## Quota [#the-quota]

Ang quota ay ang `FileStorageStorageLimit` na na-save ng manlalaro para sa world. Ito ang value ng slider sa sagot niya, 4 MB kung pinanatili ang default na value ng kahilingan, at 0 kung hindi pa siya nakasagot. Ibinabalik ng `GetTotalCapacity()` ang quota at ng `GetTotalSize()` ang nagamit na.

Binibilang ang bawat naka-save na file ayon sa laki nito sa disk, kasama ang data, 129 byte at haba ng pangalan. Nasa folder din ang `index.wasmdata`, isang file na awtomatikong sinusulatan ng laro tuwing may tawag na nakahanap ng umiiral na file. Hindi ito ginagamit sa paghahanap ng mga file ng script, ngunit kasama rin ito sa quota. Hindi kabilang sa quota ang mga file na mismong manlalaro ang naglagay sa folder.

| Limitasyon | Mangyayari |
| --- | --- |
| Quota | Kung lalampas sa quota ang kabuuang laki dahil sa pagsulat, naglalabas ng exception bago magsulat, kaya nananatili ang dating laman ng file. Ang mensahe ay "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". Kapag pinapatungan ang file, diperensiya lamang sa laki ang binibilang. Kasama sa pagsusuri ang mga byte na isusulat ngunit hindi ang header ng bagong file, kaya maaaring lumampas ang laki ng folder sa quota nang katumbas ng laki ng isang header. |
| 1000 file | Kapag mayroon nang 1000 naka-save na file sa folder, naglalabas ng exception ang paggawa ng bagong file na may mensaheng "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". Kabilang sa 1000 ang index file ng laro. Hindi makabubura ng naka-save na file ang `DeleteFile` sa kasalukuyang build ng laro, kaya gamitin muli ang mga pangalan sa halip na gumawa ng bago. |
| Ibinabang quota | Kung ibinaba ng manlalaro ang quota nang mas mababa sa nagamit na, nananatili at mababasa pa rin ang mga file, ngunit magtatagumpay lamang ang pagsulat kung pasok sa quota ang kabuuang laki pagkatapos nito. Hindi makabubura ng naka-save na file ang `DeleteFile` sa kasalukuyang build ng laro, kaya ang tanging paraan upang makabalik sa loob ng quota ay patungan ang isang file ng mas kaunting data. Kailangang sapat na ang isang pagsulat na iyon upang maipasok sa quota ang kabuuang laki (diperensiya lamang ang binibilang kapag pinapatungan ang file). |

Para madagdagan ang espasyo, humingi muli ng pahintulot gamit ang mas mataas na `FileStorageStorageLimit` (isa sa mga value na mapipili sa slider), o ituro sa manlalaro ang pahina ng Permissions ng world sa Main Menu, kung saan maaari niyang taasan ang quota.

## Mga pangalan ng file [#file-names]

Pangalan ang ginagamit upang tukuyin ang file, at ginagawang pangalan ng file sa disk ng laro ang hash nito. Iisang antas lamang ang mga pangalan sa storage at walang mga subfolder, kaya isama sa pangalan mismo ang anumang pagpapangkat, gaya ng `slot1-progress.bin`.

| Tuntunin | Epekto |
| --- | --- |
| Inaalis ang mga character na hindi pinapayagan ng Windows sa pangalan ng file (`\ / : * ? " < > \|` at mga control character), pati ang mga espasyo sa simula at dulo | Iisang file ang `saves/slot1.bin` at `savesslot1.bin`. Kung walang natira sa pangalan, naglalabas ng `ArgumentException` na may mensaheng "Given file name is not valid". |
| Hindi pinapayagan ang mga pangalang nagtatapos sa `.wasmdata` | Naglalabas ang mga ito ng `UnauthorizedAccessException` na may mensaheng "Accessing raw contents of internal files is not allowed." |
| ASCII lamang | Nase-save ang pangalang may ibang character ngunit hindi na mahahanap sa kasalukuyang build ng laro. Ibinabalik ng `FileExists` ang `false`, kabilang pa rin ang file sa quota, at maling anyo ng pangalan ang ibinabalik ng `GetFiles`. |
| Hanggang 100 character lamang ang pangalan | Pinuputol ang mas mahahabang pangalan sa 101 character, at kapag may file nang 101 character ang pangalan, naglalabas ng exception ang `GetFiles`. |
| Case sensitive ang mga pangalan | Magkaibang file ang `Save.bin` at `save.bin`. |

## Pagbasa ng sariling mga file ng manlalaro [#reading-the-players-own-files]

Kapag pinayagan ang `FileStorageReadRawFiles` (Read User Files sa prompt), nahahanap din ng `ReadFile` ang mga file na kinopya ng manlalaro sa folder na `LocalStorage` ng world gamit ang pangalan ng file, at ibinabalik ang mga ito ayon sa pagkakasulat sa disk. Hindi kabilang ang mga ito sa quota. Sa ganitong paraan makapaglo-load ang world ng content mula sa manlalaro, gaya ng mga ROM para sa emulator. Kung may naka-save na file na kapangalan, iyon ang unang ginagamit sa halip na file ng manlalaro.

Inililista ng `GetFiles` ang mga file ng manlalaro kahit hindi pinayagan ang Read User Files. Kailangan lamang ang pahintulot upang basahin ang mga ito. Nakasaad sa prompt na hindi mababago ng world ang mga file na ito, ngunit sa kasalukuyang build ng laro, kapag pinayagan ang Read User Files, binubura ng `DeleteFile` ang file ng manlalaro kung pangalan nito ang ginamit, kaya huwag itong galawin. Nagse-save ang `RenameFile` ng kopya sa bagong pangalan, saka naglalabas ng exception at iniiwan ang file ng manlalaro. Lumilikha ang `WriteFile` sa parehong pangalan ng naka-save na file na magtatago sa file ng manlalaro mula noon.

## Mga pagkakaiba sa kasalukuyang build ng laro [#differences-in-the-current-game-build]

Mas luma ang code ng storage sa public-scripting build 27800895 kaysa sa kopya sa CCK 4.0.3-Preview.2-WASM, at ang kopya ng CCK ang ginagamit sa test mode ng Unity editor. Maaaring mabigo sa laro ang script na maayos namang nakapag-save sa editor, kaya sundin ang kolum para sa laro.

| Tawag | Kasalukuyang build ng laro | CCK 4.0.3-Preview.2-WASM sa editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` o `RenameFile` sa pangalang walang katumbas na file | Naglalabas ng `ArgumentNullException` maliban kung pinayagan ang `FileStorageReadRawFiles` | Gumagawa ng file |
| `WriteFile(name, bytes, offset)` sa pangalang walang katumbas na file | Naglalabas ng exception, may pahintulot man o wala para sa mga raw file (`ArgumentNullException` o `FileNotFoundException`) | Gumagawa ng file |
| `ReadFile(name)` o `GetFileSize(name)` para sa pangalang walang katumbas na file | Naglalabas ng exception (`ArgumentNullException` kung walang pahintulot para sa mga raw file, `FileNotFoundException` kung mayroon) | Ibinabalik ang file na walang laman o `0` |
| `DeleteFile(name)` para sa pangalang walang katumbas na file | Naglalabas ng `ArgumentNullException` maliban kung may pahintulot para sa mga raw file | Walang ginagawa |
| `DeleteFile` sa naka-save na file | Naglalabas ng `IOException` at nananatili ang file | Binubura ang file |
| `RenameFile` sa naka-save na file | Nagsusulat sa bagong pangalan, saka naglalabas ng `IOException` at nananatili ang parehong pangalan | Pinapalitan ang pangalan |
| `WriteFile(name, bytes, offset)` kung higit sa 0 ang `offset` | Pinananatili ang buong dating laman at idinaragdag ang `bytes` sa dulo, anuman ang offset | Kinokopya ang unang `offset` na byte (pinupunan ng mga zero ang bahaging lampas sa dulo), isinusulat ang `bytes`, saka pinananatili ang natitira sa dating laman |
| `ReadFile(name, offset, 0)` kung higit sa 0 ang `offset` | Ibinabalik ang file na walang laman | Binabasa mula sa `offset` hanggang sa dulo |
| `GetFileSize(name)` | Laki sa disk, kasama ang header na 129 byte at pangalan | Haba lamang ng data |
| `GetFiles()` | Inililista rin ang bawat file na inilagay ng manlalaro sa folder, may pahintulot man o wala para sa mga raw file | Inililista lamang ang mga file ng manlalaro kung may pahintulot para sa mga raw file |
| `GetTotalSize()` bago malikha ng ibang tawag ang folder | Naglalabas ng `DirectoryNotFoundException` | Ibinabalik ang `0` |
| `DeleteFile` sa file ng manlalaro | Binubura ang file | Naglalabas ng `UnauthorizedAccessException` |
| `RenameFile` sa file ng manlalaro | Nagse-save ng kopya sa bagong pangalan, saka naglalabas ng `IOException` at nananatili ang file ng manlalaro | Naglalabas ng `UnauthorizedAccessException` |
| Negatibong `offset` o `length` | Hindi sinusuri | Naglalabas ng `ArgumentOutOfRangeException` |
| Mga pangalang may character na hindi sakop ng ASCII | Nase-save ngunit hindi na mahahanap | Gumagana |
| `index.wasmdata` | Hindi ginagamit sa paghahanap ng file, ngunit sinusulatan ito ng mga tawag na nakahanap ng umiiral na file at kabilang ito sa quota | Hindi ginagamit |

Hangga't wala pa sa build ng laro ang mas bagong code, hingin ang `FileStorageReadRawFiles` kasama ng `FileStorageApiAllowed`, gumamit ng maiikling pangalan na ASCII lamang, tawagin ang `FileExists` bago ang `ReadFile`, `GetFileSize` o `DeleteFile` (nalilikha rin sa isang tawag sa `FileExists` ang folder na kailangan ng `GetTotalSize`), suriin ang parehong flag bago gumawa ng file, at muling isulat ang buong file gamit ang `WriteFile(name, bytes)` sa halip na baguhin ang isang bahagi sa offset. Para magdagdag sa dulo, gumawa ng file gamit ang `WriteFile(name, bytes)` at gamitin lamang ang `WriteFile(name, bytes, GetFileSize(name))` kapag mayroon nang file. Gumagana ito sa build ng laro dahil sa anumang offset na higit sa 0, sa dulo idinaragdag ang data.

## Ligtas na pag-save [#saving-safely]

Kapag buong file ang isinusulat, sa pansamantalang file muna napupunta ang data at iyon ang ipinapalit sa luma. Sa kasalukuyang build ng laro, binubura muna ang lumang file at natutuloy ang pagpapalit kahit nabigo ang pagsulat bago matapos (halimbawa, kung puno na ang disk), kaya maaaring maiwan ang file na kulang ang laman. Walang problema kung nabigo lamang ang pagsusuri sa quota dahil naglalabas ito ng exception bago may mabago. Kung mahalagang hindi mawala ang naka-save na data, magtabi ng dalawang kopya at salit-salitang sulatan ang mga ito tulad sa halimbawa sa ibaba. Maglagay rin ng numero ng bersiyon sa data upang matukoy kung sira o luma na ang file.

Tinatakpan ng laro ang tunay na anyo ng bawat file gamit ang random na key na nakasulat sa mismong file. Tinatawag itong encrypted sa prompt, ngunit sapat lamang ito upang hindi agad makita ang laman. Maaaring basahin o baguhin ng sinuman ang sariling naka-save na data. Huwag maglagay ng lihim na data sa storage at suriin ang bawat value na nilo-load, dahil maaaring binago ito ng manlalaro.

## Halimbawa [#example]

May dalawang save slot ang script ng world na ito. Salitan itong nagsusulat sa mga slot at nilo-load ang pinakabagong slot na nababasa nang walang problema. Tawagin ang `Save` mula sa button o sa sariling code pagkatapos ng pagbabago.

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

Madaling pagsama-samahin ang mga byte gamit ang [BufferWriter at BufferReader](api/buffer-reader-writer.md), tulad sa halimbawang ito. Nagse-save ng text ang halimbawang [Notepad na may storage ng file](examples/05-file-storage-notepad.md), at nasa [Mga pahintulot sa world](world-permissions.md#complete-example) ang halimbawa ng pag-save ng mga setting na gumagana pa rin kapag tinanggihan ng manlalaro ang pahintulot para sa storage.

## Lokasyon ng mga file [#where-the-files-are]

May sariling folder ang bawat world, kaya hiwalay ang quota at mga pangalan ng file ng bawat isa.

| System | Folder |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux na gumagamit ng Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` sa loob ng Steam library kung saan nakalagay ang laro |

Binubuksan ito ng button na Open Storage Folder sa pahina ng mga pahintulot ng world. Nakapangalan ang mga naka-save na file bilang `<hash>.wasmdata`, kaya hindi matutukoy ang bawat isa sa pangalan lamang. Nananatili naman ang sariling pangalan ng file na inilagay ng manlalaro. Gumagamit ang Build & Test session ng sariling world ID na hiwalay sa na-publish na world. Para magsimula muli sa testing nang walang naka-save na data, umalis sa world, burahin ang folder na `LocalStorage` at i-load muli ang world. Burahin din ang katabing `WasmPermissions.json` upang lumabas muli ang prompt para sa pahintulot.

## Mga kaugnay na pahina [#related]

Tinalakay sa [Mga pahintulot sa world](world-permissions.md) ang paghingi ng pahintulot para sa storage at ang quota. Nasa [Mga limitasyon](limits.md) ang talaan ng lahat ng limitasyon, at ipinapaliwanag sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) kung ano ang puwedeng gamitin o baguhin ng script sa labas ng storage.
