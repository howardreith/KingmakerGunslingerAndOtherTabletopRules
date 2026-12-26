"""Applies the rule of FirearmSnapShotProbe's two-user verdict to the recorded cases, and to spoilt copies that must fail.

Usage: python check_opposed_shots.py [record.json]   (default: the run of 26 December 2026, 14:02:29 UTC)
"""
import copy
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
# case: shots in order, paper cartridges at the start, cartridges the reload uses, is the foe's pistol loaded
CASES = {
    "reload-answered": (["foe", "reactor"], 20, 1, True),
    "empty-foe-party-cartridges": ([], 20, 0, False),
    "empty-foe-no-cartridges": ([], 0, 0, False),
    "loaded-foe": (["foe"], 20, 0, True),
}


def faults(case, row):
    shots, paper, spent, loaded = CASES[case]
    made = [shot["by"] for shot in row["shots"]]
    out = []
    if made != shots:
        out.append("shots %s, expected %s" % (made, shots))
    if any(not shot["opportunity"] or shot["roll"] is None for shot in row["shots"]):
        out.append("a shot without a completed opportunity roll")
    if len({shot["item"] for shot in row["shots"]}) != len(set(made)):
        out.append("two users share a pistol, or one user has two")
    if row["left"] != [row["before"][0] - shots.count("reactor"), row["before"][1] - shots.count("foe")]:
        out.append("opportunities left %s of %s" % (row["left"], row["before"]))
    stock = row["cartridges"]
    if (stock["paperCartridges"], stock["blackPowder"], stock["leadBalls"]) != (paper - spent, 20, 20):
        out.append("party stock changed")
    if row["rounds"] != [0, 1 if loaded and "foe" not in shots else 0]:
        out.append("chambers %s" % row["rounds"])
    if not row["quiet"]:
        out.append("something still runs")
    return out


def spoilt(row):
    def change(edit):
        value = copy.deepcopy(row)
        edit(value)
        return value
    extra = {"by": "foe", "item": 1, "roll": 10, "opportunity": True}
    yield "extra shot", change(lambda v: v["shots"].append(copy.deepcopy(v["shots"][-1]) if v["shots"] else extra))
    if row["shots"]:
        yield "missing shot", change(lambda v: v["shots"].pop())
        yield "roll not completed", change(lambda v: v["shots"][0].update(roll=None))
    if len(row["shots"]) > 1:
        yield "wrong order", change(lambda v: v["shots"].reverse())
    yield "shooter charged once more", change(lambda v: v["left"].__setitem__(0, v["left"][0] - 1))
    yield "foe charged once more", change(lambda v: v["left"].__setitem__(1, v["left"][1] - 1))
    yield "one more party cartridge used", change(lambda v: v["cartridges"].update(paperCartridges=v["cartridges"]["paperCartridges"] - 1))
    yield "a round left in the foe's pistol", change(lambda v: v["rounds"].__setitem__(1, 1))
    yield "still running", change(lambda v: v.update(quiet=False))


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "runs", "20261226T140229Z-reactions-candidate.json")
    with open(path, encoding="utf-8") as stream:
        record = json.load(stream)
    opposed = record["launches"][0]["measured"]["followUpSnapShot"]["cases"]["opposed"]
    wrong = 0
    print("record %s, package %s" % (record["run"], record["package"]["producerCommit"][:12]))
    for case, row in opposed.items():
        found = faults(case, row)
        wrong += bool(found)
        print("%-28s as recorded: %s" % (case, "; ".join(found) or "accepted"))
        for name, value in spoilt(row):
            found = faults(case, value)
            wrong += not found
            print("    %-34s %s" % (name, "rejected: " + "; ".join(found) if found else "ACCEPTED, THE RULE IS TOO WEAK"))
    print("wrong verdicts: %d" % wrong)
    return 1 if wrong or set(opposed) != set(CASES) else 0


if __name__ == "__main__":
    sys.exit(main())
