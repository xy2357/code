// 07 号公路 · 围猎配装试算。仅供策划预演，不读写 Unity 数据。
(function (root) {
  "use strict";
  const weapons = [
    {id:"breaker",name:"破门双管",shape:"5 丸散射 · 16 发",art:[1,4,1401,143,58],
      cores:[
        ["滚雷","翻滚落地后 1.5 秒内，下一轮散角从 16° 收至 6°，同一目标吃满 4 丸再受 12 点伤害。"],
        ["清场","散角扩大至 24°。一轮命中至少 2 个敌人时，对其中最近的 2 个各补 9 点伤害。"]
      ],stamp:"任意一轮命中至少 4 丸，下次翻滚剩余冷却缩短 0.18 秒。每次翻滚间限一次。"},
    {id:"twins",name:"双持手枪",shape:"双手交替 · 24 发",art:[2,786,4,155,175],
      cores:[
        ["左右开弓","两手在 0.6 秒内各命中一次，返还 1 发。可命中不同敌人，每匣至多返 6 发。"],
        ["交叉火力","两手在 0.6 秒内分别命中不同敌人，对后一目标额外造成 12 点伤害。"]
      ],stamp:"每完成 3 对命中，获得 10% 移速，持续 1.5 秒，不叠加。"},
    {id:"rifle",name:"荒原长枪",shape:"高速步枪弹 · 16 发",art:[1,306,1401,182,55],
      cores:[
        ["一线穿心","子弹穿过首个目标，对直线上的第二个目标造成 70% 伤害，随后消失。"],
        ["定点射击","连续 3 发主弹命中同一目标，第 3 发追加 16 点伤害，落空或换目标重计。"]
      ],stamp:"主弹飞过 240 像素后命中，目标减速 25%，持续 0.8 秒。首领减速 10%。"},
    {id:"coil",name:"电弧线圈枪",shape:"即时命中 · 16 发",art:[1,1683,1307,142,62],
      cores:[
        ["蓄电回路","每第 4 次主命中放出 2 跳各 14 点电弧。持有蓝电时沿用原链，前 2 跳各加 6 点。"],
        ["单极短路","主命中时，目标 100 像素内若无其他活敌，追加 7 点伤害。"]
      ],stamp:"换弹完成后，下一发主命中使目标减速 35%，持续 1 秒。首领减速 10%。"},
    {id:"sweeper",name:"清道夫",shape:"抛射榴弹 · 6 发",art:[1,998,1307,184,80],
      cores:[
        ["余震","主爆炸 0.45 秒后在原地再爆一次，半径 46 像素，造成 26 点伤害。"],
        ["封路弹","爆炸半径由 79 增至 99 像素，中心伤害由 132 降至 110。保留距离衰减。"]
      ],stamp:"一枚榴弹主爆命中至少 3 个敌人，本匣的下次换弹时间缩短 15%，不叠加。"},
    {id:"nailer",name:"双线钉枪",shape:"即时直射 · 16 发",art:[1,1569,1307,106,64],
      cores:[
        ["铆死","1 秒内两次主命中同一目标，追加 10 点并减速 50%，持续 0.8 秒。首领减速 10%。"],
        ["跳钉","主命中击杀后，向 100 像素内最近的另一名敌人弹射一枚 18 点的钉子。"]
      ],stamp:"本匣最后 4 发命中普通敌人的击退距离增加 30%。"},
    {id:"bat",name:"九局下半",shape:"近战 · 三段连击",art:[1,686,1401,231,52],
      cores:[
        ["满垒","前两棒各击中至少一敌，第三棒伸长 22 像素，并对每个直接目标额外造成 22 点伤害。"],
        ["救援棒","第三棒命中至少 2 个敌人，恢复 6 点生命。冷却 5 秒。"]
      ],stamp:"第二棒命中后，本次连招衔接窗口延长 0.35 秒。"},
    {id:"fire-axe",name:"双手消防斧",shape:"近战 · 蓄力重劈",art:[2,479,4,299,196],
      cores:[
        ["留一手","蓄力中翻滚取消，保留最多 0.34 秒已蓄时间，须在落地后 1.5 秒内再次起蓄。"],
        ["裂地","重劈命中后，沿挥击方向向前 125 像素发出 42 点震波，不重复打击本斧已命中目标。"]
      ],stamp:"重劈直接命中后获得 1 秒的 12% 减伤。"}
  ];
  const tiers=["原装","改装","精制","签名"];
  // 每行对应一把武器的两种核心，建议本身不参与掉落运算。
  const builds=[
    ["翻滚破门 · 反扑","落地触发截停，装上内收变异，把尸群拉进下一轮的窄弹道。","扫街 · 快装","先用扩圈截停把狗挡住，横向走位让散射同时打到两个目标。"],
    ["双枪续航 · 攻坚","手动双枪打工头，两手交替返弹。用硬壳护板抵御一次重击。","分向截击 · 轻装","切自动攻击，让副手找侧后方目标。近身敌人多时翻滚脱困。"],
    ["一线穿心 · 轻装","横穿双黄线引怪排队，手动瞄后排。截停留给扑过来的犬群。","定点猎杀 · 攻坚","保留三连发窗口，盯住工头。用扩圈截停给自己留出射击空间。"],
    ["过载清群 · 快装","内收聚怪，保持主命中。第 4 杀拾取蓝电后，让强化电弧覆盖前排。","孤立放电 · 攻坚","先扫掉工头身边的杂兵，手动对准落单的工头。"],
    ["二次爆破 · 追击","把榴弹落在敌人必经处，趁余震前的空隙往侧面拉怪。","堵路炮 · 快装","把爆点压在刷怪入口，用大范围换取容错。工头靠近时再手动瞄准。"],
    ["减速压制 · 追击","连续两钉命中刹车犬。放弃分散伤害，优先保住撤离路线。","连跳清道 · 轻装","先打残血司机，借击杀弹射削弱旁边的敌人。"],
    ["三棒清线 · 长柄","主动截停后贴身挥棒，前两次都命中才追第三棒。","救援回击 · 稳步","用内收集中两只以上敌人，第三棒回血。冷却未完就先拉开。"],
    ["蓄力闪避 · 反扑","先蓄斧再滚出工头预警区，落地接重劈，剩余蓄力时间可减少。","纵劈破阵 · 长柄","把近敌和远敌摆在同一条线上。近处吃重劈，后排吃震波。"]
  ];
  const recycle=[0,2,4,8];
  const mods=[
    {name:"轻装",effect:"行走速度",values:[3,5,7]},
    {name:"稳步",effect:"受伤后 1 秒移速",values:[8,12,16]},
    {name:"快装",effect:"换弹用时",values:[-6,-9,-12],only:"ranged"},
    {name:"长柄",effect:"近战半径",values:[5,8,11],only:"melee"},
    {name:"追击",effect:"目标半血以下主伤害",values:[8,12,16]},
    {name:"攻坚",effect:"对首领主伤害",values:[6,9,12]},
    {name:"反扑",effect:"翻滚落地后 1.5 秒首击伤害",values:[10,15,20]}
  ];
  const pool=(w,slot)=>slot===0?[0,1,w>=6?3:2]:[4,5,6];
  const modText=m=>{
    const a=mods[m.id],value=a.values[m.level];
    return a.name+" · "+a.effect+" "+(value>0?"+":"")+value+"%";
  };
  const step=n=>(n-1)%12+1;
  function rule(n) {
    if(n===1)return "首胜 · 指定蓝装与截停拳套";
    const pos=step(n);
    if(pos===12)return "盖满 · 指定橙装";
    if(pos%4===0)return "加盖 · 指定紫装或橙装";
    return "常规 · 目标武器占 60%";
  }
  function create(){return {wins:0,parts:0,held:null,bag:[],equipped:null};}
  const pick=(list,rng)=>list[Math.floor(rng()*list.length)];
  function reveal(s,w,c,rng=Math.random){
    if(s.held)return s.held;
    if(!Number.isInteger(w)||!weapons[w]||![0,1].includes(c))throw Error("无效货单");
    const n=s.wins+1,pos=step(n);
    let q;
    if(n===1)q=1;
    else if(pos===12)q=3;
    else{
      const x=rng();
      q=x<.60?1:x<.95?2:3;
      if(pos%4===0)q=Math.max(2,q);
      else{
        if(rng()>=.60)w=pick(weapons.map((_,i)=>i).filter(i=>i!==w),rng);
        c=rng()<.5?0:1;
      }
    }
    const affixes=[0,1].slice(0,q===1?1:2).map(slot=>{
      const id=pick(pool(w,slot),rng),x=rng();
      return {id,level:x<.5?0:x<.85?1:2};
    });
    return s.held={w,c,q,uid:n,affixes};
  }
  // 每次 finish 调用代表一个独立的模拟局，正式游戏还需以 runId 去重。
  function finish(s,outcome){
    if(outcome==="win"){
      if(!s.held)return false;
      s.bag.push(s.held);
      s.held=null;
      s.wins++;s.parts+=4;
      return true;
    }
    if(outcome==="lost"||outcome==="boss")s.parts+=2;
    else if(outcome==="fall")s.parts++;
    else return false;
    return true;
  }
  function operate(s,id,op,slot=0,newMod){
    const i=s.bag.findIndex(item=>item.uid===id);
    const t=s.bag[i];
    if(!t)return false;
    const a=t.affixes[slot];
    if(op==="equip")s.equipped=id;
    else if(op==="scrap"&&s.equipped!==id){s.parts+=recycle[t.q];s.bag.splice(i,1);}
    else if(op==="upgrade"&&t.q===1&&s.parts>=16){
      s.parts-=16;t.q=2;t.affixes.push({id:4,level:0});
    }else if(op==="transfer"&&a&&s.parts>=4){
      const from=s.bag.find(x=>x.uid===s.equipped);
      const old=from?.affixes[slot];
      if(!old||from===t||from.w!==t.w||(old.id===a.id&&old.level===a.level))return false;
      from.affixes[slot]=a;t.affixes[slot]=old;s.parts-=4;
    }else if(op==="raise"&&a&&a.level<2&&s.parts>=6){s.parts-=6;a.level++;}
    else if(op==="swap"&&a&&s.parts>=8){
      const ids=pool(t.w,slot);
      const next=newMod??ids[(ids.indexOf(a.id)+1)%ids.length];
      if(!ids.includes(next)||next===a.id)return false;
      a.id=next;a.level=0;s.parts-=8;
    }else return false;
    return true;
  }
  const api={create,weapons,builds,mods,tiers,recycle,pool,modText,rule,step,reveal,finish,operate};
  if(typeof module!=="undefined"&&module.exports)module.exports=api;
  else root.RouteLoot=api;
})(globalThis);
