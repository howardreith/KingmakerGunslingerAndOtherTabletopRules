"""Reassess the two immutable C3 sequences without replacing their terminal verdicts."""
import argparse
from copy import deepcopy
from hashlib import sha256
import json
from pathlib import Path

# Exact results and matching staged observer DLLs. No access to game or saves.
INPUTS = {
    "sequence-reloads": ("d66705761cf8fe8d6a5bc3f200717aef9cdaea5e9273959e46516ad9d3f23b7c",
                         "c7122fb575d37ecbda1258076ed582becdf64e1aa55bb49ed44b2441397c065a"),
    "iteratives": ("279389a13118b259938395e39a7e886db336b388c9f06228c41acfee8e414606",
                   "78f8356ce568d6254fe80e3b7ef26ee3b43c7b1280ce0915661e464c5985c523"),
}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def effect(roll, code, actor, target):
    # This witness is susceptible with contact art available. Other fixtures
    # (e.g. immunity or missing assets) require their own evidence.
    hit = roll["observed"]["hit"]
    if not isinstance(hit, bool) or roll["actorId"] != actor or roll["targetId"] != target:
        return False
    paid = code is not None
    if roll["receipt"] != ("live" if paid else "ordinary") + "/1/0":
        return False
    if roll["delivered"] is not (paid and hit):
        return False
    if type(roll["applied"]) is not int:
        return False
    if not (paid and hit):
        return roll["applied"] == 0 and roll["contact"] is None
    element = {1: "Fire", 2: "Acid"}[code]
    return roll["applied"] > 0 and roll["contact"] == f"{element}/{target}/{actor}/{code}"


def delivery(row, n, repeats):
    actor, target = row["actorId"], row["targetId"]
    rolls = row["boundRolls"]
    if not actor or not target or actor == target or len(rolls) != n:
        return False
    last = 0
    for index, roll in enumerate(rolls):
        code = 1 if index == 0 else (2 if repeats else None)
        if not (roll["bound"] is True and roll["ordinal"] == index and
                roll["commandId"] == row["commandId"] and roll["hand"] == "primary" and
                roll["itemId"] == row["itemBefore"]["instanceHash"] and
                roll["receiptId"] > last and effect(roll, code, actor, target)):
            return False
        last = roll["receiptId"]
    return row["deliveries"] == sum(r["delivered"] for r in rolls)


def negatives(row, n, repeats):
    last = row["boundRolls"][-1]
    changes = [{"actorId": "other"}, {"targetId": "other"}, {"itemId": 0},
               {"contact": row["boundRolls"][0]["contact"]}]
    if repeats:
        changes.extend([{"applied": 0}, {"contact": None}, {"delivered": False},
                        {"contact": f"Acid/{row['actorId']}/{row['targetId']}/2"}])
        miss = deepcopy(row)
        miss["boundRolls"][-1]["observed"]["hit"] = False
        require(not delivery(miss, n, repeats), "miss credited as hit")
        miss["boundRolls"][-1].update(delivered=False, applied=0, contact=None)
        miss["deliveries"] -= 1
        require(delivery(miss, n, repeats), "clean paid miss rejected")
    else:
        changes.extend([{"applied": 1}, {"delivered": True, "applied": 1,
                        "contact": f"Acid/{last['targetId']}/{last['actorId']}/2"}])
    for change in changes:
        bad = deepcopy(row)
        bad["boundRolls"][-1].update(change)
        # Keep the redundant aggregate consistent even when a delivery vanishes.
        bad["deliveries"] = sum(r["delivered"] for r in bad["boundRolls"])
        require(not delivery(bad, n, repeats), f"accepted {change}")
    return len(changes) + int(repeats)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for label in INPUTS:
        parser.add_argument("--" + label, required=True, type=Path, nargs=2, metavar=("RESULT", "HARNESS"))
    args = vars(parser.parse_args())
    rejected = 0
    for label, hashes in INPUTS.items():
        raw, dll = (p.read_bytes() for p in args[label.replace("-", "_")])
        require((sha256(raw).hexdigest(), sha256(dll).hexdigest()) == hashes, "unmatched inputs")
        data = json.loads(raw.decode("utf-8-sig"))
        require(data["status"] == "failed", "expected original strict failure")
        probe = data["kmgDeedLifecycle_" + label]
        groups = probe["iteratives"] if label == "iteratives" else {"hasted": probe["sequenceReloads"]}
        for level, rows in groups.items():
            n = 2 if level == "level8" else 3
            for name in ("normal", "full", "armDuring", "offDuring"):
                row = rows[name]
                repeats = name in ("full", "armDuring")
                cost = n - 1 if repeats else 0
                require(row["receiptChecks"] and row["usesSpent"] == cost and
                        row["liveDischarges"] == cost + 1, "payment mismatch")
                require(delivery(row, n, repeats), "delivery mismatch")
                require(all(r["observed"]["hit"] for r in row["boundRolls"]), "missing positive hit")
                rejected += negatives(row, n, repeats)
                print(level, name, "additional uses", cost, "ordnance damage",
                      [r["applied"] for r in row["boundRolls"]], "terminal", row["commandResult"])
    print("Rejected", rejected, "mutations. Both original sessions remain FAIL.")


if __name__ == "__main__":
    main()
