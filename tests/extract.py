"""Collect the C# blocks of the chapters into tests/Snippets.g.cs, so that they can be compiled and tested.

Usage: python tests/extract.py

Every chapter becomes a namespace (01-Linear-Structures/03.… → C0103). Every block becomes a static class:
I1, I2, … for the blocks under "C# Implementation" and before the exercises, P1, P2, … for exercise 1, 2, …
(P1b, P1c for further blocks of the same exercise). A block can use everything from the blocks above it.
Blocks under "Common Mistakes" are left out: many of them are wrong on purpose.
"""

import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
FENCE = re.compile(r"^```csharp\s*$")
TYPE = re.compile(r"^(public |private |internal |static |sealed |abstract )*(class|record|struct|interface|enum) ")
# A method at the start of a line: return type, name, optional <T>, parameters, then { or =>
METHOD = re.compile(r"^(?!\s|return\b|if\b|for|while\b|var\b|new\b|await\b|else\b)[\w<>\[\],. ?()]+? \w+(<\w+>)?\(.*\)\s*(\{|=>|$)")
IGNORED_SECTIONS = ("Common Mistakes", "Pseudocode")


def blocks(text):
    """Yield (section, exercise number or None, code) for every C# block."""
    section, exercise, code = "", None, None
    for line in text.splitlines():
        if code is not None:
            if line.startswith("```"):
                yield section, exercise, "\n".join(code)
                code = None
            else:
                code.append(line)
        elif FENCE.match(line):
            code = []
        elif line.startswith("## "):
            section, exercise = line[3:], None
        elif line.startswith("### "):
            number = re.match(r"### (\d+)\.", line)
            exercise = int(number[1]) if number else None


def is_statement(line):
    return bool(line) and not line[0].isspace() and line[0] not in "}/{)" and not TYPE.match(line) and not METHOD.match(line)


def as_class(name, code):
    lines = code.split("\n")
    if any(is_statement(line) for line in lines):
        # Top-level statements: the whole block becomes one method, its methods become local functions
        body = "\n".join("    " + line for line in lines)
        return f"public static class {name} {{\npublic static void Run() {{\n{body}\n}}\n}}"
    lines = ["public static " + line if METHOD.match(line) and not line.startswith("public") else line for line in lines]
    return f"public static class {name} {{\n" + "\n".join(lines) + "\n}"


def main():
    out = [
        "// Created by tests/extract.py. Don't edit: change the chapter instead.",
        "public class TreeNode { public int Val; public TreeNode Left, Right; public TreeNode(int val) { Val = val; } }",
        "public class ListNode { public int val; public ListNode next; public ListNode(int val = 0, ListNode next = null) { this.val = val; this.next = next; } }",
        "public class Node { public int val; public List<Node> neighbors = new(); public Node(int val) { this.val = val; } }",
    ]
    count = 0
    # Blocks that use code from another chapter
    needs = {"C0207": [], "C0305": ["C0206.I1"]}
    for path in sorted(ROOT.glob("0[0-8]-*/[0-9][0-9].*.md")):
        chapter = "C" + path.parent.name[:2] + path.name[:2]
        names, seen = [], {}
        parts = []
        for section, exercise, code in blocks(path.read_text(encoding="utf-8")):
            if any(word in section for word in IGNORED_SECTIONS):
                continue
            if exercise and "Practice" in section:
                name = f"P{exercise}"
                seen[name] = seen.get(name, 0) + 1
                if seen[name] > 1:
                    name += "abcdef"[seen[name] - 1]
            else:
                seen["I"] = seen.get("I", 0) + 1
                name = f"I{seen['I']}"
            usings = "".join(f"using static {n};\n" for n in needs.get(chapter, []) + [f"{chapter}.{n}" for n in names])
            parts.append(f"namespace {chapter} {{\n{usings}{as_class(name, code)}\n}}")
            names.append(name)
            count += 1
        out += parts
    target = ROOT / "tests" / "Snippets.g.cs"
    target.write_text("\n\n".join(out) + "\n", encoding="utf-8", newline="\n")
    print(f"{count} blocks written to {target.relative_to(ROOT)}")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main()
