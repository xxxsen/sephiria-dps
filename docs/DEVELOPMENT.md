# 构建与测试

需要 .NET SDK 8+ 和 Windows Steam 版 Sephiria。默认游戏目录见项目文件；不同安装位置可用 `dotnet build -c Release -p:GameDir="游戏安装目录"` 指定。运行 `dotnet run -c Release --project tests/Tests.csproj` 执行回归。

`assets/thumbnail.png` 是唯一源码预览图。构建时它会随 `metadata.json` 和 Mod DLL 打包到 `dist/SephiriaDps`，不包含原版程序集。

- 单人测试：把 `dist/SephiriaDps` 放进游戏的 `WorkshopLocal`，在创意工坊 → My Mods 确认识别，再进关卡。
- 联机验收：用游戏上传为 Unlisted 测试项。测试者先停用本地包，再订阅工坊版。分别验证只客人订阅、只房主订阅、双方订阅。轮流攻击、同时攻击、换房与重连，核对总伤害与归属；各端 5 秒 DPS 可能有短暂同步差异。确认村庄、结算和退出后隐藏。
- 伤害来自原版同步统计；持续伤害、召唤物和溢出伤害的归属遵循原版。途中加入时，以第一次看到的数字为基线。

[官方发布与联机指南](https://github.com/team-horay/sephiria_modding/blob/main/docs/en/publishing.md)
