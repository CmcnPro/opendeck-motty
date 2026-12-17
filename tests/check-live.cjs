// Read-only diagnostic: never prints the token or host identities; does not open a connection.
const {DatabaseSync} = require('node:sqlite');
(async()=>{
 const db=new DatabaseSync(process.env.APPDATA+'\\motty\\ai.db',{readOnly:true});
 const get=k=>db.prepare('select value from settings where key=?').get(k)?.value;
 const token=get('ai.mcp.token'), port=get('ai.mcp.port')||'17890';
 if(!token) throw Error('Motty MCP token is not available in ai.db');
 const url=`http://127.0.0.1:${port}/mcp`; let session='';
 async function request(body){let h={'Authorization':`Bearer ${token}`,'Content-Type':'application/json','Accept':'application/json, text/event-stream'};if(session)h['Mcp-Session-Id']=session;const r=await fetch(url,{method:'POST',headers:h,body:JSON.stringify(body)});if(!r.ok)throw Error(`HTTP ${r.status}`);session=r.headers.get('mcp-session-id')||session;const t=await r.text();if(!t)return {};const raw=r.headers.get('content-type')?.includes('text/event-stream')?t.split('\n').filter(l=>l.startsWith('data:')).map(l=>l.slice(5).trimStart()).join('\n'):t;return JSON.parse(raw)}
 await request({jsonrpc:'2.0',id:1,method:'initialize',params:{protocolVersion:'2025-03-26',capabilities:{},clientInfo:{name:'opendeck-check',version:'1'}}});
 await request({jsonrpc:'2.0',method:'notifications/initialized',params:{}});
 const tools=await request({jsonrpc:'2.0',id:2,method:'tools/list',params:{}});
 const names=tools.result?.tools?.map(x=>x.name)||[];
 console.log('list_hosts:',names.includes('list_hosts'),'terminal_open:',names.includes('terminal_open'));
 const result=await request({jsonrpc:'2.0',id:3,method:'tools/call',params:{name:'list_hosts',arguments:{}}});
 if(result.error||result.result?.isError)throw Error('list_hosts rejected');
 const text=result.result?.content?.find(x=>x.type==='text')?.text||'';
 console.log('Authorized host count:',text==='no hosts are open to agents'?0:text.split('\n').filter(Boolean).length);
 if(!names.includes('terminal_open'))process.exitCode=2;
})().catch(e=>{console.error('Diagnostic failed:',e.message);process.exitCode=1});
