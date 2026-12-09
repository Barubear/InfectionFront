from pathlib import Path
from playwright.sync_api import sync_playwright
import json,sys
url=Path(sys.argv[1]).resolve().as_uri();out=Path('Builds/Verification');out.mkdir(parents=True,exist_ok=True)
with sync_playwright() as p:
 browser=p.chromium.launch(executable_path='C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',headless=True,args=['--enable-unsafe-swiftshader','--use-angle=swiftshader'])
 page=browser.new_page(viewport={'width':960,'height':540});logs=[]
 page.on('console',lambda msg:logs.append(msg.type+': '+msg.text))
 page.on('pageerror',lambda err:logs.append('PAGEERROR: '+str(err)))
 page.goto(url,wait_until='load',timeout=180000)
 print('HTML loaded',flush=True)
 page.wait_for_function('window.gameReady===true',timeout=240000)
 page.wait_for_timeout(4000);page.screenshot(path=str(out/'01-menu.png'));print('Unity menu loaded',flush=True)
 page.mouse.click(480,352);page.wait_for_timeout(1000);page.screenshot(path=str(out/'02-tutorial.png'))
 page.mouse.click(150,53);page.wait_for_timeout(1000);page.screenshot(path=str(out/'03-map.png'));print('Start/tutorial/map navigation exercised',flush=True)
 page.evaluate("window.unityInstance.SendMessage('Infection Front Runtime','StartBattle')")
 page.wait_for_timeout(3000);page.mouse.move(650,250);page.mouse.down();page.wait_for_timeout(1200);page.mouse.up();page.keyboard.press('Space');page.wait_for_timeout(500);page.screenshot(path=str(out/'04-battle.png'));print('Battle movement/fire/dash exercised',flush=True)
 (out/'browser-log.txt').write_text('\n'.join(logs),encoding='utf-8')
 errors=[x for x in logs if 'PAGEERROR' in x or 'Exception' in x];print(json.dumps({'errors':errors},ensure_ascii=False),flush=True)
 browser.close()
