# SteamVR Tracker Data Recorder

Unity 專案，透過 SteamVR 即時錄製 VR 追蹤器的位置與旋轉資料，並輸出為 CSV 檔案。

## 需求環境

- Unity 2019 以上
- SteamVR Plugin（已包含於 `Assets/SteamVR/`）
- SteamVR 硬體（HTC Vive Tracker 或相容裝置）
- Steam 已安裝並開啟 SteamVR

## 專案結構

```
Assets/
├── changer_text.cs        # Tracker 1 錄製腳本（使用 Update，含 SteamVR pose 驗證）
├── Changer_text_2.cs      # Tracker 2 錄製腳本（使用 FixedUpdate，目標 200Hz）
├── Scenes/
│   └── SampleScene.unity  # 主場景
└── SteamVR/               # SteamVR Plugin 套件
```

## 腳本說明

### changer_text.cs（Tracker 1）

掛載於場景中的 GameObject，等待 SteamVR 追蹤器取得有效 pose 後才開始錄製。

| 欄位 | 說明 |
|------|------|
| `dis` | 顯示即時資料的 UI Text 元件 |
| `Tracker` | 掛有 `SteamVR_TrackedObject` 的 GameObject |

**特性：**
- 等待 SteamVR 有效 pose 後才紀錄初始位置
- 每 3 幀紀錄一次（降低 I/O 頻率）
- 每 5 秒輸出一次追蹤狀態 Log

### Changer_text_2.cs（Tracker 2）

使用 `FixedUpdate` 達到更穩定的取樣頻率，目標 200Hz。

| 欄位 | 說明 |
|------|------|
| `dis` | 顯示即時資料的 UI Text 元件 |
| `Tracker` | 追蹤器的 GameObject |

**特性：**
- 關閉 vSync，解除幀率限制
- `Time.fixedDeltaTime` 設定為 1/200 秒
- 不依賴 SteamVR pose 驗證，適合非 SteamVR 追蹤器

## CSV 輸出格式

資料存放於 `Assets/data/`（已加入 .gitignore，不納入版控）。

檔名範例：
- `tracking_data_1_20240714_112030.csv`（Tracker 1）
- `tracking_data_2_20240714_111840.csv`（Tracker 2）

欄位：

| 欄位名稱 | 單位 | 說明 |
|----------|------|------|
| Time | 秒 | 從場景啟動至今的時間 |
| X axis | 公尺 | 相對初始位置的 X 位移 |
| Y axis | 公尺 | 相對初始位置的 Y 位移 |
| Z axis | 公尺 | 相對初始位置的 Z 位移 |
| Quaternion X/Y/Z/W | — | 旋轉四元數 |
| Euler X/Y/Z | 度 | 旋轉歐拉角 |
| Sampling Rate | Hz | 當前取樣頻率 |

## 使用方式

1. 以 Unity 開啟本專案
2. 開啟 `Assets/Scenes/SampleScene.unity`
3. 在 Inspector 中，將 Tracker GameObject 與 UI Text 元件分別指派給腳本的 `Tracker` 和 `dis` 欄位
4. 啟動 SteamVR 並確認追蹤器連線
5. 按下 Play 開始錄製，CSV 將自動儲存至 `Assets/data/`

## 注意事項

- `changer_text.cs` 提供 `ResetInitialPosition()` 方法，可在執行期間重設初始位置（需透過程式呼叫）
- 兩個腳本使用背景執行緒寫入 CSV，避免 I/O 阻塞主執行緒
- 錄製資料（`Assets/data/`）不納入版控，請自行備份
