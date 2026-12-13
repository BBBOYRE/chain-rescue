// Shared by the offline page and the Node test runner.
const ChainRescue = (() => {
  const numberedLine = /^(?:[（(][\d０-９]+[）)]|[\d０-９]+(?:[.．:：](?![\d０-９])|[、)）]|\s)|[①-⑳])\s*(.*)$/u;
  const marker = /^#\s*接龙\s*$/u;

  function parseVersion(raw) {
    const lines = raw.split(/\r\n?|\n/).map(line => line.trim()).filter(Boolean);
    const first = lines.findIndex(line => numberedLine.test(line));
    const hasMarker = marker.test(lines[0] || "");
    const start = hasMarker ? 1 : 0;

    if (first === -1) {
      return { hasMarker, title: "", entries: lines.slice(start) };
    }

    const title = lines.slice(start, first).join("\n");
    const entries = [];
    for (const line of lines.slice(first)) {
      const match = line.match(numberedLine);
      if (match) {
        if (match[1]) entries.push(match[1]);
      } else if (entries.length) {
        // Keep a wrapped note attached to its numbered entry.
        entries[entries.length - 1] += "\n" + line;
      }
    }
    return { hasMarker, title, entries };
  }

  function normalize(text) {
    return text.normalize("NFKC").replace(/\s+/g, " ").trim();
  }

  function nameOf(text) {
    const firstLine = normalize(text.split("\n", 1)[0]);
    // A shared name only triggers review. Automatic merging requires matching text.
    const name = firstLine
      .replace(/(?:取消报名|取消|退出|请假)$/u, "")
      .replace(/(?:[+×xX*]\s*\d+\s*(?:份|人|个)?|\d+\s*(?:份|人|个))(?=$|[\s,(，])/u, "")
      .split(/[\s:,，(]/u, 1)[0];
    return name || firstLine;
  }

  function collect(versions) {
    const groups = new Map();
    const rows = [];
    const titles = { name: "接龙标题", isTitle: true, options: [] };

    function add(group, text, source) {
      const value = normalize(text);
      const same = group.options.find(option => option.value === value);
      if (same) same.sources.push(source);
      else group.options.push({ value, text, sources: [source] });
    }

    for (const version of versions) {
      if (version.title) add(titles, version.title, version.label);
      // Reserve exact matches first, even if two people with one name swapped places.
      const used = new Set();
      const entries = version.entries.map(text => {
        const name = nameOf(text);
        const value = normalize(text);
        const match = (groups.get(name) || []).find(group =>
          !used.has(group) && group.options.some(option => option.value === value)
        );
        if (match) used.add(match);
        return { name, text, match };
      });
      for (const { name, text, match } of entries) {
        const candidates = groups.get(name) || [];
        let group = match || candidates.find(candidate => !used.has(candidate));
        if (!group) {
          group = { name, key: [name, candidates.length], options: [] };
          candidates.push(group);
          groups.set(name, candidates);
          rows.push(group);
        }
        used.add(group);
        add(group, text, version.label);
      }
    }

    if (titles.options.length) rows.unshift(titles);
    return rows;
  }

  function merge(versions, decisions = new Map()) {
    const rows = collect(versions);
    const lines = [];
    if (versions.some(version => version.hasMarker)) lines.push("#接龙");
    let duplicates = 0;
    let pending = 0;
    let count = 0;

    for (const row of rows) {
      if (!row.isTitle) {
        for (const option of row.options) duplicates += option.sources.length - 1;
      }
      row.conflict = row.options.length > 1;
      row.selected = row.options;
      if (row.conflict) {
        // If a user edits one entry, only that decision expires.
        row.id = JSON.stringify([row.key, row.options]);
        row.decision = decisions.get(row.id);
        if (row.decision === "exclude") {
          row.selected = [];
        } else if (Number.isInteger(row.decision) && row.options[row.decision]) {
          row.selected = [row.options[row.decision]];
        } else if (row.decision !== "all" || row.isTitle) {
          row.selected = [];
          row.pending = true;
          pending++;
        }
      }
      row.start = count + 1;
      for (const option of row.selected) {
        lines.push(row.isTitle ? option.text : (++count) + ". " + option.text);
      }
    }

    const text = count && !pending ? lines.join("\n") : "";
    return { rows, duplicates, pending, count, text };
  }

  return { parseVersion, merge };
})();

if (typeof module !== "undefined") module.exports = ChainRescue;
