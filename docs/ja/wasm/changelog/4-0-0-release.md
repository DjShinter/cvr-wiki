---
title: 4.0.0 リリースビルド
description: WASM を搭載した CCK 4.0.0 の Release-WASM.28 から Release-WASM.34 までの変更履歴です。
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

CCK 4.0.0 の `Release-WASM.N` ビルドの変更履歴です。この範囲で最も大きな変更は、Release-WASM.32 でのシリアライザーの全面改修です。

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

`CCK_4.0.0_Release-WASM.28.unitypackage` という名前で配布された最初のビルドで、`Preview.N` の接頭辞が外れています。告知にはブランチ名とビルド ID の記載はありません。

**開発者の投稿** 例外の原因を追いやすくするため、すべての例外を `ScriptException` でラップし、`ToString` の出力を詳しくしました。コールスタックのフレームごとに、ソースファイルのパス、行番号、該当するソースコードの行が表示されます。

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**［確認済み］** `CCK_4.0.0_Preview.27-WASM.27.unitypackage` と `CCK_4.0.0_Release-WASM.28.unitypackage` を比べると、CCK の動作に関わるソースコードの変更は `WasmBuildUtility` の次の 1 行だけです。

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK 側の変更は、ランタイムモジュールの固定バージョンの更新だけです。例外をラップする処理は `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` に自動でダウンロードされる WASM モジュールに含まれるため、CCK パッケージのソースコードには `ScriptException` の実装がありません。

ほかに内容のハッシュが変わったのは、バインダーが再生成した約 194 個の `*Links` ファイルと `RegisterLinks.TMPro` です。WASM.27 と行単位では一致しており、変わったのはファイルのメタデータだけです。WASM.27 から WASM.28 への更新で追加・削除されたファイルはなく、ファイル数はどちらも 1135 件です。

**［告知に記載なし］** 命名が変わり、`CCK_4.0.0_Preview.27-WASM.27.unitypackage` に続くパッケージは `CCK_4.0.0_Release-WASM.28.unitypackage` となりました。開発者の告知では触れられていませんが、アーカイブ上、`Preview.N` の接頭辞が外れた最初のビルドです。

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata が 2026 年 5 月 12 日に投稿しました。ブランチ名とビルド ID の記載はありません。

**開発者の投稿** プロジェクトのコード量が多いと、例外処理が正しく動作しなくなる問題を修正しました。

WASM.28 で導入された `ScriptException` では、ゲストモジュールの規模が大きいと新しい例外ラッパーが正常に動作しなかったため、今回のビルドで対処しました。

**［確認済み］** `CCK_4.0.0_Release-WASM.28.unitypackage` と `CCK_4.0.0_Release-WASM.29.unitypackage` の差分は `WasmBuildUtility` に限られます。

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

今回は `*Links` が **1 件も再生成されていません**。バインディングの公開範囲は WASM.28 とバイト単位で一致し、たとえば `AnimatorLinks` のハッシュも同じです。ファイルの追加・削除はともに 0 件で、合計はどちらも 1135 件です。修正はすべてランタイムモジュールに含まれ、CCK はそのバージョンを `0.0.67` に固定しています。

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata が 2026 年 5 月 12 日、WASM.29 の約 3 時間後に投稿しました。ブランチ名とビルド ID の記載はありません。

**開発者の投稿** Unity の数学型が正しく動作しない問題を多数修正しました。

対象は Preview.16-WASM.19 で WASM モジュールに加わった `Unity.Mathematics` の型（`float3`、`quaternion` など）です。ゲストとホストの間でこれらの型をマーシャリングする処理が、以前の変更で正常に動作しなくなっていました。

**［確認済み］** `CCK_4.0.0_Release-WASM.29.unitypackage` と `CCK_4.0.0_Release-WASM.30.unitypackage` を比べると、WASM.28 から .29 への更新時と同様、変更は `WasmBuildUtility` に限られます。

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

バインダーの再生成はなく、ファイルの追加・削除もともに 0 件で、合計は 1135 件のままです。修正はランタイムモジュール `0.0.68` に含まれます。

**［差分で確認］** WASM.28、.29、.30 で更新されたのはランタイムモジュールのバージョンだけで、`0.0.66`、`0.0.67`、`0.0.68` の順に変わりました。CCK パッケージで動作に関わるソースコードの差分は、固定バージョンを指定する 1 行に限られるため、WASM.28 時点の[バインディング一覧](/wasm/api/bindings-surface/)は .29 と .30 にも当てはまります。WASM.28 以降でバインディングの公開範囲が初めて変わるのは、次の WASM.31 です。

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid が投稿しました。ブランチは `feature_wasm`、ビルド ID は **23402374** です。

**開発者の投稿** `UnityEngine.JointSpring`、`UnityEngine.WheelFrictionCurve`、`UnityEngine.WheelCollider` の各型と、`UnityEngine.RequireComponent` 属性をバインドしました。UnityEvent の参照先を付け替える処理も見直し、操作対象のプロパティが参照先の `Behaviour` そのものにある場合も正しく処理できるようにしました。実際に影響するのは、ほぼ `enabled` を操作する場合に限られます。また、未対応のイベントの一部は、参照を誤って付け替えることがないよう、何も処理しなくなりました。

**［確認済み］** `CCK_4.0.0_Release-WASM.30.unitypackage` と `CCK_4.0.0_Release-WASM.31.unitypackage` の差分では、次の **3 ファイルが追加**されています。

| ファイル | 補足 |
| --- | --- |
| `JointSpringLinks` | 自動生成され、`RegisterLinks.UnityEngine` 内で `JointSpringLink.BindFunctions` を通じて登録されます。 |
| `WheelColliderLinksManual` | 手書きです。`WheelFrictionCurve` もここでバインドされるため、独立した `WheelFrictionCurve` のファイルはありません。 |
| `WheelHitLinksManual` | 手書きです。対象は `WheelCollider.GetGroundHit` が返す構造体で、開発者の投稿には**記載がありません**が、同じビルドに含まれています。 |

追加されたファイルは 3 つですが、公開 API には **4 つの型**（`JointSpring`、`WheelCollider`、`WheelFrictionCurve`、`WheelHit`）が加わりました。[バインディング一覧](/wasm/api/bindings-surface/)に掲載する型は 285 から 289 に増えています。

**再生成以外の主なソースコードの変更**として、`WasmBuildProcessor` ではイベントの参照先の付け替え処理が見直され、`BindingManager`、`TypeMap`、`WasmAccessManager` では新しい型と `RequireComponent` 属性の登録やアクセスに対応しました。`RegisterLinks.UnityEngine` と `RegisterLinks.CVR` にも変更があり、`Assembly-CSharp.dll` には `WheelFrictionCurve` を使う CCK コンポーネント `ABI.CCK.Components.CVRWheelController` が追加されました。

型の並びの途中に新しい型を追加すると型 ID がずれるため、バインダーは `*Links` ファイルを 126 件再生成しました。削除されたファイルは 0 件で、合計は 1135 件から 1138 件に増えました。ランタイムモジュールの固定バージョンは `0.0.68` から **`0.0.71`** に更新され、内部向けの `0.0.69` と `0.0.70` は飛ばしています。

**［差分で確認］** `WheelCollider` と `WheelHit` は、`Debug`、`GameObject`、`GraphicsBuffer`、`Object` と同じく **手書きのシム**（`*LinksManual`）でバインドしています。WheelCollider には、`out` パラメーターを取る `GetGroundHit(out WheelHit)` のようなメソッドやオーバーロードがあり、ソースジェネレーターではこれらの型を自動でバインドできません。`RequireComponent` は属性なので呼び出し可能な型の一覧には載りませんが、ビルド時の必須コンポーネントの検証で認識されるようになりました。

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

告知に `Build ID` の記載はなく、開発者の投稿も原文が残っていないため、この節は WASM.31 とのパッケージ差分を基にまとめています。

`CCK_4.0.0_Release-WASM.31.unitypackage` と `CCK_4.0.0_Release-WASM.32.unitypackage` の比較で確認した変更を、以下にすべて示します。

**CCK のベースバージョンを `4.0.0` から `4.0.1` に更新。** `CVRCommon` には次の差分があります。

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

従来の静的プロパティ `CCK_UNITYPACKAGE_NAME` は `GetUnityPackageName(bool isWasm = false)` メソッドに変わりました。WASM のツールから呼び出すと `_WASM` が付き、リリース種別が `Preview` なら、さらに `.<PreviewNumber>` が付きます。このため、**次のプレビュービルド**は、従来の `CCK_4.0.0_Preview.N-WASM.M.unitypackage` 形式に代わって `CCK_WASM_4.0.1_Preview.1.unitypackage` という名前で配布される可能性があります。一方、現行の `Release` ビルドでは `ReleaseType == Release` の分岐でプレビュー番号を付けないため、ファイル名は `CCK_4.0.0_Release-WASM.<n>.unitypackage` のままです。

**`WasmSerializer` の改修。** Unity 固有の null 判定に対応するため、オブジェクト型のフィールドを次のように処理します。

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

ここにある `return` は、後述の WASM.33 で `continue` に変わります。以前は `UnityEngine.Object` に直接キャストして `obj == null` で判定していましたが、その実装では、Unity 上で破棄済みでも null ではない参照を検出できず、シリアライズ対象に残っていました。

**`WasmSerializedObject` の構造変更。** 約 40 行の差分があり、参照をラッパーに格納するようになりました。参照の扱いがどう変わったかは、続くビルドプロセッサーの差分で確認できます。

**`WasmBuildProcessor` の参照先の付け替え。** `serializedObject.references[i]` の各要素がラッパーになり、参照を `.Value` プロパティ経由で扱うように変わりました。書き換え処理の差分は次のとおりです。

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

参照を受け取る型の範囲が `object` に広がり、型が確認できた `WasmBehaviour b` からインスタンス ID を取得し、置き換え先を `.Value` に代入します。シリアライズ済みオブジェクトを読み込むランタイムも、このフィールドを読む際には `.Value` を経由する必要があります。

**`CVRLineRendererHelper` のメニュー表示名を修正しました。**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

以前のリリースで `CVRLeg` からコードをコピーした際に残っていた表示名を修正しています。

**`WasmSourceGenerator.dll` の更新。** バイナリのためテキストとしては比較できませんが、`.Value` を備えた新しいラッパーと、シリアライザーの変更に合わせた更新と見られます。

`RegisterLinks.UnityEngine`、`RegisterLinks.CVR`、`TypeMap`、`WheelColliderLinksManual`、`WheelHitLinksManual`、`CVRParameterStream`、`CCK_CVRParameterStreamEditorEntries` は、再生成によってハッシュが変わったものの、行単位では一致しており、コードに変更はありません。

ランタイムモジュールの固定バージョンは 1 つ進み、`0.0.71` から **`0.0.72`** になりました。`*Links` ファイルは 127 件が再生成されましたが、ファイルの追加・削除はいずれも 0 件で、合計は 1138 件のままです。

**［差分で確認］** WASM.31 から `*Links` ファイルの追加や削除はなく、バインディングの公開範囲は変わっていません。WASM.31 時点の[バインディング一覧](/wasm/api/bindings-surface/)（289 型）が引き続き当てはまります。

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

WASM.32 のホットフィックスです。`Build ID` の公表はなく、開発者の投稿も原文は残っていません。

行単位の比較で確認した差分は、次の 2 ファイルです。

**`WasmSerializer` の null 処理を `return` から `continue` に変更。** WASM.32 では、配列やリストをシリアライズするループ内で、null の要素に対して `return` を実行していました。

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

`return` を使うと、リスト内で最初に null が現れた時点でシリアライズ全体が終了し、後続の要素は通知なしで書き込みから漏れていました。配列に null を含むセーブデータも、その位置で途切れていました。`continue` に変わったことで、飛ばすのは null の要素だけになります。.32 と .33 の変更の中で、**ユーザーへの影響が最も大きい修正**です。.32 への更新後にセーブデータの項目が欠けていた場合は、この不具合が原因です。

**`WasmBuildProcessor` でビヘイビアーを事前にシリアライズ。** 以前は、置き換え先を処理するたびに、その箇所でシリアライズしていました。

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

変更後は、事前にシリアライズした結果を次のように参照します。

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

ビヘイビアーごとに一度だけシリアライズし、その結果を再利用します。これにより重複した処理がなくなり、シリアライザーの状態によって結果が変わる場合でも、置き換え先によって結果が食い違うことはありません。

**［確認済み］** ランタイムモジュールの固定バージョンは **`0.0.72` のまま**で、`WasmBuildUtility` に差分はありません。WASM.33 の修正は CCK のエディター側だけで完結するため、修正を反映するための新しいランタイムビルドは不要です。

**［差分で確認］** バインディングの公開範囲は WASM.31 および .32 と同じで、バインディング一覧の内容も引き続き当てはまります。

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata が 2026 年 6 月 13 日に投稿しました。ビルド ID の記載はありません。

**開発者の投稿** 今回の修正で、`UnityEngine.AnimationCurve` を正しくシリアライズできるようになりました。破壊的変更のため、すべての WASM コンテンツをビルドし直す必要があります。

差分があるのは 2 ファイルです。

**［確認済み］** **`AnimationCurve` と `Gradient` の参照のシリアライズを修正。** `WasmSerializedObject.ReferenceEntry` に、`AnimationCurve` と `Gradient` を格納する専用の `[SerializeField]` フィールドと、2 つの `ReferenceKind` の値が加わりました。以前は `[SerializeReference]` を使うマネージドオブジェクト用のフィールドにこれらの値が入っていましたが、Unity はこの方法では両方の型を保存できません（ソースコードのコメントでは「またしても Unity の特殊ケース」と説明されています）。実行時に `WasmBehaviour` のカーブやグラデーションのフィールドが空になっていた場合は、この変更で解消されます。

ランタイムモジュールの固定バージョンは `0.0.72` から **`0.0.73`** に更新されました。
