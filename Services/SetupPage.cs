namespace TvClock.Services;

internal static class SetupPage
{
    public const string Html = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>FamilyWall setup</title>
<style>
  body { font-family: system-ui, sans-serif; max-width: 640px; margin: 0 auto; padding: 16px; background: #10102a; color: #fff; }
  h1 { font-size: 1.6rem; } h2 { font-size: 1.2rem; margin-top: 2rem; }
  input, textarea { width: 100%; box-sizing: border-box; padding: 10px; font-size: 1rem; margin: 4px 0 10px; border-radius: 8px; border: 1px solid #555; background: #1c1c40; color: #fff; }
  button { padding: 10px 16px; font-size: 1rem; border: 0; border-radius: 8px; background: #512bd4; color: #fff; margin: 4px 4px 4px 0; }
  button.danger { background: #b32121; }
  .card { background: #1c1c40; border-radius: 12px; padding: 12px; margin: 8px 0; }
  .muted { color: #aab; font-size: .9rem; } .err { color: #ff8080; } .ok { color: #7fe07f; }
  ol li { margin-bottom: 6px; }
</style>
</head>
<body>
<h1>FamilyWall setup</h1>
<div id="msg"></div>

<h2>Linked Google accounts</h2>
<div id="accounts" class="muted">Loading...</div>

<h2>Add Google account</h2>
<div id="add">
  <ol>
    <li><button onclick="startAuth()">Open Google sign-in</button></li>
    <li>Sign in and allow access. If you see "Google hasn't verified this app", choose <b>Advanced &gt; Go to FamilyWall</b>.</li>
    <li>The browser ends on a page that <b>cannot load</b> (http://127.0.0.1/?...code=...). Copy the full address from the address bar.</li>
    <li>Paste it here and press Link:
      <textarea id="pasted" rows="3" placeholder="http://127.0.0.1/?state=...&code=..."></textarea>
      <button onclick="completeAuth()">Link</button></li>
  </ol>
</div>

<h2>Google OAuth client</h2>
<div class="card">
  <div id="clientState" class="muted"></div>
  <label>Client ID<input id="clientId" autocomplete="off"></label>
  <label>Client secret<input id="clientSecret" autocomplete="off"></label>
  <button onclick="saveClient()">Save client</button>
  <div class="muted">Create a "Desktop app" OAuth client in Google Cloud Console. See docs/google-setup.md.</div>
</div>

<script>
const msg = (text, ok) => document.getElementById('msg').innerHTML = text ? `<div class="card ${ok ? 'ok' : 'err'}">${text}</div>` : '';
const esc = s => (s ?? '').replace(/[&<>"]/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]));
async function api(path, body) {
  const r = await fetch(path, { method: body === undefined ? 'GET' : 'POST', headers: { 'Content-Type': 'application/json' }, body: body === undefined ? undefined : JSON.stringify(body) });
  const data = await r.json();
  if (!r.ok) throw new Error(data.error || r.statusText);
  return data;
}
async function refresh() {
  const s = await api('/api/status');
  document.getElementById('clientState').innerHTML = s.clientConfigured ? '<span class="ok">Client configured.</span> Enter new values to replace it.' : '<span class="err">Not configured yet.</span>';
  document.getElementById('add').style.opacity = s.clientConfigured ? 1 : .4;
  document.getElementById('accounts').innerHTML = s.accounts.length === 0 ? 'No accounts linked yet.' :
    s.accounts.map(a => `<div class="card"><b>${esc(a.email)}</b><br>
      <span class="muted">${a.lastSync ? 'Last sync ' + new Date(a.lastSync).toLocaleString() : 'Not synced yet'}</span>
      ${a.needsRelink ? '<br><span class="err">Access revoked/expired - add this account again.</span>' : (a.lastError ? '<br><span class="err">' + esc(a.lastError) + '</span>' : '')}
      <br><button class="danger" onclick="removeAccount('${a.id}', '${esc(a.email)}')">Remove</button></div>`).join('');
}
async function saveClient() {
  try { await api('/api/client', { clientId: clientId.value, clientSecret: clientSecret.value }); clientId.value = clientSecret.value = ''; msg('Client saved.', true); refresh(); }
  catch (e) { msg(esc(e.message)); }
}
async function startAuth() {
  try { const r = await api('/api/auth/start', {}); window.open(r.url, '_blank'); msg('Sign-in opened in a new tab. Paste the final address below.', true); }
  catch (e) { msg(esc(e.message)); }
}
async function completeAuth() {
  try { const r = await api('/api/auth/complete', { url: pasted.value.trim() }); pasted.value = ''; msg('Linked ' + esc(r.email) + '. Calendars appear on the TV shortly.', true); refresh(); }
  catch (e) { msg(esc(e.message)); }
}
async function removeAccount(id, email) {
  if (!confirm('Remove ' + email + ' from the TV?')) return;
  try { await api('/api/accounts/' + id + '/delete', {}); msg('Removed ' + esc(email) + '.', true); refresh(); }
  catch (e) { msg(esc(e.message)); }
}
refresh().catch(e => msg(esc(e.message)));
</script>
</body>
</html>
""";
}
