---
title: ワールド権限
description: "ワールドスクリプトの任意権限（実際のユーザー ID、ファイルストレージ、プレイヤー自身のファイル）の要求方法、表示内容、回答の処理を解説します。"
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

ワールドスクリプトは、プレイヤーの実際のユーザー ID の取得、容量上限付きのファイルストレージ、プレイヤーがワールドのストレージフォルダーに置いたファイルの読み取りについて、プレイヤーに許可を求めることができます。`WorldPermissions.Request` で要求すると、プレイヤーが Quick Menu の設定ページで権限を選択し、その結果が `OnWorldPermissionsChanged` に届きます。権限を要求できるのはワールドスクリプトに限られます。プレイヤーが許可しなくてもワールドが動作するように実装します。

## 各権限で利用できる機能 [#what-each-permission-unlocks]

権限は `WasmScripting.WorldPermissions` クラスのフィールドとして定義されています。既定値は `new WorldPermissions()` で生成した直後の値です。

| フィールド | 型 | 既定値 | 許可した場合 | 許可していない場合 |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` が各プレイヤーの実際のユーザー ID を返します。 | `GetUserId()` はすべてのプレイヤーについて `00000000-0000-0000-0000-000000000000` を返します。`GetUsername()` は権限の有無にかかわらず動作します。 |
| `FileStorageApiAllowed` | `bool` | `false` | [ファイルストレージ](file-storage.md) API を利用できます。 | `GetTotalCapacity()` を除き、すべての `FileStorage` 呼び出しで例外が発生します。メッセージは `File Storage API is currently not permitted.` で始まります。 |
| `FileStorageReadRawFiles` | `bool` | `false` | プレイヤーがワールドのストレージフォルダーにコピーしたファイルを読み取れます。現行のゲームビルドでは、まだ存在しないファイルを `WriteFile` で作成する場合にも必要です。 | 保存されていないファイル名で読み取りや削除を行うと `ArgumentNullException` が発生します。新規ファイルへの最初の書き込みでも同様です。 |
| `FileStorageStorageLimit` | `long` | `4194304`（4 MB） | ワールドが書き込むすべてのデータの容量上限をバイト単位で指定します。 | プレイヤーが一度も権限の要求に回答していないワールドでは、容量上限は 0 です。 |
| `HttpApiAllowed` | `bool` | `false` | 現時点で利用できる機能はありません。現行のゲームビルドにはスクリプト用の HTTP API がないため、選択内容だけが保存されます。 | |
| `HttpAllowedDomains` | `string[]` | `null` | 現時点で利用できる機能はありません。ドメインはプレイヤーに表示され、選択内容とともに保存されます。各項目は `https://` で始める必要があります。 | |

ユーザー ID の権限はワールドスクリプト以外にも適用されます。`Player.GetUserId()` の戻り値は現在のワールドに対してプレイヤーが設定した権限に従います。ワールドにユーザー ID の取得を許可すると、同じクライアント上のプロップでも実際の ID を取得できます。

## 権限の要求 [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

ワールドに必要な権限を `WorldPermissions` に設定し、`Request` に渡します。設定しなかったフィールドには既定値が残るため、ファイルストレージを要求するだけでも容量上限 4 MB をあわせて要求することになります。

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request` はすぐに処理を終え、回答は戻り値で返りません。回答は後から `OnWorldPermissionsChanged` に届き、プレイヤーが確認ダイアログを無視した場合は届きません。確認ダイアログが表示されるかどうかは次の条件で決まります。

| 条件 | スクリプトでの動作 |
| --- | --- |
| ワールドの読み込み 1 回につき最大 1 回表示 | 最初に確認ダイアログを開いた要求以降、同じ滞在中の `Request` は別の権限を要求しても何も起こりません。ワールドに入り直すと新たな読み込みになります。 |
| 設定に差がなければ表示しない | 要求がプレイヤーの保存済みの設定（すべてのフラグ、容量上限、ドメイン一覧）と完全に一致する場合は何も開きません。以前より少ない権限を要求した場合も含め、差があれば確認ダイアログが開きます。 |
| 設定はワールドごとに保存 | 回答はワールドごとに保存され、ゲームを再起動した後も訪問のたびに読み込まれます。 |
| `Start` 以降で要求 | ゲームが読み込みごとの表示回数をリセットし、保存済みの設定を読み取るのはワールドの読み込みが完了した後です。`Awake` やワールドの読み込み中に届く `OnWorldPermissionsChanged` の中で要求すると、前のワールドですでに確認ダイアログが表示されていた場合に要求が無視されることがあります。 |
| スライダーで選択できる容量上限を要求 | 確認画面のスライダーには決められた段階しかなく、プレイヤーの回答には要求値に最も近い段階の値が保存されます。要求した容量上限がどの段階にも一致しない場合、保存済みの設定が要求と一致せず、訪問のたびに確認ダイアログが表示されます。 |
| ドメインは `https://` で開始 | 空の項目や別のスキームが含まれている場合、`Request` は `only https protocol is allowed in http api` というメッセージの例外をスローし、何も表示されません。まだ表示されていないため、一覧を修正して同じ滞在中に再度要求できます。 |

容量上限は 1、2、3、4、6、8、12、16、24、32、48、64、96、128、192、256、384、512、768 KB と、同じ数値の MB、さらに 1、2、3、4、6、8、12、16 GB から選択できます。1 KB は 1024 バイトです。既定値の 4 MB や `64 * 1024` も選択肢に含まれます。

一部の権限だけを許可した回答もそのまま保存されるため、プレイヤーが何らかの権限をオフにすると次の訪問時には要求と一致しなくなり、訪問ごとに 1 回確認ダイアログが開きます。通常はこの動作で問題ありません。一度だけ確認したい場合は、プレイヤーがすでに回答済みなら要求を省きます。

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## プレイヤーに表示される画面 [#what-the-player-sees]

権限を要求すると Quick Menu が開き、「World Requesting Permissions」というタイトルのダイアログに「This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?」と表示されます。Review と Ignore の 2 つのボタンがあります。

Ignore を押すとメニューが閉じます。設定は保存されず、スクリプトにも通知されないため、この滞在中は回答がなければ拒否されたものとして扱います。Review を押すと「Configure World Permissions」ページが開きます。タイトルの下にはワールド ID と、各トグルにはワールドの推奨設定があらかじめ指定されている旨の説明が表示されます。

| 操作項目 | 機能 |
| --- | --- |
| User Identity | `AccessUserIdentity` を設定します。ツールチップにはユーザー名も対象と記載されていますが、権限が必要なのはユーザー ID の取得だけです。 |
| File Storage | `FileStorageApiAllowed` を設定します。 |
| Read User Files | `FileStorageReadRawFiles` を設定します。File Storage がオフの間はグレー表示になり操作できません。 |
| Open Storage Folder | ワールドの `LocalStorage` フォルダーをエクスプローラーで開きます（Proton では Wine のファイルブラウザーで開きます）。 |
| File Storage Limit | 容量上限を段階的に選択するスライダーです。「4 MB」などのテキストで設定値を表示します。File Storage がオフの間はグレー表示になり操作できません。 |
| HTTPS Requests | `HttpApiAllowed` を設定します。下には要求に含まれるドメインの一覧が表示されます。 |
| Apply | このワールドの設定を保存し、スクリプトに通知します。 |

各トグルの初期状態は要求内容に従いますが、プレイヤーは Apply を押す前に自由にオンとオフを切り替えたり、スライダーで容量上限を増減したりできます。全権限が許可される場合も、一部だけが許可される場合（Read User Files なしでストレージだけを許可する場合や、要求より小さい容量上限を設定する場合）も、まったく許可されない場合もあります。スクリプトはどの回答にも対応する必要があります。

## 回答を受け取るタイミング [#when-your-script-learns-the-answer]

ワールド内の任意の `WasmBehaviour` に、次のいずれかの形式でイベントを定義します。

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

イベントはワールドの読み込み中に 1 回発生し、そのプレイヤーがワールドについて保存した設定が届きます（一度も回答していない場合はすべてオフで容量上限は 0 です）。確認ダイアログからでも、後でメニューからでも、プレイヤーがそのワールドの Apply を押すたびに再度発生します。イベントを定義するすべてのビヘイビアーに届き、非アクティブなオブジェクト上のものも対象です。`WorldPermissions.CurrentPermissions` はイベントの実行前に更新され、引数を受け取る形式では同じオブジェクトが渡されます。最初の呼び出しが届くまでは、`CurrentPermissions` には最初の表に示したクラスの既定値が入っています。

イベント内ではすでに新しい権限が `FileStorage` に適用されているため、その場でセーブデータを読み込めます。`Player.GetUserId()` は例外です。プレイヤーが Apply を押してイベントが呼び出された場合、イベントの処理が戻るまでは `GetUserId()` が以前の設定に従って値を返します。ユーザー ID は、たとえばフラグを設定して `Update` で処理するなど、次のフレームで取得します。

このイベント内で発生する例外はイベント内で捕捉します。ほかの多くのイベントではスクリプトから伝播した例外をゲームが捕捉してログに記録しますが、このイベントでは例外が発生したスクリプトで配信が中断され、まだ順番が来ていないスクリプトには届きません（`WorldPermissions.CurrentPermissions` はすでに新しい設定に更新されています）。ログには `TrapException` と表示され、スクリプトで発生した例外やそのメッセージは記録されません。スクリプトはその後も動作し、後続のイベントを受け取れます。ただしプレイヤーが Apply を押したときに発生した場合、ワールドを読み込み直すまで `Player.GetUserId()` は以前の設定に従って値を返し続けます。

## 後から権限を変更または取り消す場合 [#changing-or-revoking-a-choice-later]

プレイヤーはいつでも回答を変更できます。メインメニューでワールドの詳細ページを開き、Permissions を押します。保存済みの設定が反映された同じページが開き、変更を加えると Apply が有効になります。現在滞在中のワールドであれば、スクリプトに `OnWorldPermissionsChanged` がすぐに届きます。

権限を取り消した場合も同様です。File Storage をオフにした時点から、すべての `FileStorage` 呼び出しで再び例外が発生します。次の保存に失敗するのを待たず、イベント内で保存処理を停止します。

## プロップとアバター [#props-and-avatars]

API はプロップとアバターにも存在しますが、権限を利用することはできません。`Request` はコンパイルでき、確認ダイアログの表示や例外の発生もなく処理が戻ります。プロップには `OnWorldPermissionsChanged` が届かず、`CurrentPermissions` にはクラスの既定値が残ります。ほかのプレイヤーのクライアント上にあるアバターの複製でも同様です。現行のゲームビルドでは、アバターを使用しているプレイヤー自身のクライアントに限り、ワールドの `OnWorldPermissionsChanged` がアバターにも届くため、`CurrentPermissions` にワールドの設定が反映されます。ただしアバターから権限を要求したり `FileStorage` を利用したりすることはできません。複数のコンテンツ種別で共通のコードを使う場合は、権限に関する部分を `#if CVR_SCRIPTING_CONTEXT_WORLD` で囲みます。

## 動作確認 [#testing]

ゲームは回答を、ワールドのフォルダー内にある `WasmPermissions.json` に保存します。ファイルストレージで使用する `LocalStorage` フォルダーと同じ階層にあります。

| システム | フォルダー |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux（Proton 使用時） | ゲームがインストールされている Steam ライブラリ内の `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` |

ワールド ID は権限設定ページのタイトルの下に表示されます。Build & Test のセッションでは公開ワールドの ID の代わりに CCK がテストビルド専用の ID を割り当てるため、設定とファイルもテストセッション専用になります。

1. ワールドを Build & Test し、確認ダイアログに回答します。
2. ワールドから退出し、`WasmPermissions.json` を削除します（セーブデータも消去する場合はワールドのフォルダーごと削除します）。その後、ワールドを読み込み直します。ファイルはワールドの読み込み時に読み取られるため、滞在中に削除しても次の読み込みまで変化はありません。
3. 回答を変えて繰り返します。すべてオンの状態で Apply、File Storage をオンにして Read User Files をオフにした状態で Apply、すべてオフの状態で Apply、要求より小さい容量上限の設定、Ignore の各場合を確認します。
4. 公開ワールドでは滞在中にワールドの詳細ページから回答を変更し、スクリプトが変更に対応することを確認します。

ゲーム自体は確認ダイアログに関する情報をログに出力しないため、`Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)` などでイベントから受け取った内容をログに残します。ログの保存先は[コンパイルエラーとデバッグ](errors-and-debugging.md#where-the-log-is)で確認できます。

## 完成例 [#complete-example]

このワールドスクリプトは、前回の訪問時に設定した音楽の音量を保持します。ファイルストレージが許可されなくても動作し、次の訪問時に音量が初期値に戻る理由をプレイヤーにラベルで知らせます。ストレージが許可されていても Read User Files がオフの場合、現行のゲームビルドでは既存のセーブデータを更新できても新規作成はできないため、その旨を表示します。ストレージが許可される前にプレイヤーが設定した音量は保持され、許可が届いた時点で保存されます。容量上限が小さすぎる場合や、直前にストレージの権限が取り消された場合など、書き込みに失敗してもログに記録し、スライダーは引き続き使用できます。

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

UI の Slider の On Value Changed に `SetVolume` を設定し、Inspector で音楽の音源とテキストラベルを割り当てます。次に上記の手順で動作を確認します。どの回答でもスライダーは動作し、すべての権限を許可した場合に限り、次の訪問時に設定した音量が復元されます。

## 関連ページ [#related]

[ファイルストレージ](file-storage.md)では、これらの権限で利用できる API、容量上限、現行のゲームビルドでの注意点を解説しています。[スクリプトからアクセスできるもの](permissions.md)では、プレイヤーの許可にかかわらず各スクリプトに適用されるチェックを解説しています。[ネットワーク通信](networking.md)には権限の要求は必要ありません。
