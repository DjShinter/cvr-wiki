---
title: "Animator Driver（ステートビヘイビア）"
description: "Animator のステートへの進入時や退出時に、パラメーターの設定、コピー、乱数の生成、計算を行うステートビヘイビアです。"
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

ステートビヘイビアの Animator Driver は、Animator のステートに入ったときと出たときに、それぞれ別のパラメータータスクのリストを実行します。各タスクは定数、別のパラメーター、乱数、簡単な計算から得た値を 1 つのパラメーターに書き込みます。カウンター、ランダムな待機モーション、メニューの処理など、ステートの切り替わりごとに一度だけ行いたい処理に使います。

[CVR Animator Driver](/cck/components/cvr-animator-driver) とは別の機能です。CVR Animator Driver はゲームオブジェクトに追加し、アニメーションで変化する Float スロットの値を毎フレーム別の Animator にコピーします。こちらのステートビヘイビアは Animator のステートに追加します。

## フィールド [#fields]

| 名前 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | 空 | ステートに入ったときにリストの順序で実行するタスクです。On Enter Tasks と表示されます。 |
| `ExitTasks` | `List<AnimatorDriverTask>` | 空 | ステートから出たときにリストの順序で実行するタスクです。On Exit Tasks と表示されます。 |
| `localOnly` | `bool` | `false` | リモートアバターのコピーと、ローカルプレイヤー以外がスポーンしたプロップではタスクを実行しません。[同期のルール](#sync-rules)を参照してください。 |

Inspector には各タスクが `Counter = Counter + 1` のように数式で表示されます。個々のタスクや全タスクを進入時と退出時のリスト間で移動するための補助メニューもあります。プレイモードではドライバーを編集できません。

## タスクのフィールド [#task-fields]

2 つのリストの各項目には、次のフィールドがあります。

| 名前 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | 書き込み先のパラメーターの型です。`None`、`Float`、`Int`、`Bool`、`Trigger` のいずれかです。パラメーターを選択すると、エディターがコントローラーから型を取得して設定します。 |
| `targetName` | `string` | 空 | 書き込み先のパラメーター名です。 |
| `op` | `Operator` | `Set` | 実行する演算です。下の表を参照してください。 |
| `aType`、`bType`、`cType` | `SourceType` | `Static` | 各オペランドの取得元です。`Static`、`Parameter`、`Random` のいずれかを指定します。 |
| `aValue`、`bValue`、`cValue` | `float` | `0` | `Static` の定数、または `Random` の最小値です。 |
| `aMax`、`bMax`、`cMax` | `float` | `1` | `Random` の最大値です。 |
| `aParamType`、`bParamType`、`cParamType` | `ParameterType` | `None` | `Parameter` で参照するパラメーターの型です。 |
| `aName`、`bName`、`cName` | `string` | 空 | `Parameter` で参照するパラメーターの名前です。 |

`Random` のオペランドは浮動小数点値の `Random.Range(min, max)` で求めます。`Parameter` のオペランドでは Bool を `1` または `0` として読み取り、Int は `GetInteger`、Float は `GetFloat` で取得します。参照元が Trigger または `None` の場合は `0` として読み取ります。

## 演算子 [#operators]

オペランド A は常に読み取られます。B は `Set`、`IPart`、`FPart` 以外の演算子で、C は `Conditional` の場合だけ読み取られます。書き込むまでは、どの演算結果も浮動小数点値です。

| 演算子 | 結果 |
| --- | --- |
| `Set` | A |
| `Addition`、`Subtraction`、`Multiplication`、`Division` | `A + B`、`A - B`、`A * B`、`A / B` |
| `Modulo` | A % B（C# の浮動小数点の剰余。A の符号を維持） |
| `Power` | A の B 乗 |
| `Log` | B を底とする A の対数 |
| `Equal`、`NotEqual` | `1` または `0`（比較には `Mathf.Approximately` を使用） |
| `LessThan`、`LessEqual`、`MoreThan`、`MoreEqual` | `1` または `0` |
| `IPart` | A 以下の最大の整数 |
| `FPart` | A から A 以下の最大の整数を引いた値 |
| `LogicalAnd`、`LogicalOr` | `1` または `0`（`0.5` 以上を真として扱う） |
| `BitwiseAnd`、`BitwiseOr`、`BitwiseXor` | A と B の小数部分を切り捨てて `int` に変換し、ビット演算した結果 |
| `LeftShift`、`RightShift` | A の小数部分を切り捨てて `int` に変換し、B の分だけビットシフトした値 |
| `RotateLeft`、`RotateRight` | A の小数部分を切り捨てて `int` に変換し、B を 32 で割った余りの分だけビット回転した値 |
| `Conditional` | A が `0.5` 以上なら B、それ以外なら C |

ゲームビルドでは 2 つの演算子が `LessThen`、`MoreThen` と表記されています。演算子は数値で保存されるため、コントローラーの動作に影響はありません。

結果を書き込む際、書き込み先が Bool なら `0.5` 以上で真になり、Int なら最も近い整数に丸められます（`2.5` のようにちょうど中間の値は偶数に丸められます）。Trigger は結果が `0.5` 以上なら発火します。それ未満の場合、プロップやワールドの Animator、アバターのサブ Animator では何も起きません。アバターのメイン Animator（ローカルアバターでも、ほかのプレイヤーのアバターのコピーでも）ではトリガーがリセットされるため、設定済みでまだ遷移に使われていないトリガーが解除されます。

## ステートへの進入と退出 [#enter-and-exit]

ステートに入ると進入時の全タスクが順番に実行され、その後はステートから出るまで何も起きません。ステートから出る際には退出時の全タスクが順番に実行されます。パラメーターの読み取りは各タスクの実行時に行われるため、先のタスクが Animator に直接書き込んだ値は同じリストの後続タスクで読み取れます。Unity のプレイモードで CCK を使用する場合は、ドライバーは同期のルールを適用せずに Animator に直接書き込みます。

## 同期のルール [#sync-rules]

このステートビヘイビアは、初めて実行された際に、追加されている Animator の種類を判定します（[ステートビヘイビア](/cck/state-behaviours/)を参照）。タスクを実行するかどうかと結果の書き込み方法は、いずれもこの種類によって決まります。

| Animator | 実行条件 | 書き込み方法 |
| --- | --- | --- |
| ローカルアバターのメイン Animator | 常時 | Advanced Settings メニューからの設定と同じ方法で書き込みます。同期対象のパラメーターは通常どおりほかのプレイヤーに送られ、読み取り専用パラメーターは無視されます（[パラメーターの書き込み](/avatars/parameter-setters)を参照）。 |
| リモートアバターのメイン Animator | Local Only がオフの場合のみ | ローカルクライアントが表示するリモートアバターのコピーにだけ書き込みます。変更はそのクライアント内にとどまります。 |
| プロップの Animator（スポーンしたプレイヤーのクライアント） | 常時 | [CVR Spawnable](/cck/components/cvr-spawnable) にこのパラメーター名を使う同期値があれば、その同期値を設定し、ほかのプレイヤーに同期します。それ以外の場合は Animator に直接書き込みます。 |
| プロップの Animator（ほかのプレイヤーのクライアント） | Local Only がオフの場合のみ | Animator に直接書き込みます。変更はそのクライアント内にとどまります。 |
| ワールドの Animator とアバターのサブ Animator | 常時。Local Only は無視されます。 | 全クライアントで Animator に直接書き込みます。 |

同期対象のパラメーターにドライバーが書き込む場合は、Local Only をオンにします。オーナーが一度だけ値を計算し、ほかのプレイヤーは同期によってその値を受け取るため、リモートクライアント間で値が競合しなくなります。アバターのローカル専用の `#` パラメーターなど、各クライアントで個別に計算する場合はオフにします。乱数はタスクを実行するクライアントごとに個別に生成されるため、プレイヤー間で同じ乱数を使いたい場合は、オーナーが生成した乱数を同期パラメーターに書き込む必要があります。

アバターのサブ Animator は「その他」の Animator として扱われます。サブ Animator 上のドライバーは Local Only の設定にかかわらず全クライアントで動作し、アバターのパラメーター同期を経由することはありません。

## アバター、プロップ、ワールドでの対応 [#avatars-props-and-worlds]

| コンテンツ | 動作 |
| --- | --- |
| アバター | メイン Animator で動作し、アバターを使用しているプレイヤーの書き込みは通常どおり同期されます。値がほかのプレイヤーに届く仕組みは[パラメーターの書き込み](/avatars/parameter-setters)を参照してください。 |
| プロップ | スポーンしたプレイヤーがパラメーター名を使って同期値を変更します。ほかのプレイヤー側では Local Only がオフの場合にのみ動作し、書き込みはそのクライアント内にとどまります。 |
| ワールド | 全クライアントで動作します。ドライバー自体には同期機能がないため、すべてのクライアントですでに一致している値を入力に使います。 |

## 関連ページ [#related]

同じ型は Lua からも利用できます。詳しくは [CCK バインディング](/lua/api/bindings-cck)を参照してください。
