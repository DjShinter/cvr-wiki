---
title: Storage ng file
description: Pag-save ng mga file mula sa mga script ng world sa CVR para magamit sa mga susunod na session, kasama ang format sa disk, ang quota na inaaprubahan ng user at ang mga problema sa kasalukuyang build ng laro.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Sa mga script ng world lamang maaaring mag-save ng data na magagamit pa sa mga susunod na session. Walang ganitong kakayahan ang mga script ng prop at avatar. Sa lokal na folder ng application data, may sariling folder ang bawat world na `ChilloutVR/WorldData/{worldId}/LocalStorage/`, kung saan naka-mask sa XOR ang data ng bawat file gamit ang random na key na 128 byte. Gumagana itong parang key-value store dahil pangalan ng file ang ipinapasa sa API at hash ng pangalang iyon ang ginagamit sa disk. Nakatakda sa mga pahintulot sa world ang quota na 4 MB, maliban kung mas malaki ang hinihiling.

## Mga kinakailangan [#prerequisites]

Kailangang world script ang tumawag sa API dahil sa world linker lamang naroon ang mga function ng `FileStorage`. Sa prop o avatar, stub na walang ginagawa ang bawat function at default na value ang ibinabalik sa bawat tawag.

Hangga't hindi pa inaaprubahan ng user ang pahintulot na `FileStorageApiAllowed` para sa world, naglalabas ang bawat tawag ng `WasmAccessDeniedException` na may mensaheng "File Storage API is currently not permitted." Tingnan ang [Mga pahintulot sa world](world-permissions.md). Kailangang magkasya ang lahat ng isusulat sa inaprubahang `FileStorageStorageLimit`.

Kailangan din ang `FileStorageReadRawFiles` upang makagawa ng file sa kasalukuyang build ng laro. Kung walang ganitong pahintulot, walang ibinabalik ang paghahanap kapag wala pang file sa ibinigay na pangalan, kaya naglalabas ng `ArgumentNullException` ang unang tawag sa `WriteFile` para sa pangalang iyon. Nasa [Mga pagkakaiba sa kasalukuyang build ng laro](#differences-in-the-current-game-build) ang mga detalye.

## Paghingi ng pahintulot [#permission-request]

Sa kasalukuyang stub ng CCK, direktang ipinapasa ng wrapper na `WasmScripting.FileStorage` ang bawat tawag sa `FileStorageManager`. Kailangang direktang tawagin ng script ang `WorldPermissions.Request` dahil walang helper na `CanUseFileStorage` o `RequestUseFileStorage`. Isama sa kahilingan ang pahintulot na magbasa ng mga raw file upang makagawa rin ng mga bagong file sa kasalukuyang build ng laro.

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

Maglagay ng handler para sa `OnWorldPermissionsChanged` upang maipagpatuloy ng script ang operasyon kapag pumayag na ang user. Suriin ang parehong flag dahil puwedeng payagan ng user ang storage habang tinatanggihan ang pagbasa ng mga raw file.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Saklaw ng API [#api-surface]

Tinutukoy ng `FileStorageBindings` (`WasmScripting.FileStorageBindings` sa CCK) ang labing-isang host function sa import module na `CVR`. Sa world linker lamang naka-bind ang mga function na ito, at bawat isa ay nagsusuri muna ng access gamit ang `(Any, Any, Any)` bago tawagin ang `FileStorageManager.CheckAPIAccess`.

| API ng guest (`WasmScripting.FileStorage`) | Import mula sa host | Mga tala |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Binabasa ang buong file, at naglalaan ang host ng espasyo para sa resulta sa guest memory. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Binabasa ang tinukoy na range at walang laman ang resulta kung lumampas ang range sa dulo ng file. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Pinapalitan ang file kung pasok sa quota ang pagsulat. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Para sa pagsulat sa tinukoy na offset, bagaman sa dulo ito nagdaragdag ng data sa kasalukuyang build ng laro (tingnan sa ibaba). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Nagpapalit ng pangalan sa loob ng iisang world at naglalabas ng `IOException` kung may file na sa bagong pangalan. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Mga pangalan ng lahat ng file. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Laki ng file sa disk sa bilang ng byte, kasama ang header sa kasalukuyang build ng laro. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Kabuuang bilang ng byte na nagagamit ng world. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Quota na kasalukuyang nakatakda. |

Ipinapasa ang mga pangalan sa pagitan ng guest at host sa encoding na UTF-8 (`WasmBindingUtils.ReadString`).

## Estruktura ng mga file sa disk [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

Ito ang format na sinusunod ng `FileStorageManager` sa pagsulat ng bawat `.wasmdata` file.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Sa `{hash}.part.wasmdata` muna napupunta ang data. Kapag tapos na ang pagsulat, binubura ng laro ang lumang `{hash}.wasmdata` at inilalagay ang pansamantalang file sa puwesto nito. Pinapalitan pa rin ng laro ang file kapag nagkaroon ng exception sa kalagitnaan ng pagsulat, kaya maaaring mas maikli ang file na maiwan.

Kasama sa quota at sa limitasyong 1000 file ang `index.wasmdata`, gaya ng iba pang `.wasmdata` file. Sa kasalukuyang build ng laro, walang file na nahahanap sa index. Kahit may makitang katugmang record, humihinto ang paghahanap nang hindi natutukoy ang file, kaya sa folder mismo naghahanap ang laro. Kapag nahanap na roon ang file, sumusulat ang laro ng panibagong record na may sukat na (32 + haba ng pangalan) × 2 + 2 byte kung saan huminto ang pagbasa sa index. Kung maliit ang index, nasa dulo ng file ang posisyong iyon kaya lumalaki ang index. Kung mas malaki na ito kaysa sa read buffer o huminto nang maaga ang paghahanap dahil may nakitang katugmang record, maaaring mapatungan ng bagong record ang mga byte na naroon na. Alinman ang mangyari, hindi maaasahan ang index bilang talaan ng mga file at kasama pa rin sa quota ang buong laki nito.

## Pagtukoy sa file ayon sa pangalan [#addressing]

Magpasa ng lohikal na pangalan gaya ng `"player_stats.bin"` o `"session/last-run.json"`. Dahil hina-hash ang buong pangalan, walang nagagawang subfolder kahit may slash at iisang hash lang ang pangalan ng file sa disk. Nasa iisang namespace na walang hierarchy ang mga file, kaya sa pangalan mismo ilagay ang anumang pagpapangkat.

## Quota [#quota]

Bagaman 4 MB ang default sa kahilingan (`FileStorageStorageLimit = 4194304` sa `WorldPermissions` at sa stub ng CCK), 0 ang limitasyon ng world hangga't wala pang nailalapat na kahilingan. Maaaring baguhin ng user ang limitasyon sa unang prompt para sa pahintulot o sa CVR UI pagkatapos. May 46 na antas na mapagpipilian, mula 1 KB hanggang 16 GB.

Sinusuri ng `FileStorageManager.CheckCanWrite` ang laman ng folder. Kung mas mataas ang `sum(file sizes) + bufferSize` kaysa sa `_maxSizeLimit`, hinaharang nito ang pagsulat at naglalabas ng exception. May exception din kapag may 1000 file na at may pagtatangkang gumawa ng panibagong `.wasmdata` (`MaxFileLimit = 1000` ang limitasyon). Ibinabalik ng `GetTotalCapacity()` ang kasalukuyang quota, habang ibinabalik ng `GetTotalSize()` ang nagagamit na espasyo, kasama ang mga header at ang index.

## Mga raw file [#raw-files]

Pinapayagan ng ikalawang flag na `FileStorageReadRawFiles` ang world na magbasa ng mga raw file na inilagay mismo ng user at hindi isinulat ng script. Hindi kasama sa quota ang mga file na ito. Para ang flag sa malalaking read-only na content pack na sadyang inilalagay ng user sa folder, at sakop pa rin ng quota ang pagsulat.

Sa kasalukuyang build ng laro, inililista ng `GetFiles` ang lahat ng file sa `LocalStorage/` na hindi nagtatapos sa `.wasmdata`, may pahintulot man o wala. Kailangan pa rin ang flag upang mabasa ang raw file gamit ang pangalan nito. Itinuturing na `IsUserFile` ang mga file na ito, kaya walang XOR at hindi kasama sa quota. Kapag tinawag ang `DeleteFile` o `RenameFile` sa isa sa mga ito, ang mismong file ng user ang binubura o inililipat.

## Mga pagkakaiba sa kasalukuyang build ng laro [#differences-in-the-current-game-build]

Mas luma pa rin ang bersiyon ng `FileStorageManager` sa laro (public-scripting 2026-12-08, build 27217775, ang stable release na 2026.4.0 na may suporta sa scripting) kaysa sa CCK 4.0.3-Preview.2-WASM. Bersiyon ng CCK ang gamit sa test mode ng editor, kaya maaaring mag-save nang maayos ang script sa Play Mode at pumalya sa mismong laro. Iayon ang script sa kolum para sa kasalukuyang build ng laro.

| Tawag | Kasalukuyang build ng laro | CCK 4.0.3-Preview.2-WASM sa editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` o `RenameFile` para sa pangalang wala pang katumbas na file | Naglalabas ng `ArgumentNullException` kung walang pahintulot na `FileStorageReadRawFiles` | Nililikha ang file |
| `WriteFile(name, bytes, offset)` para sa pangalang wala pang katumbas na file | Naglalabas ng exception may pahintulot man o wala para sa mga raw file (`ArgumentNullException` o `FileNotFoundException`) | Nililikha ang file |
| `ReadFile(name)` o `GetFileSize(name)` para sa pangalang walang katumbas na file | Naglalabas ng exception (`ArgumentNullException` kung walang pahintulot para sa mga raw file, `FileNotFoundException` kung mayroon) | Ibinabalik ang file na walang laman o `0` |
| `DeleteFile(name)` para sa pangalang walang katumbas na file | Naglalabas ng `ArgumentNullException` kung walang pahintulot para sa mga raw file | Walang ginagawa |
| `WriteFile(name, bytes, offset)` kung higit sa 0 ang `offset` | Buo pa rin ang dating laman ng file at sa dulo nito idinaragdag ang `bytes`, anuman ang offset | Kinokopya ang unang `offset` na byte (pinupunan ng mga zero ang bahaging lampas sa dulo), isinusulat ang `bytes`, saka iniiwan ang natitira sa dating laman |
| `ReadFile(name, offset, 0)` kung higit sa 0 ang `offset` | Ibinabalik ang file na walang laman | Binabasa ang file mula sa `offset` hanggang sa dulo |
| `GetFileSize(name)` | Laki ng file sa disk, kasama ang header na 129 byte at ang pangalan | Haba lamang ng data |
| `GetFiles()` | Kasama sa listahan ang lahat ng file na hindi nagtatapos sa `.wasmdata`, may pahintulot man o wala para sa mga raw file | Kasama lamang ang mga file ng user kapag may pahintulot para sa mga raw file |
| `GetTotalSize()` bago malikha ng ibang tawag ang `LocalStorage/` | Naglalabas ng `DirectoryNotFoundException` | Ibinabalik ang `0` |
| `DeleteFile` o `RenameFile` sa raw file ng user | Binubura o inililipat ang mismong file | Naglalabas ng `UnauthorizedAccessException` |
| `offset` o `length` na mas mababa sa 0 | Walang pagsusuri sa value | Naglalabas ng `ArgumentOutOfRangeException` |
| Mga pangalang may character na hindi sakop ng ASCII | Nase-save ang file ngunit hindi na ito nahahanap dahil bilang ng character ang nasa header, at sa paghahanap, inihahambing iyon sa bilang ng byte sa UTF-8. | Gumagana ang mga pangalan |
| `index.wasmdata` | Walang file na nahahanap gamit ang index, ngunit sinusulatan ito ng mga tawag na nakahanap ng umiiral na file. Kaya maaaring lumaki ang index o mapatungan ang mga record nito. | Hindi ginagamit |

Habang wala pa sa build ng laro ang mas bagong code, isama ang `FileStorageReadRawFiles` sa paghiling ng `FileStorageApiAllowed`. Limitahan sa ASCII ang mga pangalan ng file at tawagin ang `FileExists` bago ang `ReadFile`, `GetFileSize` o `DeleteFile`. Sapat din ang isang tawag sa `FileExists` para malikha ang folder na kailangan ng `GetTotalSize`. Suriin ang parehong flag bago gumawa ng file. Kung may bahaging babaguhin sa isang offset, gamitin ang `WriteFile(name, bytes)` upang muling isulat ang buong file. Para magdagdag ng data sa dulo, likhain muna ang file gamit ang `WriteFile(name, bytes)` at saka lamang gamitin ang `WriteFile(name, bytes, GetFileSize(name))`. Gumagana ito sa build ng laro dahil sa dulo idinaragdag ang data sa anumang offset na higit sa 0.

## Atomicity ng pagsulat [#atomicity]

Kapag buong file ang isinusulat, sa pansamantalang file muna napupunta ang data. Sa kasalukuyang build ng laro, binubura ang lumang file bago ilipat ang pansamantalang file sa puwesto nito, at natutuloy ang paglipat kahit nabigo ang pagsulat. Kung mahalagang mapanatili ang naka-save na data, magtabi ng ikalawang kopya o maglagay sa data ng byte na tumutukoy sa bersiyon. Hindi rin atomic ang pagsulat ng bahagi lamang ng file.

## Seguridad [#security]

Walang cryptographic na proteksiyon ang storage. Itinatago lamang ng XOR ang tunay na anyo ng data gamit ang key na nasa tiyak na puwesto sa mismong file, kaya mababasa pa rin ang data ng sinumang may access sa filesystem. Gamitin ang storage para sa karaniwang naka-save na state at huwag maglagay rito ng mga credential, token o iba pang lihim na data.

Hiwalay ang quota at namespace ng bawat world dahil nakatali ang nilalaman sa folder na `{worldId}`.

## Paggamit ng binary data [#working-with-binary-data]

Sunod-sunod na byte na walang nakatakdang type ang laman ng file, kaya maaaring pumili ng format para sa serialization.

| Data | Format |
|------|--------|
| Maliit na state na may estruktura | JSON (magagamit sa .NET sa tulong ng `System.Text.Json`). |
| Binary na may takdang ayos | `BinaryWriter` / `BinaryReader` o `MemoryMarshal.AsBytes`. |
| Mga array ng mga primitive na type | Sapat na ang `MemoryMarshal.AsBytes` para mabilis magamit muli ang data. |

## Pinagmulan [#source]

| Uri | Gampanin |
|------|------|
| `FileStorageManager` | Format na gumagamit ng XOR sa disk, pagpapatupad ng quota at mga limitasyong 1000 file at 100 character bawat pangalan ng file. |
| `FileStorageBindings` | Mga binding sa host (11 function). |
| `CVRFile` | Wrapper para sa resultang ibinabalik sa guest (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Shim na tinatawag ng guest. |

## Mga kaugnay na pahina [#related]

Tinalakay sa [Mga pahintulot sa world](world-permissions.md) ang flag para sa pahintulot at ang slider ng quota, habang ipinapaliwanag sa [Mga Pahintulot at Pagkontrol ng Access](permissions.md) kung bakit sa world lamang magagamit ang API. Pinagsasama ang lahat ng ito sa [halimbawa ng Notepad na may storage ng file](examples/05-file-storage-notepad.md).
