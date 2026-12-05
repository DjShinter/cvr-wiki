---
title: Storage ng File
description: Paano nagse-save ang mga world script ng CVR ng mga file na magagamit pa sa susunod na session, paano iniimbak ang mga ito sa disk, paano gumagana ang quota na inaprubahan ng user, at saan pumapalya ang kasalukuyang build ng laro.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Puwedeng mag-save ang mga world script ng data na magagamit pa sa susunod na session. Para lang sa world ang storage na ito. May sariling folder ang bawat world, `ChilloutVR/WorldData/{worldId}/LocalStorage/`, sa ilalim ng lokal na folder ng application data. Naka-mask sa XOR ang bawat file gamit ang random na 128-byte na key. Pangalan ang ginagamit mo para tukuyin ang file, at hash ng pangalan ang gamit sa disk, kaya parang key-value store ito. Nasa mga pahintulot ng world ang quota. 4 MB ito maliban kung humiling ka ng mas malaki.

## Mga kailangan

Gumamit ng world script. Nasa world linker lang ang mga function ng `FileStorage`. Sa prop o avatar, stub lang ang bawat tawag at default na value ang ibinabalik nito.

Kailangan ding aprubahan ng user ang pahintulot ng world na `FileStorageApiAllowed`. Hangga't wala pa ito, magto-throw ang bawat tawag ng `WasmAccessDeniedException` na may mensaheng "File Storage API is currently not permitted." (Tingnan ang [Mga Pahintulot ng World](world-permissions.md).) Kailangang pasok sa inaprubahang `FileStorageStorageLimit` ang lahat ng isusulat mo.

Sa kasalukuyang build ng laro, kailangan mo rin ng `FileStorageReadRawFiles` para gumawa ng file. Kapag wala ito, walang resulta ang paghahanap sa pangalang wala pang katumbas na file, at magto-throw ng `ArgumentNullException` ang unang `WriteFile` para sa pangalang iyon. Nasa [Mga pagkakaiba sa kasalukuyang build ng laro](#differences-in-the-current-game-build) ang mga detalye.

## Paghingi ng pahintulot

Sa kasalukuyang CCK stub, simpleng wrapper ang `WasmScripting.FileStorage` na direktang nagpapasa ng bawat tawag sa `FileStorageManager`. Wala itong mga helper na `CanUseFileStorage` o `RequestUseFileStorage`, kaya ikaw mismo ang tatawag sa `WorldPermissions.Request`. Humingi rin ng pahintulot na magbasa ng raw file para makagawa ka ng mga bagong file sa kasalukuyang build ng laro.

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

Pagkatapos, i-handle ang `OnWorldPermissionsChanged` para maituloy mo ang operasyon kapag pumayag na ang user. Puwedeng payagan ng user ang storage pero tanggihan ang pagbasa ng raw file, kaya suriin ang dalawang flag.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Saklaw ng API

May labing-isang host function na dinefine ang `FileStorageBindings` (ang kopya sa CCK ay `WasmScripting.FileStorageBindings`) sa import module na `CVR`. Sa world linker lang nakabind ang mga ito. Sinusuri ng bawat isa ang access gamit ang `(Any, Any, Any)`, saka nito tinatawag ang `FileStorageManager.CheckAPIAccess`.

| Guest API (`WasmScripting.FileStorage`) | Host import | Mga tala |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Buong file. Naglalaan ang host ng espasyo para sa resulta sa guest memory. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Isang range. Walang laman ang resulta kung lampas ito sa dulo ng file. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Pinapalitan ang file at sinusunod ang quota. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Para sana ito sa pagsulat sa isang offset. Sa kasalukuyang build ng laro, nagdadagdag ito sa dulo (tingnan sa ibaba). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Sa loob lang ng parehong world. Nagto-throw ng `IOException` kung may file na sa bagong pangalan. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Lahat ng pangalan. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Bilang ng byte sa disk sa kasalukuyang build ng laro, kasama ang header. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Bilang ng byte na ginagamit ng world na ito. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Kasalukuyang quota. |

UTF-8 ang encoding ng mga pangalang ipinapasa sa pagitan ng host at guest (`WasmBindingUtils.ReadString`).

## Ayos ng mga file sa disk

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

Ganito isinusulat ng `FileStorageManager` ang bawat `.wasmdata` file.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Sa `{hash}.part.wasmdata` muna isinusulat ang data. Pagkatapos magsulat, binubura ng laro ang lumang `{hash}.wasmdata` at inililipat sa puwesto nito ang pansamantalang file. Ginagawa pa rin ito kahit may exception habang nagsusulat, kaya puwedeng maputol ang maiwang file kapag pumalya ang pagsulat.

Kasama ang `index.wasmdata` sa quota at sa limitasyong 1000 file, gaya ng ibang `.wasmdata` file. Sa kasalukuyang build ng laro, walang nahahanap na file sa index. Kapag nakakita ng katugmang record, humihinto ang paghahanap nang hindi nakukuha ang file, kaya ini-scan ng laro ang folder. Kapag nahanap ang file sa pag-scan, nagsusulat ang laro ng isa pang record na may sukat na (32 + haba ng pangalan) × 2 + 2 byte sa posisyon kung saan tumigil ang pagbasa sa index. Kapag maliit ang index, nasa dulo ng file ang posisyong iyon, kaya lumalaki ang index. Kapag mas malaki na ang index kaysa sa read buffer o maagang nakakita ng katugmang record, puwedeng mapatungan ng bagong record ang mga dati nang byte. Sa parehong kaso, hindi maaasahan ang index bilang talaan ng mga file mo at kasama sa quota ang buong laki nito.

## Pagtukoy sa file ayon sa pangalan

Magpasa ng mga pangalang gaya ng `"player_stats.bin"` o `"session/last-run.json"`. Gawing bahagi ng pangalan ang anumang pagpapangkat. Iisang namespace lang ito dahil hash ng buong pangalan ang gamit sa disk, kaya walang nagagawang subfolder kapag may slash sa pangalan.

## Quota

4 MB ang default na hinihiling (`FileStorageStorageLimit = 4194304` sa `WorldPermissions` at sa CCK stub). 0 ang limitasyon ng world kung wala pang naipatupad na kahilingan. Puwedeng baguhin ng user ang limitasyon sa unang prompt ng pahintulot o sa CVR UI pagkatapos. May 46 na pagpipilian mula 1 KB hanggang 16 GB.

Kapag lalampas sa quota ang pagsulat (`sum(file sizes) + bufferSize` ay higit sa `_maxSizeLimit`), sinusuri ng `FileStorageManager.CheckCanWrite` ang laman ng folder, hinaharang ang pagsulat at nagto-throw ng exception. May exception din kapag gumawa ka ng bagong `.wasmdata` habang may 1000 na (`MaxFileLimit = 1000` ang limitasyon). Ibinabalik ng `GetTotalCapacity()` ang kasalukuyang limitasyon. Ibinabalik naman ng `GetTotalSize()` ang kasalukuyang gamit, kasama ang mga header at ang index.

## Mga raw file

Kapag pinayagan ang pangalawang flag na `FileStorageReadRawFiles`, mababasa ng world ang mga raw file na inilagay mismo ng user (mga file na hindi isinulat ng script) at hindi kasama sa quota ang mga ito. Para ito sa malalaking read-only na content pack na sadyang inilalagay ng user sa folder. Sakop pa rin ng quota ang pagsulat.

Sa kasalukuyang build ng laro, inililista ng `GetFiles` ang lahat ng file sa `LocalStorage/` na walang extension na `.wasmdata`, nakabigay man o hindi ang pahintulot para sa flag. Kailangan mo pa rin ng flag para mabasa ang isang raw file ayon sa pangalan. Itinuturing ang mga ito na `IsUserFile` at walang XOR o quota. Kapag ginamit mo ang `DeleteFile` o `RenameFile` sa isa sa mga ito, mabubura o malilipat ang mismong file ng user.

## Mga pagkakaiba sa kasalukuyang build ng laro

Mas luma ang `FileStorageManager` sa build ng laro (public-scripting, build 27001621) kaysa sa nasa CCK 4.0.3-Preview.2-WASM. Kopya ng CCK ang pinapatakbo ng test mode sa editor, kaya puwedeng mag-save nang maayos ang script sa Play Mode pero pumalya sa laro. Sundin ang column para sa build ng laro kapag nagsusulat ka ng script.

| Tawag | Kasalukuyang build ng laro | CCK 4.0.3-Preview.2-WASM sa editor |
| --- | --- | --- |
| `WriteFile(name, bytes)` o `RenameFile` gamit ang pangalang wala pang file | Nagto-throw ng `ArgumentNullException` kung walang pahintulot na `FileStorageReadRawFiles` | Gumagawa ng file |
| `WriteFile(name, bytes, offset)` gamit ang pangalang wala pang file | Nagto-throw may pahintulot man o wala para sa raw file (`ArgumentNullException` o `FileNotFoundException`) | Gumagawa ng file |
| `ReadFile(name)` o `GetFileSize(name)` para sa pangalang walang file | Nagto-throw (`ArgumentNullException` kung walang pahintulot para sa raw file, `FileNotFoundException` kung mayroon) | Nagbabalik ng file na walang laman o `0` |
| `DeleteFile(name)` para sa pangalang walang file | Nagto-throw ng `ArgumentNullException` kung walang pahintulot para sa raw file | Walang ginagawa |
| `WriteFile(name, bytes, offset)` na may `offset` na higit sa 0 | Pinapanatili ang buong lumang laman at idinadagdag ang `bytes` sa dulo anuman ang offset | Kinokopya ang unang `offset` na byte (dinadagdagan ng mga zero kung lampas sa dulo), isinusulat ang `bytes`, saka pinapanatili ang natitirang lumang laman |
| `ReadFile(name, offset, 0)` na may `offset` na higit sa 0 | Nagbabalik ng file na walang laman | Nagbabasa mula sa `offset` hanggang sa dulo |
| `GetFileSize(name)` | Laki sa disk, kasama ang 129-byte na header at ang pangalan | Haba lang ng data |
| `GetFiles()` | Inililista rin ang lahat ng file na walang extension na `.wasmdata`, may pahintulot man o wala para sa raw file | Inililista lang ang mga file ng user kung may pahintulot para sa raw file |
| `GetTotalSize()` bago makagawa ang ibang tawag ng `LocalStorage/` | Nagto-throw ng `DirectoryNotFoundException` | Nagbabalik ng `0` |
| `DeleteFile` o `RenameFile` sa raw file ng user | Binubura o inililipat ang file | Nagto-throw ng `UnauthorizedAccessException` |
| Negatibong `offset` o `length` | Hindi sinusuri | Nagto-throw ng `ArgumentOutOfRangeException` |
| Mga pangalang may character na wala sa ASCII | Nase-save pero hindi na nahahanap ulit. Bilang ng character ang nasa header, pero bilang ng byte sa UTF-8 ang ipinangkukumpara sa paghahanap. | Gumagana |
| `index.wasmdata` | Hindi ginagamit para hanapin ang file, pero sinusulatan ito ng mga tawag na nakahanap ng umiiral na file, kaya puwede itong lumaki o mapatungan ang mga record nito | Hindi ginagamit |

Habang wala pa sa build ng laro ang mas bagong code, hilingin ang `FileStorageReadRawFiles` kasama ng `FileStorageApiAllowed`. ASCII lang ang gamitin mo sa mga pangalan ng file at tawagin ang `FileExists` bago ang `ReadFile`, `GetFileSize` o `DeleteFile`. Isang tawag lang sa `FileExists` ang kailangan para magawa rin ang folder na kailangan ng `GetTotalSize`. Suriin ang parehong flag bago gumawa ng file at isulat ulit ang buong file gamit ang `WriteFile(name, bytes)` kapag may babaguhin ka sa isang offset. Kung magdadagdag ka ng data sa dulo, gawin muna ang file gamit ang `WriteFile(name, bytes)` at gamitin lang ang `WriteFile(name, bytes, GetFileSize(name))` kapag may file na. Gumagana ito sa build ng laro dahil sa dulo isinusulat ang data kapag higit sa 0 ang offset.

## Atomicity

Dumadaan sa pansamantalang file ang pagsulat ng buong file. Sa kasalukuyang build ng laro, binubura muna ang lumang file bago ilipat sa puwesto nito ang pansamantalang file. Natutuloy ang paglipat kahit pumalya ang pagsulat. Kung mahalagang mapanatili ang save mo, magtabi ng isa pang kopya o maglagay ng version byte sa data. Hindi rin atomic ang bahagyang pagsulat.

## Seguridad

Walang cryptographic na proteksiyon ang storage. Binabago lang ng XOR ang anyo ng data, at nasa takdang posisyon sa file ang key. Mababasa ang data ng sinumang may access sa filesystem. Gamitin ito para sa ordinaryong saved state at ilayo rito ang mga credential, token at iba pang secret.

Nasa folder na `{worldId}` ang laman, kaya may sariling quota at namespace ang bawat world.

## Paggamit ng binary data

Walang nakatakdang type ang mga byte na laman ng file, kaya ikaw ang pipili ng format ng serialization.

| Data | Format |
|------|--------|
| Maliit na structured na state | JSON (available sa .NET sa pamamagitan ng `System.Text.Json`). |
| Binary na may nakatakdang layout | `BinaryWriter` / `BinaryReader` o `MemoryMarshal.AsBytes`. |
| Mga array ng primitive na type | `MemoryMarshal.AsBytes` lang para mabilis magamit ulit. |

## Source

| Type | Gamit |
|------|------|
| `FileStorageManager` | Format ng XOR sa disk, pagpapatupad ng quota, limitasyong 1000 file at 100 character sa pangalan ng file. |
| `FileStorageBindings` | Mga host binding (11 function). |
| `CVRFile` | Wrapper ng resultang ibinabalik sa guest (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Shim na ginagamit ng guest. |

## Kaugnay na mga page

Nasa [Mga Pahintulot ng World](world-permissions.md) ang paliwanag sa flag ng pahintulot at sa slider ng quota. Nasa [Mga Pahintulot](permissions.md) naman kung bakit sa world lang available ang API. Makikita mo kung paano gamitin ang lahat ng ito sa [halimbawa ng Notepad na may Storage ng File](examples/05-file-storage-notepad.md).
