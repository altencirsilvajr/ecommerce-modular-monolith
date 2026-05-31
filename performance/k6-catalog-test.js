import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  scenarios: {
    catalog_read_cache: {
      executor: 'constant-vus',
      vus: 20,
      duration: '1m',
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    'http_req_duration{endpoint:catalog-list}': ['p(95)<200'],
    'http_req_duration{endpoint:catalog-detail}': ['p(95)<150'],
  },
};

const baseUrl = __ENV.BASE_URL || 'http://localhost:5000';
const productId = __ENV.PRODUCT_ID;

export default function () {
  const listResponse = http.get(`${baseUrl}/api/v1/catalog/products`, {
    tags: { endpoint: 'catalog-list' },
  });

  check(listResponse, {
    'catalog list returns 200': (response) => response.status === 200,
  });

  if (productId) {
    const detailResponse = http.get(`${baseUrl}/api/v1/catalog/products/${productId}`, {
      tags: { endpoint: 'catalog-detail' },
    });

    check(detailResponse, {
      'catalog detail returns 200': (response) => response.status === 200,
    });
  }

  sleep(1);
}
