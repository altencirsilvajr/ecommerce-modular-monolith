import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  scenarios: {
    checkout_commands: {
      executor: 'constant-arrival-rate',
      rate: 5,
      timeUnit: '1s',
      duration: '1m',
      preAllocatedVUs: 10,
      maxVUs: 30,
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    'http_req_duration{endpoint:create-order}': ['p(95)<500'],
  },
};

const baseUrl = __ENV.BASE_URL || 'http://localhost:5000';
const customerToken = __ENV.CUSTOMER_TOKEN;
const productId = __ENV.PRODUCT_ID;

export default function () {
  if (!customerToken || !productId) {
    throw new Error('CUSTOMER_TOKEN and PRODUCT_ID environment variables are required.');
  }

  const payload = JSON.stringify({
    items: [
      {
        productId,
        quantity: 1,
      },
    ],
  });

  const response = http.post(`${baseUrl}/api/v1/orders`, payload, {
    headers: {
      Authorization: `Bearer ${customerToken}`,
      'Content-Type': 'application/json',
      'Idempotency-Key': `k6-order-${__VU}-${__ITER}`,
    },
    tags: { endpoint: 'create-order' },
  });

  check(response, {
    'create order accepted': (result) => result.status === 200 || result.status === 202,
  });

  sleep(1);
}
