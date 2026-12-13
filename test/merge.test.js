const test = require("node:test");
const assert = require("node:assert/strict");
const { merge, parseVersion } = require("../merge.js");

function versions(...branches) {
  return branches.map((text, index) => ({
    ...parseVersion(text),
    label: String.fromCharCode(65 + index)
  }));
}

test("preserves a multiline heading, line breaks and common numbering styles", () => {
  const raw = "#接龙\r\n12.24 晚餐\r\n18:30 集合\r\n\r\n１．林夏\r\n  不吃辣\r\n（2）小满\r\n③ 小江\r\n4、阿卓\r\n5) 安安";
  assert.equal(merge(versions(raw)).text,
    "#接龙\n12.24 晚餐\n18:30 集合\n1. 林夏\n不吃辣\n2. 小满\n3. 小江\n4. 阿卓\n5. 安安");
});

test("merges three branches in first-seen order and tracks every source", () => {
  const result = merge(versions("甲\n乙\n丙", "1. 甲\n2. 丁", "乙\n甲\n戊"));
  assert.equal(result.text, "1. 甲\n2. 乙\n3. 丙\n4. 丁\n5. 戊");
  assert.equal(result.duplicates, 3);
  assert.deepEqual(result.rows[0].options[0].sources, ["A", "B", "C"]);
  assert.equal(result.pending, 0);
});

test("matches equivalent spacing and full-width characters, retaining original text", () => {
  const result = merge(versions("1. 小鱼  ＋１", "1. 小鱼 +1"));
  assert.equal(result.text, "1. 小鱼  ＋１");
  assert.equal(result.duplicates, 1);
});

test("keeps repeated names in a single version and matches exact entries before conflicts", () => {
  const result = merge(versions("小鱼 +1\n小鱼 +2\n甲\n甲", "小鱼 +2\n小鱼 +1\n甲"));
  assert.equal(result.text, "1. 小鱼 +1\n2. 小鱼 +2\n3. 甲\n4. 甲");
  assert.equal(result.duplicates, 3);
});

test("requires a choice before copying and renumbers after keeping one, both or neither", () => {
  const branches = versions("小鱼+1\n王小满", "小鱼+2\n小江", "小鱼+2\n安安");
  const result = merge(branches);
  const id = result.rows[0].id;
  assert.equal(result.pending, 1);
  assert.equal(result.text, "");
  assert.deepEqual(result.rows[0].options[1].sources, ["B", "C"]);
  const resolve = value => merge(branches, new Map([[id, value]])).text;
  assert.equal(resolve(0), "1. 小鱼+1\n2. 王小满\n3. 小江\n4. 安安");
  assert.equal(resolve(1), "1. 小鱼+2\n2. 王小满\n3. 小江\n4. 安安");
  assert.equal(resolve("all"), "1. 小鱼+1\n2. 小鱼+2\n3. 王小满\n4. 小江\n5. 安安");
  assert.equal(resolve("exclude"), "1. 王小满\n2. 小江\n3. 安安");
});

test("quantity changes and cancellations are reviewed, absence from one version is preserved", () => {
  const branches = versions("张三×1\n李四2份\n林夏\n小鱼", "张三 ×2\n李四3份\n林夏（取消）");
  const result = merge(branches);
  assert.equal(result.pending, 3);
  const choices = new Map(result.rows.filter(row => row.conflict).map(row => [row.id, "exclude"]));
  assert.equal(merge(branches, choices).text, "1. 小鱼");
});

test("handles header disagreements without inventing a title or counting it as an entry", () => {
  const input = versions("#接龙\n周六\n1. 甲", "周日\n1. 甲");
  const result = merge(input);
  assert.equal(result.pending, 1);
  assert.equal(result.duplicates, 1);
  const choices = new Map([[result.rows[0].id, 1]]);
  assert.equal(merge(input, choices).text, "#接龙\n周日\n1. 甲");
});

test("editing an option invalidates only the affected choice", () => {
  const initial = merge(versions("甲 +1\n乙 +1", "甲 +2\n乙 +2"));
  const choices = new Map(initial.rows.map(row => [row.id, 1]));
  const edited = merge(versions("甲 +1\n乙 +1", "甲 +3\n乙 +2\n丙"), choices);
  assert.equal(edited.pending, 1);
  assert.equal(edited.rows[1].selected[0].text, "乙 +2");
  assert.equal(edited.text, "");
});

test("empty lists and excluded last entries produce no clipboard content", () => {
  assert.equal(merge(versions(" ", "\n#接龙\n")).text, "");
  const input = versions("#接龙\n1. 阿卓", "#接龙\n1. 阿卓 取消");
  const first = merge(input).rows[0];
  assert.equal(merge(input, new Map([[first.id, "exclude"]])).text, "");
});
