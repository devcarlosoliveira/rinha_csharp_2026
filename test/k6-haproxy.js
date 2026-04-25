import http from "k6/http";
import { check, sleep } from "k6";
import { SharedArray } from "k6/data";
import { Trend, Counter } from "k6/metrics";

const data = new SharedArray("payloads", function () {
  return JSON.parse(open("./test-data.json"));
});

export const options = {
  scenarios: {
    load: {
      executor: "ramping-vus",
      startVUs: 0,
      stages: [
        { duration: "10s", target: 10 },
        { duration: "30s", target: 50 },
        { duration: "20s", target: 100 },
        { duration: "10s", target: 0 },
      ],
    },
  },
  thresholds: {
    http_req_duration: ["p(99)<100"], // alerta se p99 > 100ms
    http_req_failed: ["rate<0.01"], // alerta se erro HTTP > 1%
  },
};

export default function () {
  const payload = data[Math.floor(Math.random() * data.length)];
  const res = http.post(
    "http://haproxy:9999/fraud-score",
    JSON.stringify(payload),
    { headers: { "Content-Type": "application/json" } },
  );

  check(res, {
    "status 200": (r) => r.status === 200,
    "has approved field": (r) => {
      try {
        return JSON.parse(r.body).approved !== undefined;
      } catch {
        return false;
      }
    },
    "has fraud_score field": (r) => {
      try {
        return JSON.parse(r.body).fraud_score !== undefined;
      } catch {
        return false;
      }
    },
  });
}
