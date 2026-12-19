import Constants from 'expo-constants';

// Address of the bank API, set in app.json ("extra" → "bankUrl").
// On a phone this is the tunnel address (or the bank's address in the cloud), see README.md.
const BANK_URL = Constants.expoConfig.extra.bankUrl;

// Sends a request to the bank. The token (JWT from login) is sent in the Authorization header.
// On an error the bank returns a message as text, which is thrown so the screen can show it.
async function request(path, { method = 'GET', body, token } = {}) {
  let response;
  try {
    response = await fetch(BANK_URL + path, {
      method,
      headers: {
        'Content-Type': 'application/json',
        // Dev Tunnels shows a warning page before the first request; the app skips it.
        'X-Tunnel-Skip-AntiPhishing-Page': 'true',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
      body: body ? JSON.stringify(body) : undefined,
    });
  } catch {
    throw new Error('The bank is not reachable. Check the internet connection.');
  }

  if (response.status === 401 && token) {
    throw new Error('Your session has expired. Please log in again.');
  }

  const text = await response.text();
  if (!response.ok) {
    throw new Error(text || 'Something went wrong.');
  }
  return text ? JSON.parse(text) : null;
}

export function login(username, password) {
  return request('/api/mobile/login', { method: 'POST', body: { username, password } });
}

export function getAccount(token) {
  return request('/api/mobile/account', { token });
}

// The bank checks the QR code and returns the payment data (payee, amount) to confirm.
export function checkQr(token, qrText) {
  return request('/api/mobile/qr/check', { method: 'POST', body: { qrText }, token });
}

// Pays the QR code from the logged-in user's account.
export function payQr(token, qrText) {
  return request('/api/mobile/qr/pay', { method: 'POST', body: { qrText }, token });
}
