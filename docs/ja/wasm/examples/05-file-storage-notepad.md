---
title: "05：ファイルストレージに保存するメモ帳"
description: UI イベントで入力を受け取り、ワールド権限をリクエストし、FileStorage でテキストをディスクに保存するワールド用のメモ帳です。
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

プレイヤーのコンピューターにテキストを保存し、次にワールドを訪れたときも使えるメモ帳です。プレイヤーは `TMP_InputField` にテキストを入力し、Save、Load、Clear ボタンで `FileStorage` のファイルへの保存、読み込み、削除を行います。初回の読み込み時にスクリプトは容量上限 64 KB のファイルストレージ権限をリクエストします。プレイヤーが拒否しても動作を続け、ステータスメッセージで状況を知らせます。ファイルストレージはワールドでのみ利用できます。

## シーンの設定 [#scene-setup]

1. ワールド内にワールド空間の `Canvas` を作成します。
2. テキスト入力用の `TMP_InputField` を子に追加します。必要に応じて複数行入力に設定します。
3. ステータスメッセージ用の `TextMeshProUGUI` を子に追加します。読み込んだテキストを別途表示する場合はもう 1 つ追加します。
4. 子に `Button` を 3 つ追加し、`SaveBtn`、`LoadBtn`、`ClearBtn` と名付けます。
5. ゲームオブジェクトを作成して `Notepad` コンポーネントを追加します。`Input Field` に入力欄、`Status Label` にステータス表示用のラベル、`Display Label` に読み込み結果の表示用ラベルを割り当てます（最後の欄は空でも構いません）。`File Name` の既定値は `notepad.txt` です。
6. 入力欄の On Value Changed (String) リストに `Notepad` を呼び出し先とする項目を追加し、上部の動的な引数を受け取るセクションから `OnTextChanged` を選択します。キー入力のたびに、その時点のテキストが渡されます。
7. 各ボタンの On Click () リストで `OnSaveClicked`、`OnLoadClicked`、`OnClearClicked` をそれぞれ選択します。

## コード [#code]

ワールド用のスクリプトです。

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

[/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs) からもダウンロードできます。

スクリプトからは `TMP_InputField` と、その `text` や `SetTextWithoutNotify` を利用できます。読み込み時と消去時には `SetTextWithoutNotify` を使うため、入力欄を書き換えても On Value Changed が発火して `OnTextChanged` が再度呼び出されることはありません。他の書き込みと同様に、スクリプトが属するワールド内の入力欄に限って使用できます。

## プレイヤーに表示される画面 [#what-the-player-sees]

`Start` で `WorldPermissions.Request(...)` を呼び出すと Quick Menu が開き、「World Requesting Permissions」という確認画面が表示されます。プレイヤーは Review と Ignore ボタンで権限を確認するかどうかを選べます。Review を押すと Configure World Permissions ページが開き、リクエスト内容に合わせて File Storage、Read User Files の切り替え項目と「File Storage Limit: 64 KB」と表示された容量上限のスライダーが設定されています。プレイヤーはいずれの項目も変更でき、Apply を押して設定を適用します。

ゲームが確認画面を表示するのはワールドの読み込み 1 回につき最大 1 回で、リクエスト内容がプレイヤーの保存済み設定と異なる場合に限ります。容量上限も含め、すべての項目が比較の対象です。プレイヤーがスライダーの値を変更した場合、再参加後のリクエストは保存済み設定と異なるため、再び確認画面が表示されます。

## 権限リクエストから適用までの流れ [#permission-flow]

1. ワールドの読み込み時に、ゲームがそのワールドの保存済み権限設定を読み取り、その設定で `OnWorldPermissionsChanged` が呼び出されます。メソッドは名前で検出されるため、属性は不要です。初めて訪れるワールドでは、まだ何も許可されていません。
2. `Start` がリクエストを送信します。現行のゲームビルドでは、`FileStorageReadRawFiles` が許可されていない状態で新規ファイルを初めて保存すると例外が発生するため、リクエストにこの権限を含めます（[ファイルストレージ](../file-storage.md#differences-in-the-current-game-build)を参照）。保存処理を囲む `try`/`catch` により、この場合もステータス欄に状況を表示できます。
3. プレイヤーが Apply を押すと、ゲームは選択内容を保存し、再び `OnWorldPermissionsChanged` を呼び出します。スクリプトは `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` を読み直し、メモを読み込みます。
4. 次回以降も同じ方法で保存済みの設定を受け取るため、確認画面を表示せずにメモを読み込めます。`permissionsRequested` は同じセッション中に 2 回リクエストするのを防ぐためだけに使います。

プレイヤーは後からゲームのメニューでワールドの権限設定ページを開き直すことができます。変更を適用するたびにスクリプトは `OnWorldPermissionsChanged` を受け取ります。確認画面の詳細は[ワールド権限](../world-permissions.md)で確認できます。

## 権限の拒否・取り消し時の動作 [#when-permission-is-denied]

File Storage が無効になっている間は、`GetTotalCapacity()` を除くすべての `FileStorage` の呼び出しで例外が発生します。メッセージは `File Storage API is currently not permitted.` で、2 行目に `You must request permissions from the user and the user must accept.` と続きます。このため Save と Load では先に `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` を確認し、すべてのハンドラーではファイル操作を `try`/`catch` で囲んでいます（Clear は例外の捕捉だけで対処します）。プレイヤーが権限を拒否した場合も、後から無効にした場合も UI は動作を続け、Save、Load、Clear の処理が失敗した理由をステータス欄に表示します。

容量上限を超える書き込みでは `The directory size limit was reach...` という例外が発生します。このほかに 1000 ファイルの上限やファイル名の制約もあります。ファイル名に使えない文字は削除され、名前は約 100 文字までに切り詰められます。`.wasmdata` で終わる名前は拒否されます。現行のゲームビルドでは存在しないファイルを `ReadFile` で読み込むと例外が発生するため、スクリプトは先に `FileExists` で確認します。

## メモの保存先 [#where-the-note-is-saved]

ゲームは `%LOCALAPPDATA%\ChilloutVR\WorldData\` 内にワールドの ID を名前とするフォルダーを作成して、ワールドごとのデータを保存します。スクリプトが書き込んだファイルはその中の `LocalStorage` フォルダーに暗号化して保存され、プレイヤーの権限設定は同じ階層の `WasmPermissions.json` に保存されます。権限設定ページの Open Storage Folder ボタンを押すと `LocalStorage` フォルダーが開きます。

Build & Test ではアップロード済みワールドとは別の ID が割り当てられます。そのため、Build & Test のセッションには専用のフォルダーがあり、メモや権限設定も個別に保存されるので、アップロード済みのワールドでは確認画面が再び表示されます。権限設定ページ（確認画面で Review を押して開きます）のタイトルの下にワールドの ID が表示され、Open Storage Folder ボタンからそのワールドの `LocalStorage` フォルダーを開けます。

テスト中に初期状態に戻すには、`WasmPermissions.json` を削除すると確認画面が再び表示されます。保存したメモも消去する場合はフォルダー全体を削除します。

## 動作するコンテンツ [#where-it-works]

`FileStorage`、`WorldPermissions`、`OnWorldPermissionsChanged` はワールド用です。プロップでも呼び出しを含むコードはコンパイルできますが、処理は実行されません。`WorldPermissions.CurrentPermissions.FileStorageApiAllowed` は `false` のままなので、このスクリプトは「Waiting for storage permission...」を表示し続けます。現行のゲームビルドでは、アバター上でステータス欄を書き換えようとした時点でも例外が発生するため、何も表示されません。アバターを使用しているプレイヤーのクライアントにある複製はワールドの `OnWorldPermissionsChanged` を受け取りますが、そこで `FileStorage` を呼び出しても何も起きません（[ワールド権限](../world-permissions.md#props-and-avatars)を参照）。テキストの処理と `Encoding.UTF8` はどのコンテンツでも利用できます。

`FileStorage` はプレイヤーごと、ワールドごとに独立しています。各プレイヤーの `notepad.txt` は本人のコンピューターに保存され、ほかのプレイヤーからは読み取れません。

## 動作確認 [#test-it]

1. CCK のビルドパネルで Build & Test を実行します。ワールドが読み込まれると権限の確認画面が表示されます。Review を押し、File Storage と Read User Files が有効になっていることを確認して Apply を押します。ステータス欄に「No saved note.」と表示されます（スクリプトは先に「Permission granted.」を設定しますが、同じフレーム内の読み込みで表示が置き換わります）。
2. テキストを入力し、Save を押します。ステータス欄に保存したバイト数が表示されます。
3. ワールドに再参加し、Load を押します（スクリプトの開始時にも読み込まれるため、そのまま待っても構いません）。保存したテキストが復元されます。
4. 前述の方法で `WasmPermissions.json` を削除し、再参加して今度は Ignore を押します。Save、Load、Clear の操作では、何も知らせずに失敗することなく、権限がないことが表示されます。

## 拡張例 [#extending-it]

| 追加機能 | 実装方法 |
| --- | --- |
| 複数のメモ | `public` かつ `[ExternallyVisible]` な `void SetFileName(string)` を追加し、`TMP_Dropdown` から呼び出します。 |
| 自動保存 | `OnTextChanged` で変更フラグを立て、入力が 1 秒間なければ `Update` から保存します。 |
| 使用容量の表示 | 数秒ごとに `FileStorage.GetTotalSize()` と `FileStorage.GetTotalCapacity()` を読み取り、`"Used: 12.3 KB of 64.0 KB"` のように表示します。 |
| バイナリ形式 | `WasmScripting.BufferWriter` で保存データを組み立て、`writer.Span` を `FileStorage.WriteFile` に渡します。読み戻すには `new BufferReader(file.Bytes)` を使います。[放置ゲーム](world/idle.md)に実装例があります。 |

入力欄のテキストが `OnTextChanged` に渡される仕組みは、[UnityEvent の参照先の付け替え](../unity-events-rewiring.md)で確認できます。
