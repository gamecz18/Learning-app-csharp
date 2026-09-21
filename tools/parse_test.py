"""Parse PPS-Test-1_7.pdf into structured questions.

Three formats appear in the file:
  A/B  question + lettered options ("a." or "a)"), the correct ones highlighted green
  C    question + answer key lines ("+" multi answer, "-" single answer, "✎" written answer)
Fill-in questions have the answer as a plain (usually green) line.
"""
import json
import re

import pymupdf

PDF = r"C:\Users\ivans\Downloads\PPS-Test-1_7.pdf"

OPTION_RE = re.compile(r"^([a-jA-J])[\.\)]\s+(.+)$")
KEY_RE = re.compile(r"^([+\-\u270e])\s*(.+)$")


def near(c, target, tol=0.2):
    return c is not None and all(abs(a - b) <= tol for a, b in zip(c, target))


def main():
    doc = pymupdf.open(PDF)
    questions = []
    cur = None
    expected = 1

    for page in doc:
        highlights, banners = [], []
        for d in page.get_drawings():
            f = d.get("fill")
            if near(f, (0, 1, 0)):
                highlights.append(d["rect"])
            elif near(f, (0, 0.502, 0), 0.05):
                banners.append(d["rect"])

        images = [pymupdf.Rect(b["bbox"]) for b in page.get_text("dict")["blocks"] if b.get("type") == 1]

        lines = []
        for b in page.get_text("dict")["blocks"]:
            if b.get("type") != 0:
                continue
            for line in b["lines"]:
                txt = "".join(s["text"] for s in line["spans"]).strip()
                if txt:
                    lines.append((line["bbox"], txt))
        lines.sort(key=lambda t: (round(t[0][1]), t[0][0]))

        for bbox, txt in lines:
            r = pymupdf.Rect(bbox)
            marked = any((r & h).get_area() > 0.3 * r.get_area() for h in highlights)
            if any((r & b).get_area() > 0.5 * r.get_area() for b in banners):
                continue  # section banner
            if re.fullmatch(r"\d{1,3}", txt) and bbox[1] < 60:
                continue  # page number in the top margin

            # a line may contain the start of the next question ("g. kruhovou 110.Jakým ...")
            parts = []
            rest = txt
            while True:
                m = re.search(r"(?:^|\s)(%d)\.\s*" % expected, rest)
                if not m or m.start() == 0 and rest.startswith(str(expected)):
                    break
                parts.append(rest[:m.start()].strip())
                rest = rest[m.start():].lstrip()
                expected += 1
            parts.append(rest.strip())
            expected -= max(0, len(parts) - 1)  # re-count below

            for piece in [p for p in parts if p]:
                m = re.match(r"^(\d{1,3})[\.\s]\s*(.*)$", piece)
                if m and int(m.group(1)) == expected:
                    cur = {
                        "n": expected,
                        "page": page.number + 1,
                        "text": m.group(2).strip(),
                        "options": [],
                        "keys": [],
                        "fill": [],
                        "has_image": False,
                    }
                    questions.append(cur)
                    expected += 1
                    continue
                if cur is None:
                    continue

                # an inline written answer ("... (číslo): ✎150")
                if "✎" in piece and not piece.startswith("✎"):
                    head, _, tail = piece.partition("✎")
                    if cur["text"] and not cur["options"] and not cur["keys"]:
                        cur["text"] += " " + head.strip()
                        if tail.strip():
                            cur["keys"].append({"marker": "✎", "text": tail.strip(), "correct": True})
                        continue

                mo = OPTION_RE.match(piece)
                mk = KEY_RE.match(piece)
                if mo and not cur["keys"]:
                    cur["options"].append(
                        {"letter": mo.group(1).upper(), "text": mo.group(2).rstrip(" *"), "correct": marked}
                    )
                elif mk:
                    cur["keys"].append({"marker": mk.group(1), "text": mk.group(2).rstrip(" *"), "correct": mk.group(1) != "-" or True})
                elif cur["options"]:
                    # an option may continue on the next line, or two options may share one
                    inline = re.match(r"^(.*?)\s+([a-jA-J])[\.\)]\s+(.+)$", piece)
                    if inline and len(cur["options"]) < 10:
                        if inline.group(1):
                            cur["options"][-1]["text"] += " " + inline.group(1).rstrip(" *")
                        cur["options"].append({"letter": inline.group(2).upper(),
                                               "text": inline.group(3).rstrip(" *"), "correct": marked})
                        continue
                    cur["options"][-1]["text"] += " " + piece.rstrip(" *")
                    cur["options"][-1]["correct"] = cur["options"][-1]["correct"] or marked
                elif cur["keys"]:
                    cur["keys"][-1]["text"] += " " + piece.rstrip(" *")
                elif marked:
                    cur["fill"].append(piece.rstrip(" *"))
                else:
                    cur["text"] += " " + piece

            if cur is not None and any((r & i).get_area() > 0 for i in images):
                cur["has_image"] = True

        # images on the page belong to the question being read there
        for img in images:
            for q in questions[::-1]:
                if q["page"] == page.number + 1:
                    q["has_image"] = True
                    break

    for q in questions:
        q["text"] = re.sub(r"\s+", " ", q["text"]).strip()
        for o in q["options"]:
            o["text"] = re.sub(r"\s+", " ", o["text"]).strip()
        for k in q["keys"]:
            k["text"] = re.sub(r"\s+", " ", k["text"]).strip()

    json.dump(questions, open("test_q2.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    dump = []
    for q in questions:
        kind = "MC" if q["options"] else ("KEY" if q["keys"] else "FILL")
        n_correct = sum(1 for o in q["options"] if o["correct"])
        dump.append(f'[{q["n"]}] ({kind}, p{q["page"]}, correct={n_correct}) {q["text"]}')
        for o in q["options"]:
            dump.append(f'    {"*" if o["correct"] else " "} {o["letter"]}) {o["text"]}')
        for k in q["keys"]:
            dump.append(f'    {k["marker"]} {k["text"]}')
        for f in q["fill"]:
            dump.append(f"    = {f}")
        dump.append("")
    open("test_q2_dump.txt", "w", encoding="utf-8").write("\n".join(dump))

    mc = [q for q in questions if q["options"]]
    print("total:", len(questions), "MC:", len(mc),
          "KEY:", sum(1 for q in questions if q["keys"] and not q["options"]),
          "FILL-only:", sum(1 for q in questions if not q["options"] and not q["keys"]))
    print("MC single:", sum(1 for q in mc if sum(o["correct"] for o in q["options"]) == 1))
    print("MC multi:", sum(1 for q in mc if sum(o["correct"] for o in q["options"]) > 1))
    print("MC none:", [q["n"] for q in mc if not any(o["correct"] for o in q["options"])])
    print("numbers missing:", [n for n in range(1, questions[-1]["n"] + 1)
                               if n not in {q["n"] for q in questions}])


if __name__ == "__main__":
    main()
