"""Render the illustration belonging to every image-dependent test question.

In the source PDF the picture is printed ABOVE the question that refers to it,
so each image block is attached to the next question in reading order.
Questions that refer to coloured text instead of a picture (for example
"U výrazu 195.178.88/23 je zvýrazněná část") get their own text region rendered.
"""
import json
import os
import re

import pymupdf

PDF = r"C:\Users\ivans\Downloads\PPS-Test-1_7.pdf"
OUT = r"C:\Users\ivans\Documents\GitHub\Learning-app-csharp\questions\leak\obrazky"

PATTERN = re.compile(
    r"obr[áa]zk|obr[áa]zku|zv[ýy]razn|n[íi][žz]e uveden|uveden[ée] [řr][áa]dky|modrou [šs]ipkou", re.I
)


def main():
    questions = json.load(open("test_q2.json", encoding="utf-8"))
    by_n = {q["n"]: q for q in questions}
    targets = {n for n, q in by_n.items() if PATTERN.search(q["text"])}
    targets |= {98, 99, 100, 101}  # questions about the routing table printed on page 16

    # a few places the automatic pairing cannot get right (shared table, coloured text)
    OVERRIDES = {
        97: ("text", None, None),
        98: ("image", 15, (69, 295, 481, 521)),
        99: ("image", 15, (153, 612, 416, 725)),
        100: ("image", 15, (69, 295, 481, 521)),
        101: ("image", 15, (69, 295, 481, 521)),
    }

    doc = pymupdf.open(PDF)

    # authoritative question start positions, taken from the same parse
    starts = []  # (page, y_top, n)
    expected = 1
    for page in doc:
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
            m = re.match(r"^(\d{1,3})[\.\s]", txt)
            if m and int(m.group(1)) == expected:
                starts.append((page.number, bbox[1], expected))
                expected += 1

    print("nalezeno začátků otázek:", len(starts), "z", len(questions))

    def next_question(pno, y):
        for p2, y2, n in starts:
            if p2 > pno or (p2 == pno and y2 > y):
                return n
        return None

    # Picture and question appear in either order on the page, but they always come in
    # the same sequence, so pair the n-th picture with the n-th picture question.
    q_pos = {n: (p, y) for p, y, n in starts}
    img_for_q = {}
    for page in doc:
        blocks = [pymupdf.Rect(b["bbox"]) for b in page.get_text("dict")["blocks"] if b.get("type") == 1]
        blocks = [b for b in blocks if b.get_area() > 8000]
        blocks.sort(key=lambda r: r.y0)
        merged = []
        for r in blocks:
            if merged and r.y0 - merged[-1].y1 < 30:
                merged[-1] |= r
            else:
                merged.append(+r)
        if not merged:
            continue
        here = sorted((y, n) for n, (p, y) in q_pos.items() if p == page.number and n in targets)
        if len(here) == len(merged):
            for (y, n), rect in zip(here, merged):
                img_for_q[n] = (page.number, rect)
        else:
            print(f"  ! p{page.number + 1}: {len(merged)} obrázků, {len(here)} otázek -> nejbližší")
            for rect in merged:
                cands = [(0 if rect.y0 <= y <= rect.y1 else min(abs(y - rect.y1), abs(rect.y0 - y)), n)
                         for y, n in here]
                if not cands:
                    continue
                dist, n = min(cands)
                if dist > 220:
                    continue
                img_for_q[n] = (page.number, img_for_q[n][1] | rect if n in img_for_q else +rect)

    os.makedirs(OUT, exist_ok=True)
    mapping = {}
    for n in sorted(targets):
        if n in OVERRIDES:
            kind, pno, box = OVERRIDES[n]
            if kind == "image":
                img_for_q[n] = (pno, pymupdf.Rect(box))
            else:
                img_for_q.pop(n, None)
        if n in img_for_q:
            pno, rect = img_for_q[n]
            clip = pymupdf.Rect(rect.x0 - 6, rect.y0 - 6, rect.x1 + 6, rect.y1 + 6)
            kind = "obrázek"
        else:
            # no picture: render the question's own region (coloured text, listings)
            pos = [(p, y, m) for p, y, m in starts if m == n]
            if not pos:
                print("  přeskočeno (bez pozice):", n)
                continue
            pno, top, _ = pos[0]
            page = doc[pno]
            bottom = page.rect.height - 40
            for p2, y2, m in starts:
                if p2 == pno and y2 > top + 2:
                    bottom = min(bottom, y2 - 6)
            clip = pymupdf.Rect(40, max(28, top - 6), page.rect.width - 40, bottom)
            kind = "text"
        page = doc[pno]
        clip = clip & page.rect
        if clip.get_area() < 500:
            print("  přeskočeno (malá oblast):", n)
            continue
        pix = page.get_pixmap(clip=clip, matrix=pymupdf.Matrix(2, 2))
        name = f"q{n:03d}.png"
        pix.save(os.path.join(OUT, name))
        mapping[str(n)] = f"obrazky/{name}"
        print(f"  q{n:03d} p{pno + 1} {kind} {int(clip.width)}x{int(clip.height)}")

    json.dump(mapping, open("q_images.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("uloženo:", len(mapping))


if __name__ == "__main__":
    main()
