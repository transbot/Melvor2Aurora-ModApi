![Melvor2Aurora · Mod API / 社区插件管理器](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/cover.png)

# Melvor2Aurora-ModApi

**05 / Mod API · 社区插件管理器 · v0.1.0**

[English](#english) · [简体中文](#简体中文) · [Screenshots / 游戏截图](#screenshots--游戏截图) · [Downloads / 下载](https://github.com/transbot/Melvor2Aurora-ModApi/releases/latest) · [Source / 源码](https://github.com/transbot/Melvor2Aurora-ModApi) · [Issues / 反馈](https://github.com/transbot/Melvor2Aurora-ModApi/issues)

## English

An optional community mod host for Melvor Idle 2. Open **F5** after loading a character to review a mod, change a shortcut or turn a mod off. The example shows used, free and total bank slots. It only needs read access to the bank.

**Tested on** Windows x64 · Game 0.11.9-alpha.7 · Host 0.1.0 · SDK 1.0.0-preview.1

## Screenshots · 游戏截图

| F5 · English | F5 · 简体中文 |
| :---: | :---: |
| [![English](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/en_GB.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/en_GB.png) | [![简体中文](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/zh_CN.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/zh_CN.png) |

| Install / 安装确认 · English | Install / 安装确认 · 简体中文 |
| :---: | :---: |
| [![English](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/review-en_GB.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/review-en_GB.png) | [![简体中文](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/review-zh_CN.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/review-zh_CN.png) |

| F2 · English | F2 · 简体中文 |
| :---: | :---: |
| [![English](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/bank-en_GB.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/bank-en_GB.png) | [![简体中文](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/bank-zh_CN.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/bank-zh_CN.png) |

<details>
<summary>More languages · 更多语言</summary>

| 日本語 | 한국어 |
| :---: | :---: |
| [![日本語](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/ja_JP.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/ja_JP.png) | [![한국어](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/ko_KR.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/ko_KR.png) |

| Deutsch | Français |
| :---: | :---: |
| [![Deutsch](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/de_DE.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/de_DE.png) | [![Français](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/fr_FR.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/fr_FR.png) |

| 繁體中文 | Português (Brasil) |
| :---: | :---: |
| [![繁體中文](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/zh_TW.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/zh_TW.png) | [![Português (Brasil)](https://github.com/transbot/Melvor2Aurora-ModApi/raw/main/media/screenshots/pt_BR.png)](https://github.com/transbot/Melvor2Aurora-ModApi/blob/main/media/screenshots/pt_BR.png) |

</details>

## Players

Download the Windows package below. To try the example, also download [demo.bankspace.auroramod](https://github.com/transbot/Melvor2Aurora-ModApi/releases/download/v0.1.0/demo.bankspace.auroramod). The SDK and NuGet package are for authors. Other Aurora mods work independently.

1. Back up your saves and exit the game. Extract the entire [`Melvor2Aurora-ModApi-0.1.0-win64.zip`](https://github.com/transbot/Melvor2Aurora-ModApi/releases/download/v0.1.0/Melvor2Aurora-ModApi-0.1.0-win64.zip) outside the game folder. Keep the extracted folder for removal.
2. Double-click `install.cmd`. The installer looks for Steam installations automatically. For one match, check the path and press Enter. For several, enter the number of the edition you play, or M to enter a path manually. If detection fails, use Steam → Manage → Browse local files and select the folder containing `Melvor2.exe`.
3. Start the game normally. Load a character, then press **F5**. This creates `mods/AuroraModApi/inbox` under the game folder. There is no floating button.
4. Put a trusted `.auroramod` there without unpacking it. Reopen F5, choose **Review**, and check the author’s source, ID, version, permissions and SHA-256 against information you obtained independently. **Back** cancels. Choose **Install** to approve these exact bytes, then restart the game.
5. Use **Open** or the assigned shortcut. For the example, press **F2**. Select **No shortcut** to use the menu alone. F5 opens or closes the menu. Esc closes it. A shortcut conflict leaves the affected action available through the menu. F6–F9 remain available to existing Aurora modules.

**Trust matters.** Mods run in the game process with your user privileges. The permission list describes host services. It cannot restrict arbitrary .NET code. A hash checks a file’s identity. The source link is supplied by the author. Neither proves a mod is safe. Inspect the code and use trusted builds. The host does not fetch mods or execute loose DLLs.

## Collections and removal

- To install a collection, put its `.auroraset` file and all matching archives together in the inbox. Review each module, select the ones you want and apply. The selection replaces the previous membership of that collection. Removing a collection leaves separately installed modules and other collections intact.
- Each ID has one active version. A newer approved version replaces the shared copy for every installation. A different source or older version is refused. Check **Details** before applying updates. Keep the original archives separately for recovery.
- **Disable** stops callbacks immediately. Enabling again takes effect after restart. **Uninstall** removes the selected registration. Settings and per-character data remain. Remove unwanted files from the inbox to hide their offers.
- To remove the host, close the game and run `uninstall.cmd` from the extracted player folder. Other Aurora modules keep their shared startup files. The library and inbox are retained. Previously enabled community mods can run again after reinstalling the host.
- If a mod prevents startup, close the game and move `mods/AuroraModApi/library.json` to a safe location **outside** the game directory. Start with an empty library and add trusted mods individually. Back up the file before restoring it. Shortcuts and mod settings live in the game’s user data directory under `mods/aurora_modapi`. The host writes no settings into character saves.

## Authors · first window

Use the **SDK** ZIP with PowerShell 7.2+ and a .NET 10 SDK or a newer SDK with .NET 10 targeting packs and runtime. No game installation or game assembly is required to build the sample.

1. Extract the SDK into an empty folder. Run `pwsh -NoProfile -File ./build-sample.ps1` there. The result is `demo.bankspace.auroramod`. Its example.org URL is a placeholder. Only use this example from a build you trust.
2. Inspect `sample/BankSpace.cs`. The entry point is one public, top-level, non-generic class with a public parameterless constructor implementing `IMod` directly. Register from `Load` and release your handles in `Dispose`. Use plain text for a panel and a callback for a command.
3. For your own project, target `net10.0`. Reference only `lib/Aurora.ModApi.dll` with `Private="false"` and standard .NET libraries. Alternatively use the local `Aurora.ModApi` NuGet package. Keep the SDK assembly out of the mod. Use your own publisher ID, HTTPS source URL and license. The assembly name must match the ID.

```powershell
dotnet build ./MyMod.csproj -c Release
dotnet ./lib/Aurora.Pack.dll 0.11.9-alpha.7 ./manifest.json ./bin/Release/net10.0/author.mymod.dll ./words.tsv ./author.mymod.auroramod
```

Use a fresh output path for changed bytes. The packer emits a SHA-256 and refuses to overwrite a different archive. Share a verified digest through a trusted channel.

## Contract and lifecycle

| Service | Behaviour |
| --- | --- |
| `Panel`, `Command` | Up to 32 items per mod. Register stable keys. F1–F4, F10 or none. A panel returns plain text up to 8,192 characters. |
| `OnCharacter` | The store is scoped to the current character and expires on exit or switch. A new binding waits for an active save ID. |
| `OnFrame`, `State` | Delta in seconds. Normal callbacks stop while paused, offline and outside a character. |
| `OnProgress` | Requires `offline.read`. Read-only fraction for the current segment. May be null or restart at each segment. Never award items or time from it. |
| `Bank` | Requires `bank.read`. An immutable slot count, or null while unavailable. |
| `Settings`, character store | Require `storage`. Use versioned keys. Set a value to null to remove it. 16,384 characters per value, 256 KiB per file. Writes are suspended during offline processing and pause. |
| `Post` | Queue work for the game thread. Dispose to cancel. Pending work expires across characters. Maximum 512 pending, 64 per running frame. |
| `Text`, `Number`, `Locale`, `Log` | Read the current language at display time. Log a short event code and non-sensitive detail. |

Use host services on the game thread except for `Post`. Registrations return disposable handles. A managed exception in a host callback stops that mod for this session. The host cannot contain a hung thread, native crash or unrestricted code. Restart after updates. Preview APIs may change before v1 is frozen. The contract assembly identity is 1.0.0.0.

## File formats

- Follow `sample/manifest.json` exactly. ID and capability names have two lower-case segments separated by a dot. Each segment starts with an ASCII letter and uses at most 48 letters, digits, underscores or hyphens. Avoid device names. The publisher name `aurora` is reserved. Use `major.minor.patch`, `minApi` of `1.0`, and the exact game build. An HTTPS source must have no credentials, query or fragment. Request only the permissions you use.
- `provides` claims exclusive capability IDs. `conflicts` lists excluded module or capability IDs. Both lists are checked in either installation order. Duplicate IDs and conflicting capabilities cannot share a registration.
- Supply UTF-8 `words.tsv` with the first column `key`, an `en_GB` fallback and a non-empty `title`. Keep positional placeholders such as `{0}` identical across languages. Use the same key rules as for an ID segment. The example includes 13 locales.
- The ZIP-format `.auroramod` contains exactly `manifest.json`, `words.tsv` and `plugin.dll`. The limits are 16 KiB, 256 KiB and 4 MiB respectively. The archive may be at most 5 MiB.
- A collection is UTF-8 JSON. For example, name the file `collection.starter.auroraset` and use `{"id":"collection.starter","modules":[{"id":"demo.bankspace","sha256":"REPLACE_WITH_64_HEX_DIGITS"}]}`. Each archive is named after its ID, such as `demo.bankspace.auroramod`. A collection supports 1–32 modules, up to 32 MiB together. All listed files are checked before confirmation.

## Building from the source tree

Run `pwsh -File ./build.ps1 -SdkOnly` to test the contract and create the SDK and local NuGet package. For the Windows player host, use `pwsh -File ./build.ps1 -ManagedDir "<managed directory>"` with the directory containing your local game assemblies. Run `python tests/check.py --sdk-only` or `python tests/check.py` after the corresponding build. Build outputs go to `artifacts`. Game files are excluded.

MIT license. Independent community project. No affiliation with the game developer.

## 简体中文

这是《梅尔沃放置 2》的可选社区插件管理器。进入角色后按 **F5**，即可查看待安装插件、调整快捷键或停用插件。随 SDK 提供的示例会显示仓库总格数、已用格数和空位，只需读取仓库容量。

**测试环境** · Windows 64 位 · 游戏 0.11.9-alpha.7 · 管理器 0.1.0 · SDK 1.0.0-preview.1

## 玩家安装

普通玩家只需下载下方 Windows 安装包。体验仓库示例可另下载 [demo.bankspace.auroramod](https://github.com/transbot/Melvor2Aurora-ModApi/releases/download/v0.1.0/demo.bankspace.auroramod)。SDK 和 NuGet 包供作者使用。其他 Aurora 插件可以独立运行。

1. 备份存档，完全退出游戏。把 [`Melvor2Aurora-ModApi-0.1.0-win64.zip`](https://github.com/transbot/Melvor2Aurora-ModApi/releases/download/v0.1.0/Melvor2Aurora-ModApi-0.1.0-win64.zip)完整解压到游戏目录外。请保留解压后的文件夹，以便卸载。
2. 双击 `install.cmd`。安装程序会自动查找 Steam 游戏目录。只找到一个版本时核对路径后按回车。找到多个版本时输入平常使用的版本编号，或按 M 手动输入路径。只有自动查找失败时，才需要在 Steam 库里右键点击游戏，选择“管理 → 浏览本地文件”，找到包含 `Melvor2.exe` 的文件夹。
3. 照常启动游戏。加载角色后按 **F5**。管理器会自动创建游戏目录下的 `mods/AuroraModApi/inbox` 文件夹。界面没有浮动按钮。
4. 将可信的 `.auroramod` 文件放入上述文件夹，无需解压。重新打开 F5，点“查看并安装”。请用独立获取的信息核对来源、标识、版本、权限和 SHA-256。点“返回”可取消。点“确认安装”只会登记本次核对过的文件。重启游戏后插件才会运行。
5. 点“打开”或使用快捷键。示例的默认键为 **F2**。选择“不设快捷键”后，可随时从 F5 菜单打开。F5 也可以关闭菜单，Esc 可以关闭当前窗口。若有快捷键冲突，受影响的操作仍可从菜单使用。F6 至 F9 留给现有 Aurora 模块。

**只安装你信任的插件。** 插件在游戏进程中运行，拥有当前用户的权限。列表中的权限用于控制管理器提供的接口，无法限制任意 .NET 代码。来源链接由作者填写，摘要用于比对文件，两者都不能证明插件安全。建议查看源码并使用可信来源提供的构建。管理器不会联网下载插件，也不会执行收件目录里单独放置的 DLL。

## 集成包与卸载

- 把 `.auroraset` 清单和配套的全部插件包放在同一个收件目录中。逐项核对后勾选需要的插件并应用。本次选择会替换该集成包原来的选择。卸载集成包时，单独安装或其他集成包仍在使用的插件会保留。
- 同一插件只运行一个版本。确认升级后，所有引用它的安装项共用新版本。管理器会拒绝来源变更和降级。更新前可从“详情”核对来源和文件摘要，建议另存一份原始安装包。
- “停用”会立即停止插件回调，重新启用需重启游戏。“卸载”会移除安装登记，保留设置和角色数据。把不再需要的安装包移出收件目录，即可隐藏待安装项。
- 若要卸载管理器，完全退出游戏，在原解压目录双击 `uninstall.cmd`。其他 Aurora 模块仍可使用共享的启动组件。插件登记文件和收件目录会保留，重装管理器后，原来启用的插件可能再次运行。
- 如果某个插件导致游戏无法启动，请退出游戏，将 `mods/AuroraModApi/library.json` 移至游戏目录外妥善保管。用空白插件列表启动后，再逐个装回可信插件。恢复登记文件前请先备份。快捷键和插件设置位于游戏用户数据目录的 `mods/aurora_modapi` 下。管理器不会把设置写进角色存档。

## 作者入门

解压 **SDK**。需要 PowerShell 7.2 或更高版本、.NET 10 SDK，或装有 .NET 10 目标包和运行时的更新版 SDK。编译示例无需安装游戏，也不需要游戏程序集。

1. 将 SDK 解压到空目录，在该目录运行 `pwsh -NoProfile -File ./build-sample.ps1`，生成 `demo.bankspace.auroramod`。示例里的 example.org 是演示地址，请只使用自己信任的示例构建。
2. 打开 `sample/BankSpace.cs`。提供一个公开的顶层非泛型类，直接实现 `IMod`，并提供公开无参构造函数。在 `Load` 中注册功能，在 `Dispose` 中释放句柄。窗口返回纯文本，命令执行回调。
3. 自建项目以 `net10.0` 为目标，引用 `lib/Aurora.ModApi.dll`，设置 `Private="false"`，其他依赖限于 .NET 标准库。也可以从本地 NuGet 源引用 `Aurora.ModApi`。不要把 SDK 程序集打进插件。为作品填写自己的作者标识、HTTPS 来源地址和许可证，程序集名须与插件标识一致。

```powershell
dotnet build ./MyMod.csproj -c Release
dotnet ./lib/Aurora.Pack.dll 0.11.9-alpha.7 ./manifest.json ./bin/Release/net10.0/author.mymod.dll ./words.tsv ./author.mymod.auroramod
```

若修改过内容，请另选输出文件名。打包器会输出 SHA-256，拒绝覆盖内容不同的安装包。请通过可信渠道向玩家提供核对过的摘要。

## 接口与生命周期

| 接口 | 用法 |
| --- | --- |
| `Panel`、`Command` | 每个插件最多注册 32 项。使用稳定的标识，可绑定 F1 至 F4、F10 或不绑定。窗口最多显示 8,192 个字符的纯文本。 |
| `OnCharacter` | 角色存储在切档或退出后失效。只有当前存档标识就绪后才会绑定。 |
| `OnFrame`、`State` | 帧间隔以秒为单位。暂停、离线结算或未进入角色时，不调用普通帧回调。 |
| `OnProgress` | 需要 `offline.read`。进度仅供查看，表示当前分段的进度，可能为空或在下一段重新计数。切勿据此发放物品或补偿时间。 |
| `Bank` | 需要 `bank.read`。返回仓库格数的只读快照，暂不可用时返回空值。 |
| `Settings`、角色存储 | 需要 `storage`。建议为不同格式使用不同的键。写入空值可删除该项。单个值最多 16,384 个字符，单文件最大 256 KiB。暂停和离线结算期间禁止写入。 |
| `Post` | 将工作排入游戏主线程，释放返回的句柄可取消。切换角色后，旧角色排队的工作失效。最多等待 512 项，每帧最多处理 64 项。 |
| `Text`、`Number`、`Locale`、`Log` | 在显示内容时读取当前语言。日志使用简短的事件标识，避免记录敏感信息。 |

除了 `Post`，其他接口均应在游戏主线程使用。注册后会返回可释放的句柄。托管回调抛出异常时，管理器会在本次运行中停止出错插件。管理器无法隔离线程卡死、原生崩溃或任意代码。更新后请重启游戏。接口仍处于预览期，正式定版前可能调整。本次契约程序集标识为 1.0.0.0。

## 文件格式

- 以 `sample/manifest.json` 为准。插件和能力标识均为小写两段式，中间用点分隔。每段以英文字母开头，最多 48 个字符，可用英文小写字母、数字、下划线或连字符。避开系统设备名。作者名 `aurora` 为保留名称。版本使用三段数字，`minApi` 填 `1.0`，游戏版本须精确匹配。HTTPS 来源链接不能带账号、查询参数或片段。只申请实际使用的权限。
- `provides` 声明独占能力，`conflicts` 列出不兼容的插件或能力。安装顺序不会改变检查结果。重复的标识和相冲突的能力不能同时登记。
- `words.tsv` 使用 UTF-8 编码，以 `key` 为首列，至少提供 `en_GB` 兜底译文和非空的 `title`。各语言的 `{0}` 等占位符要一一对应。键名与插件标识单段的命名规则相同。示例提供 13 种语言。
- `.auroramod` 使用 ZIP 格式，只能包含 `manifest.json`、`words.tsv` 和 `plugin.dll`，依次最大为 16 KiB、256 KiB 和 4 MiB。压缩包最大为 5 MiB。
- 集成包清单使用 UTF-8 JSON。例如，文件名为 `collection.starter.auroraset`，内容为 `{"id":"collection.starter","modules":[{"id":"demo.bankspace","sha256":"请替换为64位十六进制摘要"}]}`。每个安装包按标识命名，例如 `demo.bankspace.auroramod`。一份清单支持 1 至 32 个插件，总计不超过 32 MiB，确认前会核对清单中的所有文件。

## 从源码构建

运行 `pwsh -File ./build.ps1 -SdkOnly` 测试接口并生成 SDK 和本地 NuGet 包。在 Windows 上构建管理器时，运行 `pwsh -File ./build.ps1 -ManagedDir "<游戏程序集所在目录>"`。两种构建分别使用 `python tests/check.py --sdk-only` 或 `python tests/check.py` 校验。产物位于 `artifacts` 目录，不含游戏文件。

采用 MIT 许可证。独立社区项目，与游戏开发商无隶属关系。
