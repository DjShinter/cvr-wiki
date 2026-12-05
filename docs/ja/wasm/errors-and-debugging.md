---
title: コンパイルエラーとデバッグ
description: ChilloutVR の WASM スクリプトで起こる問題の原因を、バリデーターのエラー ID、Unity のビルドエラー、ゲームログから調べる方法です。
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

WASM スクリプトの問題は、検証時、ビルド時、ゲームでの実行時の3段階で見つかります。cvr.wiki のバリデーターには C# のコンパイラー診断 ID（`CS` と `WASM`）と ChilloutVR の診断 ID（`CVR`）が表示され、CCK がモジュールをビルドする際の問題は Unity の Console に、実行時に起きたことはゲームの `Player.log` に記録されます。まずバリデーターのエラーをすべて直し、ビルドに失敗したら Unity の Console を確認してください。コンパイルが通ってもスクリプトが動かない場合は、ゲームを再起動する前に `Player.log` を確保してください。

## エラーが報告される場所

スクリプトをゲームで動かすまでに3段階のチェックがあり、問題が報告される場所は段階ごとに異なります。

| 段階 | 確認する場所 | ID や目印 | 検出する問題 |
| --- | --- | --- | --- |
| 1. 検証 | [スクリプトバリデーター](validator.mdx)、`POST https://cvr.wiki/api/validate`、または MCP ツールの `validate_script` | `CS####`、`WASM####`（ソースは `roslyn`）、`CVR####`（ソースは `cvr`） | CCK WASM モジュール 0.0.86 とそのソースジェネレーターを使って実際にコンパイルしたときの C# エラーと、ChilloutVR 固有のルール違反を検出します。バインドされていない API、プロップやアバターでのワールド専用 API の呼び出し、除去されるコンポーネント、`partial` や `[ExternallyVisible]` の付け忘れなどが該当します。 |
| 2. Unity での CCK ビルド | Unity の Console、その後に表示される「Script Compilation Failed」ダイアログ | `error CS`、`error NETSDK`、`error WASM`、`WasmCompilationException` | ビルド対象の全スクリプトで同じコンパイラーエラーを検出し、ツールチェーンのダウンロードやインストールの問題も報告します。 |
| 3. ゲームでの実行 | ゲームのデータフォルダーにある `Player.log` | `WasmAccessDeniedException`、`TrapException`、`No WasmModuleAsset found` など | アクセスチェック、計算時間の上限超過、ガードによる拒否、モジュールの欠落、ワールド権限、ネットワーク障害、自分で出力した `Debug.Log` を確認できます。 |

この順に確認してください。バリデーターでエラーになるスクリプトは、CCK でもビルドに失敗します。ビルドが通っても実行時に何も起きない場合があるので、最初の2段階で問題が見つからなければゲームログを調べてください。

## ChilloutVR 固有のチェック（CVR ID）

バリデーターはこれらの ID を `source: "cvr"` として返します。同じ ID は常に同じ問題を指します。自動判定では、表の重大度欄の先頭にある値が使われます。コンテンツ種別（`world`、`prop`、`avatar`）を指定すると、コンテンツ種別に関するチェック（`CVR0101` から `CVR0104`）の重大度は2番目の値に上がります。

| ID | 重大度 | 意味 | 対処 |
| --- | --- | --- | --- |
| `CVR0001` | エラー | `{`、`(`、`[` の対応が取れていないか、文字列、補間文字列、文字リテラル、ブロックコメントが閉じていません。 | メッセージが示す括弧やリテラルを閉じてください。後に続くエラーも一緒に解消することがあります。 |
| `CVR0002` | エラー | `System.IO`、`System.Net`、`System.Runtime.InteropServices` など、サンドボックスで使えない名前空間を `using` で指定しています。 | `using` と、それを必要とするコードを削除してください。代替手段は [公開されていない API](api/not-exposed.md)を参照してください。 |
| `CVR0003` | エラー | `UnityEngine.Application` や `System.IO.File` など、サンドボックスにない型を使っています。 | バインドされている代替 API を使ってください。たとえばワールドでは `FileStorage` を `File` の代わりに使えます。 |
| `CVR0004` | エラー | `[DllImport]` を使っています。モジュールはネイティブライブラリを読み込めません。 | この属性を削除してください。ネイティブコードとの相互運用はできません。 |
| `CVR0005` | 警告 | リフレクションに関わる `Activator.CreateInstance`、`Type.GetType`、`.GetMethod(`、`Reflection.Emit`、`dynamic` を使っています。既定のビルドでは `IlcDisableReflection` が設定されます。 | `switch` やデリゲートのテーブルに置き換えてください。モジュールのサイズが増えてもよければ、`CCKWasmProjectDescriptor` の `enableReflection` を有効にできます。 |
| `CVR0006` | エラー | クラスが `MonoBehaviour` を継承しています。 | 代わりに `WasmScripting.WasmBehaviour` を継承してください。 |
| `CVR0007` | 警告 | ファイル内に `WasmBehaviour` を継承するクラスがないため、ビルド時に実行対象が見つかりません。 | 補助コードだけのファイルなら問題ありません。実行するスクリプトなら、そのクラスで `WasmBehaviour` を継承してください。 |
| `CVR0008` | 警告 | `WasmBehaviour` のクラス、または `[WasmSerialized]` が付いた型に `partial` がありません。 | `public partial class` と宣言してください。`WasmBehaviour` では `CS0260` も出てコンパイルに失敗します。 |
| `CVR0009` | 警告 | `OnGUI` や `OnApplicationQuit` など、WASM が配信しない Unity イベントを使っています。`WasmBehaviour` では空のスタブです。 | 実際に配信されるイベントに処理を移してください。[イベント](events.md)を参照してください。 |
| `CVR0010` | 情報 | スクリプトが実装している Unity イベントを一覧表示します。 | 修正は不要です。使うつもりのイベントがすべて表示されているか確認してください。名前のつづりが間違っていると一覧に載りません。 |
| `CVR0011` | 情報 | スクリプトが実装しているゲームイベントを一覧表示します。 | `CVR0010` と同じです。 |
| `CVR0012` | エラー | CVR API の型に対して、CCK のスタブにないメンバーを呼び出しています。実在するメソッドと、名前が最も近い候補が表示されます。 | 一覧にあるメソッドを使ってください。存在しない補助メソッドを前提にしないでください。 |
| `CVR0013` | 警告 | バインドされている Unity の型で、ゲームのバインダーが公開していないメンバーを使っています。名前が最も近い候補が表示されます。 | つづりを直すか、[バインディング一覧](api/bindings-surface.mdx)からバインドされているメンバーを選んでください。 |
| `CVR0014` | 警告 | ローカル変数の型がバインドされておらず、CCK にもスクリプト内にも宣言がありません。 | 足りない `using` を追加するか、すべてのスクリプトをまとめて型を確認してください（後述の `CS0246` を参照）。 |
| `CVR0015` | 警告 | フィールドの型で同じ問題が起きています。 | `CVR0014` と同じです。 |
| `CVR0016` | 情報 | プライベートフィールドに `[WasmSerialized]` が付いていません。シリアライズを挟むと値は保持されません。 | 値を保持する必要があれば `[WasmSerialized]` を追加してください。それ以外は対応不要です。[シリアライズ](serialization.md)を参照してください。 |
| `CVR0017` | 警告 | `UnityEngine.UI.Button` や `TMP_InputField` など、専用のバインダーがない UI の型を使っています。 | Inspector で UnityEvent の永続リスナーを使って UI をスクリプトに接続してください。UI のメソッドをスクリプトから直接呼び出さないでください。 |
| `CVR0018` | 情報 | イベントではない、引数が1個以下の公開インスタンスメソッドで、戻り値の型が `void` です。UnityEvent から呼ぶには `[ExternallyVisible]` が必要です。 | ボタン、トグル、`CVRInteractable` から呼ぶメソッドにはすべて `[ExternallyVisible]` を付けてください。 |
| `CVR0019` | 警告 | 公開されていないメソッドに `[ExternallyVisible]` が付いています。 | メソッドを `public` にしてください。 |
| `CVR0020` | 警告 | 引数を2個以上取るメソッドに `[ExternallyVisible]` が付いています。永続呼び出しで渡せる引数は0個か1個です。 | 引数を取る場合は、`int`、`float`、`string`、`bool`、`Object` のいずれか1個にしてください。 |
| `CVR0021` | 警告 | `TriggerScriptEvent("Name")` または `SendCustomEvent("Name")` で指定したメソッドに `[ExternallyVisible]` がなく、名前で呼び出すときに見つかりません。 | `[ExternallyVisible]` を追加してください。 |
| `CVR0101` | 警告、エラー | プロップやアバターでワールド専用 API を使っています。読み込みはできますが、呼び出しても何もせず、既定値を返します。 | `#if CVR_SCRIPTING_CONTEXT_WORLD` で囲むか、処理をワールド側に移してください。 |
| `CVR0102` | 警告、エラー | このコンテンツ種別では除去されるコンポーネント型を使っているため、`GetComponent` では見つかりません。 | そのコンテンツ種別の許可リストにあるコンポーネントを使ってください。 |
| `CVR0103` | 情報、エラー | このコンテンツ種別では例外が発生する API を呼び出しています。現在のゲームビルドでは、アバタースクリプトから呼び出す、アクセスチェック付きのすべてのメンバーが該当します。 | そのコンテンツ種別では呼び出しを避けてください。[権限](permissions.md)を参照してください。 |
| `CVR0104` | 情報、警告 | 自分のアバターにだけ残るコンポーネントを使っています。 | 他のプレイヤー側のアバターには存在しない前提で扱ってください。 |
| `CVR0105` | 情報、警告 | プロップやアバターでは、一部のオーバーロードだけがバインドされているメンバーを使っています。現在のゲームビルドに該当するメンバーはないため、この診断は出ません。 | 型のリファレンスページに記載されたオーバーロードを使うか、呼び出しをワールドスクリプトに移してください。 |

どちらのソースでも、重大度がエラーの診断が1件でもあれば、レスポンスの `success` は偽になります。CVR 固有のチェックはファイルを1つずつ読むため、別のスクリプトで宣言した型は、全ファイルを `files` にまとめて送らないと `CVR0014` や `CVR0015` の対象になります。

## C# のコンパイラーエラー

`roslyn` の診断は、CCK WASM モジュールを使ってスクリプトをコンパイルした結果です。Unity で CCK ビルド中に表示されるものと同じエラーが出ます。クリエイターがよく遭遇する例を、バリデーターの実際のメッセージと ChilloutVR での原因とともに示します。

| ID | メッセージ（抜粋） | ChilloutVR での原因 | 対処 |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCK のソースジェネレーターが、シリアライズとイベント配信のために各 `WasmBehaviour` にもう1つの `partial` 宣言を追加します。 | `public partial class Hello : WasmBehaviour` と書いてください。 |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | つづりが間違っているか、シムアセンブリにないメンバーを参照しています。`CVR0013` と修正候補も表示されます。 | 提示されたメンバーを使うか、[バインディング一覧](api/bindings-surface.mdx)を確認してください。 |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | CVR API の型にない静的メンバーを参照しています。`CVR0012` とともに、実在するメソッドの一覧が表示されます。 | 一覧からメソッドを選んでください。 |
| `CS0246` | The type or namespace name 'DoorController' could not be found | `using` が足りないか、型を宣言した別のスクリプトがコンパイル対象に入っていません。 | `using` を追加してください。バリデーターには全スクリプトを `files` にまとめて送ってください。Unity では、別のスクリプトが Hierarchy 内の `WasmBehaviour` に設定されているか、`CCKWasmProjectDescriptor` の `includedScripts` に登録されているかを確認してください。ビヘイビアーではない補助クラスは必ずそこに登録してください。 |
| `CS0103` | The name 'Application' does not exist in the current context | 変数が宣言されていないか、シムにない Unity の型を使っています。後者は Unity エディター側ではコンパイルが通っても、WASM のコンパイルでは失敗します。サンドボックスにない型では `CVR0003` も表示されます。 | 変数を宣言するか、型をバインドされているものに置き換えてください。 |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | 型が合っていません。CVR のメソッドの戻り値の型を推測で書いたときによく起こります。 | [CVR のホスト関数](api/cvr-bindings.md)でシグネチャを確認し、型を明示的に変換してください。 |
| `CS0115` | 'Hello.Update()': no suitable method found to override | `WasmBehaviour` の Unity イベントは、オーバーライドではなくメソッド名で検出されます。 | `override` を外して `void Update()` と書いてください。 |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | クラスが `MonoBehaviour` を継承していますが、シムには引数なしのコンストラクターがありません。`CVR0006` も表示されます。`[WasmSerialized]` を付けた型に引数付きのコンストラクターしかない場合も、生成コードが `new T()` を呼ぶため、同じエラーになります。 | `WasmBehaviour` を継承するか、シリアライズ対象の型に公開された引数なしのコンストラクターを追加してください。 |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | `[WasmSerialized]` を付けた型の引数なしのコンストラクターが非公開です。`WASM0001` も表示されます。 | コンストラクターを公開してください。 |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | `WasmBehaviour` または `[WasmSerialized]` を付けた型の引数なしのコンストラクターにアクセスできないと、CCK のソースジェネレーターが報告します。ゲームは `new T()` でビヘイビアーを生成します。 | コンストラクターを削除するか公開してください。初期化処理はコンストラクターから `Awake` または `Start` に移してください。 |

`CS0169`（使われていないフィールド）などの警告では、ビルドは止まりません。CCK WASM モジュール 0.0.86 のソースジェネレーターが定義している診断 ID は `WASM0001` だけです。

## Unity でのビルドエラー [#build-errors-in-unity]

コンテンツをビルドまたはアップロードすると、CCK はスクリプトを集め、必要に応じてツールチェーンをインストールし、`dotnet publish` を実行します。ビルドの手順や生成されるプロジェクトについては [ビルドパイプライン](build-pipeline.md)を参照してください。ここではビルドに問題が起きたときの表示を説明します。

進行中の処理はプログレスバーに表示されます。「Installing .NET SDK」「Installing WASI SDK」「Installing CCK Wasm Module」は初回のみのダウンロードで、保存先はローカルのアプリケーションデータフォルダー内の `ChilloutVR/CVRBuildTools/` です。「Compiling Wasm」に「Compiling Scripts」と表示されている間はコンパイル中です。「Importing Compiled Wasm Module」に変わるとコンパイルは完了しています。

`Assembly-CSharp-Editor.dll` の `WasmBuildUtility` は、コンパイラーの標準出力と標準エラー出力を1行ずつ読み取ります。`: warning ` を含む行は警告として記録します。`: error ` を含む行は ID にかかわらずエラーになります。`error CS`、`error NETSDK`、ソースジェネレーターの `error WASM0001` はすべて該当します。エラー行があるか、`dotnet publish` の終了コードが 0 以外ならビルドは失敗します。その際、終了コードと警告以外のすべての出力行を含む `WasmCompilationException` が発生し、その後「Script Compilation Failed」というダイアログに「Check logs for more info.」と表示されます。原因は Console の赤い行か例外メッセージで確認してください。

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

上の表で ID を調べるか、スクリプトをバリデーターに貼り付けてください。同じエラーが行番号と列番号付きで表示されます。

警告でもエラーでもない出力行は、CCK のコントロールパネルで Settings タブの「Verbose Wasm Build」を有効にすると Console に表示されます。ビルドに失敗した場合は、この設定にかかわらず例外メッセージに含まれます。コンパイルが成功しても `Assets/WasmModule.wasm` が見つからないかインポートできない場合は、ファイル名を示す `FileNotFoundException` が発生してビルドが止まります。

CCK 4.0.3-Preview.2-WASM より前のバージョンでエラーとして扱われるのは `error CS` と `error NETSDK` を含む行だけで、終了コードは判定に使われませんでした。`WASM0001` が出てもビルドは続き、`Assets/WasmModule.wasm` がすでにあればそのまま使われていました。このため、古い CCK でビルドしたコンテンツには古いモジュールが入っていたり、モジュール自体が入っていなかったりすることがあります。スクリプトの変更がゲームに反映されない場合や、ゲームログに `No WasmModuleAsset found` が出る場合は、現行の CCK でビルドし直してください。

ダウンロードに失敗すると、`Failed to install .NET SDK 10.0.100-preview.5.25277.114`、`Failed to install WASI SDK 25.0`、`Failed to install latest CCK Wasm Module` のいずれかが出ます。続けて例外（多くはダウンロード時のネットワークエラー）と、先ほどと同じダイアログが表示されます。エディターから `dot.net`、`github.com`、`files.chilloutvr.net` にアクセスできることを確認してから、ビルドし直してください。CCK は .NET インストールスクリプトと WASI SDK を展開する `tar` の終了コードを確認します。失敗すると、実行したコマンド、終了コード、出力を含む例外が発生します。インストールに失敗して壊れたフォルダーが残った場合は、`CVRBuildTools` 内の `local-dotnet` フォルダーを削除してビルドし直してください。`wasi-sdk` や `CCKWasmModule` が壊れている場合も、該当するフォルダーを同様に削除してください。CCK がツールチェーンをインストールするのは、Windows と Linux のエディターだけです。初回ビルドが止まったままの場合や `NETSDK1005` が出る場合は、[トラブルシューティングのビルド時の項目](troubleshooting.md#build-time)を参照してください。

CCK はビルド中、スクリプトを呼び出す UnityEvent の永続呼び出しごとに、`[RewireUnityEvents]` のログを1行出力します。たとえば `Door.Open() -> TriggerScriptEvent` のような行です。ボタンが反応しない場合は、呼び出し先をログで探してください。行末の `-> no-op (disabled)` や `Unhandled argument mode` の警告で原因が分かります。仕組みは [UnityEvent の接続の書き換え](unity-events-rewiring.md)を参照してください。

CCK のテストモードではモジュールがエディター内で動き、`Debug.Log` の出力は Unity の Console に表示されます。手早く動作を確認できますが、ゲーム内でも確かめてください。ゲーム内ではオーナーの扱いとアクセスチェックが異なり、特にアバタースクリプトに影響します（理由は [権限](permissions.md)を参照してください）。

## ゲーム内でのデバッグ

コンテンツをゲームで読み込むと、ホストとスクリプトの出力はすべて Unity のプレイヤーログに記録されます。ログ全般については [ゲームログ](/logs/)を参照してください。ここでは、WASM スクリプトに関係するログの読み方を扱います。

### ログの保存先 [#where-the-log-is]

現在のゲームビルドは、Unity の永続データの保存先に `Player.log` を書き込みます。ChilloutVR の場合は、`AppData\LocalLow` 内の `ChilloutVR\ChilloutVR` フォルダーです。ゲームのエラーメッセージでは `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log` と表記されます。

| 環境 | フォルダー |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux（Proton 使用時） | ゲームをインストールした Steam ライブラリ内の `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Unity はゲームを起動するたびに新しい `Player.log` を作り、前回のファイル名を `Player-prev.log` に変えます。再起動する前にログを確保してください。すでに1回再起動した場合は、問題が起きたときのログが `Player-prev.log` に残っています。もう一度再起動すると、そのログは失われます。

### ログフォルダーを開く

メインメニューの Settings を開き、Support カテゴリーの「Open Logs Folder」を押してください。Windows ではエクスプローラーが開き、`Player.log` が選択されます。Proton では Wine 付属のエクスプローラーが起動し、デスクトップ環境のファイルマネージャーが開かないことがあるため、上の表にあるフォルダーを直接開く方が簡単です。

### ログの見方

ゲーム独自のロガーが出力する行には、時刻と出力元のメソッドが付きます。たとえば `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` のように表示されます。Unity の `Debug` クラスが出力する行には時刻が付かず、後ろに数行のスタックトレースが続くことがあります。

`Debug.Log`、`Debug.LogWarning`、`Debug.LogError` はすべてのコンテンツ種別でバインドされており、指定したテキストをそのまま Unity の `Debug.Log`、`LogWarning`、`LogError` に渡します。出力元のスクリプト名はログに付かないので、各メッセージの先頭に `[Door]` のような検索しやすいタグを付けてください。処理がその行まで進んだことに加え、判定に使う値（オーナーコンテキスト、プレイヤー ID、`WorldPermissions.CurrentPermissions` の結果など）も出力すると、原因を追いやすくなります。

バインディングで例外が発生すると、ホストは `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` と例外の詳細を記録してから、例外をスクリプトに渡します。スクリプト側ではその例外を捕捉できます。インポート名（たとえば `FileStorage_fn_FileExists_1`）を見ると、失敗した API が分かります。スクリプトで例外を捕捉しないと、通常はすぐ後に、先頭に16進数のアドレスが付いた同じメッセージがもう一度出ます。

### ログで検索する行 [#log-lines-to-search-for]

| 検索する文字列 | 意味 | 対処 |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | ワールドのモジュールを初期化しています。 | スクリプトのあるワールドでこの行が出ない場合、ワールドに `WasmVMAnchor` がありません。ビルドし直してください。 |
| `Registering wasm for` | モジュールを持つプロップやアバターの初期化が始まりました。 | この行が出ない場合、そのプロップやアバターはモジュールが入っていない状態でアップロードされています。 |
| `No WasmModuleAsset found on` | コンテンツに `WasmVMAnchor` はありますが、モジュールがありません。そのコンテンツのスクリプトはどれも動きません。 | 現行の CCK でビルドし直し、報告されたエラーをすべて修正してください（前述のビルドエラーを参照）。 |
| `World processing was done late, WASM will not be available for this world.` | ホストがワールド全体の WASM の初期化を省略しました。 | スクリプトが原因ではありません。ワールドに入り直してください。 |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException` が発生しました。スクリプトが、自身のコンテンツのルート外にあるオブジェクトに書き込もうとしました。 | 変更するのは自身のルート配下のオブジェクトに限ってください。[権限](permissions.md)を参照してください。 |
| `requires Self owner context, this script runs as Other` | プロップをスポーンしたプレイヤーなど、オーナーのクライアントでのみ有効な呼び出しです。 | 先に `WasmUtils.GetOwnerContext()` で確認するか、オーナーにネットワークメッセージを送ってください。 |
| `this script runs as None` | アバタースクリプトがアクセスチェックにかかりました。現在のゲームビルドでは、アバターでのアクセスチェックはすべて失敗します。 | アバターではアクセスチェックのない呼び出しだけを使うか、処理をプロップやワールドに移してください。 |
| `File Storage API is currently not permitted.` | プレイヤーが許可する前に、ワールドが `FileStorage` を呼び出しました。 | `WorldPermissions.Request` で権限を求め、`OnWorldPermissionsChanged` を待ってください。[ワールド権限](world-permissions.md)を参照してください。 |
| `only https protocol is allowed in http api` | ワールド権限のリクエストに HTTPS 以外のアドレスを指定しました。 | `https://` のアドレスだけを使ってください。 |
| `WasmVM threw a trap exception:` | ビヘイビアーの生成中または読み込み中にトラップが起きました。VM はクラッシュしたものとして扱われ、以後イベントを受け取りません。 | メッセージを確認してください。`Awake`、`Start`、フィールド初期化子の処理を短くし、そこで発生する例外を捕捉してください。 |
| `TrapException` | イベント処理中にトラップが起きました。呼び出しが [計算時間の上限](limits.md#compute-budget)を超えたか、ゲストで未処理の例外や不正なメモリアクセスが起きています。VM は動き続けるため、同じ問題が繰り返し発生します。 | 重い処理は複数フレームに分け、想定される例外は捕捉してください。 |
| `WasmInvalidHandleException` と `is stale` | スクリプトが、すでに破棄されたオブジェクトを使いました。 | 保存していた参照を使う前に `obj.IsDestroyed()` で確認してください。 |
| `InvalidOperationException` と、`capped at 1000`、`must be a finite number`、`Uninitialized texture creation is not allowed`、`Texture dimensions are out of range`、`Global shader properties must use an id` のいずれか | ガードが引数を拒否しました。 | [ガード](limits.md#guards)の制約を満たす引数を渡してください。 |
| `NotImplementedException` | バインディングは存在しますが、このビルドでは未実装です。 | 別の方法を使ってください。[CVR のホスト関数](api/cvr-bindings.md)を参照してください。 |
| `Purposely crashing the WasmVM.` | スクリプトが `WasmUtils.CrashVM()` を呼び出しました。 | 意図的に呼び出したのであれば、想定どおりです。 |
| `No WasmBehaviour Exists With Id:` | コンテンツが、モジュールに含まれないビヘイビアーを要求しました。多くの場合、モジュールがシーンより古いことが原因です。 | モジュールとコンテンツが一致するようにビルドし直してください。 |
| `Destroying the wrapper.` | スクリプト付きオブジェクトのインスタンス化に失敗し、ホストがそのオブジェクトを取り除きました。 | 後に続く例外を読んでください。 |
| `Failed to stub unresolved import` | モジュールがインポートしようとした関数について、ホストは対応するスタブを用意できませんでした。 | 現行の CCK でビルドし直してください。 |
| `Failed to load cached Wasm module` または `Failed to cache Wasm module for asset` | モジュールのキャッシュの処理だけが失敗しました。モジュールは代わりにバンドルからコンパイルされます。 | この行だけであれば問題ありません。 |
| `[Outbound] Dropped` | ネットワークメッセージをまとめて送信するときに例外が発生し、メッセージが失われました。 | 送信量を減らしてください。[ネットワーク通信](networking.md)も参照してください。 |

ログに残らない問題もあります。プロップやアバターからワールド専用 API を呼んでも何も起きません。8113 バイトを超えるネットワークメッセージや、256 KB のキューに収まらないメッセージは、ログを残さず破棄されます。`[ExternallyVisible]` のないメソッドは、UnityEvent の呼び出し先に設定しても呼ばれません。こうした場合は、バリデーターと、自分でタグを付けた `Debug.Log` の出力を手掛かりにしてください。

## AI アシスタント向け

AI アシスタントとして ChilloutVR のスクリプトを作成するときは、毎回以下の手順に従ってください。

1. 対象がワールド、プロップ、アバターのどれなのかを質問するか、依頼の内容から判断してください。コンテンツ種別によって使える API が変わります。
2. ドキュメントに載っている API だけを使ってスクリプトを書いてください。使う CVR と Unity のメンバーはすべて、[バインディング一覧](api/bindings-surface.mdx)の検索画面、[CVR のホスト関数](api/cvr-bindings.md)、またはバリデーターで確認してください。存在しない API、オーバーロード、補助メソッドを前提にしないでください。
3. cvr.wiki に接続できるなら、スクリプトを検証してください。`https://cvr.wiki/api/mcp` の MCP サーバーで `validate_script` を呼ぶか、クライアント名を示す `User-Agent` を付けて `POST https://cvr.wiki/api/validate` を実行してください。`target` には対象のコンテンツ種別を指定します。互いに参照し合うスクリプトは `files` にまとめて送ってください。重大度がエラーの診断をすべて解消し、`success` が真になるまで再検証してください。`compiler` が `unavailable` なら、C# のコンパイルを確認できなかったと伝えてください。
4. cvr.wiki に接続できなければ、何度も再試行しないでください。多くの AI サンドボックスは接続先を許可リストで制限しており、リクエストが環境の外に出る前に失敗します。依頼者にスクリプトを渡し、[スクリプトバリデーター](validator.mdx)に貼り付けて、表示されたエラーを送ってもらってください。claude.ai では、設定で `cvr.wiki` を許可ドメインに追加するか、`https://cvr.wiki/api/mcp` をカスタムコネクターとして追加する方法もあります。
5. 警告も確認してください。`CVR0101`、`CVR0102`、`CVR0103` は、コンパイルが通ってもコンテンツ種別によっては何も起きなかったり、処理に失敗したりすることを示します。`CVR0018` と `CVR0021` は、`[ExternallyVisible]` が必要な箇所を示します。
6. `summary` をもとに、スクリプトがどのコンテンツ種別で動くか、Inspector で何を設定する必要があるか（UnityEvent の接続、`includedScripts`、ワールド権限）を依頼者に伝えてください。

コンパイルは通るのにゲーム内で動かないと報告されたら、原因を推測する前にログを求めてください。

1. コンテンツ種別（ワールド、プロップ、アバター）、依頼者自身がオーナーか（プロップをスポーンしたか、ワールドをアップロードしたか）、期待していた動作と実際に起きたことを聞いてください。
2. 下のメッセージを使って、ログを集める手順を伝えてください。
3. ログで [上の表](#log-lines-to-search-for)にある文字列、自分で書いた `Debug.Log` のタグ、クラス名やメソッド名を検索してください。
4. ログに手掛かりがなければ、問題箇所の前後にタグ付きの `Debug.Log` を追加し、スクリプトを再検証してから新しいログを送ってもらってください。

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

バリデーターでは、シーンの状態、Inspector での接続設定、他のプレイヤーの状態までは確認できません。コンパイルが通っただけで、スクリプトが動作すると伝えないでください。バインディング一覧やバリデーターで確認できていない API は勧めないでください。ログを依頼者に返すときは、全文を貼らずに問題に関係する行だけを引用してください。

## 関連ページ

[スクリプトバリデーター](validator.mdx)にはエディターと API リファレンスがあります。[トラブルシューティング](troubleshooting.md)では、よくある問題を症状別に探せます。ビルドの仕組みは [ビルドパイプライン](build-pipeline.md)を参照してください。ログの内容に関わる実行時のルールは、[制限](limits.md)、[権限](permissions.md)、[ランタイムのライフサイクル](runtime-lifecycle.md)、[ネットワーク通信](networking.md)を参照してください。AI ツール向けの指示は [AI を使ったスクリプト作成](ai-assisted-authoring.md)にあります。
