from pathlib import Path
from playwright.sync_api import sync_playwright
import json
out=Path('Builds/Verification-Release');out.mkdir(exist_ok=True)
with sync_playwright() as p:
 b=p.chromium.launch(executable_path='C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',headless=True,args=['--enable-unsafe-swiftshader','--use-angle=swiftshader'])
 page=b.new_page(viewport={'width':1200,'height':900});errors=[]
 page.on('pageerror',lambda e:errors.append(str(e)))
 page.goto(Path('Builds/InfectionFront.html').resolve().as_uri(),timeout=180000)
 page.wait_for_function('window.gameReady===true',timeout=240000)
 page.wait_for_timeout(3000)
 results=[]
 for w,h in [(1200,900),(1600,700),(600,900),(1280,720)]:
  page.set_viewport_size({'width':w,'height':h});page.wait_for_timeout(600)
  rect=page.locator('canvas').bounding_box();assert abs(rect['width']/rect['height']-16/9)<.001,rect
  results.append({'window':[w,h],'canvas':rect})
  page.screenshot(path=str(out/f'menu-{w}x{h}.png'))
 page.mouse.click(640,469);page.wait_for_timeout(500);page.mouse.click(200,70);page.wait_for_timeout(500)
 page.screenshot(path=str(out/'map-no-developer.png'))
 page.evaluate("window.unityInstance.SendMessage('Infection Front Runtime','StartBattle')")
 page.wait_for_timeout(1500);page.mouse.move(850,330);page.mouse.down();page.wait_for_timeout(600);page.mouse.up()
 page.screenshot(path=str(out/'battle-16x9.png'))
 (out/'results.json').write_text(json.dumps({'aspect_checks':results,'errors':errors},ensure_ascii=False,indent=2))
 print(json.dumps({'aspect_checks':len(results),'errors':errors}),flush=True)
 b.close()
