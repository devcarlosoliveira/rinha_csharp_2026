#!/usr/bin/env python3
import argparse
import json
import datetime
import math
import sys


def parse_time(s):
    if s is None:
        return None
    try:
        if s.endswith('Z'):
            s2 = s[:-1] + '+00:00'
            dt = datetime.datetime.fromisoformat(s2)
        else:
            dt = datetime.datetime.fromisoformat(s)
        return dt.timestamp()
    except Exception:
        try:
            if '.' in s:
                fmt = '%Y-%m-%dT%H:%M:%S.%fZ'
            else:
                fmt = '%Y-%m-%dT%H:%M:%SZ'
            dt = datetime.datetime.strptime(s, fmt)
            return dt.replace(tzinfo=datetime.timezone.utc).timestamp()
        except Exception:
            return None


def percentile_sorted(arr, p):
    if not arr:
        return None
    n = len(arr)
    if n == 1:
        return arr[0]
    k = (p / 100.0) * (n - 1)
    f = math.floor(k)
    c = math.ceil(k)
    if f == c:
        return arr[int(k)]
    d0 = arr[int(f)] * (c - k)
    d1 = arr[int(c)] * (k - f)
    return d0 + d1


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--input', default='test/results-full.json')
    parser.add_argument('--bucket', type=float, default=10.0, help='bucket size in seconds')
    parser.add_argument('--out-csv', default='test/results-timeseries.csv')
    parser.add_argument('--out-summary', default='test/results-summary.json')
    args = parser.parse_args()

    counts = 0
    buckets = {}
    total_vals = []
    metric_name = 'http_req_duration'
    try:
        with open(args.input, 'r', encoding='utf-8', errors='ignore') as f:
            for line in f:
                line = line.strip()
                if not line:
                    continue
                try:
                    obj = json.loads(line)
                except Exception:
                    continue
                t = obj.get('type')
                if t != 'Point':
                    continue
                data = obj.get('data') or {}
                metric = data.get('metric') or data.get('name')
                if metric != metric_name:
                    continue
                time_s = data.get('time') or data.get('timestamp') or None
                value = data.get('value')
                if value is None or time_s is None:
                    continue
                ts = parse_time(time_s)
                if ts is None:
                    continue
                b = int(ts // args.bucket * args.bucket)
                val_ms = float(value) * 1000.0
                buckets.setdefault(b, []).append(val_ms)
                total_vals.append(val_ms)
                counts += 1
    except FileNotFoundError:
        print('Input file not found:', args.input, file=sys.stderr)
        sys.exit(2)

    if counts == 0:
        print('No data points found for metric', metric_name, file=sys.stderr)
        sys.exit(2)

    all_sorted = sorted(total_vals)
    overall = {
        'count': counts,
        'avg_ms': sum(total_vals) / counts,
        'min_ms': min(total_vals),
        'max_ms': max(total_vals),
        'p50_ms': percentile_sorted(all_sorted, 50),
        'p90_ms': percentile_sorted(all_sorted, 90),
        'p95_ms': percentile_sorted(all_sorted, 95),
        'p99_ms': percentile_sorted(all_sorted, 99),
    }

    rows = []
    for b in sorted(buckets.keys()):
        arr = sorted(buckets[b])
        n = len(arr)
        avg = sum(arr) / n
        r = {
            'bucket_start': b,
            'count': n,
            'avg_ms': avg,
            'min_ms': arr[0],
            'max_ms': arr[-1],
            'p50_ms': percentile_sorted(arr, 50),
            'p90_ms': percentile_sorted(arr, 90),
            'p95_ms': percentile_sorted(arr, 95),
            'p99_ms': percentile_sorted(arr, 99),
        }
        rows.append(r)

    import csv
    os_csv = args.out_csv
    try:
        with open(os_csv, 'w', newline='') as csvf:
            writer = csv.writer(csvf)
            writer.writerow(['bucket_start_iso', 'bucket_start_epoch', 'count', 'avg_ms', 'p50_ms', 'p90_ms', 'p95_ms', 'p99_ms', 'min_ms', 'max_ms'])
            for r in rows:
                iso = datetime.datetime.fromtimestamp(r['bucket_start'], tz=datetime.timezone.utc).isoformat()
                writer.writerow([iso, r['bucket_start'], r['count'], f"{r['avg_ms']:.3f}", f"{r['p50_ms']:.3f}", f"{r['p90_ms']:.3f}", f"{r['p95_ms']:.3f}", f"{r['p99_ms']:.3f}", f"{r['min_ms']:.3f}", f"{r['max_ms']:.3f}"])
    except Exception as e:
        print('Failed writing CSV:', e, file=sys.stderr)
        sys.exit(3)

    out_summary = {
        'metric': metric_name,
        'overall': overall,
        'buckets': rows
    }
    try:
        with open(args.out_summary, 'w') as sf:
            json.dump(out_summary, sf, indent=2)
    except Exception as e:
        print('Failed writing summary JSON:', e, file=sys.stderr)
        sys.exit(4)

    print('Processed', counts, 'points')
    print('Overall p50/p90/p95/p99 (ms):', f"{overall['p50_ms']:.3f}", f"{overall['p90_ms']:.3f}", f"{overall['p95_ms']:.3f}", f"{overall['p99_ms']:.3f}")
    print('CSV written to', args.out_csv)
    print('Summary JSON written to', args.out_summary)


if __name__ == '__main__':
    main()
