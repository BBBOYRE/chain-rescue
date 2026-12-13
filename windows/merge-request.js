// The native host passes one JSON string as a value, separate from this script.
(function (payload) {
  const request = JSON.parse(payload);
  const versions = request.lists.map((raw, index) => {
    const version = ChainRescue.parseVersion(raw);
    version.label = String.fromCharCode(65 + index);
    return version;
  });
  const initial = ChainRescue.merge(versions);
  const conflicts = initial.rows.filter(row => row.conflict);
  if (!request.choices) {
    return JSON.stringify({
      count: initial.count, text: initial.text, duplicates: initial.duplicates, conflicts
    });
  }

  const decisions = new Map();
  conflicts.forEach((row, index) => decisions.set(row.id, request.choices[index]));
  const result = ChainRescue.merge(versions, decisions);
  return JSON.stringify({ count: result.count, text: result.text, duplicates: result.duplicates });
})
