# DD Wayfinder

ディープダンジョン向けの Dalamud API 15 プラグインです。移動送信データの Y 座標補正と、移動速度の加算を個別に設定できます。両機能とも初期状態では無効です。

## カスタムプラグインリポジトリから導入

Dalamud の設定で「試験的機能」からカスタムプラグインリポジトリに次の URL を追加し、保存してください。プラグインインストーラーを更新すると、DD Wayfinder をインストールできます。

```text
https://raw.githubusercontent.com/natukimiyabi23-eng/DDWayfinder/main/pluginmaster.json
```

この配布リポジトリは v1.2.0 を指定しています。開発用プラグインとして登録した旧版がある場合は、旧版を無効化してから導入してください。

## ZIP から導入

[GitHub Releases](https://github.com/natukimiyabi23-eng/DDWayfinder/releases) の `DDWayfinder-v1.2.0.zip` をダウンロードして展開します。Dalamud の開発用プラグインに `DDWayfinder.dll` を登録してください。旧 `YMoveStandalone` を使用している場合は、二重にフックしないよう旧プラグインを無効化してから登録します。

ZIP 内の `DDWayfinder.dll`、`DDWayfinder.json`、`DDWayfinder.deps.json`、`images/icon.png` は同じディレクトリ構成のまま置いてください。

設定画面は `/ddway` で開きます。旧コマンド `/ymove` も使用できます。画面は「状況」「Y補正」「移動速度」「安全設定」のタブに分かれています。

## 機能

- 通常移動・戦闘移動の送信 Y 座標に指定値を加算
- ディープダンジョン外、安全地帯、10階区切り、対象コンテンツの B99 終端、階層未取得時の Y 補正停止
- 魔土器使用や変身中の Y 補正一時停止（AutoPalace からの IPC 要求に対応）
- 移動速度に 0～5 の値を加算。スライダーと ±1・±0.1 ボタンで調整
- 最大加速度の切り替え
- 速度加算と最大加速度はディープダンジョン内だけに適用。DD外の状態が2秒続くと速度スイッチを自動でOFF（エリア移動中は判定を保留）
- ディープダンジョンで指定の速度変化ステータスを受けている間は、速度加算を停止
- DTRにY補正と速度のスイッチ状態を表示。`ON(休)` はスイッチONで適用を休止している状態。左クリックでY補正、右クリックで速度を切り替え

旧 `YMoveStandalone.json` があり、新しい設定ファイルがない場合、初回起動時に設定値を移します。重複フックを避けるため、有効・無効のスイッチはオフで移行します。旧ファイルは残します。旧 IPC 名 `YMoveStandalone.SuppressFor` も引き続き受け付けます。

## 注意

移動送信データを書き換えるため、サーバー補正や切断が起こる可能性があります。ゲーム更新で関数シグネチャが変わった場合、対応する機能は利用できません。同じ機能を持つ別プラグインとは同時に有効化しないでください。

## ビルド

.NET 10 SDK と Dalamud API 15 の開発環境が必要です。

```powershell
dotnet build .\DDWayfinder.csproj --configuration Release
```

配布 ZIP には `bin\Release\` の DLL、JSON、deps.json と `images\icon.png` を含めます。

プラグインアイコンは imagegen で作成しました。
