"""Bundle a Unity Web build into a single offline HTML entry point."""
from pathlib import Path
import base64,json,sys
source=Path(sys.argv[1]);output=Path(sys.argv[2]);build=source/'Build'
def asset(suffix):
 items=list(build.glob('*'+suffix));assert len(items)==1,(suffix,items);return items[0]
def blob(path,mime):
 return 'makeBlob('+json.dumps(base64.b64encode(path.read_bytes()).decode())+','+json.dumps(mime)+')'
loader=asset('.loader.js').read_text(encoding='utf-8').replace('</script','<\\/script')
html='''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>感染前线 Infection Front</title><style>html,body{margin:0;width:100%;height:100%;background:#000;overflow:hidden;display:grid;place-items:center}canvas{width:min(100vw,177.7777778vh);height:min(100vh,56.25vw);display:block;aspect-ratio:16/9}#loading{position:fixed;inset:0;display:grid;place-content:center;color:white;font:20px sans-serif;background:#080e10;z-index:9}#error{max-width:80vw;white-space:pre-wrap}</style><canvas id="game" tabindex="0"></canvas><div id="loading"><div>正在加载感染前线… <span id="progress">0%</span></div><pre id="error"></pre></div><script>function makeBlob(base64,type){const raw=atob(base64),bytes=new Uint8Array(raw.length);for(let i=0;i<raw.length;i++)bytes[i]=raw.charCodeAt(i);return URL.createObjectURL(new Blob([bytes],{type}));}\n'''
html+=loader+'\n'
html+='const config={dataUrl:'+blob(asset('.data'),'application/octet-stream')+',frameworkUrl:'+blob(asset('.framework.js'),'application/javascript')+',codeUrl:'+blob(asset('.wasm'),'application/wasm')+',streamingAssetsUrl:"",companyName:"Infection Front",productName:"Infection Front",productVersion:"0.2",matchWebGLToCanvasSize:true};\n'
html+='''window.gameReady=false;createUnityInstance(document.getElementById('game'),config,p=>document.getElementById('progress').textContent=Math.round(p*100)+'%').then(instance=>{window.unityInstance=instance;window.gameReady=true;document.getElementById('loading').remove();document.getElementById('game').focus();}).catch(error=>{document.getElementById('error').textContent=String(error);});</script></html>'''
output.parent.mkdir(parents=True,exist_ok=True);output.write_text(html,encoding='utf-8');print(output,output.stat().st_size)
