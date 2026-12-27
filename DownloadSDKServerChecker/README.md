# DownloadSDKServer 检测器

一个小工具：持续检测迅雷的 `DownloadSDKServer.exe` 是否在运行。它在运行时，点击红色按钮即可结束它的所有进程；不在运行时，结束按钮会自动变灰。

![正在运行时的界面](preview-running.png)

## 使用方法

1. 双击 `DownloadSDKServerChecker.exe`。
2. 首次打开会弹出 Windows 的用户账户控制（UAC）提示，点“是”。结束其他进程需要管理员权限。
3. 程序每 1 秒自动检测一次：
   - 绿色“未在运行”：没有发现 `DownloadSDKServer` 进程，结束按钮不可用。
   - 红色“正在运行”：显示进程数量和 PID，点击 **结束 DownloadSDKServer 进程**。
4. 结束成功后会显示“已结束 N 个 DownloadSDKServer 进程。”，随后继续自动检测。
5. 也可以点“立即刷新”手动刷新状态。

![结束成功后的界面](preview-ended.png)

## 说明

- 只结束名为 `DownloadSDKServer` 的进程，不会结束迅雷主程序或其他进程。
- 如果迅雷仍在运行，它可能会再次拉起 `DownloadSDKServer`。这时再次点击“结束”即可，或者先从迅雷退出。
- 如果结束失败，程序会弹出失败原因（通常是权限不足或第三方保护）。
- 程序关闭后不会重新启动该进程；程序本身不联网、不写注册表、不设置开机启动。
- 适用于 Windows 10 / 11（使用系统自带的 .NET Framework 4.x）。

## 文件

- `DownloadSDKServerChecker.exe` — 可直接运行的程序（启动时请求管理员权限）。
- `MainForm.cs` — 完整源代码。
- `app.manifest` — 程序清单（管理员权限、DPI 等）。
- `app.ico` — 图标。
- `build.ps1` — 重新编译用脚本。
- `preview-running.png` / `preview-ended.png` — 界面预览。

## 重新编译

在 PowerShell 中进入本文件夹后运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## 测试记录

在 Windows 11 上用同名模拟进程测试：启动 2 个名为 `DownloadSDKServer` 的进程后，程序自动显示“正在运行”和两个 PID，结束按钮变为可点击；点击后两个进程都被结束，界面显示“已结束 2 个 DownloadSDKServer 进程。”并回到“未在运行”。测试时真实的迅雷下载内核没有在运行，因此没有对真实的 `DownloadSDKServer.exe` 执行结束操作。
