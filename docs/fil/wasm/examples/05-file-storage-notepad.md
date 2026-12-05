---
title: "05: Notepad na may Storage ng File"
description: Notepad para sa world na nagsa-save ng text sa disk gamit ang FileStorage, humihingi ng pahintulot sa world at tumatanggap ng input sa mga event ng UI.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Para lang sa world ang notepad na ito. Sine-save nito ang text sa disk para nandiyan pa rin sa susunod na session. Ipinapasa ng `TMP_InputField` ang `onValueChanged(string)` sa `OnTextChanged(string)` sa pamamagitan ng pag-redirect ng persistent call. Gamit ang mga button na Save, Load at Clear, puwede mong i-save ang text sa isang file ng `FileStorage`, i-load ito pabalik sa input field o burahin ito. Sa unang takbo, hinihingi ng script ang `FileStorageApiAllowed` na may quota na 64 KB. Kung tumanggi ang user, gagana pa rin ang notepad at may lalabas na status message.

## Pag-set up ng scene (context ng world)

1. Maglagay ng `Canvas` sa world space.
2. Magdagdag ng child na `TMP_InputField` para sa pag-type ng text. Puwede itong tumanggap ng maraming linya kung gusto mo.
3. Magdagdag ng child na `TextMeshProUGUI` na nagpapakita rin ng na-load na text (opsiyonal).
4. Magdagdag ng child na `TextMeshProUGUI` para sa mga status message.
5. Magdagdag ng tatlong child na `Button` na pinangalanang `SaveBtn`, `LoadBtn` at `ClearBtn`.
6. Gumawa ng GameObject na may script na `Notepad`. I-assign sa `Input Field` ang `TMP_InputField`, sa `Display Label` ang TMP na nagpapakita ng text (o iwanan itong blangko) at sa `Status Label` ang TMP para sa status. Ang default na value ng `File Name` ay `"notepad.txt"`.
7. Sa `TMP_InputField`, hanapin ang listahang `On Value Changed (String)` at magdagdag ng tawag na naka-target sa `Notepad`. Piliin ang dynamic na entry na `OnTextChanged` para maipasa ang kasalukuyang text sa bawat pindot ng key.
8. Ikabit ang mga button. Itakda ang bawat `Button.OnClick ()` para tumawag sa `OnSaveClicked`, `OnLoadClicked` o `OnClearClicked`.
9. Maglagay ng `CCKWasmProjectDescriptor` sa root ng world.

## Code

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

Nasa `examples/05_Notepad.cs` ang source file.

Kasama sa saklaw ng mga binding ng TMPro ang `TMP_InputField`, pati ang `text` at `SetTextWithoutNotify` nito. Ginagamit ng script ang `SetTextWithoutNotify` kapag naglo-load o nagbubura ito ng text para hindi na muling tumawag ang `onValueChanged` sa `OnTextChanged` habang nagsusulat sa field. Sa parehong operasyon, dapat nasa sarili mong content ang field (saklaw na `Self`).

## Paano hinihingi ang pahintulot

1. Sa unang takbo, tinatawag ng `Start` ang `WorldPermissions.Request(...)`. Magbubukas ang page ng mga pahintulot kung saan puwedeng pumayag ang user, baguhin ang quota o tumanggi. Kasama sa hinihingi ang `FileStorageReadRawFiles` dahil sa kasalukuyang build ng laro, magti-throw ng exception sa unang pag-save ng bagong file kapag wala ito (tingnan ang [Storage ng File](../file-storage.md#differences-in-the-current-game-build)). Kapag nangyari iyon, may lalabas na mensahe sa linya ng status mula sa `try`/`catch` na nakapalibot sa pag-save.
2. Tiniti-trigger ng host ang event sa laro na `OnWorldPermissionsChanged`. Pangalan ang batayan sa paghahanap ng method, kaya wala itong kailangang attribute. Binabasa ulit ng script ang `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` at ina-update ang linya ng status.
3. Sa mga susunod na session, nilo-load mula sa `WasmPermissions.json` ang mga na-save na pahintulot bago tumakbo ang script, kaya true na ang `FileStorageApiAllowed`. Pinipigilan lang ng `permissionsRequested` ang pangalawang prompt sa parehong session.

Puwedeng baguhin ng user ang mga pahintulot anumang oras sa UI ng CVR. Kapag ginawa niya iyon, matatanggap ulit ng script ang `OnWorldPermissionsChanged`. Nasa [Mga Pahintulot ng World](../world-permissions.md) ang makikita ng user sa prompt.

## Ayos ng mga file sa disk

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Nagsisimula ang bawat data file sa `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, kasunod ang laman na naka-encrypt gamit ang XOR. Nagsusulat muna sa `.part.wasmdata` na file, na ipapalit sa lumang file kapag tapos nang magsulat. Nasa [Storage ng File](../file-storage.md) ang buong API at format.

## Mga pahintulot

Sa world linker lang may binding ang `FileStorage.*`, `WorldPermissions.Request` at `WorldSettings.*`. Sa module ng prop o avatar, pinupunan ng host ang mga import na iyon ng mga stub na walang laman. Walang ginagawa ang mga tawag at nagbabalik lang ang mga ito ng mga default na value. Sa world, sinusuri rin sa bawat tawag sa `FileStorage` ang `FileStorageApiAllowed` at ang quota. Ang pagproseso ng text at ang `Encoding.UTF8.GetBytes` / `GetString` ay tumatakbo sa C# ng guest at walang ginagamit na binding.

## Kapag hindi ibinigay ang pahintulot

Sinusuri ulit ng bawat handler ang `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` bago gamitin ang API ng file, at binabalot ang tawag sa `try`/`catch`. Kung tumanggi ang user o binawi niya ang pahintulot, gagana pa rin ang UI. Kapag nag-save, nag-load o nagbura siya, makikita sa linya ng status kung ano ang naging problema.

## Mga puwedeng idagdag

| Dagdag | Paano |
| --- | --- |
| Maraming note | Magdagdag ng `public` na `[ExternallyVisible]` na method na `void SetFileName(string)` at ipatawag ito mula sa `TMP_Dropdown`. |
| Auto-save | Gumamit ng dirty flag sa `OnTextChanged` at mag-save mula sa `Update` kapag isang segundo nang walang nagta-type. |
| Pagpapakita ng quota | Basahin ang `FileStorage.GetTotalSize()` at `FileStorage.GetTotalCapacity()` kada ilang segundo at ipakita ang `"Used: 12.3 KB of 64.0 KB"`. |
| Mga binary na format | Buuin ang ise-save gamit ang `WasmScripting.BufferWriter` at ipasa ang `writer.Span` sa `FileStorage.WriteFile`. Basahin ito pabalik gamit ang `new BufferReader(file.Bytes)`. Ginagawa ito ng [Idle Game](world/idle.md). |

Para malaman kung paano nakakarating ang string mula sa input field sa `OnTextChanged`, tingnan ang [Pag-redirect ng mga Event ng Unity](../unity-events-rewiring.md).
