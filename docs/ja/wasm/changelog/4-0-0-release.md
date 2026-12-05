---
title: 4.0.0 リリースビルド
description: 4.0.0 Release-WASM.28 から Release-WASM.34 までの WASM 対応 CCK ビルドです。
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

CCK 4.0.0 の `Release-WASM.N` ビルドの変更履歴です。この期間で最も大きな変更は、Release-WASM.32 でシリアライザーが全面的に改修されたことです。

## 4.0.0-Release-WASM.28

`CCK_4.0.0_Release-WASM.28.unitypackage` としてリリースされた最初のビルドです（`Preview.N` の接頭辞はありません）。告知にはブランチもビルド ID も記載されていませんでした。

**開発者の投稿** 例外の原因を追いやすくなりました。すべての例外が `ScriptException` でラップされ、`ToString` から詳しい情報を取得できます。出力にはソースファイルのパス、行番号、原因となったコード行、フレームごとのコールスタックが含まれます。

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**［確認済み］** `CCK_4.0.0_Preview.27-WASM.27.unitypackage` と `CCK_4.0.0_Release-WASM.28.unitypackage` を比較すると、CCK のソースコードで動作に関わる変更は `WasmBuildUtility` の次の箇所だけです。

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK 側では利用するランタイムモジュールの固定バージョンを更新しています。例外をラップする処理は、自動ダウンロードされる WASM モジュール（`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`）にあります。そのため、CCK パッケージのソースコードに `ScriptException` はありません。

ほかに内容ハッシュが変わったのは、バインダーの再生成に伴う約194件の `*Links` ファイルと `RegisterLinks.TMPro` です。コードは WASM.27 と行単位で一致し、ファイルのメタデータだけが変わっています。WASM.27 と WASM.28 の間で追加や削除はなく、どちらも1135件です。

**［告知に記載なし］** パッケージ名が `CCK_4.0.0_Preview.27-WASM.27.unitypackage` から `CCK_4.0.0_Release-WASM.28.unitypackage` に変わりました。開発者の告知では触れられませんでしたが、アーカイブでは `Preview.N` の接頭辞がない最初のビルドです。

## 4.0.0-Release-WASM.29

2026年5月12日に Exterrata が投稿しました。ブランチとビルド ID は記載されていませんでした。

**開発者の投稿** プロジェクト内のコード量が多い場合に例外処理が壊れる問題が修正されました。

WASM.28 で導入された `ScriptException` の修正です。ゲストモジュールが大きいと、新しい例外ラッパーが正しく動作しませんでした。

**［確認済み］** `CCK_4.0.0_Release-WASM.28.unitypackage` と `CCK_4.0.0_Release-WASM.29.unitypackage` を比較すると、変更されたのは `WasmBuildUtility` だけです。

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

今回は `*Links` の再生成が**一件もありません**。バインダーが公開する API は WASM.28 とバイト単位で同一です（例えば `AnimatorLinks` のハッシュは変わっていません）。追加も削除も0件で、どちらも1135件です。修正はすべてランタイムモジュール `0.0.67` にあり、CCK はこのバージョンを指定しています。

## 4.0.0-Release-WASM.30

2026年5月12日に Exterrata が投稿しました（WASM.29 の約3時間後です）。ブランチとビルド ID は記載されていませんでした。

**開発者の投稿** Unity の数学型が正しく動作しない問題が複数修正されました。

Preview.16-WASM.19 でモジュールに追加された `Unity.Mathematics` の型（`float3`、`quaternion` など）が対象です。これらの型をゲストとホストの間でマーシャリングする処理に不具合が発生していました。

**［確認済み］** `CCK_4.0.0_Release-WASM.29.unitypackage` と `CCK_4.0.0_Release-WASM.30.unitypackage` を比較すると、.28 から .29 への更新と同様に `WasmBuildUtility` だけが変わっています。

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

バインダーの再生成はなく、ファイルの追加も削除も0件で、1135件のままです。修正はランタイムモジュール `0.0.68` にあります。

**［差分で確認］** WASM.28、.29、.30 で変わったのはランタイムモジュールのバージョンだけです（`0.0.66` から `0.0.67`、さらに `0.0.68`）。この3ビルドの CCK パッケージでは、固定バージョンを指定する1行以外に動作に関わる変更はありません。そのため、WASM.28 時点の[バインディング一覧](/wasm/api/bindings-surface/)は .29 と .30 にも当てはまります。WASM.28 以降で公開 API が初めて変わったのは、次の WASM.31 です。

## 4.0.0-Release-WASM.31

ブランチは `feature_wasm`、ビルド ID は **23402374** です。NotAKid が投稿しました。

**開発者の投稿** `UnityEngine.JointSpring`、`UnityEngine.WheelFrictionCurve`、`UnityEngine.WheelCollider` の各型と、`UnityEngine.RequireComponent` 属性がバインドされました。UnityEvent の参照先を付け替える処理が見直され、対象のプロパティが `Behaviour` 自体にある場合も正しく処理できるようになりました。実際に影響するのは主に `enabled` が対象の場合です。未対応のイベントの一部は、参照先を付け替えて壊れる代わりに、そのまま何も行いません。

**［確認済み］** `CCK_4.0.0_Release-WASM.30.unitypackage` と `CCK_4.0.0_Release-WASM.31.unitypackage` の差分には、**追加された3ファイル**があります。

| ファイル | 補足 |
| --- | --- |
| `JointSpringLinks` | 自動生成され、`RegisterLinks.UnityEngine` 内で `JointSpringLink.BindFunctions` を通じて登録されます。 |
| `WheelColliderLinksManual` | 手書きです。`WheelFrictionCurve` もここでバインドされるため、独立した `WheelFrictionCurve` のファイルはありません。 |
| `WheelHitLinksManual` | 手書きです。対象は `WheelCollider.GetGroundHit` が返す構造体で、開発者の投稿には**記載がありません**が、同じビルドに含まれています。 |

公開 API に加わった型は **4つ**です（`JointSpring`、`WheelCollider`、`WheelFrictionCurve`、`WheelHit`）。[バインディング一覧](/wasm/api/bindings-surface/)の型の数は 285 から 289 になりました。

自動再生成以外で**ソースコードに実質的な変更が入った**のは、`WasmBuildProcessor`（イベントの参照先を付け替える処理）、`BindingManager`、`TypeMap`、`WasmAccessManager`（新しい型と `RequireComponent` 属性の登録とアクセス）、`RegisterLinks.UnityEngine` と `RegisterLinks.CVR` です。`Assembly-CSharp.dll` に、`WheelFrictionCurve` を使う新しい CCK コンポーネント `ABI.CCK.Components.CVRWheelController` も追加されました。

`*Links` ファイルは126件が再生成されました。新しい型を途中に追加すると型 ID がずれるため、バインダーがコードを出力し直します。削除は0件で、ファイル数は 1135 から 1138 になりました。ランタイムモジュールの固定バージョンは `0.0.68` から **`0.0.71`** になりました（内部向けの `0.0.69` と `0.0.70` は飛ばしています）。

**［差分で確認］** `WheelCollider` と `WheelHit` は、`Debug`、`GameObject`、`GraphicsBuffer`、`Object` と同様、**手書きのシム**（`*LinksManual`）でバインドされています。ソースジェネレーターではこれらを自動でバインドできません。WheelCollider には、オーバーロードや `out` パラメーターを持つメソッドがあり、`GetGroundHit(out WheelHit)` はその一例です。`RequireComponent` は属性なので、呼び出し可能な型の一覧には載りませんが、ビルド時の必須コンポーネントの検証で認識されます。

## 4.0.0-Release-WASM.32

告知に `Build ID` の記載はありませんでした。開発者の投稿の原文は残っていないため、この節は WASM.31 とのパッケージ差分に基づいています。

**差分で確認した変更**（`CCK_4.0.0_Release-WASM.31.unitypackage` と `CCK_4.0.0_Release-WASM.32.unitypackage` を比較した全変更）です。

**CCK のベースバージョンが `4.0.0` から `4.0.1` に変わりました。** `CVRCommon` の差分は次のとおりです。

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

従来の静的プロパティ `CCK_UNITYPACKAGE_NAME` は、`GetUnityPackageName(bool isWasm = false)` メソッドに置き換えられました。WASM 用ツールから呼び出すと接尾辞 `_WASM` が付き、リリース種別が `Preview` の場合は接尾辞 `.<PreviewNumber>` が付きます。そのため、**次のプレビュービルド**は、従来の `CCK_4.0.0_Preview.N-WASM.M.unitypackage` 形式から `CCK_WASM_4.0.1_Preview.1.unitypackage` に変わる可能性があります。現在の `Release` ビルドでは、`ReleaseType == Release` の場合にプレビュー番号を付けない処理に進むため、ファイル名は `CCK_4.0.0_Release-WASM.<n>.unitypackage` のままです。

**`WasmSerializer` が書き直され、** Unity の null 比較の仕様に対応しました。オブジェクト型のフィールドは次のように処理されます。

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

ここでの `return` は、後述の WASM.33 で `continue` に変わります。以前の実装では `UnityEngine.Object` に直接キャストしてから `obj == null` で判定していたため、Unity で破棄済みでも参照が残っているオブジェクトが、そのままシリアライズ処理を通っていました。

**`WasmSerializedObject` の構造が見直されました**（約40行の差分）。参照をラッパーに格納するようになりました。具体的な変更は次のビルドプロセッサーの差分に表れています。

**`WasmBuildProcessor` で参照を付け替える処理が変わりました。** `serializedObject.references[i]` で取得する要素はラッパーになり、`.Value` プロパティを持ちます。書き換え処理は次のとおりです。

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

キャスト先が `object` に広がり、解決済みの `WasmBehaviour b` からインスタンス ID を読み取ります。代入は `.Value` を通じて行います。このフィールドを読み取る側（シリアライズ済みオブジェクトをロードするランタイム）も、同様に `.Value` を経由する必要があります。

**`CVRLineRendererHelper` のメニュー表示名が修正されました。**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

以前のリリースで `CVRLeg` からコピーした際に残った表記が修正されました。

**`WasmSourceGenerator.dll`** が更新されました（バイナリのため、テキストの差分は取れません）。新しい `.Value` ラッパーとシリアライザーの変更に合わせた更新と見られます。

次のファイルはハッシュが異なりますが、行単位では一致します。再生成に伴う差分で、コードの変更はありません。`RegisterLinks.UnityEngine`、`RegisterLinks.CVR`、`TypeMap`、`WheelColliderLinksManual`、`WheelHitLinksManual`、`CVRParameterStream`、`CCK_CVRParameterStreamEditorEntries` が該当します。

ランタイムモジュールの固定バージョンは `0.0.71` から **`0.0.72`** になりました（今回は連番です）。`*Links` ファイルは127件が再生成されました。追加も削除も0件で、ファイル数は1138件のままです。

**［差分で確認］** 公開 API は WASM.31 から変わっていません。`*Links` ファイルの追加や削除もなく、WASM.31 時点の[バインディング一覧](/wasm/api/bindings-surface/)（289型）が引き続き当てはまります。

## 4.0.0-Release-WASM.33

WASM.32 に対するホットフィックスです。`Build ID` は公表されておらず、開発者の投稿の原文も残っていません。

**差分で確認した変更**（行単位で比較したところ、変更は2ファイルです）。

**`WasmSerializer` で `return` を `continue` に変更し、バグを修正しました。** WASM.32 では、配列やリストをシリアライズするとき、要素ごとのループ内で null を処理するために `return` を使っていました。

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

`return` では、リストに最初の null 要素が現れた時点でシリアライズ*全体*が打ち切られ、以降の要素は何も通知されないまま書き込まれませんでした。配列に null を含むセーブデータは、その位置で途切れていました。`continue` なら飛ばすのはその要素だけです。.32 と .33 の変更の中で**ユーザーへの影響が特に大きい修正**です。.32 に更新してからセーブデータの項目が消えていた場合は、このバグによるものです。

**`WasmBuildProcessor` では、すべてのビヘイビアーを先に一度だけシリアライズし、結果を参照するようになりました。** 以前は各対象の処理箇所で直接シリアライズしていました。

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

現在は次のように処理します。

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

各ビヘイビアーのシリアライズは一度だけ行い、その結果を使い回します。重複した処理を省き、シリアライザーの状態次第で対象ごとに結果が食い違う可能性もなくなりました。

**［確認済み］** ランタイムモジュールの固定バージョンは **`0.0.72` のまま**です。`WasmBuildUtility` に変更はありません。WASM.33 の修正は CCK のエディター側に限られるため、修正を利用するのに新しいランタイムビルドは不要です。

**［差分で確認］** 公開 API は WASM.31 および .32 と同じです。バインディング一覧も引き続き当てはまります。

## 4.0.0-Release-WASM.34

2026年6月13日に Exterrata が投稿しました。ビルド ID は記載されていませんでした。

**開発者の投稿** 今回の修正で `UnityEngine.AnimationCurve` のシリアライズが正しく動作するようになりました。これは破壊的変更です。すべての WASM コンテンツをビルドし直してください。

変更は2ファイルです。

**［確認済み］** **`AnimationCurve` と `Gradient` の参照が正しくシリアライズされるようになりました。** `WasmSerializedObject.ReferenceEntry` に `AnimationCurve` と `Gradient` 専用の `[SerializeField]` の格納先と、新しい `ReferenceKind` の値が2つ追加されました。以前はこれらの値が `[SerializeReference]` を使うマネージドオブジェクト用の格納先に入り、Unity はそこにこれらの型を保存しませんでした（ソースコードのコメントでは「yet more unity edge cases」と説明されています）。実行時に `WasmBehaviour` のカーブやグラデーションのフィールドが空になっていた場合は、この変更で修正されます。

ランタイムモジュールの固定バージョンは `0.0.72` から **`0.0.73`** になりました。
