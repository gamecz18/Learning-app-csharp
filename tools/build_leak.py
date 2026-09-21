"""Turn the parsed PPS test questions into Learning App question files."""
import json
import os
import re
import unicodedata

OUT_DIR = r"C:\Users\ivans\Documents\GitHub\Learning-app-csharp\questions\leak"

TOPICS = [
    ("01-pripojeni", ["adsl", "vdsl", "dsl", "isdn", "dial-up", "dialup", "catv", "230v", "agregac",
                      "fup", "splitter", "kabelov", "power line", "impulsy", "telefonn lince",
                      "analogov modem", "provider", "qos"]),
    ("02-mobilni-site", ["gsm", "gprs", "edge", "umts", "lte", "5g", "wimax", "cdma", "tdma", "fdma",
                         "burst", "bts", "node b", "utran", "rnc", "modulac", "mobiln", "radiov",
                         "handover", "roaming", "time slot", "timeslot", "multiplex", "psk", "gmsk",
                         "zakladov", "frekven"]),
    ("03-dns", ["dns", "bind", "named", "zonov", "resolver", "domenov", "soa", "ptr", "cname",
                "ddns", "nslookup", "in-addr", "root-servers", "iana", "nic"]),
    ("04-dhcp", ["dhcp", "bootp", "vypujc"]),
    ("05-elektronicka-posta", ["smtp", "pop3", "imap", "e-mail", "email", "postovn"]),
    ("06-nat", ["nat", "pat", "privatni adres", "winroute", "iptables"]),
    ("07-vlan", ["vlan", "trunk", "802.1q", "tagu", "tag "]),
    ("08-vpn", ["vpn", "tunel", "ipsec", "pptp", "l2tp", "gre"]),
    ("09-firewally", ["firewall"]),
    ("10-ups", ["ups", "akumulator", "overload", "line-interakt", "off-line", "on-line", "va]"]),
    ("11-smerovani", ["smerov", "router", "routovac", "rip", "ospf", "bgp", "igp", "egp", "is-is",
                      "cidr", "autonomn", "prefix", "preskok", "nix", "peering", "katenet",
                      "metrika", "icmp", "default route", "host-specific", "osi", "datagram"]),
    ("12-netware", ["netware", "novell", "nds", "ndps", "ipx", "nss", "svazk", "svazku", "bindery",
                    "tiskov", "objekt"]),
]


def fold(s):
    s = unicodedata.normalize("NFD", s.lower())
    return "".join(c for c in s if unicodedata.category(c) != "Mn")


def classify(q):
    blob = fold(" ".join([q["text"]] + [o["text"] for o in q["options"]] + [k["text"] for k in q["keys"]]))
    best, best_score = "13-ruzne", 0
    for name, keys in TOPICS:
        score = sum(blob.count(k) for k in keys)
        if score > best_score:
            best, best_score = name, score
    return best


TYPOS = {
    "ADSLpotřebujeme": "ADSL potřebujeme",
    "2Gb/sjde": "2 Gb/s, jde",
    "Intrernetu": "Internetu",
    "umožnňují": "umožňují",
    "zvláštˇ": "zvlášť",
}


def clean_text(t):
    for bad, good in TYPOS.items():
        t = t.replace(bad, good)
    t = re.sub(r"\s*\((1|\+)\)\s*", " ", t.strip())
    t = re.sub(r"\s*\(p[íi]semn[áa]\s*(odpov[ěe][ďd]\)?)?\s*", " ", t)
    t = re.sub(r"^\s*odpov[ěe][ďd]\)\s*", "", t)
    t = re.sub(r"\s*Vyberte jednu odpov[ěe][ďd]:?\s*", " ", t)
    t = re.sub(r"\s*P[ůu]vodn[ěe] bylo vypln[ěe]no takto:?\s*", " ", t)
    t = re.sub(r"\s+", " ", t).strip()
    if t and not t.endswith(("?", ":", ".")):
        t += ":"
    return t


# three questions the source marks in a way the parser cannot read
MANUAL = {
    135: {"correct_index": [3]},
    193: {"text": "Jakým typem záznamu je popsán odkaz na alias (přezdívku) v zónovém souboru DNS systému:",
          "answer": "CNAME"},
    258: {"text": "Od kterého roku bylo zavedeno beztřídní přidělování adres pomocí CIDR bloků? (číslo)",
          "answer": "1993"},
}


def main():
    questions = json.load(open("test_q2.json", encoding="utf-8"))
    for q in questions:
        fix = MANUAL.get(q["n"])
        if not fix:
            continue
        if "text" in fix:
            q["text"] = fix["text"]
        if "answer" in fix:
            q["fill"] = [fix["answer"]]
        for i in fix.get("correct_index", []):
            q["options"][i]["correct"] = True
    images = json.load(open("q_images.json", encoding="utf-8")) if os.path.exists("q_images.json") else {}

    buckets = {}
    skipped = []
    for q in questions:
        text = clean_text(q["text"])
        if not text:
            skipped.append((q["n"], "prázdný text"))
            continue

        block = [f"Otázka: {text}"]
        img = images.get(str(q["n"]))
        if img:
            block.append(f"Obrázek: {img}")

        def clean_answer(a):
            return re.sub(r"^\s*odpov[ěe][ďd]\)\s*", "", a).strip()

        if q["options"]:
            correct = [o["letter"] for o in q["options"] if o["correct"]]
            if not correct:
                skipped.append((q["n"], "bez označené odpovědi"))
                continue
            letters = "ABCDEFGHIJ"
            for i, o in enumerate(q["options"]):
                block.append(f"{letters[i]}) {o['text']}")
            correct = [letters[i] for i, o in enumerate(q["options"]) if o["correct"]]
            block.append("Odpověď: " + ", ".join(correct))
        elif q["keys"]:
            answers = [k["text"] for k in q["keys"]]
            multi = sum(1 for k in q["keys"] if k["marker"] == "+") > 1
            answers = [clean_answer(a) for a in answers]
            joined = " · ".join(answers) if multi else answers[0]
            block.append("Odpověď: " + joined)
        elif q["fill"]:
            block.append("Odpověď: " + " | ".join(dict.fromkeys(clean_answer(f) for f in q["fill"])))
        else:
            skipped.append((q["n"], "bez odpovědi"))
            continue

        block.append(f"Poznámka: Otázka z testu PPS, č. {q['n']} (str. {q['page']}).")
        buckets.setdefault(classify(q), []).append("\n".join(block))

    os.makedirs(OUT_DIR, exist_ok=True)
    for name, blocks in sorted(buckets.items()):
        path = os.path.join(OUT_DIR, f"{name}.multi.txt")
        with open(path, "w", encoding="utf-8") as f:
            f.write("\n---\n".join(blocks) + "\n")
        print(f"{name}: {len(blocks)}")
    print("celkem:", sum(len(b) for b in buckets.values()))
    print("vynecháno:", len(skipped), skipped)


if __name__ == "__main__":
    main()
