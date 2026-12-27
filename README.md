# 云栈 · YunZhan

Windows 桌面网盘客户端，使用 WPF 和本地 OpenList 管理百度网盘与夸克网盘。

**[下载 Windows x64 安装包](https://github.com/Tinigam/YunZhan/releases/latest/download/YunZhan-1.2.2-x64.msi)** · [版本记录](https://github.com/Tinigam/YunZhan/releases) · [浏览器扩展说明](docs/分享下载说明.txt)

![概览页，使用模拟数据](docs/dashboard.png)

## 更新

从 1.2.2 起，客户端每天检查 GitHub 正式版，可在「设置 → 关于云栈」关闭自动检查或立即检查。首次从旧版升级请退出托盘，再运行新版 MSI。请保留原安装目录，以便沿用网盘数据。

## 使用

1. 在 Windows 10/11 x64 上运行 MSI，选择可写的安装目录。需要 .NET Framework 4.8 和 Microsoft Edge WebView2 Runtime。安装包未签名。
2. 打开「网盘」，选择百度或夸克。百度使用在线授权服务，夸克扫码连接为只读，网页登录支持管理文件。
3. 在「文件」中选择文件或文件夹下载。在「传输」里拖动任务调整顺序，或点击「立即下载」切换任务。

<img src="docs/tray.png" alt="托盘传输面板，模拟数据" width="286" align="right">

## 功能

- 文件管理、文件夹下载、断点续传和单连接下载队列
- 实时速度曲线，托盘暂停与继续
- 支持分享链接、提取码和可选的 Edge / Chrome 扩展
- 深色与浅色模式、主题色、Windows Hello 和 PIN

分享页是否能直接下载取决于网盘规则，部分文件需要先转存。[Edge 商店安装云栈扩展](https://microsoftedge.microsoft.com/addons/detail/deaifjgmpgalheeooabeolfolikahmfc)，无需开发者模式。若已手动加载旧版，请先移除旧版。

## 隐私与安全

OpenList 默认仅监听本机 127.0.0.1:5244。百度授权使用 api.oplist.org，夸克网页登录会将本次授权凭据保存到本机 OpenList。请勿公开安装后的 Local/data 目录、个人缓存、日志或登录凭据。

关闭身份验证后，当前 Windows 用户可直接访问已连接的网盘。卸载会保留用户数据。

<br clear="right">

## 从源码构建

在安装了 .NET Framework 4.8 和 Windows SDK 元数据的 Windows x64 电脑上，从项目根目录运行 PowerShell。

~~~powershell
.\build.ps1
~~~

构建脚本会将依赖放入 .deps，生成 dist/Local/云栈.exe 和 dist/YunZhan-1.2.2-x64.msi。也可使用 -AppOnly 仅构建便携版。源代码位于 src，浏览器扩展位于 extension，WiX 安装配置位于 installer。

## 第三方组件

- [OpenList v4.2.10](https://github.com/OpenListTeam/OpenList/tree/v4.2.10) 为独立进程，[AGPL-3.0 许可](installer/OpenList-LICENSE.txt) · [对应源码](https://github.com/OpenListTeam/OpenList/archive/refs/tags/v4.2.10.tar.gz)
- [Microsoft WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.2903.40)，许可与声明随安装包提供
- [WiX Toolset](https://www.nuget.org/packages/WiX/3.14.1) 用于构建安装包

本项目为第三方客户端。百度、夸克及相关标识归各自权利人所有。

## 许可与隐私

云栈自有代码（含扩展和构建脚本）采用 [GPL-3.0-only](LICENSE)。允许商业分发，分发受许可覆盖的衍生作品时须遵守 GPL 的源码提供和相同许可要求。第三方组件与标识保留各自的权利和许可。

[用户协议、隐私说明与风险提示](docs/用户协议与隐私说明.txt)
