import { inject } from '@vercel/analytics';
import { injectSpeedInsights } from '@vercel/speed-insights';
import { initBotId } from 'botid/client/core';

inject();
injectSpeedInsights();

async function launch() {
  initBotId({ protect: [
    { path: '/api/launch', method: 'POST', advancedOptions: { checkLevel: 'basic' } }
  ] });
  // A blocked challenge script can leave the SDK waiting before fetch starts.
  const timeout = AbortSignal.timeout(30000);
  const response = await Promise.race([
    fetch('/api/launch', { method: 'POST', cache: 'no-store', signal: timeout }),
    new Promise((_, reject) => timeout.addEventListener('abort', () => reject(timeout.reason)))
  ]);
  if (response.status === 403) {
    fail(tr('Browser verification failed. Reload to try again.', '無法載入遊戲，請重新載入。'));
    return;
  }
  if (!response.ok) throw new Error('Launch failed');
  const config = await response.json();
  await createUnityInstance(canvas, {
    ...config, companyName: 'Mark Six', productName: 'Draw studio',
    productVersion: '1.0', devicePixelRatio: 1
  }, p => document.querySelector('progress').value = p);
  panel.remove();
  canvas.focus();
}

if (typeof createUnityInstance === 'function') {
  launch().catch(() => fail(tr('Unable to start the game. Check the connection and reload.',
    '無法載入遊戲，請檢查網絡連線並重新載入。')));
}
