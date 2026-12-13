const $ = selector => document.querySelector(selector);
const versions = $("#versions");
const decisions = new Map();
const sourceColors = new Map();
let merged;
let previewing = false;
let messageTimer;

const examples = [
  "#接龙\n周六羽毛球报名\n1. 林夏 +1\n2. 阿卓 +2\n3. 小鱼 +1\n4. 王小满 +1",
  "#接龙\n周六羽毛球报名\n1. 林夏 +1\n2. 阿卓 +2\n3. 小鱼 +2\n4. 小江 +1\n5. 安安 +1"
];

function element(tag, className, text = "") {
  const node = document.createElement(tag);
  node.className = className;
  node.textContent = text;
  return node;
}

function icon(name) {
  const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
  svg.setAttribute("viewBox", "0 0 24 24");
  svg.setAttribute("aria-hidden", "true");
  svg.innerHTML = icons[name];
  return svg;
}

function mountIcons(root) {
  for (const slot of root.querySelectorAll("[data-icon]")) {
    slot.append(icon(slot.dataset.icon));
  }
}

function notify(text) {
  clearTimeout(messageTimer);
  $("#toast").textContent = text;
  $("#toast").hidden = false;
  messageTimer = setTimeout(() => { $("#toast").hidden = true; }, 2800);
}

function confirmAction(title, message, button, action) {
  const dialog = $("#confirm");
  $("#confirm-title").textContent = title;
  $("#confirm-message").textContent = message;
  $("#proceed").textContent = button;
  dialog.returnValue = "";
  dialog.onclose = () => {
    if (dialog.returnValue === "ok") action();
  };
  dialog.showModal();
}

function versionLabel(index) {
  let label = "";
  for (let value = index + 1; value > 0; value = Math.floor((value - 1) / 26)) {
    label = String.fromCharCode(65 + (value - 1) % 26) + label;
  }
  return label;
}

function identifyEditors() {
  sourceColors.clear();
  [...versions.children].forEach((editor, index) => {
    const label = versionLabel(index);
    const area = editor.querySelector("textarea");
    const badge = editor.querySelector("label");
    editor.dataset.label = label;
    area.id = "version-" + label;
    badge.htmlFor = area.id;
    badge.dataset.color = index % 4;
    sourceColors.set(label, badge.dataset.color);
    badge.textContent = "版本 " + label;
    area.placeholder = "在这里粘贴第 " + (index + 1) + " 份接龙…";
    const remove = editor.querySelector(".remove");
    const action = versions.childElementCount > 2 ? "移除" : "清空";
    remove.title = action + "版本 " + label;
    remove.setAttribute("aria-label", remove.title);
    editor.querySelector(".paste").setAttribute("aria-label", "粘贴到版本 " + label);
  });
}

async function pasteInto(area) {
  area.focus();
  try {
    const text = await navigator.clipboard.readText();
    if (!text.trim()) return notify("剪贴板里没有文字");
    const paste = () => {
      area.value = text;
      refresh();
    };
    if (area.value.trim() && area.value !== text) {
      confirmAction("替换这份接龙？", "此版本的原文将替换为剪贴板内容。", "替换", paste);
    } else {
      paste();
    }
  } catch {
    notify("请在输入框中使用系统粘贴功能");
  }
}

function addEditor(text) {
  const editor = $("#editor").content.firstElementChild.cloneNode(true);
  mountIcons(editor);
  const area = editor.querySelector("textarea");
  area.value = text;
  area.addEventListener("input", refresh);
  editor.querySelector(".paste").onclick = () => pasteInto(area);
  const remove = editor.querySelector(".remove");
  remove.onclick = () => {
    const removeVersion = () => {
      if (versions.childElementCount > 2) {
        editor.remove();
        identifyEditors();
      } else {
        area.value = "";
      }
      refresh();
    };
    if (area.value.trim()) {
      confirmAction(remove.title + "？", "此版本的原文将被删除。", "确定", removeVersion);
    } else {
      removeVersion();
    }
  };
  versions.append(editor);
  return area;
}

function reset(values) {
  decisions.clear();
  versions.replaceChildren();
  values.forEach(addEditor);
  identifyEditors();
  refresh();
  $("#rows").scrollTop = versions.scrollTop = 0;
}

function readVersions() {
  return [...versions.children].map(editor => {
    const parsed = ChainRescue.parseVersion(editor.querySelector("textarea").value);
    editor.querySelector(".count").textContent = parsed.entries.length + " 条";
    editor.querySelector(".remove").disabled = versions.childElementCount === 2 &&
      !editor.querySelector("textarea").value.trim();
    return { ...parsed, label: editor.dataset.label };
  });
}

function sourceTags(sources) {
  const tags = element("span", "tags");
  for (const label of sources) {
    const tag = element("span", "tag", label);
    tag.title = "来自版本 " + label;
    tag.dataset.color = sourceColors.get(label);
    tags.append(tag);
  }
  return tags;
}

function choice(row, value, title) {
  const option = element("button", "choice", title);
  option.onclick = () => {
    decisions.set(row.id, value);
    render();
  };
  return option;
}

function reviewRow(row) {
  const box = element("div", "conflict");
  const heading = element("strong", "", row.name + " · 内容不一致");
  heading.prepend(icon("CircleAlert"));
  box.append(heading);
  const options = element("div", "options");
  row.options.forEach((entry, index) => {
    const button = choice(row, index, "");
    button.append(sourceTags(entry.sources), element("span", "option-text", entry.text));
    options.append(button);
  });
  if (!row.isTitle) options.append(choice(row, "all", "分别保留"));
  options.append(choice(row, "exclude", "移除"));
  box.append(options);
  return box;
}

function resultRow(row) {
  if (row.pending) return reviewRow(row);
  const block = element("div", "result-row");
  const content = element("div", "result-content");
  block.append(content);
  for (const [index, entry] of row.selected.entries()) {
    const line = element("div", row.isTitle ? "line title" : "line");
    if (!row.isTitle) line.append(element("span", "number", row.start + index + "."));
    line.append(element("span", "entry", entry.text), sourceTags(entry.sources));
    content.append(line);
  }
  if (row.conflict) {
    if (!row.selected.length) content.append(element("s", "", row.name + "（已移除）"));
    const undo = element("button", "quiet", "重选");
    undo.prepend(icon("Undo2"));
    undo.onclick = () => {
      decisions.delete(row.id);
      render();
    };
    block.append(undo);
  }
  return block;
}

function setPreview(enabled) {
  previewing = enabled;
  $("#rows").hidden = enabled;
  $("#text").hidden = !enabled;
  $("#preview").replaceChildren(enabled ? icon("List") : icon("Eye"), enabled ? "核对列表" : "预览文本");
}

function render() {
  const inputs = readVersions();
  merged = ChainRescue.merge(inputs, decisions);
  const { rows, count, pending, duplicates, text } = merged;
  const empty = rows.length === 0;
  $("#empty").hidden = !empty;
  $("#report").hidden = empty;
  $("#copy").disabled = !text;
  $("#preview").hidden = !text;
  $("#text").value = text;
  setPreview(false);
  const summary = $("#summary");
  summary.replaceChildren();
  if (!pending) summary.append(element("strong", "", "共 " + count + " 条"));
  summary.append(element("span", "", "已去重 " + duplicates + " 条"));
  if (pending) {
    const jump = element("button", "pending", pending + " 处待确认");
    jump.prepend(icon("CircleAlert"));
    jump.onclick = () => {
      $(".conflict").scrollIntoView({ block: "center" });
      $(".choice").focus({ preventScroll: true });
    };
    summary.append(jump);
  } else {
    const ready = element("span", "ready", "合并完成");
    ready.prepend(icon("CircleCheck"));
    summary.append(ready);
  }
  $("#rows").replaceChildren(...rows.map(resultRow));
}

function refresh() {
  render();
  const active = new Set(merged.rows.map(row => row.id));
  for (const id of decisions.keys()) {
    if (!active.has(id)) decisions.delete(id);
  }
  $("#clear").disabled = versions.childElementCount === 2 && !hasInput();
}

function hasInput() {
  return [...versions.querySelectorAll("textarea")].some(area => area.value.trim());
}

$("#add").onclick = () => {
  const area = addEditor("");
  identifyEditors();
  refresh();
  area.focus();
};
$("#sample").onclick = () => {
  if (hasInput()) {
    confirmAction("替换为示例？", "现有内容和选择将被清空。", "载入示例", () => reset(examples));
  } else {
    reset(examples);
  }
};
$("#clear").onclick = () => {
  const clear = () => reset(["", ""]);
  if (hasInput()) confirmAction("清空所有版本？", "所有接龙原文和选择都将被清空。", "清空全部", clear);
  else clear();
};
$("#preview").onclick = () => setPreview(!previewing);
$("#copy").onclick = async () => {
  if (!merged.text) return;
  try {
    await navigator.clipboard.writeText(merged.text);
    notify("已复制，可以粘贴回群了");
  } catch {
    setPreview(true);
    $("#text").focus();
    $("#text").select();
    notify("已选中结果，请使用系统复制功能");
  }
};
$("#help").onclick = () => $("#guide").showModal();
mountIcons(document);
reset(["", ""]);
