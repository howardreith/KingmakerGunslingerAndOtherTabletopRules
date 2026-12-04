"""Validate observed ant joint anchors against the same published geometry exports."""
import argparse
import base64
from collections import defaultdict
import hashlib
from itertools import combinations
import json
import math
from pathlib import Path
import struct


def mesh(path):
    raw = path.read_bytes().replace(b"\r\n", b"\n")
    payload = json.loads(raw)
    data = base64.b64decode(payload["data"], validate=True)
    n, t = payload["vertexCount"], payload["triangleCount"]
    if len(data) != 64*n + 12*t:
        raise ValueError(f"Unexpected geometry format for {path.name}")
    vertices = [struct.unpack_from("<3f", data, 12*i) for i in range(n)]
    edges = defaultdict(set)
    for i in range(t):
        triangle = struct.unpack_from("<3i", data, 32*n + 12*i)
        for a, b in combinations(triangle, 2):
            edges[a].add(b)
            edges[b].add(a)
    weights = []
    for i in range(n):
        start = 32*n + 12*t + 32*i
        weights.append({payload["bones"][bone]: weight for bone, weight in
                        struct.iter_unpack("<if", data[start:start + 32]) if weight > 0})
    return vertices, edges, weights, hashlib.sha256(raw).hexdigest()


def check_anchors(path, anchors):
    positions, links, weights, digest = mesh(path)
    if len(anchors) != 6:
        raise ValueError(f"Expected six published ant feet for {path.name}")
    output = {}
    for foot, rows in anchors.items():
        lower = f"{foot[0]}_Leg{foot[-1]}_Lower"
        a, b, c = (row["vertex"] for row in rows)
        for row in rows:
            weight = weights[row["vertex"]]
            if (row["lowerLegBone"] != lower or row["footBone"] != foot or
                    not math.isclose(weight.get(lower, 0.), row["lowerLegWeight"], abs_tol=1e-6) or
                    not math.isclose(weight.get(foot, 0.), row["footWeight"], abs_tol=1e-6)):
                raise ValueError(f"Native weight identity differs for {path.name}:{foot}")
        if len({a, b, c}) != 3 or a not in links[b] or c not in links[b]:
            raise ValueError(f"Native vertices are not connected in {path.name}:{foot}")
        if (weights[a].get(lower, 0.) < .99 or weights[b].get(lower, 0.) < .20 or
                weights[b].get(foot, 0.) < .20 or weights[c].get(foot, 0.) < .99):
            raise ValueError(f"The connected native points do not span the weighted joint in {path.name}:{foot}")
        output[foot] = {"vertices": [a, b, c], "authoredWeights": [weights[i] for i in (a, b, c)],
                        "bindEdgeLengthsModelSpace": [math.dist(positions[a], positions[b]), math.dist(positions[b], positions[c])]}
    return {"publishedAsset": path.name, "publishedAssetLfSha256": digest, "paths": output}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("asset_root", type=Path)
    parser.add_argument("scoped_trace", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    data = args.scoped_trace.read_bytes().replace(b"\r\n", b"\n")
    observed = json.loads(data)
    result = {"session": observed["session"], "producer": observed["source"],
              "scopedTraceLfSha256": hashlib.sha256(data).hexdigest(),
              "variants": {variant: check_anchors(args.asset_root / f"giant-ant-{variant}-mesh.json",
                                                   record["weightedJointAnchors"])
                           for variant, record in observed["variants"].items()}}
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
