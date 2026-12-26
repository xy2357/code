const Kit=(()=>{
 const slots=['头饰','外套','下装','背具','披带','武器'];
 const names=[
  ['信使兜帽','消防头盔','荒野宽檐帽','白狼面罩'],
  ['公路夹克','反光消防服','牛仔风衣','雪线护甲'],
  ['巡路工装','防火裤','马靴牛仔裤','冰原护腿'],
  ['警灯挎包','双瓶呼吸器','营地铺盖','蓄电背箱','无背具'],
  ['双黄线','救援红','湖水蓝','雪原白','无披带'],
  ['双线钉枪','破门双管','荒原长枪','电弧线圈枪','清道夫','九局下半']
 ];
 const titles=['黄线信使','七号消防队','西部巡警','雪原白狼'];
 const colors=['#ffcc15','#fe5435','#e99141','#67eae3'];
 const selection=[0,0,0,0,0,5];
 const preset=i=>[i,i,i,i,i,i];
 const guns=[
   {len:43.5,grip:4.5,hold:25.2,slide:0,kick:0,color:'#ffcf0e'},
   {len:53,grip:5,hold:30,slide:-2,kick:3.5,color:'#ff602b'},
   {len:72,grip:6,hold:34,slide:-4,kick:2.1,color:'#ffbd50'},
   {len:57,grip:5,hold:29,slide:-1.5,kick:-1.4,color:'#3bebff'},
   {len:65,grip:3.5,hold:37,slide:-4,kick:4.2,color:'#ff831b'},
   {len:92,grip:-5,hold:6,slide:0,kick:0,color:'#ed3c1b'}
 ];
 function lengthAt(id,a){const dy=Math.sin(a);return guns[id].len*(1-.365*Math.max(0,dy)+.26*Math.max(0,-dy))}
 return {slots,names,selection,titles,colors,preset,guns,lengthAt}
})();
