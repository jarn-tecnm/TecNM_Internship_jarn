import { beforeEach, test } from 'node:test'
import assert from 'node:assert/strict'
import { createPinia, setActivePinia } from 'pinia'
import { AxiosError } from 'axios'
import api, { resetCsrf } from '../src/services/api.js'
import { useAuthStore } from '../src/stores/auth.js'

const me = { user: { id: 1, givenName: 'Ana', familyName: 'Prueba', roles: ['researcher'], permissions: ['projects.read'] },
  session: { expiresAt: '2026-11-13T20:00:00Z', idleExpiresAt: '2026-11-13T19:30:00Z' }, accessStatus: 'ready' }
const ok = (config,data={}) => ({ config, data, status: 200, statusText: 'OK', headers: {} })
const failure = (config,status) => new AxiosError('request failed','ERR_BAD_RESPONSE',config,null,{ status, data:{}, headers:{} })
beforeEach(() => { setActivePinia(createPinia()); resetCsrf() })

test('permissions are exact and never inferred from prefixes', async () => {
  api.defaults.adapter = async config => ok(config,me)
  const auth=useAuthStore(); await auth.refresh()
  assert.equal(auth.isAuthenticated,true); assert.equal(auth.hasPermission('projects.read'),true)
  assert.equal(auth.hasPermission('projects'),false); assert.equal(auth.hasPermission('projects.read.private'),false)
  assert.equal(auth.isAdmin,false)
})
test('401 makes session anonymous; 503 preserves identity and reports unavailability', async () => {
  api.defaults.adapter=async config=>ok(config,me)
  const auth=useAuthStore(); await auth.refresh()
  api.defaults.adapter=async config=>{throw failure(config,503)}
  await auth.refresh(); assert.equal(auth.status,'unavailable'); assert.equal(auth.user.id,1)
  api.defaults.adapter=async config=>{throw failure(config,401)}
  await auth.refresh(); assert.equal(auth.status,'anonymous'); assert.equal(auth.user,null)
})
test('concurrent session requests are deduplicated', async () => {
  let calls=0, resolve
  api.defaults.adapter=config=>{calls++;return new Promise(done=>{resolve=()=>done(ok(config,me))})}
  const auth=useAuthStore(); const a=auth.refresh(), b=auth.refresh()
  await new Promise(done=>setImmediate(done)); resolve(); await Promise.all([a,b])
  assert.equal(calls,1)
})
test('mutations get CSRF header and never a bearer token', async () => {
  let requests=[]
  api.defaults.adapter=async config=>{requests.push(config);return ok(config, config.url.includes('/csrf')?{requestToken:'test-token'}:{})}
  await api.post('/v1/documents',{}, { headers:{Authorization:'Bearer old-token'} })
  assert.equal(requests.length,2)
  assert.equal(requests[1].headers.get('X-CSRF-TOKEN'),'test-token')
  assert.equal(requests[1].headers.has('Authorization'),false)
})
test('failed logout is not reported as success and is never retried', async () => {
  api.defaults.adapter=async config=>ok(config,me)
  const auth=useAuthStore(); await auth.refresh(); let posts=0
  api.defaults.adapter=async config=>{
    if(config.url.includes('/csrf')) return ok(config,{requestToken:'test-token'})
    posts++; throw failure(config,503)
  }
  await assert.rejects(auth.logout()); assert.equal(posts,1); assert.equal(auth.user.id,1)
  assert.match(auth.error,/No se pudo confirmar/)
})
test('response arriving after logout cannot restore an old identity', async () => {
  let resolve
  api.defaults.adapter=config=>config.url.endsWith('/me')?new Promise(done=>{resolve=()=>done(ok(config,me))})
    :Promise.resolve(ok(config,config.url.includes('/csrf')?{requestToken:'test-token'}:{}))
  const auth=useAuthStore(); const pending=auth.refresh()
  await new Promise(done=>setImmediate(done)); await auth.logout(); resolve(); await pending
  assert.equal(auth.status,'anonymous'); assert.equal(auth.user,null)
})
test('new user without roles sees pending permissions', async () => {
  api.defaults.adapter=async config=>ok(config,{...me,user:{...me.user,roles:[],permissions:[]},accessStatus:'pending_permissions'})
  const auth=useAuthStore(); await auth.refresh()
  assert.equal(auth.status,'pending_permissions'); assert.equal(auth.isAuthenticated,true); assert.equal(auth.isAdmin,false)
})
