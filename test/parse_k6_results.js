#!/usr/bin/env node
const fs = require("fs");
const readline = require("readline");

function parseArgs() {
  const out = {};
  const argv = process.argv.slice(2);
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (!a.startsWith("--")) continue;
    const k = a.replace(/^--/, "");
    const next = argv[i + 1];
    if (next && !next.startsWith("--")) {
      out[k] = next;
      i++;
    } else {
      out[k] = true;
    }
  }
  return out;
}

function percentileSorted(arr, p) {
  if (!arr || arr.length === 0) return null;
  arr = arr.slice().sort((a, b) => a - b);
  const n = arr.length;
  if (n === 1) return arr[0];
  const k = (p / 100) * (n - 1);
  const f = Math.floor(k);
  const c = Math.ceil(k);
  if (f === c) return arr[k];
  return arr[f] * (c - k) + arr[c] * (k - f);
}

(async function main() {
  const args = parseArgs();
  const input = args.input || "test/results-full.json";
  const bucketSec = parseFloat(args.bucket || "10");
  const outCsv = args["out-csv"] || "test/results-timeseries.csv";
  const outSummaryPath = args["out-summary"] || "test/results-summary.json";
  const metricName = "http_req_duration";

  if (!fs.existsSync(input)) {
    console.error("Input file not found:", input);
    process.exit(2);
  }

  const buckets = {};
  const totalVals = [];
  let counts = 0;

  const rl = readline.createInterface({
    input: fs.createReadStream(input),
    crlfDelay: Infinity,
  });
  for await (const line of rl) {
    if (!line) continue;
    let obj;
    try {
      obj = JSON.parse(line);
    } catch (e) {
      continue;
    }
    if (obj.type !== "Point") continue;
    const data = obj.data || {};
    const metric = obj.metric || data.metric || data.name;
    if (metric !== metricName) continue;
    const time_s = data.time || data.timestamp;
    const value = data.value;
    if (time_s == null || value == null) continue;
    const ts = Date.parse(time_s) / 1000;
    if (isNaN(ts)) continue;
    const b = Math.floor(ts / bucketSec) * bucketSec;
    const valMs = Number(value);
    if (!buckets[b]) buckets[b] = [];
    buckets[b].push(valMs);
    totalVals.push(valMs);
    counts++;
  }

  if (counts === 0) {
    console.error("No data points found for metric", metricName);
    process.exit(2);
  }

  totalVals.sort((a, b) => a - b);
  const overall = {
    count: counts,
    avg_ms: totalVals.reduce((s, x) => s + x, 0) / counts,
    min_ms: totalVals[0],
    max_ms: totalVals[totalVals.length - 1],
    p50_ms: percentileSorted(totalVals, 50),
    p90_ms: percentileSorted(totalVals, 90),
    p95_ms: percentileSorted(totalVals, 95),
    p99_ms: percentileSorted(totalVals, 99),
  };

  const rows = [];
  const keys = Object.keys(buckets)
    .map(Number)
    .sort((a, b) => a - b);
  for (const k of keys) {
    const arr = buckets[k].slice().sort((a, b) => a - b);
    const n = arr.length;
    const avg = arr.reduce((s, x) => s + x, 0) / n;
    rows.push({
      bucket_start: k,
      count: n,
      avg_ms: avg,
      min_ms: arr[0],
      max_ms: arr[arr.length - 1],
      p50_ms: percentileSorted(arr, 50),
      p90_ms: percentileSorted(arr, 90),
      p95_ms: percentileSorted(arr, 95),
      p99_ms: percentileSorted(arr, 99),
    });
  }

  // write CSV
  const csvHeader = [
    "bucket_start_iso",
    "bucket_start_epoch",
    "count",
    "avg_ms",
    "p50_ms",
    "p90_ms",
    "p95_ms",
    "p99_ms",
    "min_ms",
    "max_ms",
  ];
  const csvLines = [csvHeader.join(",")];
  for (const r of rows) {
    const iso = new Date(r.bucket_start * 1000).toISOString();
    const line = [
      iso,
      r.bucket_start,
      r.count,
      r.avg_ms.toFixed(3),
      r.p50_ms.toFixed(3),
      r.p90_ms.toFixed(3),
      r.p95_ms.toFixed(3),
      r.p99_ms.toFixed(3),
      r.min_ms.toFixed(3),
      r.max_ms.toFixed(3),
    ].join(",");
    csvLines.push(line);
  }
  fs.writeFileSync(outCsv, csvLines.join("\n"));

  const summaryObj = { metric: metricName, overall: overall, buckets: rows };
  fs.writeFileSync(outSummaryPath, JSON.stringify(summaryObj, null, 2));

  console.log("Processed", counts, "points");
  console.log(
    "Overall p50/p90/p95/p99 (ms):",
    overall.p50_ms.toFixed(3),
    overall.p90_ms.toFixed(3),
    overall.p95_ms.toFixed(3),
    overall.p99_ms.toFixed(3),
  );
  console.log("CSV written to", outCsv);
  console.log("Summary JSON written to", outSummaryPath);
})();
