# 构建与测试

需要 .NET SDK 8+ 和 Windows Steam 版 Sephiria。默认游戏目录见项目文件；不同安装位置可用 `dotnet build -c Release -p:GameDir="游戏安装目录"` 指定。运行 `dotnet run -c Release --project tests/Tests.csproj` 执行回归。

`assets/thumbnail.png` 是唯一源码预览图。构建时它会随 `metadata.json` 和 Mod DLL 打包到 `dist/SephiriaDps`，不包含原版程序集。

- 单人测试：把 `dist/SephiriaDps` 放进游戏的 `WorkshopLocal`，在创意工坊 → My Mods 确认识别，再进关卡。
- 联机验收：用游戏上传为 Unlisted 测试项。测试者先停用本地包，再订阅工坊版。分别验证只客人订阅、只房主订阅、双方订阅。轮流攻击、同时攻击、换房与重连，核对总伤害与归属；各端 5 秒 DPS 可能有短暂同步差异。确认村庄、结算和退出后隐藏。
- 伤害来自原版同步统计；持续伤害、召唤物和溢出伤害的归属遵循原版。途中加入时，以第一次看到的数字为基线。

[官方发布与联机指南](https://github.com/team-horay/sephiria_modding/blob/main/docs/en/publishing.md)

## 发布安装包

游戏程序集只从本机 Steam 安装读取，不能放进仓库、ZIP 或 Actions。维护者在干净的发行提交上构建一次 Mod DLL，然后把它作为临时发布附件交给 CI。

1. 版本由 `metadata.json` 决定。以下假设版本是 `0.1.8`、发行提交已同步到 GitHub，且 GitHub CLI 已登录。
2. 执行 `dotnet build -c Release -p:GameDir="游戏安装目录"`。把生成的 `dist/SephiriaDps/bin/Sendev.SephiriaDps.dll` **复制**为 `dist/sephiria-dps-build.dll`，保留原文件名的本地 DLL。
3. 为这个提交创建并推送 `v0.1.8` 标签，创建 GitHub 草稿 Release，将 `dist/sephiria-dps-build.dll` 附上。例如：`gh release create v0.1.8 dist/sephiria-dps-build.dll --draft --verify-tag --title "Sephiria DPS Rank v0.1.8" --notes-file dist/RELEASE-v0.1.8.md`。
4. 推荐运行 `gh workflow run release.yml --ref master -f tag=v0.1.8 -f publish_draft=true`。CI 按标签跑回归，使用该标签的预览和元数据组装 ZIP，回下载核对内容，清理临时 DLL，再公开 Release。也可以直接发布草稿来触发自动打包（ZIP 就绪前会短暂看到临时附件）。打包失败时分析 Actions 日志，再重新运行。
5. 核对 GitHub 下载的安装包后，再用同一个 Mod DLL 上传不公开列出的 Steam 创意工坊测试项。
