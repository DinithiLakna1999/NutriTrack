import proxyConfig from '../../proxy.conf.json';

// Guards the dev proxy contract (Story 63, AC2): exactly one /v1 context, forwarded unchanged to the
// API's http launch profile. Re-adding /api or a pathRewrite, or moving the target, fails here.
describe('proxy.conf.json', () => {
  const contexts = proxyConfig as Record<string, Record<string, unknown>>;

  it('has exactly one context, /v1', () => {
    expect(Object.keys(contexts)).toEqual(['/v1']);
  });

  it('forwards /v1 to the API http profile without rewriting the path', () => {
    const v1 = contexts['/v1'];

    expect(v1['target']).toBe('http://localhost:5156');
    expect(v1['changeOrigin']).toBe(true);
    expect(v1['secure']).toBe(false);
    expect(Object.keys(v1)).not.toContain('pathRewrite');
  });
});
