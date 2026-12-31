---
title: "05: Notepad na may storage ng file"
description: "Notepad sa world na nagse-save ng text sa disk gamit ang FileStorage, humihingi ng pahintulot sa world at tumatanggap ng input sa mga UI event."
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Nananatili sa computer ng manlalaro ang text sa notepad na ito ng world kahit umalis at bumalik ang manlalaro. Nagta-type ang manlalaro sa `TMP_InputField` at ginagamit ang mga button na Save, Load at Clear upang isulat ang text sa file ng `FileStorage`, basahin itong muli at burahin ito. Sa unang pag-load, humihingi ang script ng pahintulot sa storage ng file sa manlalaro na may quota na 64 KB. Gagana pa rin ito at magpapakita ng mensahe sa status kung tumanggi ang manlalaro. Sa mga world lamang may storage ng file.

## Pag-set up ng scene [#scene-setup]

1. Gumawa sa world ng `Canvas` na nasa world space.
2. Magdagdag ng child na `TMP_InputField` para sa pag-type. Opsyonal ang paggamit ng maraming linya.
3. Magdagdag ng child na `TextMeshProUGUI` para sa mga mensahe ng status, at kung kailangan, magdagdag ng pangalawa para ipakita rin ang na-load na text.
4. Magdagdag ng tatlong child na `Button`: `SaveBtn`, `LoadBtn` at `ClearBtn`.
5. Gumawa ng GameObject na may component na `Notepad`. I-assign sa `Input Field` ang input field, sa `Status Label` ang label ng status at sa `Display Label` ang label na magpapakita rin ng text (o iwan itong blangko). Ang default na value ng `File Name` ay `notepad.txt`.
6. Sa listahan ng On Value Changed (String) ng input field, magdagdag ng entry na nakaturo sa `Notepad` at piliin ang `OnTextChanged` sa dynamic na seksiyon sa itaas, upang maipasa ang kasalukuyang text sa bawat pagpindot ng key.
7. Sa listahan ng On Click () ng bawat button, piliin ang `OnSaveClicked`, `OnLoadClicked` o `OnClearClicked`.

## Code ng script [#code]

Para sa world ang script na ito.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

Maaari rin itong i-download bilang [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Magagamit ng mga script ang `TMP_InputField`, kasama ang `text` at `SetTextWithoutNotify`. Ginagamit ng script ang `SetTextWithoutNotify` kapag naglo-load o nagbubura upang hindi muling tawagin ng On Value Changed ang `OnTextChanged` kapag nagsulat sa field. Gaya ng ibang operasyon sa pagsusulat, gumagana lamang ito sa input field na bahagi ng sariling world.

## Nakikita ng manlalaro [#what-the-player-sees]

Binubuksan ng `WorldPermissions.Request(...)` sa `Start` ang Quick Menu na may prompt na "World Requesting Permissions". Tinatanong dito kung gustong suriin ng manlalaro ang mga pahintulot, gamit ang mga button na Review at Ignore. Binubuksan ng Review ang pahina ng Configure World Permissions kung saan nakatakda na ang hiniling na mga toggle, ang File Storage at Read User Files, at ang slider ng limitasyon sa storage na nagpapakita ng "File Storage Limit: 64 KB". Maaaring baguhin ng manlalaro ang alinman sa mga ito bago pindutin ang Apply.

Hanggang isang beses lamang ipinapakita ng laro ang prompt tuwing naglo-load ang world, at lalabas lamang ito kapag naiiba ang kahilingan sa dating na-save ng manlalaro para sa world na ito. Kasama sa paghahambing ang bawat field, pati ang limitasyon sa storage. Kaya kung iniba ng manlalaro ang value sa slider, ituturing na naiiba ang susunod na kahilingan pagkabalik sa world at lalabas muli ang prompt.

## Proseso ng pagbibigay ng pahintulot [#permission-flow]

1. Kapag nag-load ang world, binabasa ng laro ang mga na-save na pagpili ng manlalaro para sa world na ito at tumatakbo ang `OnWorldPermissionsChanged` ng script gamit ang mga ito. Hinahanap ang method ayon sa pangalan kaya hindi kailangan ng attribute. Wala pang ipinagkakaloob na pahintulot sa unang pagbisita.
2. Ipinapadala ng `Start` ang kahilingan. Kasama rito ang `FileStorageReadRawFiles` dahil sa kasalukuyang build ng laro, naglalabas ng exception ang unang pag-save ng bagong file kung wala ito (tingnan ang [Storage ng file](../file-storage.md#differences-in-the-current-game-build)). Ipinapakita ng `try`/`catch` na sumasaklaw sa pag-save ang problemang ito sa linya ng status.
3. Kapag pinindot ng manlalaro ang Apply, sine-save ng laro ang mga pinili nito at tumatakbo ulit ang `OnWorldPermissionsChanged`. Binabasa ulit ng script ang `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` at nilo-load ang note.
4. Sa mga susunod na pagbisita, nakukuha sa parehong paraan ang mga na-save na pagpili, kaya nilo-load ang note nang walang prompt. Pinipigilan lamang ng `permissionsRequested` ang dalawang beses na paghiling ng script sa iisang session.

Maaaring buksan muli ng manlalaro ang pahina ng mga pahintulot para sa world mula sa menu ng laro. Muling natatanggap ng script ang `OnWorldPermissionsChanged` kapag inilapat ng manlalaro ang pagbabago. Detalyadong tinatalakay ang prompt sa [Mga pahintulot sa world](../world-permissions.md).

## Pag-andar kapag tinanggihan ang pahintulot [#when-permission-is-denied]

Naglalabas ng exception ang bawat tawag sa `FileStorage` maliban sa `GetTotalCapacity()` habang naka-off ang File Storage. Ang mensahe ay `File Storage API is currently not permitted.` na sinusundan sa pangalawang linya ng `You must request permissions from the user and the user must accept.` Kaya sinusuri muna ng Save at Load ang `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, at nasa loob ng `try`/`catch` ang mga tawag na may kinalaman sa file sa bawat handler (sa catch lamang umaasa ang Clear). Kung tumanggi ang manlalaro o in-off ang pahintulot kalaunan, patuloy na gagana ang UI at ipapakita ng Save, Load at Clear sa linya ng status kung ano ang naging problema.

Maaari ring magkaroon ng error dahil sa quota (naglalabas ng `The directory size limit was reach...` ang pagsusulat na lalampas sa limitasyon), sa limitasyong 1000 file at sa mga pangalan. Inaalis ang mga character na hindi pinapayagan sa pangalan ng file, pinuputol ang mga pangalan sa humigit-kumulang 100 character, at tinatanggihan ang pangalang nagtatapos sa `.wasmdata`. Sa kasalukuyang build ng laro, naglalabas ng exception ang `ReadFile` kapag walang ganoong file, kaya sinusuri muna ng script ang `FileExists`.

## Lokasyon ng naka-save na note [#where-the-note-is-saved]

Nasa ilalim ng `%LOCALAPPDATA%\ChilloutVR\WorldData\` ang data ng bawat world, sa folder na ipinangalan sa ID ng world. Ang mga file na isinusulat ng script ay naka-encrypt at naka-save sa folder na `LocalStorage` nito, habang nasa katabing `WasmPermissions.json` ang mga piniling pahintulot ng manlalaro. Binubuksan ng button na Open Storage Folder sa pahina ng mga pahintulot ang folder na `LocalStorage`.

Binibigyan ng Build & Test ang world ng sariling ID na hiwalay sa ID ng na-upload na world, kaya may sariling folder, naka-save na note at mga na-save na pagpili ang session ng Build & Test. Lalabas ulit ang prompt sa na-upload na world. Ipinapakita ng pahina ng mga pahintulot (pindutin ang Review sa prompt) ang ID ng world sa ilalim ng pamagat nito, at binubuksan ng button na Open Storage Folder ang folder na `LocalStorage` ng world na iyon.

Para magsimula ulit habang nagsusubok, burahin ang `WasmPermissions.json` upang lumabas muli ang prompt, o burahin ang buong folder para maalis din ang naka-save na note.

## Mga sinusuportahang uri ng content [#where-it-works]

Para sa mga world ang `FileStorage`, `WorldPermissions` at `OnWorldPermissionsChanged`. Sa prop, nako-compile ang mga tawag pero walang epekto ang mga ito. Nananatiling `false` ang `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` kaya patuloy lamang na ipinapakita ng script ang "Waiting for storage permission...". Sa avatar, kahit ang pagsusulat sa label ng status ay naglalabas ng exception sa kasalukuyang build ng laro, kaya walang makikitang kahit ano. Natatanggap ng sariling kopya ng avatar sa client ng gumagamit nito ang `OnWorldPermissionsChanged` ng world, pero wala pa ring epekto ang mga tawag nito sa `FileStorage` ([Mga pahintulot sa world](../world-permissions.md#props-and-avatars)). Gumagana sa lahat ng uri ng content ang pagproseso ng text at ang `Encoding.UTF8`.

Hiwalay ang `FileStorage` para sa bawat manlalaro at bawat world. May sariling `notepad.txt` ang bawat manlalaro sa sariling computer at walang ibang makababasa nito.

## Pagsubok sa script [#test-it]

1. Gamitin ang Build & Test sa builder ng CCK. Sa pag-load ng world, lalabas ang prompt para sa pahintulot. Pindutin ang Review, suriing naka-on ang File Storage at Read User Files, saka pindutin ang Apply. Ipapakita sa linya ng status ang "No saved note." (itinakda muna ng script ang "Permission granted." pero napapalitan ito sa parehong frame ng pag-load).
2. Mag-type ng anumang text at pindutin ang Save. Ipapakita sa linya ng status kung ilang byte ang na-save.
3. Sumali ulit sa world at pindutin ang Load (o maghintay lamang dahil naglo-load ang script sa pagsisimula). Lalabas muli ang text.
4. Burahin ang `WasmPermissions.json` gaya ng inilarawan sa itaas, sumali muli at pindutin naman ang Ignore. Ipapaalam na ngayon ng Save, Load at Clear na wala ang pahintulot sa halip na pumalya nang walang abiso.

## Mga opsyon sa pagpapalawak ng halimbawa [#extending-it]

| Dagdag na feature | Paraan |
| --- | --- |
| Maraming note | Magdagdag ng method na `public`, may attribute na `[ExternallyVisible]` at may signature na `void SetFileName(string)`, at ipatawag ito mula sa `TMP_Dropdown`. |
| Awtomatikong pag-save | Itakda ang dirty flag sa `OnTextChanged` at mag-save mula sa `Update` kapag lumipas ang isang segundo nang walang pag-type. |
| Pagpapakita ng quota | Basahin ang `FileStorage.GetTotalSize()` at `FileStorage.GetTotalCapacity()` kada ilang segundo at ipakita ang `"Used: 12.3 KB of 64.0 KB"`. |
| Mga binary na format | Buuin ang data na ise-save gamit ang `WasmScripting.BufferWriter` at ipasa ang `writer.Span` sa `FileStorage.WriteFile`, saka basahin ulit ang data gamit ang `new BufferReader(file.Bytes)`. Ginagawa ito sa [Larong Idle](world/idle.md). |

Para sa pagpapasa ng text mula sa input field patungo sa `OnTextChanged`, tingnan ang [Pag-redirect ng mga UnityEvent](../unity-events-rewiring.md).
