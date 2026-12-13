# ChainRescue · 接龙急救站

群里两个人同时接龙，名单分成了两份。把各个版本粘贴进来，核对有差异的记录，再把完整名单复制回群。

**双击打开 `index.html` 即可离线使用。** 所有内容都在当前页面处理，刷新或关闭前请先复制结果。

![两份羽毛球接龙中，小鱼的报名人数不一致，页面列出两个版本供选择](docs/demo.png)

## 使用方法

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

## 开发与测试

页面使用原生 HTML、CSS 和 JavaScript。合并逻辑在 `merge.js`，交互在 `app.js`。安装 Node.js 24 后，在项目目录运行以下命令。

```sh
node --test
```

GitHub Actions 会在推送和提交拉取请求时运行相同的测试。界面图标来自 [Lucide](https://lucide.dev/)，授权见 [LICENSE-lucide.txt](LICENSE-lucide.txt)。

## English

ChainRescue merges diverging sign-up lists copied from group chats. Open `index.html` in your browser, paste one list per box, review conflicting entries, and copy the renumbered result. The interface is in Simplified Chinese. The page works offline and keeps the lists in memory only.
