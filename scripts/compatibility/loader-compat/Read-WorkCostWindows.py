"""LEGACY reader: turns the frame files of the work-cost sessions of 2026-12-29 into one row per window.

It reads only what the harness wrote before commit d1985d15b: the columns below and exactly these eight windows. Any other file, such as
one with engine frame numbers or a long walk, is refused. Newer launches carry their own summary beside each file in harness-result.json.

Usage: python -I Read-WorkCostWindows.py <output.csv> <build>=<session directory> [...]
Sessions are listed in the order they were run. A session directory is only read. The totals per activity and build
are printed. "Same or previous sample": the collection counter is read at the end of a frame, so the collection that
made a frame long can already show in the sample before it. Overlap is a count, not a cause.
"""
import csv
import glob
import json
import os
import sys

COLUMNS = ['frame', 'frame_ms', 'gc_changed']
ORDER = ['still1', 'walk1', 'still2', 'walk2', 'still3', 'walk3', 'fight1', 'fight2']
HEAD = ('build,launch,session,window,frames,intervals_not_sampled,seconds,median_ms,p95_ms,p99_ms,max_ms,above_33,above_50,above_100,'
        'samples_with_collection,above_50_with_collection_in_same_sample,above_50_with_collection_in_same_or_previous_sample,'
        'shots,mean_positive_heap_change_bytes_per_frame')


def windows_in(value):
    """The object that holds the windows, wherever the step filed it."""
    if isinstance(value, dict):
        if 'walk1' in value and 'still1' in value:
            return value
        value = list(value.values())
    if isinstance(value, list):
        for item in value:
            found = windows_in(item)
            if found:
                return found
    return None


def main():
    lines, totals, launches = [HEAD], {}, {}
    for spec in sys.argv[2:]:
        build, session = spec.split('=', 1)
        launches[build] = launch = launches.get(build, 0) + 1
        found = glob.glob(os.path.join(session, '01-*', 'harness'))
        if len(found) != 1:
            raise SystemExit('expected one launch in ' + session)
        with open(os.path.join(found[0], 'harness-result.json'), encoding='utf-8-sig') as source:
            record = windows_in(json.load(source))
        for name in ORDER:
            with open(os.path.join(found[0], 'frames-' + name + '.csv'), encoding='utf-8-sig') as source:
                lines_read = list(csv.reader(source))
            if not lines_read or lines_read[0] != COLUMNS:
                raise SystemExit('%s has the columns %s, not %s: this reader is for the sessions of 2026-12-29 only' % (name, lines_read[:1], COLUMNS))
            rows = [(float(row[1]), int(row[2])) for row in lines_read[1:]]
            ms = sorted(row[0] for row in rows)

            def at(share):
                return ms[max(0, -(-int(share * 1000) * len(ms) // 1000) - 1)]

            slow = [i for i, row in enumerate(rows) if row[0] > 50]
            same = sum(rows[i][1] for i in slow)
            near = sum(1 for i in slow if rows[i][1] or i and rows[i - 1][1])
            window, seconds = record[name], sum(ms) / 1000
            lines.append(','.join(map(str, [
                build, launch, os.path.basename(os.path.normpath(session)).split('-')[0], name, len(rows), window['missed'], round(seconds, 2),
                at(.5), at(.95), at(.99), ms[-1], sum(x > 33.3 for x in ms), len(slow), sum(x > 100 for x in ms), sum(row[1] for row in rows),
                same, near, window.get('shots', ''), window['managedBytesPerFrame']])))
            activity = {'s': 'standing', 'w': 'walking', 'f': 'fighting'}[name[0]]
            for group in (activity, 'total'):
                total = totals.setdefault((group, build), [0] * 5)
                for i, value in enumerate((seconds, len(slow), same, near, sum(row[1] for row in rows))):
                    total[i] += value
    with open(sys.argv[1], 'w', newline='', encoding='utf-8') as target:
        target.write('\n'.join(lines) + '\n')
    for (group, build), total in totals.items():
        print('%-9s %-12s %6.1f s, above 50 ms %d, with a collection in the same sample %d, same or previous %d, collections %d'
              % ((group, build) + tuple([total[0]] + total[1:])))


if __name__ == '__main__':
    main()
