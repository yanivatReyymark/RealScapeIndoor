const fs=require('fs'),dir=__dirname+'/../'
let names={1:'מבט כללי',2:'בית האבן',3:'הסככה',4:'המשק',5:'המטע',6:'כניסה',7:'חדר א',8:'חדר ב',9:'ציוד בחדר הראשון',10:'ציוד בחדר השני',11:'קורות הגג',12:'שני הבתים',13:'בית ההשוואה א',14:'בית ההשוואה ב',15:'עמוד התאורה',17:'קו החשמל'}
function load(folder){
 let path=dir+folder+'/',log=fs.readFileSync(path+'outdoor.txt','utf8')
 if(!log.includes('route True, blocked True')||!log.includes('BENCH_COMPLETE')||/Exception|Error|Failed to call/.test(log))throw Error(log.slice(-500))
 let rows=fs.readFileSync(path+'frames.csv','utf8').trim().split(/\r?\n/).slice(1).map(s=>s.split(',').map(Number))
 return views=>{
 let data=rows.filter(x=>views.includes(x[1])),ms=data.map(x=>x[5]).sort((a,b)=>a-b)
 if(new Set(data.map(x=>x[1]*10+x[0])).size!==3*views.length)throw Error('Missing data')
 let avg=ms.reduce((a,b)=>a+b,0)/ms.length
 return [1000/avg,avg,ms[Math.ceil(ms.length*.95)-1],ms.length]
 }}
let before=load('Before'),after=load('After')
let csv=['views,before_fps,after_fps,delta_pct,before_mean_ms,after_mean_ms,before_p95_ms,after_p95_ms,before_frames,after_frames']
let table='',cards=''
for(let [id,title] of Object.entries({...names,outside:'סך מבטי השטח',house:'סך מבטי הבית',total:'כל המבטים'})){
 let views=Object.keys(names).map(Number).filter(i=>id==='total'||(id==='house'?(i>=6&&i<=11||i===13||i===14):id==='outside'?(i<6||i===12||i>14):i==id))
 let [a,m,p,n]=before(views),[b,t,q,l]=after(views),d=100*(b/a-1)
 let row=[a,b,d,m,t,p,q].map((x,i)=>x.toFixed(i<3?1:3))
 csv.push([id,...row,n,l].join(','))
 table+='<tr><th>'+title+'</th>'+row.map((v,i)=>'<td dir="ltr">'+v+(i===2?'%':'')+'</td>').join('')+'</tr>'
 if(+id)cards+='<section><h2>'+title+'</h2><div>'+['Before','After'].map((f,i)=>'<figure><figcaption>'+(i?'שלב 4':'לפני השינוי')+'</figcaption><a href="'+f+'/view'+id+'.jpg"><img loading="lazy" src="'+f+'/view'+id+'.jpg"></a></figure>').join('')+'</div></section>'
}
fs.writeFileSync(dir+'comparison.csv',csv.join('\n'));console.log(csv.join('\n'))
fs.writeFileSync(dir+'report.html',`<!doctype html><html lang="he" dir="rtl"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>RealScapeIndoor • שלב 4</title><style>body{background:#10222c;color:#eef5fa;max-width:1320px;margin:4vw auto;padding:0 3vw;font:17px/1.6 Arial}h1{margin:.25em 0}figure{margin:0}div{display:grid;grid-template-columns:1fr 1fr;gap:12px}img,table{width:100%}article{overflow:auto}table{border-collapse:collapse;white-space:nowrap;font-variant-numeric:tabular-nums}td,th{padding:.5em;text-align:right;border-bottom:1px solid #415460}b,figcaption,a,thead,tr:nth-last-child(-n+3){color:#89e2c9}p{max-width:940px}@media(max-width:850px){div{grid-template-columns:1fr}}</style><b>RealScapeIndoor &nbsp; / &nbsp; שלב 4 &nbsp; / &nbsp; Unity 6</b><h1>גדרות, עמודים וקווי חשמל</h1><p>שישה מקטעי גדר, שישה עמודי חשמל ועמוד תאורה. המיקום והגבהים משוערים. מקש I מסתיר את השכבה. F2 עד F4 מובילים לתצפיות. לחיצה על כל תמונה תפתח אותה בגודל מלא.</p><div><figure><figcaption>F3 • גדר רשת ליד הסככה</figcaption><a href="After/F3.jpg"><img src="After/F3.jpg"></a></figure><figure><figcaption>F4 • הקו ליד הדרך</figcaption><a href="After/F4.jpg"><img src="After/F4.jpg"></a></figure></div><p>ההשוואה כוללת 16 תצפיות תואמות. תצפית 16 הוסרה מראש משני החישובים משום שהמצלמה הייתה בתוך עץ. תמונות התקריב למעלה מציגות את התוצאה ואינן דגימות נוספות.</p><article><table><thead><tr><th>מבט</th><th>FPS לפני</th><th>FPS אחרי</th><th>שינוי</th><th>מ״ש לפני</th><th>מ״ש אחרי</th><th>P95 לפני</th><th>P95 אחרי</th></tr></thead><tbody>${table}</tbody></table></article><p>שתי הרצות Windows מקומיות עם RTX 4070 Laptop, Direct3D 11, Ultra, 1920×1080, ללא VSync ועם LOD דינמי. שלושה סבבים לכל מבט, 0.7 שניות התייצבות ו־2 שניות דגימה בכל פעם. קצב הפריימים חושב ממספר הפריימים חלקי זמן הדגימה. P95 הוא זמן הפריים באחוזון 95 במילישניות. תצוגת ה־FPS בתמונות רגעית. אלו מבטים נייחים והעומס במחשב עשוי להשתנות בין ההרצות.</p><a href="comparison.csv">טבלת נתונים</a> · <a href="Before/frames.csv">פריימים לפני</a> · <a href="After/frames.csv">פריימים אחרי</a> · <a href="After/outdoor.txt">בדיקות מעבר וקירות</a>${cards}</html>`)
