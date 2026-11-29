# SnS Slinger Burst First (SnsBurstFirst) 1.0.2

When you draw Sword & Shield, the slinger is switched to Slinger Burst automatically, so you no longer have to switch it by hand on every draw.

## What it does

- When you draw Sword & Shield, the slinger is switched to Slinger Burst. Normally the game puts it back to normal fire when you sheathe, so you have to switch it by hand every time you draw. This mod does it for you.
- It switches only once per draw. If you switch back to normal fire by hand while the weapon is drawn, it stays that way until you sheathe.
- Only your own hunter's Sword & Shield is affected. Other weapons and other players are not touched.
- It does not change game files or save data, and it does not add slinger ammo.

## Requirements

- Monster Hunter: World: Iceborne (PC / Steam), game version 15.23 (build 421810).
- SharpPluginLoader 2.0.0 (https://github.com/Fexty12573/SharpPluginLoader) and the .NET 8 runtime. With another version of SharpPluginLoader some features may switch themselves off.

## Installation

1. Install SharpPluginLoader 2.0.0 first.
2. Extract the zip into the game folder (the folder that contains `MonsterHunterWorld.exe`), so that `nativePC\plugins\CSharp\SnsBurstFirst\SnsBurstFirst.dll` exists.
3. The config file `nativePC\plugins\CSharp\SnsBurstFirst\SnsBurstFirst.json` is created on the first start. Edit it while the game is closed.

## Usage

- It works as soon as it is installed. There is no key by default.
- Turn it on or off with `Enabled`. To switch it during play, set a key in `ToggleKey` (see Settings). When you switch with the key, the draw you are in is not changed; the change takes effect from the next draw.

## Settings

| Setting | Default | Description |
|---|---|---|
| `Name` | `"SnsBurstFirst"` | Plugin name used by SharpPluginLoader. Do not change. |
| `Version` | `"1"` | SharpPluginLoader's config-format field, not the mod version. Do not change. |
| `Enabled` | `true` | On/off. With `false` the mod does nothing. |
| `ToggleKey` | `""` | Key that turns the mod on/off each time it is pressed; the new state is saved to the config file. A SharpPluginLoader key name such as `F6`. Empty or `"None"` means no key; an unknown name also means no key. |
| `ShowToggleMessage` | `true` | Show `SnS Burst First: ON` or `SnS Burst First: OFF` on screen when the toggle key is pressed. |
| `WriteLog` | `false` | Write what the mod does to the SharpPluginLoader log. It creates no log file of its own. |
| `BurstFlagOffset` | `"0x20F0"` | Internal value for the game version 15.23. Do not change. |
| `DrawnFlagOffset` | `"0x76A8"` | Internal value for the game version 15.23. Do not change. |
| `NormalValue` | `0` | Slinger mode value for normal fire. 0-255. |
| `BurstValue` | `1` | Slinger mode value for Slinger Burst. 0-255, and it must differ from `NormalValue`. |
| `DrawnValue` | `1` | Drawn-state value while the weapon is drawn. 0-255. |

If `BurstFlagOffset` or `DrawnFlagOffset` cannot be read as a number in its range, a value is outside its range, or `BurstValue` is the same as `NormalValue`, the mod writes nothing.

## Multiplayer

- Works in multiplayer and has almost no effect on other players. Once per draw it does what you can also do by hand (switching the slinger to Slinger Burst). It does not change other players' hunters and sends nothing over the network itself.
- There is no setting to limit it to solo play. If you do not want it in multiplayer, turn it off with a key set in `ToggleKey`, or set `Enabled` to `false`.

## Works well with

- SlingerAutoLoad (loads slinger ammo lying nearby into the slinger without the pickup animation): less running around to pick up ammo for Slinger Burst. By default it also loads ammo during attacks and dodges with the weapon drawn.
- The author's other Sword & Shield mods (SnsQuickGuard, SnsClawInstant, SnsNoMount, SnsLongReach) can be used together with it. Their default keys do not overlap.

## Uninstallation

Close the game and delete the folder `nativePC\plugins\CSharp\SnsBurstFirst`.

## Disclaimer

- This is an unofficial mod. It is not affiliated with Capcom or Nexus Mods. Monster Hunter is a trademark of Capcom Co., Ltd.
- The mod reads and writes values in the game's memory while the game runs. Back up your save data and use it at your own risk.
- The software is provided "as is", without warranty of any kind (see `LICENSE`). The author is not responsible for any damage resulting from its use.

## Credits

- SharpPluginLoader by Fexty (MIT License): https://github.com/Fexty12573/SharpPluginLoader
- Swift SnS (Version 2) by Jipus: the Sword & Shield moveset mod used during development. It is not included and not required.

## Building from source

1. Install the .NET 8 SDK.
2. Copy `SharpPluginLoader.Core.dll` from `<game>\nativePC\plugins\CSharp\Loader\` into a folder named `ref` next to `SnsBurstFirst.csproj` (or pass the folder with `-p:SplRefDir=<folder>/`).
3. Run `dotnet build -c Release`. The plugin is written to `bin\Release\net8.0\SnsBurstFirst.dll`.

## License

MIT License, Copyright (c) 2026 LoneWolfYamamoto. See `LICENSE` (`LICENSE.txt` in the zip).

Source: https://github.com/LoneWolfYamamoto/SnsBurstFirst

## 日本語

**片手剣の抜刀時にスリンガーを強化撃ちにする**

片手剣を抜刀すると、スリンガーを自動で強化撃ちに切り替えます。抜刀のたびに手で切り替える必要がなくなります。

### 概要

- 片手剣を抜刀すると、スリンガーを強化撃ちに切り替えます。ふだんは納刀すると通常撃ちに戻るので、抜刀のたびに手で切り替える必要があります。この MOD ではその手間がなくなります。
- 切り替えるのは抜刀 1 回につき 1 回だけです。抜刀中に手で通常撃ちに戻した場合は、納刀するまでそのままにします。
- 対象は自分のハンターの片手剣だけです。ほかの武器やほかのプレイヤーには何もしません。
- ゲームファイルとセーブデータは変更しません。スリンガーの弾を増やすこともありません。

### 使い方

- 導入するだけで動きます。初期状態ではキー操作はありません。
- オン/オフは `Enabled` で切り替えます。ゲームの途中で切り替えたいときは、`ToggleKey` にキーを設定します（主な設定を参照）。キーで切り替えたときは、いま抜刀している分は変わらず、次の抜刀から反映されます。

### 主な設定

- `Enabled`（初期値 `true`）：オン/オフです。`false` にすると何もしません。
- `ToggleKey`（初期値 `""`）：押すたびにオン/オフが切り替わるキーで、状態は設定ファイルに保存されます。SharpPluginLoader のキー名（例 `F6`）で指定し、空か `"None"` ならキーなしです。
- `ShowToggleMessage`（初期値 `true`）：キーで切り替えたとき、画面に `SnS Burst First: ON` または `OFF` と表示します。
- `WriteLog`（初期値 `false`）：動作を SharpPluginLoader のログに書き出します。独自のログファイルは作りません。

全設定は上の英語の Settings の表にあります。

### マルチプレイ

- マルチプレイでも動きます。ほかのプレイヤーへの影響はほとんどありません。手でもできる強化撃ちへの切り替えを抜刀時に 1 回行うだけで、ほかのプレイヤーのハンターは変更せず、MOD が独自に通信することもありません。
- ソロだけにする設定はありません。マルチプレイで使いたくないときは、`ToggleKey` にキーを設定して切るか、`Enabled` を `false` にしてください。

### おすすめの組み合わせ

- SlingerAutoLoad（近くに落ちているスリンガー弾を、拾うモーションなしで自動で込める MOD）：強化撃ちに使う弾を拾いに行く手間が減ります。初期設定では、抜刀中の攻撃や回避の最中にも込めます。
- 同じ作者のほかの片手剣の MOD（SnsQuickGuard、SnsClawInstant、SnsNoMount、SnsLongReach）とも一緒に使えます。初期キーも重なりません。

### クレジット

- SharpPluginLoader（Fexty、MIT License）：https://github.com/Fexty12573/SharpPluginLoader
- Swift SnS (Version 2)（Jipus）：開発に使った片手剣のモーション MOD です。同梱しておらず、必須ではありません。

### 必要なもの

- Monster Hunter: World: Iceborne（PC / Steam）ver. 15.23（build 421810）
- SharpPluginLoader 2.0.0（https://github.com/Fexty12573/SharpPluginLoader）と .NET 8 ランタイム。ほかの版では一部の機能が止まることがあります。

### 導入

- SharpPluginLoader 2.0.0 を先に導入します。
- zip をゲームフォルダ（`MonsterHunterWorld.exe` のある場所）に展開し、`nativePC\plugins\CSharp\SnsBurstFirst\SnsBurstFirst.dll` の位置に置かれるようにします。
- 設定ファイル `nativePC\plugins\CSharp\SnsBurstFirst\SnsBurstFirst.json` は初回起動時に作られます。編集はゲームを閉じてから行ってください。

### 削除

- ゲームを閉じて `nativePC\plugins\CSharp\SnsBurstFirst` フォルダを削除します。

### 注意

- 非公式の MOD です。Capcom および Nexus Mods とは関係ありません。Monster Hunter は株式会社カプコンの商標です。
- ゲームの実行中にメモリ上の値を読み書きします。セーブデータのバックアップを取り、自己責任でお使いください。
- 無保証です。使用によって生じた損害について、作者は責任を負いません。

### ライセンス

- MIT License（Copyright (c) 2026 LoneWolfYamamoto）。ソース：https://github.com/LoneWolfYamamoto/SnsBurstFirst
