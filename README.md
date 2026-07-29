# 动态复利计算器（Android）

这是原生 Android 版本，使用 C#、.NET 10、.NET MAUI Android 与 MVVM 开发，不包含 HTML、JavaScript、WebView 或浏览器内核。最低支持 Android 7.0（API 24），发布 APK 包含 `arm64-v8a` 真机和 `x86_64` 模拟器运行库。

## 已实现

- 按真实日期逐日模拟，金额运算全程使用 `decimal`
- 每日、每周、每月、每年、每 N 天、固定倍数、固定金额七种规则
- 多阶段利率、单次存取、周期投入、暂停收益、手动盈亏、覆盖余额、手续费和税费
- 闰年、月末、跨年及十年以上周期计算
- 初始本金、最终余额、收益率、投入/取出、最大盈亏、最大回撤等统计
- 四种原生绘制图表：余额、本金与收益、每日收益、回撤
- 可搜索的每日明细列表
- SQLite 本地方案保存、复制、删除、最近方案恢复
- 完整方案 JSON 导入/分享，与 Windows 版数据格式兼容
- 统计与每日明细导出为真正的 `.xlsx` 文件并调用 Android 分享面板
- 浅色、深色及跟随系统主题
- Android 自适应布局、系统字体缩放和高 DPI 支持

## 环境

- Windows 10/11
- Visual Studio 2022 17.14 或更新版本（安装“.NET Multi-platform App UI development”工作负载）
- .NET SDK 10
- Android SDK 36 / JDK 21

命令行首次准备：

```powershell
dotnet workload install maui-android
```

## 运行与调试

用 Visual Studio 2022 打开 `DynamicCompoundCalculator.Android.sln`，将 `DynamicCompoundCalculator.Android` 设为启动项目，选择 Android 真机或 64 位模拟器后按 F5。

也可在项目根目录运行：

```powershell
dotnet build .\DynamicCompoundCalculator.Android\DynamicCompoundCalculator.Android.csproj -c Debug -f net10.0-android
```

## 测试与发布

双击 `build-android.bat`。脚本会依次还原依赖、运行 Release 测试、发布签名 APK，并复制到 `artifacts\DynamicCompoundCalculator-Android.apk`。

```bat
build-android.bat
```

单独运行测试：

```powershell
dotnet test .\DynamicCompoundCalculator.Android.Tests\DynamicCompoundCalculator.Android.Tests.csproj -c Release
```

直接安装已生成的 APK：

```powershell
adb install -r .\artifacts\DynamicCompoundCalculator-Android.apk
```

当前交付 APK 使用 .NET Android 默认开发签名，可直接侧载安装；提交 Google Play 前应使用自己的长期发布密钥重新签名，并妥善保管密钥。

## 数据位置

SQLite 数据库和应用设置位于 Android 应用私有数据目录。卸载应用会由 Android 删除这些数据，因此卸载前请通过“设置”页导出 JSON 备份。导出的 JSON 和 Excel 通过系统分享面板保存到用户选择的位置。

## 项目结构

- `DynamicCompoundCalculator.Android`：原生 MAUI Android UI、ViewModel、SQLite 与系统分享服务
- `DynamicCompoundCalculator.Core`：模型、验证、逐日计算引擎、JSON 与 XLSX 导出
- `DynamicCompoundCalculator.Android.Tests`：xUnit 自动化测试

## 当前限制

- APK 未使用面向应用商店的生产密钥签名，不能直接作为正式商店包提交。
- 手机端图表支持点击查看单点信息，但未实现桌面版鼠标悬停；这是触摸设备的交互差异。
- 超长模拟的明细会全部保存在内存中；十年以上日级数据可用，但低内存设备上建议分段计算。
- Android 应用沙箱不允许在安装目录旁创建 Windows 式 `Data/Config/Logs`，因此按平台规范使用应用私有目录。
