# WoW Locale Switcher · 魔兽世界国服语言切换器

在 Windows 上分别选择魔兽世界的界面文字和游戏语音。支持 12 种语言，可用「中字英配」等四组预设快速切换，也可为自定义组合创建桌面快捷方式。

[下载最新版](https://github.com/Arcaneology/WoWLocaleSwitcher/releases/latest) · [MIT 许可证](LICENSE)

![暗夜主题主界面，选择简体中文界面和美式英语语音](docs/preview.png)

## 快速开始

1. 下载 `WoWLocaleSwitcher.exe`，启动并登录国服战网。先退出需要切换语言的游戏客户端。
2. 打开工具，核对客户端版本和安装路径。未识别时点击「浏览目录」。若显示非国服分支，请先检查战网区域。
3. 选择预设或分别选择文字与语音，点击「启动游戏」。首次使用新语音时，可能需要进入角色选择界面后退出，等待战网下载完成，再刷新并启动。

工具会更新当前用户的战网语言注册表项和目标客户端的 `WTF\Config.wtf`，并尝试备份配置。建议先自行备份重要设置。实际语音支持取决于游戏版本，部分英文界面可能回退到英文语音。

## 命令行

```bat
WoWLocaleSwitcher.exe --uid wow --text zhCN --audio enUS
WoWLocaleSwitcher.exe --uid wowf --locale koKR
```

- `--uid` 指定客户端，例如正式服 `wow` 或无限服 `wowf`。同一版本有多个安装时可用 `--root` 指定游戏根目录。
- `--text` 和 `--audio` 分别设置文字与语音，`--locale` 同时设置两者。
- `--voice` 或 `--novoice` 控制是否确保开启对话和表情语音。
- 命令行模式可能关闭正在运行的客户端。使用 `--nostop` 可跳过关闭步骤。未匹配到指定客户端时可能回退到其他安装，首次使用建议先在图形界面核对。

## 构建

在安装了 .NET Framework 4.x 编译器的 Windows 环境中，从仓库根目录运行

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
Get-FileHash .\WoWLocaleSwitcher.exe -Algorithm SHA256
```

源码位于 `src/`，界面预览位于 `docs/`。构建脚本生成图标和单文件程序。下载发布版时，可将文件哈希与同一版本的 `SHA256SUMS.txt` 核对。

本项目为独立第三方工具，与暴雪娱乐及网易无关联。程序未签名，按 MIT 许可证原样提供。
