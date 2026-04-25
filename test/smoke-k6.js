import http from "k6/http";
import { check } from "k6";
import { SharedArray } from "k6/data";

const data = new SharedArray("payloads", function () {
  return JSON.parse(open("./test-data.json"));
});

export const options = {
  vus: 10,
  duration: "30s",
  thresholds: {
    http_req_duration: ["p(99)<500"],
    http_req_failed: ["rate<0.01"],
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
  });
}
