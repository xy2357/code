using System;
using UnityEditor;
using UnityEngine;

namespace LastConvoy.Editor
{
    internal sealed partial class EnemyEditor
    {
        static readonly string[] SheetNames={"Trucker","Scarecrow","Hound","Foreman"};
        static readonly string[] AttackNames={"司机  ·  近身抓击","守田人  ·  近身抓击","猎犬  ·  直线扑咬","工头  ·  八角重砸"};
        [Serializable] sealed class PreviewClip { public string name; public int row; }
        [Serializable] sealed class PreviewSheet { public int size,pivot; public PreviewClip[] clips; }
        sealed class Portrait
        {
            public readonly Texture2D texture;
            public readonly Rect uv;
            public readonly float ground;

            public Portrait(string sheet)
            {
                string path="Assets/LastConvoy/Enemies/"+sheet;
                texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path+".png");
                var timing=AssetDatabase.LoadAssetAtPath<TextAsset>(path+".json");
                if(!texture || !timing) return;
                var bank=JsonUtility.FromJson<PreviewSheet>(timing.text);
                if(bank?.clips==null || bank.size<=0) return;
                var idle=Array.Find(bank.clips,c=>c.name=="idle");
                if(idle==null) return;
                // Crop only the transparent margins of the first idle cell.
                float w=(float)bank.size/texture.width, h=(float)bank.size/texture.height;
                uv=new Rect(.07f*w,1-(idle.row+1)*h,.86f*w,.86f*h);
                ground=1-bank.pivot/(bank.size*.86f);
            }
        }
        readonly Portrait[] portraits=new Portrait[SheetNames.Length];

        void DrawPortrait(int kind)
        {
            Rect r=GUILayoutUtility.GetRect(100,100,GUILayout.Width(100),GUILayout.Height(100));
            if(Event.current.type!=EventType.Repaint) return;
            var p=portraits[kind]??=new Portrait(SheetNames[kind]);
            EditorGUI.DrawRect(r,new Color32(23,31,50,255));
            r=new Rect(r.x+2,r.y+2,r.width-4,r.height-4);
            EditorGUI.DrawRect(r,new Color32(247,204,118,255));
            if(!p.texture || p.uv.width<=0)
            {
                GUI.Label(r,"缺少待机图",EditorStyles.centeredGreyMiniLabel);
                return;
            }
            float line=r.y+r.height*p.ground;
            EditorGUI.DrawRect(new Rect(r.x,line,r.width,r.yMax-line),new Color32(204,141,76,255));
            GUI.DrawTextureWithTexCoords(r,p.texture,p.uv);
        }

        void Fields(EnemySpec e)
        {
            if(e.kind<0 || e.kind>=SheetNames.Length)
            {
                EditorGUILayout.HelpBox("没有对应的怪物原型，请检查配置。",MessageType.Error);
                return;
            }
            using(new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                DrawPortrait(e.kind);
                GUILayout.Space(5);
                using var title=new EditorGUILayout.VerticalScope();
                GUILayout.Label(AttackNames[e.kind],EditorStyles.boldLabel);
                e.label=EditorGUILayout.TextField("显示名称",e.label);
                string id=EditorGUILayout.DelayedTextField("唯一 ID",e.id);
                if(id!=e.id) Change(()=>EnemyDraft.Rename(draft,selected,id));
                GUILayout.Label($"生命 {e.health}    单次伤害 {e.damage}    动作时长 {e.windup+e.recovery:0.###} 秒",EditorStyles.miniLabel);
            }

            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("生命与受击",EditorStyles.boldLabel);
                e.health=EditorGUILayout.IntField("最大生命值",e.health);
                e.radius=EditorGUILayout.FloatField("碰撞半径（像素）",e.radius);
                e.aimHeight=EditorGUILayout.FloatField("瞄准点离地高度（像素）",e.aimHeight);
                e.knockbackScale=EditorGUILayout.FloatField("受到的击退倍率",e.knockbackScale);
                e.staggerGuard=EditorGUILayout.FloatField(new GUIContent("硬直保护（秒）","受击后暂时免于再次硬直。填 0 关闭保护。"),e.staggerGuard);
                e.armoredAttack=EditorGUILayout.Toggle(new GUIContent("攻击霸体","勾选后，攻击过程中受到非致命伤害不会被打断。"),e.armoredAttack);
            }
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("追击与移动",EditorStyles.boldLabel);
                e.speed=EditorGUILayout.FloatField("基础移速（像素/秒）",e.speed);
                e.paceMin=EditorGUILayout.FloatField("随机移速倍率下限",e.paceMin);
                e.paceMax=EditorGUILayout.FloatField("随机移速倍率上限",e.paceMax);
                e.drift=EditorGUILayout.FloatField(new GUIContent("横向摆动系数","设为 0 时沿直线追击。"),e.drift);
                EditorGUILayout.LabelField("追击速度范围",$"{e.speed*e.paceMin:0.##} – {e.speed*e.paceMax:0.##} 像素/秒");
            }
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("攻击与预警",EditorStyles.boldLabel);
                e.damage=EditorGUILayout.IntField("单次伤害",e.damage);
                e.reach=EditorGUILayout.FloatField("起手距离（像素）",e.reach);
                e.hitRadius=EditorGUILayout.FloatField(e.kind==2?"扑咬半径（像素）":e.kind==3?"重砸半径（像素）":"抓击半径（像素）",e.hitRadius);
                e.windup=EditorGUILayout.FloatField("攻击前摇（秒）",e.windup);
                e.recovery=EditorGUILayout.FloatField("攻击后摇（秒）",e.recovery);
                e.cooldown=EditorGUILayout.FloatField(new GUIContent("攻击冷却（秒）","从前摇结束开始计时。后摇结束且冷却完毕才能再次起手。"),e.cooldown);
                e.firstDelayMin=EditorGUILayout.FloatField("首次攻击延迟下限（秒）",e.firstDelayMin);
                e.firstDelayMax=EditorGUILayout.FloatField("首次攻击延迟上限（秒）",e.firstDelayMax);
                if(e.kind==2)
                {
                    e.rushDistance=EditorGUILayout.FloatField("冲刺距离（像素）",e.rushDistance);
                    e.rushDuration=EditorGUILayout.FloatField("冲刺时长（秒）",e.rushDuration);
                    EditorGUILayout.HelpBox("猎犬在前摇结束时起跳，沿途只咬一次。冲刺时长不能超过攻击后摇。",MessageType.None);
                }
                else if(e.kind==3)
                {
                    e.slamOffset=EditorGUILayout.FloatField("重砸中心前移（像素）",e.slamOffset);
                    EditorGUILayout.HelpBox("重砸中心在起手时锁定，红色八角预警与伤害判定共用重砸半径。",MessageType.None);
                }
            }
        }
    }
}
