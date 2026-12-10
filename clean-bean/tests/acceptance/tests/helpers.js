// Shared settings and small helpers for the acceptance suite.
const fs = require('fs');
const path = require('path');
const { expect } = require('@playwright/test');

const baseURL = (process.env.BASE_URL || 'http://localhost:46256').replace(/\/$/, '');
const isLocal = /localhost|127\.0\.0\.1/.test(baseURL);

// The backoffice. Locally the site serves it on the https port; on a real
// host it's the same origin as the site.
const backofficeURL = (process.env.BACKOFFICE_URL || (isLocal ? 'https://localhost:44377' : baseURL)).replace(/\/$/, '');

// A login with the Café section: your staff user, or any user in the
// "Café staff" or Administrators group. Pass the password in STAFF_PASSWORD.
const staff = {
  user: process.env.STAFF_USER || 'staff@cleanbean.example',
  password: process.env.STAFF_PASSWORD || '',
};

// A login that can delete members (the Members section), used only by the
// cleanup spec. Pass ADMIN_USER and ADMIN_PASSWORD, or leave them unset and
// the test member is kept.
const admin = {
  user: process.env.ADMIN_USER || '',
  password: process.env.ADMIN_PASSWORD || '',
};

// Where to read caught email: Papercut's or tools/mail-sink.js's message list.
// Unset on the live site, so the email checks are skipped there.
const mailApi = process.env.MAIL_API || (isLocal ? 'http://localhost:37408/api/messages' : '');

// Every run creates its own member, so runs never collide. The address is on
// example.com (reserved, never delivered) and easy to find and delete later.
const runId = process.env.RUN_ID || `${Date.now().toString(36)}`;
const member = {
  name: 'Acceptance Tester',
  email: `acceptance+${runId}@example.com`,
  password: `Coffee${runId.slice(-4)}9`,
};

// State shared between spec files in one run (the journey builds on itself).
const stateFile = path.join(__dirname, '..', 'test-results', `state-${runId}.json`);
function saveState(data) {
  fs.mkdirSync(path.dirname(stateFile), { recursive: true });
  fs.writeFileSync(stateFile, JSON.stringify({ ...loadState(), ...data }, null, 2));
}
function loadState() {
  try { return JSON.parse(fs.readFileSync(stateFile, 'utf8')); } catch { return {}; }
}

async function mails() {
  const res = await fetch(mailApi);
  return res.ok ? res.json() : [];
}

/** Waits for an email whose subject or body matches (and, if given, sent to `to`), newest first. */
async function waitForMail(match, { to, timeout = 15_000 } = {}) {
  const until = Date.now() + timeout;
  while (Date.now() < until) {
    const found = (await mails()).find((m) => (match.test(m.subject) || match.test(m.body))
      && (!to || [].concat(m.to).join(' ').includes(to)));
    if (found) return found;
    await new Promise((r) => setTimeout(r, 500));
  }
  throw new Error(`No email matching ${match} arrived within ${timeout}ms`);
}

async function logInMember(page, { email = member.email, password = member.password } = {}) {
  await page.goto('/log-in/');
  await page.fill('#login-email', email);
  await page.fill('#login-password', password);
  await page.click('#login-form button[type=submit]');
  await expect(page.locator('.member-title')).toContainText('Welcome back');
}

/**
 * Browser context options for the backoffice. The live host has IIS Windows
 * Authentication switched on, so every 401 also offers "Negotiate"/"NTLM".
 * Without credentials to offer, headless Chromium waits forever for a login
 * dialog and the backoffice never loads; dummy credentials let it fail fast.
 */
const backofficeContext = {
  viewport: { width: 1536, height: 900 },
  httpCredentials: { username: 'none', password: 'none' },
};

/** Logs in to the backoffice. Playwright's CSS locators reach into the login form's shadow DOM. */
async function logInBackoffice(page, login = staff) {
  await page.goto(`${backofficeURL}/umbraco`);
  await page.locator('input[name="username"]').fill(login.user);
  await page.locator('input[name="password"]').fill(login.password);
  await page.getByRole('button', { name: /^log ?in$/i }).click();
  await page.waitForURL((u) => !u.toString().includes('/login'), { timeout: 30_000 });
}

module.exports = {
  baseURL, backofficeURL, isLocal, staff, admin, mailApi, runId, member,
  backofficeContext, saveState, loadState, waitForMail, logInMember, logInBackoffice,
};
