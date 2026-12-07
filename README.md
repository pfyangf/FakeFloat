# FakeFloat

FakeFloat 是一款 Windows 桌面工具，可以把应用程序窗口、用户框选的屏幕区域，或整台显示器，变成一块始终置顶的实时浮窗。支持同时打开多个浮窗，每个浮窗都可以移动、缩放，并单独调节透明度和帧率。

浮窗是**只看不操作**的：画面来自本机实时捕获，点击或滚动浮窗不会把输入传回源窗口。捕获始终留在本地，不会录像存档，也不会上传画面。

## 和 iFloat 的关系

[iFloat](https://ifloat.app/) 是 macOS 上的原生画中画 / 桌面浮窗工具，没有官方 Windows 版。FakeFloat 是在 Windows 上按同一类需求做的独立实现：

- 不是 iFloat 的移植、附属产品或官方版本
- 不使用 iFloat 的商标、界面资源或任何专有源码（iFloat 并未开源）
- 功能对标的是「窗口 / 区域 / 显示器实时浮窗、多浮窗、透明度与帧率、只读观看、本地捕获」
- **不会**复刻 macOS Space 绑定。Windows 上无法做到「把浮窗绑到某个虚拟桌面，切走之后源窗口仍继续按原样渲染」

## 功能

- 从应用程序窗口、拖选矩形区域，或整台显示器创建实时浮窗
- 同时存在多个浮窗
- 每个浮窗可拖动、缩放，并调节透明度（20%–100%）和帧率（1 / 5 / 15 / 30 / 60 帧/秒）
- 浮窗始终置顶；点击、滚动不会操作源应用
- 主面板和浮窗使用简体中文界面
- 关闭主面板后，已打开的浮窗会继续保留，可从系统托盘重新打开主面板

## 运行环境

- Windows 10 版本 2004（内部版本 19041）或更高版本，以及 Windows 11
- 64 位 x64 系统
- 一台可用的 GPU（硬件加速不可用时会尝试 WARP 软件渲染，性能会下降）

ARM64 不是当前的一等目标。

## 下载和安装

推荐直接使用安装包（自包含 .NET 运行时，一般不需要管理员权限）：

1. 打开 [Releases](https://github.com/pfyangf/FakeFloat/releases) 页面，下载最新的 `FakeFloat-Setup-*.exe`
2. 双击运行安装向导
3. 默认安装到当前用户目录：`%LOCALAPPDATA%\Programs\FakeFloat`
4. 安装完成后可从开始菜单启动；安装时也可勾选创建桌面快捷方式
5. 卸载：在 Windows「已安装的应用」里找到 FakeFloat，或使用开始菜单中的卸载项

当前安装包**未做代码签名**。Windows SmartScreen 或浏览器可能提示「未知发布者」——只要确认文件来自上述 GitHub Release，即可选择「仍要运行 / 保留」。

若你装过 1.0.0 且安装程序在「正在创建快捷方式」时崩溃：先在「已安装的应用」里卸载残留的 FakeFloat（如有），再删除 `%AppData%\Microsoft\Windows\Start Menu\Programs\FakeFloat` 文件夹（如存在），然后安装新版本。1.0.1 起开始菜单快捷方式改为进程外创建，并会清理上述旧目录。

若 Release 尚不可用，也可到仓库的 [Actions](https://github.com/pfyangf/FakeFloat/actions/workflows/release.yml) 里下载同一次构建产出的 Artifact（需登录 GitHub）。

## 如何构建和运行

请在 **Windows 10 / 11 x64** 上构建。本仓库可以在其他系统上阅读源码，但无法在 Linux 或 macOS 上编译、运行这个原生 WPF 应用。

### 需要安装的工具

任选其一即可：

1. **Visual Studio 2022**（推荐）
   - 安装工作负载「**.NET 桌面开发**」
   - 确保安装了 **.NET 8 SDK**，以及 Windows 10 SDK 10.0.19041 或更新版本
2. 或只安装 [**.NET 8 SDK**](https://dotnet.microsoft.com/download/dotnet/8.0)，并配备相应的 Windows 10 SDK

### 用 Visual Studio 打开

1. 克隆仓库并打开 `FakeFloat.sln`
2. 选择 `Release | Any CPU` 或 `Release | x64`
3. 生成并运行（F5 或 Ctrl+F5）

### 用命令行构建

```powershell
git clone https://github.com/pfyangf/FakeFloat.git
cd FakeFloat
dotnet restore FakeFloat.sln
dotnet build FakeFloat.sln -c Release
dotnet run --project src\FakeFloat\FakeFloat.csproj -c Release
```

生成结果位于 `src\FakeFloat\bin\Release\net8.0-windows10.0.19041.0\`。

### 发布自包含目录（无需目标机安装 .NET）

```powershell
dotnet publish src\FakeFloat\FakeFloat.csproj -c Release -r win-x64 --self-contained true -o .\publish\win-x64
```

然后运行 `publish\win-x64\FakeFloat.exe`。

### 在 Windows 上本地构建安装包

需要额外安装 [Inno Setup 6](https://jrsoftware.org/isinfo.php)（也可用 Chocolatey：`choco install innosetup -y`）。

```powershell
# 默认生成 installer\Output\FakeFloat-Setup-1.0.1.exe
.\scripts\build-installer.ps1

# 或指定版本号
.\scripts\build-installer.ps1 -Version 1.0.2
```

脚本会先做 self-contained `win-x64` 发布，再用 `installer\FakeFloat.iss` 生成安装程序（开始菜单快捷方式、可选桌面快捷方式、卸载支持；默认安装到当前用户目录）。

仓库包含 `.github/workflows/release.yml`：在具备 `workflow` 权限的环境下推送到 `main`，或手动运行 **Build installer and release** 后，GitHub Actions 会在 `windows-latest` 上自动构建，并把安装包挂到对应的 [GitHub Release](https://github.com/pfyangf/FakeFloat/releases)（例如 `v1.0.1`）。

也可直接从本仓库的 [Releases](https://github.com/pfyangf/FakeFloat/releases) 下载已经打好的 `FakeFloat-Setup-*.exe`。
若要启用自动构建：把 `installer/github-actions-release.yml` 复制为 `.github/workflows/release.yml` 并推送（需要 GitHub token 具备 `workflow` 权限），或在 GitHub 网页上新建同名 workflow。


## 使用说明

1. 启动后会出现主面板。左侧选择来源类型：
   - **窗口**：在列表中点选一个可见的应用程序窗口，必要时点「刷新」
   - **区域**：点「拖选屏幕区域」，按住鼠标画出矩形，松开即确认（Esc 取消）
   - **显示器**：选择要完整浮起的一块屏幕
2. 先设好默认透明度和帧率，再点「开始浮窗」
3. 浮窗会显示在最上层。把鼠标移上去可以调节帧率、透明度，或关闭该浮窗
4. 右侧列表也可以管理已经打开的浮窗
5. 关闭主面板不会退出程序；从托盘图标打开「打开主面板」，或选择「退出」结束全部浮窗

## 已知限制

- **最小化窗口**通常无法捕获。窗口被其他窗口挡住时，`Windows.Graphics.Capture` 多数情况下仍能出画，但不保证所有应用都如此
- **以管理员权限运行的窗口**，在 FakeFloat 未提权时可能无法捕获（UIPI 限制）
- **全屏独占游戏**、受 **DRM / 受保护内容** 限制的画面（例如部分视频播放器、某些商店应用）可能出现黑屏或无法创建捕获
- 部分 Windows 10 系统会在被捕获窗口周围显示系统自带的黄色边框。Windows 11 上 FakeFloat 会尝试关闭该边框，但未打包的普通 Win32 应用不一定被允许隐藏它
- 区域选区如果跨越多台显示器，只会捕获与选区**交集最大的那一台**显示器上的部分
- 不会绑定到 Windows 虚拟桌面 / 与 iFloat 的 Space 行为对等
- 系统托盘、任务栏等特殊系统窗口不会出现在窗口列表中
- ARM64 未作为正式支持的发布目标
- 本项目在 Linux 开发环境中完成源码编写，**尚未在 Windows 上实际编译或运行验证**。若构建或捕获在你的机器上失败，请根据报错信息排查 SDK / 运行时，或提交 issue

## 技术说明

FakeFloat 是 .NET 8 的 WPF 桌面应用，使用 `Windows.Graphics.Capture` 捕获窗口和显示器（Windows 10 2004 起可用），再用 Direct3D 11 将帧拷到 CPU 并显示在置顶窗口中。主面板、浮窗和区域选择框会通过 `SetWindowDisplayAffinity` 把自己排除在捕获之外，避免「镜中镜」回馈。

## 仓库结构

```
FakeFloat.sln
src/FakeFloat/                 WPF 应用项目
  App.xaml                     应用入口、托盘、样式
  MainWindow.xaml              简体中文主面板
  Capture/                     图形捕获与帧拷贝
  Windows/                     浮窗与区域选择
  Services/FloaterManager.cs   多浮窗管理
installer/FakeFloat.iss        Inno Setup 安装脚本
installer/ChineseSimplified.isl 安装向导简体中文语言包
installer/github-actions-release.yml  CI workflow 模板（复制到 .github/workflows/release.yml）
scripts/build-installer.ps1    本机一键发布并打包
```
