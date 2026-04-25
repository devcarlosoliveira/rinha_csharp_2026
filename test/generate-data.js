const fs = require('fs');

function rand(min, max) { return Math.random() * (max - min) + min; }
function randInt(min, max) { return Math.floor(rand(min, max + 1)); }
function randDate() {
  const s = new Date('2026-01-01T00:00:00Z').getTime();
  const e = new Date('2026-12-31T23:59:59Z').getTime();
  return new Date(s + Math.random() * (e - s)).toISOString().replace('.000Z', 'Z');
}

const MERCHANTS = Array.from({ length: 100 }, (_, i) => `MERC-${String(i).padStart(3, '0')}`);
const MCCS = ['5411', '5812', '5912', '5944', '7801', '7802', '7995', '4511', '5311', '5999'];

function generatePayload(i) {
  const knownCount = randInt(1, 5);
  const known = MERCHANTS.slice(0, knownCount);
  const useKnown = Math.random() < 0.7;
  const merchantId = useKnown
    ? known[randInt(0, known.length - 1)]
    : MERCHANTS[randInt(0, 99)];
  const hasLast = Math.random() < 0.7;

  return {
    id: `tx-${i}`,
    transaction: {
      amount: parseFloat(rand(1, 10000).toFixed(2)),
      installments: randInt(1, 12),
      requested_at: randDate()
    },
    customer: {
      avg_amount: parseFloat(rand(10, 5000).toFixed(2)),
      tx_count_24h: randInt(0, 25),
      known_merchants: known
    },
    merchant: {
      id: merchantId,
      mcc: MCCS[randInt(0, MCCS.length - 1)],
      avg_amount: parseFloat(rand(10, 5000).toFixed(2))
    },
    terminal: {
      is_online: Math.random() < 0.3,
      card_present: Math.random() < 0.8,
      km_from_home: parseFloat(rand(0, 1000).toFixed(2))
    },
    last_transaction: hasLast ? {
      timestamp: randDate(),
      km_from_current: parseFloat(rand(0, 500).toFixed(2))
    } : null
  };
}

const N = parseInt(process.argv[2] || '5000');
const data = Array.from({ length: N }, (_, i) => generatePayload(i));
fs.writeFileSync('test/test-data.json', JSON.stringify(data));
console.log(`Generated ${N} payloads → test/test-data.json`);
