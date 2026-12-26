'use strict';
const $=id=>document.getElementById(id),screen2=$('screen'),g=screen2.getContext('2d'),W=1280,H=720,PI=Math.PI,tau=PI*2,{sin,cos,atan2,hypot,abs,round,min,max}=Math;
// Atlas bounds use a top-left origin, excluding transparent margins between frames.
const crewBoxes=[[14,26,483,471],[535,67,449,424],[1033,22,492,469],[16,602,467,372],[500,539,510,454],[1028,535,498,476]];
const gearBoxes=[[48,55,419,418],[548,37,440,455],[1073,59,414,415],[44,559,438,425],[529,553,465,433],[1024,551,494,420]];
const height=[40,32,36,24,86,108];
const cast=[
 ['黄线信使','车队 / 射手','背上是警灯，身后是两条飘起来的公路标线。钉枪每匣 16 发。'],
 ['公路七号','车队 / 皮卡','双黄线从引擎盖一直延伸到路面。拿到金色芯片后，回到车旁撤离。'],
 ['夜班司机','感染者 / 近战','反戴卡车帽，双手前伸。会从四周围上来，别被它们堵住退路。'],
 ['守田人','感染者 / 近战','把乌鸦赶走后，它接管了这片田。认准宽草帽和那根黑羽毛。'],
 ['刹车犬','感染者 / 突袭','背刺像三盏红尾灯。看见地上的红线，就横向闪出它的扑击路线。'],
 ['封路工头','首领 / 重击','停牌就是拳头。红色标记填满前离开八角形的危险区，再回头反击。']
];
const drops=[
 ['急救箱','消耗品','青绿色箱体，白色十字。拾取后恢复 22 点生命。'],
 ['连锁放电','武器模块','击败第 4 个敌人后掉落。靠近即可安装，子弹命中后额外弹射 3 次。'],
 ['中继芯片','任务物品','金色菱形，双线标记。击倒封路工头后拾取，带回皮卡。'],
 ['双线钉枪','车队武器','电动工具改造的短管钉枪。松开瞄准键后，自动攻击最近的目标。'],
 ['截停拳套','首领装备','击败工头后和芯片一起拾取。闪避落地时打出八角冲击波。同屏测试中可直接试用。'],
 ['乌鸦草帽','时装设计 · 未实装','守田人留下的草帽。换下雨帽后，背后的两条黄色披带仍能标明身份。']
];
const tiles=[],icons=[];
function drawTile(ctx,kind,i,x,y,w,h){
  let [u,v,a,b]=(kind?gearBoxes:crewBoxes)[i],s=min(w/a,h/b);
  ctx.imageSmoothingEnabled=true;ctx.imageSmoothingQuality='high';
  ctx.drawImage($(kind?'drops':'crew'),u,v,a,b,x+(w-a*s)/2,y+(h-b*s)/2,a*s,b*s);
}
function initAtlas(){
 for(let type of [0,1])for(let i=0;i<6;i++){
  let [,,w,h]=(type?gearBoxes:crewBoxes)[i],c=document.createElement('canvas');
  c.height=type?30:height[i];c.width=type?30:round(c.height*w/h);
  drawTile(c.getContext('2d'),type,i,0,0,c.width,c.height);
  (type?icons:tiles).push(c)
 }
 drawTile(document.querySelector('.portrait').getContext('2d'),0,0,0,0,138,138)
}
let page=0;
function showBook(gear){
 page=+gear;
 $('catalogTitle').textContent=gear?'沿途战利品':'七号公路图鉴';
 $('catalogId').textContent=gear?'02   /   SALVAGE':'01   /   ROAD CREW';
 $('cards').replaceChildren();
 (gear?drops:cast).forEach(([name,role,note],j)=>{
   const slot=gear?j:[0,5,1,2,3,4][j],card=document.createElement('article');
   card.className='card type'+j;
   card.innerHTML='<div class="picture"><canvas width="420" height="420"></canvas></div><div class="caption"><small>'+role+'</small><h3>'+name+'</h3><p>'+note+'</p></div>';
   drawTile(card.querySelector('canvas').getContext('2d'),+gear,slot,0,0,420,420);
   $('cards').append(card);
 });
}
