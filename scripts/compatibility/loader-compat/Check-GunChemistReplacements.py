"""Check Playtest 3 real-time rows and the first actions of the natural successor.

Pass a series harness-result.json and (if needed) an edges harness-result.json.
This is a scoped result. It never changes a session's original verdict.
"""
from argparse import ArgumentParser
from copy import deepcopy
from hashlib import sha256
from pathlib import Path
import json

# Expected direct effects, independent of the recorded layer. 0 means ordinary.
EXPECTED = {
    "durableBasic": (1, 0, 0),
    "durableFull": (1, 2, 2),
    "replaceFull": (1, 2, 2),
    "replaceBasic": (1, 0, 0),
    "replaceOrdinary": (0, 2, 2),
    "switch": (1, 0, 0),
    "last": (1, 0, 0),
}


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def shot(x, action, roll, load, command, target, ordinal, effect, balance, paper):
    paid = effect != 0
    actor = x["actorId"]
    item = x["itemBefore"]["instanceHash"]
    require(load["succeeded"] and load["paid"] == paid, "purchase")
    require(load["nextBar"] == load["fullBar"] == load["uses"] == action["uses"] == balance, "balance")
    require(load["stock"]["paperCartridges"] == action["stock"]["paperCartridges"] == paper, "stock")
    state = load["item"]
    require(state["instanceHash"] == item == roll["itemId"] and state["loadedRounds"] == 1
            and state["loadedAmmunition"] == "kmg.ammunition.paper-cartridge", "exact load")
    require(state["layerStatus"] == ("Present" if paid else "Absent"), "layer")
    if paid:
        require(f";modifier={effect};" in state["record"] and state["deadlineTicks"] > state["observedTicks"],
                "modifier or expiry")
    if ordinal:
        require(load["command"] == command and load["target"] == target, "stale reload")
    require(action["frame"] >= load["frame"] and action["brain"] and action["selected"], "command timing")
    require(command == action["command"] == action["owner"] == roll["commandId"]
            and actor == action["actor"] == roll["actorId"] and roll["hand"] == "primary", "owner")
    require(len(action["rolls"]) == 1 and action["rolls"][0]["rollId"] == roll["rollId"]
            and target == action["target"] == roll["targetId"] == action["rolls"][0]["target"], "recipient")
    require(roll["bound"] and roll["ordinal"] == ordinal and roll["observed"]["hit"]
            and roll["receipt"] == ("live" if paid else "ordinary") + "/1/0", "receipt")
    contact = {1: "Fire", 2: "Acid"}.get(effect)
    require(roll["delivered"] == paid and (roll["applied"] > 0 if paid else roll["applied"] == 0)
            and roll.get("contact") == (f"{contact}/{target}/{actor}/{effect}" if paid else None), "delivery")


def check(key, x, *, historical=False):
    require(x["handled"] and x["fullAttack"] and x["earned"] == x["firstRolls"] == 3
            and x["result"] == "Success" and not x["forced"] and not x["ignoreCooldown"], "first command")
    require(x.get("passed") is True or (historical and key=="replaceOrdinary" and not x["deadA"]),
            "original row failure")
    current = x["commandId"]
    successor = (x.get("next") or {}).get("command")
    require(x["opening"]["accepted"] and x["opening"]["command"] == x["opening"]["owner"]
            and x["opening"]["order"] and all(a["order"] == x["opening"]["order"] for a in x["actions"]),
            "accepted order")
    require(len(x["targets"]) == 3 and len(set(x["targets"])) == (3 if key.startswith("replace") else 1),
            "intended targets")
    if key.startswith("replace"):
        if key == "replaceOrdinary" and not x["deadA"]:
            require(x["a"]["hpLeft"] == 1 and x["loads"][1]["victimHP"] < 0, "no observed loss of A")
        else:
            require(x["deadA"], "first kill")
        require(x["deadB"] or x["downB"], "no loss of B")
    require(current and (key == "replaceOrdinary" or successor) and current != successor, "missing successor")
    effects = EXPECTED[key]
    balance = 1 if key == "last" else 11
    require(x["usesBefore"] == balance and x["stockBefore"]["paperCartridges"] == 24, "initial resources")
    loads = [e for e in x["events"] if e["event"] == "reload"]
    actions = [e for e in x["events"] if e["event"] == "action"]
    # The longer preload sample may already be observing the third
    # command. Only trim it after both earlier commands have ended.
    receipts = x["receipts"] + x.get("successorReceipts", [])
    partial = historical and key == "replaceOrdinary" and not x["deadA"] and not successor
    require(len(x.get("successorReceipts", [])) in ((0,) if partial else (2, 3)), "successor coverage")
    require(all(r["rollId"] for r in receipts) and
            len({r["rollId"] for r in receipts}) == len(receipts), "duplicate roll")
    if len(actions) > len(receipts):
        cutoff = actions[len(receipts)]["frame"]
        ended = {e["command"] for e in x["events"] if e["event"] == "ended" and e["frame"] < cutoff}
        require(len(receipts) == 6 and current in ended and successor in ended
                and all(a["command"] not in (current, successor) for a in actions[6:]), "extra roll")
        actions = actions[:6]
    require(len(x["receipts"]) == 3 and (4 if successor else 3) <= len(receipts) <= 6 and len(actions) == len(receipts)
            and len({r["receiptId"] for r in receipts}) == len(receipts), "missing or extra roll")
    if not historical:
        require(len(loads)>=len(receipts) and all(load.get("transaction") for load in loads) and
                len(set(load["transaction"] for load in loads))==len(loads), "duplicate or missing transaction")
    until = 0
    for i, roll in enumerate(receipts):
        event = actions[i]
        require(event["order"] == event["current"] == x["opening"]["order"]
                and event["owner"] == event["command"] and not event["originalCancelled"],
                "action owner or order")
        if i < 3:
            require(x["actions"][i] == event and x["loads"][i] == loads[i], "summary mismatch")
        payment = loads[i]
        if i < 3:
            effect = effects[i]
        else:
            # The first load for the next command precedes the old firing
            # marker's expiry. Its own preparation clock is independent.
            if i == 3:
                require(payment["allowanceSpent"] and payment["frame"] > actions[2]["frame"], "opening timing")
            full = key in ("durableFull", "replaceFull", "replaceOrdinary")
            if historical:
                effect = 2 if i > 3 and full else 0
            else:
                effect = 2 if full or (key.endswith("Basic") and payment["item"]["observedTicks"] >= until) else 0
        if not historical:
            before = payment["before"]
            require(before["actor"] == x["actorId"] and before["hand"] == "main" and
                    before["item"]["instanceHash"] == x["itemBefore"]["instanceHash"], "wrong load")
            require(before["uses"] == before["nextBar"] == before["fullBar"] == balance and
                    before["stock"]["paperCartridges"] == 24-i, "preparation state")
            when = payment["item"]["observedTicks"]
            require(before["purchased"] == (when < until), "purchase window")
            if effect and when >= until:
                until = when + 60_000_000
            if i == 3:
                origin = before["origin"]
                require(origin and origin["occasion"] in ("Opening","AutoUse") and origin["exact"] and
                        origin["selected"] and origin["command"] and origin["actor"]==x["actorId"] and
                        origin["item"]==x["itemBefore"]["instanceHash"], "automatic origin")
        balance -= int(effect != 0)
        shot(x, actions[i], roll, payment, current if i < 3 else successor,
             x["targets"][min(i, 2)], i if i < 3 else i - 3, effect, balance, 23 - i)


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("result", type=Path, nargs="+")
    parser.add_argument("--historical", action="store_true",
                        help="use v0.0.212 ordinary successor rules and allow its historical partial preload")
    args = parser.parse_args()
    if args.historical:
        print("Historical v0.0.212 rules only. These observations cannot qualify the new reload policy.")
    rows = {}
    for path in args.result:
        data = path.read_bytes()
        doc = json.loads(data.decode("utf-8-sig"))
        print(sha256(data).hexdigest(), "original", doc["status"])
        (record,) = [v for k, v in doc.items() if k.startswith("kmgDeedLifecycle_")]
        for key, row in record["replacement"].items():
            if key == "replaceOrdinary" and "passed" in row:
                check(key, row, historical=args.historical)
                print(key, "strict row", row["passed"], "death A", row["deadA"],
                      "three shots checked, observed successor rolls", len(row.get("successorReceipts", [])))
                if key in rows and not row["deadA"]:
                    continue
                if key in rows and not rows[key]["deadA"]:
                    del rows[key]
            if key in EXPECTED and "passed" in row:
                require(key not in rows, "duplicate complete case")
                rows[key] = row
    for key in EXPECTED:
        check(key, rows[key], historical=args.historical)
        print(key, "first three plus", len(rows[key].get("successorReceipts", [])), "successor shots")
    for key in EXPECTED:
        if not rows[key].get("successorReceipts"):
            continue
        for mutation in ("short", "duplicate", "order", "owner", "debit", "layer", "twice"):
            changed = deepcopy(rows[key])
            actions = [e for e in changed["events"] if e["event"] == "action"]
            if mutation in ("debit", "layer", "twice"):
                load = [e for e in changed["events"] if e["event"] == "reload"][3]
                if mutation == "layer":
                    load["item"]["layerStatus"] = "Absent" if load["paid"] else "Present"
                else:
                    load["uses"] += 1 if mutation == "debit" else -1
            elif mutation == "short":
                changed["successorReceipts"] = changed["successorReceipts"][:1]
                changed["events"] = changed["events"][:changed["events"].index(actions[3])+1]
            elif mutation == "duplicate":
                duplicate = changed["receipts"][0]["rollId"]
                actions[4]["rolls"][0]["rollId"] = duplicate
                changed["successorReceipts"][1]["rollId"] = duplicate
            else:
                actions[4][mutation] = 0
            try:
                check(key, changed, historical=args.historical)
            except ValueError:
                continue
            raise ValueError(f"accepted {mutation} successor in {key}")
    for field, value in [("delivered", False), ("targetId", "wrong"), ("commandId", 0),
                         ("contact", None), ("applied", 0), ("receipt", "ordinary/1/0")]:
        changed = deepcopy(rows["replaceFull"])
        changed["successorReceipts"][1][field] = value
        try:
            check("replaceFull", changed, historical=args.historical)
        except ValueError:
            continue
        raise ValueError(f"accepted a bad successor {field}")


if __name__ == "__main__":
    main()
