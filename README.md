# RunCatDashboard

RunCatDashboard 是以低資源使用為設計目標的 Windows 10／11 x64 桌面 Overlay，
以跑貓動畫搭配 CPU、記憶體與近期 CPU 使用率資訊。V1 使用 .NET 10、WPF 與
Win32 API，不支援 Linux、macOS 或 Windows ARM64。

## 下載與執行

V1 以 ZIP 壓縮檔發布，不提供安裝程式：

1. 下載 `RunCatDashboard-v1-win-x64.zip`。
2. 將 ZIP 完整解壓縮到一般應用程式資料夾。
3. 直接執行 `RunCatDashboard.exe`。

V1 package 是 self-contained。一般使用者不需要安裝 .NET 10 SDK、.NET Desktop
Runtime、Visual Studio，也不需要從原始碼或 `dotnet` 啟動。

V1 ZIP 目前未簽署，Windows 可能顯示「未知的發行者」或 Microsoft Defender
SmartScreen 警告。

第一次執行時會顯示 Dashboard，並在 Windows 系統匣建立 RunCatDashboard 圖示。
設定、日誌與使用者匯入的動畫等檔案型資料會保存在
`%LocalAppData%\RunCatDashboard`，不會寫入解壓縮後的應用程式資料夾。啟用 Windows
登入啟動時，程式會另外維護目前使用者的 HKCU Run registration。

## 基本功能

- 跑貓動畫、CPU 與記憶體即時資訊，以及可選擇的近期 CPU 歷史。
- CatOnly、Compact、Standard、Expanded 四種 Overlay 尺寸，以及可調整的顯示欄位。
- `System`、`Light`、`Dark` 三種主題。
- Interactive／Click-through 互動模式、視窗位置保存與單一執行個體。
- 設定視窗可設定尺寸、欄位、主題、動畫、播放速度、全螢幕政策、快捷鍵與
  Windows 登入啟動。

設定與啟動行為的完整說明見
[`docs/SETTINGS_AND_STARTUP.md`](docs/SETTINGS_AND_STARTUP.md)。

## 系統匣與快捷鍵

RunCatDashboard 隱藏後仍可由系統匣操作。關閉 Dashboard 視窗只會隱藏它；若要結束
程式，請在系統匣選單選擇「退出」。系統匣也可顯示／隱藏 Dashboard、切換互動模式、
開啟設定視窗，以及使用「開啟記錄資料夾」進行問題排查。

預設全域快捷鍵為：

- `Ctrl + Alt + Shift + D`：顯示或隱藏 Dashboard。
- `Ctrl + Alt + Shift + R`：切換 Interactive／Click-through。

兩組快捷鍵都可在設定視窗自訂。部分遊戲或應用程式可能攔截全域快捷鍵，
此時仍可使用系統匣控制。詳細行為見
[`docs/SYSTEM_TRAY_AND_HOTKEYS.md`](docs/SYSTEM_TRAY_AND_HOTKEYS.md)。

## 自訂動畫

V1 支援匯入單列、等寬 frame 的 PNG sprite sheet。匯入後可在設定視窗選取，
選取結果與動畫資料會在重新啟動後保留。V1 不支援 GIF 或其他動畫格式。

使用者匯入的動畫位於 `%LocalAppData%\RunCatDashboard` 下，不屬於應用程式 package。
刪除或更換解壓縮後的應用程式資料夾不會刪除這些動畫。格式與限制見
[`docs/RUN_CAT_ANIMATION.md`](docs/RUN_CAT_ANIMATION.md)。

## 持久狀態、升級與移除

V1 的檔案型持久資料根目錄為：

```text
%LocalAppData%\RunCatDashboard
```

這個目錄包含設定、診斷日誌與使用者動畫資料。啟用 Windows 登入啟動時，程式也會
在目前使用者的 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 維護名稱為
`RunCatDashboard` 的 value；這項 Registry 狀態不在 LocalAppData 內。

解壓縮後的 package 資料夾包含應用程式，以及 self-contained package 隨附的 .NET
runtime／Windows Desktop runtime files，與上述檔案型資料及 HKCU registration 分開。

升級 ZIP package 時：

1. 從系統匣選擇「退出」，明確結束 RunCatDashboard。
2. 刪除舊 package 資料夾，或將它重新命名留作暫時備份。
3. 將新版 ZIP 解壓縮到乾淨的新資料夾。
4. 執行新版的 `RunCatDashboard.exe`。

不要把新版檔案直接覆蓋到舊 package 資料夾，以免留下舊版 runtime 或 assembly。
既有設定與自訂動畫會留在 LocalAppData，不需要複製到新版資料夾。若 Windows 登入
啟動仍啟用，執行新版程式時會將目前使用者的 Run registration reconcile 到新路徑。

完整手動移除時：

1. 若已啟用 Windows 登入啟動，先在設定視窗取消「登入 Windows 時啟動
   RunCatDashboard」，再按「套用」或「儲存」。程式會刪除並確認目前使用者的
   `RunCatDashboard` Run registration。
2. 從系統匣選擇「退出」。
3. 刪除 package 資料夾。
4. 若也要移除設定、日誌與自訂動畫，另行刪除
   `%LocalAppData%\RunCatDashboard`。

## 全螢幕政策與已知限制

設定視窗提供三種僅限本次執行期間的政策：

- `AlwaysOnTop`：保持顯示與置頂。
- `HideOverFullscreenApps`：偵測到同一螢幕的前景全螢幕應用程式時暫時隱藏，為預設值。
- `NeverTopmost`：保持顯示，但不設為置頂。

政策不會持久化，重新啟動後回到 `HideOverFullscreenApps`。V1 不保證能覆蓋 exclusive
fullscreen；遊戲也可能攔截全域快捷鍵。mixed-DPI、多螢幕、負座標、Topmost、焦點、
Explorer recovery 與遊戲情境仍需完成最終 host 驗證。完整政策見
[`docs/OVERLAY_FULLSCREEN_POLICY.md`](docs/OVERLAY_FULLSCREEN_POLICY.md)。

## V1 驗證狀態

Windows Sandbox clean-machine smoke test 已確認 self-contained package 能在沒有 `dotnet`
CLI 或 SDK 的環境直接啟動；設定與自訂 PNG 動畫可跨重新啟動保存；設定、日誌與
自訂動畫檔案都留在 LocalAppData，解壓縮目錄不包含這些檔案型使用者資料。這項
smoke test 不涵蓋 HKCU Run registration。

V1 尚未完成最終發布。剩餘項目包括 host DPI／多螢幕／全螢幕驗證、Explorer／系統匣
生命週期檢查、24 小時 soak／資源驗證，以及最終 Release build、test 與 package 驗證。
發布契約與進度見 [`docs/RELEASE.md`](docs/RELEASE.md)。

## 診斷日誌

日誌保存在 `%LocalAppData%\RunCatDashboard\Logs`，只留在本機，不會寫入應用程式
資料夾或自動上傳。等級、rolling、保留與隱私政策見
[`docs/DIAGNOSTIC_LOGGING.md`](docs/DIAGNOSTIC_LOGGING.md)。

## 開發者資訊

原始碼使用 .NET 10、WPF、C#、MVVM、CommunityToolkit.Mvvm、
Microsoft.Extensions.DependencyInjection、Microsoft.Extensions.Logging、NLog 與 xUnit。

開發、建置與測試流程見 [`docs/DEVELOPMENT.md`](docs/DEVELOPMENT.md)；V1 package 產生
方式見 [`docs/RELEASE.md`](docs/RELEASE.md)。專案開發規則見 [`AGENTS.md`](AGENTS.md)。
