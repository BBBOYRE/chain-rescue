# ChainRescue · 接龙急救站

两个人同时在群里接龙，名单分成了两份。在电脑微信里逐份复制，按 **Ctrl + Alt + J** 合并，再按 **Ctrl + V** 粘贴回群。

**[下载 Windows x64 免安装版](https://github.com/SolutionSpaceLab/chain-rescue/releases/latest/download/ChainRescue.exe)** · [版本说明](https://github.com/SolutionSpaceLab/chain-rescue/releases/latest)

## Windows 托盘版

1. 在 Windows 10 或 11 x64 上双击 `ChainRescue.exe`，右下角托盘会出现紫色链环图标。右键选「试用示例」可以体验冲突处理。
2. 在电脑微信里**依次复制**同一次活动的不同版本，每次留意「已暂存」提示。支持单独一行的 `#接龙` 标记，或者至少两行带序号的名单。每份最多 32,768 个字符，每批最多 20 份，原文完全相同的副本只计一次。
3. 按 **Ctrl + Alt + J**，也可以双击托盘图标。没有冲突时直接复制结果。有差异时选定要保留的内容并点击「复制合并结果」。
4. 在微信输入框按 **Ctrl + V**，核对后发送。合并成功后自动清空暂存。

![冲突处理示例，选择保留小鱼在 B 版中的报名人数](docs/windows.png)

程序在运行时接收系统剪贴板变动通知，按来源进程筛选电脑微信复制的文本，符合格式的名单只在内存中暂存。暂存从第一份开始计时，满两分钟清空，包括尚未确认的选择。结果放入系统剪贴板后由 Windows 管理。

工具按复制顺序收集，无法辨别群聊。换活动或复制了其他编号列表时，请先右键托盘选择「清空暂存」。选择「退出」结束监听。若复制后没有出现提示，请检查消息格式，也可以使用离线网页手动粘贴。

## 离线网页版

![两份羽毛球接龙中，小鱼的报名人数不一致，页面列出两个版本供选择](docs/demo.png)

1. 下载并解压仓库，在浏览器中打开 `index.html`。点击「试用示例」可以先体验一次合并。
2. 把每份接龙粘贴到独立的输入框。超过两份时，点击「添加版本」。
3. 核对结果右侧的来源字母。遇到橙色提示，选择一个版本、分别保留或移除该条。「重选」可以撤回决定。
4. 点击「预览文本」检查最终编号，再点击「复制合并结果」。浏览器限制剪贴板时，可在输入框或预览区手动粘贴、复制。

示例中，「小鱼」在 A 版填了 +1，在 B 版填了 +2。选 B 后，两份名单合并成 6 条，A 版独有的「王小满」和 B 版独有的「小江」「安安」都会保留。

## 合并规则

- **格式**　支持 `1.`、`2、`、`（3）` 等序号。第一条编号前的文字作为标题，编号后的换行作为该条的备注。无编号时，每个非空行按一条报名处理。单独一行的 `#接龙` 会保留在开头。
- **去重**　按版本和行的首次出现顺序排列。比较前统一全半角和空白，输出时保留第一份匹配原文。同一份名单中重复出现的记录会分别保留。
- **核对**　按姓名、空格、常用数量后缀和取消标记识别可能的冲突。昵称变更、同名同内容的两个人都可能需要人工核对。可直接修改原文，为同名者添加不同标识。
- **遗漏与取消**　只出现在一份名单中的条目会保留。若某人确实已取消且后续版本只删掉了这一行，请从原文中移除相应记录。

## 构建与测试

Windows 版使用系统自带的 .NET Framework、WPF 和 Chakra 运行时。桌面与网页共用 `merge.js`。在 Windows x64 的 PowerShell 中运行以下命令，编译结果为 `dist\ChainRescue.exe`，可单独运行。

```powershell
.\windows\build.ps1 -Test
```

也可以在 GitHub Actions 的 **Test** 工作流成功运行后，从 **Artifacts** 下载 `ChainRescue-Windows-x64` 并解压。

页面使用原生 HTML、CSS 和 JavaScript。合并逻辑在 `merge.js`，交互在 `app.js`。安装 Node.js 24 后，在项目目录运行以下命令。

```sh
node --test
```

GitHub Actions 会在推送和提交拉取请求时运行相同的测试。界面图标来自 [Lucide](https://lucide.dev/)，授权见 [LICENSE-lucide.txt](LICENSE-lucide.txt)。

## English

Run `ChainRescue.exe` on Windows x64, copy each sign-up list in WeChat, press **Ctrl + Alt + J**, resolve any conflicts, and paste the result with **Ctrl + V**. The tray app keeps matching lists in memory for up to two minutes. For manual input, open `index.html` in your browser. Both interfaces work offline and use Simplified Chinese.
