import { checkBotId } from 'botid/server';

export default async function launch(req, res) {
  res.setHeader('Cache-Control', 'private, no-store');
  if (req.method !== 'POST') {
    res.setHeader('Allow', 'POST');
    return res.status(405).end();
  }
  try {
    const verdict = await checkBotId({
      developmentOptions: { isDevelopment: process.env.NODE_ENV === 'development' },
      advancedOptions: { checkLevel: 'basic' }
    });
    if (verdict.isBot) return res.status(403).end();
  } catch {
    return res.status(503).end();
  }
  return res.status(200).json({
    dataUrl: 'Build/Web.data',
    frameworkUrl: 'Build/Web.framework.js',
    codeUrl: 'Build/Web.wasm'
  });
}
