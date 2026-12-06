---
title: "05: Notepad na may storage ng file"
description: Notepad para sa world na gumagamit ng FileStorage para mag-save ng text sa disk, humihingi ng mga pahintulot sa world at tumatanggap ng text mula sa mga event ng UI.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Para lamang sa mga world ang notepad na ito, na nagsa-save ng text sa disk upang mabuksan muli sa susunod na session. Sa pag-redirect ng persistent call ng `TMP_InputField`, ang `onValueChanged(string)` ang nagpapasa ng text sa `OnTextChanged(string)`. Gamit ang mga button na Save, Load at Clear, puwedeng i-save ang text sa isang file ng `FileStorage`, ibalik sa input field ang na-load na text o burahin ang text. Sa unang pagtakbo, humihingi ang script ng `FileStorageApiAllowed` na may quota na 64 KB. Kung tumanggi ang user, gagana pa rin ang notepad at magpapakita ng mensahe sa linya ng status.

## Pag-set up ng scene para sa world [#scene-setup-world-context]

1. Maglagay ng `Canvas` na nasa world space.
2. Magdagdag ng child na `TMP_InputField` para sa pag-type ng text. Opsyonal ang pagtanggap ng text na may maraming linya.
3. Magdagdag, kung kailangan, ng child na `TextMeshProUGUI` para ipakita rin ang na-load na text.
4. Magdagdag ng child na `TextMeshProUGUI` para sa mga mensahe ng status.
5. Magdagdag ng tatlong child na `Button` na may pangalang `SaveBtn`, `LoadBtn` at `ClearBtn`.
6. Gumawa ng GameObject na may script na `Notepad`. I-assign sa `Input Field` ang `TMP_InputField`, sa `Display Label` ang TMP na magpapakita ng na-load na text (puwede ring iwanang blangko ang field na ito), at sa `Status Label` ang TMP para sa mga mensahe ng status. Ang default na value ng `File Name` ay `"notepad.txt"`.
7. Sa `TMP_InputField`, magdagdag sa listahang `On Value Changed (String)` ng tawag na nakaturo sa `Notepad`. Piliin ang dynamic na entry na `OnTextChanged` upang maipasa ang kasalukuyang text sa bawat pagpindot ng key.
8. I-set up ang mga button upang tumawag ang `Button.OnClick ()` ng bawat isa sa katumbas na method na `OnSaveClicked`, `OnLoadClicked` o `OnClearClicked`.
9. Ilagay ang `CCKWasmProjectDescriptor` sa root ng world.

## Code ng script [#code]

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

Ang source file ay `examples/05_Notepad.cs`.

Kasama sa saklaw ng mga binding ng TMPro ang `TMP_InputField`, pati ang `text` at `SetTextWithoutNotify` nito. Kapag naglo-load o nagbubura ng text, ginagamit ng script ang `SetTextWithoutNotify` upang hindi muling tumawag ang `onValueChanged` sa `OnTextChanged` dahil sa pagbabago sa field. Sa parehong operasyon, puwede lamang magsulat sa field na nasa loob ng content ng script (saklaw na `Self`).

## Paghiling at pag-load ng mga pahintulot [#permission-flow]

1. Sa unang pagtakbo ng script, tinatawag ng `Start` ang `WorldPermissions.Request(...)`. Bubukas ang pahina ng mga pahintulot, kung saan maaaring pumayag ang user, baguhin ang quota o tumanggi. Kasama sa kahilingan ang `FileStorageReadRawFiles` dahil sa kasalukuyang build ng laro, naglalabas ng exception ang unang pag-save ng bagong file kung wala ang pahintulot na ito. Nakadetalye ito sa [Storage ng File](../file-storage.md#differences-in-the-current-game-build). Kapag nangyari iyon, inilalagay sa linya ng status ang mensahe mula sa `try`/`catch` na sumasaklaw sa pag-save.
2. Tiniti-trigger ng host ang event sa laro na `OnWorldPermissionsChanged`. Pangalan ang batayan sa paghahanap ng method, kaya hindi kailangan ng attribute. Muling binabasa ng script ang `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` at ina-update ang linya ng status.
3. Sa mga susunod na session, nilo-load mula sa `WasmPermissions.json` ang mga na-save na pahintulot bago tumakbo ang script, kaya true na ang `FileStorageApiAllowed` sa pagsisimula nito. Hanggang sa kasalukuyang session lamang pinipigilan ng `permissionsRequested` ang pangalawang prompt.

Maaaring baguhin ng user ang mga pahintulot anumang oras sa UI ng CVR. Sa tuwing may pagbabago, muling natatanggap ng script ang `OnWorldPermissionsChanged`. Makikita sa [Mga Pahintulot ng World](../world-permissions.md) kung ano ang lalabas sa user kapag may prompt para sa pahintulot.

## Ayos ng mga file sa disk [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Nagsisimula ang bawat file ng data sa `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, na sinusundan ng lamang naka-encrypt gamit ang XOR. Sa `.part.wasmdata` muna isinusulat ang data. Kapag tapos na ang pagsusulat, ipinapalit ang file na iyon sa lumang file. Nakadetalye sa [Storage ng File](../file-storage.md) ang buong API at format.

## Mga pahintulot [#permission-model]

Sa world linker lamang may binding ang `FileStorage.*`, `WorldPermissions.Request` at `WorldSettings.*`. Sa module ng prop o avatar, naglalagay ang host ng mga stub para sa mga import na iyon, kaya walang ginagawa ang mga tawag at mga default na value lamang ang ibinabalik. Sa world, sinusuri rin sa bawat tawag sa `FileStorage` ang `FileStorageApiAllowed` at ang quota. Ang pagproseso ng text at ang `Encoding.UTF8.GetBytes` / `GetString` ay tumatakbo mismo sa C# ng guest, kaya walang ginagamit na binding.

## Pag-andar kapag tinanggihan ang pahintulot [#when-permission-is-denied]

Bago gamitin ang API ng file, muling sinusuri ng bawat handler ang `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` at isinasagawa ang tawag sa loob ng `try`/`catch`. Kung tumanggi ang user o binawi ang pahintulot kalaunan, gagana pa rin ang UI. Ipaaalam sa linya ng status kung ano ang naging problema sa pag-save, pag-load o pagbura.

## Mga opsyon sa pagpapalawak ng halimbawa [#extending-it]

| Dagdag na feature | Paraan |
| --- | --- |
| Maraming note | Ideklara bilang `public` at lagyan ng `[ExternallyVisible]` ang method na `void SetFileName(string)`, saka ipatawag ito mula sa `TMP_Dropdown`. |
| Awtomatikong pag-save | Itakda ang dirty flag sa `OnTextChanged` at mag-save mula sa `Update` kapag lumipas na ang isang segundo nang walang tina-type. |
| Pagpapakita ng quota | Basahin ang `FileStorage.GetTotalSize()` at `FileStorage.GetTotalCapacity()` kada ilang segundo at ipakita ang `"Used: 12.3 KB of 64.0 KB"`. |
| Mga binary na format | Buuin ang data na ise-save gamit ang `WasmScripting.BufferWriter` at ipasa ang `writer.Span` sa `FileStorage.WriteFile`. Basahin muli ang data gamit ang `new BufferReader(file.Bytes)`, gaya ng ginagawa sa [Larong Idle](world/idle.md). |

Ipinaliliwanag sa [Pag-redirect ng mga Event ng Unity](../unity-events-rewiring.md) kung paano nakararating sa `OnTextChanged` ang string mula sa input field.
