import assert from 'node:assert/strict';
import { mock, test } from 'node:test';
import { existsSync } from 'node:fs';

const checkBotId = mock.fn();
mock.module('botid/server', { exports: { checkBotId } });
const { default: launch } = await import('../api/launch.js');

async function request(method = 'POST') {
  const res = {
    headers: {},
    setHeader(k, v) { this.headers[k] = v; },
    status(code) { this.code = code; return this; },
    end() {},
    json(body) { this.body = body; }
  };
  await launch({ method }, res);
  assert.equal(res.headers['Cache-Control'], 'private, no-store');
  return res;
}

test('only POST triggers verification', async () => {
  const res = await request('GET');
  assert.equal(res.code, 405);
  assert.equal(res.headers.Allow, 'POST');
  assert.equal(checkBotId.mock.callCount(), 0);
});

test('Basic verification returns resources present in the player', async () => {
  checkBotId.mock.mockImplementationOnce(() => ({ isBot: false }));
  const res = await request();
  assert.equal(res.code, 200);
  assert.equal(checkBotId.mock.calls.at(-1).arguments[0].advancedOptions.checkLevel, 'basic');
  for (const key of ['codeUrl', 'dataUrl', 'frameworkUrl'])
    assert.ok(existsSync('Build/Web/' + res.body[key]));
});

test('bot verdict and unavailable verification withhold configuration', async () => {
  for (const expected of [403, 503]) {
    checkBotId.mock.mockImplementationOnce(() => {
      if (expected === 503) throw new Error('unavailable');
      return { isBot: true };
    });
    const res = await request();
    assert.equal(res.code, expected);
    assert.equal(res.body, undefined);
  }
});
