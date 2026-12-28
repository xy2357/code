// Additional Route 07 layers in the highway sprite pipeline. +X is the
// bore axis, all other parts face north. Anchors live in Vehicles.json.
module.exports=({at,pair,clip,shape,line,box,ellipse,bolt,glow,wheels,
  k,black,iron,lead,rim,white,petrol,sea,teal,aqua,glint,gold,yellow,hot,amber,red,rust,brick})=>{
  const steel='#58627a',chrome='#d3dfd8',plate='#2e374b',deep='#1a2033';
  function hazard(x,y,w,h){
    box(k,x,y,w,h,1.7);
    clip(`M${x} ${y}h${w}v${h}h-${w}Z`,()=>{
      for(let i=-10;i<w;i+=9)at(x+i,y,()=>shape(gold,'M0 0h4.8l5 9h-5Z'))
    })
  }
  // Body wraps leave glass, lamps, driver, cargo, chrome and pivot untouched.
  function wrap(mode){
    const [base,mid,dark,shine,mark]=[
      ['#ec4523','#ba291d','#721f2a','#ff9561','#ffeace'],
      ['#d8ab64','#ab7944','#6a4833','#ffe5a1','#3a352e'],
      ['#3768c7','#264894','#172e64','#90e4ff','#f3f4e7']
    ][mode];
    pair((right)=>{
      shape(right?mid:base,'M16 16L26 16L22 40L17 42L14 38Z',1.8);
      line(shine,1.6,'M18 18L16 35');
      shape(right?mid:base,'M14 98L22 93L18 107L19 115L13 118Z',1.4);
      line(shine,1,'M16 111L16 99L20 96');
      box(dark,16,68,4,21,1.4);line(shine,1,'M17 71V81');
      shape(right?mid:base,'M25 141H39V155H25Z',1);
      bolt(30,151,1.2); line(shine,1.2,'M28 143h10');
    });
    const hood='M30 11H74L80 42H24Z';
    shape(base,hood,1.6);
    clip(hood,()=>{
      shape(mid,'M21 37L58 12L86 8L86 44H18Z');
      shape(dark,'M21 44L53 31L48 36L84 25L83 44Z');
      if(mode===0){
        pair(()=>shape(mark,'M36 10H45L40 23L48 21L32 42L37 27L31 28Z',1.35));
        shape(k,'M49 10H55L53 41H51Z')
      } else if(mode===1){
        shape(dark,'M27 15L34 12L42 16L38 20L27 20ZM55 9H76L70 17L57 19L59 14L52 13Z');
        at(52,26,()=>{ellipse(null,0,0,12,12,1.15,mark);shape(mark,'M0 -10L2 -3L10 -3L4 1L6 9L0 4L-6 9L-4 1L-10 -3L-2 -3Z')})
      } else {
        box(mark,44,9,16,34,1.5); box(mid,50,9,4,34);
        pair(()=>{line(gold,2,'M32 11L29 26');line(white,2,'M36 11L33 26')})
      }
      line(shine,1.3,'M30 12H73M25 39L31 14')
    })
    pair(right=>{
      shape(plate,'M30 25L36 24L34 35L28 36Z',1);
      for(let i=27;i<35;i+=3)line(shine,1,'M30 '+i+'l4 -.6');
      line(white,.8,'M34 19l-2 3m3 -2l-2 3');
    })
    shape(base,'M23 70H81L82 88L79 92H25L22 88Z',1.5);
    shape(mid,'M27 90L58 71H81L81 89Z');
    if(mode===0) shape(mark,'M28 70L40 70L37 77L44 77L25 90L32 80L27 80Z',1);
    else if(mode===1) shape(dark,'M23 75L38 71L44 75L38 79L43 83L34 90L23 86Z');
    else {box(white,44,70,16,21,1.5); box(mid,50,71,4,20)}
    line(shine,1.25,'M25 87V72H59');
    // Keep the roof beacon above the new paint.
    ellipse(black,71,82,9.5,5.2,1);ellipse(iron,71,81,8,4,1);
    shape(hot,'M64 80L65 74Q66 70 71 70Q77 70 77 76L78 80Q72 85 64 80Z',1.7);
    ellipse(gold,71,74,5,3);line(white,1.6,'M67 79L68 74L70 73');
    glow(71,75,11,'#ff9600')
  }
  function tyres(heavy,frame){
    at(16,0,()=>{
      wheels(frame);
      pair(right=>{
        for(const y of [40,134]) at(3,y,()=>{
          const edge=heavy?-10:-6;
          const tyre=`M${edge} -17L-3 -22H14L18 -16V17L13 22H-3L${edge} 16Z`;
          shape('#262638',tyre,2.8);
          clip(tyre,()=>{
            for(let yy=-25+frame*4;yy<29;yy+=8) at(edge,yy,()=>{
              shape(right?iron:steel,'M0 -3L6 -3L10 0L22 -4V2L10 5L5 2L0 2Z',1.25);
              line(rim,1,'M1 -2L5 -2L8 0');
              if(!heavy)line('#bd894f',1.5,'M2 1L5 1L9 3');
            })
          });
          if(heavy){
            box(iron,-11,-11,9,22,2);
            box(rust,-10,-9,6,18,1.2);box(gold,-10,-4,6,8,1.3);
            for(const dy of [-7,7])bolt(-7,dy)
          }else {
            line(gold,1.8,'M3 -19L3 19');line(k,1,'M6 -19L6 19')
          }
        })
      })
    })
  }
  function armour(heavy){
    at(12,0,()=>pair(right=>{
      const panel=heavy?'M18 45L11 45L8 50L9 65L3 70L2 112L7 119L18 114L21 92Z':'M18 66H10L6 74V103L10 110H18Z';
      shape(heavy?iron:black,panel,2.7);
      if(heavy){
        shape(right?iron:steel,'M12 51H17L18 88L14 93L4 90L5 72L11 63Z',1.5);
        shape(lead,'M5 95H16L17 111L7 116L5 110Z',1.5);
        line(chrome,1.4,'M6 86V73L12 63V52M6 109V97H13');
        hazard(6,77,10,7);
        bolt(13,69);bolt(10,106);
        for(const y of [75,99])at(4,y,()=>{shape(rim,'M0 -5L-11 -9L-5 2L0 4Z',1.8);line(white,1,'M-9 -7L-2 -4')});
        for(const y of [27,131])at(11,y,()=>{shape(steel,'M-3 -12L8 -9L8 10L-2 14L-5 9Z',2);
          line(white,1.3,'M-2 8V-9L5 -7');bolt(2,-4);bolt(2,7);box(rust,0,-1,6,5,1)})
      }else{
        line(lead,5,'M12 69L8 76V102L11 107H16');line(chrome,1.4,'M12 69L7 76V102');
        for(let y=78;y<101;y+=10)box('#ded4b5',6,y,5,3,1.2);
        box(iron,16,72,5,30,1.3);bolt(18,76);bolt(18,97);
      }
      line(k,4.3,'M21 44L26 64L26 85L21 93');
      line(right?lead:rim,2,'M21 44L26 64L26 85L21 93');
      if(heavy){
        for(let j=0;j<2;j++)at(30+13*j,46,()=>{line(k,3,'M0 0L2 21');line(rim,1.15,'M0 0L2 21')});
      }
    }));
    if(heavy) {box(iron,33,39,62,7,2);for(let j=0;j<6;j++)box(j%2?white:yellow,36+j*9.7,40,8,4,1)}
    else {box(iron,39,40,50,5,1.5);line(white,1,'M41 41H85'); for(let x=44;x<91;x+=9)bolt(x,43,1)}
  }
  function ram(blade){
    at(12,22,()=>{
      pair(right=>{
        box(iron,21,-6,8,16,2);box(rim,22,4,6,5,1);
        if(!blade){
          shape(steel,'M6 -9L14 -12L50 -11L53 1L39 5L14 3Z',2.4);
          line(white,1.5,'M9 -8L15 -10H45');hazard(14,-6,22,6);
          for(const x of [12,31,44])at(x,-4,()=>{shape(rim,'M-3 1L-1 -13L4 -5L4 3Z',2);line(white,1,'M-1 -10L-1 0')})
        }else{
          shape(k,'M51 -18L-6 -5L-3 13L51 6Z',2.4);
          shape(right?iron:steel,'M52 -16L-4 -4L-1 11L52 3Z',1.5);
          line(chrome,3,'M-3 -3L52 -15');
          line(k,1.2,'M0 0L48 -10');line(lead,1.8,'M1 9L50 2');
          at(6,2,()=>hazard(0,-1,35,6),-.18);
          box(rust,-6,-6,5.6,16,2);line(white,1,'M-5 6V-4');
          for(const x of [6,22,38])bolt(x,-3-(x-6)*.2);
        }
      })
      box(iron,47,blade?-19:-10,10,blade?25:15,2);
      line(rim,1.7,blade?'M49 -16V3':'M49 -8V3');bolt(53,0,1.8);
      if(blade)bolt(53,-13,1.8)
    })
  }
  function motor(turbo){
    at(32,17,()=>{
      if(turbo){
        for(const side of [-1,1])at(0,0,()=>{
          for(let j=0;j<3;j++)at(12,3-j*6,()=>{line(k,5,'M0 0L8 0L11 5');line(chrome,2.6,'M0 0L8 0L11 5')});
          ellipse(iron,18,1,6,7,1.7);ellipse('#81b7bc',18,0,4.1,4.8,1.4);ellipse(k,18,0,2,2);
        },0,side,1);
        box(iron,-12,-8,24,18,1.7);box(rust,-10,-7,20,14,2);
        for(let j=-7;j<10;j+=4)line(chrome,1.3,'M'+j+' -5v10');
        box(rim,-14,-11,28,9,2);
        for(let j=-9;j<10;j+=9){ellipse(k,j,-6.5,3.6,3.5);ellipse(hot,j,-6.3,2.7,2.3);line(gold,1,'M'+(j-1)+' -8h2')}
        box(steel,-9,4,18,6,1.5);hazard(-7,5,14,4)
      }else{
        shape(steel,'M-13 -8L-10 -11H10L13 -8L9 8H-9Z',2);
        box(black,-10,-8,20,7,1.5);line(white,1.45,'M-9 -10H9');line(aqua,1.25,'M-7 -4H7');
        for(let j=1;j<7;j+=2.4)line(rim,1.3,'M-7 '+j+'h14');
      }
    })
  }
  function cannon(dual){
    at(84,34,()=>{
      // A high cyclic-rate twin mount or a heavy six-barrel rotary gun.
      ellipse('#070b1cb3',5,3,24,19);
      if(dual) for(const s of [-1,1])at(0,9*s,()=>{
        box(iron,9,-4,61,8,2);box(rim,13,-3,54,2);
        box(steel,17,-5,33,10,1.6);line(white,1.5,'M18 -4H48');
        for(let x=21;x<49;x+=4)line(k,2,'M'+x+' -1l-1 4');
        box(black,50,-5,5,10,1.4);box(hot,51,-3,3,6);
        shape(lead,'M63 -4L66 -6H72V6H65L63 4Z',2);line(white,1.35,'M66 -4H71');
        box(iron,-17,-9,33,18,2.5);box('#c33521',-15,-7,26,14,1.2);
        line('#ffba69',1.6,'M-14 -5H9');box(k,-10,-3,16,6);box(gold,-9,-2,7,4);
        bolt(12,-3); bolt(12,4)
      })
      else{
        box(k,8,-11,69,22,2.1);
        for(let j=0;j<4;j++)at(0,j*5-7.5,()=>{
          box(steel,15,-2.4,63,4.8,1.45);line(chrome,1.3,'M16 -1.4H77')
        });
        for(const x of [20,38,62,72]){
          box(iron,x,-12,6,24,1.8);box(x===62?gold:lead,x+1,-10,4,14);
          line(white,1.15,'M'+(x+1)+' -9v6');bolt(x+3,8)
        }
        box(steel,-18,-13,37,26,2.3);
        for(const y of [-20,13]){box(iron,-17,y,29,8,2);line(rim,1.25,'M-16 '+(y+2)+'h25')}
        box('#a0773e',-25,-8,10,19,2.2);
        for(let j=-6;j<10;j+=3)box(gold,-24,j,8,1.7,.8);
        shape('#183542','M-19 -10L-12 -14L8 -14L15 -7L15 7L8 14L-12 14L-19 8Z',2.3);
        ellipse(steel,-4,0,12,12,2);ellipse(black,-4,0,9,9,1.2);ellipse(gold,-4,0,6,6);
        for(let i=0;i<5;i++)at(-4,0,()=>box(k,2,-.7,5,2),i*2*Math.PI/5);
        bolt(-4,0,2.1)
      }
      if(dual){
        box(black,-22,-7,29,14,2);box(steel,-20,-5,23,10,1);box(chrome,-13,-4,3,8);box(glint,-5,-2,7,4,1.3);
        for(const y of [-23,18]) {box(iron,-17,y,23,5,1.4);for(let x=-15;x<5;x+=3)box(gold,x,y+.3,1.8,4,.5)}
      }else {box(iron,10,-12,7,24,1.6);hazard(11,-4,5,8)}
    })
  }
  function bay(){
    // Recessed service pit with a stencilled centre line and paired lift rails.
    box('#506073',3,3,634,714);
    let state=7541;
    const rnd=()=>{state=(Math.imul(state,1664525)+1013904223)>>>0;return state/4294967296};
    for(let i=0;i<600;i++){
      let x=rnd()*640,y=rnd()*720;
      ellipse(i%2?'#1c203313':'#ccb59410',x,y,3+rnd()*31,4+rnd()*22);
    }
    for(let i=0;i<850;i++){
      let x=rnd()*640,y=rnd()*720;
      line(i%2?'#2024344a':'#d9cdb033',1+rnd()*1.5,'M'+x+' '+y+'l'+(rnd()*7)+' -.9');
    }
    for(let i=1;i<4;i++){
      line('#222933aa',2,'M0 '+(i*180)+'h640');
      line('#92a79a66',1.6,'M0 '+(i*180+2)+'h640')
    }
    for(let x of [95,320,545]) line('#24273499',2,'M'+x+' 0v720');
    for(let p of [[87,493],[470,110],[179,235],[466,541],[127,176],[183,424]]){
      at(...p,()=>{for(let j=0;j<24;j++) ellipse('#1a1f3244',rnd()*42,rnd()*37,1+rnd()*10,1+rnd()*7)})
    }
    for(let flip of [1,-1]) at(320,0,()=>{
      box('#374251',-208,0,52,720,4);
      box('#252b3c',-201,0,36,720,2);
      for(let y=5;y<720;y+=10)box(lead,-198,y,30,4,1);
      line('#959f9c',3,'M-205 1V718M-162 1V718');
      for(let y=0;y<719;y+=18)shape('#e7ad34','M-223 '+y+'h9l1 7 -10 9Z');
      for(let y of [138,499])at(-219,y,()=>{
        box('#151d2c77',-4,8,90,46,2);
        box(iron,-1,0,78,34,3);line(rim,2,'M3 3h70');
        box(amber,2,9,68,18,2);
        for(let j=3;j<60;j+=13)at(j,11,()=>shape(black,'M3 0h7l-4 14h-6Z'));
        box(steel,40,-3,39,40,3);
        ellipse(k,59,17,14,14);ellipse(lead,59,17,11,11);ellipse(iron,59,17,8,8);bolt(59,17,5)
      });
      for(let y of [290,377])at(-249,y,()=>{
        box('#18202d55',-13,-2,59,65);
        box(k,-18,-10,58,64,2);
        box(steel,-16,-9,55,59,3);box(iron,-10,-4,42,46,2);
        box('#fff8c5',-3,4,29,32,2);
        glow(12,21,55,'#ffbe42');
        for(let j=-1;j<34;j+=8)line(k,2,'M-7 '+j+'h36')
      });
      line('#d9c588a5',3,'M-130 137v-24h45M-130 540v30h45');
      for(let y=27;y<724;y+=57) bolt(-202,y,3)
    },0,flip,1);
    for(let y=28;y<720;y+=68)box('#ddc38076',311,y,18,34);
    at(2,164,()=>{
      box('#0911226a',-27,-65,111,138);
      box(brick,-34,-72,104,135,5);box(rust,-33,-69,99,121,2);box(deep,-22,-60,79,74,3);
      for(let y=22;y<54;y+=10){box('#d55a36',-24,y,84,8,2);box(chrome,8,y,23,3,1)}
      at(35,-22,()=>{box(lead,-4,-21,9,42,2);ellipse(rim,0,-20,7,7,1.5);ellipse(black,0,-20,3,3);
      ellipse(rim,0,17,8,8,2);box(deep,-4,17,8,8)},.61);
      at(9,-26,()=>{box(rim,0,-20,3,42);box(amber,-4,4,10,21,2)},-.42);
    },-.13);
    at(622,485,()=>{
      for(let y of [20,-55])at(0,y,()=>{
        ellipse('#15142799',3,11,50,49);
        ellipse(plate,0,0,46,46,4);
        for(let j=0;j<32;j++)at(0,0,()=>line(k,3,'M37 0L46 4'),j*.19635);
        ellipse(iron,0,0,35,35,3);ellipse(k,0,0,25,25,3);ellipse(steel,0,0,21,21,2);
        ellipse(deep,0,0,11,11,3);
        for(let j=0;j<6;j++)at(0,0,()=>bolt(16,0,2.5),j*Math.PI/3);
      })
    });
    for(let x of [4,636])box(black,x-4,0,10,720);
    box('#1c213548',0,0,640,720);
  }
  return [
    ['bay',640,720,bay],['blaze',104,180,()=>wrap(0)],['ranger',104,180,()=>wrap(1)],['patrol',104,180,()=>wrap(2)],
    ['dirt0',136,180,()=>tyres(false,0)],['dirt1',136,180,()=>tyres(false,1)],
    ['fort0',136,180,()=>tyres(true,0)],['fort1',136,180,()=>tyres(true,1)],
    ['cage',128,180,()=>armour(false)],['ironclad',128,180,()=>armour(true)],
    ['fang',128,44,()=>ram(false)],['plow',128,44,()=>ram(true)],
    ['scoop',64,34,()=>motor(false)],['turbo',64,34,()=>motor(true)],
    ['twin',168,68,()=>cannon(true)],['rotary',168,68,()=>cannon(false)]
  ]
}
