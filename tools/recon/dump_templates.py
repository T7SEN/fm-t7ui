# SPDX-License-Identifier: GPL-3.0-only
"""Dump the FM27 UI templates and table definitions from the game's bundles.

Reads the UI Toolkit template bundles and the table definition bundle of an
FM27 install with UnityPy and writes, under the output folder only:

  assets/     every MonoBehaviour, VisualTreeAsset and StyleSheet as JSON,
              or its printable strings when it has no type tree
  outlines/   one text file per bundle: the element tree of each template
              and the columns of each table definition, with their bindings
  guids.json  asset GUID to asset name, from each bundle's container
  index.json  every asset whose name or strings match the recon pattern,
  index.md    with its bindings (full lists in JSON, trimmed lists in md)
  run.json    what was read, and any failures

Bundles are opened read only and never saved. The output folder must be
outside this repository and outside the install, because the dumps hold
game content that must never be committed.

Usage:
  python -I dump_templates.py <install> <out> [--bundles GLOB]...
         [--guid-names GLOB]... [--native-reader]

Exit codes: 0 done, 1 some bundles failed (listed), 2 usage or setup error.
"""

import argparse
import datetime
import fnmatch
import glob
import json
import os
import re
import sys
import time

PATTERN = re.compile(r"(?i)staff|coach|attribute|jaded|condition|sharpness|morale|recruit|search")
BUNDLE_DIR = os.path.join("fm_Data", "StreamingAssets", "aa", "StandaloneWindows64")
TARGET_GLOBS = ("ui-visualtreeassets_assets_*.bundle", "ui-tablefactories_assets_all.bundle")
REPO_ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

# Keys whose string values say where an element or column gets its data.
BINDING_KEYS = {
    "m_path", "bindingPath", "dataSourcePathString", "dataSourceTypeString", "property",
    "m_guid", "m_AssetGUID", "m_TemplateAlias", "templateId", "from",
}
PARAMETER_NAME = re.compile(r"(?:^|\.)(?:Parameters|m_parameters|m_footerParameters)\[[^\]]*\]\.name$")
GUID = re.compile(r"\b[0-9a-f]{32}\b")
PRINTABLE_RUN = re.compile(
    rb"(?:[\x20-\x7e]|[\xc2-\xdf][\x80-\xbf]|[\xe0-\xef][\x80-\xbf]{2}|[\xf0-\xf4][\x80-\xbf]{3}){4,}"
)
HEX_LIMIT = 4096
MD_MATCHES = 8
MD_BINDINGS = 15
MD_STYLE_NAMES = 300


def setup_error(message):
    print(f"dump_templates: {message}", file=sys.stderr)
    sys.exit(2)


def real(path):
    return os.path.normcase(os.path.realpath(path))


def is_inside(child, parent):
    child, parent = real(child), real(parent)
    try:
        return os.path.commonpath([child, parent]) == parent
    except ValueError:
        return False


class Output:
    """Every write goes through here, so nothing lands outside the output folder."""

    def __init__(self, root):
        self.root = os.path.realpath(root)

    def path(self, *parts):
        full = os.path.realpath(os.path.join(self.root, *parts))
        if not is_inside(full, self.root):
            raise RuntimeError(f"refusing to write outside the output folder: {full}")
        os.makedirs(os.path.dirname(full), exist_ok=True)
        return full

    def write_text(self, text, *parts):
        with open(self.path(*parts), "w", encoding="utf-8", newline="\n") as handle:
            handle.write(text)

    def write_json(self, value, *parts):
        with open(self.path(*parts), "w", encoding="utf-8", newline="\n") as handle:
            json.dump(value, handle, ensure_ascii=False, indent=1, default=repr)


# Byte data ------------------------------------------------------------------

def printable_runs(data):
    return [m.group().decode("utf-8", "replace") for m in PRINTABLE_RUN.finditer(data)]


def prefixed_strings(data):
    """Strings stored with a 7 bit encoded length in front, as .NET BinaryWriter writes them.

    SI's binding arguments are serialised this way, so this recovers the type
    names and binding paths inside them without a full parser.
    """
    found, i, size = [], 0, len(data)
    while i < size:
        length, width = data[i], 1
        if length & 0x80 and i + 1 < size and not data[i + 1] & 0x80:
            length, width = (length & 0x7F) | (data[i + 1] << 7), 2
        end = i + width + length
        if length >= 2 and end <= size:
            try:
                text = data[i + width:end].decode("utf-8")
            except UnicodeDecodeError:
                text = ""
            if text and text.isprintable():
                found.append(text)
                i = end
                continue
        i += 1
    return found


def byte_blob(data):
    blob = {"byteLength": len(data), "strings": prefixed_strings(data) or printable_runs(data)}
    if len(data) <= HEX_LIMIT:
        blob["hex"] = data.hex()
    else:
        blob["hexOmitted"] = True
    return blob


def normalise(value, key=""):
    """Turn byte data into a readable blob; leave everything else as read."""
    if isinstance(value, (bytes, bytearray)):
        return byte_blob(bytes(value))
    if isinstance(value, dict):
        return {k: normalise(v, k) for k, v in value.items()}
    if isinstance(value, (list, tuple)):
        if key.endswith("Bytes") and value and all(
            isinstance(x, int) and not isinstance(x, bool) and 0 <= x <= 255 for x in value
        ):
            return byte_blob(bytes(value))
        return [normalise(v, key) for v in value]
    return value


# Walking strings and bindings -----------------------------------------------

def walk_strings(node, path="", key=""):
    """Yield (path, key, text) for every non-empty string, with list items labelled by id or name."""
    if isinstance(node, str):
        if node:
            yield path, key, node
    elif isinstance(node, dict):
        for k, v in node.items():
            if k != "hex":
                yield from walk_strings(v, f"{path}.{k}" if path else k, k)
    elif isinstance(node, list):
        for i, item in enumerate(node):
            label = str(i)
            if isinstance(item, dict):
                tag = item.get("m_id") or item.get("name")
                if isinstance(tag, str) and tag:
                    label = f"{i}:{tag}"
            yield from walk_strings(item, f"{path}[{label}]", key)


def is_binding(path, key):
    if key in BINDING_KEYS:
        return True
    if key == "strings" and "Bytes.strings" in path:
        return True
    return bool(PARAMETER_NAME.search(path))


# Shorter names for the long, repeated parts of binding paths in outlines and the index.
# The JSON dumps keep the full names.
SHORT_PATHS = (
    (re.compile(r"^serialized\."), ""),
    (re.compile(r"^dataOverrides\[(\d+)\]\.m_SerializedData\."), r"override[\1]."),
    (re.compile(r"m_visualFunction\."), "fn."),
    (re.compile(r"m_target\.m_guid"), "target"),
    (re.compile(r"m_inputs\.m_variable\.m_argumentBytes\.strings"), "in"),
    (re.compile(r"m_outputs\.m_variable\.m_argumentBytes\.strings"), "out"),
    (re.compile(r"m_direct\.Path\.m_path"), "path"),
)
SHORT_PATH_LEGEND = (
    "Path names are shortened: `fn` = m_visualFunction, `target` = m_target.m_guid, "
    "`in` and `out` = strings read from m_inputs or m_outputs m_argumentBytes, "
    "`path` = m_direct.Path.m_path, `override[n]` = m_SerializedDataOverride entry n. "
    "A name in brackets after a GUID is the asset that GUID points to."
)


def shorten(path):
    for pattern, replacement in SHORT_PATHS:
        path = pattern.sub(replacement, path)
    return path


def binding_lines(node, prefix=""):
    lines = []
    for path, key, text in walk_strings(node):
        if is_binding(path, key):
            lines.append(f"{prefix}{shorten(path)} = {text}")
    return lines


def match_lines(node, prefix=""):
    lines = []
    for path, _key, text in walk_strings(node):
        if PATTERN.search(text):
            lines.append(f"{prefix}{shorten(path)} = {text}")
    return lines


# Visual tree assets -----------------------------------------------------------

def asset_kind(tree):
    if "m_VisualTree" in tree or "m_VisualElementAssets" in tree:
        return "VisualTreeAsset"
    if "m_Rules" in tree:
        return "StyleSheet"
    return "MonoBehaviour"


def expand_refs(node, refs, skip, seen=frozenset()):
    """Inline managed references (such as Unity data bindings) that hang off an element."""
    if isinstance(node, dict):
        if set(node) == {"rid"}:
            rid = node["rid"]
            target = refs.get(rid)
            if target and "data" in target and rid not in skip and rid not in seen:
                inner = expand_refs(target["data"], refs, skip, seen | {rid})
                return {"$type": target["type"].get("class", ""), **inner}
            return node
        return {k: expand_refs(v, refs, skip, seen) for k, v in node.items()}
    if isinstance(node, list):
        return [expand_refs(v, refs, skip, seen) for v in node]
    return node


class Template:
    def __init__(self, tree):
        ref_list = tree.get("references", {}).get("RefIds", []) or []
        self.refs = {r.get("rid"): r for r in ref_list if isinstance(r, dict)}
        self.elements = {
            rid: r["data"] for rid, r in self.refs.items()
            if isinstance(r.get("data"), dict) and "m_FullTypeName" in r["data"]
        }
        self.root = (tree.get("m_VisualTree") or {}).get("rid")
        self.top = {k: v for k, v in tree.items() if k != "references"}
        self._views = {}

    def element_view(self, rid):
        if rid not in self._views:
            self._views[rid] = self._build_view(rid)
        return self._views[rid]

    def _build_view(self, rid):
        data = self.elements[rid]
        sd_rid = (data.get("m_SerializedData") or {}).get("rid")
        sd_ref = self.refs.get(sd_rid, {})
        sd = sd_ref.get("data", {}) if isinstance(sd_ref.get("data"), dict) else {}
        skip = set(self.elements)
        view = {
            "serialized": expand_refs(sd, self.refs, skip, frozenset({sd_rid})),
            "overrides": expand_refs(data.get("m_AttributeOverrides", []), self.refs, skip),
            "dataOverrides": expand_refs(data.get("m_SerializedDataOverride", []), self.refs, skip),
        }
        if data.get("m_TemplateAlias"):
            view["m_TemplateAlias"] = data["m_TemplateAlias"]
        return data, sd, view

    def label(self, rid):
        data, sd, _view = self.element_view(rid)
        if "m_TemplateAlias" in data:
            kind = f"Template({data.get('m_TemplateAlias', '')})"
        else:
            kind = (data.get("m_FullTypeName") or "?").rsplit(".", 1)[-1]
        name = sd.get("name") if isinstance(sd.get("name"), str) else ""
        return f"{kind}#{name}" if name else kind

    def bindings(self):
        lines = []
        for rid in self.elements:
            _data, _sd, view = self.element_view(rid)
            lines += binding_lines(view, f"{self.label(rid)} | ")
        return lines

    def matches(self):
        lines = match_lines(self.top)
        for rid in self.elements:
            data, _sd, view = self.element_view(rid)
            classes = {"classes": data.get("m_Classes", [])}
            lines += match_lines({**view, **classes}, f"{self.label(rid)} | ")
        return lines

    def outline(self):
        lines, seen = [], set()
        order = [self.root] if self.root in self.elements else []
        stack = [(rid, 0) for rid in reversed(order)]
        while stack:
            rid, depth = stack.pop()
            if rid in seen or rid not in self.elements:
                continue
            seen.add(rid)
            lines.append(self.outline_line(rid, depth))
            children = [c.get("rid") for c in self.elements[rid].get("m_Children", []) if isinstance(c, dict)]
            stack.extend((c, depth + 1) for c in reversed(children))
        for rid in self.elements:
            if rid not in seen:
                lines.append(self.outline_line(rid, 0) + "  (detached)")
        return lines

    def outline_line(self, rid, depth):
        data, sd, view = self.element_view(rid)
        parts = ["  " * depth + self.label(rid)]
        classes = data.get("m_Classes") or []
        if classes:
            shown = " ".join("." + c for c in classes[:6])
            parts.append(shown + (f" +{len(classes) - 6}" if len(classes) > 6 else ""))
        for extra in ("text", "DebugDisplay"):
            value = sd.get(extra)
            if isinstance(value, str) and value:
                parts.append(f'{extra}="{value[:60]}"')
        found = binding_lines(view)
        if found:
            parts.append("{" + "; ".join(found) + "}")
        return "  ".join(parts)


# Table definitions -------------------------------------------------------------

def path_of(node):
    return (node or {}).get("m_path", "") if isinstance(node, dict) else ""


def table_outline(tree):
    lines = []
    for param in tree.get("m_parameters", []) or []:
        default = path_of((param.get("defaultValue") or {}).get("Path"))
        lines.append(f"  param {param.get('name', '')} type={(param.get('type') or {}).get('id')}"
                     + (f" default={default}" if default else ""))
    context = path_of(tree.get("m_contextMenuBindingPath"))
    if context:
        lines.append(f"  context menu = {context}")
    for column in tree.get("m_rowData", []) or []:
        values = [f"{vb.get('from', '')} -> {path_of(vb.get('to'))}" for vb in column.get("m_valueBindings", []) or []]
        heads = [f"{vb.get('from', '')} -> {path_of(vb.get('to'))}"
                 for vb in column.get("m_headerValueBindings", []) or [] if path_of(vb.get("to"))]
        bits = [f"  column {column.get('m_id', '')}"]
        bits.append(f"header text id {(column.get('m_translationID') or {}).get('GameID')}")
        for label, key in (("header label", "m_headerLabelBinding"), ("hint label", "m_hintLabelBinding"),
                           ("sort", "m_sortBinding")):
            if path_of(column.get(key)):
                bits.append(f"{label} = {path_of(column.get(key))}")
        if values:
            bits.append("values: " + ", ".join(values))
        if heads:
            bits.append("header values: " + ", ".join(heads))
        for label, key in (("cell", "m_uxmlRef"), ("header cell", "m_headerUxmlRef"), ("footer cell", "m_footerUxmlRef")):
            guid = (column.get(key) or {}).get("m_AssetGUID", "")
            if guid:
                bits.append(f"{label} = {guid}")
        if column.get("m_cellClass"):
            bits.append(f"cell class = {column['m_cellClass']}")
        lines.append("; ".join(bits))
    return lines


# Bundles -------------------------------------------------------------------------

def bundle_key(file_name):
    stem = file_name[:-len(".bundle")] if file_name.endswith(".bundle") else file_name
    if stem.startswith("ui-visualtreeassets_assets_"):
        stem = "vta-" + stem[len("ui-visualtreeassets_assets_"):]
        stem = stem[:-len("visualtreeassetpreload")] if stem.endswith("visualtreeassetpreload") else stem
    elif stem.startswith("ui-"):
        stem = stem[3:]
    return stem


def safe_name(name):
    cleaned = re.sub(r"[^A-Za-z0-9._-]", "_", name or "")[:80]
    return cleaned or "unnamed"


def load_environment(unitypy, path):
    # The bytes are read here and handed over, so UnityPy never holds a handle on the game file.
    with open(path, "rb") as handle:
        data = handle.read()
    return unitypy.load(data)


def bundle_facts(env):
    facts = {"unityVersion": None, "serializedFiles": 0, "typeTreesEnabled": []}
    for bundle in env.files.values():
        facts["unityVersion"] = getattr(bundle, "version_engine", None) or facts["unityVersion"]
        for inner in (getattr(bundle, "files", None) or {}).values():
            if hasattr(inner, "objects"):
                facts["serializedFiles"] += 1
                facts["unityVersion"] = getattr(inner, "unity_version", None) or facts["unityVersion"]
                facts["typeTreesEnabled"].append(bool(getattr(inner, "_enable_type_tree", False)))
    return facts


def read_container(obj):
    tree = obj.read_typetree()
    entries = {}
    for item in tree.get("m_Container", []) or []:
        key, value = item[0], item[1]
        pointer = (value.get("asset") or {}) if isinstance(value, dict) else {}
        entries.setdefault(key, []).append(pointer.get("m_PathID"))
    return entries


def read_object(obj):
    """Return (tree, source). Falls back to printable strings when there is no usable type tree."""
    try:
        return normalise(obj.read_typetree()), "typetree"
    except Exception as exc:  # noqa: BLE001  any reader failure means: use the raw strings
        strings = printable_runs(obj.get_raw_data())
        name = ""
        try:
            name = obj.read_typetree(check_read=False).get("m_Name", "")
        except Exception:  # noqa: BLE001  the name is optional here
            pass
        return {"m_Name": name, "rawStrings": strings, "typeTreeError": f"{type(exc).__name__}: {exc}"}, "raw-strings"


def process_bundle(unitypy, path, out, state):
    file_name = os.path.basename(path)
    key = bundle_key(file_name)
    started = time.time()
    env = load_environment(unitypy, path)
    summary = {"file": file_name, "key": key, **bundle_facts(env), "objects": 0,
               "kinds": {}, "sources": {}, "otherTypes": {}, "readErrors": []}
    outline = []
    for obj in env.objects:
        type_name = obj.type.name
        if type_name == "AssetBundle":
            for guid, ids in read_container(obj).items():
                state["containers"].setdefault(guid, []).extend((file_name, pid) for pid in ids)
            continue
        if type_name != "MonoBehaviour":
            summary["otherTypes"][type_name] = summary["otherTypes"].get(type_name, 0) + 1
            continue
        summary["objects"] += 1
        tree, source = read_object(obj)
        kind = asset_kind(tree) if source == "typetree" else "MonoBehaviour"
        name = tree.get("m_Name", "") or ""
        summary["kinds"][kind] = summary["kinds"].get(kind, 0) + 1
        summary["sources"][source] = summary["sources"].get(source, 0) + 1
        if source != "typetree":
            summary["readErrors"].append({"pathId": obj.path_id, "name": name, "error": tree["typeTreeError"]})
        kind_dir = {"VisualTreeAsset": "vta", "StyleSheet": "uss"}.get(kind, "mb")
        rel = os.path.join("assets", key, kind_dir, f"{safe_name(name)}__{obj.path_id}.json")
        out.write_json(tree, rel)
        state["names"][(file_name, obj.path_id)] = (name, kind)
        record_asset(tree, kind, source, name, file_name, obj.path_id, rel, outline, state)
    out_lines = "\n".join(outline) + "\n"
    state["outlines"][key] = out_lines
    summary["seconds"] = round(time.time() - started, 1)
    return summary


def record_asset(tree, kind, source, name, file_name, path_id, rel, outline, state):
    if source != "typetree":
        matches = [f"rawStrings = {s}" for s in tree["rawStrings"] if PATTERN.search(s)]
        bindings = []
    elif kind == "VisualTreeAsset":
        template = Template(tree)
        matches, bindings = template.matches(), template.bindings()
        outline.append(f"=== {name} (VisualTreeAsset, path id {path_id})")
        outline.extend(template.outline())
        outline.append("")
    else:
        matches, bindings = match_lines(tree), binding_lines(tree)
        if kind == "MonoBehaviour":
            outline.append(f"=== {name} (MonoBehaviour, path id {path_id})")
            outline.extend(table_outline(tree) if "m_rowData" in tree else ["  " + b for b in bindings])
            outline.append("")
    name_match = bool(PATTERN.search(name))
    if name_match or matches:
        state["index"].append({
            "name": name, "kind": kind, "bundle": file_name, "pathId": path_id, "source": source,
            "file": rel.replace(os.sep, "/"), "nameMatch": name_match,
            "matches": matches, "bindings": bindings,
        })


def read_guid_names(unitypy, path, state):
    """Read only the container GUIDs and asset names of an extra bundle, to name GUID references."""
    file_name = os.path.basename(path)
    env = load_environment(unitypy, path)
    wanted = {}
    for obj in env.objects:
        if obj.type.name == "AssetBundle":
            for guid, ids in read_container(obj).items():
                state["containers"].setdefault(guid, []).extend((file_name, pid) for pid in ids)
                wanted.update({pid: guid for pid in ids})
    count = 0
    for obj in env.objects:
        if obj.path_id in wanted:
            name = ""
            try:
                name = obj.peek_name() or ""
            except Exception:  # noqa: BLE001  fall back to a partial read for the name
                try:
                    name = obj.read_typetree(check_read=False).get("m_Name", "")
                except Exception:  # noqa: BLE001  unnamed is acceptable
                    name = ""
            state["names"][(file_name, obj.path_id)] = (name, obj.type.name)
            count += 1
    return {"file": file_name, "namedAssets": count}


def guid_table(state):
    table = {}
    for guid, places in state["containers"].items():
        entries = []
        for file_name, pid in places:
            name, kind = state["names"].get((file_name, pid), ("", "unknown"))
            entries.append({"bundle": file_name, "pathId": pid, "name": name, "kind": kind})
        table[guid] = entries
    return table


def guid_label(guids, guid):
    entries = guids.get(guid) or []
    names = [e["name"] for e in entries if e["kind"] != "StyleSheet" and e["name"]]
    names = names or [e["name"] for e in entries if e["name"]]
    return names[0] if names else ""


def resolve_guids(text, guids):
    def swap(match):
        label = guid_label(guids, match.group())
        return f"{match.group()} (={label})" if label else match.group()
    return GUID.sub(swap, text)


# Index -----------------------------------------------------------------------------

def code(text):
    text = text.replace("\n", " ").replace("|", "\\|")
    return f"`` {text} ``" if "`" in text else f"`{text}`"


def trimmed(items, limit):
    shown = [f"  - {code(i)}" for i in items[:limit]]
    if len(items) > limit:
        shown.append(f"  - ... {len(items) - limit} more in index.json")
    return shown


def index_markdown(index, summaries, meta):
    groups = {"Table definitions": [], "Visual tree assets": [], "Other MonoBehaviours": [], "Style sheets": []}
    for item in sorted(index, key=lambda e: (e["name"].lower(), e["bundle"])):
        if item["kind"] == "VisualTreeAsset":
            groups["Visual tree assets"].append(item)
        elif item["kind"] == "StyleSheet":
            groups["Style sheets"].append(item)
        elif "tablefactories" in item["bundle"]:
            groups["Table definitions"].append(item)
        else:
            groups["Other MonoBehaviours"].append(item)
    lines = [
        "# Template recon index", "",
        f"Generated {meta['finished']} from `{meta['install']}` with UnityPy {meta['unityPy']}.",
        f"Pattern: `{PATTERN.pattern}`. {len(index)} assets match. Lists here are trimmed; index.json has them in full.",
        "", SHORT_PATH_LEGEND, "", "## Bundles", "",
        "| Bundle | Unity | MonoBehaviours | Kinds | Read from |", "| --- | --- | --- | --- | --- |",
    ]
    for s in summaries:
        kinds = ", ".join(f"{k} {v}" for k, v in sorted(s.get("kinds", {}).items()))
        sources = ", ".join(f"{k} {v}" for k, v in sorted(s.get("sources", {}).items()))
        lines.append(f"| {s['file']} | {s.get('unityVersion')} | {s.get('objects')} | {kinds} | {sources} |")
    for title, items in groups.items():
        lines += ["", f"## {title} ({len(items)})", ""]
        if title == "Style sheets":
            names = ", ".join(code(i["name"]) for i in items[:MD_STYLE_NAMES])
            more = f" and {len(items) - MD_STYLE_NAMES} more" if len(items) > MD_STYLE_NAMES else ""
            lines.append(f"Names only: {names}{more}.")
            continue
        for item in items:
            lines += [f"### {item['name'] or '(unnamed)'}", "",
                      f"- bundle `{item['bundle']}`, path id `{item['pathId']}`, file `{item['file']}`"]
            if item["source"] != "typetree":
                lines.append(f"- read from: {item['source']}")
            lines.append(f"- matching strings ({len(item['matches'])}):")
            lines += trimmed(item["matches"], MD_MATCHES)
            lines.append(f"- bindings ({len(item['bindings'])}):")
            lines += trimmed(item["bindings"], MD_BINDINGS)
            lines.append("")
    return "\n".join(lines) + "\n"


# Main ------------------------------------------------------------------------------

def parse_args(argv):
    parser = argparse.ArgumentParser(description="Dump FM27 UI templates and table definitions, read only.")
    parser.add_argument("install", help="FM27 Content folder (the one that holds fm_Data)")
    parser.add_argument("out", help="output folder, outside this repository and outside the install")
    parser.add_argument("--bundles", action="append", metavar="GLOB",
                        help="only dump target bundles whose file name matches (repeatable)")
    parser.add_argument("--guid-names", action="append", metavar="GLOB", default=[],
                        help="also read container GUIDs and asset names (nothing else) from these bundles")
    parser.add_argument("--native-reader", action="store_true",
                        help="use UnityPy's native type tree reader: faster, but a crash in it cannot be caught")
    return parser.parse_args(argv)


def pick_bundles(folder, patterns, filters):
    picked = []
    for pattern in patterns:
        picked += sorted(glob.glob(os.path.join(glob.escape(folder), pattern)))
    if filters:
        picked = [p for p in picked if any(fnmatch.fnmatch(os.path.basename(p), f) for f in filters)]
    return list(dict.fromkeys(picked))


def main(argv):
    args = parse_args(argv)
    install, out_root = os.path.abspath(args.install), os.path.abspath(args.out)
    if is_inside(out_root, REPO_ROOT):
        setup_error(f"output folder is inside the repository ({REPO_ROOT}); choose a folder outside it")
    if is_inside(out_root, install) or is_inside(install, out_root):
        setup_error("output folder overlaps the install; choose a folder outside it")
    folder = os.path.join(install, BUNDLE_DIR)
    if not os.path.isdir(folder):
        setup_error(f"bundle folder not found: {folder}")
    targets = pick_bundles(folder, TARGET_GLOBS, args.bundles)
    if not targets:
        setup_error("no target bundles matched")
    extras = [p for p in pick_bundles(folder, args.guid_names, None) if p not in targets] if args.guid_names else []
    try:
        import UnityPy
        from UnityPy.helpers import TypeTreeHelper
    except ImportError as exc:
        setup_error(f"UnityPy is not installed ({exc}); install tools/recon/requirements.txt")
    if not args.native_reader:
        # The native reader crashed on FM27 bundles in object mode; a crash in native code ends the
        # whole run without an exit code we control, so the pure Python reader is the default.
        TypeTreeHelper.read_typetree_boost = None

    out = Output(out_root)
    meta = {"started": datetime.datetime.now().isoformat(timespec="seconds"), "install": install,
            "unityPy": getattr(UnityPy, "__version__", "unknown"), "python": sys.version.split()[0],
            "reader": "native" if args.native_reader else "python", "pattern": PATTERN.pattern}
    state = {"containers": {}, "names": {}, "index": [], "outlines": {}}
    summaries, extra_summaries, failures = [], [], []
    for path in targets:
        try:
            summary = process_bundle(UnityPy, path, out, state)
            summaries.append(summary)
            print(f"read {summary['file']}: {summary['objects']} assets {summary['kinds']} in {summary['seconds']} s")
        except Exception as exc:  # noqa: BLE001  one bad bundle must not stop the others
            failures.append({"file": os.path.basename(path), "error": f"{type(exc).__name__}: {exc}"})
    for path in extras:
        try:
            extra_summaries.append(read_guid_names(UnityPy, path, state))
        except Exception as exc:  # noqa: BLE001  same rule for name-only bundles
            failures.append({"file": os.path.basename(path), "error": f"{type(exc).__name__}: {exc}"})

    guids = guid_table(state)
    for key, text in state["outlines"].items():
        out.write_text(SHORT_PATH_LEGEND.replace("`", "") + "\n\n" + resolve_guids(text, guids), "outlines", f"{key}.txt")
    for item in state["index"]:
        item["bindings"] = [resolve_guids(b, guids) for b in item["bindings"]]
    meta["finished"] = datetime.datetime.now().isoformat(timespec="seconds")
    out.write_json(guids, "guids.json")
    out.write_json({**meta, "bundles": summaries, "guidNameBundles": extra_summaries,
                    "assets": state["index"]}, "index.json")
    out.write_text(index_markdown(state["index"], summaries, meta), "index.md")
    out.write_json({**meta, "bundles": summaries, "guidNameBundles": extra_summaries,
                    "failures": failures, "matchedAssets": len(state["index"])}, "run.json")
    print(f"index: {len(state['index'])} matching assets; output in {out.root}")
    if failures:
        for failure in failures:
            print(f"failed: {failure['file']}: {failure['error']}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
