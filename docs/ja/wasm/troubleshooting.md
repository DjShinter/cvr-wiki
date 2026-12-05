---
title: トラブルシューティング
description: CVR の WASM スクリプトでよく起こるビルド時と実行時の問題を症状から見分け、対処する方法です。
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

CVR の WASM スクリプトを作るときによく起こる問題を、症状、原因、対処方法の順に説明します。Unity や CCK の発行処理で起こるビルド時の問題、CVR での実行時の問題、権限、シリアライズ、ネットワーク通信、ファイルストレージに関わる処理の問題を扱います。

バリデーターの診断 ID 一覧、C# コンパイラーエラーが ChilloutVR で起こる原因、ゲームログの場所と探すべき行は、[コンパイルエラーとデバッグ](errors-and-debugging.md)を参照してください。

## ビルド時の問題

### 初回の CCK ビルドが「Installing...」で止まる

初めてビルドするとき、進捗バーが「Installing .NET SDK」や「Installing WASI SDK」のまま数分以上進まないことがあります。初回はローカルのアプリケーションデータフォルダーにある `ChilloutVR/CVRBuildTools/` に .NET SDK、WASI SDK、CCK WASM モジュールをダウンロードするため、しばらくかかります。一度完了すれば、次回からはキャッシュが使われます。ダウンロードが実際に止まっている場合は、ダウンロード途中の `local-dotnet/` と `wasi-sdk/` を削除してからビルドし直してください。`WasmBuildUtility.EnsureDotnetInstalled` が再度ダウンロードします。

### WasmBehaviour の派生クラスで `error CS0103` が出る

型をインポートしていても、Unity の Console に `The name 'Foo' does not exist in the current context` と表示されます。WASM の発行処理は `Microsoft.NET.Sdk` と CCK WASM モジュールのシムアセンブリを使います。Unity の完全な `UnityEngine` DLL は使わないため、シムに含まれない型（たとえば `UnityEngine.Application`）は Unity エディター内でコンパイルできても、dotnet publish でエラーになります。その型を使う処理を削除するか、バインディングのある API に置き換えてください。使えない API は[公開されていない API](api/not-exposed.md)で確認できます。

### `error NETSDK1005`：No matching frameworks

dotnet publish でターゲットフレームワークに関するエラーが出る場合、インストール済みの dotnet のバージョンが `WasmBuildUtility.DotnetVersion` の固定バージョン（現行の CCK では `10.0.100-preview.5.25277.114`）と一致していません。`CVRBuildTools` 内の `local-dotnet` フォルダーを削除し、ビルドをやり直して指定のバージョンを再インストールしてください。

### `WasmCompilationException: Failed To Compile Wasm`

CCK のビルドがこの例外で失敗すると、直前に `error` で始まる行が 1 行以上あります。多くの場合は `error CS*` です。例外メッセージには `dotnet publish` の終了コードと、警告以外の出力行がすべて含まれます。WASM 側でコンパイルエラーが起きているので、Unity の Console を上にスクロールして、該当するエラーを直してください。よくある原因は、上で説明したバインディングのない API、`IlcDisableReflection=true` の設定でリフレクションが必要になり解決できないジェネリックメソッド、`Update` やイベントハンドラーのスコープ外に `Task` を返す `async void` メソッドです。

### ILC でリフレクションのエラーが出る

「Using dynamic code」に関する `IL2026`、`IL3050`、`IL3002` の警告がエラーとして扱われます。コードのどこかで実行時のリフレクションが必要になっていますが、既定の csproj には `<IlcDisableReflection>true</IlcDisableReflection>` が設定されています。Unity のバインディングでリフレクションが必要なことはほとんどないため、まずリフレクションを使う処理を取り除いてください。`CCKWasmProjectDescriptor.enableReflection = true` と設定する方法もありますが、モジュールのサイズが大幅に増えます。

## 実行時に CVR のログに出るエラー

バインディングがスクリプトに渡す例外はすべて、ホストが `<import> threw <Type>, dispatching to the wasm module to handle.` の形式で出力します。CVR のログで `Transform_set_position_1` などのインポート名を確認できます。

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

別のプレイヤーのアバターや、プロップから見たワールドのオブジェクトなど、自分のコンテンツのルートの外にあるオブジェクトに書き込むと、この例外が出ます。自分のコンテンツのルートの外にあるオブジェクトは読み取れますが、書き込むには自分のルート配下のオブジェクトへの参照が必要です。対象のスコープが `None` なら、そのオブジェクトはプレハブアセットの一部です。シーン内のインスタンスを使ってください。

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

`Prop.Destroy` など、一部の呼び出しはコンテンツのオーナー側のクライアントでしか実行できません。プロップのオーナーは、スポーンしたプレイヤーです。呼び出す前に `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を確認するか、オーナーにネットワークメッセージを送り、オーナー側で呼び出してください。

### アバタースクリプトで Unity の呼び出しがすべて例外になる

CCK のエディター内テストモードやプロップでは動くスクリプトでも、アバターでは `transform.position` のようなゲッターまで「this script runs as None」という `WasmAccessDeniedException` が出ます。クライアントはアバターのルートのオブジェクトコンテキストとオーナーコンテキストを `None` と判定し、どのアクセスマスクも `None` を許可しません（[権限](permissions.md#layer-2-the-script-context)を参照）。このビルドではスクリプトからこの判定を変えられません。アバターではアクセスチェックのない呼び出しだけを使うか、処理をプロップやワールドに移してください。

### スクリプトが反応せず、ログにも何も出ない

呼び出しても何も起きず、ログも出ない場合は、次の点を確認してください。

| 原因 | 確認すること |
| --- | --- |
| プロップやアバターからワールド専用の関数を呼び出しています。プロップ用リンカーにその関数がないため、インポートは空のスタブで補完されています。 | [バインディング一覧](api/bindings-surface.mdx)と[アーキテクチャ](architecture.md#what-only-the-world-linker-has)を参照してください。 |
| このクライアントでは、関数にバインディングがありません。 | ゲーム側で、その型をバインドするクラス（たとえば `WasmScripting.Bindings.UnityEngine.TransformLinks`）か、CVR 用のバインディングクラス（`PlayerBindings` など）を探してください。 |
| プロップとアバターで使えるオーバーロードが限られており、対象外のものを呼び出しています。現行のゲームビルドには該当するメンバーがないため、今後そのようなメンバーが追加された場合に確認してください。 | [型リファレンス](api/types/)のメンバーに付いているバッジで、使えるオーバーロードを確認してください。 |
| CCK モジュールに API の宣言はありますが、ゲーム側にバインディングがありません（`CVR.CVRClone`）。 | [公開されていない API](api/not-exposed.md#in-the-module-but-not-callable)を参照してください。 |
| スタブを呼び出した結果がオブジェクトとして返っています。スタブはハンドル `0` を返し、結果は null にならないため、null チェックを通過します。そのオブジェクトへの次の呼び出しは失敗するか、無関係なオブジェクトに作用します。 | 戻り値で判定せず、呼び出す前にコンテンツ種別を確認してください。 |
| イベントメソッド名が `UnityEvents` または `GameEvents` の列挙値と完全には一致していません。 | `OnPermissionsResult` ではなく、`OnWorldPermissionsChanged` を使ってください。 |
| UnityEvent の永続呼び出しの参照先が付け替えられていません。 | 呼び出し先が `WasmBehaviour` の派生クラスであることを確認して、ビルドし直してください。 |
| ガードが値を制限しています。たとえば `Light.cullingMask` からはレイヤー 13 から 15 が除外され、影の描画距離には上限が適用されます。 | [制限](limits.md#guards)を参照してください。 |

イベント名は `WasmScripting.Enums.UnityEvents` と `GameEvents` の列挙型で、呼び出せる API はバインディング一覧で確認してください。ワールド専用のコードは `#if CVR_SCRIPTING_CONTEXT_WORLD` で囲んでください。

### ログに `TrapException` が出る

呼び出しが計算時間の上限を超えたか、ゲストでトラップが発生しています。範囲外のメモリアクセス、到達不能命令、ゲスト側で捕捉されなかった例外などがトラップの原因になります。読み込み時やビヘイビアーの生成時にトラップすると、VM はクラッシュしたとみなされ、その後のイベントは実行されません。後続のイベントでトラップした場合は、ログを出して VM は処理を続けます。このため、`Update` が上限を超えると毎フレーム繰り返します。

負荷の高い処理は複数フレームに分け、プレイヤーやシーンのオブジェクトを長いループで処理するのは避けてください。想定できる例外はイベントハンドラー内で捕捉してください。計算時間の上限は、プロップとアバターでは 1 回の呼び出しあたり 50 ms、1 秒あたり 50 ms です。ワールドではそれぞれ 200 ms です（[制限](limits.md#compute-budget)を参照）。

### テクスチャ、シェーダー、物理演算の呼び出しで `InvalidOperationException` が出る

ガードが引数を拒否しています。16384 ピクセルまたは 1 GiB を超えるテクスチャ、初期化されていないテクスチャ、`_CCK`、`_AudioTexture`、`_Udon` のいずれでも始まらないグローバルシェーダープロパティ、1000 を超える重力、有限でない値は拒否されます。[制限](limits.md#guards)に記載の範囲内に収めてください。

### `OnWorldPermissionsChanged` が発火しない

ユーザーが CVR の UI で権限を切り替えてもスクリプトが反応しない場合、メソッド名が列挙値と完全に一致していないか、メソッドが static になっているか、パラメーターを取っています。検索には `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic` が使われるため、private でも問題ありません。このイベントにはパラメーターがないので、シグネチャが `void OnWorldPermissionsChanged()` と完全に一致することを確認してください。

## ビルドし直すと実行時の動作が変わる

### 公開フィールドの値がビルド後にリセットされる

Unity の Inspector で設定した値が、CCK でビルドすると既定値に戻ります。フィールドは `public` でも型がサポートされていないか、フィールドを含むクラスに `[WasmSerialized]` が付いていません。[シリアライズ](serialization.md)を参照してサポート対象の型に変更するか、独自の型ならクラスに `[WasmSerialized]` を追加してください。

### 非公開フィールドの値が読み込みのたびにリセットされる

スクリプトの再読み込み後も残したい 非公開のカウンターやキャッシュの値が 0 に戻ります。既定では非公開フィールドはシリアライズされません。フィールドに `[WasmSerialized]` を追加してください。

### 公開フィールドの値がリセットされない

UI の状態やデバッグ用のカウンターをリセットしたくても、公開フィールドは既定でシリアライズされるため、値が残ります。フィールドに `[NonWasmSerialized]` を追加してください。

## ネットワーク通信

### `Networking.SendMessage` がエラーを出さずに失敗する

`Networking.SendMessage(...)` を呼んでもどのリモートクライアントにも届かない場合は、いくつかの原因が考えられます。ペイロードが 8113 バイトを超えるか、キューが 256 KB を超えると、どちらの場合も `Networking.WillMessageBeDropped(size)` が true を返します。バースト上限に達している場合もあります。`Networking.NetworkCloggedPercentage()` の値を確認し、高い間は送信を控えてください。`playerIds` の ID がすべて退出済みのプレイヤーのものか、自分の ID だけになっていることもあります。自分が配信したメッセージを自分でも受信するには、`loopback: true` が必要です。

原因に応じて、ペイロードを分割するか、送信頻度を落とすか、プレイヤー一覧を取り直してください。メッセージが破棄される条件は[ネットワーク通信](networking.md)で確認できます。

### 意図したクライアントでハンドラーが実行されない

1 台でだけ実行するつもりの処理が、全クライアントで実行されたり、どこでも実行されなかったりします。全クライアントが同じスクリプトを実行するため、どのクライアントに更新権限を持たせるかはコードで決めます。`Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` を条件にすると、処理はどこでも実行されません。現行のゲームビルドでは `GetInstanceOwner()` はプレースホルダーで、実在するプレイヤーを返さないため、どのクライアントでも比較結果が false になります。

各クライアントで `Player.GetAllPlayers()` から最小のネットワーク ID を持つプレイヤーを選んでください。どのクライアントでも結果は同じです。選ばれたプレイヤーが `LocalPlayer.PlayerObject` と一致しなければ、その時点で処理を終了してください。受信時は、そのプレイヤーから届いた状態だけを受け入れます。[ネットワーク通信](networking.md#authority-patterns)に、判定用のヘルパーと参加・退出時の処理があります。プロップでは `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を条件にして、スポーンしたプレイヤーに更新権限を持たせてください。

## ファイルストレージ

### `FileStorage` を呼ぶと例外が出るか、何も起きない

プロップとアバターでは関数が空のスタブなので、呼び出しても何も起きず、例外も出ません。ワールドでは、ユーザーが `FileStorageApiAllowed` を許可するまで「File Storage API is currently not permitted.」という例外が出ます。

アバターやプロップから保存したい場合は、ファイルストレージを使う処理をワールドスクリプトに移し、どのクライアントが保存するかをそこで決めてください。ワールドスクリプトでは `Start` で `WorldPermissions.Request(...)` を 1 回呼び出し、`CurrentPermissions.FileStorageApiAllowed` が有効な場合にだけ `FileStorage` を呼び出してください。

### 初回の保存で `ArgumentNullException` が出る

ユーザーがファイルストレージを許可していても、まだ存在しないファイルへの書き込みで `ArgumentNullException` が出ます。存在しないファイル名で `ReadFile`、`GetFileSize`、`DeleteFile` を呼び出した場合も同じです。現行のゲームビルドでは、`FileStorageReadRawFiles` も許可されていないと、存在しないファイル名を検索したときに結果が空になります。`FileStorageApiAllowed` と一緒に `FileStorageReadRawFiles = true` をリクエストし、読み込む前に `FileExists` を確認してください。CCK 4.0.3-Preview.2-WASM のストレージ処理はゲームビルドより新しいため、エディター内テストモードでは再現しません。差異の一覧は[ファイルストレージ](file-storage.md#differences-in-the-current-game-build)を参照してください。

### 容量上限を超える

ワールドの容量上限に近づくと、書き込みに失敗するようになります。書き込んだ結果、ワールドの `LocalStorage` フォルダーの合計サイズが `FileStorageStorageLimit` を超えるか、すでにワールドに 1000 個のファイルがあります。書き込む前にファイルを削除するか、`FileStorageStorageLimit` を引き上げて `WorldPermissions.Request` をもう一度呼び出し、容量の追加をリクエストしてください。

## UnityEvent の接続の書き換え

### 永続呼び出しがスクリプトに届かない

Unity の Button を押してイベントが発火しても、WASM 内でメソッドが実行されない場合は、次の点を確認してください。

| 原因 | 対処方法 |
| --- | --- |
| 永続呼び出しの参照先が、実行時の型に置き換わらず `WasmBehaviour` のままです。ビルド後に Inspector を開き、参照先が `WasmRuntimeBehaviour` と表示されるか確認してください。 | CCK でビルドし直し、参照先を付け替えてください。 |
| スクリプトのメソッドに `public` が付いていません。書き換え処理は public メソッドを前提にしています。 | メソッドを public にしてください。 |
| メソッドに複数のパラメーターがあります。参照先を付け替えられるのは、引数が 1 つか引数なしのメソッドです。 | 複数の引数を構造体にまとめ、文字列またはバイト列の引数 1 つで渡してください。 |

## 問題を報告するとき

問題を報告するときは、CCK と Unity のバージョン、`CCKWasmProjectDescriptor` の各トグルの設定、エラーメッセージの該当行をそのまま添えてください。ビルド時のエラーは Unity の Console、実行時のエラーは `Player.log` で確認できます（ログの場所は[コンパイルエラーとデバッグ](errors-and-debugging.md#where-the-log-is)を参照）。最小限の再現スクリプトがあると原因を調べやすくなります。できれば[サンプル](/wasm/examples/)のいずれかをもとに、どこを変えたか分かる差分を添えてください。

## 関連ページ

リンカーの違いとアクセスチェックは[権限](permissions.md)、権限のリクエストと承認の流れは[ワールド権限](world-permissions.md)、永続呼び出しの参照先を付け替える仕組みは [UnityEvent の接続の書き換え](unity-events-rewiring.md)を参照してください。
