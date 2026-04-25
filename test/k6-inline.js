import http from "k6/http";
import { check } from "k6";

const data = [
  {
    id: "tx-1329056812",
    transaction: {
      amount: 41.12,
      installments: 2,
      requested_at: "2026-03-11T18:45:53Z",
    },
    customer: {
      avg_amount: 82.24,
      tx_count_24h: 3,
      known_merchants: ["MERC-003", "MERC-016"],
    },
    merchant: { id: "MERC-016", mcc: "5411", avg_amount: 60.25 },
    terminal: {
      is_online: false,
      card_present: true,
      km_from_home: 29.2331036248,
    },
    last_transaction: null,
  },
  {
    id: "tx-3576980410",
    transaction: {
      amount: 384.88,
      installments: 3,
      requested_at: "2026-03-11T20:23:35Z",
    },
    customer: {
      avg_amount: 769.76,
      tx_count_24h: 3,
      known_merchants: ["MERC-009", "MERC-009", "MERC-001", "MERC-001"],
    },
    merchant: { id: "MERC-001", mcc: "5912", avg_amount: 298.95 },
    terminal: {
      is_online: false,
      card_present: true,
      km_from_home: 13.7090520965,
    },
    last_transaction: {
      timestamp: "2026-03-11T14:58:35Z",
      km_from_current: 18.8626479774,
    },
  },
  {
    id: "tx-1788243118",
    transaction: {
      amount: 4368.82,
      installments: 8,
      requested_at: "2026-03-17T02:04:06Z",
    },
    customer: {
      avg_amount: 68.88,
      tx_count_24h: 18,
      known_merchants: [
        "MERC-004",
        "MERC-004",
        "MERC-015",
        "MERC-017",
        "MERC-007",
      ],
    },
    merchant: { id: "MERC-062", mcc: "7801", avg_amount: 25.55 },
    terminal: {
      is_online: true,
      card_present: false,
      km_from_home: 881.6139684714,
    },
    last_transaction: {
      timestamp: "2026-03-17T01:58:06Z",
      km_from_current: 660.9200962961,
    },
  },
  {
    id: "tx-1841834722",
    transaction: {
      amount: 103.24,
      installments: 3,
      requested_at: "2026-03-10T08:38:14Z",
    },
    customer: {
      avg_amount: 206.48,
      tx_count_24h: 5,
      known_merchants: ["MERC-009", "MERC-008", "MERC-004", "MERC-019"],
    },
    merchant: { id: "MERC-019", mcc: "5411", avg_amount: 311.33 },
    terminal: {
      is_online: false,
      card_present: true,
      km_from_home: 25.8641717317,
    },
    last_transaction: {
      timestamp: "2026-03-09T23:20:14Z",
      km_from_current: 0.0444251811,
    },
  },
  {
    id: "tx-2870794086",
    transaction: {
      amount: 4178.7,
      installments: 7,
      requested_at: "2026-03-10T04:08:50Z",
    },
    customer: {
      avg_amount: 197.67,
      tx_count_24h: 13,
      known_merchants: [
        "MERC-005",
        "MERC-007",
        "MERC-012",
        "MERC-009",
        "MERC-008",
      ],
    },
    merchant: { id: "MERC-076", mcc: "7995", avg_amount: 85.01 },
    terminal: {
      is_online: true,
      card_present: false,
      km_from_home: 898.0523206056,
    },
    last_transaction: {
      timestamp: "2026-03-10T03:59:50Z",
      km_from_current: 427.888266609,
    },
  },
  {
    id: "tx-3943816664",
    transaction: {
      amount: 6384.53,
      installments: 8,
      requested_at: "2026-03-10T05:22:29Z",
    },
    customer: {
      avg_amount: 108.4,
      tx_count_24h: 20,
      known_merchants: ["MERC-010", "MERC-005", "MERC-001", "MERC-015"],
    },
    merchant: { id: "MERC-074", mcc: "7802", avg_amount: 50.11 },
    terminal: {
      is_online: true,
      card_present: false,
      km_from_home: 271.4091990309,
    },
    last_transaction: {
      timestamp: "2026-03-10T05:21:29Z",
      km_from_current: 550.307568803,
    },
  },
  {
    id: "tx-3795737979",
    transaction: {
      amount: 3549.83,
      installments: 10,
      requested_at: "2026-03-13T06:26:12Z",
    },
    customer: {
      avg_amount: 227.25,
      tx_count_24h: 17,
      known_merchants: ["MERC-017", "MERC-016"],
    },
    merchant: { id: "MERC-070", mcc: "7802", avg_amount: 58.22 },
    terminal: {
      is_online: true,
      card_present: false,
      km_from_home: 829.754051899,
    },
    last_transaction: {
      timestamp: "2026-03-13T06:22:12Z",
      km_from_current: 919.5018946937,
    },
  },
];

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
    http_req_duration: ["p(99)<100"],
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
